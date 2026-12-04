using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Protobot.Builds;
using UnityEngine;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import): the shape of every Protobot part (`ShapeSignature`), baked once by
    /// `PartSignatures.Bake()` (Play mode; Tools > Protobot > Bake Part Shapes) into `Resources/Parts/Signatures.json`
    /// and read by the recognizer. Families sized by a free number (hole counts, shaft lengths) are baked at a few
    /// sizes so the recognizer can work out the size from a length; the exact part is then made and measured live.
    /// Also measures parts live (`Measure`, `Samples`) for turning a match onto a body.</summary>
    public static class PartSignatures {
        [Serializable]
        public class Entry {
            public string id, type, p1, p2, name;
            public bool sized;          // p2 is a free number (holes, inches): other sizes exist
            public bool listed;         // in the parts list (others: old builds' parts, duplicates of listed ones)
            public ShapeSignature shape;
        }

        [Serializable]
        private class File {
            public int version = Version;
            public List<Entry> entries = new();
        }

        public const int Version = 2;
        private static List<Entry> entries;
        public static string ResourcePath => "Parts/Signatures";
        public static string AssetPath => Path.Combine(Application.dataPath, "ProtobotRebuilt/Resources/Parts/Signatures.json");

        public static IReadOnlyList<Entry> All {
            get {
                if (entries != null) return entries;
                var text = Resources.Load<TextAsset>(ResourcePath);
                entries = new List<Entry>();
                if (text != null) {
                    var file = JsonUtility.FromJson<File>(text.text);
                    if (file != null && file.version == Version) entries = file.entries;
                }
                return entries;
            }
        }

        // ------------------------------------------------------------------ measuring a part

        private static readonly Vector3 Spot = new(9000f, -9000f, 9000f);

        /// <summary>The part's drawn triangles in its own frame (position/turn of its root; any scale kept), inches.
        /// Hole colliders, hidden renderers and overlays left out.</summary>
        public static void Measure(GameObject part, List<Vector3> vertices, List<int> triangles) {
            var root = part.transform;
            var inverse = Quaternion.Inverse(root.rotation);
            foreach (var filter in part.GetComponentsInChildren<MeshFilter>(true)) {
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                if (filter.gameObject.layer == 11 || filter.CompareTag("HoleCollider")) continue;
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null || !renderer.enabled || !filter.gameObject.activeInHierarchy) continue;
                var local = filter.transform;
                var start = vertices.Count;
                foreach (var v in mesh.vertices) vertices.Add(inverse * (local.TransformPoint(v) - root.position));
                var flip = local.lossyScale.x * local.lossyScale.y * local.lossyScale.z < 0;
                for (var s = 0; s < mesh.subMeshCount; s++) {
                    if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                    var tris = mesh.GetTriangles(s);
                    for (var i = 0; i + 2 < tris.Length; i += 3) {
                        triangles.Add(start + tris[i]);
                        triangles.Add(start + (flip ? tris[i + 2] : tris[i + 1]));
                        triangles.Add(start + (flip ? tris[i + 1] : tris[i + 2]));
                    }
                }
            }
        }

        public class Model {
            public string id, name;
            public ShapeSignature shape;
            public Vector3[] samples;     // points on its surface, its frame
            public Vector3[] normals;     // their face normals
            public List<Vector3> vertices = new();
            public List<int> triangles = new();
            public Recognizer.PointGrid Grid;   // nearest-point lookups on `samples`, made when first needed
            private bool facesDone;
            private Quaternion? faces;
            /// <summary>Its big flat faces' frame (`Recognizer.FaceFrame`), worked out when first asked.</summary>
            public Quaternion? Faces {
                get {
                    if (!facesDone) { faces = Recognizer.FaceFrame(vertices, triangles); facesDone = true; }
                    return faces;
                }
            }
        }

        private static readonly Dictionary<string, Model> models = new();

        /// <summary>The part made once far away, measured and sampled (kept for the session).</summary>
        public static Model Live(string id) {
            if (models.TryGetValue(id, out var cached)) return cached;
            Model model = null;
            GameObject part = null;
            try {
                part = PartsManager.GeneratePart(id, Spot, Quaternion.identity);
                if (part != null) {
                    var named = part.GetComponent<Parts_List.PartName>();
                    model = new Model { id = id, name = named != null && !string.IsNullOrEmpty(named.name) ? named.name : part.name };
                    Measure(part, model.vertices, model.triangles);
                    if (model.triangles.Count >= 3) {
                        model.shape = ShapeSignature.Of(model.vertices, model.triangles);
                        var count = SampleCount(model.shape.area);
                        model.normals = new Vector3[count];
                        model.samples = Sample(model.vertices, model.triangles, 0, model.triangles.Count / 3, count, id.GetHashCode(), model.normals);
                    }
                    else model = null;
                }
            }
            catch (Exception e) {
                Debug.LogWarning("[CadImport] can't make " + id + ": " + e.Message);
                model = null;
            }
            finally {
                if (part != null) UnityEngine.Object.DestroyImmediate(part);
            }
            models[id] = model;
            return model;
        }

        /// <summary>Enough points for about one every 0.04" of surface (1,000 to 25,000).</summary>
        public static int SampleCount(float area) => Mathf.Clamp(Mathf.CeilToInt(area / (0.04f * 0.04f)), 1000, 25000);

        /// <summary>`count` points spread evenly (by area) over triangles [first, first + n).</summary>
        public static Vector3[] Sample(IList<Vector3> vertices, IList<int> triangles, int first, int n, int count, int seed) =>
            Sample(vertices, triangles, first, n, count, seed, null);

        /// <summary>As Sample, also giving each point's face normal (the triangle's, outward for a closed mesh).</summary>
        public static Vector3[] Sample(IList<Vector3> vertices, IList<int> triangles, int first, int n, int count, int seed, Vector3[] normals) {
            var cumulative = new double[n];
            double total = 0;
            for (var t = 0; t < n; t++) {
                var i = (first + t) * 3;
                var a = vertices[triangles[i]];
                total += Vector3.Cross(vertices[triangles[i + 1]] - a, vertices[triangles[i + 2]] - a).magnitude;
                cumulative[t] = total;
            }
            var random = new System.Random(seed);
            var points = new Vector3[count];
            for (var k = 0; k < count; k++) {
                var r = random.NextDouble() * total;
                var t = Array.BinarySearch(cumulative, r);
                if (t < 0) t = ~t;
                t = Mathf.Clamp(t, 0, n - 1);
                var i = (first + t) * 3;
                var u = (float)random.NextDouble();
                var v = (float)random.NextDouble();
                if (u + v > 1) { u = 1 - u; v = 1 - v; }
                var a = vertices[triangles[i]];
                points[k] = a + u * (vertices[triangles[i + 1]] - a) + v * (vertices[triangles[i + 2]] - a);
                if (normals != null) normals[k] = Vector3.Cross(vertices[triangles[i + 1]] - a, vertices[triangles[i + 2]] - a).normalized;
            }
            return points;
        }

        /// <summary>The part's name ("C-Channel 1x2x1 (25 holes)"), for messages.</summary>
        public static string NameOf(string id) {
            var entry = All.FirstOrDefault(e => e.id == id);
            if (entry?.name != null) return entry.name;
            return Live(id)?.name ?? id;
        }

        // ------------------------------------------------------------------ baking

        public static bool Baking { get; private set; }
        public static string Progress { get; private set; } = "";

        /// <summary>Measures every part (Play mode) and writes Signatures.json. ~1 min.</summary>
        public static void Bake() {
            if (Baking || !Application.isPlaying) return;
            var host = new GameObject("Part Shape Baker").AddComponent<Baker>();
            host.StartCoroutine(host.Run());
        }

        private class Baker : MonoBehaviour {
            public IEnumerator Run() {
                Baking = true;
                var file = new File();
                var ids = new List<(string id, bool sized)>();
                try {
                    foreach (var (id, _) in PartChecker.Everything(null)) ids.Add((id, false));
                    ids.AddRange(SizedExtras());
                }
                catch (Exception e) {
                    Debug.LogException(e);
                }
                var sizedTypes = new HashSet<string>(ids.Where(x => x.sized).Select(x => Family(x.id)));
                var listed = PartChecker.Listed();
                var done = new HashSet<string>();
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (var k = 0; k < ids.Count; k++) {
                    var id = ids[k].id;
                    if (!done.Add(id)) continue;
                    var role = PartStandards.RoleOf(id);
                    if (role == PartStandards.Role.Strand || role == PartStandards.Role.Custom) continue;
                    Progress = "measuring " + (k + 1) + " of " + ids.Count + ": " + id;
                    var model = Live(id);
                    models.Remove(id);   // don't keep the bake's meshes
                    if (model?.shape != null) {
                        var parts = id.Split('-');
                        file.entries.Add(new Entry {
                            id = id, type = parts[0], p1 = parts.Length > 1 ? parts[1] : null, p2 = parts.Length > 2 ? parts[2] : null,
                            sized = sizedTypes.Contains(Family(id)), shape = model.shape, name = model.name, listed = listed(id),
                        });
                    }
                    if (watch.ElapsedMilliseconds > 40) {
                        watch.Restart();
                        yield return null;
                    }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
                System.IO.File.WriteAllText(AssetPath, JsonUtility.ToJson(file));
                entries = file.entries;
                Recognizer.Forget();
                Progress = "baked " + file.entries.Count + " part shapes";
                Debug.Log("[CadImport] " + Progress + " -> " + AssetPath);
                Baking = false;
                Destroy(gameObject);
            }
        }

        public static string Family(string id) {
            var parts = id.Split('-');
            return parts.Length > 2 ? parts[0] + "-" + parts[1] : parts[0];
        }

        // Types whose second size is a free number: a few sizes across their range, so length -> size can be fitted.
        private static IEnumerable<(string, bool)> SizedExtras() {
            foreach (var type in PartsManager.partTypes.Where(t => t != null).GroupBy(t => t.id).Select(g => g.First())) {
                var generator = type.GetComponent<PartGenerator>();
                if (generator == null || !generator.UsesTwoParams || !generator.param2.custom) continue;
                var keep1 = generator.param1.value;
                var keep2 = generator.param2.value;
                var options = generator.param1.custom ? new List<string> { keep1 } : generator.GetParam1Options() ?? new List<string>();
                foreach (var p1 in options) {
                    generator.param1.value = p1;
                    try { generator.GetParam2Options(); } catch { }
                    var limits = generator.param2.customLimits;
                    var lo = Mathf.Max(1f, limits.x);
                    var hi = limits.y > lo ? limits.y : lo + 10f;
                    foreach (var f in new[] { 0f, 0.5f, 1f }) {
                        var size = Mathf.Round(Mathf.Lerp(lo, hi, f));
                        yield return (type.id + "-" + p1 + "-" + size.ToString(System.Globalization.CultureInfo.InvariantCulture), true);
                    }
                }
                generator.param1.value = keep1;
                generator.param2.value = keep2;
            }
        }
    }
}
