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
        public static readonly Color Dim = new(1f, 1f, 1f, 0.7f);
        public static readonly Color Faint = new(1f, 1f, 1f, 0.5f);
        // Behind the robot's pictures (opaque, so the render's edges blend into its frame).
        public static readonly Color Stage = new(0.105f, 0.115f, 0.135f, 1f);
        private static readonly Color Selected = new(0.157f, 0.522f, 0.957f, 0.42f);
        private static readonly Color Unselected = new(1f, 1f, 1f, 0.06f);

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
            Ui.Text(left, "Title", title, 46f, Color.white, Theme.Medium).Size(-1, 58f);
            Ui.Text(left, "Sub", sub, Theme.FontBody, Dim).Size(-1, 26f);
            Ui.Rect("Gap", left).Size(-1, 22f);
            var nav = Ui.Rect("Pages", left);
            Ui.Column(nav, 8f);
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
        public static void NavButton(RectTransform nav, string label, bool selected, Action click) {
            var button = Ui.Button(nav, label, label, click, false, 10f, Theme.FontTitle);
            button.Size(-1, 50f);
            ((Image)button.targetGraphic).color = selected ? Selected : Unselected;
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.color = selected ? Color.white : new Color(1f, 1f, 1f, 0.85f);
            var layout = button.GetComponent<HorizontalLayoutGroup>();
            if (layout != null) {
                layout.padding = new RectOffset(18, 12, 0, 0);
                layout.childAlignment = TextAnchor.MiddleLeft;
            }
            if (selected) {
                var bar = Ui.Image(button.transform, "Bar", Theme.Accent, 2f);
                bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                bar.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 26f));
            }
        }

        /// <summary>A heading and its line at the top of the card.</summary>
        public static void Heading(RectTransform content, string title, string line) {
            Ui.Text(content, "Heading", title, 28f, Color.white, Theme.Medium).Size(-1, 38f);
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
            Ui.Text(row.transform, "Value", value, Theme.FontBody, Color.white, Theme.Medium).Size(-1, 40f, 1f);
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
                button.GetComponentInChildren<TextMeshProUGUI>().color = i == chosen ? Color.white : Dim;
                button.Size(-1, 36f, 1f);
            }
        }

        /// <summary>A quiet glass button.</summary>
        public static Button Soft(Transform parent, string name, string label, Action click, float height = 44f) {
            var button = Ui.Button(parent, name, label, click, false, 10f, Theme.FontBody);
            ((Image)button.targetGraphic).color = new Color(1f, 1f, 1f, 0.08f);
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
