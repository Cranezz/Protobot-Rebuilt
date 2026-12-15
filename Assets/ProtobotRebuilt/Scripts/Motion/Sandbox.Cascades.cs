using System.Collections.Generic;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 189): a cascade's rope that runs from one stage, over a post on the next and to the one after (three posts on
    // three interlocked stages in a row) doesn't stretch: it keeps the two slides moving together (as far as the middle
    // stage rises on the lower one, the upper one rises on the middle one, 1:1 or the other way round as rigged), held as
    // one constraint on the slides' speeds each step, like the meshed gears' couplings. As stop walls on each post
    // (Sandbox.Strings) a lift drawn down, with the rope's first span lying level (a player's chain-driven cascade), needed
    // huge corrections for its first inch of travel and shook: bodies at 80-300 in/s, the robot walked across the floor.
    // A rope only pulls: its length can't grow past what it is (plus its slack), it can shorten (the stage pushed up).
    public partial class Sandbox {
        private class CascadeRope {
            public StringLine line;
            public Rigidbody b0, b1, b2;      // lower, middle, upper stage
            public Vector3 p0, p1, p2;        // the posts, each in its stage's frame
            public float most;                // the rope's longest (as built plus its slack, inches)
            public float pull;                // last step's pull (N, for tests)
        }

        private readonly List<CascadeRope> cascadeRopes = new();
        private string cascadeWhy = "";
        private readonly HashSet<StringLine> coupledLines = new();
        internal static bool CascadeRopesOff;   // tests: the ropes as stop walls, as before

        /// <summary>V2 (build 189): the cascade ropes held as couplings (tests).</summary>
        public static string CascadeRopesText() {
            if (instance == null) return "";
            var sb = new System.Text.StringBuilder(instance.cascadeWhy + "\n");
            foreach (var c in instance.cascadeRopes)
                sb.Append("cascade rope " + c.line.name + " length " + instance.Length(c).ToString("F2") + " of " + c.most.ToString("F2") + " pull " + (c.pull / (4.448f * Newton)).ToString("F1") + " lbf\n");
            return sb.ToString();
        }

        // V2 (build 189): the body a rope post is held by: a pulley's or sprocket's own body, or the body it turns on when
        // the post is its axle (a rope tied at the top idler of a chain lift's tower is the tower's).
        private SimBody PostBody(BandPost post) {
            if (post?.part == null || !bodyOf.TryGetValue(post.part, out var body)) return null;
            if (body.rb == null) return body;
            var axle = TurnsOn(body.rb, post.Center);
            if (axle == null) return body;
            foreach (var other in bodies) if (other.rb == axle) return other;
            return body;
        }

        private float Length(CascadeRope c) {
            var a = c.b0.transform.TransformPoint(c.p0);
            var b = c.b1.transform.TransformPoint(c.p1);
            var d = c.b2.transform.TransformPoint(c.p2);
            return Vector3.Distance(a, b) + Vector3.Distance(b, d);
        }

        // From MakeInterlocks: three-post ropes whose posts are on three stages in a row, both slides upright.
        private void MakeCascadeRopes(Dictionary<(SimBody, SimBody), (Vector3 u, Vector3 at, float min, float max, GameObject pa, GameObject pb)> joints, Dictionary<SimBody, int> rank) {
            cascadeRopes.Clear();
            cascadeWhy = "";
            coupledLines.Clear();
            if (CascadeRopesOff) return;
            bool Has(SimBody x, SimBody y) => joints.ContainsKey((x, y)) || joints.ContainsKey((y, x));
            Vector3 UpOf(SimBody x, SimBody y) {
                var u = joints.TryGetValue((x, y), out var j) ? j.u : joints[(y, x)].u;
                return u.y >= 0f ? u : -u;
            }
            foreach (var line in StringLine.All) {
                if (line == null || !line.gameObject.activeInHierarchy || line.kind.IsChain || line.nodes.Count != 3) continue;
                var b = new SimBody[3];
                var posts = new Vector3[3];
                var ok = true;
                for (var i = 0; i < 3 && ok; i++) {
                    var post = line.nodes[i].post;
                    b[i] = PostBody(post);
                    ok = b[i] != null && b[i].rb != null && rank.ContainsKey(b[i]) && !line.nodes[i].spool;
                    if (ok) posts[i] = post.Center;
                }
                if (!ok) {
                    cascadeWhy += "no body:";
                    foreach (var nd in line.nodes) { var pb = PostBody(nd.post); cascadeWhy += " " + (nd.post?.part != null ? nd.post.part.name : "-") + (pb == null ? " none" : " m" + (pb.rb != null ? pb.rb.mass.ToString("F3") : "?") + " rank " + (rank.TryGetValue(pb, out var rk) ? rk.ToString() : "-")) + " drum " + StringUi.IsDrum(nd.post); }
                    cascadeWhy += "; ";
                    continue;
                }
                // lower to upper
                if (rank[b[0]] > rank[b[2]]) {
                    (b[0], b[2]) = (b[2], b[0]);
                    (posts[0], posts[2]) = (posts[2], posts[0]);
                }
                cascadeWhy += "ranks " + rank[b[0]] + "," + rank[b[1]] + "," + rank[b[2]] + " masses " + b[0].rb.mass.ToString("F3") + "," + b[1].rb.mass.ToString("F3") + "," + b[2].rb.mass.ToString("F3") + " joined " + Has(b[0], b[1]) + "," + Has(b[1], b[2]) + "; ";
                if (!(rank[b[0]] < rank[b[1]] && rank[b[1]] < rank[b[2]]) || !Has(b[0], b[1]) || !Has(b[1], b[2])) continue;
                var up = UpOf(b[0], b[1]);
                if (up.y < 0.7f || Vector3.Dot(up, UpOf(b[1], b[2])) < 0.99f) continue;
                // only a rope with a span lying near level as built (more than 60° from the slides): straight up-and-down
                // ropes are held by their stop walls (Sandbox.Strings, build 111), which a winch's drum starts against
                // (coupled, a team's railless cascade stalled on its drum every other run)
                var level = false;
                for (var i = 0; i < 2; i++) {
                    var span = posts[i + 1] - posts[i];
                    if (span.sqrMagnitude > 1e-6f && Mathf.Abs(Vector3.Dot(span.normalized, up)) < 0.5f) level = true;
                }
                if (!level && !CascadeAll) continue;
                var c = new CascadeRope {
                    line = line, b0 = b[0].rb, b1 = b[1].rb, b2 = b[2].rb,
                    p0 = b[0].rb.transform.InverseTransformPoint(posts[0]),
                    p1 = b[1].rb.transform.InverseTransformPoint(posts[1]),
                    p2 = b[2].rb.transform.InverseTransformPoint(posts[2]),
                };
                var path = StringLine.PathOf(line.nodes, line.kind, line.turns);
                var slack = path.Valid ? Mathf.Max(0f, line.length - path.tight) : 0f;
                c.most = Length(c) + slack;
                cascadeWhy += "coupled " + line.name + " most " + c.most.ToString("F2") + "; ";
                cascadeRopes.Add(c);
                coupledLines.Add(line);
            }
        }

        // Each step, before the physics: the stages' speeds along the slides so the ropes' lengths don't grow (a few passes:
        // ropes share stages), and a length grown past the rope pulled back.
        private void CoupleCascades() {
            if (cascadeRopes.Count == 0) return;
            var total = new float[cascadeRopes.Count];
            for (var pass = 0; pass < 4; pass++)
                for (var k1 = 0; k1 < cascadeRopes.Count; k1++) {
                    var c = cascadeRopes[k1];
                    if (c.b0 == null || c.b1 == null || c.b2 == null) continue;
                    var a = c.b0.transform.TransformPoint(c.p0);
                    var b = c.b1.transform.TransformPoint(c.p1);
                    var d = c.b2.transform.TransformPoint(c.p2);
                    var u01 = (b - a).normalized;
                    var u12 = (d - b).normalized;
                    var grown = Vector3.Distance(a, b) + Vector3.Distance(b, d) - c.most;
                    // the rope's rate: J·v with J = (−u01, u01 − u12, u12) for the three stages' points
                    Vector3 j0 = -u01, j1 = u01 - u12, j2 = u12;
                    var rate = Vector3.Dot(j0, c.b0.GetPointVelocity(a)) + Vector3.Dot(j1, c.b1.GetPointVelocity(b)) + Vector3.Dot(j2, c.b2.GetPointVelocity(d));
                    var denominator = j0.sqrMagnitude / Mass(c.b0) + j1.sqrMagnitude / Mass(c.b1) + j2.sqrMagnitude / Mass(c.b2);
                    if (denominator <= 1e-9f) continue;
                    // springy, as rope stretches (RopeStiffness, damped on the lightest stage: build 111 found rigid ropes on
                    // interlocked stages deadlock a winch's drum ~1 run in 3), as a soft constraint (spring k, damper d):
                    // slack: only as far as the slack
                    float lambda;
                    var h = Time.fixedDeltaTime;
                    if (grown > 0f && !CascadeRigid) {
                        var k = RopeStiffness * 4.448f * Newton;
                        var light = Mathf.Min(Mass(c.b0), Mathf.Min(Mass(c.b1), Mass(c.b2)));
                        var damp = RopeDamping * 2f * Mathf.Sqrt(k * light);
                        var gamma = 1f / (h * (damp + h * k));
                        var beta = h * k / (damp + h * k);
                        lambda = -(rate + beta / h * grown + gamma * total[k1]) / (denominator + gamma);
                    }
                    else lambda = -(rate + (grown > 0f ? CascadePull * grown / h : grown / h)) / denominator;
                    // a rope only pulls: the impulses so far this step stay shortening it
                    var before = total[k1];
                    total[k1] = Mathf.Min(0f, before + lambda);
                    lambda = total[k1] - before;
                    if (lambda == 0f) continue;
                    if (!c.b0.isKinematic) c.b0.linearVelocity += j0 * (lambda / Mass(c.b0));
                    if (!c.b1.isKinematic) c.b1.linearVelocity += j1 * (lambda / Mass(c.b1));
                    if (!c.b2.isKinematic) c.b2.linearVelocity += j2 * (lambda / Mass(c.b2));
                }
            for (var k = 0; k < cascadeRopes.Count; k++) cascadeRopes[k].pull = -total[k] / Time.fixedDeltaTime;
        }

        private static float Mass(Rigidbody rb) => rb.isKinematic ? 1e6f : Mathf.Max(rb.mass, 1e-4f);

        internal static float CascadePull = 0.2f;
        internal static bool CascadeAll;     // tests: every cascade rope coupled, level spans or not
        internal static bool CascadeRigid;   // tests: the ropes rigid (no spring)   // share of a grown rope's excess pulled back per step
    }
}
