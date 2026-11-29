using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Protobot.Builds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 103, phase D): the Notebook's Drawings: a dimensioned drawing sheet of the robot (or the parts chosen in
    // Pictures) as engineering drawings are laid out in the US (third-angle): the front view, the top view above it and
    // the right side view to its right, all at one scale chosen to fill a US Letter sheet; overall width and height on
    // the front view, depth on the top and side views (extension lines, arrows, inch fractions); a title strip (robot,
    // overall size, weight, scale, date); optionally the 18" sizing box dashed in each view. One layout (`Sheet`, in
    // inches on the paper) is drawn three ways: the preview (UI), a 300 dpi PNG (the same UI on an offscreen canvas) and
    // a vector PDF (PdfWriter). The views are the real parts drawn flat from each side (RobotPicture), on white.
    public partial class NotebookPage {
        private const float PaperW = 11f, PaperH = 8.5f, Margin = 0.4f, TitleH = 0.85f;
        private const int PreviewDpi = 110, ExportDpi = 300;
        private static readonly (string label, float yaw, float pitch)[] DrawingViews = { ("FRONT", 0f, 0f), ("TOP", 0f, 89.5f), ("RIGHT SIDE", -90f, 0f) };
        private Texture2D[] drawingViews;
        private Sheet drawing;

        private static bool DrawingBox {
            get => PlayerPrefs.GetInt(Key + "DrawingBox", 0) == 1;
            set => PlayerPrefs.SetInt(Key + "DrawingBox", value ? 1 : 0);
        }

        private class Sheet {
            public Bounds box;                  // the robot (or chosen parts)
            public Vector3 extent;              // what each view shows (the robot, or the 18" box when it's bigger)
            public float scale;                 // paper inches per real inch
            public readonly Rect[] views = new Rect[4];   // front, top, side, isometric, on the paper (inches from the bottom left)
            public readonly List<(Vector2 a, Vector2 b, float width, float gray, bool dashed)> lines = new();
            public readonly List<(Vector2 a, Vector2 b, Vector2 c)> arrows = new();
            public readonly List<(Vector2 at, string text, float size, int align, bool up, bool bold, float gray)> texts = new();
        }

        // ------------------------------------------------------------------ the layout

        private IEnumerable<GameObject> DrawingParts() =>
            chosenOnly && chosen.Count > 0 ? chosen.Where(p => p != null) : RobotPicture.Parts();

        private static Sheet Layout(Bounds box, bool sizingBox, string name, string weight) {
            var s = new Sheet { box = box };
            var size = box.size;
            var extent = sizingBox ? Vector3.Max(size, Vector3.one * 18f) : size;
            s.extent = extent;
            float left = Margin + 0.8f, right = PaperW - Margin - 0.3f, bottom = Margin + TitleH + 0.95f, top = PaperH - Margin - 0.5f, gap = 0.6f;
            var k = Mathf.Min((right - left - gap) / (extent.x + extent.z), (top - bottom - gap) / (extent.y + extent.z));
            s.scale = k;
            var width = k * (extent.x + extent.z) + gap;
            var height = k * (extent.y + extent.z) + gap;
            var ox = left + (right - left - width) / 2f;
            var oy = bottom + (top - bottom - height) / 2f;
            s.views[0] = new Rect(ox, oy, k * extent.x, k * extent.y);
            s.views[1] = new Rect(ox, oy + k * extent.y + gap, k * extent.x, k * extent.z);
            s.views[2] = new Rect(ox + k * extent.x + gap, oy, k * extent.z, k * extent.y);

            // Where the robot is in each view (centred across; standing on the bottom edge in the front and side views).
            var front = s.views[0];
            var topView = s.views[1];
            var side = s.views[2];
            float fx0 = front.center.x - k * size.x / 2f, fx1 = front.center.x + k * size.x / 2f, fy0 = front.yMin, fy1 = front.yMin + k * size.y;
            float ty0 = topView.center.y - k * size.z / 2f, ty1 = topView.center.y + k * size.z / 2f;
            float sx0 = side.center.x - k * size.z / 2f, sx1 = side.center.x + k * size.z / 2f;

            const float Line = 0.6f, Dim = 0.5f;
            void Arrow(Vector2 tip, Vector2 dir) {
                dir.Normalize();
                var n = new Vector2(-dir.y, dir.x) * 0.035f;
                var back = tip - dir * 0.11f;
                s.arrows.Add((tip, back + n, back - n));
            }
            void Across(float x0, float x1, float y, float from, string text) {   // a horizontal dimension below what it measures
                s.lines.Add((new Vector2(x0, from - 0.04f), new Vector2(x0, y - 0.08f), 0.4f, 0.25f, false));
                s.lines.Add((new Vector2(x1, from - 0.04f), new Vector2(x1, y - 0.08f), 0.4f, 0.25f, false));
                s.lines.Add((new Vector2(x0, y), new Vector2(x1, y), Dim, 0.15f, false));
                Arrow(new Vector2(x0, y), Vector2.left);
                Arrow(new Vector2(x1, y), Vector2.right);
                s.texts.Add((new Vector2((x0 + x1) / 2f, y + 0.05f), text, 9.5f, 0, false, false, 0.1f));
            }
            void Up(float y0, float y1, float x, float from, string text) {         // a vertical dimension left of what it measures
                s.lines.Add((new Vector2(from - 0.04f, y0), new Vector2(x - 0.08f, y0), 0.4f, 0.25f, false));
                s.lines.Add((new Vector2(from - 0.04f, y1), new Vector2(x - 0.08f, y1), 0.4f, 0.25f, false));
                s.lines.Add((new Vector2(x, y0), new Vector2(x, y1), Dim, 0.15f, false));
                Arrow(new Vector2(x, y0), Vector2.down);
                Arrow(new Vector2(x, y1), Vector2.up);
                s.texts.Add((new Vector2(x - 0.05f, (y0 + y1) / 2f), text, 9.5f, 0, true, false, 0.1f));
            }
            Across(fx0, fx1, front.yMin - 0.32f, fy0, Inch.Format(Round16(size.x)));
            Up(fy0, fy1, front.xMin - 0.32f, fx0, Inch.Format(Round16(size.y)));
            Up(ty0, ty1, topView.xMin - 0.32f, fx0, Inch.Format(Round16(size.z)));
            Across(sx0, sx1, side.yMin - 0.32f, fy0, Inch.Format(Round16(size.z)));

            // The 18" box: standing on the floor, centred on the robot.
            if (sizingBox) {
                var b = k * 18f;
                void Box(float x0, float y0) {
                    var corners = new[] { new Vector2(x0, y0), new Vector2(x0 + b, y0), new Vector2(x0 + b, y0 + b), new Vector2(x0, y0 + b) };
                    for (var i = 0; i < 4; i++) s.lines.Add((corners[i], corners[(i + 1) % 4], 0.6f, 0.55f, true));
                }
                Box(front.center.x - b / 2f, front.yMin);
                Box(topView.center.x - b / 2f, topView.center.y - b / 2f);
                Box(side.center.x - b / 2f, side.yMin);
                s.texts.Add((new Vector2(front.center.x + b / 2f - 0.04f, front.yMin + b - 0.16f), "18\" sizing box", 7.5f, 1, false, false, 0.5f));
            }

            // View names.
            s.texts.Add((new Vector2(front.center.x, front.yMin - 0.68f), DrawingViews[0].label, 10f, 0, false, true, 0f));
            s.texts.Add((new Vector2(topView.center.x, topView.yMax + 0.14f), DrawingViews[1].label, 10f, 0, false, true, 0f));
            s.texts.Add((new Vector2(side.center.x, side.yMin - 0.68f), DrawingViews[2].label, 10f, 0, false, true, 0f));

            // The empty corner (right of the top view, above the side view) holds a 3D view, as drawings often do.
            var iso = new Rect(side.xMin, topView.yMin + 0.1f, right - side.xMin, top - topView.yMin - 0.1f);
            if (iso.width > 1f && iso.height > 1f) {
                s.views[3] = iso;
                s.texts.Add((new Vector2(iso.center.x, topView.yMax + 0.14f), "ISOMETRIC", 10f, 0, false, true, 0f));
            }

            // The border and the title strip: robot, overall size, weight, scale, date.
            void Rectangle(float x0, float y0, float x1, float y1, float w) {
                s.lines.Add((new Vector2(x0, y0), new Vector2(x1, y0), w, 0f, false));
                s.lines.Add((new Vector2(x1, y0), new Vector2(x1, y1), w, 0f, false));
                s.lines.Add((new Vector2(x1, y1), new Vector2(x0, y1), w, 0f, false));
                s.lines.Add((new Vector2(x0, y1), new Vector2(x0, y0), w, 0f, false));
            }
            Rectangle(Margin, Margin, PaperW - Margin, PaperH - Margin, 1.2f);
            Rectangle(Margin, Margin, PaperW - Margin, Margin + TitleH, 1.2f);
            var cells = new (string label, string value, float width)[] {
                ("ROBOT", name, 3.3f),
                ("OVERALL SIZE (W x D x H)", Inch.Format(Round16(size.x)) + " x " + Inch.Format(Round16(size.z)) + " x " + Inch.Format(Round16(size.y)), 2.7f),
                ("WEIGHT", weight, 1.25f),
                ("SCALE", "1 : " + (1f / k).ToString(1f / k >= 10f ? "0" : "0.#", CultureInfo.InvariantCulture), 1.05f),
                ("DATE", DateTime.Now.ToString("MMM d, yyyy", CultureInfo.InvariantCulture), 0f),
            };
            var x = Margin;
            for (var i = 0; i < cells.Length; i++) {
                var w = cells[i].width > 0f ? cells[i].width : PaperW - Margin - x;
                if (i > 0) s.lines.Add((new Vector2(x, Margin), new Vector2(x, Margin + TitleH), Line, 0f, false));
                s.texts.Add((new Vector2(x + 0.1f, Margin + TitleH - 0.2f), cells[i].label, 7f, -1, false, false, 0.45f));
                s.texts.Add((new Vector2(x + 0.1f, Margin + 0.22f), cells[i].value, i == 0 ? 15f : 12f, -1, false, true, 0f));
                x += w;
            }
            s.texts.Add((new Vector2(PaperW - Margin - 0.08f, PaperH - Margin - 0.2f), "Made with Protobot · inches", 7f, 1, false, false, 0.55f));
            return s;
        }

        private static float Round16(float inches) => Mathf.Round(inches * 16f) / 16f;

        // ------------------------------------------------------------------ the views

        /// <summary>The three views, flat, on white, at <paramref name="dpi"/> dots per paper inch.</summary>
        private Texture2D[] RenderViews(Sheet s, int dpi) {
            var result = new Texture2D[4];
            var cam = new RobotPicture { orthographic = true };
            foreach (var part in DrawingParts()) cam.only.Add(part);
            if (!chosenOnly || chosen.Count == 0) cam.only.Clear();
            var floor = s.box.min.y;
            var center = new Vector3(s.box.center.x, floor + s.extent.y / 2f, s.box.center.z);
            var big = new Bounds(center, s.extent * 1.05f);
            big.Encapsulate(s.box);
            for (var v = 0; v < 4; v++) {
                if (s.views[v].width <= 0f) continue;
                if (v == 3) {
                    result[3] = RenderIso(cam, s, dpi);
                    continue;
                }
                var (_, yaw, pitch) = DrawingViews[v];
                float worldW = v == 2 ? s.extent.z : s.extent.x, worldH = v == 1 ? s.extent.z : s.extent.y;
                var px = Mathf.Max(8, Mathf.RoundToInt(s.views[v].width * dpi));
                var py = Mathf.Max(8, Mathf.RoundToInt(s.views[v].height * dpi));
                var aspect = (float)px / py;
                cam.FitBox(big, new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad) * Mathf.Cos(pitch * Mathf.Deg2Rad), Mathf.Sin(pitch * Mathf.Deg2Rad),
                    Mathf.Cos(yaw * Mathf.Deg2Rad) * Mathf.Cos(pitch * Mathf.Deg2Rad)), aspect);
                cam.yaw = yaw;
                cam.pitch = pitch;
                cam.target = center;
                cam.half = Mathf.Max(worldH / 2f, worldW / 2f / aspect);
                var target = cam.Render(Color.white, px, py);
                if (target == null) continue;
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                var texture = new Texture2D(px, py, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, px, py), 0, 0);
                texture.Apply();
                RenderTexture.active = previous;
                target.Release();
                Destroy(target);
                result[v] = texture;
            }
            return result;
        }

        /// <summary>The 3D view: flat, from the front and the drawing's right side, as tight as the parts allow.</summary>
        private Texture2D RenderIso(RobotPicture cam, Sheet s, int dpi) {
            var r = s.views[3];
            var px = Mathf.Max(8, Mathf.RoundToInt(r.width * dpi));
            var py = Mathf.Max(8, Mathf.RoundToInt(r.height * dpi));
            var aspect = (float)px / py;
            cam.FitBox(s.box, new Vector3(-1f, 0.8f, 1f), aspect);
            var points = new List<Vector3>();
            foreach (var part in DrawingParts())
                foreach (var renderer in part.GetComponentsInChildren<Renderer>()) {
                    if (!renderer.enabled) continue;
                    var b = renderer.bounds;
                    for (var i = 0; i < 8; i++)
                        points.Add(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)));
                }
            cam.Tighten(points, aspect, 0.92f);
            var target = cam.Render(Color.white, px, py);
            if (target == null) return null;
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(px, py, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, px, py), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            target.Release();
            Destroy(target);
            return texture;
        }

        private void FreeDrawing() {
            if (drawingViews == null) return;
            foreach (var t in drawingViews) if (t != null) Destroy(t);
            drawingViews = null;
        }

        // ------------------------------------------------------------------ drawing it

        /// <summary>The sheet in UI, inside <paramref name="paper"/> (sized 100 units a paper inch, its pivot bottom left).</summary>
        private static void DrawSheet(RectTransform paper, Sheet s, Texture2D[] views) {
            const float U = 100f;   // units a paper inch
            var white = Ui.Image(paper, "Paper", Color.white);
            white.rectTransform.Fill();
            white.raycastTarget = false;
            for (var v = 0; v < s.views.Length; v++) {
                if (views == null || v >= views.Length || views[v] == null) continue;
                var picture = Ui.Rect("View " + v, paper).gameObject.AddComponent<RawImage>();
                picture.texture = views[v];
                picture.raycastTarget = false;
                var r = picture.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = Vector2.zero;
                r.anchoredPosition = s.views[v].position * U;
                r.sizeDelta = s.views[v].size * U;
            }
            var shapes = ShapeGraphic.Create(paper);
            shapes.rectTransform.pivot = Vector2.zero;
            const float PointUnits = U / 72f;
            foreach (var (a, b, width, gray, dashed) in s.lines) {
                var color = new Color(gray, gray, gray);
                if (dashed) shapes.Dashed(a * U, b * U, color, Mathf.Max(1f, width * PointUnits), 0.12f * U, 0.08f * U);
                else shapes.Line(a * U, b * U, color, Mathf.Max(0.8f, width * PointUnits));
            }
            foreach (var (a, b, c) in s.arrows) shapes.Triangle(a * U, b * U, c * U, new Color(0.15f, 0.15f, 0.15f));
            foreach (var (at, text, size, align, up, bold, gray) in s.texts) {
                var t = Ui.Text(paper, "Text", text, size * PointUnits, new Color(gray, gray, gray), bold ? Theme.Medium : null,
                    align < 0 ? TextAlignmentOptions.BottomLeft : align > 0 ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.Bottom);
                t.raycastTarget = false;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                var r = t.rectTransform;
                r.anchorMin = r.anchorMax = Vector2.zero;
                r.pivot = new Vector2(align < 0 ? 0f : align > 0 ? 1f : 0.5f, 0f);
                r.sizeDelta = new Vector2(8f * U, size * PointUnits * 1.4f);
                r.anchoredPosition = at * U;
                if (up) r.localEulerAngles = new Vector3(0f, 0f, 90f);
            }
        }

        /// <summary>Keeps the paper (1100 x 850 units) fitted in its frame.</summary>
        private class PaperFit : MonoBehaviour {
            public RectTransform paper;

            private void LateUpdate() {
                if (paper == null) return;
                var frame = ((RectTransform)transform).rect;
                var scale = Mathf.Min(frame.width / (PaperW * 100f), frame.height / (PaperH * 100f));
                paper.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private static RectTransform Paper(Transform parent) {
            var paper = Ui.Rect("Sheet", parent);
            paper.anchorMin = paper.anchorMax = new Vector2(0.5f, 0.5f);
            paper.pivot = new Vector2(0.5f, 0.5f);
            paper.sizeDelta = new Vector2(PaperW * 100f, PaperH * 100f);
            // children use the bottom left as their origin
            var inner = Ui.Rect("Paper", paper);
            inner.anchorMin = Vector2.zero;
            inner.anchorMax = Vector2.one;
            inner.offsetMin = inner.offsetMax = Vector2.zero;
            inner.pivot = Vector2.zero;
            return inner;
        }

        // ------------------------------------------------------------------ the section

        private void MakeDrawing(int dpi) {
            FreeDrawing();
            var box = RobotPicture.BoundsOf(DrawingParts());
            if (box == null) {
                drawing = null;
                return;
            }
            drawing = Layout(box.Value, DrawingBox, ModelExport.BuildName(), TopBar.Weight ?? "-");
            drawingViews = RenderViews(drawing, dpi);
        }

        private void DrawingPage(RectTransform content) {
            PageStyle.Heading(content, "Drawings", "A dimensioned drawing of the robot: front, top and side views at one scale with the overall sizes, for your engineering notebook. Saved in Pictures\\Protobot.");
            var middle = Ui.Rect("Middle", content);
            var row = Ui.Row(middle, 24f);
            row.childForceExpandHeight = true;
            middle.Size(-1, 380f);
            middle.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;

            var left = Ui.Rect("Left", middle);
            left.Size(-1, -1, 1f);
            MakeDrawing(PreviewDpi);
            if (drawing == null) Ui.Text(left, "None", "Nothing to draw: place some parts first.", Theme.FontBody, PageStyle.Faint).Size(-1, 40f);
            else {
                var paper = Paper(left);
                left.gameObject.AddComponent<PaperFit>().paper = (RectTransform)paper.parent;
                DrawSheet(paper, drawing, drawingViews);
            }

            var options = Ui.Rect("Options", middle);
            Ui.Column(options, 6f);
            options.Size(320f, -1f, 0f);
            PageStyle.Label(options, "Parts");
            PageStyle.Pills(options, new[] { "Whole robot", chosen.Count > 0 ? "Chosen (" + chosen.Count + ")" : "Chosen parts" }, chosenOnly && chosen.Count > 0 ? 1 : 0, i => {
                if (i == 1 && chosen.Count == 0) {
                    Interface.Say("Choose the parts in Pictures (Parts > Chosen parts), then come back", false);
                    return;
                }
                chosenOnly = i == 1;
                Show(section);
            });
            PageStyle.Label(options, "18\" sizing box");
            PageStyle.Pills(options, new[] { "Off", "Dashed in each view" }, DrawingBox ? 1 : 0, i => {
                DrawingBox = i == 1;
                Show(section);
            });
            if (drawing != null) {
                PageStyle.Label(options, "Overall size");
                var size = drawing.box.size;
                var fits = size.x <= 18.0001f && size.y <= 18.0001f && size.z <= 18.0001f;
                var text = Ui.Text(options, "Size", Inch.Format(Round16(size.x)) + " wide, " + Inch.Format(Round16(size.z)) + " deep, " + Inch.Format(Round16(size.y)) + " tall"
                                                     + (fits ? "\nFits in the 18\" box" : "\nBigger than the 18\" box"), Theme.FontBody, fits ? Color.white : Theme.Warning);
                text.textWrappingMode = TextWrappingModes.Normal;
                text.Size(-1, 48f);
            }

            var bottom = Ui.Rect("Bottom", content);
            Ui.Row(bottom, 10f);
            bottom.Size(-1, 48f);
            PageStyle.Soft(bottom, "Folder", "Show the folder", PictureSaver.OpenFolder, 48f);
            Ui.Rect("Space", bottom).Size(-1, -1, 1f);
            var png = PageStyle.Soft(bottom, "Save PNG", "Save picture", () => SaveDrawing(false), 48f);
            png.interactable = drawing != null;
            var pdf = Ui.Button(bottom, "Save PDF", "Save PDF", () => SaveDrawing(true), true, 10f, Theme.FontTitle);
            pdf.Size(180f, 48f);
            pdf.interactable = drawing != null;
        }

        // ------------------------------------------------------------------ saving

        private void SaveDrawing(bool pdf) {
            var box = RobotPicture.BoundsOf(DrawingParts());
            if (box == null) return;
            var name = ModelExport.BuildName();
            var sheet = Layout(box.Value, DrawingBox, name, TopBar.Weight ?? "-");
            var views = RenderViews(sheet, ExportDpi);
            Directory.CreateDirectory(PictureSaver.Folder);
            var path = Path.Combine(PictureSaver.Folder, name + " drawing " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture) + (pdf ? ".pdf" : ".png"));
            try {
                if (pdf) SavePdf(sheet, views, path);
                else File.WriteAllBytes(path, SheetPng(sheet, views).EncodeToPNG());
            }
            catch (Exception e) {
                Interface.Say("Couldn't save the drawing: " + e.Message, false);
                return;
            }
            finally {
                foreach (var t in views) if (t != null) Destroy(t);
            }
            Audio.Sounds.Play(Audio.Sounds.Tick);
            Interface.Announce("Saved the drawing in Pictures\\Protobot: " + Path.GetFileName(path));
        }

        private static void SavePdf(Sheet s, Texture2D[] views, string path) {
            const float P = 72f;
            var writer = new PdfWriter();
            writer.NewPage();
            for (var v = 0; v < views.Length; v++)
                if (views[v] != null)
                    writer.Picture(views[v].EncodeToJPG(92), views[v].width, views[v].height, s.views[v].x * P, s.views[v].y * P, s.views[v].width * P, s.views[v].height * P);
            foreach (var (a, b, width, gray, dashed) in s.lines) writer.Line(a.x * P, a.y * P, b.x * P, b.y * P, width, gray, dashed ? 0.12f * P : 0f);
            foreach (var (a, b, c) in s.arrows) writer.Triangle(a * P, b * P, c * P, 0.15f);
            foreach (var (at, text, size, align, up, bold, gray) in s.texts) {
                var width = PdfWriter.TextWidth(text, size);
                var shift = align < 0 ? 0f : align > 0 ? width : width / 2f;
                if (up) writer.TextUp(text, at.x * P, at.y * P - shift, size, bold, gray);
                else writer.Text(text, at.x * P - shift, at.y * P, size, bold, gray);
            }
            writer.Save(path);
        }

        /// <summary>The sheet drawn offscreen at 300 dpi: the same UI on a canvas of its own, through a camera of its own.</summary>
        private static Texture2D SheetPng(Sheet s, Texture2D[] views) {
            int width = Mathf.RoundToInt(PaperW * ExportDpi), height = Mathf.RoundToInt(PaperH * ExportDpi);
            const int Layer = 5;
            var holder = new GameObject("Drawing export") { layer = Layer };
            var camera = holder.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.white;
            camera.cullingMask = 1 << Layer;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = target;
            var canvasObject = new GameObject("Drawing canvas") { layer = Layer };
            canvasObject.transform.SetParent(holder.transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10f;
            var paper = Paper(canvasObject.transform);
            ((RectTransform)paper.parent).localScale = Vector3.one * ExportDpi / 100f;
            DrawSheet(paper, s, views);
            foreach (var t in holder.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            Canvas.ForceUpdateCanvases();
            foreach (var text in holder.GetComponentsInChildren<TMP_Text>(true)) text.ForceMeshUpdate();
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            picture.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            target.Release();
            Destroy(target);
            DestroyImmediate(holder);
            return picture;
        }
    }
}
