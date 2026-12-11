using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Protobot.Builds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 100, phase D): the Notebook's Build instructions: the build's timeline as pages to follow (Instructions):
    // how many pages, which steps (start and end), the whole robot or the parts chosen in Pictures, moves left out or
    // shown; each page previewed with its new parts outlined and the parts to get out; saved as a picture per page or one
    // PDF (Builds/PdfWriter). The build is shown as it was through stand-in copies (StandIns); the camera's side and
    // flat/perspective come from Pictures, framed on the finished build so every page lines up.
    public partial class NotebookPage {
        private const string InstructionsKey = "instructions";
        private StandIns stands;
        private Dictionary<int, GameObject> liveParts;
        private List<List<Timeline.Entry>> steps;
        private List<Instructions.Page> pages = new();
        private int pageIndex, fromStep = 1, toStep = int.MaxValue;
        private bool showMoves;
        private readonly RobotPicture instrView = new() { outlines = true };
        private RenderTexture instrPreview;
        private RawImage instrImage;
        private int instrRedraw;
        private TextMeshProUGUI exportStatus;
        private bool exporting;

        private static int TargetPages {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Key + "Pages", 30), 1, 400);
            set => PlayerPrefs.SetInt(Key + "Pages", Mathf.Clamp(value, 1, 400));
        }

        private HashSet<int> OnlyParts() {
            if (!chosenOnly || chosen.Count == 0) return null;
            return new HashSet<int>(chosen.Where(p => p != null).Select(p => p.GetComponent<SavedObject>()).Where(s => s != null).Select(Timeline.IdOf));
        }

        private void EnterInstructions() {
            if (stands != null) return;
            liveParts = StandIns.LiveParts();
            steps = StandIns.Steps(liveParts, showMoves);
            stands = new StandIns(liveParts, transform);
            if (toStep > steps.Count) toStep = steps.Count;
            Repaginate();
        }

        private void LeaveInstructions() {
            if (stands == null) return;
            videoCancel = true;   // a video being made stops (NotebookPage.Video)
            stands.Dispose();
            stands = null;
            Motion.Highlights.Clear(InstructionsKey);
            if (instrPreview != null) {
                instrPreview.Release();
                Destroy(instrPreview);
                instrPreview = null;
            }
        }

        private void Repaginate() {
            fromStep = Mathf.Clamp(fromStep, 1, Mathf.Max(1, steps.Count));
            toStep = Mathf.Clamp(toStep, fromStep, Mathf.Max(fromStep, steps.Count));
            var only = OnlyParts();
            pages = Instructions.Pages(steps, fromStep, toStep, only, TargetPages);
            pageIndex = Mathf.Clamp(pageIndex, 0, Mathf.Max(0, pages.Count - 1));
            // Framed on the finished range (every page lines up), from the side set in Pictures.
            if (pages.Count > 0) {
                stands.Pose(Instructions.PosesAt(steps, pages[^1], only));
                var box = stands.ShownBounds();
                instrView.orthographic = view.orthographic;
                if (box != null) instrView.FitBox(box.Value, view.Facing, Aspect);
            }
            ShowPage(pageIndex);
        }

        private void ShowPage(int index) {
            if (stands == null || pages.Count == 0) {
                Motion.Highlights.Clear(InstructionsKey);
                return;
            }
            pageIndex = Mathf.Clamp(index, 0, pages.Count - 1);
            var page = pages[pageIndex];
            stands.Pose(Instructions.PosesAt(steps, page, OnlyParts()));
            Motion.Highlights.Set(InstructionsKey, page.entries.Select(e => stands.roots.TryGetValue(e.uid, out var r) ? r : null).Where(r => r != null).Distinct(), Theme.Accent, true);
            instrRedraw = 2;   // (the outlines go on in Highlights' LateUpdate: a frame later)
        }

        private void LateInstructions() {
            if (exporting || instrRedraw <= 0 || instrImage == null || stands == null) return;
            instrRedraw--;
            instrPreview = instrView.Render(BackgroundColor, 1200, 900, instrPreview);
            instrImage.texture = instrPreview;
        }

        // ------------------------------------------------------------------ the section

        private void InstructionsPage() {
            EnterInstructions();
            if (steps.Count == 0) {
                var none = Ui.Text(stageBody, "None", "Nothing on the timeline yet: place some parts and they show up here as steps.", Theme.FontBody, PageStyle.Faint, null, TextAlignmentOptions.Center);
                none.textWrappingMode = TextWrappingModes.Normal;
                none.rectTransform.Fill();
                return;
            }
            var page = pages.Count > 0 ? pages[pageIndex] : null;

            // V2 (build 178/182, Design/mockups/Notebook.png): page arrows in the stage's toolbar, the page as it prints
            // on the stage: white paper, "Step N", the picture, the parts for the step and a footer
            var back = PageStyle.Soft(stageBar, "Previous", "‹", () => { ShowPage(pageIndex - 1); Show(section); }, 36f);
            back.Size(40f, 36f);
            back.interactable = pageIndex > 0;
            var where = page == null ? "No steps with these parts" : "Page " + page.number + " of " + pages.Count;
            var whereBox = Ui.Image(stageBar, "Where", Theme.PanelRaised, Theme.Radius);
            whereBox.Size(150f, 36f);
            Ui.Text(whereBox.transform, "Text", where, Theme.FontBody, Theme.Text, Theme.SemiBold, TextAlignmentOptions.Center).Fit(0.75f).rectTransform.Fill(6, 0, 6, 0);
            var next = PageStyle.Soft(stageBar, "Next", "›", () => { ShowPage(pageIndex + 1); Show(section); }, 36f);
            next.Size(40f, 36f);
            next.interactable = page != null && pageIndex < pages.Count - 1;
            StageHint("Drag the picture to turn it · the arrows turn the pages");

            var ink = new Color(0.09f, 0.1f, 0.12f);
            var grey = new Color(0.45f, 0.47f, 0.5f);
            var paper = Ui.Image(stageBody, "Paper", Color.white, 6f);
            paper.gameObject.AddComponent<ThemeKeep>();   // white in every theme, as printed
            paper.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, Theme.IsLight ? 0.15f : 0.45f);
            var shape = paper.gameObject.AddComponent<AspectRatioFitter>();
            shape.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            shape.aspectRatio = 11f / 8.5f;
            Ui.Column(paper.rectTransform, 10f, new RectOffset(28, 28, 20, 14));
            var head = Ui.Rect("Head", paper.transform);
            Ui.Row(head, 8f);
            head.Size(-1, 34f);
            var stepWords = page == null ? "" : page.firstStep == page.lastStep ? "Step " + (page.lastStep + 1) : "Steps " + (page.firstStep + 1) + "-" + (page.lastStep + 1);
            Ui.Text(head, "Step", stepWords, 24f, ink, Theme.Bold, TextAlignmentOptions.BottomLeft).Size(-1, 34f, 1f);
            var kind = Ui.Text(head, "Kind", Builds.ModelExport.BuildName() + " · build instructions", 12f, grey, null, TextAlignmentOptions.BottomRight).Fit(0.75f);
            kind.Size(240f, 30f);
            Ui.Image(paper.transform, "Rule", ink).Size(-1, 2f);

            var body = Ui.Rect("Body", paper.transform);
            var bodyRow = Ui.Row(body, 16f);
            bodyRow.childForceExpandHeight = true;
            bodyRow.childForceExpandWidth = false;
            body.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            var frame = Ui.Image(body, "Picture", background == 1 ? new Color(0.96f, 0.96f, 0.97f) : PageStyle.Stage, 8f);
            frame.gameObject.AddComponent<ThemeKeep>();
            frame.Size(-1, -1, 1f);
            instrImage = Ui.Rect("Preview", frame.transform).gameObject.AddComponent<RawImage>();
            var aspect = instrImage.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = Aspect;
            instrRedraw = 2;

            var side = Ui.Rect("Parts", body);
            Ui.Column(side, 6f);
            side.Size(200f, -1f, 0f);
            Ui.Text(side, "Caps", "PARTS FOR THIS STEP", 11f, grey, Theme.SemiBold).Size(-1, 18f);
            if (page != null) {
                var list = Instructions.PartsList(page, liveParts);
                if (list.Count == 0) Ui.Text(side, "None", "No new parts: parts move", 13f, grey).Size(-1, 24f);
                foreach (var p in list.Take(7)) {
                    var item = Ui.Image(side, p.name, new Color(0.95f, 0.95f, 0.96f), 6f);
                    item.gameObject.AddComponent<ThemeKeep>();
                    item.Size(-1, 34f);
                    var name = Ui.Text(item.transform, "Name", p.name, 12.5f, ink).Fit(0.8f);
                    name.overflowMode = TextOverflowModes.Ellipsis;
                    name.rectTransform.Fill(10f, 0f, 40f, 0f);
                    var count = Ui.Text(item.transform, "Count", "×" + p.count, 13f, ink, Theme.Bold, TextAlignmentOptions.Right);
                    count.rectTransform.Fill(0f, 0f, 10f, 0f);
                }
                if (list.Count > 7) Ui.Text(side, "More", "+" + (list.Count - 7) + " more", 12f, grey).Size(-1, 20f);
            }
            Ui.Rect("Space", side).gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var foot = Ui.Rect("Foot", paper.transform);
            Ui.Row(foot, 8f);
            foot.Size(-1, 18f);
            Ui.Text(foot, "Made", "Made with Protobot", 11f, grey).Size(-1, 18f, 1f);
            Ui.Text(foot, "Number", page == null ? "" : page.number.ToString(), 11f, grey, null, TextAlignmentOptions.Right).Size(60f, 18f);

            var options = sideOptions;
            Group(options, "Pages");
            Stepper(options, TargetPages + " pages, from " + steps.Count + " steps", () => { TargetPages -= 5; Repaginate(); Show(section); }, () => { TargetPages += 5; Repaginate(); Show(section); });
            Group(options, "Steps");
            Stepper(options, "Start at step " + fromStep, () => { fromStep--; Repaginate(); Show(section); }, () => { fromStep++; Repaginate(); Show(section); });
            Stepper(options, "End at step " + Mathf.Min(toStep, steps.Count), () => { toStep--; Repaginate(); Show(section); }, () => { toStep++; Repaginate(); Show(section); });
            Group(options, "Show parts moving");
            PageStyle.Pills(options, new[] { "Leave out", "As steps" }, showMoves ? 1 : 0, i => {
                showMoves = i == 1;
                LeaveInstructions();
                fromStep = 1;
                toStep = int.MaxValue;
                Show(section);
            });
            ViewOptions(options);   // V2 (build 171): its own angle and background
            Group(options, "Parts");
            PageStyle.Pills(options, new[] { "Whole robot", chosen.Count > 0 ? "Chosen (" + chosen.Count + ")" : "Chosen parts" }, chosenOnly && chosen.Count > 0 ? 1 : 0, i => {
                if (i == 1 && chosen.Count == 0) {
                    Interface.Say("Choose the parts in Pictures (Parts > Chosen parts), then come back", false);
                    return;
                }
                chosenOnly = i == 1;
                Repaginate();
                Show(section);
            });
            exportStatus = Ui.Text(sideActions, "Status", "", Theme.FontSmall, PageStyle.Dim, null, TextAlignmentOptions.Center);
            exportStatus.Size(-1, 18f);
            Primary("Save PDF", () => StartCoroutine(Export(true)), pages.Count > 0);
            Secondary("Pictures", () => StartCoroutine(Export(false)), pages.Count > 0);
            Secondary("Video…", VideoDialog, pages.Count > 0);
        }

        private static void Stepper(RectTransform parent, string text, Action less, Action more) {
            var row = Ui.Image(parent, text, Theme.Hover, 8f);   // V2 (build 177): theme colors
            Ui.Row(row.rectTransform, 6f, new RectOffset(6, 6, 0, 0));
            row.Size(-1, 38f);
            var minus = Ui.Button(row.transform, "Less", "−", less, false, 6f, Theme.FontTitle);
            ((Image)minus.targetGraphic).color = Theme.PanelRaised;
            minus.Size(32f, 30f);
            Ui.Text(row.transform, "Value", text, Theme.FontSmall, Theme.Text, Theme.Medium, TextAlignmentOptions.Center).Size(-1, 38f, 1f);
            var plus = Ui.Button(row.transform, "More", "+", more, false, 6f, Theme.FontTitle);
            ((Image)plus.targetGraphic).color = Theme.PanelRaised;
            plus.Size(32f, 30f);
        }

        // ------------------------------------------------------------------ saving

        private IEnumerator Export(bool pdf) {
            if (exporting || stands == null || pages.Count == 0) yield break;
            exporting = true;
            videoCancel = false;
            var name = Builds.ModelExport.BuildName();
            var folder = Builds.PictureSaver.Folder;
            Directory.CreateDirectory(folder);
            var pictureFolder = Path.Combine(folder, name + " instructions");
            if (!pdf) Directory.CreateDirectory(pictureFolder);
            var writer = pdf ? new PdfWriter() : null;
            const int width = 1600, height = 1200;
            var white = pdf || background == 1;
            var keep = pageIndex;
            for (var i = 0; i < pages.Count; i++) {
                if (exportStatus != null) exportStatus.text = "Saving page " + (i + 1) + " of " + pages.Count + "…";
                ShowPage(i);
                yield return null;   // the outlines go on in Highlights' LateUpdate
                yield return null;
                var target = instrView.Render(white ? Color.white : BackgroundColor, width, height);
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                RenderTexture.active = previous;
                target.Release();
                Destroy(target);
                var page = pages[i];
                if (pdf) PdfPage(writer, page, texture.EncodeToJPG(88), width, height, name);
                else File.WriteAllBytes(Path.Combine(pictureFolder, "page " + (i + 1).ToString("000", CultureInfo.InvariantCulture) + ".png"), texture.EncodeToPNG());
                Destroy(texture);
            }
            string saved;
            if (pdf) {
                saved = Path.Combine(folder, name + " instructions.pdf");
                try {
                    writer.Save(saved);
                }
                catch (Exception e) {
                    Interface.Say("Couldn't save the PDF: " + e.Message, false);
                    saved = null;
                }
            }
            else saved = pictureFolder;
            exporting = false;
            ShowPage(keep);
            if (exportStatus != null) exportStatus.text = saved != null ? "Saved in Pictures\\Protobot" : "";
            if (saved != null) {
                Audio.Sounds.Play(Audio.Sounds.Tick);
                Interface.Announce("Saved " + pages.Count + " pages of instructions in Pictures\\Protobot: " + Path.GetFileName(saved));
            }
        }

        // A page: "Step N" and the build's name at the top, the picture on the left, the parts to get out on the right.
        private void PdfPage(PdfWriter writer, Instructions.Page page, byte[] jpeg, int width, int height, string build) {
            writer.NewPage();
            const float margin = 36f;
            writer.Text("Step " + page.number, margin, PdfWriter.Height - 62f, 30f, true);
            writer.Text(build + " - page " + page.number + " of " + pages.Count, margin, PdfWriter.Height - 82f, 11f, false, 0.4f);
            var pictureW = 540f;
            var pictureH = pictureW * height / width;
            writer.Picture(jpeg, width, height, margin, PdfWriter.Height - 100f - pictureH, pictureW, pictureH);
            var x = margin + pictureW + 24f;
            var y = PdfWriter.Height - 62f;
            writer.Box(x - 10f, 60f, PdfWriter.Width - margin - x + 10f, y - 40f, 0.95f);
            writer.Text("Parts for this step", x, y - 20f, 13f, true);
            y -= 44f;
            var list = Instructions.PartsList(page, liveParts);
            if (list.Count == 0) writer.Text("No new parts (parts move)", x, y, 10.5f, false, 0.3f);
            foreach (var (count, partName) in list.Take(26)) {
                var text = count + " x " + partName;
                if (text.Length > 34) text = text.Substring(0, 33) + "...";
                writer.Text(text, x, y, 10.5f);
                y -= 15f;
            }
            if (list.Count > 26) writer.Text("+" + (list.Count - 26) + " more", x, y, 10.5f, false, 0.4f);
            writer.Text("Made with Protobot", margin, 30f, 8.5f, false, 0.55f);
        }
    }
}
