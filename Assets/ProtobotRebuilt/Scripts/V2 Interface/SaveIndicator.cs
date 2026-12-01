using Protobot.Builds;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2: a small see-through disk icon in the bottom-left corner of the view while the build saves (by hand or
    // autosave), a check for a moment when it's done, then it fades away. Nothing else is said about a save.
    public class SaveIndicator : MonoBehaviour {
        private const float Size = 22f;
        private const float Alpha = 0.6f;

        private static SaveIndicator instance;
        private RectTransform root;
        private CanvasGroup group;
        private ShapeGraphic shape;
        private float shownAt = -10f;
        private BuildsManager hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode) return;
            var go = new GameObject("Save Indicator") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SaveIndicator>();
        }

        /// <summary>Shows the icon (saving, then done).</summary>
        public static void Saved() {
            if (instance != null) instance.shownAt = Time.unscaledTime;
        }

        private void Update() {
            if (hooked == null) {
                hooked = FindAnyObjectByType<BuildsManager>();
                if (hooked != null) hooked.OnSaveBuild.AddListener(_ => Saved());
            }
            var t = Time.unscaledTime - shownAt;
            const float saving = 0.45f, done = 0.75f, fade = 0.35f;
            if (t > saving + done + fade) {
                if (root != null && root.gameObject.activeSelf) root.gameObject.SetActive(false);
                return;
            }
            if (root == null) {
                if (Interface.Root == null) return;
                Build();
            }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            var left = 76f;
            var code = RobotCode.CodePanel.DockedWidth;
            if (code > 0f) left = code + 16f;
            root.anchoredPosition = new Vector2(left, 14f);
            root.SetAsLastSibling();

            group.alpha = Alpha * (t < 0.12f ? t / 0.12f : t > saving + done ? 1f - (t - saving - done) / fade : 1f);
            Draw(t < saving ? 0 : 1, t);
        }

        private void Build() {
            root = Ui.Rect("Save Indicator", Interface.Root);
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.pivot = Vector2.zero;
            root.sizeDelta = new Vector2(Size, Size);
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 30;
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            shape = ShapeGraphic.Create(root);
        }

        // The disk (state 0, its label bar moving) or a check (state 1), drawn in the rect's local units (centre 0).
        private void Draw(int state, float t) {
            shape.Clear();
            var white = new Color(1f, 1f, 1f, 1f);
            var h = Size / 2f;
            if (state == 0) {
                var a = new Vector2(-h + 2f, -h + 2f);
                var s = Size - 4f;
                // Outline with the top-right corner cut.
                var pts = new[] {
                    a, a + new Vector2(s, 0f), a + new Vector2(s, s - 4f), a + new Vector2(s - 4f, s), a + new Vector2(0f, s)
                };
                shape.Polyline(pts, white, 1.6f, true);
                // Shutter at the top, label at the bottom (pulsing while it saves).
                shape.Quad(a + new Vector2(4f, s - 1f), a + new Vector2(s - 6f, s - 1f), a + new Vector2(s - 6f, s - 6f),
                           a + new Vector2(4f, s - 6f), white);
                var pulse = 0.55f + 0.45f * Mathf.Sin(t * 18f);
                var label = new Color(1f, 1f, 1f, pulse);
                shape.Quad(a + new Vector2(3.5f, 3f), a + new Vector2(s - 3.5f, 3f), a + new Vector2(s - 3.5f, 8.5f),
                           a + new Vector2(3.5f, 8.5f), label);
            } else {
                var green = new Color(0.55f, 0.95f, 0.65f, 1f);
                shape.Line(new Vector2(-h + 4f, 0f), new Vector2(-2f, -h + 5f), green, 2.6f);
                shape.Line(new Vector2(-3.2f, -h + 4f), new Vector2(h - 3f, h - 5f), green, 2.6f);
            }
        }
    }
}
