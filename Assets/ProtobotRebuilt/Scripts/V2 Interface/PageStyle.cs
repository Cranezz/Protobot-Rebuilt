using System;
using System.Collections.Generic;
using Protobot.Online;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 93): the workspace pages' look (Play, Notebook), shared with the Multiplayer screen: a page under the top
    // bar over the build, the blurred field picture, a title and menu down the left, a glass card on the right; and
    // pictures of the robot rendered by the main camera (turned onto it for one render and put back).
    public static class PageStyle {
        // V2 (build 177): theme colors (the page follows the theme)
        public static Color Dim => Theme.TextDim;
        public static Color Faint => Theme.TextFaint;
        // Behind the robot's pictures (opaque, so the render's edges blend into its frame).
        public static readonly Color Stage = new(0.105f, 0.115f, 0.135f, 1f);
        private static Color Selected => Theme.Accent;
        private static Color Unselected => Theme.Hover;

        /// <summary>A page's root under the top bar: over the tool rail and parts list, under tooltips, dialogs and menus.</summary>
        public static RectTransform Create(string name) {
            var root = Ui.Rect(name, Interface.Root).Fill(0, TopBar.Height, 0, 0);
            var tooltip = root.parent.Find("Tooltip");
            if (tooltip != null) root.SetSiblingIndex(tooltip.GetSiblingIndex());
            else root.SetAsLastSibling();
            var blocker = root.gameObject.AddComponent<Image>();
            blocker.color = new Color(0.05f, 0.06f, 0.07f, 1f);
            blocker.raycastTarget = true;
            return root;
        }

        /// <summary>The blurred field picture, slowly drifting, darker on the left (as Multiplayer).</summary>
        public static void Backdrop(Transform page) {
            var holder = Ui.Rect("Background", page).Fill();
            holder.gameObject.AddComponent<RectMask2D>();
            var background = Ui.Rect("Picture", holder).gameObject.AddComponent<RawImage>();
            background.raycastTarget = false;
            var picture = Backgrounds.Blurred();
            background.texture = picture;
            var fit = background.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = picture != null ? (float)picture.width / picture.height : 16f / 9f;
            background.gameObject.AddComponent<BackgroundDrift>();
            var shade = Ui.Rect("Shade", page).Fill().gameObject.AddComponent<RawImage>();
            shade.texture = Backgrounds.Shade();
            shade.raycastTarget = false;
            // build 177: a case theme's moving background, and a pale wash in light themes
            ((RectTransform)ThemeFx.Background(page, 0.85f).transform).Fill();
            var wash = Ui.Image(page, "Wash", Color.clear);
            wash.raycastTarget = false;
            wash.rectTransform.Fill();
            wash.gameObject.AddComponent<ThemeKeep>();
            wash.gameObject.AddComponent<Protobot.Online.LightWash>();
        }

        /// <summary>The title and subtitle down the left; the menu's buttons go in what it returns.</summary>
        public static RectTransform Menu(Transform page, string title, string sub) {
            var left = Ui.Rect("Menu", page);
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0f, 1f);
            left.pivot = new Vector2(0f, 1f);
            left.offsetMin = new Vector2(56f, 56f);
            left.offsetMax = new Vector2(56f + 300f, -44f);
            Ui.Column(left, 10f);
            Ui.Text(left, "Title", title, 38f, Theme.Text, Theme.Bold).Size(-1, 50f);   // V2 (build 177): as the Multiplayer screen
            Ui.Text(left, "Sub", sub, 16f, Theme.TextDim).Size(-1, 24f);
            Ui.Rect("Gap", left).Size(-1, 22f);
            var nav = Ui.Rect("Pages", left);
            Ui.Column(nav, 6f);
            return nav;
        }

        /// <summary>The glass card on the right.</summary>
        public static RectTransform Card(Transform page) {
            var card = OnlineWindow.GlassPanel(page, "Card").rectTransform;
            card.anchorMin = new Vector2(0f, 0f);
            card.anchorMax = new Vector2(1f, 1f);
            card.offsetMin = new Vector2(56f + 300f + 40f, 56f);
            card.offsetMax = new Vector2(-56f, -44f);
            return card;
        }

        /// <summary>The Multiplayer screen's menu buttons.</summary>
        public static void NavButton(RectTransform nav, string label, bool selected, Action click) => Row(nav, label, selected, click, null);

        /// <summary>V2 (build 177, the approved design): a menu row with a Lucide icon in a small square, the accent when chosen.</summary>
        public static Button Row(RectTransform nav, string label, bool selected, Action click, string iconName) {
            var icon = iconName ?? label switch {
                "Play online" => "users", "Room" => "users", "Skills leaderboard" => "trophy", "Leaderboard" => "trophy", "Events" => "calendar",
                "Profile" => "user", "Locker" => "package", "Inventory" => "package", "Shop" => "shopping-bag", "Back to menu" => "arrow-left",
                "Leave room" => "log-out", "Multiplayer" => "users", "Driver Skills" or "Solo Driving" => "zap", "Programming Skills" or "Solo Coding" => "code", "Match Practice" => "flag",
                "Replays" => "video", "Play against bots" => "bot", "Robot library" => "library", "Back to building" => "arrow-left",
                "Pictures" => "image", "Parts list" => "list", "3D model" => "box", "Build instructions" => "book-open", "Exploded view" => "layers",
                "Drawings" => "ruler", _ => "circle",
            };
            var button = Ui.Button(nav, label, null, click, selected, Theme.Radius);
            var image = (Image)button.targetGraphic;
            if (!selected) {
                image.color = Theme.PanelRaised;
                var edge = image.gameObject.AddComponent<Outline>();
                edge.effectColor = Theme.Border;
                edge.effectDistance = new Vector2(1f, -1f);
            }
            if (click == null) button.transition = Selectable.Transition.None;
            var rect = (RectTransform)button.transform;
            rect.Size(-1, 52f);
            var square = Ui.Image(rect, "Icon Back", selected ? new Color(1f, 1f, 1f, 0.2f) : Theme.Hover, 8f);
            square.raycastTarget = false;
            if (selected) square.gameObject.AddComponent<ThemeKeep>();
            square.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(9f, 0f), new Vector2(34f, 34f));
            var glyph = Ui.Image(square.transform, "Icon", selected ? Theme.OnAccent : Theme.TextDim);
            glyph.sprite = Theme.Icon(icon);
            glyph.raycastTarget = false;
            glyph.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 18f));
            var text = Ui.Text(rect, "Label", label, 17f, selected ? Theme.OnAccent : Theme.Text, Theme.SemiBold);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.rectTransform.anchorMin = new Vector2(0f, 0f);
            text.rectTransform.anchorMax = new Vector2(1f, 1f);
            text.rectTransform.offsetMin = new Vector2(58f, 0f);
            text.rectTransform.offsetMax = new Vector2(-10f, 0f);
            return button;
        }

        /// <summary>A heading and its line at the top of the card.</summary>
        public static void Heading(RectTransform content, string title, string line) {
            Ui.Text(content, "Heading", title, 34f, Theme.Text, Theme.Bold).Size(-1, 48f);
            var sub = Ui.Text(content, "Line", line, Theme.FontBody, Dim);
            sub.textWrappingMode = TextWrappingModes.Normal;
            sub.Size(-1, 26f);
            Ui.Rect("Gap", content).Size(-1, 8f);
        }

        public static void Fact(RectTransform parent, string label, string value) {
            var row = Ui.Image(parent, label, OnlineWindow.GlassRow, 8f);
            Ui.Row(row.rectTransform, 10f, new RectOffset(14, 14, 0, 0));
            row.Size(-1, 40f);
            Ui.Text(row.transform, "Label", label, Theme.FontSmall, Faint).Size(70f, 40f);
            Ui.Text(row.transform, "Value", value, Theme.FontBody, Theme.Text, Theme.Medium).Size(-1, 40f, 1f);
        }

        /// <summary>A small label over a choice.</summary>
        public static void Label(RectTransform parent, string text) => Ui.Text(parent, "Label " + text, text, 13f, Faint).Size(-1, 20f);

        /// <summary>A row of pills, one of them chosen.</summary>
        public static void Pills(RectTransform parent, string[] labels, int chosen, Action<int> pick) {
            var row = Ui.Rect("Pills", parent);
            var layout = Ui.Row(row, 6f);
            layout.childForceExpandWidth = true;
            row.Size(-1, 36f);
            for (var i = 0; i < labels.Length; i++) {
                var index = i;
                var button = Ui.Button(row, labels[i], labels[i], () => pick(index), false, 8f, Theme.FontSmall);
                ((Image)button.targetGraphic).color = i == chosen ? Selected : Unselected;
                button.GetComponentInChildren<TextMeshProUGUI>().color = i == chosen ? Theme.OnAccent : Theme.Text;
                button.Size(-1, 36f, 1f);
            }
        }

        /// <summary>A quiet glass button.</summary>
        public static Button Soft(Transform parent, string name, string label, Action click, float height = 44f) {
            var button = Ui.Button(parent, name, label, click, false, 10f, Theme.FontBody);
            ((Image)button.targetGraphic).color = Theme.Hover;
            button.Size(-1, height);
            return button;
        }

        // ------------------------------------------------------------------ pictures of the robot

        /// <summary>The box round every part of the build, or null when there are none.</summary>
        public static Bounds? RobotBounds() {
            var any = false;
            var box = new Bounds();
            foreach (var part in PartsManager.FindLoadedObjects()) {
                if (part == null || part.IsDeleted()) continue;
                foreach (var r in part.GetComponentsInChildren<Renderer>()) {
                    if (!r.enabled || r is ParticleSystemRenderer) continue;
                    if (any) box.Encapsulate(r.bounds);
                    else { box = r.bounds; any = true; }
                }
            }
            return any ? box : null;
        }

        /// <summary>
        /// The robot seen from <paramref name="from"/> (a direction from its middle; the build's front is +Z), filling the
        /// picture, on <paramref name="background"/> (alpha 0 = see-through). Orthographic: no perspective, as drawings.
        /// Renders into <paramref name="target"/> (made when null). The grid, holes and interface are left out.
        /// </summary>
        public static RenderTexture Picture(Vector3 from, bool orthographic, Color background, int width, int height, RenderTexture target = null) {
            var camera = Camera.main;
            var box = RobotBounds();
            if (camera == null || box == null) return target;
            var b = box.Value;
            if (target == null || target.width != width || target.height != height) {
                if (target != null) {
                    target.Release();
                    UnityEngine.Object.Destroy(target);
                }
                target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Robot picture" };
            }
            var data = camera.GetUniversalAdditionalCameraData();
            var stack = data != null ? new List<Camera>(data.cameraStack) : null;
            var mask = camera.cullingMask;
            var flags = camera.clearFlags;
            var color = camera.backgroundColor;
            var post = data != null && data.renderPostProcessing;
            var position = camera.transform.position;
            var rotation = camera.transform.rotation;
            var projection = camera.projectionMatrix;
            try {
                data?.cameraStack.Clear();
                // Not the grid (9) or its axis lines (2), the interface (5, 8, 10) or holes (11); drawn even behind a page.
                camera.cullingMask = ViewHider.MaskOf(camera) & ~((1 << 2) | (1 << 5) | (1 << 8) | (1 << 9) | (1 << 10) | (1 << 11));
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = background;
                if (data != null) data.renderPostProcessing = false;   // post effects write over the alpha
                var radius = Mathf.Max(b.extents.magnitude, 1f);
                var aspect = (float)width / height;
                var direction = from.sqrMagnitude > 0f ? from.normalized : Vector3.forward;
                // A long lens (30°) like a product photo; the robot fits the picture's height.
                const float lens = 30f;
                var distance = radius / Mathf.Sin(lens * 0.5f * Mathf.Deg2Rad) * 0.9f;
                camera.transform.position = b.center + direction * distance;
                var up = Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up;
                camera.transform.rotation = Quaternion.LookRotation(-direction, up);
                var near = Mathf.Max(0.01f, distance - radius * 2f);
                var far = distance + radius * 2f;
                if (orthographic) {
                    // The robot's own outline on the picture's plane, so it fills the frame.
                    var right = camera.transform.right;
                    var upward = camera.transform.up;
                    var half = 0f;
                    foreach (var corner in Corners(b)) {
                        var d = corner - b.center;
                        half = Mathf.Max(half, Mathf.Abs(Vector3.Dot(d, upward)), Mathf.Abs(Vector3.Dot(d, right)) / aspect);
                    }
                    half *= 1.08f;
                    camera.projectionMatrix = Matrix4x4.Ortho(-half * aspect, half * aspect, -half, half, near, far);
                }
                else camera.projectionMatrix = Matrix4x4.Perspective(lens, aspect, near, far);
                camera.targetTexture = target;
                Rendering.OutlineFeature.Suppressed = true;   // no selection or grounded outlines
                camera.Render();
            }
            finally {
                camera.targetTexture = null;
                Rendering.OutlineFeature.Suppressed = false;
                camera.transform.SetPositionAndRotation(position, rotation);
                camera.projectionMatrix = projection;
                camera.cullingMask = mask;
                camera.clearFlags = flags;
                camera.backgroundColor = color;
                if (data != null) {
                    data.renderPostProcessing = post;
                    if (stack != null) foreach (var c in stack) data.cameraStack.Add(c);
                }
            }
            return target;
        }

        private static IEnumerable<Vector3> Corners(Bounds b) {
            for (var i = 0; i < 8; i++)
                yield return b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
        }
    }
}
