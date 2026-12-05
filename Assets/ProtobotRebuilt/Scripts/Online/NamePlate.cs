using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Protobot.Online {
    /// <summary>
    /// V2 (cosmetics, build 146): a name plate: a panel in the item's finish with an edge in its color and the text (a
    /// license plate's team number, or the player's name) on it. Made in inches, facing -z (seen by a camera looking along
    /// its +z), centred on its origin. CosmeticRig puts one over each face of a license plate, or floats one over the
    /// robot; the Locker renders one for the item's picture.
    /// </summary>
    public class NamePlate : MonoBehaviour {
        private readonly List<Mesh> made = new();
        private TextMeshPro label;
        private bool rainbow;

        public static GameObject Make(Cosmetics.Item item, string text, float width, float height) {
            var root = new GameObject("Name plate " + item.id);
            var plate = root.AddComponent<NamePlate>();
            var edge = Mathf.Clamp(Mathf.Min(width, height) * 0.07f, 0.06f, 0.25f);
            var edgeColor = item.edge.a > 0f ? item.edge : item.text;
            // the edge: a slightly bigger panel just behind
            plate.Panel("Edge", width, height, 0.004f, Cosmetics.FinishFor("plate-edge|" + ColorUtility.ToHtmlStringRGB(edgeColor) + (item.glowEdge ? "g" : ""), item.glowEdge ? 5 : 0,
                item.glowEdge ? edgeColor * 0.6f : edgeColor, edgeColor * 1.4f, 0.5f));
            plate.Panel("Back", width - edge * 2f, height - edge * 2f, 0f, Cosmetics.FinishFor("plate|" + item.id, item.pattern, item.color, item.color2, Mathf.Max(0.3f, height * 0.35f)));

            var go = new GameObject("Text");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.012f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.rectTransform.sizeDelta = new Vector2(width - edge * 4f, height - edge * 3f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.1f;
            tmp.fontSizeMax = 400f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.text = Clean(text);
            tmp.color = item.text;
            tmp.outlineWidth = 0.18f;
            tmp.outlineColor = new Color32(0, 0, 0, 160);
            plate.label = tmp;
            plate.rainbow = item.rainbowText;
            return root;
        }

        private static string Clean(string text) {
            text = (text ?? "").Replace("<", "").Replace(">", "").Trim();
            return text.Length > 18 ? text.Substring(0, 18) : text;
        }

        private void Panel(string name, float w, float h, float behind, Material material) {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, behind);
            var mesh = new Mesh { name = "Name plate " + name };
            float x = w / 2f, y = h / 2f;
            mesh.vertices = new[] { new Vector3(-x, -y), new Vector3(-x, y), new Vector3(x, y), new Vector3(x, -y) };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            made.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Cosmetics.FitFinish(renderer, mesh, Vector3.one);
        }

        private void Update() {
            if (rainbow && label != null) label.color = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.2f, 1f), 0.75f, 1f);
        }

        private void OnDestroy() {
            foreach (var m in made) if (m != null) Destroy(m);
        }
    }
}
