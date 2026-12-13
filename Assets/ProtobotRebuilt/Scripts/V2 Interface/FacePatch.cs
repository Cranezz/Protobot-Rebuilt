using System.Collections.Generic;
using Protobot.Geometry;
using UnityEngine;

namespace Protobot.Interface {
    /// <summary>
    /// V2 (build 186): the flat face of a part under a ray hit, as CAD picks a face: every triangle joined to the one hit
    /// (through shared edges, vertices welded by place) lying in the same plane. Gives its outline (edges only one of its
    /// triangles uses) and triangles for drawing it highlighted. Meshes are read once and kept (by mesh), faces by triangle.
    /// </summary>
    public sealed class FacePatch {
        public Transform transform;
        private Shape shape;

        public Vector3 Normal => transform.TransformDirection(shape.localNormal).normalized;
        public Vector3 Middle => transform.TransformPoint(shape.localPoint);
        public int Triangles => shape.members.Count;

        // A face as measured in the mesh (shared by every part using that mesh).
        private sealed class Shape {
            public Vector3 localNormal, localPoint;
            public readonly List<Vector3> localEdges = new();      // pairs
            public readonly List<Vector3> localTriangles = new();  // threes (only for faces of up to MaxFill triangles)
            public readonly List<int> members = new();
        }

        private const int MaxTriangles = 40000, MaxFill = 1500;

        private sealed class MeshData {
            public Vector3[] vertices;
            public int[] triangles;
            public int[] weld;
            public Vector3[] normals;   // per triangle
            public float[] offsets;     // per triangle: normal · a vertex
            public Dictionary<long, List<int>> edgeTriangles;
            public readonly Dictionary<int, Shape> faces = new();
        }

        private static readonly Dictionary<Mesh, MeshData> meshes = new();

        /// <summary>The flat face the hit lies on (null: not a mesh collider, or the mesh can't be read).</summary>
        public static FacePatch At(RaycastHit hit) {
            if (hit.collider is not MeshCollider meshCollider || meshCollider.convex || hit.triangleIndex < 0) return null;
            var mesh = meshCollider.sharedMesh;
            if (mesh == null || !mesh.isReadable) return null;
            var data = Data(mesh);
            if (data == null || hit.triangleIndex >= data.normals.Length) return null;
            var seed = hit.triangleIndex;
            if (!data.faces.TryGetValue(seed, out var face)) {
                face = Grow(data, seed);
                // every triangle of the face finds it again
                foreach (var t in face.members) data.faces[t] = face;
            }
            return new FacePatch { transform = meshCollider.transform, shape = face };
        }

        private static MeshData Data(Mesh mesh) {
            if (meshes.TryGetValue(mesh, out var data)) return data;
            if (meshes.Count > 200) meshes.Clear();
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            if (triangles.Length / 3 > 600000) return meshes[mesh] = null;
            data = new MeshData { vertices = vertices, triangles = triangles };
            // weld by place (1e-4 of a unit)
            var byPlace = new Dictionary<Vector3Int, int>();
            data.weld = new int[vertices.Length];
            for (var i = 0; i < vertices.Length; i++) {
                var v = vertices[i];
                var key = new Vector3Int(Mathf.RoundToInt(v.x * 10000f), Mathf.RoundToInt(v.y * 10000f), Mathf.RoundToInt(v.z * 10000f));
                if (!byPlace.TryGetValue(key, out var id)) byPlace[key] = id = i;
                data.weld[i] = id;
            }
            var count = triangles.Length / 3;
            data.normals = new Vector3[count];
            data.offsets = new float[count];
            data.edgeTriangles = new Dictionary<long, List<int>>(count * 2, EdgeKeys.Comparer);
            for (var t = 0; t < count; t++) {
                var a = vertices[triangles[t * 3]];
                var b = vertices[triangles[t * 3 + 1]];
                var c = vertices[triangles[t * 3 + 2]];
                var n = Vector3.Cross(b - a, c - a);
                n = n.sqrMagnitude > 1e-20f ? n.normalized : Vector3.zero;
                data.normals[t] = n;
                data.offsets[t] = Vector3.Dot(n, a);
                for (var k = 0; k < 3; k++) {
                    var key = EdgeKeys.Of(data.weld[triangles[t * 3 + k]], data.weld[triangles[t * 3 + (k + 1) % 3]]);
                    if (!data.edgeTriangles.TryGetValue(key, out var list)) data.edgeTriangles[key] = list = new List<int>(2);
                    list.Add(t);
                }
            }
            meshes[mesh] = data;
            return data;
        }

