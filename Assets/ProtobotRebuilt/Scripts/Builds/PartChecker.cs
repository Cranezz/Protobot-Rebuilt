using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Protobot.Interface;
using UnityEngine;
using Role = Protobot.Builds.PartStandards.Role;

namespace Protobot.Builds {
    /// <summary>V2 (build 134, the user's ask: a checker so parts aren't added and missed, every hole is right and
    /// everything works, with no lag): makes every part type in every size, one at a time far from the build, checks it
    /// against its role's standard (PartStandards) and writes `Docs/Part check results.md` (problems first, then every
    /// part) and `Docs/Part standards.md`. Checks: it can be made and keeps its id; a readable model (saw, drill), a
    /// collider to click, a weight; every hole open in the model, on the part and not doubled, and the holes its role
    /// needs (threaded where a nut is); its role's behaviour (goes on an axle by its middle hole, teeth counted so it
    /// meshes, a screw's length, a motor's drive, a sensor's device and port, a kit part's shape and thread, cutting
    /// allowed or refused as VEX's rules say); in the parts list or left out for a reason; how long it takes to make
    /// and how heavy its model is. Run: Tools > Protobot > Check Every Part (Play mode), or `PartChecker.Run()`.</summary>
    public class PartChecker : MonoBehaviour {
        public class Result {
            public string id, name, family;
            public Role role;
            public bool listed, priced;
            public string leftOut;
            public float ms, grams;
            public int triangles, holes;
            public readonly List<string> problems = new(), warnings = new();
            public Vector3 box;    // its size, sides sorted (to find the same part twice)
            public int teeth;
        }

        public static bool Running { get; private set; }
        public static string Progress { get; private set; } = "";
        public static List<Result> Results { get; private set; } = new();
        public static string ReportPath { get; private set; }

        private static readonly Vector3 TestSpot = new(9000f, 9000f, 9000f);
        private const float SlowMs = 150f;
        private const int HeavyTriangles = 250000;

        /// <summary>Starts a check of every part (or those whose id contains `filter`).</summary>
        public static void Run(string filter = null) {
            if (Running || !Application.isPlaying) return;
            var host = new GameObject("Part Checker").AddComponent<PartChecker>();
            host.StartCoroutine(host.CheckAll(filter));
        }

        // ------------------------------------------------------------------ what to make

        internal static List<(string id, string family)> Everything(string filter) {   // V2: also CadImport.PartSignatures
            var list = new List<(string, string)>();
            foreach (var type in PartsManager.partTypes.Where(t => t != null).GroupBy(t => t.id).Select(g => g.First())) {
                var generator = type.GetComponent<PartGenerator>();
                if (generator == null) continue;
                var keep1 = generator.param1.value;
                var keep2 = generator.param2.value;
                try {
                    var firsts = generator.UsesParams && !generator.param1.custom ? generator.GetParam1Options() ?? new List<string>() : new List<string> { generator.UsesParams ? generator.param1.value : null };
                    foreach (var p1 in firsts) {
                        List<string> seconds;
                        if (!generator.UsesTwoParams) seconds = new List<string> { null };
                        else if (generator.param2.custom) {
                            // custom sizes (hole counts, lengths): the sizes the parts list offers, else the default
                            seconds = PartsCatalog.Nodes.SelectMany(n => n.Leaves()).Where(l => l.typeId == type.id && (l.p1 == null || l.p1 == p1) && l.p2 != null)
                                                  .Select(l => l.p2).Distinct().ToList();
                            if (seconds.Count == 0) seconds.Add(keep2);
                        }
                        else {
                            generator.param1.value = p1;
                            seconds = generator.GetParam2Options() ?? new List<string>();
                            if (seconds.Count == 0) seconds.Add(null);
                        }
                        foreach (var p2 in seconds) {
                            var id = type.id + (string.IsNullOrEmpty(p1) ? "" : "-" + p1) + (string.IsNullOrEmpty(p2) ? "" : "-" + p2);
                            if (filter == null || id.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) >= 0) list.Add((id, type.name));
                        }
                    }
                }
                catch (System.Exception e) {
                    Debug.LogWarning("[PartChecker] " + type.id + ": " + e.Message);
                }
                finally {
                    generator.param1.value = keep1;
                    generator.param2.value = keep2;
                }
            }
            return list;
        }

