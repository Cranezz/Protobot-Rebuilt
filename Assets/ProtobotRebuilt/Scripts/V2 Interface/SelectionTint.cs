using UnityEngine;
using UnityEngine.Rendering;

namespace Protobot.Interface {
    // V2 (build 165, the owner: "the object you are selecting should be highlighted too, a bit of a blue hue"): the
    // selected part (the one Delete removes) is drawn again over itself each frame with a soft blue light (the neon
    // overlay shader: a rim plus a wash over its faces), so it stands out from the parts it's grouped with (those only
    // get a thin outline). Nothing is changed on the part (its materials and property blocks stay as they are).
    public class SelectionTint : MonoBehaviour {
        private static SelectionTint instance;
        private static GameObject target;
        private static Material material;

        public static readonly Color Blue = new(0.2f, 0.55f, 1f, 1f);

        public static GameObject Target => target;

        public static void Show(GameObject part) {
            target = part;
            if (part != null && instance == null) instance = new GameObject("Selection Tint").AddComponent<SelectionTint>();
        }

        private static Material Material() {
            if (material != null) return material;
            var source = Resources.Load<Material>("Cosmetics/Neon");
            if (source == null) {
                var shader = Shader.Find("Protobot/Neon");
                if (shader == null) return null;
                source = new Material(shader);
            }
            material = new Material(source) { name = "Selection Tint" };
            material.SetColor("_Color", Blue);
            material.SetFloat("_Intensity", 0.45f);
            material.SetFloat("_Rim", 2.5f);
            material.SetFloat("_Wash", 0.3f);
            material.SetFloat("_Pulse", 0f);
            material.SetFloat("_Rainbow", 0f);
            material.SetFloat("_Flow", 0f);
            return material;
        }

        private void LateUpdate() {
            if (target == null || !target.activeInHierarchy || target.layer == 12 || Rendering.OutlineFeature.Suppressed) return;
            var m = Material();
            if (m == null) return;
            var camera = Overlay.ViewCamera;
            var parameters = new RenderParams(m) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, camera = camera, layer = 0 };
            foreach (var filter in target.GetComponentsInChildren<MeshFilter>()) {
                var mesh = filter.sharedMesh;
                if (mesh == null || filter.gameObject.layer == 11) continue;   // not the hole colliders' markers
                if (!filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled || renderer.forceRenderingOff) continue;
                for (var sub = 0; sub < mesh.subMeshCount; sub++)
                    Graphics.RenderMesh(parameters, mesh, sub, filter.transform.localToWorldMatrix);
            }
        }
    }
}
