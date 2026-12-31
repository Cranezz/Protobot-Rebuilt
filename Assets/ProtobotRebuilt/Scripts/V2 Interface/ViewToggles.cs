using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 89, the layout rework): the grid, holes-only and shadow toggles, which were on the top bar, as a row of
    // small buttons under the view cube's orthographic/focus row (inside "Camera Options", so they move with it when
    // the parts list opens). They flip the original's hidden toggles, so the keys and saved settings work as before.
    public class ViewToggles : MonoBehaviour {
        private const float Size = 30f, Gap = 6f;
        private const int PerRow = 2;
        private readonly List<(Toggle source, Image background, Image icon, RectTransform rect)> buttons = new();
        private RectTransform ortho, focus;
        private int frame;
        private CanvasGroup options;
        private GameObject orbitUi;

        public static void Create((Toggle source, string tip, string key, string description)[] toggles) {
            var canvas = GameObject.Find("Build Canvas");
            var options = canvas != null ? canvas.transform.Find("Camera Options") : null;
            if (options == null) return;
            var holder = new GameObject("View Toggles").AddComponent<ViewToggles>();
            holder.transform.SetParent(options, false);
            holder.ortho = options.Find("Ortho Toggle") as RectTransform;
            holder.focus = options.Find("Focus Button") as RectTransform;
            foreach (var (source, tip, key, description) in toggles) {
                if (source == null) continue;
                var s = source;
                var button = Ui.IconButton(options, tip, s.GetComponent<Image>().sprite, () => s.isOn = !s.isOn, Size, 15f);
                var background = (Image)button.targetGraphic;
                background.sprite = Theme.Rounded;
                background.type = Image.Type.Sliced;
                background.pixelsPerUnitMultiplier = Theme.RadiusMultiplier(7f);
                Ui.Tip(button, tip, key, description);
                holder.buttons.Add((s, background, button.transform.Find("Icon").GetComponent<Image>(), (RectTransform)button.transform));
            }
            // V2 (build 219): even light, a V2 setting of its own (no original toggle behind it)
            holder.even = Ui.IconButton(options, "Even light", Theme.Icon("sun"), () => ViewLook.EvenLight = !ViewLook.EvenLight, Size, 15f);
            var evenBack = (Image)holder.even.targetGraphic;
            evenBack.sprite = Theme.Rounded;
            evenBack.type = Image.Type.Sliced;
            evenBack.pixelsPerUnitMultiplier = Theme.RadiusMultiplier(7f);
            Ui.Tip(holder.even, "Even light", Tools.Keybinds.Label("EvenLight"), "No shadows or dark sides: see into the robot");
            holder.buttons.Add((null, evenBack, holder.even.transform.Find("Icon").GetComponent<Image>(), (RectTransform)holder.even.transform));
            holder.Place();
        }

        private Button even;

        // Under the ortho/focus row, centred on it (CameraButtons places that row after the top bar is made).
        private void Place() {
            if (focus == null) return;
            var centre = ortho != null ? (ortho.anchoredPosition + focus.anchoredPosition) / 2f : focus.anchoredPosition;
            var y = focus.anchoredPosition.y - Size - Gap;
            for (var i = 0; i < buttons.Count; i++) {
                var rect = buttons[i].rect;
                rect.anchorMin = focus.anchorMin;
                rect.anchorMax = focus.anchorMax;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(Size, Size);
                rect.anchoredPosition = new Vector2(centre.x + (i % PerRow - (PerRow - 1) / 2f) * (Size + Gap), y - i / PerRow * (Size + Gap));   // V2 (build 219): two by two (four in a row went under the parts panel)
            }
        }

        private void Update() {
            if (++frame % 30 == 1) Place();
            // Not on the game's field (its grid stays hidden) or in a replay.
            var shown = !Game.SkillsGame.Active && !Game.ReplayViewer.Active;
            // V2 (Beta 2): the view cube and its buttons go too in a game or replay (the camera follows the robot there)
            if (options == null) options = transform.parent.gameObject.GetOrAdd<CanvasGroup>();
            var alpha = shown ? 1f : 0f;
            if (options.alpha != alpha) {
                options.alpha = alpha;
                options.blocksRaycasts = shown;
                options.interactable = shown;
                // the cube itself is a 3D object drawn by its own camera ("Orbit UI", layer 8)
                if (orbitUi == null) orbitUi = GameObject.Find("Orbit UI");
                if (orbitUi != null) {
                    foreach (var r in orbitUi.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !shown;
                    foreach (var c in orbitUi.GetComponentsInChildren<Collider>(true)) c.enabled = shown;
                }
            }
            foreach (var (source, background, icon, rect) in buttons) {
                if (rect.gameObject.activeSelf != shown) rect.gameObject.SetActive(shown);
                var v2 = even != null && rect == even.transform;
                if (source == null && !v2 || !shown) continue;
                var on = v2 ? ViewLook.EvenLight : source.isOn;
                var color = on ? Theme.Accent : Theme.PanelRaised;
                if (background.color != color) background.color = color;
                var tint = on ? Color.white : Theme.TextDim;
                if (icon.color != tint) icon.color = tint;
            }
        }
    }
}
