using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 109): railless lifts. Teams build cascade lifts without slides: each stage's C-channels are interlocked
    // face to face with the stage below (one C's lips inside the other's), riding on nut retainers or bearings, held
    // together by nothing but their shapes. Convex hulls can't hold that (a hull fills the C, and parts that start
    // touching don't collide), so the stages fell apart. Here: C-channels on two different bodies that run parallel and
    // whose cross-sections cut into each other both ways (only interlocked Cs do) and overlap along their length are
    // joined by a slide joint along the channels, locked every other way. Its travel keeps at least the overlap they're
    // built with, up to 1.5" (a lift drawn all the way up doesn't go further; one drawn down can rise until 1.5" is
    // left), and down until the same overlap at the other end (build 110: an upright lift's upper stage no lower than
    // built); the two bodies don't collide with each other, other parts (the deck, stops) still do.
    public partial class Sandbox {
        /// <summary>The interlocks made in the last run (tests): the two bodies' first parts, the travel each way.</summary>
        public static readonly List<(GameObject a, GameObject b, float down, float up)> Interlocks = new();

        private const float MaxKeptOverlap = 1.5f;

        private class Channel {
            public GameObject part;
            public SimBody body;
            public Vector3 center, u, v, w;      // long axis u; v, w across
            public float u0, u1, v0, v1, w0, w1; // extents along each (world, about the origin)
            public Vector3[] points;             // its mesh points (world), for measuring others along these axes
        }

        private static bool IsChannel(string id) => id != null && (id.StartsWith("CCHL-") || id.StartsWith("UCHL-") || id.StartsWith("CHNL-"));

        private void MakeInterlocks() {
            Interlocks.Clear();
            var channels = new List<Channel>();
            foreach (var body in bodies) {
                if (body.rb == null) continue;
                foreach (var part in body.nodes) {
                    if (part == null || !IsChannel(part.GetComponent<SavedObject>()?.id)) continue;
                    var c = Measure(part, body);
                    if (c != null) channels.Add(c);
                }
            }
            // pairs of channels on different bodies, interlocked: q's extent along p's long axis
            var pairs = new List<(Channel p, Channel q, float qu0, float qu1, float along)>();
            for (var i = 0; i < channels.Count; i++)
                for (var j = 0; j < channels.Count; j++) {
                    var p = channels[i];
                    var q = channels[j];
                    if (p.body == q.body || i == j || Mathf.Abs(Vector3.Dot(p.u, q.u)) < 0.998f) continue;
                    float qv0 = float.MaxValue, qv1 = float.MinValue, qw0 = float.MaxValue, qw1 = float.MinValue, qu0 = float.MaxValue, qu1 = float.MinValue;
                    foreach (var pt in q.points) {
                        var a = Vector3.Dot(pt, p.u);
                        var b = Vector3.Dot(pt, p.v);
                        var c = Vector3.Dot(pt, p.w);
                        qu0 = Mathf.Min(qu0, a); qu1 = Mathf.Max(qu1, a);
                        qv0 = Mathf.Min(qv0, b); qv1 = Mathf.Max(qv1, b);
                        qw0 = Mathf.Min(qw0, c); qw1 = Mathf.Max(qw1, c);
                    }
                    var acrossV = Mathf.Min(p.v1, qv1) - Mathf.Max(p.v0, qv0);
                    var acrossW = Mathf.Min(p.w1, qw1) - Mathf.Max(p.w0, qw0);
                    var along = Mathf.Min(p.u1, qu1) - Mathf.Max(p.u0, qu0);
                    if (acrossV < 0.02f || acrossW < 0.02f || along < 0.3f) continue;
                    pairs.Add((p, q, qu0, qu1, along));
                }
            // V2 (build 110): the stages in order: hops from the robot's main body through the interlocks (the base 0,
            // the stage riding in it 1...)
            var rank = new Dictionary<SimBody, int>();
            if (main != null) {
                rank[main] = 0;
                var queue = new Queue<SimBody>();
                queue.Enqueue(main);
                while (queue.Count > 0) {
                    var at = queue.Dequeue();
                    foreach (var pair in pairs) {
                        var next = pair.p.body == at ? pair.q.body : pair.q.body == at ? pair.p.body : null;
                        if (next == null || rank.ContainsKey(next)) continue;
                        rank[next] = rank[at] + 1;
                        queue.Enqueue(next);
                    }
                }
            }
            var joints = new Dictionary<(SimBody, SimBody), (Vector3 u, Vector3 at, float min, float max, GameObject pa, GameObject pb)>();
            foreach (var (p, q, qu0, qu1, along) in pairs) {
                {
                    // q may slide by t along p.u while they keep `keep` of overlap
                    var keep = Mathf.Min(along, MaxKeptOverlap);
                    var tMin = p.u0 + keep - qu1;
                    var tMax = p.u1 - keep - qu0;
                    // V2 (build 110): an upright lift's upper stage goes no lower than it's built. Lifts are drawn down
                    // (a robot starts within 18"), and what stops a stage there (its bottom brace on the deck, a standoff
                    // on the stage below) is on the body it doesn't collide with: lowered all the way, the team's stages
                    // dropped 7-21" through the robot.
                    // The upper stage is the one further from the robot's main body.
                    var upward = Vector3.Dot(p.u, Vector3.up);
                    var qRank = rank.TryGetValue(q.body, out var rq) ? rq : -1;
                    var pRank = rank.TryGetValue(p.body, out var rp) ? rp : -1;
                    if (qRank != pRank && Mathf.Abs(upward) > 0.5f) {
                        var qUpper = qRank > pRank;
                        if ((upward > 0f) == qUpper) tMin = Mathf.Max(tMin, 0f);
                        else tMax = Mathf.Min(tMax, 0f);
                    }
                    // one joint per pair of bodies, q's body moving on p's: their ranges together
                    var key = (q.body, p.body);
                    if (joints.ContainsKey((p.body, q.body))) continue;   // (the same pair seen the other way round)
                    if (joints.TryGetValue(key, out var was)) {
                        var sign = Vector3.Dot(was.u, p.u) > 0f ? 1f : -1f;
                        var lo = sign > 0f ? tMin : -tMax;
                        var hi = sign > 0f ? tMax : -tMin;
                        joints[key] = (was.u, was.at, Mathf.Max(was.min, lo), Mathf.Min(was.max, hi), was.pa, was.pb);
                    }
                    else joints[key] = (p.u, q.center, tMin, tMax, q.part, p.part);
                }
            }
            foreach (var kv in joints) {
                var (a, b) = kv.Key;
                var (u, at, min, max, pa, pb) = kv.Value;
                RopeStops(a, b, u, ref min, ref max);   // V2 (build 110)
                if (min > max || a.rb == null || b.rb == null) continue;
                var joint = a.rb.gameObject.AddComponent<ConfigurableJoint>();
                joint.connectedBody = b.rb;
                joint.autoConfigureConnectedAnchor = false;
                // the limit is symmetric round the joint's rest place: the middle of the travel
                var middle = (min + max) / 2f;
                joint.anchor = a.rb.transform.InverseTransformPoint(at);
                joint.connectedAnchor = b.rb.transform.InverseTransformPoint(at + u * middle);
                joint.axis = a.rb.transform.InverseTransformDirection(u);
                joint.secondaryAxis = a.rb.transform.InverseTransformDirection(Perpendicular(u));
                joint.xMotion = ConfigurableJointMotion.Limited;
                joint.yMotion = joint.zMotion = ConfigurableJointMotion.Locked;
                joint.angularXMotion = joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Locked;
                joint.linearLimit = new SoftJointLimit { limit = Mathf.Max(0.01f, (max - min) / 2f), contactDistance = 0.1f };
                // the retainers or bearings they ride on: a little drag, as the slide trucks have
                joint.xDrive = new JointDrive { positionSpring = 0f, positionDamper = 0.3f * Newton, maximumForce = 0.5f * Newton };
                joint.targetVelocity = Vector3.zero;
                // the two don't collide with each other: the joint guides them and its limit is their travel (their hulls,
                // which fill the Cs, scraped along each other and a winch pulled its lift up at a sixth of its speed);
                // other parts still collide. (Build 110 tried letting their other parts collide: a team's lift jammed.)
                joint.enableCollision = false;
                joint.enablePreprocessing = false;
                Interlocks.Add((pa, pb, -min, max));
            }
        }

        // V2 (build 110): a rope running between a post on each of two interlocked stages (a cascade's standoffs) stops
        // them before the moving post comes level with the other. Past that the rope would pull it back (a rope can't
        // shorten further), and near it the rope pulls almost sideways, so its pull climbs without end: a winch at stall
        // put 100-200 lbf into a team's cascade ropes (they "broke") and shook the robot round. A real lift tops out
        // there too. The slide ends where the span is 60° from the slide (at least the posts' radii plus 0.02" short of
        // level): a joint limit, clean like the end of its travel. `moving` moves by t along u relative to `on`.
        private void RopeStops(SimBody moving, SimBody on, Vector3 u, ref float min, ref float max) {
            foreach (var line in StringLine.All) {
                if (line == null || !line.gameObject.activeInHierarchy) continue;   // (broken is the last run's: MakeStrings resets it after)
                for (var i = 0; i + 1 < line.nodes.Count; i++) {
                    var n0 = line.nodes[i].post;
                    var n1 = line.nodes[i + 1].post;
                    if (n0?.part == null || n1?.part == null) continue;
                    if (!bodyOf.TryGetValue(n0.part, out var b0) || !bodyOf.TryGetValue(n1.part, out var b1)) continue;
                    BandPost q, p;
                    if (b0 == moving && b1 == on) { q = n0; p = n1; }
                    else if (b1 == moving && b0 == on) { q = n1; p = n0; }
                    else continue;
                    // measured square to the posts' axis (standoffs side by side), else as points
                    var d = q.Center - p.Center;
                    var w = u;
                    var axis = p.HasAxis ? p.Axis : q.HasAxis ? q.Axis : Vector3.zero;
                    if (axis != Vector3.zero) {
                        d -= Vector3.Dot(d, axis) * axis;
                        w -= Vector3.Dot(w, axis) * axis;
                    }
                    var length = w.magnitude;
                    if (length < 1e-3f) continue;
                    var along = w / length;
                    var apart = Vector3.Dot(d, along);                      // q from p along the slide
                    var aside = (d - apart * along).magnitude;              // and square to it
                    var stopAt = Mathf.Max(p.radius + q.radius + 0.02f, aside * Mathf.Tan(30f * Mathf.Deg2Rad));
                    if (apart <= -stopAt) max = Mathf.Min(max, (-stopAt - apart) / length);
                    else if (apart >= stopAt) min = Mathf.Max(min, (stopAt - apart) / length);
                }
            }
        }

        private static Channel Measure(GameObject part, SimBody body) {
            var points = new List<Vector3>();
            foreach (var filter in part.GetComponentsInChildren<MeshFilter>(true)) {
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var vertices = mesh.vertices;
                var step = Mathf.Max(1, vertices.Length / 600);
                var m = filter.transform.localToWorldMatrix;
                for (var k = 0; k < vertices.Length; k += step) points.Add(m.MultiplyPoint3x4(vertices[k]));
            }
            if (points.Count < 8) return null;
            // the part's own axes; the long one is the axis with the biggest extent
            var axes = new[] { part.transform.right, part.transform.up, part.transform.forward };
            var extents = axes.Select(ax => {
                float lo = float.MaxValue, hi = float.MinValue;
                foreach (var pt in points) { var d = Vector3.Dot(pt, ax); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d); }
                return (lo, hi);
            }).ToArray();
            var longest = 0;
            for (var k = 1; k < 3; k++) if (extents[k].hi - extents[k].lo > extents[longest].hi - extents[longest].lo) longest = k;
            var o1 = (longest + 1) % 3;
            var o2 = (longest + 2) % 3;
            if (extents[longest].hi - extents[longest].lo < 2f) return null;   // (a short piece: a bracket, not a stage)
            var c = new Channel {
                part = part, body = body, u = axes[longest], v = axes[o1], w = axes[o2], points = points.ToArray(),
                u0 = extents[longest].lo, u1 = extents[longest].hi, v0 = extents[o1].lo, v1 = extents[o1].hi, w0 = extents[o2].lo, w1 = extents[o2].hi,
            };
            c.center = points.Aggregate(Vector3.zero, (s, pt) => s + pt) / points.Count;
            return c;
        }
    }
}
