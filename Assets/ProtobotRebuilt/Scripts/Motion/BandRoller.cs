using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Interface;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 162, the user's ask): a rubber band roller, as teams make intakes: two sprockets on one shaft, a rubber
    // band hooked into a gap between the teeth of one, stretched along to a gap of the other and hooked there, and so
    // on round them (in every gap, every other one...), so the bands make a soft cylinder. Twist: each band goes to a
    // gap so many teeth on round the far sprocket, so the bands lean and the roller has a twist to it (an hourglass of
    // straight bands, like a helix).
    // A part "BNDR-<band kind>" with no model: its bands are drawn round its two sprockets wherever they are (it follows
    // them; they turn it with the shaft, in the simulation too, where they grip game pieces). Saved as
    // "roller:kind|every|twist|bx,by,bz" (b = the far sprocket's middle in the first one's space; the part sits on the
    // first one's middle).
    public class BandRoller : MonoBehaviour {
        public ElasticKind kind;
        public int every = 2;    // a band in every Nth gap of the first sprocket
        public int twist;        // teeth round the far sprocket each band goes on (0: straight across)
        public GameObject a, b;  // the two sprockets
        private Vector3 bLocal;

        public static readonly List<BandRoller> All = new();
        public Plan Shape { get; private set; }

        private Mesh mesh;
        private MeshCollider hit;
        private string parsedToken;
        private Matrix4x4 seenA, seenB;
        private string seenKey;
        private int retryFrame;

        private void Awake() {
            All.Add(this);
            mesh = new Mesh { name = "Band roller" };
            GetComponent<MeshFilter>().sharedMesh = mesh;
            var child = transform.Find("Bands");
            if (child == null) {
                child = new GameObject("Bands") { layer = gameObject.layer }.transform;
                child.SetParent(transform, false);
            }
            child.gameObject.GetOrAdd<SelectAs>().target = gameObject;
            hit = child.gameObject.GetOrAdd<MeshCollider>();
            hit.sharedMesh = null;
        }

        private void OnDestroy() {
            All.Remove(this);
            if (mesh != null) Destroy(mesh);
        }

        // ------------------------------------------------------------------ a sprocket's rim

        /// <summary>A sprocket's teeth: middle (in the plane of its teeth), axle, the way to a tooth's tip, teeth,
        /// radius at the bottom of a gap, and its rim's faces along the axle (from the middle).</summary>
        public class Rim {
            public GameObject part;
            public Vector3 center, axis, tip;
            public int teeth;
            public float root, tipRadius, lo, hi, pitch;
            public Vector3 Gap(float angle) => Quaternion.AngleAxis(angle * Mathf.Rad2Deg, axis) * tip;
            public float GapAngle(int i) => Mathf.PI / teeth + 2f * Mathf.PI * i / teeth;
        }

        private static readonly Dictionary<(Mesh, int), (float root, float tip, float lo, float hi)> Profiles = new();

        public static Rim RimOf(GameObject sprocket) {
            var family = ChainFamily.ForSprocket(sprocket);
            if (family == null) return null;
            var teeth = GearTrain.Teeth(sprocket, out _);
            if (teeth < 3) return null;
            var (center, axis, tip) = ChainLoop.SprocketTeeth(sprocket);
            var t = sprocket.transform;
            var scale = Mathf.Abs(t.lossyScale.x);
            var pitchR = family.PitchRadius(teeth);
            var rim = new Rim { part = sprocket, center = center, axis = axis.normalized, tip = tip.normalized, teeth = teeth, pitch = family.pitch,
                                root = pitchR - 0.3f * family.pitch, tipRadius = pitchR + 0.3f * family.pitch, lo = -0.06f, hi = 0.06f };
            if (!sprocket.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null || !filter.sharedMesh.isReadable) return rim;
            var m = filter.sharedMesh;
            if (!Profiles.TryGetValue((m, teeth), out var profile)) {
                // In the mesh's space: round the axle through the teeth's middle, the outline's highest point in each
                // eighth of a tooth; the lowest of those is the bottom of a gap. The rim's points give its faces.
                var localCenter = t.InverseTransformPoint(center);
                var localAxis = t.InverseTransformDirection(axis).normalized;
                var localTip = Vector3.ProjectOnPlane(t.InverseTransformDirection(tip), localAxis).normalized;
                var side = Vector3.Cross(localAxis, localTip);
                var vertices = m.vertices;
                var most = 0f;
                foreach (var v in vertices) most = Mathf.Max(most, Vector3.ProjectOnPlane(v - localCenter, localAxis).magnitude);
                var bins = teeth * 8;
                var high = new float[bins];
                float lo = float.MaxValue, hi = float.MinValue;
                foreach (var v in vertices) {
                    var d = v - localCenter;
                    var radial = Vector3.ProjectOnPlane(d, localAxis);
                    var r = radial.magnitude;
                    if (r < most * 0.6f) continue;
                    var angle = Mathf.Atan2(Vector3.Dot(radial, side), Vector3.Dot(radial, localTip));
                    var bin = Mathf.Clamp((int)((angle + Mathf.PI) / (2f * Mathf.PI) * bins), 0, bins - 1);
                    if (r > high[bin]) high[bin] = r;
                    if (r > most * 0.85f) {
                        var along = Vector3.Dot(d, localAxis);
                        lo = Mathf.Min(lo, along);
                        hi = Mathf.Max(hi, along);
                    }
                }
                var root = most;
                foreach (var h in high) if (h > 0f && h < root) root = h;
                profile = (root, most, lo <= hi ? lo : -0.06f, lo <= hi ? hi : 0.06f);
                Profiles[(m, teeth)] = profile;
            }
            rim.tipRadius = profile.tip * scale;
            rim.root = Mathf.Clamp(profile.root * scale, pitchR - 0.6f * family.pitch, pitchR - 0.05f * family.pitch);
            rim.lo = profile.lo * scale;
            rim.hi = profile.hi * scale;
            return rim;
        }

        /// <summary>Whether two sprockets turn on one line (one shaft), and how far apart along it.</summary>
        public static bool OneLine(Rim x, Rim y, out float apart) {
            apart = 0f;
            if (x == null || y == null || x.part == y.part) return false;
            if (Mathf.Abs(Vector3.Dot(x.axis, y.axis)) < 0.98f) return false;
            var d = y.center - x.center;
            apart = Mathf.Abs(Vector3.Dot(d, x.axis));
            return Vector3.ProjectOnPlane(d, x.axis).magnitude < 0.12f && apart > 0.15f && apart <= MaxApart;
        }

        public const float MaxApart = 14f;
        private const float Hook = 0.14f;   // how far down a sprocket's outer face a band's end wraps

        /// <summary>The sprockets on the same shaft line as this one (nearest first).</summary>
        public static List<Rim> Partners(Rim x) {
            var list = new List<(Rim, float)>();
            if (x == null) return new List<Rim>();
            foreach (var (part, _, _, center, axis) in ChainLoop.AllSprockets()) {
                if (part == null || part == x.part || !part.activeInHierarchy) continue;
                if (Mathf.Abs(Vector3.Dot(axis, x.axis)) < 0.98f || Vector3.ProjectOnPlane(center - x.center, x.axis).magnitude > 0.2f) continue;
                var y = RimOf(part);
                if (OneLine(x, y, out var apart)) list.Add((y, apart));
            }
            return list.OrderBy(e => e.Item2).Select(e => e.Item1).ToList();
        }

        // ------------------------------------------------------------------ the bands

        public class Plan {
            public bool Valid => problem == null && bands.Count > 0;
            public string problem;
            public ElasticKind kind;
            public readonly List<List<Vector3>> bands = new();   // each band's line, outer hook to outer hook
            public readonly List<List<Vector3>> outward = new(); // the way out from the axle at each point
            public readonly List<(Vector3 from, Vector3 to)> spans = new();   // the stretched part between the sprockets
            public float strand;      // one strand's length (half the stretched loop), inches
            public float Stretch => kind == null || kind.flat <= 0f ? 1f : strand / kind.flat;
            public float Pull => 2f * kind.Tension(Stretch);   // one band's pull along the roller, lbf
            public int Count => bands.Count;
        }

        /// <summary>The bands round two sprockets: one every so many gaps of the first, each to the gap of the second
        /// nearest it, then twist teeth on.</summary>
        public static Plan PlanOf(Rim x, Rim y, ElasticKind kind, int every, int twist) {
            var plan = new Plan { kind = kind };
            if (x == null || y == null) {
                plan.problem = "Pick two sprockets";
                return plan;
            }
            if (!OneLine(x, y, out _)) {
                plan.problem = "The two sprockets must be on one shaft, up to " + Inch.Format(MaxApart) + " apart";
                return plan;
            }
            var n = (Vector3.Dot(y.center - x.center, x.axis) >= 0f ? 1f : -1f) * x.axis;   // first toward second
            // each rim's outer face (away from the other) and inner face
            float sx = Vector3.Dot(x.axis, n);
            float sy = Vector3.Dot(y.axis, n);
            var xOut = x.center + x.axis * (sx > 0f ? x.lo : x.hi);
            var xIn = x.center + x.axis * (sx > 0f ? x.hi : x.lo);
            var yIn = y.center + y.axis * (sy > 0f ? y.lo : y.hi);
            var yOut = y.center + y.axis * (sy > 0f ? y.hi : y.lo);
            var u = x.tip;
            var v = Vector3.Cross(n, u);
            float AngleIn(Vector3 dir) => Mathf.Atan2(Vector3.Dot(dir, v), Vector3.Dot(dir, u));
            var yStep = 2f * Mathf.PI / y.teeth;
            var y0 = AngleIn(y.Gap(y.GapAngle(0)));   // the second's first gap, measured round n from the first's tip
            // (the gaps are the same set either way round, so which way a sprocket faces doesn't matter)
            every = Mathf.Clamp(every, 1, Mathf.Max(1, x.teeth / 2));
            var count = x.teeth / every;
            var strand = 0f;
            for (var k = 0; k < count; k++) {
                var ax = x.GapAngle(k * every);   // round n
                var gx = Quaternion.AngleAxis(ax * Mathf.Rad2Deg, n) * u;
                var j = Mathf.Round(Mathf.DeltaAngle(y0 * Mathf.Rad2Deg, ax * Mathf.Rad2Deg) * Mathf.Deg2Rad / yStep) + twist;
                var ay = y0 + j * yStep;
                var gy = Quaternion.AngleAxis(ay * Mathf.Rad2Deg, n) * u;
                var p0 = xOut + gx * (x.root - Hook);
                var p1 = xOut + gx * x.root;
                var p2 = xIn + gx * x.root;
                var p3 = yIn + gy * y.root;
                var p4 = yOut + gy * y.root;
                var p5 = yOut + gy * (y.root - Hook);
                var line = new List<Vector3> { p0, p1, p2 };
                const int Steps = 12;
                for (var s = 1; s < Steps; s++) line.Add(Vector3.Lerp(p2, p3, s / (float)Steps));
                line.AddRange(new[] { p3, p4, p5 });
                var outs = new List<Vector3>();
                for (var i = 0; i < line.Count; i++) {
                    var o = Vector3.ProjectOnPlane(line[i] - x.center, n);
                    outs.Add(o.sqrMagnitude > 1e-8f ? o.normalized : gx);
                }
                // the hooks lie on the outer faces: their "out" is along the axle, away from the roller
                outs[0] = outs[1] = -n;
                outs[^1] = outs[^2] = n;
                plan.bands.Add(line);
                plan.outward.Add(outs);
                plan.spans.Add((p2, p3));
                if (k == 0) strand = Hook + Vector3.Distance(p1, p2) + Vector3.Distance(p2, p3) + Vector3.Distance(p3, p4) + Hook;
            }
            plan.strand = strand;
            if (plan.Stretch > kind.maxStretch) plan.problem = "Too far for a " + kind.shortName + ": stretched " + plan.Stretch.ToString("0.0", CultureInfo.InvariantCulture)
                                                               + "x (it snaps past " + kind.maxStretch.ToString("0", CultureInfo.InvariantCulture) + "x): use a longer band";
            return plan;
        }

        /// <summary>The bands as flat strips (each band's two strands lie on each other), into a mesh around origin.</summary>
        public static void BuildMesh(Mesh m, Plan plan, Vector3 origin, float pitch) {
            m.Clear();
            if (plan == null || plan.bands.Count == 0) return;
            var width = Mathf.Max(0.05f, Mathf.Min(plan.kind.width, pitch * 0.6f));
            var thick = Mathf.Max(0.03f, plan.kind.thick * 2f);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            for (var b = 0; b < plan.bands.Count; b++) {
                var line = plan.bands[b];
                var outs = plan.outward[b];
                var corners = new Vector3[line.Count][];
                for (var i = 0; i < line.Count; i++) {
                    var tangent = i == 0 ? line[1] - line[0] : i == line.Count - 1 ? line[i] - line[i - 1] : line[i + 1] - line[i - 1];
                    var o = Vector3.ProjectOnPlane(outs[i], tangent).normalized;
                    if (o.sqrMagnitude < 1e-6f) o = outs[i];
                    var side = Vector3.Cross(tangent, o).normalized * (width / 2f);
                    var up = o * (thick / 2f);
                    var p = line[i] - origin + o * (thick / 2f);   // it lies on the rim, not in it
                    corners[i] = new[] { p - side - up, p + side - up, p + side + up, p - side + up };
                }
                for (var i = 0; i + 1 < line.Count; i++) {
                    for (var f = 0; f < 4; f++) {
                        var c0 = corners[i][f];
                        var c1 = corners[i][(f + 1) % 4];
                        var d0 = corners[i + 1][f];
                        var d1 = corners[i + 1][(f + 1) % 4];
                        var normal = Vector3.Cross(d0 - c0, c1 - c0).normalized;
                        var at = vertices.Count;
                        vertices.AddRange(new[] { c0, c1, d1, d0 });
                        normals.AddRange(new[] { normal, normal, normal, normal });
                        triangles.AddRange(new[] { at, at + 1, at + 2, at, at + 2, at + 3 });
                    }
                }
                // ends closed
                foreach (var (i, flip) in new[] { (0, true), (line.Count - 1, false) }) {
                    var c = corners[i];
                    var normal = Vector3.Cross(c[1] - c[0], c[2] - c[0]).normalized * (flip ? -1f : 1f);
                    var at = vertices.Count;
                    vertices.AddRange(c);
                    normals.AddRange(new[] { normal, normal, normal, normal });
                    if (flip) triangles.AddRange(new[] { at, at + 2, at + 1, at, at + 3, at + 2 });
                    else triangles.AddRange(new[] { at, at + 1, at + 2, at, at + 2, at + 3 });
                }
            }
            m.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(vertices);
            m.SetNormals(normals);
            m.SetTriangles(triangles, 0);
            m.RecalculateBounds();
        }

        // ------------------------------------------------------------------ saving

        private static string F(float f) => f.ToString("0.####", CultureInfo.InvariantCulture);

        public string Token() => kind.key + "|" + every + "|" + twist + "|" + F(bLocal.x) + "," + F(bLocal.y) + "," + F(bLocal.z);

        /// <summary>Puts it round these two sprockets, then saves it.</summary>
        public void Set(GameObject first, GameObject second, ElasticKind newKind, int newEvery, int newTwist) {
            a = first;
            b = second;
            UseKind(newKind);
            every = Mathf.Max(1, newEvery);
            twist = newTwist;
            var x = RimOf(a);
            var y = RimOf(b);
            if (x != null && y != null) {
                transform.SetPositionAndRotation(x.center, Quaternion.identity);
                bLocal = a.transform.InverseTransformPoint(y.center);
            }
            Save();
            Refresh(true);
        }

        public void Change(ElasticKind newKind, int newEvery, int newTwist) {
            UseKind(newKind);
            every = Mathf.Max(1, newEvery);
            twist = newTwist;
            Save();
            Refresh(true);
        }

        private void Save() {
            var token = Token();
            Dynamics.SetToken(gameObject, "roller", token);
            parsedToken = token;
        }

        private void UseKind(ElasticKind k) {
            kind = k ?? ElasticKind.Of("V32");
            var saved = GetComponent<SavedObject>();
            if (saved != null && saved.id != "BNDR-" + kind.key) saved.id = "BNDR-" + kind.key;
            if (TryGetComponent(out MeshRenderer r)) r.sharedMaterial = BandRollerPartGenerator.MaterialOf(kind);
            NameIt();
        }

        private void NameIt() {
            if (!TryGetComponent(out Parts_List.PartName partName) || kind == null) return;
            var count = Shape != null && Shape.Count > 0 ? Shape.Count : 0;
            partName.name = "Rubber band roller (" + kind.shortName + ")";
            partName.weightInGrams = Mathf.Max(1, count) * BandGrams(kind);
        }

        /// <summary>One band's weight: its loop's rubber.</summary>
        public static float BandGrams(ElasticKind k) => k.NaturalLoop * k.width * k.thick * 16.387f * k.density;

        private void Load(string token) {
            parsedToken = token;
            var f = token.Split('|');
            if (f.Length < 4) return;
            UseKind(ElasticKind.Of(f[0]));
            int.TryParse(f[1], out every);
            int.TryParse(f[2], out twist);
            var c = f[3].Split(',');
            if (c.Length == 3) bLocal = new Vector3(P(c[0]), P(c[1]), P(c[2]));
            a = b = null;
            Attach();
        }

        private static float P(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0f;

        // Its sprockets by place: the first at its own middle, the second where it was in the first's space.
        private void Attach() {
            a = Nearest(transform.position, null);
            b = a != null ? Nearest(a.transform.TransformPoint(bLocal), a) : null;
            seenKey = null;
        }

        private static GameObject Nearest(Vector3 at, GameObject not) {
            GameObject best = null;
            var bestDistance = 0.12f;
            foreach (var (part, _, _, center, _) in ChainLoop.AllSprockets()) {
                if (part == null || part == not || !part.activeInHierarchy) continue;
                var d = Vector3.Distance(center, at);
                if (d < bestDistance) {
                    bestDistance = d;
                    best = part;
                }
            }
            return best;
        }

        // ------------------------------------------------------------------ following its sprockets

        private void LateUpdate() {
            var token = Dynamics.Token(gameObject, "roller");
            if (token == null) return;
            if (token != parsedToken) Load(token);
            var lost = a == null || b == null || a.IsDeleted() || b.IsDeleted() || !a.activeInHierarchy || !b.activeInHierarchy;
            if (lost) {
                if (Time.frameCount >= retryFrame) {
                    retryFrame = Time.frameCount + 30;
                    if (a == null || a.IsDeleted()) Attach();
                    else b = Nearest(a.transform.TransformPoint(bLocal), a);
                }
                if (a == null || b == null || a.IsDeleted() || b.IsDeleted()) {
                    if (mesh.vertexCount > 0) {
                        mesh.Clear();
                        hit.sharedMesh = null;
                    }
                    return;
                }
            }
            Refresh(false);
        }

        /// <summary>Redraws it round its sprockets (in the simulation, where they are now).</summary>
        public void Refresh(bool force) {
            if (a == null || b == null) return;
            var running = Sandbox.Running && Sandbox.Simulated(a);
            var key = kind.key + every + "|" + twist;
            if (!force && !running && key == seenKey && a.transform.localToWorldMatrix == seenA && b.transform.localToWorldMatrix == seenB) return;
            seenKey = key;
            seenA = a.transform.localToWorldMatrix;
            seenB = b.transform.localToWorldMatrix;
            var x = RimOf(a);
            var y = RimOf(b);
            Shape = PlanOf(x, y, kind, every, twist);
            if (Shape.bands.Count == 0) {
                mesh.Clear();
                hit.sharedMesh = null;
                return;
            }
            if (!running) transform.SetPositionAndRotation(x.center, Quaternion.identity);
            else {
                // in the simulation: each band's points carried by the sprocket they're on
                for (var i = 0; i < Shape.bands.Count; i++) {
                    var line = Shape.bands[i];
                    var outs = Shape.outward[i];
                    var half = line.Count / 2;
                    for (var p = 0; p < line.Count; p++) {
                        var part = p < half ? a : b;
                        line[p] = Sandbox.SimPoint(part, line[p]);
                        outs[p] = Sandbox.SimDirection(part, outs[p]);
                    }
                }
                transform.SetPositionAndRotation(Sandbox.SimPoint(a, x.center), Quaternion.identity);
            }
            BuildMesh(mesh, Shape, transform.position, Mathf.Min(x.pitch, y.pitch));
            if (!running) {
                hit.sharedMesh = null;
                hit.sharedMesh = mesh;
            }
            NameIt();
        }

        public string Describe() {
            if (Shape == null || kind == null) return "";
            if (Shape.bands.Count == 0) return Shape.problem ?? "";
            var x = a != null ? RimOf(a) : null;
            var y = b != null ? RimOf(b) : null;
            return Describe(Shape, x, y, every, twist);
        }

        public static string Describe(Plan plan, Rim x, Rim y, int every, int twist) {
            if (plan == null || plan.kind == null || plan.bands.Count == 0 || x == null || y == null) return plan?.problem ?? "";
            OneLine(x, y, out var apart);
            var s = plan.Count + " " + plan.kind.shortName + " bands, " + (every == 1 ? "one in every gap" : "one every " + every + " teeth")
                    + (twist == 0 ? ", straight across" : ", twisted " + Mathf.Abs(twist) + (Mathf.Abs(twist) == 1 ? " tooth" : " teeth") + (twist > 0 ? " one way" : " the other way"))
                    + "\n" + x.teeth + "T to " + y.teeth + "T, " + Inch.Format(Mathf.Round(apart * 16f) / 16f) + " apart · stretched "
                    + plan.Stretch.ToString("0.0", CultureInfo.InvariantCulture) + "x, " + plan.Pull.ToString("0.0", CultureInfo.InvariantCulture) + " lbf a band";
            if (plan.Stretch < 1.05f) s += "\nBarely stretched: they'd sag. Use a shorter band or move the sprockets apart.";
            if (plan.problem != null) s += "\n" + plan.problem;
            return s;
        }

        // ------------------------------------------------------------------ undo

        public class RollerElement : IElement {
            private readonly BandRoller roller;
            private readonly string token;
            private readonly Vector3 position;

            public RollerElement(BandRoller roller) {
                this.roller = roller;
                token = Dynamics.Token(roller.gameObject, "roller");
                position = roller.transform.position;
            }

            public void Load() {
                if (roller == null) return;
                roller.transform.position = position;
                Dynamics.SetToken(roller.gameObject, "roller", token);
            }
        }
    }

    // The part type "BNDR-<band kind>", made at start-up like the zip ties.
    public class BandRollerPartGenerator : PartGenerator {
        public static PartType CreateType() {
            var obj = new GameObject("Rubber Band Roller");
            obj.SetActive(false);
            Object.DontDestroyOnLoad(obj);
            var type = obj.AddComponent<PartType>();
            type.id = "BNDR";
            type.group = PartType.PartGroup.Motion;
            var generator = obj.AddComponent<BandRollerPartGenerator>();
            generator.param1 = new Parameter { name = "Band", value = "V32" };
            generator.param2 = new Parameter { name = "" };
            return type;
        }

        public override List<string> GetParam1Options() => ElasticKind.All.Where(k => !k.tubing).Select(k => k.key).ToList();
        public override List<string> GetParam2Options() => new();

        private static Mesh empty;
        private static Mesh Empty => empty != null ? empty : empty = new Mesh { name = "Band roller (made round its sprockets)" };
        public override Mesh GetMesh() => Empty;

        public static Material MaterialOf(ElasticKind kind) => ElasticPartGenerator.MaterialFor("Band " + kind.key, kind.color, 0.25f);

        public override GameObject Generate(Vector3 position, Quaternion rotation) {
            var kind = ElasticKind.Of(param1.value);
            var obj = new GameObject("Rubber Band Roller");
            obj.SetActive(false);
            obj.transform.SetPositionAndRotation(position, Quaternion.identity);
            obj.AddComponent<MeshFilter>().sharedMesh = Empty;
            obj.AddComponent<MeshRenderer>().sharedMaterial = MaterialOf(kind);
            var name = obj.AddComponent<Parts_List.PartName>();
            name.name = "Rubber band roller (" + kind.shortName + ")";
            name.weightInGrams = BandRoller.BandGrams(kind);
            obj.AddComponent<BandRoller>().kind = kind;
            obj.SetActive(true);
            SetId(obj);
            return obj;
        }
    }
}