        // Whether the parts list offers it (a list entry without sizes stands for every size of its type).
        internal static System.Func<string, bool> Listed() {   // V2: also CadImport.PartSignatures
            var leaves = PartsCatalog.Nodes.SelectMany(n => n.Leaves()).Where(l => l.typeId != null).ToList();
            var exact = new HashSet<string>();
            var any1 = new HashSet<string>();
            var any2 = new HashSet<string>();
            foreach (var l in leaves) {
                if (l.p1 == null) any1.Add(l.typeId);
                else if (l.p2 == null) any2.Add(l.typeId + "-" + l.p1);
                else exact.Add(l.typeId + "-" + l.p1 + "-" + l.p2);
            }
            return id => {
                var parts = id.Split('-');
                if (any1.Contains(parts[0]) || exact.Contains(id)) return true;
                return parts.Length >= 2 && any2.Contains(parts[0] + "-" + parts[1]);
            };
        }

        // ------------------------------------------------------------------ the run

        private IEnumerator CheckAll(string filter) {
            Running = true;
            Results = new List<Result>();
            var started = Time.realtimeSinceStartup;
            List<(string id, string family)> all = null;
            System.Func<string, bool> listed = null;
            try {
                all = Everything(filter);
                listed = Listed();
            }
            catch (System.Exception e) {
                Debug.LogException(e);
            }
            if (all == null) {
                Running = false;
                Destroy(gameObject);
                yield break;
            }
            var backfaces = Physics.queriesHitBackfaces;
            var frame = System.Diagnostics.Stopwatch.StartNew();
            for (var i = 0; i < all.Count; i++) {
                var (id, family) = all[i];
                Progress = "checking " + (i + 1) + " of " + all.Count + ": " + id;
                Result result;
                try {
                    Physics.queriesHitBackfaces = false;
                    result = Check(id, family, listed);
                }
                catch (System.Exception e) {
                    result = new Result { id = id, family = family, role = PartStandards.RoleOf(id) };
                    result.problems.Add("error while checking: " + e.GetType().Name + ": " + e.Message);
                }
                finally {
                    Physics.queriesHitBackfaces = backfaces;
                }
                Results.Add(result);
                if (frame.ElapsedMilliseconds > 30) {
                    yield return null;
                    frame.Restart();
                }
            }
            // A part left out because the parts list has the same one already (VEX-CAD's copy of a part the original
            // has, an older version): same role, same size within 0.03", same teeth.
            foreach (var r in Results) {
                if (r.listed || r.leftOut != null || r.box == Vector3.zero) continue;
                var twin = Results.FirstOrDefault(o => o.listed && o.role == r.role && o.box != Vector3.zero && Mathf.Abs(o.teeth - r.teeth) == 0
                                                       && Mathf.Abs(o.box.x - r.box.x) < 0.03f && Mathf.Abs(o.box.y - r.box.y) < 0.03f && Mathf.Abs(o.box.z - r.box.z) < 0.03f);
                if (twin != null) r.leftOut = "the same as " + twin.id + " (listed)";
            }
            Progress = "writing the report";
            try {
                // V2: every part was made: the hole plans worked out on the way ship with the app (Motion/VexHoleFixes)
                if (filter == null && Application.isEditor) {
                    var baked = Path.Combine(Application.dataPath, "ProtobotRebuilt", "Resources", Motion.VexHoleFixes.BakedResource + ".json");
                    Directory.CreateDirectory(Path.GetDirectoryName(baked));
                    File.WriteAllText(baked, Motion.VexHoleFixes.BakeJson());
                }
                Write(Time.realtimeSinceStartup - started);
            }
            catch (System.Exception e) {
                Debug.LogException(e);
            }
            var failed = Results.Count(r => r.problems.Count > 0);
            Progress = "done: " + Results.Count + " parts, " + failed + " with problems, " + Results.Count(r => r.problems.Count == 0 && r.warnings.Count > 0) + " with warnings";
            Debug.Log("[PartChecker] " + Progress + " (" + ReportPath + ")");
            Running = false;
            Destroy(gameObject);
        }

