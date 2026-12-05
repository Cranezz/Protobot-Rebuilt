using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Protobot.Game {
    /// <summary>
    /// V2 (Phase B of Docs/Arena plan.md, private replays). A player can keep their robot private (Profile > Private
    /// robot in replays, PlayerPrefs `V2.Replay.Private`):
    /// - their leaderboard replays keep the whole robot (the leaderboard is never simplified) but say `cloaked`, and every
    ///   viewer draws its parts with the cloak shader (the field behind bent through it, a bright edge); leaderboard
    ///   replays can't be saved from the viewer;
    /// - a replay they save to send (the viewer's Save replay…) is `coarse`: no build, no parts list, no custom parts or
    ///   program, each robot body only as its rough shape (`ReplayShape`: filled cells of 1/2", insides filled), drawn
    ///   cloaked too.
    /// Replays kept in the player's own Replays folder stay whole: they're on their own computer.
    /// </summary>
    public static class ReplayPrivacy {
        private const string Key = "V2.Replay.Private";
        public const float Cell = 0.5f;          // inches
        private const int MaxCells = 120;        // per axis (a bigger body gets bigger cells)

        public static bool Private {
            get => PlayerPrefs.GetInt(Key, 0) == 1;
            set {
                if (value == Private) return;
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
                Builds.ActionLog.Write("online", "replays private " + value);
                _ = Online.Accounts.UpdateReplayPrivacy();   // the replays already on the leaderboard follow
            }
        }

        // ------------------------------------------------------------------ the cloak

        private static Material cloak;

        /// <summary>The cloak material (Resources/Replays/Cloak, the Protobot/Cloak shader).</summary>
        public static Material Cloak {
            get {
                if (cloak != null) return cloak;
                cloak = Resources.Load<Material>("Replays/Cloak");
                if (cloak == null) {
                    var shader = Shader.Find("Protobot/Cloak");
                    if (shader != null) cloak = new Material(shader) { name = "Cloak" };
                }
                return cloak;
            }
        }

        private static CameraOverrideOption? savedColor;
        private static Camera colorCamera;

        /// <summary>The cloak reads the camera's opaque copy, which the app normally doesn't make (it costs a copy a
        /// frame): on for the main camera while a cloaked replay plays.</summary>
        public static void CameraCopy(bool on) {
            if (on) {
                var camera = Camera.main;
                if (camera == null || !camera.TryGetComponent<UniversalAdditionalCameraData>(out var data)) return;
                if (savedColor == null) {
                    savedColor = data.requiresColorOption;
                    colorCamera = camera;
                }
                data.requiresColorOption = CameraOverrideOption.On;
            }
            else if (savedColor != null) {
                if (colorCamera != null && colorCamera.TryGetComponent<UniversalAdditionalCameraData>(out var data)) data.requiresColorOption = savedColor.Value;
                savedColor = null;
                colorCamera = null;
            }
        }

        // ------------------------------------------------------------------ coarse replays

        /// <summary>A copy of a replay with the robot as rough shapes only (made from the bodies the viewer drew:
        /// `bodies[i]` holds object i's meshes in its own frame).</summary>
        public static ReplayFile Coarse(ReplayFile full, Transform[] bodies) {
            var copy = JsonUtility.FromJson<ReplayFile>(JsonUtility.ToJson(full));
            copy.version = Math.Max(copy.version, 2);
            copy.coarse = true;
            copy.cloaked = true;
            copy.build = new Builds.BuildData { version = full.build != null ? full.build.version : Application.version, parts = new Builds.ObjectData[0] };
            copy.customParts = new Custom.CustomPartData[0];
            for (var i = 0; i < copy.objects.Length; i++) {
                var o = copy.objects[i];
                if (!o.robot) continue;
                o.shape = i < bodies.Length && bodies[i] != null ? ShapeOf(bodies[i]) : null;
                o.proxies = new ReplayProxy[0];
            }
            return copy;
        }

        /// <summary>The filled 1/2" cells of every mesh under `body`, in its frame, with enclosed cells filled.</summary>
        public static ReplayShape ShapeOf(Transform body) {
            var toBody = body.worldToLocalMatrix;
            var filters = body.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null && f.sharedMesh.isReadable && f.name != "Shape").ToList();
            if (filters.Count == 0) return null;
            var bounds = new Bounds();
            var any = false;
            foreach (var f in filters) {
                var m = toBody * f.transform.localToWorldMatrix;
                var b = f.sharedMesh.bounds;
                for (var c = 0; c < 8; c++) {
                    var corner = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1)));
                    if (!any) { bounds = new Bounds(corner, Vector3.zero); any = true; }
                    else bounds.Encapsulate(corner);
                }
            }
            var cell = Mathf.Max(Cell, bounds.size.x / (MaxCells - 2), bounds.size.y / (MaxCells - 2), bounds.size.z / (MaxCells - 2));
            var origin = bounds.min - Vector3.one * cell;   // one empty cell all round (the outside flood starts there)
            var nx = Mathf.CeilToInt(bounds.size.x / cell) + 3;
            var ny = Mathf.CeilToInt(bounds.size.y / cell) + 3;
            var nz = Mathf.CeilToInt(bounds.size.z / cell) + 3;
            var filled = new bool[nx * ny * nz];
            void Mark(Vector3 p) {
                var x = (int)((p.x - origin.x) / cell);
                var y = (int)((p.y - origin.y) / cell);
                var z = (int)((p.z - origin.z) / cell);
                if (x < 0 || y < 0 || z < 0 || x >= nx || y >= ny || z >= nz) return;
                filled[x + nx * (y + ny * z)] = true;
            }
            var vertexCache = new Dictionary<Mesh, (Vector3[] v, int[] t)>();
            foreach (var f in filters) {
                var mesh = f.sharedMesh;
                if (!vertexCache.TryGetValue(mesh, out var data)) vertexCache[mesh] = data = (mesh.vertices, mesh.triangles);
                var m = toBody * f.transform.localToWorldMatrix;
                var v = new Vector3[data.v.Length];
                for (var i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(data.v[i]);
                var t = data.t;
                for (var i = 0; i + 2 < t.Length; i += 3) {
                    var a = v[t[i]]; var b = v[t[i + 1]]; var c = v[t[i + 2]];
                    var longest = Mathf.Max((b - a).sqrMagnitude, (c - b).sqrMagnitude, (a - c).sqrMagnitude);
                    if (longest <= cell * cell * 0.25f) {
                        Mark(a);
                        continue;
                    }
                    // a bigger triangle: points over it no further apart than half a cell
                    var steps = Mathf.Min(400, Mathf.CeilToInt(Mathf.Sqrt(longest) / (cell * 0.5f)));
                    for (var s = 0; s <= steps; s++)
                        for (var u = 0; u <= steps - s; u++) {
                            var w = steps - s - u;
                            Mark((a * s + b * u + c * w) / steps);
                        }
                }
            }
            // what the outside can't reach is inside the robot: filled
            var outside = new bool[filled.Length];
            var queue = new Queue<int>();
            outside[0] = true;
            queue.Enqueue(0);
            while (queue.Count > 0) {
                var i = queue.Dequeue();
                var x = i % nx; var y = i / nx % ny; var z = i / (nx * ny);
                void Try(int xx, int yy, int zz) {
                    if (xx < 0 || yy < 0 || zz < 0 || xx >= nx || yy >= ny || zz >= nz) return;
                    var j = xx + nx * (yy + ny * zz);
                    if (outside[j] || filled[j]) return;
                    outside[j] = true;
                    queue.Enqueue(j);
                }
                Try(x - 1, y, z); Try(x + 1, y, z); Try(x, y - 1, z); Try(x, y + 1, z); Try(x, y, z - 1); Try(x, y, z + 1);
            }
            var bits = new byte[(filled.Length + 7) / 8];
            var count = 0;
            for (var i = 0; i < filled.Length; i++)
                if (!outside[i]) {
                    bits[i >> 3] |= (byte)(1 << (i & 7));
                    count++;
                }
            if (count == 0) return null;
            using var stream = new MemoryStream();
            using (var gzip = new GZipStream(stream, System.IO.Compression.CompressionLevel.Optimal, true)) gzip.Write(bits, 0, bits.Length);
            return new ReplayShape { origin = origin, cell = cell, x = nx, y = ny, z = nz, bits = Convert.ToBase64String(stream.ToArray()) };
        }

        private static readonly Dictionary<string, Mesh> shapeMeshes = new();

        /// <summary>The shape's surface, rounded a little (shared corners, smoothed twice), in the body's frame.</summary>
        public static Mesh MeshOf(ReplayShape shape) {
            if (shape == null || string.IsNullOrEmpty(shape.bits) || shape.x <= 0 || shape.y <= 0 || shape.z <= 0) return null;
            if (shapeMeshes.TryGetValue(shape.bits, out var cached) && cached != null) return cached;
            byte[] bits;
            try {
                using var input = new MemoryStream(Convert.FromBase64String(shape.bits));
                using var gzip = new GZipStream(input, CompressionMode.Decompress);
                using var output = new MemoryStream();
                gzip.CopyTo(output);
                bits = output.ToArray();
            }
            catch { return null; }
            int nx = shape.x, ny = shape.y, nz = shape.z;
            if ((long)nx * ny * nz > 8L * bits.Length + 8) return null;
            bool Filled(int x, int y, int z) {
                if (x < 0 || y < 0 || z < 0 || x >= nx || y >= ny || z >= nz) return false;
                var i = x + nx * (y + ny * z);
                return (bits[i >> 3] & (1 << (i & 7))) != 0;
            }
            var corners = new Dictionary<int, int>();
            var vertices = new List<Vector3>();
            var quads = new List<int>();
            int Corner(int x, int y, int z) {
                var key = x + (nx + 1) * (y + (ny + 1) * z);
                if (corners.TryGetValue(key, out var index)) return index;
                index = vertices.Count;
                vertices.Add(shape.origin + new Vector3(x, y, z) * shape.cell);
                corners[key] = index;
                return index;
            }
            void Quad(int a, int b, int c, int d) { quads.Add(a); quads.Add(b); quads.Add(c); quads.Add(d); }
            for (var z = 0; z < nz; z++)
                for (var y = 0; y < ny; y++)
                    for (var x = 0; x < nx; x++) {
                        if (!Filled(x, y, z)) continue;
                        // each face toward an empty cell (turned to face out when made into triangles)
                        if (!Filled(x - 1, y, z)) Quad(Corner(x, y, z), Corner(x, y + 1, z), Corner(x, y + 1, z + 1), Corner(x, y, z + 1));
                        if (!Filled(x + 1, y, z)) Quad(Corner(x + 1, y, z), Corner(x + 1, y, z + 1), Corner(x + 1, y + 1, z + 1), Corner(x + 1, y + 1, z));
                        if (!Filled(x, y - 1, z)) Quad(Corner(x, y, z), Corner(x, y, z + 1), Corner(x + 1, y, z + 1), Corner(x + 1, y, z));
                        if (!Filled(x, y + 1, z)) Quad(Corner(x, y + 1, z), Corner(x + 1, y + 1, z), Corner(x + 1, y + 1, z + 1), Corner(x, y + 1, z + 1));
                        if (!Filled(x, y, z - 1)) Quad(Corner(x, y, z), Corner(x + 1, y, z), Corner(x + 1, y + 1, z), Corner(x, y + 1, z));
                        if (!Filled(x, y, z + 1)) Quad(Corner(x, y, z + 1), Corner(x, y + 1, z + 1), Corner(x + 1, y + 1, z + 1), Corner(x + 1, y, z + 1));
                    }
            if (quads.Count == 0) return null;
            // rounded off: Taubin smoothing (shrink then grow back) over the quads' edges
            var neighbours = new List<int>[vertices.Count];
            for (var i = 0; i < neighbours.Length; i++) neighbours[i] = new List<int>(6);
            void Link(int a, int b) {
                if (!neighbours[a].Contains(b)) neighbours[a].Add(b);
                if (!neighbours[b].Contains(a)) neighbours[b].Add(a);
            }
            for (var q = 0; q < quads.Count; q += 4) {
                Link(quads[q], quads[q + 1]); Link(quads[q + 1], quads[q + 2]); Link(quads[q + 2], quads[q + 3]); Link(quads[q + 3], quads[q]);
            }
            var points = vertices.ToArray();
            var next = new Vector3[points.Length];
            foreach (var factor in new[] { 0.5f, -0.53f, 0.5f, -0.53f }) {
                for (var i = 0; i < points.Length; i++) {
                    var around = Vector3.zero;
                    foreach (var j in neighbours[i]) around += points[j];
                    next[i] = neighbours[i].Count == 0 ? points[i] : points[i] + factor * (around / neighbours[i].Count - points[i]);
                }
                (points, next) = (next, points);
            }
            var triangles = new int[quads.Count / 4 * 6];
            for (int q = 0, t = 0; q < quads.Count; q += 4, t += 6) {
                // (the quads go round counterclockwise seen from outside; Unity's front faces are clockwise)
                triangles[t] = quads[q]; triangles[t + 1] = quads[q + 2]; triangles[t + 2] = quads[q + 1];
                triangles[t + 3] = quads[q]; triangles[t + 4] = quads[q + 3]; triangles[t + 5] = quads[q + 2];
            }
            var mesh = new Mesh { name = "Private robot shape" };
            if (points.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = points;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            shapeMeshes[shape.bits] = mesh;
            return mesh;
        }

        /// <summary>Frees the shape meshes made for the last coarse replay.</summary>
        public static void ForgetMeshes() {
            foreach (var m in shapeMeshes.Values) if (m != null) UnityEngine.Object.Destroy(m);
            shapeMeshes.Clear();
        }
    }

    /// <summary>V2 (Phase B): a robot body's rough shape: x * y * z cells of `cell` inches from `origin` (in the body's
    /// frame), one bit each (x fastest), gzipped, base64.</summary>
    [Serializable]
    public class ReplayShape {
        public Vector3 origin;
        public float cell = ReplayPrivacy.Cell;
        public int x, y, z;
        public string bits;
    }
}