        private static Shape Grow(MeshData data, int seed) {
            var face = new Shape();
            var n0 = data.normals[seed];
            var d0 = data.offsets[seed];
            var inFace = new HashSet<int> { seed };
            var queue = new Queue<int>();
            queue.Enqueue(seed);
            var tris = data.triangles;
            var flat = n0 != Vector3.zero;
            // A plane: 0.5° and a thousandth of a unit; nothing joins a triangle that has no normal.
            const float cosLimit = 0.99996f;
            while (flat && queue.Count > 0 && inFace.Count < MaxTriangles) {
                var t = queue.Dequeue();
                for (var k = 0; k < 3; k++) {
                    var key = EdgeKeys.Of(data.weld[tris[t * 3 + k]], data.weld[tris[t * 3 + (k + 1) % 3]]);
                    foreach (var other in data.edgeTriangles[key]) {
                        if (inFace.Contains(other)) continue;
                        if (Vector3.Dot(data.normals[other], n0) < cosLimit || Mathf.Abs(data.offsets[other] - d0) > 0.001f) continue;
                        inFace.Add(other);
                        queue.Enqueue(other);
                    }
                }
            }
            face.members.AddRange(inFace);
            face.localNormal = n0;
            var sum = Vector3.zero;
            var edgeUse = new Dictionary<long, int>(EdgeKeys.Comparer);
            foreach (var t in inFace)
                for (var k = 0; k < 3; k++) {
                    var key = EdgeKeys.Of(data.weld[tris[t * 3 + k]], data.weld[tris[t * 3 + (k + 1) % 3]]);
                    edgeUse[key] = edgeUse.TryGetValue(key, out var c) ? c + 1 : 1;
                }
            foreach (var t in inFace) {
                for (var k = 0; k < 3; k++) {
                    var i0 = tris[t * 3 + k];
                    var i1 = tris[t * 3 + (k + 1) % 3];
                    if (edgeUse[EdgeKeys.Of(data.weld[i0], data.weld[i1])] != 1) continue;
                    face.localEdges.Add(data.vertices[i0]);
                    face.localEdges.Add(data.vertices[i1]);
                }
                sum += data.vertices[tris[t * 3]];
                if (inFace.Count <= MaxFill)
                    for (var k = 0; k < 3; k++) face.localTriangles.Add(data.vertices[tris[t * 3 + k]]);
            }
            face.localPoint = sum / Mathf.Max(1, inFace.Count);
            return face;
        }

        /// <summary>Draws the face on the overlay: its outline, and a see-through fill when it isn't huge.</summary>
        public void Draw(Color color, float width = 2.5f) {
            if (transform == null) return;
            var fill = new Color(color.r, color.g, color.b, 0.22f);
            var points = new List<Vector2>(3) { Vector2.zero, Vector2.zero, Vector2.zero };
            var tris = shape.localTriangles;
            for (var i = 0; i + 2 < tris.Count; i += 3) {
                if (!Overlay.ToScreen(transform.TransformPoint(tris[i]), out var a)) continue;
                if (!Overlay.ToScreen(transform.TransformPoint(tris[i + 1]), out var b)) continue;
                if (!Overlay.ToScreen(transform.TransformPoint(tris[i + 2]), out var c)) continue;
                points[0] = a;
                points[1] = b;
                points[2] = c;
                Overlay.Fan(points, fill);
            }
            var edges = shape.localEdges;
            for (var i = 0; i + 1 < edges.Count; i += 2)
                Overlay.Line(transform.TransformPoint(edges[i]), transform.TransformPoint(edges[i + 1]), color, width);
        }
    }
}
