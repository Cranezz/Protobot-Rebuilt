using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2: a small hint by the mouse while it's over something a key acts on: the key in a key cap and a word or two
    // ("E  Place tubing" over a pneumatic fitting's port). Whoever wants it shown calls Show every frame; it goes
    // away the first frame nobody does. Doesn't take the mouse.
    public class KeyHint : MonoBehaviour {
        private static KeyHint instance;
        private RectTransform panel;
        private TextMeshProUGUI keyText, words, title;
        private RectTransform column;
        private string heading;
        private bool above;   // the card sits centred above its point (a port), not below-right of the mouse
        private int shownFrame = -1;
        private string key, text;

        public static void Create(Transform root) {
            var go = Ui.Rect("Key Hint", root).Fill().gameObject;
            instance = go.AddComponent<KeyHint>();
            instance.Build();
        }

        private void Build() {
            panel = Ui.Panel(transform, "Panel", Theme.Panel, 7f).rectTransform;
            foreach (var g in panel.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            panel.anchorMin = panel.anchorMax = Vector2.zero;
            panel.pivot = new Vector2(0f, 1f);
            panel.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;   // the fill
            Ui.Row(panel, 6f, new RectOffset(8, 10, 6, 6));
            // V2 (build 170): sized from its column in LateUpdate: a ContentSizeFitter took the rounded Image's 66 px as
            // the least height (the card was 66 px tall round one 20 px line).
            var edge = panel.GetChild(0).gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(1f, 1f, 1f, 0.1f);
            edge.effectDistance = new Vector2(1f, -1f);
            // V2 (polish): an optional title over the key and its words (a card above a port: "Port 11" / "E  Start a cable").
            column = Ui.Rect("Column", panel);
            Ui.Column(column, 2f);
            title = Ui.Text(column, "Title", "", 12f, Theme.TextDim, Theme.Medium);
            title.overflowMode = TextOverflowModes.Overflow;
            var line = Ui.Rect("Line", column);
            Ui.Row(line, 6f);
            var cap = Ui.Key(line, "E");
            keyText = cap.GetComponentInChildren<TextMeshProUGUI>();
            words = Ui.Text(line, "Words", "", Theme.FontSmall, Theme.Text, Theme.Medium);
            words.overflowMode = TextOverflowModes.Overflow;
            foreach (var g in panel.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            panel.gameObject.SetActive(false);
        }

        /// <summary>Shows the hint by the mouse this frame.</summary>
        public static void Show(string key, string text) {
            if (instance == null) return;
            instance.shownFrame = Time.frameCount;
            instance.key = key;
            instance.text = text;
            instance.screenAt = null;
            instance.heading = null;
            instance.above = false;
        }

        /// <summary>V2 (polish): a card centred just above a point on the screen (pixels): a title, then the key and
        /// what it does (over a port: "Port 11", "E  Start a cable").</summary>
        public static void Card(string key, string heading, string text, Vector2 screen) {
            Show(key, text);
            if (instance == null) return;
            instance.screenAt = screen;
            instance.heading = heading;
            instance.above = true;
        }

        /// <summary>V2 (Beta 2): shows the hint this frame at a point on the screen (pixels), e.g. by what it's about.</summary>
        public static void ShowAt(string key, string text, Vector2 screen) {
            Show(key, text);
            if (instance != null) instance.screenAt = screen;
        }

        private Vector2? screenAt;

        private void LateUpdate() {
            var on = shownFrame == Time.frameCount;
            if (!on) {
                if (panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
                return;
            }
            if (keyText.text != key) keyText.text = key;
            if (words.text != text) words.text = text;
            var hasTitle = !string.IsNullOrEmpty(heading);
            if (title.gameObject.activeSelf != hasTitle) title.gameObject.SetActive(hasTitle);
            if (hasTitle && title.text != heading) title.text = heading;
            if (!panel.gameObject.activeSelf) panel.gameObject.SetActive(true);
            transform.SetAsLastSibling();
            var canvas = (RectTransform)transform;
            var c = GetComponentInParent<Canvas>();
            var camera = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screenAt ?? (Vector2)MouseInput.Position, camera, out var p);
            var rect = canvas.rect;
            LayoutRebuilder.ForceRebuildLayoutImmediate(column);
            var size = new Vector2(LayoutUtility.GetPreferredWidth(column) + 18f, LayoutUtility.GetPreferredHeight(column) + 12f);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            // Below and to the right of the pointer (a card: centred above its point), kept on the screen.
            var at = above ? p - rect.min + new Vector2(-size.x / 2f, size.y + 22f) : p - rect.min + new Vector2(16f, -18f);
            at.x = Mathf.Max(at.x, 4f);
            at.y = Mathf.Min(at.y, rect.height - 4f);
            at.x = Mathf.Min(at.x, rect.width - size.x - 4f);
            at.y = Mathf.Max(at.y, size.y + 4f);
            panel.anchoredPosition = at;
        }
    }
}
