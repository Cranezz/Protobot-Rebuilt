using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2: a dropdown: a button showing the chosen item; clicking it opens a list under it (scrolls when long).
    // Clicking outside or Escape closes it.
    public class Popup : MonoBehaviour {
        private static Popup open;
        private RectTransform list;

        public static Button Choice(Transform parent, string[] labels, int selected, Action<int> onSelect, float width = 110f, string none = "") {   // V2: none = shown when nothing is chosen
            var button = Ui.Button(parent, "Choice", null, null);
            button.Size(width, 32f);
            button.targetGraphic.color = Theme.Field;
            var label = Ui.Text(button.transform, "Label", selected >= 0 && selected < labels.Length ? labels[selected] : none,
                Theme.FontBody, selected >= 0 ? Theme.Text : Theme.TextDim, Theme.Regular);
            label.rectTransform.Fill(10, 0, 24, 0);
            Chevron(button.transform);
            button.onClick.AddListener(() => Open((RectTransform)button.transform, labels, selected, i => {
                label.text = labels[i];
                onSelect(i);
            }));
            return button;
        }

        /// <summary>A small down chevron at the right of a button.</summary>
        public static void Chevron(Transform button) {
            var chevron = Ui.Image(button, "Chevron", Theme.TextDim);
            chevron.sprite = Interface.Instance != null ? Interface.Instance.chevronIcon : null;
            chevron.preserveAspect = true;
            chevron.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(10f, 10f));
            chevron.rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f);  // the icon points up
        }

        public static void Open(RectTransform anchor, string[] labels, int selected, Action<int> onSelect) {
            Close();
            var root = Interface.Root;
            var go = Ui.Rect("Popup", root).Fill().gameObject;
            open = go.AddComponent<Popup>();
            const float itemHeight = 28f;
            var height = Mathf.Min(labels.Length * itemHeight + 8f, 360f);

            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            var bottomLeft = Layout.FromScreen(corners[0]);
            var panel = Ui.Panel(go.transform, "Panel", Theme.PanelRaised, 6f).rectTransform;
            panel.Place(Vector2.zero, new Vector2(0f, 1f), bottomLeft + new Vector2(0f, -4f),
                new Vector2(Mathf.Max(anchor.rect.width, 150f), height));   // V2: wide enough for "Green · 200 rpm"
            open.list = panel;

            var viewport = Ui.Rect("Viewport", panel).Fill(4, 4, 4, 4);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Ui.Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, labels.Length * itemHeight);
            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.CatchScroll();   // V2 (build 183): the wheel reaches it
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;

            var widest = 0f;
            for (var i = 0; i < labels.Length; i++) {
                var index = i;
                var item = Ui.Image(content, labels[i], i == selected ? Theme.AccentSoft : new Color(1f, 1f, 1f, 0f), 4f, true);
                item.rectTransform.anchorMin = new Vector2(0f, 1f);
                item.rectTransform.anchorMax = new Vector2(1f, 1f);
                item.rectTransform.pivot = new Vector2(0.5f, 1f);
                item.rectTransform.anchoredPosition = new Vector2(0f, -i * itemHeight);
                item.rectTransform.sizeDelta = new Vector2(0f, itemHeight - 2f);
                var hover = item.gameObject.AddComponent<HoverTint>();
                hover.target = item;
                var text = Ui.Text(item.transform, "Text", labels[i], Theme.FontBody, i == selected ? Theme.Text : Theme.TextDim);
                text.rectTransform.Fill(10, 0, 10, 0);
                widest = Mathf.Max(widest, text.GetPreferredValues(labels[i]).x);
                var button = item.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => {
                    Close();
                    onSelect(index);
                });
            }
            // V2: as wide as the longest label ("Go to src/robot-config.cpp"), up to 420.
            var wide = Mathf.Min(widest + 32f, 420f);
            if (wide > panel.sizeDelta.x) panel.sizeDelta = new Vector2(wide, panel.sizeDelta.y);
            // V2: upward when there's no room below (the part panel is at the bottom of the screen), and kept on it.
            var screen = root.rect;
            var at = panel.anchoredPosition;
            if (at.y - height < 8f) at.y = Mathf.Min(Layout.FromScreen(corners[1]).y + 4f + height, screen.height - 8f);
            at.x = Mathf.Clamp(at.x, 8f, Mathf.Max(8f, screen.width - panel.sizeDelta.x - 8f));
            panel.anchoredPosition = at;
            // Show the chosen item.
            if (selected > 0)
                content.anchoredPosition = new Vector2(0f, Mathf.Clamp(selected * itemHeight - height / 2f, 0f, Mathf.Max(0f, labels.Length * itemHeight - height + 8f)));
        }

        /// <summary>V2 (build 177, Design/mockups/Menus.png): a right-click menu: a header (what it's for and a line under it),
        /// a Lucide icon before each item (<paramref name="icon"/> names it, null for none), kept on the screen.</summary>
        public static void OpenMenu(RectTransform anchor, string title, string subtitle, string[] labels, Func<string, string> icon, Action<int> onSelect) {
            Close();
            var go = Ui.Rect("Popup", Interface.Root).Fill().gameObject;
            open = go.AddComponent<Popup>();
            const float itemHeight = 34f;
            var header = string.IsNullOrEmpty(title) ? 0f : 54f;
            var height = labels.Length * itemHeight + header + 12f;
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            var at = Layout.FromScreen(corners[0]) + new Vector2(0f, -4f);
            var canvasHeight = ((RectTransform)Interface.Root).rect.height;
            var canvasWidth = ((RectTransform)Interface.Root).rect.width;
            // V2 (build 181): as wide as its longest item or its title (items were cut off with "…" at a fixed 280).
            var width = 280f;
            var probe = Ui.Text(go.transform, "Probe", "", Theme.FontSmall + 0.5f, Theme.Text, Theme.Medium);
            foreach (var label in labels) width = Mathf.Max(width, probe.GetPreferredValues(label).x + 38f + 10f + 12f);
            if (header > 0f) {
                probe.fontSize = Theme.FontBody + 1f;
                probe.font = Theme.SemiBold;
                width = Mathf.Max(width, probe.GetPreferredValues(title).x + 28f);
            }
            DestroyImmediate(probe.gameObject);
            width = Mathf.Min(Mathf.Ceil(width), 520f);
            at.y = Mathf.Clamp(at.y, height + 8f, canvasHeight - 8f);
            at.x = Mathf.Clamp(at.x, 8f, Mathf.Max(8f, canvasWidth - width - 8f));
            var panel = Ui.Panel(go.transform, "Panel", Theme.PanelRaised, Theme.RadiusPanel).rectTransform;
            panel.Place(Vector2.zero, new Vector2(0f, 1f), at, new Vector2(width, height));
            open.list = panel;
            var y = -6f;
            if (header > 0f) {
                var t = Ui.Text(panel, "Title", title, Theme.FontBody + 1f, Theme.Text, Theme.SemiBold);
                t.overflowMode = TextOverflowModes.Ellipsis;
                t.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -10f), new Vector2(width - 28f, 22f));
                var sub = Ui.Text(panel, "Subtitle", subtitle ?? "", 12f, Theme.TextFaint);
                sub.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -31f), new Vector2(width - 28f, 16f));
                var line = Ui.Image(panel, "Divider", Theme.Divider);
                line.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -header - 2f), new Vector2(width - 20f, 1f));
                y = -header - 6f;
            }
            for (var i = 0; i < labels.Length; i++) {
                var index = i;
                var danger = labels[i].StartsWith("Delete", StringComparison.Ordinal);
                var item = Ui.Image(panel, labels[i], new Color(1f, 1f, 1f, 0f), Theme.RadiusSmall, true);
                item.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(6f, y), new Vector2(width - 12f, itemHeight - 2f));
                item.gameObject.AddComponent<HoverTint>().target = item;
                var name = icon?.Invoke(labels[i]);
                var sprite = Theme.Icon(name);
                if (sprite != null) {
                    var glyph = Ui.Image(item.transform, "Icon", danger ? Theme.Danger : Theme.TextDim);
                    glyph.sprite = sprite;
                    glyph.preserveAspect = true;
                    glyph.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(16f, 16f));
                }
                var text = Ui.Text(item.transform, "Text", labels[i], Theme.FontSmall + 0.5f, danger ? Theme.Danger : Theme.Text, Theme.Medium);
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.rectTransform.Fill(sprite != null ? 38 : 12, 0, 10, 0);
                var button = item.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => {
                    Close();
                    onSelect(index);
                });
                y -= itemHeight;
            }
        }

        public static void Close() {
            if (open != null)
                Destroy(open.gameObject);
            open = null;
        }

        public static bool IsOpen => open != null;

        private void Update() {
            var mouse = Mouse.current;
            var outside = mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
                          && !RectTransformUtility.RectangleContainsScreenPoint(list, mouse.position.ReadValue());
            if (outside || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
                Close();
        }
    }
}
