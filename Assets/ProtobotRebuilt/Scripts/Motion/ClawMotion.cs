using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (V5 Claw): VEX's V5 Claw opens and closes. Its model (VEX's CAD, `C:\Dev\PartSources\Claw CAD\claw_to_fbx.py`)
    // carries its moving pieces as their own sub-meshes (PartPieces): per side (A = the model's -x, B = +x) a 35-tooth
    // gear sector, a link and a finger (with its screws, spacers and rubber band pad), and the 12T gear on side A. Each
    // side is a four-bar: the sector turns on its pin, the link on another, and the finger is pinned to both ends, so it
    // swings out and in nearly square to the claw. The two sectors mesh (they turn opposite ways); the 12T, turned by the
    // claw motor's shaft, drives side A's sector (12:35).
    // The opening is the sectors' turn from the model's pose in degrees (0 = as VEX modelled it, pads 0.93" apart;
    // Closed: the pads meet; MostOpen 50°: about 4" apart), saved as "claw:<degrees>". In the build a motor whose shaft is
    // on the 12T's axis turns it (MotorRunner leaves a motor with no gear train turning on its own: its Level); one undo
    // step per run. In the simulation the fingers are bodies of their own on driven joints (Sandbox.Claws.cs), so they
    // close on a game piece and squeeze it.
    public class ClawMotion : MonoBehaviour {
        public const string Id = "VXMOTIONPARTS-V5 Claw";
        public const float MostOpen = 50f;
        public const float GearRatio = 12f / 35f;   // sector turns per 12T turn
        private const float Mm = 1f / 25.4f;

        public static bool Is(string id) => id == Id;

        // The four-bar in the model's mm (|x| across, z along), from VEX's CAD.
        private static readonly Vector2 SectorPin = new(19.1f, 0f), LinkPin = new(44.4f, -25.4f), SectorEnd = new(29.0f, 49.8f),
            LinkEnd = new(53.2f, -1.6f), PadPoint = new(11.8f, 62.0f), GearPin = new(19.0f, -25.4f);

        public class Side {
            public int sign;          // which way this side is across the part (local x)
            public float sigma;       // the sector's turn about the part's up for opening
            public Transform sector, link, finger;
            public Vector3 p1, p2, a0, b0, pad;
            public float ab, linkLength;
        }

        private readonly Side[] sides = new Side[2];
        private Transform gear;
        private Vector3 gearPin;
        private float opening, closed = -12f;
        private float zSign = -1f;

        public float Opening => opening;
        /// <summary>Which way the model's z (along, + toward the finger tips) runs in the part.</summary>
        public float ZSign => zSign;

        /// <summary>A finger's gripping pad (its rubber band and the posts it's stretched between) as a box in the part's
        /// space with the claw as modelled (the finger's own space): what the simulation's finger touches with.</summary>
        public static (Vector3 center, Vector3 size) PadBox(Side side, float zSign) {
            const float inner = 11.8f, outer = 22f, back = 20f, front = 106f, half = 15f;   // mm: x across, z along, y thick
            return (new Vector3(side.sign * (inner + outer) / 2f * Mm, 0f, zSign * (back + front) / 2f * Mm),
                    new Vector3((outer - inner) * Mm, 2f * half * Mm, (front - back) * Mm));
        }
        public float Closed => closed;
        public IReadOnlyList<Side> Sides => sides;
        public Transform Gear => gear;
        public IEnumerable<Transform> Fingers => sides.Where(s => s != null).Select(s => s.finger);
        public IEnumerable<Transform> Pieces => sides.Where(s => s != null).SelectMany(s => new[] { s.sector, s.link, s.finger }).Append(gear).Where(t => t != null);
        public bool IsFinger(Transform t) => sides.Any(s => s != null && s.finger != null && t.IsChildOf(s.finger));
        /// <summary>The 12T's axis point in the part's space (the claw motor's shaft goes in there).</summary>
        public Vector3 GearPoint => gearPin;

        // ------------------------------------------------------------------ the pieces

        private class Split {
            public Mesh core;
            public readonly Dictionary<string, Mesh> pieces = new();
        }

        private static readonly Dictionary<Mesh, Split> splits = new();

        // The part's mesh without its moving pieces, and each piece's own (same sub-meshes, so the part's materials fit
        // them all), made once per model.
        private static Split SplitOf(Mesh mesh, string[] names) {
            if (splits.TryGetValue(mesh, out var split)) return split;
            // V2 (build 134): the model's arrays read once (each Extract read them again: 0.36 s the first claw placed)
            var source = new Source { vertices = mesh.vertices, normals = mesh.normals, triangles = new int[mesh.subMeshCount][] };
            for (var s = 0; s < mesh.subMeshCount; s++) source.triangles[s] = mesh.GetTriangles(s);
            split = new Split { core = Extract(source, s => s >= names.Length || string.IsNullOrEmpty(names[s]), mesh.name) };
            foreach (var name in names.Where(n => !string.IsNullOrEmpty(n)).Distinct())
                split.pieces[name] = Extract(source, s => s < names.Length && names[s] == name, mesh.name + " " + name);
            splits[mesh] = split;
            splits[split.core] = split;
            return split;
        }

        private class Source { public Vector3[] vertices, normals; public int[][] triangles; }

        private static Mesh Extract(Source mesh, System.Func<int, bool> keep, string name) {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var map = new int[vertices.Length];
            for (var i = 0; i < map.Length; i++) map[i] = -1;
            var newVertices = new List<Vector3>();
            var newNormals = new List<Vector3>();
            var subs = new List<int[]>();
            for (var s = 0; s < mesh.triangles.Length; s++) {
                if (!keep(s)) { subs.Add(System.Array.Empty<int>()); continue; }
                var triangles = mesh.triangles[s];
                var mapped = new int[triangles.Length];
                for (var k = 0; k < triangles.Length; k++) {
                    var v = triangles[k];
                    if (map[v] < 0) {
                        map[v] = newVertices.Count;
                        newVertices.Add(vertices[v]);
                        newNormals.Add(v < normals.Length ? normals[v] : Vector3.up);
                    }
                    mapped[k] = map[v];
                }
                subs.Add(mapped);
            }
            var result = new Mesh { name = name, indexFormat = newVertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            result.SetVertices(newVertices);
            result.SetNormals(newNormals);
            result.subMeshCount = subs.Count;
            for (var s = 0; s < subs.Count; s++) result.SetTriangles(subs[s], s, false);
            result.RecalculateBounds();
            return result;
        }

        private void Awake() {
            if (!TryGetComponent(out PartPieces pieces) || pieces.pieces == null || !TryGetComponent(out MeshFilter filter)
                || filter.sharedMesh == null || !filter.sharedMesh.isReadable || !TryGetComponent(out MeshRenderer renderer)) {
                enabled = false;
                return;
            }
            var split = SplitOf(filter.sharedMesh, pieces.pieces);
            filter.sharedMesh = split.core;
            var made = new Dictionary<string, Transform>();
            foreach (var (name, mesh) in split.pieces) {
                var piece = transform.Find("Claw " + name);   // a copy (duplicate) already has them
                if (piece == null) {
                    var go = new GameObject("Claw " + name) { layer = gameObject.layer };
                    go.transform.SetParent(transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterials = renderer.sharedMaterials;
                    r.shadowCastingMode = renderer.shadowCastingMode;
                    go.AddComponent<SelectAs>().target = gameObject;
                    piece = go.transform;
                }
                made[name] = piece;
            }
            made.TryGetValue("Agear", out gear);
            // Which way the model lies in the part (VEX's -x side A is the part's +x, its +z the part's -z): read from
            // where side A's sector is rather than assumed.
            if (split.pieces.TryGetValue("Asector", out var aSector)) {
                var c = aSector.bounds.center;
                zSign = c.z > 0f ? 1f : -1f;   // (the sector's middle is ahead of its pin: z 18.1 mm in the model)
                var signA = c.x >= 0f ? 1 : -1;
                for (var i = 0; i < 2; i++) {
                    var letter = i == 0 ? "A" : "B";
                    if (!made.TryGetValue(letter + "sector", out var sector) || !made.TryGetValue(letter + "link", out var link) || !made.TryGetValue(letter + "finger", out var finger)) {
                        enabled = false;
                        return;
                    }
                    var side = new Side { sign = i == 0 ? signA : -signA, sector = sector, link = link, finger = finger };
                    side.p1 = Point(side.sign, SectorPin);
                    side.p2 = Point(side.sign, LinkPin);
                    side.a0 = Point(side.sign, SectorEnd);
                    side.b0 = Point(side.sign, LinkEnd);
                    side.pad = Point(side.sign, PadPoint);
                    side.ab = Flat(side.b0 - side.a0).magnitude;
                    side.linkLength = Flat(side.b0 - side.p2).magnitude;
                    var turned = side.p1 + Quaternion.AngleAxis(1f, Vector3.up) * (side.a0 - side.p1);
                    side.sigma = Mathf.Abs(turned.x) > Mathf.Abs(side.a0.x) ? 1f : -1f;   // opening swings the sector's end out
                    sides[i] = side;
                }
                gearPin = Point(signA, GearPin);
            }
            else {
                enabled = false;
                return;
            }
            // V2: the holes in a finger (its pad posts) go with it, so what's screwed into them rides on it (MoveRiders) and
            // is part of its body in the simulation. A hole belongs to the piece whose mesh is nearest its middle.
            PadHoles();
            FingerHoles(split);
            // How far it closes: until the pads meet.
            closed = 0f;
            for (var t = -0.25f; t > -40f; t -= 0.25f) {
                if (!Solve(sides[0], t, out _, out _, out var fingerTurn, out var fingerAt)) break;
                var pad = fingerAt + fingerTurn * sides[0].pad;
                if (pad.x * sides[0].sign <= 0.01f) break;
                closed = t;
            }
            SetInstant(0f, false);
        }

        private static readonly Dictionary<(Mesh, Vector3), int> holeOwners = new();

        private void FingerHoles(Split split) {
            var mesh = GetComponent<MeshFilter>().sharedMesh;
            foreach (var hole in GetComponentsInChildren<HoleCollider>(true)) {
                if (hole.transform.parent != transform) continue;   // (a copy's are already on its fingers)
                var local = hole.transform.localPosition;
                var key = (mesh, new Vector3(Mathf.Round(local.x * 1000f), Mathf.Round(local.y * 1000f), Mathf.Round(local.z * 1000f)));
                if (!holeOwners.TryGetValue(key, out var owner)) {
                    owner = -1;
                    var best = 0.06f;   // inches: the hole must be on (in) the piece
                    for (var i = 0; i < sides.Length; i++) {
                        var letter = i == 0 ? "A" : "B";
                        foreach (var piece in new[] { "finger", "sector", "link" }) {
                            if (!split.pieces.TryGetValue(letter + piece, out var m)) continue;
                            if (m.bounds.SqrDistance(local) > best * best) continue;   // V2 (build 134): too far (each hole searched every vertex: 0.3 s)
                            var d = NearestVertex(m, local);
                            if (d < best) { best = d; owner = piece == "finger" ? i : -1; }
                        }
                    }
                    if (owner >= 0 && NearestVertex(split.core, local) < best * 0.5f) owner = -1;   // (on the body just as much)
                    holeOwners[key] = owner;
                }
                if (owner < 0) continue;
                var finger = sides[owner].finger;
                hole.transform.SetParent(finger, true);
                if (hole.holeData != null) hole.holeData.part = finger.gameObject;
            }
        }

        // V2: the pad posts (where VEX's kit screws the pad hardware and the bands go: ClawHardware) are 8-32 holes through
        // each finger's top and bottom plates (the scanner found none there: hex pockets); any hole it put there on the
        // body goes.
        public static readonly Vector2[] PadPosts = { new(15.7f, 24.7f), new(17.5f, 100.9f) };
        // mm from the middle plane: the plate between the washer's recess (11.0) and the nut's pocket (9.5); a deeper hole
        // held the washer's and nut's own holes inside it and the screw's detector took it for the same hole.
        private const float PlateMiddle = 10.25f, PlateThick = 1.5f;

        private void PadHoles() {
            foreach (var hole in GetComponentsInChildren<HoleCollider>(true).Where(h => h.transform.parent == transform).ToList()) {
                var local = hole.transform.localPosition;
                if (sides.Any(d => PadPosts.Any(p => Flat(local - Point(d.sign, p)).magnitude < 0.12f))) {
                    hole.transform.SetParent(null);
                    Destroy(hole.gameObject);
                }
            }
            foreach (var d in sides) {
                if (d.finger.Find("Pad Hole") != null) continue;   // (a copy has them)
                var add = new List<Custom.CustomHole>();
                foreach (var post in PadPosts)
                    foreach (var y in new[] { PlateMiddle, -PlateMiddle }) {
                        var c = Point(d.sign, post);
                        c.y = y * Mm;
                        add.Add(new Custom.CustomHole { center = c, axis = Vector3.up, size = 0.17f, depth = PlateThick * Mm });
                    }
                var before = new HashSet<HoleCollider>(GetComponentsInChildren<HoleCollider>(true));
                Custom.CustomParts.AddHoles(gameObject, add);
                foreach (var hole in GetComponentsInChildren<HoleCollider>(true).Where(h => !before.Contains(h)).ToList()) {
                    hole.name = "Pad Hole";
                    hole.transform.SetParent(d.finger, true);
                    if (hole.holeData != null) hole.holeData.part = d.finger.gameObject;
                }
            }
        }

        private static readonly Dictionary<Mesh, Vector3[]> vertexCache = new();

        // The distance from a point to the nearest vertex of a mesh in a ring round it (holes are ringed by vertices).
        private static float NearestVertex(Mesh mesh, Vector3 point) {
            if (!vertexCache.TryGetValue(mesh, out var v)) vertexCache[mesh] = v = mesh.vertices;
            var best = float.MaxValue;
            for (var i = 0; i < v.Length; i++) {
                var d = (v[i] - point).sqrMagnitude;
                if (d < best) best = d;
            }
            return Mathf.Sqrt(best);
        }

        private void Start() {
            if (!enabled) return;
            // V2: the fingers are pieces of the part to whatever is screwed into them (their holes' part), so moving the
            // claw moves it, and what's screwed to the fingers is fastened to the claw.
            foreach (var finger in Fingers) {
                GroupManager.Link(gameObject, finger.gameObject);
                foreach (var hole in finger.GetComponentsInChildren<HoleCollider>(true))
                    if (hole.holeData != null) hole.holeData.part = finger.gameObject;
            }
            var token = Dynamics.Token(gameObject, "claw");
            if (token != null && float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var a)) SetInstant(a);
        }

        private Vector3 Point(int sign, Vector2 mm) => new(sign * mm.x * Mm, 0f, zSign * mm.y * Mm);

        private static Vector2 Flat(Vector3 v) => new(v.x, v.z);

        // ------------------------------------------------------------------ the four-bar

        /// <summary>A side at an opening: the sector's and link's turns about their pins, the finger's turn and where its
        /// origin goes (all in the part's space). False where the linkage can't reach.</summary>
        public static bool Solve(Side d, float t, out Quaternion sectorTurn, out Quaternion linkTurn, out Quaternion fingerTurn, out Vector3 fingerAt) {
            sectorTurn = linkTurn = fingerTurn = Quaternion.identity;
            fingerAt = Vector3.zero;
            var b = d.b0;
            var a = d.a0;
            var steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(t) / 2f));   // small steps keep the link on its branch
            for (var k = 1; k <= steps; k++) {
                var tk = t * k / steps;
                a = d.p1 + Quaternion.AngleAxis(d.sigma * tk, Vector3.up) * (d.a0 - d.p1);
                if (!Meet(a, d.ab, d.p2, d.linkLength, b, out b)) return false;
            }
            sectorTurn = Quaternion.AngleAxis(d.sigma * t, Vector3.up);
            fingerTurn = Quaternion.AngleAxis(Vector3.SignedAngle(d.b0 - d.a0, b - a, Vector3.up), Vector3.up);
            fingerAt = a - fingerTurn * d.a0;
            linkTurn = Quaternion.AngleAxis(Vector3.SignedAngle(d.b0 - d.p2, b - d.p2, Vector3.up), Vector3.up);
            return true;
        }

        // Where two circles in the part's x-z plane meet: the crossing nearer `near`.
        private static bool Meet(Vector3 c0, float r0, Vector3 c1, float r1, Vector3 near, out Vector3 point) {
            point = near;
            var d = new Vector2(c1.x - c0.x, c1.z - c0.z);
            var dist = d.magnitude;
            if (dist < 1e-6f || dist > r0 + r1 || dist < Mathf.Abs(r0 - r1)) return false;
            var along = (r0 * r0 - r1 * r1 + dist * dist) / (2f * dist);
            var h = Mathf.Sqrt(Mathf.Max(0f, r0 * r0 - along * along));
            var e = d / dist;
            var m = new Vector2(c0.x, c0.z) + e * along;
            var n = new Vector2(-e.y, e.x) * h;
            var q = ((m + n) - Flat(near)).sqrMagnitude < ((m - n) - Flat(near)).sqrMagnitude ? m + n : m - n;
            point = new Vector3(q.x, 0f, q.y);
            return true;
        }

        /// <summary>Every piece's pose (in the part's space) at an opening; false where it can't go.</summary>
        public bool PoseAt(float t, Dictionary<Transform, (Vector3 position, Quaternion rotation)> poses) {
            foreach (var d in sides) {
                if (!Solve(d, t, out var sectorTurn, out var linkTurn, out var fingerTurn, out var fingerAt)) return false;
                poses[d.sector] = (d.p1 - sectorTurn * d.p1, sectorTurn);
                poses[d.link] = (d.p2 - linkTurn * d.p2, linkTurn);
                poses[d.finger] = (fingerAt, fingerTurn);
            }
            if (gear != null) {
                var turn = Quaternion.AngleAxis(-sides[0].sigma * t / GearRatio, Vector3.up);   // meshing: the other way
                poses[gear] = (gearPin - turn * gearPin, turn);
            }
            return true;
        }

        private readonly Dictionary<Transform, (Vector3 position, Quaternion rotation)> poses = new();

        public void SetInstant(float t, bool save = true) {
            if (!enabled) return;
            t = Mathf.Clamp(t, closed, MostOpen);
            poses.Clear();
            if (!PoseAt(t, poses)) return;
            opening = t;
            var before = sides.Select(d => d.finger.localToWorldMatrix).ToArray();
            foreach (var (piece, pose) in poses) piece.SetLocalPositionAndRotation(pose.position, pose.rotation);
            MoveRiders(before);
            if (save) Dynamics.SetToken(gameObject, "claw", Mathf.Abs(t) < 0.01f ? null : t.ToString("0.##", CultureInfo.InvariantCulture));
        }

        /// <summary>V2: the parts screwed into a finger (its pad screws, their spacers, washers and nuts, and what they hold),
        /// not reaching anything fastened to the claw's body (that would move the robot).</summary>
        public List<GameObject> Riders(Transform finger) {
            var result = new List<GameObject>();
            var onBody = new HashSet<GameObject>(GroupManager.Neighbours(gameObject));
            var seen = new HashSet<GameObject> { gameObject };
            foreach (var f in Fingers) seen.Add(f.gameObject);
            var queue = new Queue<GameObject>(GroupManager.Neighbours(finger.gameObject));
            while (queue.Count > 0 && result.Count < 60) {
                var part = queue.Dequeue();
                if (part == null || !seen.Add(part) || part.GetComponent<SavedObject>() == null || part.IsDeleted()) continue;
                if (onBody.Contains(part) && !Fingers.Any(f => GroupManager.Neighbours(part).Contains(f.gameObject))) continue;
                result.Add(part);
                foreach (var next in GroupManager.Neighbours(part)) queue.Enqueue(next);
            }
            return result;
        }

        private void MoveRiders(Matrix4x4[] before) {
            if (Sandbox.Running) return;
            var done = new HashSet<GameObject>();
            for (var i = 0; i < sides.Length; i++) {
                var after = sides[i].finger.localToWorldMatrix;
                var delta = after * before[i].inverse;
                if ((delta.GetColumn(3) - new Vector4(0f, 0f, 0f, 1f)).sqrMagnitude < 1e-12f && Quaternion.Angle(delta.rotation, Quaternion.identity) < 1e-4f) continue;
                foreach (var rider in Riders(sides[i].finger)) {
                    if (!done.Add(rider)) continue;
                    var t = rider.transform;
                    t.SetPositionAndRotation(delta.MultiplyPoint3x4(t.position), delta.rotation * t.rotation);
                }
            }
        }

        /// <summary>The pads' gap in inches at an opening.</summary>
        public float GapAt(float t) {
            if (!Solve(sides[0], t, out _, out _, out var turn, out var at)) return 0f;
            return Mathf.Abs((at + turn * sides[0].pad).x) * 2f;
        }

        // ------------------------------------------------------------------ the claw motor

        private MotorDrive driver;
        private long driverVersion = -1;
        private float driverCheck;

        /// <summary>The motor whose shaft is on the 12T's axis (in it from above or below), or null.</summary>
        public MotorDrive Driver() {
            if (driverVersion == Dynamics.Version && Time.unscaledTime < driverCheck) return driver;
            driverVersion = Dynamics.Version;
            driverCheck = Time.unscaledTime + 1f;
            driver = null;
            foreach (var motor in MotorDrive.Live()) {
                if (motor == null || !motor.gameObject.activeInHierarchy) continue;
                var local = transform.InverseTransformPoint(motor.ShaftPoint);
                if (Flat(local - gearPin).magnitude > 0.2f || Mathf.Abs(local.y) > 3f) continue;
                if (Mathf.Abs(Vector3.Dot(motor.Forward.normalized, transform.up)) < 0.95f) continue;
                driver = motor;
                break;
            }
            return driver;
        }

        /// <summary>Degrees of opening per degree the motor's shaft turns (+ = its forward).</summary>
        public float OpeningPerMotorDegree(MotorDrive motor) =>
            motor == null ? 0f : -GearRatio * Mathf.Sign(Vector3.Dot(motor.Forward, transform.up)) / sides[0].sigma;

        private bool running;
        private float runStart;

        private void Update() {
            if (Sandbox.Running) return;   // the simulation moves the fingers (Sandbox.Claws.cs)
            var motor = Driver();
            var level = motor != null ? motor.Level : 0f;
            if (Mathf.Abs(level) > 0.001f) {
                if (!running) { running = true; runStart = opening; }
                SetInstant(opening + level * motor.Rpm * 6f * Time.deltaTime * OpeningPerMotorDegree(motor));
            }
            else if (running) {
                running = false;
                if (Mathf.Abs(opening - runStart) > 0.01f) {
                    StateSystem.AddElements(new List<IElement> { new ClawElement(this, runStart) });
                    StateSystem.AddState(new State(new List<IElement> { new ClawElement(this, opening) }));
                }
            }
        }

        // The pieces draw with the part's materials (painted, cartridge colors) and on its layer (dragged, deleted).
        private int syncFrame;
        private void LateUpdate() {
            if (++syncFrame % 10 != 0 && Time.frameCount > 2) return;
            var renderer = GetComponent<MeshRenderer>();
            var materials = renderer.sharedMaterials;
            foreach (var piece in Pieces) {
                if (piece.gameObject.layer != gameObject.layer) piece.gameObject.layer = gameObject.layer;
                var r = piece.GetComponent<MeshRenderer>();
                var current = r.sharedMaterials;
                if (current.Length != materials.Length || current.Where((m, i) => m != materials[i]).Any()) r.sharedMaterials = materials;
            }
        }

        // ------------------------------------------------------------------ by hand (right-click)

        /// <summary>Opens it all the way or closes it (one undo step).</summary>
        public void OpenOrClose(bool open) {
            var before = opening;
            SetInstant(open ? MostOpen : closed);
            if (Mathf.Abs(opening - before) < 0.01f) return;
            StateSystem.AddElements(new List<IElement> { new ClawElement(this, before) });
            StateSystem.AddState(new State(new List<IElement> { new ClawElement(this, opening) }));
        }

        public bool IsOpen => opening > (closed + MostOpen) / 2f;

        /// <summary>V2: which side a moving piece (finger, sector, link) is on; -1 if none.</summary>
        public int SideOf(Transform piece) {
            if (piece == null) return -1;
            for (var i = 0; i < sides.Length; i++) {
                var s = sides[i];
                if (s == null) continue;
                if ((s.finger != null && piece.IsChildOf(s.finger)) || (s.sector != null && piece.IsChildOf(s.sector)) || (s.link != null && piece.IsChildOf(s.link))) return i;
            }
            return -1;
        }

        private float manualStart;

        /// <summary>V2: opening it by hand (TurnDrag: a finger dragged): one undo step from BeginManual to EndManual.</summary>
        public void BeginManual() => manualStart = opening;

        public void EndManual() {
            if (Mathf.Abs(opening - manualStart) < 0.01f) return;
            StateSystem.AddElements(new List<IElement> { new ClawElement(this, manualStart) });
            StateSystem.AddState(new State(new List<IElement> { new ClawElement(this, opening) }));
        }

        private void OnDestroy() {
            foreach (var finger in Fingers)
                if (finger != null) GroupManager.Remove(finger.gameObject);
        }

        private class ClawElement : IElement {
            private readonly ClawMotion claw;
            private readonly float opening;
            public ClawElement(ClawMotion claw, float opening) { this.claw = claw; this.opening = opening; }
            public void Load() { if (claw != null) claw.SetInstant(opening); }
        }
    }
}
