using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Polycarb {
    // V2 (#24, a team's ask: "a sharpie tool"): drawing on the piece, like a simple paint program. Make piece > Draw on it
    // shows the piece flat with a small bar: Marker, Line, Fill, Eraser, three sizes, a row of colors (More: any color)
    // and Clear. Strokes go into the sketch (SketchData.strokes), so Undo/Redo, saving and editing the piece again all
    // keep them; Create/Save piece bakes them onto the piece (PieceDrawing).
    public partial class SheetEditor {
        private enum PaintTool { Marker, Line, Fill, Eraser }

        private static readonly float[] PaintSizes = { 1f / 32f, 1f / 16f, 1f / 8f, 1f / 4f };
        private static readonly string[] PaintSizeNames = { "Fine", "Thin", "Medium", "Thick" };
        private const string PaintColorKey = "V2.Sketch.PaintColor", PaintSizeKey = "V2.Sketch.PaintSize";

        private RectTransform paintBar;
        private RawImage paintImage;
        private Texture2D paintTexture;
        private PaintTool paintTool = PaintTool.Marker;
        private int paintSize = 1;
        private Color paintColor = new(0.1f, 0.1f, 0.1f, 1f);
        private readonly List<(Image background, ShapeGraphic icon, PaintTool tool)> paintToolButtons = new();
        private readonly List<(Image chip, int index)> paintSizeButtons = new();
        private Image paintSwatch;

        // The piece's grid and what's painted (strokes so far), and the stroke being drawn.
        private PieceDrawing.Grid paintGrid;
        private Color[] paintPixels;
        private SketchData paintedSketch;
        private int paintedStrokes = -1, paintedVersion = -1;
        private List<List<Vector2>> paintLoops;
        private DrawStroke stroke;
        private bool paintDirty;

        private bool Painting => stage == Stage.Draw;

        // ------------------------------------------------------------------ the bar

        private void BuildPaintBar() {
            paintBar = Ui.Panel(transform, "Paint Bar", Theme.Panel, 10f).rectTransform;
            paintBar.anchorMin = new Vector2(0f, 1f);
            paintBar.anchorMax = new Vector2(1f, 1f);
            paintBar.pivot = new Vector2(0.5f, 1f);
            paintBar.offsetMin = new Vector2(14f, -126f);
            paintBar.offsetMax = new Vector2(-14f, -60f);
            paintBar.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Row(paintBar, 4f, new RectOffset(10, 10, 4, 4));
            paintBar.gameObject.SetActive(false);

            if (ColorUtility.TryParseHtmlString("#" + PlayerPrefs.GetString(PaintColorKey, "1A1A1A"), out var saved)) paintColor = saved;
            paintSize = Mathf.Clamp(PlayerPrefs.GetInt(PaintSizeKey, 1), 0, PaintSizes.Length - 1);

            foreach (var (tool, name, help) in new[] {
                         (PaintTool.Marker, "Marker", "Draw freehand, like a marker on the plastic."),
                         (PaintTool.Line, "Line", "Drag for a straight line."),
                         (PaintTool.Fill, "Fill", "Click an area to fill it with the color (it stops at lines and the piece's edge)."),
                         (PaintTool.Eraser, "Eraser", "Rub out what's drawn."),
                     }) {
                var t = tool;
                var (background, icon) = ToolbarButton(tool == PaintTool.Line ? "Line" : "Paint" + name, name, null, help, () => SetPaintTool(t), paintBar);
                paintToolButtons.Add((background, icon, tool));
            }
            Ui.Divider(paintBar, true).Size(1f, 46f);

            // Sizes: a dot as big as the line.
            for (var i = 0; i < PaintSizes.Length; i++) {
                var index = i;
                var chip = Ui.Image(paintBar, "Size " + PaintSizeNames[i], new Color(1f, 1f, 1f, 0f), 7f, true);
                chip.Size(34f, 46f);
                var button = chip.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => SetPaintSize(index));
                var hover = chip.gameObject.AddComponent<HoverTint>();
                hover.target = chip;
                var dot = Ui.Image(chip.transform, "Dot", Theme.Text, 20f);
                var d = 3f + i * 4f;
                dot.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(d, d));
                Ui.Tip(chip, PaintSizeNames[i] + " (" + Inch.Format(PaintSizes[i]) + ")");
                paintSizeButtons.Add((chip, i));
            }
            Ui.Divider(paintBar, true).Size(1f, 46f);

            // Colors: the one in use, then the palette in two rows.
            paintSwatch = Ui.Image(paintBar, "Color", paintColor, 8f, true);
            paintSwatch.Size(40f, 40f);
            var ring = paintSwatch.gameObject.AddComponent<Outline>();
            ring.effectColor = Theme.Text;
            ring.effectDistance = new Vector2(1.5f, -1.5f);
            Ui.Tip(paintSwatch, "Color in use");
            var palette = Ui.Rect("Palette", paintBar);
            palette.Size(7 * 22f, 46f);
            var grid = palette.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(19f, 19f);
            grid.spacing = new Vector2(3f, 4f);
            grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.MiddleLeft;
            foreach (var color in PaintPalette) {
                var chip = Ui.Image(palette, "Chip", color, 4f, true);
                var edge = chip.gameObject.AddComponent<Outline>();   // dark colors show on the dark bar
                edge.effectColor = new Color(1f, 1f, 1f, 0.25f);
                edge.effectDistance = new Vector2(1f, -1f);
                var button = chip.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                var c = color;
                button.onClick.AddListener(() => SetPaintColor(c));
                Ui.Tip(chip, "#" + ColorUtility.ToHtmlStringRGB(color));
            }
            var more = Ui.Button(paintBar, "More colors", "More…", null, false, 6f, Theme.FontSmall);
            more.Size(-1, 30f);
            more.onClick.AddListener(() => ColorPickerPanel.Toggle((RectTransform)more.transform, paintColor, SetPaintColor));
            Ui.Tip(more, "More colors", null, "Pick any color.");
            Ui.Divider(paintBar, true).Size(1f, 46f);

            var clear = Ui.Button(paintBar, "Clear", "Clear", ClearDrawing, false, 6f, Theme.FontSmall);
            clear.Size(-1, 30f);
            Ui.Tip(clear, "Clear the drawing", null, "Takes everything drawn off the piece (Ctrl+Z puts it back).");
            SetPaintTool(PaintTool.Marker);
            SetPaintSize(paintSize);
        }

        // Marker colors teams use, then the team colors.
        private static readonly Color[] PaintPalette = {
            ColorPickerPanel.Hex("1A1A1A"), ColorPickerPanel.Hex("F2F2F2"), ColorPickerPanel.Hex("C8102E"), ColorPickerPanel.Hex("E8641B"),
            ColorPickerPanel.Hex("F2B705"), ColorPickerPanel.Hex("2E9E44"), ColorPickerPanel.Hex("1A9E9E"), ColorPickerPanel.Hex("1F4FBF"),
            ColorPickerPanel.Hex("6A3FA0"), ColorPickerPanel.Hex("E04E9A"), ColorPickerPanel.Hex("8B5A2B"), ColorPickerPanel.Hex("B9BEC4"),
            ColorPickerPanel.Hex("5D6166"), ColorPickerPanel.Hex("D4AF37"),
        };

        private void SetPaintTool(PaintTool tool) {
            paintTool = tool;
            foreach (var (background, icon, t) in paintToolButtons) {
                var on = t == tool;
                background.color = on ? Theme.Accent : new Color(1f, 1f, 1f, 0f);
                var hover = background.GetComponent<HoverTint>();
                if (hover != null) hover.enabled = !on;
                SketchIcons.Draw(icon, t == PaintTool.Line ? "Line" : "Paint" + t, Theme.Text);
            }
            if (Painting) BuildSide();
        }

        private void SetPaintSize(int index) {
            paintSize = index;
            PlayerPrefs.SetInt(PaintSizeKey, index);
            foreach (var (chip, i) in paintSizeButtons) {
                chip.color = i == index ? new Color(1f, 1f, 1f, 0.16f) : new Color(1f, 1f, 1f, 0f);
                var hover = chip.GetComponent<HoverTint>();
                if (hover != null) hover.enabled = i != index;
            }
        }

        private void SetPaintColor(Color color) {
            color.a = 1f;
            paintColor = color;
            PlayerPrefs.SetString(PaintColorKey, ColorUtility.ToHtmlStringRGB(color));
            if (paintSwatch != null) paintSwatch.color = color;
            if (paintTool == PaintTool.Eraser) SetPaintTool(PaintTool.Marker);
        }

        private void ClearDrawing() {
            if (sketch.strokes.Count == 0) return;
            Remember();
            sketch.strokes.Clear();
            paintDirty = true;
            BuildSide();
        }

        // ------------------------------------------------------------------ the stage

        private void BuildPaintSide() {
            Dialog.Heading(side, "Draw on the piece");
            Wrapped(paintTool switch {
                PaintTool.Marker => "Drag to draw. Shift: a straight line.",
                PaintTool.Line => "Drag from one end to the other.",
                PaintTool.Fill => "Click an area to fill it. It stops at lines and the piece's edge.",
                _ => "Drag over what you want to rub out.",
            }, Theme.TextDim);
            Wrapped("What you draw shows on the piece in the robot (on both faces of see-through plastic).", Theme.TextFaint);
        }

        // Entering the stage: the piece's outline, the picture and the view fitted on it.
        private void EnterPaint() {
            var chosen = ChosenFaces();
            paintLoops = chosen.Count > 0 && regions != null ? regions.Outline(chosen) : new List<List<Vector2>>();
            paintGrid = PieceDrawing.GridFor(paintLoops);
            paintDirty = true;
            if (paintImage == null) {
                paintImage = Ui.Rect("Drawing", canvasRect).gameObject.AddComponent<RawImage>();
                paintImage.raycastTarget = false;
                paintImage.rectTransform.anchorMin = paintImage.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                paintImage.transform.SetSiblingIndex(0);   // under the outlines (shapes)
            }
            paintImage.gameObject.SetActive(true);
            FitRect(paintGrid.rect);
        }

        private void LeavePaint() {
            stroke = null;
            if (paintImage != null) paintImage.gameObject.SetActive(false);
            if (ColorPickerPanel.IsOpen && !ColorPickerPanel.IsFloating) ColorPickerPanel.Close();
        }

        private void FitRect(Rect rect) {
            var area = canvasRect.rect;
            var size = rect.size + Vector2.one * 1f;
            zoom = Mathf.Clamp(Mathf.Min(area.width / size.x, area.height / size.y), 4f, 2000f);
            pan = new Vector2(area.width, area.height) / 2f - rect.center * zoom;
        }

        // ------------------------------------------------------------------ the mouse

        private void HandlePaintMouse(Mouse mouse, Vector2 canvasMouse) {
            if (ColorPickerPanel.IsOpen && !ColorPickerPanel.IsFloating) return;
            var at = ToSketch(canvasMouse);
            var shift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            if (mouse.leftButton.wasPressedThisFrame) {
                if (paintTool == PaintTool.Fill) {
                    if (!paintGrid.rect.Contains(at)) return;
                    Remember();
                    sketch.strokes.Add(new DrawStroke { kind = PieceDrawing.Fill, color = paintColor, points = new List<Vector2> { at } });
                    paintDirty = true;
                    return;
                }
                stroke = new DrawStroke {
                    kind = paintTool == PaintTool.Eraser ? PieceDrawing.Eraser : paintTool == PaintTool.Line ? PieceDrawing.Line : PieceDrawing.Marker,
                    color = paintColor, width = PaintSizes[paintSize] * (paintTool == PaintTool.Eraser ? 2f : 1f), points = new List<Vector2> { at },
                };
                if (stroke.kind != PieceDrawing.Line) PaintLive(at, at);
                return;
            }
            if (stroke == null) return;
            if (mouse.leftButton.isPressed) {
                var straight = stroke.kind == PieceDrawing.Line || (shift && stroke.kind == PieceDrawing.Marker);
                if (straight) {
                    if (stroke.points.Count == 1) stroke.points.Add(at);
                    else stroke.points[^1] = at;
                    return;
                }
                var last = stroke.points[^1];
                if (Vector2.Distance(last, at) * zoom < 1.5f) return;
                stroke.points.Add(at);
                PaintLive(last, at);
                return;
            }
            // Let go: the stroke is kept (one undo step).
            var made = stroke;
            stroke = null;
            if (made.kind == PieceDrawing.Line && made.points.Count < 2) return;
            Remember();
            sketch.strokes.Add(made);
            paintDirty = true;
        }

        // A bit of the stroke being drawn, straight onto the picture (the whole picture is made again when it's let go).
        private void PaintLive(Vector2 from, Vector2 to) {
            if (paintPixels == null || stroke == null) return;
            var radius = Mathf.Max(0.6f, stroke.width * paintGrid.perInch / 2f);
            PieceDrawing.Segment(paintGrid, paintPixels, paintGrid.ToPixel(from), paintGrid.ToPixel(to), radius, stroke);
            ShowPicture();
        }

        // ------------------------------------------------------------------ drawing it

        private void DrawPaint(Vector2 canvasMouse, bool inside) {
            if (paintDirty || paintedSketch != sketch || paintedStrokes != sketch.strokes.Count || paintedVersion != version || paintPixels == null) {
                paintDirty = false;
                paintedSketch = sketch;
                paintedStrokes = sketch.strokes.Count;
                paintedVersion = version;
                paintPixels = PieceDrawing.Paint(paintGrid, sketch.strokes);
                ShowPicture();
            }
            // The picture over the piece's box.
            var a = ToCanvas(paintGrid.rect.min);
            var b = ToCanvas(paintGrid.rect.max);
            var rt = paintImage.rectTransform;
            rt.anchoredPosition = (a + b) / 2f - canvasRect.rect.center;
            rt.sizeDelta = new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
            // The outline, the line being drawn, and the brush under the mouse.
            foreach (var loop in paintLoops) shapes.Polyline(loop.Select(p => ToCanvas(p)).ToList(), new Color(1f, 1f, 1f, 0.7f), 1.4f, true);
            if (stroke != null && stroke.points.Count == 2 && (stroke.kind == PieceDrawing.Line || stroke.kind == PieceDrawing.Marker)) {
                var w = Mathf.Max(1f, stroke.width * zoom);
                var p0 = ToCanvas(stroke.points[0]);
                var p1 = ToCanvas(stroke.points[1]);
                shapes.Line(p0, p1, stroke.color, w);
                shapes.Disc(p0, w / 2f, stroke.color, 16);
                shapes.Disc(p1, w / 2f, stroke.color, 16);
            }
            if (inside && paintTool != PaintTool.Fill) {
                var r = PaintSizes[paintSize] * (paintTool == PaintTool.Eraser ? 2f : 1f) * zoom / 2f;
                shapes.Ring(canvasMouse, Mathf.Max(2f, r), new Color(1f, 1f, 1f, 0.85f), 1.2f, 24);
            }
            else if (inside) {
                shapes.Disc(canvasMouse + new Vector2(8f, -8f), 4f, paintColor, 12);
                shapes.Ring(canvasMouse + new Vector2(8f, -8f), 4.5f, Color.white, 1f, 12);
            }
        }

        // The picture as shown: the plastic's color inside the piece, the drawing over it.
        private void ShowPicture() {
            var g = paintGrid;
            if (paintTexture == null || paintTexture.width != g.width || paintTexture.height != g.height) {
                if (paintTexture != null) Destroy(paintTexture);
                paintTexture = new Texture2D(g.width, g.height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                paintImage.texture = paintTexture;
            }
            var plastic = PlasticMaterials.Find(finish);
            var under = Swatch(plastic);
            under = new Color(under.r, under.g, under.b, Mathf.Max(0.55f, under.a));
            var shown = new Color[paintPixels.Length];
            for (var i = 0; i < shown.Length; i++) {
                if (!g.inside[i]) continue;
                var p = paintPixels[i];
                var a = p.a + under.a * (1f - p.a);
                shown[i] = a <= 0f ? Color.clear : new Color((p.r * p.a + under.r * under.a * (1f - p.a)) / a, (p.g * p.a + under.g * under.a * (1f - p.a)) / a, (p.b * p.a + under.b * under.a * (1f - p.a)) / a, a);
            }
            paintTexture.SetPixels(shown);
            paintTexture.Apply(false);
        }
    }
}
