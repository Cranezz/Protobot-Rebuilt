using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Protobot.Interface {
    /// <summary>
    /// V2 (build 187, the user: show how far a typed turn has gone from where the part was): a faint see-through copy of
    /// parts as they were, drawn each frame with the neon overlay shader (a light rim and a thin wash, so it reads as the
    /// part's contour). Nothing is made in the scene: the meshes are drawn where they were captured.
    /// </summary>
    public static class Ghost {
        public struct Piece {
            public Mesh mesh;
            public Matrix4x4 matrix;
        }

        private static Material material;

        /// <summary>The parts' meshes where they are now.</summary>
        public static List<Piece> Capture(IEnumerable<GameObject> parts) {
            var pieces = new List<Piece>();
            if (parts == null) return pieces;
            foreach (var part in parts) {
                if (part == null) continue;
                foreach (var filter in part.GetComponentsInChildren<MeshFilter>()) {
                    var mesh = filter.sharedMesh;
                    if (mesh == null || filter.gameObject.layer == 11) continue;   // not the hole colliders' markers
                    if (!filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled || renderer.forceRenderingOff) continue;
                    pieces.Add(new Piece { mesh = mesh, matrix = filter.transform.localToWorldMatrix });
                }
            }
            return pieces;
        }

        public static void Draw(List<Piece> pieces) => Draw(pieces, Matrix4x4.identity);

        /// <summary>Drawn moved by a world transform (where a move would put them).</summary>
        public static void Draw(List<Piece> pieces, Matrix4x4 moved) {
            if (pieces == null || pieces.Count == 0) return;
            var m = Material();
            if (m == null) return;
            var parameters = new RenderParams(m) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, camera = Overlay.ViewCamera, layer = 0 };
            foreach (var piece in pieces) {
                if (piece.mesh == null) continue;
                for (var sub = 0; sub < piece.mesh.subMeshCount; sub++)
                    Graphics.RenderMesh(parameters, piece.mesh, sub, moved * piece.matrix);
            }
        }

        private static Material Material() {
            if (material != null) return material;
            var source = Resources.Load<Material>("Cosmetics/Neon");
            if (source == null) {
                var shader = Shader.Find("Protobot/Neon");
                if (shader == null) return null;
                source = new Material(shader);
            }
            material = new Material(source) { name = "Ghost" };
            material.SetColor("_Color", new Color(0.75f, 0.85f, 1f, 1f));
            material.SetFloat("_Intensity", 0.5f);
            material.SetFloat("_Rim", 2.2f);
            material.SetFloat("_Wash", 0.12f);
            material.SetFloat("_Pulse", 0f);
            material.SetFloat("_Rainbow", 0f);
            material.SetFloat("_Flow", 0f);
            return material;
        }
    }
}
