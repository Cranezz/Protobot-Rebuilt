using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Protobot.Polycarb {
    // V2 (build 203, #44): a part's whole model as the plastic editor shows it: one mesh in the part's own space (inches),
    // its materials, its holes, and the solid the overlap is worked out from. Made from a part in the build, or made again
    // from the part's id when a piece is reopened. Nothing of it is in the build.
    public class GuideModel {
        public Mesh mesh;
        public Material[] materials;
        public Bounds bounds;
        public PartOverlap.Solid solid;
        public readonly List<(Vector3 center, Vector3 axis)> holes = new();

        /// <summary>The model of a part in the scene; <paramref name="shown"/> tells which hidden renderers count too.</summary>
        public static GuideModel Of(GameObject part, System.Func<Renderer, bool> shown = null) {
            if (part == null) return null;
            var toPart = Matrix4x4.TRS(part.transform.position, part.transform.rotation, Vector3.one).inverse;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new Dictionary<Material, List<int>>();
            var order = new List<Material>();
            foreach (var renderer in part.GetComponentsInChildren<MeshRenderer>()) {
                if (!renderer.enabled && (shown == null || !shown(renderer))) continue;
                // Not its hole markers, a drawing on plastic, or another part held by it.
                if (renderer.GetComponent<HoleCollider>() != null || renderer.GetComponent<HoleFace>() != null || renderer.name == "Drawing") continue;
                var owner = renderer.GetComponentInParent<SavedObject>();
                if (owner != null && owner.gameObject != part) continue;
                if (!renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
                var source = filter.sharedMesh;
                var matrix = toPart * renderer.transform.localToWorldMatrix;
                var turn = matrix.inverse.transpose;
                var mirrored = matrix.determinant < 0f;
                var first = vertices.Count;
                foreach (var v in source.vertices) vertices.Add(matrix.MultiplyPoint3x4(v));
                var n = source.normals;
                var uv = source.uv;
                for (var i = 0; i < source.vertexCount; i++) {
                    normals.Add(n.Length > i ? turn.MultiplyVector(n[i]).normalized : Vector3.up);
                    uvs.Add(uv.Length > i ? uv[i] : Vector2.zero);
                }
                var paint = renderer.sharedMaterials;
                for (var sub = 0; sub < source.subMeshCount; sub++) {
                    var material = paint.Length == 0 ? null : paint[Mathf.Min(sub, paint.Length - 1)];
                    if (material == null || source.GetTopology(sub) != MeshTopology.Triangles) continue;
                    if (!triangles.TryGetValue(material, out var list)) {
                        triangles[material] = list = new List<int>();
                        order.Add(material);
                    }
                    var t = source.GetTriangles(sub);
                    for (var i = 0; i + 2 < t.Length; i += 3) {
                        list.Add(first + t[i]);
                        list.Add(first + t[mirrored ? i + 2 : i + 1]);
                        list.Add(first + t[mirrored ? i + 1 : i + 2]);
                    }
                }
            }
            if (order.Count == 0) return null;
            var model = new GuideModel {
                mesh = new Mesh { name = "Guide " + part.name, indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 },
                materials = order.ToArray(),
            };
            model.mesh.SetVertices(vertices);
            model.mesh.SetNormals(normals);
            model.mesh.SetUVs(0, uvs);
            model.mesh.subMeshCount = order.Count;
            for (var i = 0; i < order.Count; i++) model.mesh.SetTriangles(triangles[order[i]], i);
            model.mesh.RecalculateBounds();
            model.bounds = model.mesh.bounds;
            model.solid = PartOverlap.Solid.Of(vertices, order.SelectMany(m => triangles[m]).ToList());
            foreach (var hole in part.GetComponentsInChildren<HoleCollider>()) {
                var owner = hole.GetComponentInParent<SavedObject>();
                if (owner != null && owner.gameObject != part) continue;
                model.holes.Add((toPart.MultiplyPoint3x4(hole.transform.position), toPart.MultiplyVector(hole.transform.forward).normalized));
            }
            return model;
        }

        /// <summary>The model of a part that isn't in the build, from its id and the changes made to it. Null when there's
        /// no such part any more.</summary>
        public static GuideModel Make(string id, string state) {
            if (string.IsNullOrEmpty(id) || PartsManager.GetPartType(id) == null) return null;
            GameObject part = null;
            try {
                part = PartsManager.GeneratePart(id, new Vector3(0f, -6500f, 0f), Quaternion.identity);
                if (part == null) return null;
                if (!string.IsNullOrEmpty(state) && part.TryGetComponent(out SavedObject saved)) {
                    saved.state = state;
                    global::Protobot.Tools.PartDrilling.ApplySaved(part);
                }
                return Of(part);
            }
            catch (System.Exception e) {
                // A size this version doesn't have: the piece still opens, without that part.
                Debug.LogWarning("Couldn't show " + id + " with the sketch: " + e.Message);
                return null;
            }
            finally {
                if (part != null) Object.DestroyImmediate(part);
            }
        }

        public void Free() {
            if (mesh != null) Object.Destroy(mesh);
            mesh = null;
        }

        /// <summary>The way most of its holes go (its own space), or its thinnest way when it has none.</summary>
        public Vector3 MainAxis() {
            var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
            var count = axes.Select(a => holes.Count(h => Mathf.Abs(Vector3.Dot(h.axis, a)) > 0.9f)).ToArray();
            if (count.Max() > 0) return axes[System.Array.IndexOf(count, count.Max())];
            var s = bounds.size;
            return s.x <= s.y && s.x <= s.z ? axes[0] : s.y <= s.z ? axes[1] : axes[2];
        }

        /// <summary>Where a line meets it first (its own space).</summary>
        public bool Hit(Ray ray, out float distance) {
            distance = float.MaxValue;
            var box = bounds;
            box.Expand(0.02f);
            if (!box.IntersectRay(ray)) return false;
            var v = solid.vertices;
            var t = solid.triangles;
            Vector3 o = ray.origin, d = ray.direction;
            for (var i = 0; i < t.Length; i += 3) {
                Vector3 a = v[t[i]], e1 = v[t[i + 1]] - a, e2 = v[t[i + 2]] - a;
                var p = Vector3.Cross(d, e2);
                var det = Vector3.Dot(e1, p);
                if (Mathf.Abs(det) < 1e-12f) continue;
                var s = o - a;
                var u = Vector3.Dot(s, p) / det;
                if (u < 0f || u > 1f) continue;
                var q = Vector3.Cross(s, e1);
                var w = Vector3.Dot(d, q) / det;
                if (w < 0f || u + w > 1f) continue;
                var at = Vector3.Dot(e2, q) / det;
                if (at > 0f && at < distance) distance = at;
            }
            return distance < float.MaxValue;
        }
    }
}