        private static Result Check(string id, string family, System.Func<string, bool> listed) {
            var result = new Result { id = id, family = family, role = PartStandards.RoleOf(id) };
            result.listed = listed(id);
            if (!result.listed) result.leftOut = PartStandards.LeftOutReason(id);
            if (result.role == Role.Strand || result.role == Role.Custom) {
                result.name = id;
                result.priced = true;
                return result;   // made by their tools, between parts: nothing to make on its own
            }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var part = PartsManager.GeneratePart(id, TestSpot, Quaternion.identity);
            result.ms = (float)watch.Elapsed.TotalMilliseconds;
            if (part == null) {
                result.problems.Add("can't be made from its id");
                return result;
            }
            try {
                Physics.SyncTransforms();
                CheckPart(part, result);
            }
            finally {
                Object.DestroyImmediate(part);
            }
            return result;
        }

        private static void CheckPart(GameObject part, Result r) {
            r.role = PartStandards.RoleOf(r.id, part);
            var standard = PartStandards.All[r.role];
            var saved = part.GetComponent<SavedObject>();
            var named = part.GetComponent<Parts_List.PartName>();
            r.name = named != null && !string.IsNullOrEmpty(named.name) ? named.name : part.name;
            r.grams = named != null ? named.weightInGrams : 0f;
            if (saved == null || saved.id.TrimEnd('-') != r.id.TrimEnd('-')) r.problems.Add("its id comes back as \"" + (saved != null ? saved.id : "none") + "\" (old builds wouldn't open it the same)");

            // The model.
            var filter = part.GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : null;
            var game = r.role == Role.GameElement;
            if (mesh == null) {
                r.problems.Add("no model");
                return;
            }
            r.triangles = (int)Enumerable.Range(0, mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i)) / 3;
            var scaled = Vector3.Scale(mesh.bounds.size, part.transform.lossyScale);
            var sides = new[] { scaled.x, scaled.y, scaled.z }.OrderBy(v => v).ToArray();
            r.box = new Vector3(sides[0], sides[1], sides[2]);
            try { r.teeth = Motion.GearTrain.Teeth(part, out _); } catch { r.teeth = 0; }
            if (!mesh.isReadable) (game ? r.warnings : r.problems).Add("its model isn't readable (the saw, drill and hole finder can't use it)");
            if (part.GetComponent<Renderer>() == null) r.problems.Add("nothing drawn (no renderer)");
            var collider = part.GetComponent<MeshCollider>();
            if (collider == null && part.GetComponent<Collider>() == null) r.problems.Add("can't be clicked (no collider)");
            var size = mesh.bounds.size;
            var biggest = Mathf.Max(size.x, Mathf.Max(size.y, size.z)) * part.transform.lossyScale.magnitude / Mathf.Sqrt(3f);
            if (biggest < 0.02f || (biggest > 200f && !game)) r.problems.Add("its size is " + biggest.ToString("0.###", CultureInfo.InvariantCulture) + "\" across (wrong units?)");
            if (r.grams <= 0f && !game) r.warnings.Add("no weight (the parts list shows 0 g; Simulate guesses it from its size)");
            r.priced = PartPrices.Find(part).rule != null;

            // Lag.
            if (r.ms > SlowMs) r.warnings.Add("slow to make: " + Mathf.RoundToInt(r.ms) + " ms");
            if (r.triangles > HeavyTriangles) r.warnings.Add("a heavy model: " + r.triangles.ToString("N0", CultureInfo.InvariantCulture) + " triangles");

            // Cutting as VEX's rules allow.
            var cuttable = Tools.PartCutting.IsCuttable(part);
            if ((r.role == Role.Motor || r.role == Role.Sensor || r.role == Role.Electronics) && cuttable) r.problems.Add("can be cut (VEX doesn't allow cutting electronics)");
            if (standard.cuttable && !cuttable && !Tools.PartCutting.HasMovingPieces(part)) r.warnings.Add("the saw can't cut it");

