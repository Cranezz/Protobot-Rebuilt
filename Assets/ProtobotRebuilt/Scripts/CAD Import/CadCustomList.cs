using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import, build 138): the import window once the parts are recognized: an early beta notice, the
    /// summary, and a card for each piece that came in as a custom part (a picture of it, its name and size, a Report
    /// button, a tick box in its corner). Ticked pieces are reported together: their pictures, shapes (STL, inches), the
    /// parts the recognizer came closest to and this import's log go to the developer as one bug report, so a VEX part
    /// it missed can be recognized next time; build 139: with the imported file itself (original/, unless switched off or
    /// too big). Reporting never changes the import.</summary>
    public static class CadCustomList {
        private const int Columns = 4;
        private const float CardWidth = 142f, CardHeight = 196f, PictureHeight = 104f;

        /// <summary>Pieces that came in as custom parts, copies of one shape together.</summary>
        public class Item {
            public readonly List<CadMatch> copies = new();
            public string name;
            public Vector3 size;      // inches, the box's sides largest first
            public int triangles;
            public Texture2D picture;
            public bool ticked;
            public CadMatch First => copies[0];
        }

        public class View {
            public RectTransform root;
            public TextMeshProUGUI summary;
            public List<Item> items = new();
            public Action rebuild;
        }

        public static List<Item> ItemsOf(List<CadMatch> matches) {
            var items = new List<Item>();
            foreach (var match in matches.Where(m => m.id == null && m.bodies.Count > 0)) {
                var box = Recognizer.Bounds(match.bodies[0]);
                foreach (var b in match.bodies) box.Encapsulate(Recognizer.Bounds(b));
                var sides = new[] { box.size.x, box.size.y, box.size.z }.OrderByDescending(s => s).ToArray();
                var size = new Vector3(sides[0], sides[1], sides[2]);
                var name = CadImporter.Clean(match.bodies[0].Leaf);
                var volume = match.bodies.Sum(b => b.shape?.volume ?? 0f);
                // Copies: the same name and size (to 1/32") and volume within 2%.
                var same = items.FirstOrDefault(i => i.name == name && (i.size - size).magnitude < 0.03f
                                                     && Mathf.Abs(i.First.bodies.Sum(b => b.shape?.volume ?? 0f) - volume) <= 0.02f * Mathf.Max(volume, 1e-4f));
                if (same != null) {
                    same.copies.Add(match);
                    continue;
                }
                var item = new Item { name = name, size = size, triangles = match.bodies.Sum(b => b.triangles.Count / 3) };
                item.copies.Add(match);
                items.Add(item);
            }
            return items;
        }

        /// <summary>Fills the window's body (the beta notice, the summary, the custom pieces' cards) and adds "Report
        /// selected" to its footer. `summary` is updated by the caller (the Up axis turns the robot).</summary>
        public static View Build(Dialog dialog, string summaryText, List<CadMatch> matches, string fileName, CadImporter.Extras extras) {
            var view = new View { items = ItemsOf(matches) };
            CadLog.Line("custom pieces: " + view.items.Count + " kinds, " + view.items.Sum(i => i.copies.Count) + " pieces"
                        + (view.items.Count > 0 ? " (" + string.Join(", ", view.items.Select(i => i.name + (i.copies.Count > 1 ? " x" + i.copies.Count : ""))) + ")" : ""));

            var frame = Ui.Image(dialog.Body, "List", Theme.Field, 8f);
            frame.rectTransform.Fill();
            var viewport = frame.rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Ui.Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            Ui.Column(content, 10f, new RectOffset(12, 12, 12, 14));
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.CatchScroll();   // V2 (build 183): the wheel reaches it
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            view.root = content;

            // Early beta notice.
            var notice = Ui.Rect("Beta", content);
            var noticeFill = Ui.Image(notice, "Fill", new Color(Theme.Warning.r, Theme.Warning.g, Theme.Warning.b, 0.14f), 8f);
            noticeFill.rectTransform.Fill();
            noticeFill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Column(notice, 2f, new RectOffset(12, 12, 8, 9));
            Wrap(Ui.Text(notice, "Title", "Early beta", Theme.FontBody, Theme.Warning, Theme.Medium));
            var noticeText = Ui.Text(notice, "Text", "Importing from CAD is new and may get things wrong. Your robot is still imported. "
                + "If something looks off, or a VEX part came in as a custom part below, tick it and press Report: it helps make the next version better.",
                Theme.FontBody - 1f, Theme.Text);
            Wrap(noticeText);

            // V2 (build 139): what isn't switched on yet (CadImporter.MatesReady / GuessReady).
            if (!CadImporter.MatesReady || !CadImporter.GuessReady) {
                var soon = Ui.Rect("Coming soon", content);
                var soonFill = Ui.Image(soon, "Fill", new Color(Theme.Accent.r, Theme.Accent.g, Theme.Accent.b, 0.16f), 8f);
                soonFill.rectTransform.Fill();
                soonFill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                Ui.Column(soon, 2f, new RectOffset(12, 12, 8, 9));
                Wrap(Ui.Text(soon, "Title", "Coming soon", Theme.FontBody, Theme.Accent, Theme.Medium));
                var coming = new List<string>();
                if (!CadImporter.MatesReady) coming.Add("mates read from SOLIDWORKS, Inventor and Fusion");
                if (!CadImporter.GuessReady) coming.Add("screws worked out from holes that line up");
                var line = string.Join(", and ", coming);
                Wrap(Ui.Text(soon, "Text", char.ToUpper(line[0]) + line.Substring(1) + ". For now parts are held where they touch in the file: "
                    + "wheels, gears and motors still turn on their shafts.", Theme.FontBody - 1f, Theme.Text));
            }

            view.summary = Ui.Text(content, "Summary", summaryText, Theme.FontBody, Theme.Text);
            Wrap(view.summary);

            if (view.items.Count == 0) return view;

            // Header: what these are, select all, report selected.
            var header = Ui.Rect("Custom header", content);
            Ui.Row(header, 8f, null, TextAnchor.MiddleLeft);
            header.Size(-1, 30);
            var title = Ui.Text(header, "Title", "Came in as custom parts (" + view.items.Sum(i => i.copies.Count) + ")", Theme.FontBody + 1f, Theme.Text, Theme.Medium);
            title.Size(-1, 26, 1f);
            Button all = null;
            all = Ui.Button(header, "All", "Select all", () => {
                var tick = view.items.Any(i => !i.ticked);
                foreach (var i in view.items) i.ticked = tick;
                view.rebuild();
            });
            all.Size(96, 26);
            var report = Ui.Button(header, "Report", "Report selected", () => AskReport(view.items.Where(i => i.ticked).ToList(), fileName, extras), true);
            report.Size(132, 26);
            var hint = Ui.Text(content, "Hint", "Parts Protobot doesn't have (your polycarbonate, printed or custom-made parts) are meant to come in this way. "
                + "Tick the ones that are really VEX parts, or press Report on one.", Theme.FontBody - 1f, Theme.TextDim);
            Wrap(hint);

            var grid = Ui.Rect("Cards", content);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(CardWidth, CardHeight);
            layout.spacing = new Vector2(10f, 10f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = Columns;

            view.rebuild = () => {
                foreach (Transform child in grid) UnityEngine.Object.Destroy(child.gameObject);
                foreach (var item in view.items) Card(grid, item, view, fileName, extras);
                var ticked = view.items.Count(i => i.ticked);
                if (all != null) all.GetComponentInChildren<TMP_Text>().text = view.items.All(i => i.ticked) ? "Clear" : "Select all";
                report.GetComponentInChildren<TMP_Text>().text = ticked > 0 ? "Report selected (" + ticked + ")" : "Report selected";
                report.interactable = ticked > 0;
            };
            view.rebuild();
            // The recognized parts' list (long on a big robot) goes under the cards; its first line says how many of each.
            view.summary.transform.SetAsLastSibling();
            return view;
        }

        /// <summary>Pictures again (the robot was turned onto another up axis).</summary>
        public static void Refresh(View view) {
            if (view == null) return;
            foreach (var item in view.items) {
                if (item.picture != null) UnityEngine.Object.Destroy(item.picture);
                item.picture = null;
            }
            view.rebuild?.Invoke();
        }

        private static void Wrap(TMP_Text text) {
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
        }

        private static void Card(RectTransform grid, Item item, View view, string fileName, CadImporter.Extras extras) {
            var card = Ui.Rect(item.name, grid);
            var fill = Ui.Image(card, "Fill", item.ticked ? Theme.AccentSoft : Theme.PanelRaised, 8f, true);
            fill.rectTransform.Fill();
            if (item.ticked && fill.gameObject.AddComponent<Outline>() is Outline edge) {
                edge.effectColor = Theme.Accent;
                edge.effectDistance = new Vector2(1.5f, -1.5f);
            }
            // Clicking the card ticks it.
            var cardButton = fill.gameObject.AddComponent<Button>();
            cardButton.transition = Selectable.Transition.None;
            cardButton.onClick.AddListener(() => {
                item.ticked = !item.ticked;
                view.rebuild();
            });

            item.picture ??= Picture(item);
            var picture = Ui.Rect("Picture", card).gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            picture.texture = item.picture;
            picture.color = item.picture != null ? Color.white : new Color(1f, 1f, 1f, 0f);
            picture.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(CardWidth - 12f, PictureHeight));

            var name = Ui.Text(card, "Name", item.name + (item.copies.Count > 1 ? "  ×" + item.copies.Count : ""), Theme.FontBody - 1f, Theme.Text, Theme.Medium);
            name.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -PictureHeight - 10f), new Vector2(CardWidth - 16f, 34f));
            name.textWrappingMode = TextWrappingModes.Normal;
            name.alignment = TextAlignmentOptions.TopLeft;
            var size = Ui.Text(card, "Size", Units(item.size.x) + " × " + Units(item.size.y) + " × " + Units(item.size.z) + " in", Theme.FontBody - 2f, Theme.TextDim);
            size.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -PictureHeight - 44f), new Vector2(CardWidth - 16f, 16f));

            var button = Ui.Button(card, "Report", "Report", () => AskReport(new List<Item> { item }, fileName, extras), false, Theme.RadiusSmall, Theme.FontBody - 1f);
            ((RectTransform)button.transform).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(CardWidth - 16f, 26f));
            Ui.Tip(button, "Report this part", null, "Send its picture and shape to the developer: a VEX part Protobot missed, or anything wrong with it");

            // The tick box, top left.
            var box = Ui.Image(card, "Tick", item.ticked ? Theme.Accent : new Color(Theme.Field.r, Theme.Field.g, Theme.Field.b, 0.92f), 4f, true);
            box.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(6f, -6f), new Vector2(20f, 20f));
            if (box.gameObject.AddComponent<Outline>() is Outline outline) {
                outline.effectColor = item.ticked ? Theme.Accent : new Color(1f, 1f, 1f, 0.35f);
                outline.effectDistance = new Vector2(1f, -1f);
            }
            if (item.ticked) {
                // A check mark: a short and a long white stroke (the font has no ✓).
                var shortStroke = Ui.Image(box.transform, "Check", Color.white);
                shortStroke.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-3f, -1f), new Vector2(2.5f, 7f));
                shortStroke.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
                var longStroke = Ui.Image(box.transform, "Check", Color.white);
                longStroke.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1.5f, 0.5f), new Vector2(2.5f, 12f));
                longStroke.rectTransform.localEulerAngles = new Vector3(0f, 0f, -40f);
            }
            var toggle = box.gameObject.AddComponent<Button>();
            toggle.transition = Selectable.Transition.None;
            toggle.onClick.AddListener(() => {
                item.ticked = !item.ticked;
                view.rebuild();
            });
            Ui.Tip(toggle, item.ticked ? "Untick" : "Tick", null, "Tick several parts to report them together");
        }

        private static string Units(float inches) => inches.ToString(inches < 10f ? "0.00" : "0.0", System.Globalization.CultureInfo.InvariantCulture);

        // ------------------------------------------------------------------ pictures

        private static Material pictureMaterial;

        /// <summary>A picture of the piece (all its copies look alike: the first), lit, three-quarter view.</summary>
        public static Texture2D Picture(Item item) {
            GameObject stage = null;
            try {
                stage = new GameObject("CAD Piece Picture");
                stage.transform.position = new Vector3(0f, -30000f, 0f);   // away from the build
                var mesh = MeshOf(item.First.bodies, Vector3.zero);
                var filter = stage.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                var renderer = stage.AddComponent<MeshRenderer>();
                if (pictureMaterial == null) {
                    var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    pictureMaterial = new Material(shader);
                    if (pictureMaterial.HasProperty("_Smoothness")) pictureMaterial.SetFloat("_Smoothness", 0.3f);
                }
                var material = new Material(pictureMaterial);
                var color = item.First.bodies[0].color ?? new Color(0.62f, 0.64f, 0.68f);
                color.a = 1f;   // clear polycarbonate shows as a solid piece
                material.color = color;
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                renderer.sharedMaterial = material;
                stage.layer = Custom.Thumbnails.PictureLayer;
                // A flat piece is seen more from above, so its outline shows.
                var flat = item.size.z < item.size.x * 0.12f;
                var texture = Custom.Thumbnails.RenderView(stage, Quaternion.Euler(flat ? 55f : 28f, -35f, 0f), item.name);
                UnityEngine.Object.Destroy(mesh);
                UnityEngine.Object.Destroy(material);
                return texture;
            }
            catch (Exception e) {
                CadLog.Error("picture of " + item.name, e);
                return null;
            }
            finally {
                if (stage != null) UnityEngine.Object.DestroyImmediate(stage);
            }
        }

        /// <summary>The bodies' triangles as one mesh, around their middle.</summary>
        private static Mesh MeshOf(List<CadBody> bodies, Vector3 offset) {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var b in bodies) {
                var start = vertices.Count;
                vertices.AddRange(b.vertices);
                foreach (var t in b.triangles) triangles.Add(start + t);
            }
            var box = new Bounds(vertices[0], Vector3.zero);
            foreach (var v in vertices) box.Encapsulate(v);
            for (var i = 0; i < vertices.Count; i++) vertices[i] = vertices[i] - box.center + offset;
            var mesh = new Mesh { indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------------ reporting

        private static void AskReport(List<Item> items, string fileName, CadImporter.Extras extras) {
            if (items.Count == 0) {
                Interface.Interface.Say("Tick the parts to report first", false);
                return;
            }
            var ask = Dialog.Open(items.Count == 1 ? "Report this part" : "Report " + items.Count + " parts", new Vector2(540f, 380f));
            Ui.Column(ask.Body, 8f);
            var words = Ui.Text(ask.Body, "Text", "Sends the developer " + (items.Count == 1 ? "a picture and the shape of this part" : "pictures and the shapes of these parts")
                + ", the parts Protobot thought they were closest to and this import's log, so they come in right next time. "
                + "Nothing else from your computer is sent.", Theme.FontBody, Theme.TextDim);
            Wrap(words);
            // V2 (build 139): the file that was imported, so the developer can import it the same way (a team's robot may
            // be private: it can be left out).
            var withFile = File.Exists(fileName);
            if (withFile) ToolOptions.Switch((RectTransform)ask.Body, "Include the CAD file I imported (" + Path.GetFileName(fileName) + ")", true, v => withFile = v);
            Ui.Text(ask.Body, "Label", "What " + (items.Count == 1 ? "is it" : "are they") + "? (optional)", Theme.FontBody, Theme.Text).Size(-1, 22);
            var note = "";
            var field = Ui.Field(ask.Body, "Note", "", t => note = t);
            field.Size(-1, 34);
            field.onValueChanged.AddListener(t => note = t);
            field.characterLimit = 400;
            if (field.placeholder is TMP_Text placeholder) placeholder.text = "e.g. a VEX 2.75\" omni wheel, or \"the arm came in crooked\"";
            Ui.Button(ask.Footer, "Cancel", "Cancel", ask.Close);
            Ui.Button(ask.Footer, "Send", "Send report", () => {
                ask.Close();
                Interface.Interface.Instance.StartCoroutine(SendReport(items, fileName, extras, note, withFile));
            }, true);
        }

        private static System.Collections.IEnumerator SendReport(List<Item> items, string fileName, CadImporter.Extras extras, string note, bool withFile) {
            byte[] zip;
            try {
                zip = Zip(items, fileName, extras, note, withFile);
            }
            catch (Exception e) {
                CadLog.Error("making the report", e);
                Interface.Interface.Say("Couldn't make the report: " + e.Message, false);
                yield break;
            }
            CadLog.Line("reporting " + items.Count + " parts (" + string.Join(", ", items.Select(i => i.name)) + "), " + zip.Length / 1024 + " KB" + (withFile ? ", with the CAD file" : ", without the CAD file"));
            var title = "CAD import: " + items.Count + (items.Count == 1 ? " part" : " parts") + " came in as custom (" + string.Join(", ", items.Take(4).Select(i => i.name)) + (items.Count > 4 ? "…" : "") + ")";
            if (title.Length > 180) title = title.Substring(0, 180) + "…";
            var content = "**CAD import report** · " + Builds.BuildInfo.Display + " · " + SystemInfo.operatingSystem + " · from " + (extras?.source ?? Path.GetExtension(fileName))
                          + "\n> " + title.Replace("\"", "'") + (string.IsNullOrWhiteSpace(note) ? "" : "\n> Player: " + note.Replace("\n", " ").Replace("\"", "'"));
            var task = Builds.BugReport.Send("bug", content, zip, "cad-parts.zip");
            while (!task.IsCompleted) yield return null;
            var problem = task.IsFaulted ? task.Exception?.GetBaseException().Message : task.Result;
            if (problem == null) {
                CadLog.Line("report sent");
                Interface.Interface.Announce("Sent. Thank you for reporting!");
                yield break;
            }
            CadLog.Warn("report not sent: " + problem);
            // Kept so it can be sent another way (Help > Report a bug).
            try {
                var folder = Path.Combine(Application.persistentDataPath, "Logs", "Reports");
                Directory.CreateDirectory(folder);
                var path = Path.Combine(folder, "CAD parts " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".zip");
                File.WriteAllBytes(path, zip);
                Interface.Interface.Say("Couldn't send the report (" + problem + "). It's saved in Logs/Reports", false);
            }
            catch (Exception e) {
                CadLog.Error("saving the report", e);
                Interface.Interface.Say("Couldn't send the report (" + problem + ")", false);
            }
        }

        public static byte[] Zip(List<Item> items, string fileName, CadImporter.Extras extras, string note, bool withFile) {
            var md = new StringBuilder();
            md.AppendLine("# CAD import: parts that came in as custom parts");
            md.AppendLine();
            md.AppendLine("- Version: " + Builds.BuildInfo.Display);
            md.AppendLine("- Computer: " + SystemInfo.operatingSystem);
            md.AppendLine("- File: " + Path.GetFileName(fileName) + (extras != null && !string.IsNullOrEmpty(extras.source) ? " (from " + extras.source + ")" : ""));
            md.AppendLine("- Up axis: " + (extras?.up.ToString() ?? "?") + ", mates: " + (extras?.mates.Count ?? 0));
            if (!string.IsNullOrWhiteSpace(note)) md.AppendLine("- Player says: " + note.Replace("\n", " "));
            md.AppendLine();
            using var memory = new MemoryStream();
            using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, true)) {
                long budget = Builds.BugReport.MaxFile - 600_000;   // room for the log and pictures
                if (withFile) budget = AddOriginal(archive, fileName, md, budget);   // V2 (build 139): first: it has every part in it
                else md.AppendLine("- Original file: not included (the player switched it off)");
                md.AppendLine();
                var index = 0;
                foreach (var item in items) {
                    index++;
                    var safe = new string(item.name.Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_').ToArray());
                    if (safe.Length > 40) safe = safe.Substring(0, 40);
                    var stem = "parts/" + index.ToString("00") + " " + safe;
                    md.AppendLine("## " + index + ". " + item.name + (item.copies.Count > 1 ? " (×" + item.copies.Count + ")" : ""));
                    md.AppendLine("- Size: " + Units(item.size.x) + " × " + Units(item.size.y) + " × " + Units(item.size.z) + " in, " + item.triangles + " triangles, "
                                  + item.First.bodies.Count + " bod" + (item.First.bodies.Count == 1 ? "y" : "ies"));
                    var shape = item.First.bodies[0].shape;
                    if (shape != null) md.AppendLine("- Volume " + CadLog.F(item.First.bodies.Sum(b => b.shape?.volume ?? 0f)) + " in³, box " + CadLog.F(shape.extents));
                    md.AppendLine("- Names in the file: " + string.Join(", ", item.copies.SelectMany(c => c.bodies).Select(b => b.name).Distinct().Take(6)));
                    var near = item.First.bodies.Select(b => b.near).FirstOrDefault(n => !string.IsNullOrEmpty(n));
                    md.AppendLine("- Closest Protobot parts: " + (string.IsNullOrEmpty(near) ? "none close" : near));
                    md.AppendLine("- Why: " + (item.First.why ?? "?"));
                    var picture = item.picture ?? Picture(item);
                    if (picture != null) Add(archive, stem + ".png", picture.EncodeToPNG());
                    var stl = Stl(item.First.bodies);
                    if (stl.Length <= budget) {
                        Add(archive, stem + ".stl", stl);
                        budget -= stl.Length;
                        md.AppendLine("- Shape: " + stem + ".stl (inches)");
                    }
                    else md.AppendLine("- Shape: left out (too big for the report: " + stl.Length / 1_000_000 + " MB)");
                    md.AppendLine();
                }
                Add(archive, "report.md", Encoding.UTF8.GetBytes(md.ToString()));
                Add(archive, "import.log", Encoding.UTF8.GetBytes(CadLog.Text));
            }
            return memory.ToArray();
        }

        /// <summary>V2 (build 139): the imported file into the report as original/NAME, with the files beside it that it
        /// needs (an OBJ's .mtl, a glTF's .bin and textures); left out (and said so) when it doesn't fit. Returns the budget left.</summary>
        private static long AddOriginal(ZipArchive archive, string path, StringBuilder md, long budget) {
            var files = OriginalFiles(path);
            if (files.Count == 0) {
                md.AppendLine("- Original file: not found (" + Path.GetFileName(path) + ")");
                return budget;
            }
            var raw = files.Sum(f => new FileInfo(f).Length);
            if (raw > 150_000_000) {
                md.AppendLine("- Original file: left out (" + raw / 1_000_000 + " MB: too big for the report)");
                return budget;
            }
            var packed = files.Select(f => (name: Path.GetFileName(f), bytes: File.ReadAllBytes(f))).ToList();
            var zipped = packed.Sum(p => Deflated(p.bytes));
            if (zipped > budget - 1_000_000) {   // leave room for the parts' pictures and shapes
                md.AppendLine("- Original file: left out (" + (zipped / 100_000) / 10f + " MB zipped: too big for the report)");
                CadLog.Line("report: the CAD file is too big to send (" + zipped / 1024 + " KB zipped)");
                return budget;
            }
            foreach (var (name, bytes) in packed) Add(archive, "original/" + name, bytes);
            md.AppendLine("- Original file: " + string.Join(", ", packed.Select(p => "original/" + p.name)) + " (" + raw / 1024 + " KB)");
            return budget - zipped;
        }

        private static List<string> OriginalFiles(string path) {
            var files = new List<string>();
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return files;
            files.Add(path);
            var folder = Path.GetDirectoryName(path) ?? "";
            var names = new List<string>();
            var ext = Path.GetExtension(path).ToLowerInvariant();
            try {
                if (ext == ".obj") {
                    names.Add(Path.GetFileNameWithoutExtension(path) + ".mtl");
                    foreach (var line in File.ReadLines(path).Take(200000))
                        if (line.StartsWith("mtllib ")) names.Add(line.Substring(7).Trim());
                }
                else if (ext == ".gltf") {
                    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(path), "\"uri\"\\s*:\\s*\"([^\"]+)\""))
                        if (!m.Groups[1].Value.StartsWith("data:")) names.Add(Uri.UnescapeDataString(m.Groups[1].Value));
                }
            }
            catch (Exception e) {
                CadLog.Warn("report: reading the file's companions: " + e.Message);
            }
            foreach (var name in names) {
                var other = Path.Combine(folder, Path.GetFileName(name));   // only files beside it
                if (File.Exists(other) && !files.Contains(other)) files.Add(other);
            }
            return files;
        }

        private static long Deflated(byte[] bytes) {
            using var memory = new MemoryStream();
            using (var deflate = new DeflateStream(memory, System.IO.Compression.CompressionLevel.Optimal, true)) deflate.Write(bytes, 0, bytes.Length);
            return memory.Length;
        }

        private static void Add(ZipArchive archive, string name, byte[] bytes) {
            var entry = archive.CreateEntry(name, System.IO.Compression.CompressionLevel.Optimal);
            using var stream = entry.Open();
            stream.Write(bytes, 0, bytes.Length);
        }

        /// <summary>Binary STL of the bodies (inches, the build's frame).</summary>
        private static byte[] Stl(List<CadBody> bodies) {
            var count = bodies.Sum(b => b.triangles.Count / 3);
            using var memory = new MemoryStream(84 + count * 50);
            using var writer = new BinaryWriter(memory);
            writer.Write(new byte[80]);
            writer.Write((uint)count);
            foreach (var b in bodies)
                for (var t = 0; t + 2 < b.triangles.Count; t += 3) {
                    var a = b.vertices[b.triangles[t]];
                    var c1 = b.vertices[b.triangles[t + 1]];
                    var c2 = b.vertices[b.triangles[t + 2]];
                    var n = Vector3.Cross(c1 - a, c2 - a).normalized;
                    foreach (var v in new[] { n, a, c1, c2 }) {
                        writer.Write(v.x);
                        writer.Write(v.y);
                        writer.Write(v.z);
                    }
                    writer.Write((ushort)0);
                }
            writer.Flush();
            return memory.ToArray();
        }
    }
}
