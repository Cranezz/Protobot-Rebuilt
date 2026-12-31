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
        private const float StrungGap = 0.6f;
        internal static bool StrungOnly;   // (tests) interlocked Cs count only when strung too: the strung lifts' way   // (build 188) how far apart strung stages' channels may be (bearings, retainers between)

        // (build 188) two bodies a joint already joins (a hinge, a slide): not a lift's stages
        private static bool Joined(SimBody a, SimBody b) =>
            a.rb != null && b.rb != null && (a.rb.GetComponents<Joint>().Any(j => j.connectedBody == b.rb) || b.rb.GetComponents<Joint>().Any(j => j.connectedBody == a.rb));

        private class Channel {
            public GameObject part;
            public SimBody body;
            public Vector3 center, u, v, w;      // long axis u; v, w across
            public float u0, u1, v0, v1, w0, w1; // extents along each (world, about the origin)
            public Vector3[] points;             // its mesh points (world), for measuring others along these axes
        }

        private static bool IsChannel(string id) => id != null && (id.StartsWith("CCHL-") || id.StartsWith("UCHL-") || id.StartsWith("CHNL-"));

        // V2 (build 111): the bodies joined by interlocks (their strings get springy walls: Sandbox.Strings StopJoint)
        private readonly HashSet<Rigidbody> interlocked = new();

        private void MakeInterlocks() {
            Interlocks.Clear();
            interlocked.Clear();
            var channels = new List<Channel>();
            foreach (var body in bodies) {
                if (body.rb == null) continue;
                foreach (var part in body.nodes) {
                    if (part == null || !IsChannel(part.GetComponent<SavedObject>()?.id)) continue;
                    var c = Measure(part, body);
                    if (c != null) channels.Add(c);
                }
            }
            // V2 (build 188): bodies a rope runs between (one post on each, one after the other along the string): a
            // cascade's stages. Teams also build them without interlocking the Cs (side by side, on bearings or
            // retainers between them, each stage a hard stop for the next); the ropes say it's a lift.
            var strung = new HashSet<(SimBody, SimBody)>();
            foreach (var line in StringLine.All) {
                if (line == null || !line.gameObject.activeInHierarchy) continue;
                for (var i = 0; i + 1 < line.nodes.Count; i++) {
                    var pa = line.nodes[i].post?.part;
                    var pb = line.nodes[i + 1].post?.part;
                    if (pa == null || pb == null || !bodyOf.TryGetValue(pa, out var ba) || !bodyOf.TryGetValue(pb, out var bb) || ba == bb) continue;
                    strung.Add((ba, bb));
                    strung.Add((bb, ba));
                }
            }
            // pairs of channels on different bodies, interlocked: q's extent along p's long axis
            var pairs = new List<(Channel p, Channel q, float qu0, float qu1, float along)>();
            var guidedPairs = new HashSet<(GameObject, GameObject)>();
            var Held = HeldTogether();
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
                    if (along < 0.3f) continue;
                    var cut = acrossV >= 0.02f && acrossW >= 0.02f && !StrungOnly;
                    // (strung: side by side, overlapping one way across and at most StrungGap apart the other)
                    var beside = Mathf.Max(acrossV, acrossW) >= 0.02f && Mathf.Min(acrossV, acrossW) >= -StrungGap && strung.Contains((p.body, q.body))
                        && !Joined(p.body, q.body);
                    // (guided: side by side, each stage's bearings and spacers running in the other's channel)
                    var guided = !cut && !beside && !GuidedOff && Mathf.Max(acrossV, acrossW) >= 0.02f && Mathf.Min(acrossV, acrossW) >= -StrungGap
                        && !Held(p.body, q.body) && Guided(p, q);
                    if (!cut && !beside && !guided) continue;
                    pairs.Add((p, q, qu0, qu1, along));
                    if (guided) guidedPairs.Add((p.part, q.part));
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
                    if (guidedPairs.Contains((p.part, q.part))) HardStops(p, q, ref tMin, ref tMax);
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
            // V2 (build 110): where ropes stop the slides; build 111: the slides a cascade's ropes tie together stop
            // together (CascadeStops)
            foreach (var key in joints.Keys.ToList()) {
                var j = joints[key];
                RopeStops(key.Item1, key.Item2, j.u, ref j.min, ref j.max);
                joints[key] = j;
            }
            CascadeStops(joints, rank);
            MakeCascadeRopes(joints, rank);   // V2 (build 189): Sandbox.Cascades.cs
            foreach (var kv in joints) {
                var (a, b) = kv.Key;
                var (u, at, min, max, pa, pb) = kv.Value;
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
                interlocked.Add(a.rb);
                interlocked.Add(b.rb);
            }
        }

        // V2 (build 215, #57): stages side by side with neither interlocked Cs nor a rope: each one's bearings reach over the
        // next channel, and the spacers screwed to them run inside it. The guides hold it on a real robot; in here the stages
        // dropped off sideways. Only bodies nothing else joins: an arm folded along its tower is held by its hinges.
        internal static bool GuidedOff;   // tests

        // Whether two bodies hang together through joints (hinges, trucks, rubber links, cylinders), directly or not.
        private System.Func<SimBody, SimBody, bool> HeldTogether() {
            var up = new Dictionary<Rigidbody, Rigidbody>();
            Rigidbody Root(Rigidbody b) {
                while (up.TryGetValue(b, out var next) && next != b) b = next;
                return b;
            }
            void Join(Rigidbody a, Rigidbody b) {
                if (a == null || b == null) return;
                a = Root(a);
                b = Root(b);
                if (a != b) up[a] = b;
            }
            foreach (var body in bodies) {
                if (body.rb == null) continue;
                foreach (var joint in body.rb.GetComponents<Joint>()) Join(body.rb, joint.connectedBody);
                foreach (var node in body.nodes)   // (cylinders get their slide later)
                    if (node != null && node.TryGetComponent(out PneumaticCylinder cylinder) && cylinder.Rod != null && bodyOf.TryGetValue(cylinder.Rod.gameObject, out var rod))
                        Join(body.rb, rod.rb);
            }
            return (a, b) => a.rb != null && b.rb != null && Root(a.rb) == Root(b.rb);
        }

        // A part's extents along a channel's axes.
        private static bool Extents(GameObject part, Channel c, out Vector3 lo, out Vector3 hi) {
            lo = Vector3.one * float.MaxValue;
            hi = Vector3.one * float.MinValue;
            if (part == null || !part.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) return false;
            var b = filter.sharedMesh.bounds;
            var m = part.transform.localToWorldMatrix;
            for (var k = 0; k < 8; k++) {
                var pt = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f)));
                var at = new Vector3(Vector3.Dot(pt, c.u), Vector3.Dot(pt, c.v), Vector3.Dot(pt, c.w));
                lo = Vector3.Min(lo, at);
                hi = Vector3.Max(hi, at);
            }
            return true;
        }

        // V2 (build 219, #63): a nut running inside the next channel guides it like a spacer does: stages held by bearings over
        // each other's edges, with only the lock nut of the last screw inside the neighbour, fell off the tower.
        internal static bool GuideNutsOff;   // tests
        private static bool GuideNut(GameObject part) => !GuideNutsOff && (part.GetComponent<SavedObject>()?.id ?? "").StartsWith("NUT");

        // Guides of one stage inside the other's channel at two places or more, 2"+ apart along it.
        private static bool Guided(Channel p, Channel q) {
            float first = float.MaxValue, last = float.MinValue;
            void Look(Channel channel, SimBody other) {
                foreach (var part in other.nodes) {
                    if (part == null || Hardware(part) && !GuideNut(part) || IsChannel(part.GetComponent<SavedObject>()?.id) || !Extents(part, channel, out var lo, out var hi)) continue;
                    if (hi.x < channel.u0 || lo.x > channel.u1 || Mathf.Min(hi.y, channel.v1) - Mathf.Max(lo.y, channel.v0) < 0.1f
                        || Mathf.Min(hi.z, channel.w1) - Mathf.Max(lo.z, channel.w0) < 0.1f) continue;
                    var middle = Vector3.Dot(part.transform.position, p.u);
                    first = Mathf.Min(first, middle);
                    last = Mathf.Max(last, middle);
                }
            }
            Look(p, q.body);
            Look(q, p.body);
            return last - first >= 2f;
        }

        // Where the two stages' own parts (spacers, standoffs, bearings, nuts) run into each other as q slides on p.
        private static void HardStops(Channel p, Channel q, ref float min, ref float max) {
            List<(Vector3 lo, Vector3 hi)> Boxes(SimBody body) {
                var boxes = new List<(Vector3, Vector3)>();
                foreach (var part in body.nodes)
                    if (part != null && part.GetComponent<Screw>() == null && !IsChannel(part.GetComponent<SavedObject>()?.id) && Extents(part, p, out var lo, out var hi)) boxes.Add((lo, hi));
                return boxes;
            }
            var fixedOnes = Boxes(p.body);
            foreach (var (lo, hi) in Boxes(q.body))
                foreach (var (at, to) in fixedOnes) {
                    if (Mathf.Min(hi.y, to.y) - Mathf.Max(lo.y, at.y) < 0.05f || Mathf.Min(hi.z, to.z) - Mathf.Max(lo.z, at.z) < 0.05f) continue;
                    if (at.x >= hi.x - 0.02f) max = Mathf.Min(max, Mathf.Max(0f, at.x - hi.x));
                    else if (lo.x >= to.x - 0.02f) min = Mathf.Max(min, Mathf.Min(0f, to.x - lo.x));
                }
        }

        // V2 (build 110): a rope running between a post on each of two interlocked stages (a cascade's standoffs) stops
        // them before the moving post comes level with the other. Past that the rope would pull it back (a rope can't
        // shorten further), and near it the rope pulls almost sideways, so its pull climbs without end: a winch at stall
        // put 100-200 lbf into a team's cascade ropes (they "broke") and shook the robot round. A real lift tops out
        // there too. The slide ends where the span is 60° from the slide (at least the posts' radii plus 0.02" short of
        // level): a joint limit, clean like the end of its travel. `moving` moves by t along u relative to `on`.
        // V2 (build 111): a rope tied on one stage, over a post on the next and down to the one after (continuous cascade
        // rigging) makes the two slides travel alike: the stage above rises on its stage as far as that one rises on its
        // own. So they stop together, at the shortest travel of any slide so tied. Each stopping alone, the carriage
        // reached its stop first and the winch drove the other stages on, stretching the ropes between the stops (100+
        // lbf locked in until they broke, or with the ropes' cap a slow creep up to the next stop).
        private void CascadeStops(Dictionary<(SimBody, SimBody), (Vector3 u, Vector3 at, float min, float max, GameObject pa, GameObject pb)> joints, Dictionary<SimBody, int> rank) {
            (SimBody, SimBody)? KeyOf(SimBody x, SimBody y) => joints.ContainsKey((x, y)) ? (x, y) : joints.ContainsKey((y, x)) ? (y, x) : ((SimBody, SimBody)?)null;
            // each joint's travel up: how far its upper stage may rise on its lower one, read and written in its own t
            bool Upright(Vector3 u) => Mathf.Abs(Vector3.Dot(u, Vector3.up)) > 0.5f;
            bool QUpper((SimBody, SimBody) k) => rank.TryGetValue(k.Item1, out var a) && rank.TryGetValue(k.Item2, out var b) && a > b;
            float Up((SimBody, SimBody) k) {
                var j = joints[k];
                var up = Vector3.Dot(j.u, Vector3.up) > 0f;
                return QUpper(k) ? (up ? j.max : -j.min) : (up ? -j.min : j.max);
            }
            void SetUp((SimBody, SimBody) k, float travel) {
                var j = joints[k];
                var up = Vector3.Dot(j.u, Vector3.up) > 0f;
                if (QUpper(k) == up) j.max = Mathf.Min(j.max, travel);
                else j.min = Mathf.Max(j.min, -travel);
                joints[k] = j;
            }
            var group = new Dictionary<(SimBody, SimBody), (SimBody, SimBody)>();
            (SimBody, SimBody) Root((SimBody, SimBody) k) {
                while (group.TryGetValue(k, out var up) && !up.Equals(k)) k = up;
                return k;
            }
            foreach (var k in joints.Keys) group[k] = k;
            foreach (var line in StringLine.All) {
                if (line == null || !line.gameObject.activeInHierarchy) continue;
                for (var i = 0; i + 2 < line.nodes.Count; i++) {
                    SimBody b0 = null, b1 = null, b2 = null;
                    var p0 = line.nodes[i].post?.part; var p1 = line.nodes[i + 1].post?.part; var p2 = line.nodes[i + 2].post?.part;
                    if (p0 == null || p1 == null || p2 == null || !bodyOf.TryGetValue(p0, out b0) || !bodyOf.TryGetValue(p1, out b1) || !bodyOf.TryGetValue(p2, out b2)) continue;
                    if (!rank.TryGetValue(b0, out var r0) || !rank.TryGetValue(b1, out var r1) || !rank.TryGetValue(b2, out var r2)) continue;
                    if (!(r0 < r1 && r1 < r2) && !(r0 > r1 && r1 > r2)) continue;   // (three stages in a row)
                    var k1 = KeyOf(b0, b1);
                    var k2 = KeyOf(b1, b2);
                    if (k1 == null || k2 == null || !Upright(joints[k1.Value].u) || !Upright(joints[k2.Value].u)) continue;
                    var a = Root(k1.Value);
                    var c = Root(k2.Value);
                    if (!a.Equals(c)) group[a] = c;
                }
            }
            foreach (var members in joints.Keys.ToList().GroupBy(Root)) {
                if (members.Count() < 2) continue;
                var travel = members.Min(Up);
                foreach (var k in members) SetUp(k, travel);
            }
        }

        internal static float RopeStopAngle = 60f;   // degrees from the slide (tests)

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
                    var stopAt = Mathf.Max(p.radius + q.radius + 0.02f, aside / Mathf.Tan(RopeStopAngle * Mathf.Deg2Rad));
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