            CheckHoles(part, collider, standard, r);
            CheckRole(part, r);
        }

        // ------------------------------------------------------------------ holes

        private static void CheckHoles(GameObject part, MeshCollider collider, PartStandards.Standard standard, Result r) {
            var holes = part.GetComponentsInChildren<HoleCollider>(true).Where(h => h.transform.parent == part.transform).ToList();
            r.holes = holes.Count;
            // (a fitting or plug is itself a screw: it goes into a port, nothing goes through it)
            if (standard.needsHoles && holes.Count == 0 && part.GetComponent<Screw>() == null) {
                // the bare flex wheel: the "With Adapters" one is what goes on a shaft
                if (r.id.Contains("No Adapters")) r.warnings.Add("the bare wheel: no hub to go on a shaft (that's the \"With Adapters\" one)");
                else r.problems.Add("no holes (nothing can be screwed to it or go through it)");
            }
            if (holes.Count > 400) r.warnings.Add(holes.Count + " holes (a lot to check each frame a screw is near)");
            var plugged = new List<int>();
            var floating = new List<int>();
            var empty = new List<int>();
            for (var i = 0; i < holes.Count; i++) {
                var t = holes[i].transform;
                var scale = t.lossyScale;
                if (scale.x < 0.03f || scale.y < 0.03f) {
                    empty.Add(i);
                    continue;
                }
                if (collider == null || collider.sharedMesh == null) continue;
                // (an exact-outline hole, like a gusset's curved slot, is the opening's own shape: its box isn't)
                if (holes[i].holeData?.outline == null && !Open(collider, t)) plugged.Add(i);
                if (!OnPart(collider, t)) floating.Add(i);
            }
            string Where(List<int> list) => list.Count + (list.Count == 1 ? " hole" : " holes") + " (" + string.Join(", ", list.Take(6).Select(i => Describe(part, holes[i]))) + (list.Count > 6 ? "..." : "") + ")";
            if (empty.Count > 0) r.problems.Add(Where(empty) + " with no size");
            if (plugged.Count > 0) r.problems.Add(Where(plugged) + " where the model has no opening");
            if (floating.Count > 0) r.problems.Add(Where(floating) + " off the part (no material round them)");
            // Doubled holes: one on top of another (a screw would pick either).
            var doubled = 0;
            for (var i = 0; i < holes.Count; i++)
                for (var j = i + 1; j < holes.Count; j++) {
                    var a = holes[i].transform;
                    var b = holes[j].transform;
                    if ((a.position - b.position).sqrMagnitude < 0.02f * 0.02f && Mathf.Abs(Vector3.Dot(a.forward, b.forward)) > 0.99f
                        && Mathf.Abs(a.lossyScale.z - b.lossyScale.z) < 0.02f) doubled++;
                }
            if (doubled > 0) r.problems.Add(doubled + (doubled == 1 ? " hole is" : " holes are") + " doubled (two in one place)");
        }

        private static string Describe(GameObject part, HoleCollider hole) {
            var at = part.transform.InverseTransformPoint(hole.transform.position);
            string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
            return "at " + F(at.x) + ", " + F(at.y) + ", " + F(at.z);
        }

        // Open: from at least one end, rays along the hole go a third of its depth into it before meeting the model.
        private static bool Open(MeshCollider collider, Transform hole) {
            var depth = hole.lossyScale.z;
            var half = new Vector2(hole.lossyScale.x, hole.lossyScale.y) * 0.3f;
            foreach (var side in new[] { 1f, -1f }) {
                var axis = hole.forward * side;
                var start = hole.position - axis * (depth / 2f + 0.05f);
                var clear = 0;
                foreach (var offset in new[] { Vector2.zero, new Vector2(half.x, 0f), new Vector2(-half.x, 0f), new Vector2(0f, half.y), new Vector2(0f, -half.y) }) {
                    var from = start + hole.right * offset.x + hole.up * offset.y;
                    // (a long standoff is only tapped at its ends: a third of 6" would be past the thread)
                    var reach = Mathf.Min(depth * 0.33f, 0.15f) + 0.05f;
                    if (!collider.Raycast(new Ray(from, axis), out _, reach)) clear++;
                }
                if (clear >= 3) return true;
            }
            return false;
        }

        // On the part: rays along the hole just outside its edge meet the model somewhere over its depth.
        private static bool OnPart(MeshCollider collider, Transform hole) {
            var depth = Mathf.Max(hole.lossyScale.z, 0.05f);
            // (just past the edge: a washer's ring round its hole can be as narrow as 0.04")
            var radius = Mathf.Max(hole.lossyScale.x, hole.lossyScale.y) / 2f * 1.15f + 0.015f;
            for (var k = 0; k < 12; k++) {
                var angle = k * Mathf.PI * 2f / 12f;
                var offset = (hole.right * Mathf.Cos(angle) + hole.up * Mathf.Sin(angle)) * radius;
                foreach (var side in new[] { 1f, -1f }) {
                    var axis = hole.forward * side;
                    var from = hole.position + offset - axis * (depth / 2f + 0.25f);
                    if (collider.Raycast(new Ray(from, axis), out _, depth + 0.5f)) return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------ what its role needs

        private static void CheckRole(GameObject part, Result r) {
            var id = r.id;
            var holes = part.GetComponentsInChildren<HoleCollider>(true).Where(h => h.transform.parent == part.transform).ToList();
            var threaded = holes.Any(h => h.holeType == HoleCollider.HoleType.Threaded);
            switch (r.role) {
                case Role.Rotor:
                case Role.Spacer:
                    if (holes.Count > 0 && !AxlePlaceDisplacement.AxleOf(part, AxlePlaceDisplacement.ByHub(id), out _) && !AxlePlaceDisplacement.AxleOf(part, false, out _)) {
                        // a flywheel weight or bogie wheel bolts on by its holes round the middle: fine, but say so
                        if (holes.Count >= 2) r.warnings.Add("no middle hole: mounts by its bolt holes");
                        else r.problems.Add("doesn't go on a shaft or screw by its middle hole");
                    }
                    if (r.role == Role.Rotor && (id.Contains("Gear") || id.StartsWith("GEAR") || id.Contains("Sprocket") || id.StartsWith("SPKT"))
                        && !id.Contains("Worm") && Motion.GearTrain.Teeth(part, out _) <= 0)
                        r.problems.Add("its teeth aren't counted (it won't mesh or take a chain)");
                    break;
                case Role.Screw:
                    var screw = part.GetComponent<Screw>();
                    if (screw == null) r.problems.Add("doesn't act as a screw (no Screw)");
                    else if (screw.ScrewLength <= 0f) r.problems.Add("its length isn't known");
                    break;
                case Role.Nut:
                    if (holes.Count > 0 && !threaded && !id.StartsWith("HexNR") && !id.Contains("Retainer")) r.problems.Add("its hole isn't threaded (a screw won't hold in it)");
                    break;
                case Role.Standoff:
                    if (holes.Count > 0 && !threaded) r.warnings.Add("no threaded hole (screws in its ends won't hold)");
                    break;
                case Role.Shaft:
                    if (part.GetComponent<Shaft>() == null && !id.Contains("Capped")) r.warnings.Add("doesn't act as a shaft (parts won't join on it)");
                    break;
                case Role.Kit:
                    var kind = Motion.GearKit.Kind(id);
                    var shape = Motion.GearKit.Measure(part);
                    if (shape.radius <= 0f) r.problems.Add("the gear kit can't measure it");
                    if ((kind == Motion.KitKind.LeadScrew || kind == Motion.KitKind.Worm) && Mathf.Abs(shape.lead) < 1e-5f) r.problems.Add("its thread's lead isn't found (it won't drive its nut or wheel)");
                    break;
                case Role.Motor:
                    if (part.GetComponent<Motion.MotorDrive>() == null) r.problems.Add("doesn't drive (no MotorDrive)");
                    if (Motion.WirePorts.Of(part).Count == 0) r.warnings.Add("no port for its cable");
                    break;
                case Role.Sensor:
                    if (Devices.V5Brain.KindOf(part) == null) r.warnings.Add("not a device: no readings in the Devices window or robot code");
                    else if (Motion.WirePorts.Of(part).Count == 0) r.warnings.Add("no port found for its cable (plugs into the spot clicked)");
                    break;
                case Role.Pneumatic:
                    if (id.StartsWith("PNMT") && part.GetComponent<Motion.PneumaticCylinder>() == null) r.problems.Add("the cylinder doesn't move (no PneumaticCylinder)");
                    break;
            }
        }

        // ------------------------------------------------------------------ the report

        private static string Root() {
            var docs = Application.isEditor ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs")) : Path.Combine(Application.persistentDataPath, "Part check");
            Directory.CreateDirectory(docs);
            return docs;
        }

        private static string Cell(string s) => (s ?? "").Replace("|", "/").Replace("\n", " ");

        private static void Write(float seconds) {
            var root = Root();
            var sb = new StringBuilder();
            var made = Results.Where(r => r.role != Role.Strand && r.role != Role.Custom).ToList();
            var failed = Results.Where(r => r.problems.Count > 0).ToList();
            var warned = Results.Where(r => r.problems.Count == 0 && r.warnings.Count > 0).ToList();
            var missing = Results.Where(r => !r.listed && r.leftOut == null).ToList();
            sb.AppendLine("# Part check results");
            sb.AppendLine();
            sb.AppendLine("Made by `PartChecker` (Tools > Protobot > Check Every Part) on " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                          + ", build " + BuildInfo.Build + ". What each kind of part must do: `Docs/Part standards.md`.");
            sb.AppendLine();
            sb.AppendLine("| | |");
            sb.AppendLine("|---|---|");
            sb.AppendLine("| Parts checked | " + Results.Count + " (" + made.Count + " made and measured) |");
            sb.AppendLine("| Pass | " + (Results.Count - failed.Count - warned.Count) + " |");
            sb.AppendLine("| Warnings only | " + warned.Count + " |");
            sb.AppendLine("| Problems in listed parts | " + failed.Count(r => r.listed) + " |");
            sb.AppendLine("| Problems in parts not listed | " + failed.Count(r => !r.listed) + " (only old builds or other parts' pieces use them) |");
            sb.AppendLine("| Not supported yet | " + Results.Count(r => !r.listed && r.leftOut != null && r.leftOut.StartsWith("not supported yet")) + " |");
            sb.AppendLine("| Not in the parts list (no reason) | " + missing.Count + " |");
            sb.AppendLine("| Left out on purpose | " + Results.Count(r => !r.listed && r.leftOut != null) + " |");
            sb.AppendLine("| No price | " + made.Count(r => !r.priced && r.listed && r.role != Role.GameElement) + " listed parts |");
            sb.AppendLine("| Slowest to make | " + string.Join(", ", made.OrderByDescending(r => r.ms).Take(3).Select(r => Cell(r.id) + " " + Mathf.RoundToInt(r.ms) + " ms")) + " |");
            sb.AppendLine("| Check took | " + Mathf.RoundToInt(seconds) + " s |");
            sb.AppendLine();
            void Problems(string title, string note, List<Result> list) {
                if (list.Count == 0) return;
                sb.AppendLine("## " + title);
                sb.AppendLine();
                if (note != null) {
                    sb.AppendLine(note);
                    sb.AppendLine();
                }
                sb.AppendLine("| Part | Role | Problem |");
                sb.AppendLine("|---|---|---|");
                foreach (var r in list.OrderBy(r => r.role).ThenBy(r => r.id))
                    foreach (var p in r.problems) sb.AppendLine("| " + Cell(r.id) + " | " + r.role + " | " + Cell(p) + " |");
                sb.AppendLine();
            }
            Problems("Problems", null, failed.Where(r => r.listed).ToList());
            Problems("Problems in parts not in the list", "Players can't place these (each has its reason in Every part below); old builds that have them still open.",
                     failed.Where(r => !r.listed).ToList());
            var later = Results.Where(r => !r.listed && r.leftOut != null && r.leftOut.StartsWith("not supported yet")).ToList();
            if (later.Count > 0) {
                sb.AppendLine("## Not supported yet");
                sb.AppendLine();
                foreach (var r in later.OrderBy(r => r.id)) sb.AppendLine("- " + Cell(r.id) + ": " + Cell(r.leftOut.Substring("not supported yet: ".Length)));
                sb.AppendLine();
            }
            if (missing.Count > 0) {
                sb.AppendLine("## Not in the parts list");
                sb.AppendLine();
                sb.AppendLine("Made, but neither in the parts list nor left out by a rule (`PartStandards.LeftOutReason`). Add each to `PartsCatalog` or to a rule.");
                sb.AppendLine();
                foreach (var r in missing.OrderBy(r => r.id)) sb.AppendLine("- " + Cell(r.id) + " (" + r.role + ")");
                sb.AppendLine();
            }
            if (warned.Count > 0 || failed.Any(r => r.warnings.Count > 0)) {
                sb.AppendLine("## Warnings");
                sb.AppendLine();
                sb.AppendLine("| Part | Role | Warning |");
                sb.AppendLine("|---|---|---|");
                foreach (var r in Results.Where(r => r.warnings.Count > 0).OrderBy(r => r.role).ThenBy(r => r.id))
                    foreach (var w in r.warnings) sb.AppendLine("| " + Cell(r.id) + " | " + r.role + " | " + Cell(w) + " |");
                sb.AppendLine();
            }
            sb.AppendLine("## Every part");
            sb.AppendLine();
            foreach (var group in Results.GroupBy(r => r.role).OrderBy(g => g.Key)) {
                sb.AppendLine("### " + PartStandards.All[group.Key].title + " (" + group.Count() + ")");
                sb.AppendLine();
                sb.AppendLine("| Part | Result | In the list | Holes | Triangles | Weight | Made in |");
                sb.AppendLine("|---|---|---|---|---|---|---|");
                foreach (var r in group.OrderBy(r => r.id)) {
                    var state = r.problems.Count > 0 ? "problem" : r.warnings.Count > 0 ? "warning" : "pass";
                    var inList = r.listed ? "yes" : r.leftOut != null ? "left out: " + r.leftOut : "**missing**";
                    sb.AppendLine("| " + Cell(r.id) + " | " + state + " | " + Cell(inList) + " | " + r.holes + " | " + r.triangles.ToString("N0", CultureInfo.InvariantCulture)
                                  + " | " + (r.grams > 0 ? r.grams.ToString("0.#", CultureInfo.InvariantCulture) + " g" : "-") + " | " + Mathf.RoundToInt(r.ms) + " ms |");
                }
                sb.AppendLine();
            }
            ReportPath = Path.Combine(root, "Part check results.md");
            File.WriteAllText(ReportPath, sb.ToString());
            File.WriteAllText(Path.Combine(root, "Part standards.md"), StandardsText());
        }

        /// <summary>The standard every part is held to, by role.</summary>
        public static string StandardsText() {
            var sb = new StringBuilder();
            sb.AppendLine("# Part standards");
            sb.AppendLine();
            sb.AppendLine("What every part in Protobot must do, by its role (`Assets/ProtobotRebuilt/Scripts/Builds/PartStandards.cs`). "
                          + "`PartChecker` (Tools > Protobot > Check Every Part, in Play mode) makes every part in every size and checks it; "
                          + "the latest results are in `Docs/Part check results.md`.");
            sb.AppendLine();
            sb.AppendLine("## Every part");
            sb.AppendLine();
            sb.AppendLine("- It can be made from its id and keeps that id (saved builds open it the same).");
            sb.AppendLine("- It has a model that's drawn, can be clicked and is readable (the saw, the drill and the hole finder work on it), at its real size in inches.");
            sb.AppendLine("- It has a weight (the parts list total and Simulate's masses).");
            sb.AppendLine("- Every hole is where the model has an opening, sits on the part and isn't doubled.");
            sb.AppendLine("- It is in the parts list, or left out by a written rule (pre-cut copies, full-length stock, templates, VEX IQ...).");
            sb.AppendLine("- No lag: it's made in under " + SlowMs + " ms; models over " + HeavyTriangles.ToString("N0", CultureInfo.InvariantCulture)
                          + " triangles and parts with over 400 holes are flagged.");
            sb.AppendLine();
            foreach (var standard in PartStandards.All.Values) {
                sb.AppendLine("## " + standard.title);
                sb.AppendLine();
                foreach (var use in standard.uses) sb.AppendLine("- " + use);
                var checks = new List<string>();
                if (standard.needsHoles) checks.Add("has holes");
                if (standard.cuttable) checks.Add("the saw can cut it");
                switch (standard.role) {
                    case Role.Rotor: checks.Add("goes on a shaft or screw by its middle hole"); checks.Add("gears and sprockets: teeth counted"); break;
                    case Role.Spacer: checks.Add("goes on a shaft or screw by its middle hole"); break;
                    case Role.Screw: checks.Add("acts as a screw with a known length"); break;
                    case Role.Nut: checks.Add("its hole is threaded"); break;
                    case Role.Standoff: checks.Add("threaded holes"); break;
                    case Role.Shaft: checks.Add("acts as a shaft"); break;
                    case Role.Kit: checks.Add("the gear kit measures it; screws and worms: the thread's lead found"); break;
                    case Role.Motor: checks.Add("drives (MotorDrive)"); checks.Add("has a port"); checks.Add("can't be cut"); break;
                    case Role.Sensor: checks.Add("is a device with readings"); checks.Add("has a port"); checks.Add("can't be cut"); break;
                    case Role.Electronics: checks.Add("can't be cut"); break;
                    case Role.Pneumatic: checks.Add("cylinders move"); break;
                }
                if (checks.Count > 0) sb.AppendLine("- Checked: " + string.Join("; ", checks) + ".");
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }
}
