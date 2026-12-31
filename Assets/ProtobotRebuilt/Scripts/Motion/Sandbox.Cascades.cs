using System.Collections.Generic;
using System.Linq;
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
        // V2 (build 201, #39): any number of posts, two or more on one stage (continuous rigging runs over a stage's top post
        // and down to its bottom one): rb[i] / p[i] per post, the rope's rate summed per stage (`owners`, `of`).
        private class CascadeRope {
            public StringLine line;
            public Rigidbody[] rb;            // each post's stage, lower to upper
            public Vector3[] p;               // the posts, each in its stage's frame
            public Rigidbody[] owners;        // the stages, once each
            public int[] of;                  // each post's index in owners
            public float most;                // the rope's longest (as built plus its slack, inches)
            public float pull;                // last step's pull (N, for tests)
            public Vector3 slide;             // V2 (#58): a loop's slide, in its first stage's frame (zero: not a loop)
            // V2 (build 219): an end wound on the shaft that runs the lift's chain (its sprocket's, turning on the tower): the
            // drum's body, its axis in it, the shaft's turn last step, inches wound per radian, how much is on it and how far
            // the drum turned on with all of it off
            public Rigidbody drum, drumFrame;
            public Vector3 drumAxis, drumMark, frameMark;
            public float drumAngle, perRadian, wound, overrun, whole, winding;
            public string dbg;                // (tests: DebugStrings)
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
                sb.Append("cascade rope " + c.line.name + " length " + instance.Length(c).ToString("F2") + " of " + c.most.ToString("F2") + " pull " + (c.pull / (4.448f * Newton)).ToString("F1") + " lbf" + (c.dbg != null ? " || " + c.dbg : "") + "\n");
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

        // V2 (build 219): an end wound on a post something turns. The String tool winds an end on any shaft, so a lift's rope
        // tied to a plain shaft across the tower was a winch's: it wasn't coupled, and it ran off the shaft, which nothing holds
        // (a player's stages rose 8" of 12.5" and bounced on it). A shaft with no motor, ratchet or band on it is a post: tied.
        private readonly HashSet<Rigidbody> idleShafts = new();
        internal static bool IdleDrumsOff;   // tests: every wound end a winch, as before

        // V2 (build 219): shafts whose gears and chains carry a lift's stage on a zip-tied chain. A rope wound on one lets out or
        // takes in as the chain runs, so its stages move with the chain's: held like the cascade ropes. As stop walls it
        // fought the chain's push at the top and threw a player's stages up and down at 100 in/s.
        private readonly HashSet<Rigidbody> chainShafts = new();
        internal static bool ChainDrumsOff;   // tests: such a rope as stop walls, as before

        private void FindIdleShafts(List<Rotor> rotors) {
            idleShafts.Clear();
            chainShafts.Clear();
            if (IdleDrumsOff) return;
            var banded = new HashSet<GameObject>(ElasticBand.All.Where(b => b != null && b.gameObject.activeInHierarchy)
                                                 .SelectMany(b => b.posts.Select(p => p.part)).Where(p => p != null));
            var done = new HashSet<Rotor>();
            foreach (var first in rotors) {
                if (!done.Add(first)) continue;
                var system = GearTrain.SystemOf(first, rotors);
                foreach (var rotor in system.rotors) done.Add(rotor);
                if (!ChainDrumsOff && system.chains.Any(c => c.chain != null && TiesOn(c.chain).Any(t => bodyOf.TryGetValue(t.other.part, out var tied) && tied != main)))
                    foreach (var rotor in system.rotors)
                        if (bodyOf.TryGetValue(rotor.shaft, out var shaft) && shaft.rb != null) chainShafts.Add(shaft.rb);
                if (system.blocked != 0 || system.slips.Count > 0 || system.differentials.Count > 0 || system.rotors.Any(r => r.motors.Count > 0)) continue;
                foreach (var rotor in system.rotors)
                    if (bodyOf.TryGetValue(rotor.shaft, out var body) && body.rb != null && !body.nodes.Any(banded.Contains)) idleShafts.Add(body.rb);
            }
        }

        private bool WoundOn(StringNode node, Dictionary<SimBody, int> rank) =>
            node.spool && !(node.post?.part != null && bodyOf.TryGetValue(node.post.part, out var own) && (idleShafts.Contains(own.rb) || rank != null && rank.ContainsKey(own)));

        private float Length(CascadeRope c) {
            var length = 0f;
            for (var i = 0; i + 1 < c.p.Length; i++) length += Vector3.Distance(c.rb[i].transform.TransformPoint(c.p[i]), c.rb[i + 1].transform.TransformPoint(c.p[i + 1]));
            return length;
        }

        // From MakeInterlocks: ropes whose posts are on three or more stages in a row (lower to upper), every slide between
        // them upright. V2 (build 201, #39): any number of posts, a stage may hold more than one (one after the other):
        // a player's chain first stage with a continuous rope (tower top, stage 1's top, stage 2's bottom and top, stage
        // 3's bottom) had five posts, so it was left to the stop walls and its level first span shook the lift in place.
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
                if (line == null || !line.gameObject.activeInHierarchy || line.kind.IsChain || line.nodes.Count < 3) continue;
                if (line.nodes.Count != 3 && CascadeManyOff) continue;
                var n = line.nodes.Count;
                var b = new SimBody[n];
                var posts = new Vector3[n];
                var ok = true;
                var drum = -1;
                for (var i = 0; i < n && ok; i++) {
                    var post = line.nodes[i].post;
                    b[i] = PostBody(post);
                    ok = b[i] != null && b[i].rb != null && rank.ContainsKey(b[i]);
                    if (ok && WoundOn(line.nodes[i], rank)) {
                        ok = drum < 0 && bodyOf.TryGetValue(post.part, out var shaft) && chainShafts.Contains(shaft.rb);
                        drum = i;
                    }
                    if (ok) posts[i] = post.Center;
                }
                if (!ok) {
                    cascadeWhy += "no body:";
                    foreach (var nd in line.nodes) { var pb = PostBody(nd.post); cascadeWhy += " " + (nd.post?.part != null ? nd.post.part.name : "-") + (pb == null ? " none" : " m" + (pb.rb != null ? pb.rb.mass.ToString("F3") : "?") + " rank " + (rank.TryGetValue(pb, out var rk) ? rk.ToString() : "-")) + " drum " + StringUi.IsDrum(nd.post); }
                    cascadeWhy += "; ";
                    continue;
                }
                // lower to upper
                if (rank[b[0]] > rank[b[n - 1]]) {
                    System.Array.Reverse(b);
                    System.Array.Reverse(posts);
                }
                // the stages it visits, in order (posts one after the other on one stage count once): each a rank above the last
                var stages = new List<SimBody> { b[0] };
                for (var i = 1; i < n; i++) if (b[i] != stages[stages.Count - 1]) stages.Add(b[i]);
                cascadeWhy += "ranks " + string.Join(",", System.Array.ConvertAll(b, x => rank[x].ToString())) + " masses " + string.Join(",", System.Array.ConvertAll(b, x => x.rb.mass.ToString("F3"))) + "; ";
                if (stages.Count < 3) continue;
                // V2 (#58): or a rope that leaves a stage and comes back to it over the one on its slide (tied to the tower,
                // up over a pulley on the stage, down round another and back up to the tower). Its length hardly changes
                // as the stage moves, until a span lies level at either end of its travel: there it stops the stage, and
                // as stop walls the stage jumped about (98 lbf in the rope, the pulleys thrown round at 400 rad/s).
                var loop = !CascadeLoopsOff && new HashSet<SimBody>(stages).Count == 2 && Has(stages[0], stages[1]);
                var inRow = true;
                for (var i = 0; i + 1 < stages.Count && inRow; i++)
                    inRow = (loop || rank[stages[i]] < rank[stages[i + 1]]) && Has(stages[i], stages[i + 1]);
                if (!inRow) continue;
                var up = UpOf(stages[0], stages[1]);
                if (up.y < 0.7f) continue;
                for (var i = 1; i + 1 < stages.Count && inRow; i++) inRow = Vector3.Dot(up, UpOf(stages[i], stages[i + 1])) >= 0.99f;
                if (!inRow) continue;
                // only a rope with a span lying near level as built (more than 60° from the slides): straight up-and-down
                // ropes are held by their stop walls (Sandbox.Strings, build 111), which a winch's drum starts against
                // (coupled, a team's railless cascade stalled on its drum every other run)
                var level = false;
                for (var i = 0; i + 1 < n; i++) {
                    if (b[i] == b[i + 1]) continue;   // (along one stage: its length never changes)
                    var span = posts[i + 1] - posts[i];
                    if (span.sqrMagnitude > 1e-6f && Mathf.Abs(Vector3.Dot(span.normalized, up)) < 0.5f) level = true;
                }
                if (!level && !CascadeAll && !loop && drum < 0) continue;   // (a loop has no drum: the posts are all on the two stages)
                var c = new CascadeRope { line = line, rb = new Rigidbody[n], p = new Vector3[n], of = new int[n] };
                if (loop) c.slide = b[0].rb.transform.InverseTransformDirection(up);
                var owners = new List<Rigidbody>();
                for (var i = 0; i < n; i++) {
                    c.rb[i] = b[i].rb;
                    c.p[i] = b[i].rb.transform.InverseTransformPoint(posts[i]);
                    var k = owners.IndexOf(b[i].rb);
                    if (k < 0) { k = owners.Count; owners.Add(b[i].rb); }
                    c.of[i] = k;
                }
                c.owners = owners.ToArray();
                var path = StringLine.PathOf(line.nodes, line.kind, line.turns);
                var slack = path.Valid ? Mathf.Max(0f, line.length - path.tight) : 0f;
                c.most = Length(c) + slack;
                if (drum >= 0) {
                    var post = line.nodes[drum].post;
                    c.drum = bodyOf[post.part].rb;
                    var on = PostBody(post).rb;
                    var axis = post.Axis.normalized;
                    var mark = Perpendicular(axis);
                    c.drumAxis = c.drum.transform.InverseTransformDirection(axis);
                    c.drumMark = c.drum.transform.InverseTransformDirection(mark);
                    c.frameMark = on.transform.InverseTransformDirection(mark);
                    c.drumFrame = on;
                    var way = path.ways != null && path.ways.Length > drum && path.ways[drum] != 0 ? path.ways[drum] : 1;
                    c.perRadian = (post.radius + line.kind.PathRadius) * (drum == 0 ? -way : way);   // (as Sandbox.Strings winds: the point it leaves at stays, the drum turns)
                    c.wound = path.wound;
                    c.whole = c.most + c.wound;
                }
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
            foreach (var c in cascadeRopes) Wind(c);
            for (var pass = 0; pass < 4; pass++)
                for (var k1 = 0; k1 < cascadeRopes.Count; k1++) {
                    var c = cascadeRopes[k1];
                    if (System.Array.Exists(c.owners, r => r == null)) continue;
                    var n = c.p.Length;
                    var at = new Vector3[n];
                    for (var i = 0; i < n; i++) at[i] = c.rb[i].transform.TransformPoint(c.p[i]);
                    // the rope's rate: J·v, each post's J = (its span in's direction) − (its span out's), summed per stage
                    var j = new Vector3[c.owners.Length];
                    var rate = 0f;
                    var grown = -c.most;
                    // V2 (#58): a loop pulls only along its slide (the slide holds the stage sideways: pulled sideways as well by a
                    // span lying level, the two fought and the robot flipped over)
                    var slide = c.slide != Vector3.zero ? c.rb[0].transform.TransformDirection(c.slide).normalized : Vector3.zero;
                    for (var i = 0; i < n; i++) {
                        var ji = Vector3.zero;
                        if (i > 0) ji += (at[i] - at[i - 1]).normalized;
                        if (i + 1 < n) { ji -= (at[i + 1] - at[i]).normalized; grown += Vector3.Distance(at[i], at[i + 1]); }
                        if (slide != Vector3.zero) ji = Vector3.Project(ji, slide);
                        j[c.of[i]] += ji;
                        rate += Vector3.Dot(ji, c.rb[i].GetPointVelocity(at[i]));
                    }
                    rate += c.winding;   // V2 (build 219): what the drum takes in shortens it
                    var denominator = 0f;
                    var light = float.MaxValue;
                    for (var k = 0; k < c.owners.Length; k++) {
                        denominator += j[k].sqrMagnitude / Mass(c.owners[k]);
                        light = Mathf.Min(light, Mass(c.owners[k]));
                    }
                    if (denominator <= 1e-9f) continue;
                    // springy, as rope stretches (RopeStiffness, damped on the lightest stage: build 111 found rigid ropes on
                    // interlocked stages deadlock a winch's drum ~1 run in 3), as a soft constraint (spring k, damper d):
                    // slack: only as far as the slack
                    float lambda;
                    var h = Time.fixedDeltaTime;
                    if (grown > 0f && !CascadeRigid) {
                        var k = RopeStiffness * 4.448f * Newton;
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
                    if (DebugStrings && pass == 0) c.dbg = "grown " + grown.ToString("F3") + " rate " + rate.ToString("F2") + " den " + denominator.ToString("F3") + " j " + string.Join(" ", System.Array.ConvertAll(j, x => x.ToString("F2"))) + " v " + string.Join(" ", System.Array.ConvertAll(c.owners, o => o.linearVelocity.ToString("F2"))) + " lambda " + lambda.ToString("F3");
                    if (lambda == 0f) continue;
                    for (var k = 0; k < c.owners.Length; k++)
                        if (!c.owners[k].isKinematic) c.owners[k].linearVelocity += j[k] * (lambda / Mass(c.owners[k]));
                }
            for (var k = 0; k < cascadeRopes.Count; k++) cascadeRopes[k].pull = -total[k] / Time.fixedDeltaTime;
        }

        // V2 (build 219): how far a rope's drum really turned since the last step (its speed here still has the motors' push in it).
        private void Wind(CascadeRope c) {
            if (c.drum == null || c.drumFrame == null) return;
            var axis = c.drum.transform.TransformDirection(c.drumAxis);
            var angle = Vector3.SignedAngle(c.drumFrame.transform.TransformDirection(c.frameMark), Vector3.ProjectOnPlane(c.drum.transform.TransformDirection(c.drumMark), axis), axis) * Mathf.Deg2Rad;
            var turned = Mathf.DeltaAngle(c.drumAngle * Mathf.Rad2Deg, angle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            c.drumAngle = angle;
            var before = c.wound;
            var on = c.wound - c.overrun + c.perRadian * turned;
            c.wound = Mathf.Max(0f, on);
            c.overrun = Mathf.Max(0f, -on);
            c.winding = (c.wound - before) / Time.fixedDeltaTime;
            c.most = c.whole - c.wound;
            if (Mathf.Abs(c.perRadian) > 1e-4f) c.line.simTurns = c.wound / (2f * Mathf.PI * Mathf.Abs(c.perRadian));
        }

        private static float Mass(Rigidbody rb) => rb.isKinematic ? 1e6f : Mathf.Max(rb.mass, 1e-4f);

        internal static float CascadePull = 0.2f;
        internal static bool CascadeAll;     // tests: every cascade rope coupled, level spans or not
        internal static bool CascadeRigid;   // tests: the ropes rigid (no spring)
        internal static bool CascadeLoopsOff; // tests (#58): ropes going out and back between two stages as stop walls, as before
        internal static bool CascadeManyOff; // tests (build 201): only three-post ropes coupled, as before   // share of a grown rope's excess pulled back per step
    }
}
