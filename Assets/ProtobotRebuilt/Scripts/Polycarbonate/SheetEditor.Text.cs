using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Protobot.Custom;
using Protobot.Interface;
using Protobot.StateSystems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Polycarb {
    // V2 (build 219): the Text tool (#59) and splitting a piece into pieces (#55).
    public partial class SheetEditor {
        // ------------------------------------------------------------------ text

        private static SketchText newText = new();   // what the tool puts down next (kept while the app runs)
        private List<List<Vector2>> textPreview;
        private string textPreviewOf;

        private List<List<Vector2>> TextOutlines(SketchText text) {
            var key = JsonUtility.ToJson(text);
            if (textPreviewOf != key) {
                textPreviewOf = key;
                textPreview = SketchLetters.Outlines(text, out _);
            }
            return textPreview;
        }

        private void DrawTextPreview(Vector2 at, Color color) {
            if (string.IsNullOrWhiteSpace(newText.text)) {
                Label(ToCanvas(at) + new Vector2(0f, 18f), "Type the text on the right first", Theme.Dimension, true);
                return;
            }
            foreach (var ring in TextOutlines(newText)) shapes.Polyline(ring.Select(p => ToCanvas(at + p)).ToList(), color, 1.6f, true);
        }

        private void PlaceText(SnapInfo snap) {
            if (string.IsNullOrWhiteSpace(newText.text)) {
                Interface.Interface.Say("Type the text on the right first", false);
                return;
            }
            Remember();
            var text = newText.Copy();
            text.point = 0;
            var made = sketch.SetText(text, snap.p, out var why);
            if (made == null) {
                undo.RemoveAt(undo.Count - 1);
                Interface.Interface.Say(why, false);
                return;
            }
            if (why != null) Interface.Interface.Say(why, false);
            Audio.Sounds.Play(Audio.Sounds.Clack);
            SetTool(Tool.Select);
            selectedEntities.AddRange(made);
            Changed();
        }

        // Makes the text again after one of its settings changed (a typed value: one undo step each).
        private void ChangeText(SketchText text, bool placed, System.Action<SketchText> change) {
            if (!placed) {
                change(text);
                BuildSide();
                return;
            }
            var next = text.Copy();
            change(next);
            Remember();
            var made = sketch.SetText(next, Vector2.zero, out var why);
            if (made == null) undo.RemoveAt(undo.Count - 1);
            if (why != null) Interface.Interface.Say(why, false);
            if (made != null) {
                ClearSelection();
                selectedEntities.AddRange(made);
            }
            Changed();
        }

        private void TextFields(SketchText text, bool placed) {
            if (placed) Dialog.Heading(side, "Text");
            TrueType.LookForFonts();
            var field = Ui.Field(side, "Text", text.text, value => {
                if (value == text.text) return;
                ChangeText(text, placed, t => t.text = value);
            }, Theme.FontBody);
            field.Size(-1, 34f);
            if (!placed) field.onValueChanged.AddListener(value => newText.text = value);   // the preview follows as it's typed
            var row = Dialog.Row(side, "Font", 32f, 90f);
            var ours = System.Array.IndexOf(SketchLetters.Ours, text.font);
            Popup.Choice(row, SketchLetters.Ours.Append("On this computer…").ToArray(), ours, i => {
                if (i < SketchLetters.Ours.Length) ChangeText(text, placed, t => (t.font, t.fontName) = (SketchLetters.Ours[i], SketchLetters.Ours[i]));
                else PickFont((name, path) => ChangeText(text, placed, t => (t.font, t.fontName) = ("file:" + path, name)));
            }, 190f, text.fontName);
            NumberField("Height", text.height, v => ChangeText(text, placed, t => t.height = Mathf.Clamp(v, 0.125f, 24f)));
            NumberField("Angle", text.turn, v => ChangeText(text, placed, t => t.turn = v), "°", false);
            NumberField("Spacing", text.spacing * 100f, v => ChangeText(text, placed, t => t.spacing = Mathf.Clamp(v, -50f, 300f) / 100f), "%", false);
            ToolOptions.Switch(side, "Bridges hold the middles in", text.bridges, on => ChangeText(text, placed, t => t.bridges = on));
            Wrapped(text.bridges ? "Letters like A, 0 and 4 are cut as a stencil: thin strips hold their middles in."
                : "Without bridges the middles of letters like A, 0 and 4 fall out when it's cut.", text.bridges ? Theme.TextDim : Theme.Warning);
            if (!placed) return;
            var rings = TextOutlines(text);
            if (rings.Count > 0) {
                var min = new Vector2(rings.Min(r => r.Min(p => p.x)), rings.Min(r => r.Min(p => p.y)));
                var max = new Vector2(rings.Max(r => r.Max(p => p.x)), rings.Max(r => r.Max(p => p.y)));
                Wrapped(Inch.Format(max.x - min.x) + " × " + Inch.Format(max.y - min.y) + ". Drag it to move it.", Theme.TextDim);
            }
        }

        // The fonts installed on this computer, each shown in itself (made as its row comes into sight).
        private void PickFont(System.Action<string, string> picked) {
            var dialog = Dialog.Open("Fonts on this computer", new Vector2(560f, 620f));
            var box = Ui.Rect("Box", dialog.Body).Fill();
            var search = Ui.Field(box, "Search", "", _ => { });
            var searchRect = (RectTransform)search.transform;
            searchRect.anchorMin = new Vector2(0f, 1f);
            searchRect.anchorMax = Vector2.one;
            searchRect.pivot = new Vector2(0.5f, 1f);
            searchRect.sizeDelta = new Vector2(0f, 34f);
            searchRect.anchoredPosition = Vector2.zero;
            var view = Ui.Rect("Scroll", box).Fill(0, 0, 0, 42);
            view.gameObject.AddComponent<RectMask2D>();
            view.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var list = Ui.Rect("List", view);
            list.anchorMin = new Vector2(0f, 1f);
            list.anchorMax = Vector2.one;
            list.pivot = new Vector2(0.5f, 1f);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.CatchScroll();
            scroll.viewport = view;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            const float RowHeight = 44f;
            var rows = new List<FontRow>();
            void Fill(string filter) {
                foreach (var r in rows) Destroy(r.gameObject);
                rows.Clear();
                var y = 0f;
                foreach (var (name, path) in TrueType.Installed()) {
                    if (filter.Length > 0 && name.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                    var button = Ui.Button(list, name, null, () => {
                        if (TrueType.Open(path) == null) {
                            Interface.Interface.Say("That font's letters can't be read: pick another", false);
                            return;
                        }
                        dialog.Close();
                        picked(name, path);
                    }, false, 6f);
                    var rect = (RectTransform)button.transform;
                    rect.anchorMin = new Vector2(0f, 1f);
                    rect.anchorMax = Vector2.one;
                    rect.pivot = new Vector2(0.5f, 1f);
                    rect.sizeDelta = new Vector2(-6f, RowHeight - 4f);
                    rect.anchoredPosition = new Vector2(-3f, -y);
                    y += RowHeight;
                    var label = Ui.Text(rect, "Name", name, Theme.FontSmall, Theme.TextDim);
                    label.rectTransform.Fill(12, 0, 250, 0);
                    label.overflowMode = TextOverflowModes.Ellipsis;
                    var row = button.gameObject.AddComponent<FontRow>();
                    row.path = path;
                    row.view = view;
                    rows.Add(row);
                }
                list.sizeDelta = new Vector2(0f, y);
                list.anchoredPosition = Vector2.zero;
            }
            search.onValueChanged.AddListener(value => Fill(value.Trim()));
            Fill("");
            Ui.Text(dialog.Footer, "Note", "Others can open the piece without having the font.", Theme.FontSmall, Theme.TextFaint).Size(-1, 36f, 1f);
        }

        /// <summary>A font's sample beside its name, drawn from its own outlines when the row is in sight.</summary>
        private class FontRow : MonoBehaviour {
            public string path;
            public RectTransform view;
            private bool drawn;

            private void Update() {
                if (drawn) return;
                var corners = new Vector3[4];
                ((RectTransform)transform).GetWorldCorners(corners);
                var seen = new Vector3[4];
                view.GetWorldCorners(seen);
                if (corners[1].y < seen[0].y || corners[0].y > seen[1].y) return;
                drawn = true;
                var area = Ui.Rect("Sample", transform);
                area.anchorMin = new Vector2(1f, 0f);
                area.anchorMax = Vector2.one;
                area.pivot = new Vector2(1f, 0.5f);
                area.sizeDelta = new Vector2(230f, 0f);
                area.anchoredPosition = new Vector2(-10f, 0f);
                var shapes = ShapeGraphic.Create(area);
                shapes.raycastTarget = false;
                var rings = SketchLetters.Outlines(new SketchText { text = "1234A Bot", font = "file:" + path, height = 1f, bridges = false }, out _);
                if (rings.Count == 0) return;
                float low = rings.Min(r => r.Min(p => p.x)), high = rings.Max(r => r.Max(p => p.x));
                var tall = rings.Max(r => r.Max(p => p.y)) - rings.Min(r => r.Min(p => p.y));
                var k = Mathf.Min(220f / Mathf.Max(0.01f, high - low), 26f / Mathf.Max(0.01f, tall));
                foreach (var ring in rings) shapes.Polyline(ring.Select(p => p * k + new Vector2(110f - high * k, 0f)).ToList(), Theme.Text, 1.3f, true);
            }
        }

        // ------------------------------------------------------------------ which areas make the piece

        private bool splitting;
        private List<List<Vector2>> openedLoops;   // the piece as it was when it was opened

        /// <summary>Opens a piece to be split: draw a line across it, and each side becomes a piece.</summary>
        public static void Split(CustomPartData part, GameObject piece = null) {
            if (Instance != null) return;
            Show(part, piece);
            if (Instance == null) return;
            Instance.splitting = true;
            Instance.SetTool(Tool.Line);
            Interface.Interface.Say("Draw a line right across the piece, then press Make piece", true);
        }

        private void RememberOpened() {
            openedLoops = null;
            if (editing == null || sketch.chosen.Count == 0) return;
            var was = Regions.Of(sketch);
            var faces = sketch.chosen.Select(c => was.AreaAt(c)).Where(f => f != null).Distinct().ToList();
            if (faces.Count > 0) openedLoops = was.Outline(faces);
        }

        private static Vector2 Middle(List<List<Vector2>> loops) {
            var points = loops.Where(l => Regions.SignedArea(l) > 0f).SelectMany(l => l).ToList();
            return points.Count == 0 ? Vector2.zero : (points.Aggregate(Vector2.Min) + points.Aggregate(Vector2.Max)) / 2f;
        }

        private void ChooseAtStart() {
            if (regions == null) return;
            if (splitting && openedLoops != null) {
                // Every part of the piece as it was, cut up by the lines drawn since; what's inside those (holes) stays out.
                bool InPiece(Vector2 p) => openedLoops.Any(l => Regions.SignedArea(l) > 0f && Geometry.MeshSlicer.Contains(l, p))
                                           && !openedLoops.Any(l => Regions.SignedArea(l) <= 0f && Geometry.MeshSlicer.Contains(l, p));
                var parts = regions.Areas.Where(f => InPiece(InsidePoint(f))).ToList();
                var rims = parts.Where(f => regions.faces.Any(o => o.area <= 0f && o.component == f.component && o.parent == null)).ToList();
                sketch.chosen.Clear();
                sketch.chosen.AddRange(rims.Select(InsidePoint));
                if (rims.Count < 2) Interface.Interface.Say("It's still one piece: go back and draw a line right across it, from edge to edge", false);
                return;
            }
            if (sketch.chosen.Count > 0) return;
            // One outline with everything else inside it (holes, text): it's the piece, and what's inside is cut out.
            var outer = regions.faces.Where(o => o.area <= 0f && o.parent == null).ToList();
            if (outer.Count != 1) return;
            var inOuter = regions.Areas.Where(f => f.component == outer[0].component).ToList();
            if (inOuter.Count == 1) sketch.chosen.Add(InsidePoint(inOuter[0]));
        }

        // ------------------------------------------------------------------ making the pieces

        /// <summary>After an edit, the copies in the build stay where their sketch was (a piece's own middle moves when its outline
        /// grows on one side, which used to shift it).</summary>
        private void KeepPlace(CustomPartData part, List<List<Vector2>> loops) {
            if (openedLoops == null) return;
            var shift = Middle(loops) - Middle(openedLoops);
            if (shift.sqrMagnitude < 1e-8f) return;
            foreach (var obj in PartsManager.FindLoadedObjects())
                if (obj.GetComponent<SavedObject>().id == part.Id) obj.transform.position += obj.transform.rotation * new Vector3(shift.x, 0f, shift.y);
        }

        private void CreateSplit(List<Regions.Face> chosen) {
            var made = new List<(CustomPartData part, Vector2 middle)>();
            foreach (var face in chosen.OrderByDescending(f => f.AreaWithoutHoles)) {
                var loops = regions.Outline(new[] { face });
                var own = sketch.Copy();
                own.chosen = new List<Vector2> { InsidePoint(face) };
                var name = pieceName + " " + (made.Count < 26 ? ((char)('A' + made.Count)).ToString() : (made.Count + 1).ToString(CultureInfo.InvariantCulture));
                var part = PolyPart.Make(name, own, loops, thickness, null, finish);
                if (part == null) continue;
                CustomParts.Add(part);
                made.Add((part, Middle(loops)));
            }
            if (made.Count == 0) {
                Interface.Interface.Say("Couldn't make pieces from those areas", false);
                return;
            }
            // Every copy of the piece in the build gives way to its pieces, where they were in it. One undo step.
            var before = new List<IElement>();
            var after = new List<IElement>();
            var copies = editing == null || openedLoops == null ? new List<GameObject>() : PartsManager.FindLoadedObjects().Where(o => o.GetComponent<SavedObject>().id == editing.Id && !o.IsDeleted()).ToList();
            foreach (var copy in copies) {
                foreach (var (part, middle) in made) {
                    var at = middle - Middle(openedLoops);
                    var piece = PartsManager.GeneratePart(part.Id, copy.transform.position + copy.transform.rotation * new Vector3(at.x, 0f, at.y), copy.transform.rotation);
                    if (piece == null) continue;
                    before.Add(new ObjectElement(piece) { existing = false });
                    after.Add(new ObjectElement(piece) { existing = true });
                }
                before.Add(new ObjectElement(copy) { existing = true });
                new ObjectElement(copy).ApplyExistence(false);
                after.Add(new ObjectElement(copy) { existing = false });
            }
            if (after.Count > 0) {
                StateSystem.AddElements(before);
                StateSystem.AddState(new State(after));
            }
            Close();
            foreach (var (part, _) in made) PartsRecent.Use(part.Id);
            if (copies.Count > 0) {
                Audio.Sounds.Play(Audio.Sounds.Clack);
                return;
            }
            Interface.Interface.Say("Made " + made.Count + " pieces: place the first, the others are under Custom in the parts list");
            PartsBrowser.Instance?.PlaceCustom(made[0].part);
        }
    }
}
