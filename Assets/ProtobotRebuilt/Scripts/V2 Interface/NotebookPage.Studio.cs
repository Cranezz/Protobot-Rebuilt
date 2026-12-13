using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Protobot.Interface {
    // V2 (build 182, Design/mockups/Notebook.png): the Notebook laid out like a studio app in three panels: the sections
    // down the left (title, a line, plain rows with an icon), the stage in the middle (a dotted canvas with a toolbar on top
    // and a hint under it: the picture, the paper, the drawing), and the settings on the right (the section's title and
    // line, its settings in a scrolling list, its buttons at the bottom: the main one first and wide, the rest under it).
    public partial class NotebookPage {
        private RectTransform stageBar, stageBody, stageFoot, sideOptions, sideActions, secondaryRow;
        private TextMeshProUGUI sideTitle, sideLine;
        private const float StudioGap = 12f, NavWidth = 236f, SideWidth = 344f;

        private static Image PanelOf(Transform parent, string name) {
            var panel = Ui.Image(parent, name, Theme.Panel, Theme.RadiusPanel);
            var edge = panel.gameObject.AddComponent<Outline>();
            edge.effectColor = Theme.Border;
            edge.effectDistance = new Vector2(1f, -1f);
            return panel;
        }

        private readonly System.Collections.Generic.List<GameObject> studioParts = new();
        private bool groupStarted;
        private int secondaryCount;

        // Takes the panels away (not the stand-in parts and trace lines, which are the page's children too).
        private void ClearPanels() {
            foreach (var part in studioParts) if (part != null) { part.SetActive(false); Destroy(part); }
            studioParts.Clear();
        }

        private void BuildStudio() {
            var window = Ui.Image(transform, "Window", Theme.Window);
            window.rectTransform.Fill();
            window.transform.SetAsFirstSibling();
            var fx = ThemeFx.Background(transform, 0.35f);
            ((RectTransform)fx.transform).Fill();
            fx.transform.SetSiblingIndex(1);
            studioParts.Add(window.gameObject);
            studioParts.Add(fx.gameObject);

            // the sections
            var left = PanelOf(transform, "Sections").rectTransform;
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0f, 1f);
            left.pivot = new Vector2(0f, 1f);
            left.offsetMin = new Vector2(StudioGap, StudioGap);
            left.offsetMax = new Vector2(StudioGap + NavWidth, -StudioGap);
            Ui.Column(left, 4f, new RectOffset(14, 14, 20, 14));
            var title = Ui.Text(left, "Title", "Notebook", 22f, Theme.Text, Theme.Bold);
            title.Size(-1, 30f);
            title.margin = new Vector4(8f, 0f, 0f, 0f);
            var line = Ui.Text(left, "Line", "Pictures and pages for your engineering notebook", 13f, Theme.TextDim);
            line.textWrappingMode = TextWrappingModes.Normal;
            line.margin = new Vector4(8f, 0f, 0f, 0f);
            line.Size(-1, 40f);
            Ui.Rect("Gap", left).Size(-1, 14f);
            nav = Ui.Rect("Rows", left);
            Ui.Column(nav, 4f);
            nav.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            studioParts.Add(left.gameObject);

            // the settings
            var right = PanelOf(transform, "Settings").rectTransform;
            right.anchorMin = new Vector2(1f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.pivot = new Vector2(1f, 1f);
            right.offsetMin = new Vector2(-StudioGap - SideWidth, StudioGap);
            right.offsetMax = new Vector2(-StudioGap, -StudioGap);
            Ui.Column(right, 4f, new RectOffset(20, 20, 20, 20));
            sideTitle = Ui.Text(right, "Title", "", 18f, Theme.Text, Theme.SemiBold);
            sideTitle.Size(-1, 26f);
            sideLine = Ui.Text(right, "Line", "", 13f, Theme.TextDim);
            sideLine.textWrappingMode = TextWrappingModes.Normal;
            sideLine.Size(-1, 50f);
            Ui.Image(right, "Rule", Theme.Divider).Size(-1, 1f);
            Ui.Rect("Gap", right).Size(-1, 8f);
            studioParts.Add(right.gameObject);
            var viewport = Ui.Rect("Scroll", right);
            viewport.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            viewport.gameObject.AddComponent<RectMask2D>();
            sideOptions = Ui.Rect("Options", viewport);
            sideOptions.anchorMin = new Vector2(0f, 1f);
            sideOptions.anchorMax = new Vector2(1f, 1f);
            sideOptions.pivot = new Vector2(0.5f, 1f);
            sideOptions.sizeDelta = Vector2.zero;
            Ui.Column(sideOptions, 6f, new RectOffset(0, 0, 4, 12));
            sideOptions.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.CatchScroll();   // V2 (build 183): the wheel reaches it
            scroll.viewport = viewport;
            scroll.content = sideOptions;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            Ui.Image(right, "Rule", Theme.Divider).Size(-1, 1f);
            sideActions = Ui.Rect("Actions", right);
            Ui.Column(sideActions, 8f, new RectOffset(0, 0, 12, 0));
            sideActions.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // the stage
            var stage = PanelOf(transform, "Stage").rectTransform;
            stage.anchorMin = Vector2.zero;
            stage.anchorMax = Vector2.one;
            stage.offsetMin = new Vector2(StudioGap * 2f + NavWidth, StudioGap);
            stage.offsetMax = new Vector2(-StudioGap * 2f - SideWidth, -StudioGap);
            var dots = Ui.Rect("Dots", stage).Fill(1, 1, 1, 1).gameObject.AddComponent<RawImage>();
            dots.texture = DotTexture();
            dots.raycastTarget = false;
            dots.gameObject.AddComponent<ThemeKeep>();
            dots.gameObject.AddComponent<TileDots>();
            stage.gameObject.AddComponent<RectMask2D>();
            studioParts.Add(stage.gameObject);
            stageBar = Ui.Rect("Toolbar", stage);
            stageBar.anchorMin = new Vector2(0f, 1f);
            stageBar.anchorMax = new Vector2(1f, 1f);
            stageBar.pivot = new Vector2(0.5f, 1f);
            stageBar.offsetMin = new Vector2(12f, -48f);
            stageBar.offsetMax = new Vector2(-12f, -12f);
            Ui.Row(stageBar, 6f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            stageFoot = Ui.Rect("Hint", stage);
            stageFoot.anchorMin = new Vector2(0f, 0f);
            stageFoot.anchorMax = new Vector2(1f, 0f);
            stageFoot.pivot = new Vector2(0.5f, 0f);
            stageFoot.offsetMin = new Vector2(12f, 8f);
            stageFoot.offsetMax = new Vector2(-12f, 32f);
            stageBody = Ui.Rect("Body", stage);
            stageBody.anchorMin = Vector2.zero;
            stageBody.anchorMax = Vector2.one;
            stageBody.offsetMin = new Vector2(20f, 36f);
            stageBody.offsetMax = new Vector2(-20f, -56f);
        }

        // Clears the panels for a section: its rows down the left, its title and line on the right.
        private void ClearStudio(string title, string line) {
            foreach (var holder in new[] { nav, stageBar, stageBody, stageFoot, sideOptions, sideActions })
                foreach (Transform child in holder) {
                    child.gameObject.SetActive(false);   // out of the layout now (Destroy waits for the frame's end)
                    Destroy(child.gameObject);
                }
            secondaryRow = null;
            groupStarted = false;
            sideTitle.text = title;
            sideLine.text = line;
            NavRow("Pictures", "image", Section.Pictures);
            NavRow("Build instructions", "book-open", Section.Instructions);
            NavRow("Exploded view", "layers", Section.Exploded);
            NavRow("Drawings", "ruler", Section.Drawings);
            NavRow("Parts list", "list", Section.Parts);
            NavRow("3D model", "box", Section.Model);
        }

        private void NavRow(string label, string icon, Section which) {
            var selected = section == which;
            var row = Ui.Image(nav, label, selected ? Theme.Hover : new Color(0f, 0f, 0f, 0f), Theme.Radius, true);
            row.Size(-1, 42f);
            var button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            button.colors = colors;
            if (!selected) {   // a faint fill on hover
                var hover = row.gameObject.AddComponent<HoverFill>();
                hover.image = row;
            }
            button.onClick.AddListener(() => { if (section != which) Show(which); });
            var glyph = Ui.Image(row.transform, "Icon", selected ? Theme.Text : Theme.TextDim);
            glyph.sprite = Theme.Icon(icon);
            glyph.raycastTarget = false;
            glyph.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(18f, 18f));
            var text = Ui.Text(row.transform, "Label", label, 15f, selected ? Theme.Text : Theme.TextDim, selected ? Theme.SemiBold : Theme.Medium);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.Fill(48f, 0f, 8f, 0f);
        }

        /// <summary>A setting's label, with a rule above it (not above the first).</summary>
        private void Group(RectTransform options, string label) {
            if (groupStarted) {
                Ui.Rect("Gap", options).Size(-1, 4f);
                Ui.Image(options, "Rule", Theme.Divider).Size(-1, 1f);
                Ui.Rect("Gap", options).Size(-1, 2f);
            }
            groupStarted = true;
            Ui.Text(options, "Label " + label, label, 14f, Theme.Text, Theme.SemiBold).Size(-1, 22f);
        }

        /// <summary>The section's main button, wide, at the top of the buttons.</summary>
        private Button Primary(string label, Action click, bool enabled = true) {
            var button = Ui.Button(sideActions, label, label, click, true, Theme.Radius, Theme.FontTitle);
            button.Size(-1, 48f);
            button.interactable = enabled;
            return button;
        }

        /// <summary>Another button: two to a row under the main one.</summary>
        private Button Secondary(string label, Action click, bool enabled = true) {
            if (secondaryRow == null || secondaryCount >= 2) {
                secondaryCount = 0;
                secondaryRow = Ui.Rect("Row", sideActions);
                Ui.Row(secondaryRow, 8f).childForceExpandWidth = true;
                secondaryRow.Size(-1, 40f);
            }
            secondaryCount++;
            var button = PageStyle.Soft(secondaryRow, label, label, click, 40f);
            button.Size(-1, 40f, 1f);
            button.interactable = enabled;
            button.GetComponentInChildren<TextMeshProUGUI>().Fit(0.75f);
            return button;
        }

        /// <summary>A quiet line under the stage.</summary>
        private void StageHint(string text, bool strong = false) {
            var hint = Ui.Text(stageFoot, "Hint", text, 13f, strong ? Theme.Text : Theme.TextFaint, null, TextAlignmentOptions.Center);
            hint.rectTransform.Fill();
        }

        /// <summary>The live picture in the middle of the stage, kept to its 4:3 shape, on its background.</summary>
        private void StagePreview(Color back) {
            var frame = Ui.Image(stageBody, "Picture", back, 12f);
            frame.gameObject.AddComponent<ThemeKeep>();
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = Aspect;
            image = Ui.Rect("Preview", frame.transform).Fill().gameObject.AddComponent<RawImage>();
            image.color = Color.white;
            image.gameObject.AddComponent<PreviewInput>().page = this;
            box = Ui.Image(image.transform, "Box", new Color(Theme.Accent.r, Theme.Accent.g, Theme.Accent.b, 0.18f)).rectTransform;
            box.gameObject.AddComponent<Outline>().effectColor = Theme.Accent;
            box.anchorMin = box.anchorMax = box.pivot = Vector2.zero;
            box.gameObject.SetActive(false);
            redraw = Mathf.Max(redraw, 1);
        }

        /// <summary>Zoom out, fit, zoom in, at the right of the stage's toolbar.</summary>
        private void ZoomButtons(Action fit) {
            Ui.Rect("Space", stageBar).Size(-1, 36f, 1f);
            var group = Ui.Image(stageBar, "Zoom", Theme.PanelRaised, Theme.Radius);
            group.Size(128f, 36f);
            Ui.Row(group.rectTransform, 2f, new RectOffset(2, 2, 2, 2)).childForceExpandWidth = false;
            void Small(string name, string label, Action click, float width) {
                var b = Ui.Button(group.transform, name, label, click, false, Theme.RadiusSmall, Theme.FontBody);
                ((Image)b.targetGraphic).color = new Color(0f, 0f, 0f, 0f);
                b.Size(width, 32f);
            }
            Small("Out", "−", () => { view.Zoom(-1f); redraw = Mathf.Max(redraw, 1); }, 34f);
            Small("Fit", "Fit", () => { fit(); redraw = Mathf.Max(redraw, 1); }, 54f);
            Small("In", "+", () => { view.Zoom(1f); redraw = Mathf.Max(redraw, 1); }, 34f);
        }

        private static Texture2D dotTexture;
        private static Texture2D DotTexture() {
            if (dotTexture != null) return dotTexture;
            const int n = 20;
            dotTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "Stage dots" };
            var pixels = new Color32[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++) {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    var a = Mathf.Clamp01(1.3f - d);
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            dotTexture.SetPixels32(pixels);
            dotTexture.Apply();
            return dotTexture;
        }

        // Keeps the dots one texture tile per 20 px whatever the stage's size, in the theme's faint ink.
        private class TileDots : MonoBehaviour {
            private RawImage raw;
            private Vector2 size;
            private Theme.Palette palette;
            private void LateUpdate() {
                if (raw == null) raw = GetComponent<RawImage>();
                var rect = ((RectTransform)transform).rect.size;
                if (rect != size) {
                    size = rect;
                    raw.uvRect = new Rect(0f, 0f, rect.x / 20f, rect.y / 20f);
                }
                if (palette != Theme.Current) {
                    palette = Theme.Current;
                    raw.color = Theme.IsLight ? new Color(0f, 0f, 0f, 0.12f) : new Color(1f, 1f, 1f, 0.07f);
                }
            }
        }

        // A see-through row that fills faintly while the mouse is on it.
        private class HoverFill : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler {
            public Image image;
            public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) { if (image != null) image.color = Theme.Hover * new Color(1f, 1f, 1f, 0.6f); }
            public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { if (image != null) image.color = new Color(0f, 0f, 0f, 0f); }
        }
    }
}
