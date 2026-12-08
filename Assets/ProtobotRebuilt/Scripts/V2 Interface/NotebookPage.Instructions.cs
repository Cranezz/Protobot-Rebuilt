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

        private void InstructionsPage(RectTransform content) {
            EnterInstructions();
            PageStyle.Heading(content, "Build instructions", "Your build's timeline as steps to follow, a page each, with the new parts outlined. Its angle and background are its own.");
            if (steps.Count == 0) {
                Ui.Text(content, "None", "Nothing on the timeline yet: place some parts and they show up here as steps.", Theme.FontBody, PageStyle.Faint).Size(-1, 40f);
                return;
            }
            var middle = Ui.Rect("Middle", content);
            var row = Ui.Row(middle, 24f);
            row.childForceExpandHeight = true;
            middle.Size(-1, 380f);
            middle.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;

            var left = Ui.Rect("Left", middle);
            Ui.Column(left, 6f);
            left.Size(-1, -1, 1f);
            var frame = Ui.Image(left, "Picture", background == 1 ? Color.white : PageStyle.Stage, 12f);
            frame.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            instrImage = Ui.Rect("Preview", frame.transform).gameObject.AddComponent<RawImage>();
            var aspect = instrImage.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = Aspect;
            instrRedraw = 2;
            var turn = Ui.Rect("Pages", left);
            Ui.Row(turn, 8f);
            turn.Size(-1, 36f);
            PageStyle.Soft(turn, "Previous", "Previous", () => { ShowPage(pageIndex - 1); Show(section); }, 36f);
            var page = pages.Count > 0 ? pages[pageIndex] : null;
            var where = page == null ? "No steps with these parts" : "Page " + page.number + " of " + pages.Count
                + " · step" + (page.firstStep == page.lastStep ? " " + (page.lastStep + 1) : "s " + (page.firstStep + 1) + "-" + (page.lastStep + 1));
            Ui.Text(turn, "Where", where, Theme.FontBody, Color.white, null, TextAlignmentOptions.Center).Size(-1, 36f, 1f);
            PageStyle.Soft(turn, "Next", "Next", () => { ShowPage(pageIndex + 1); Show(section); }, 36f);

            var options = Ui.Rect("Options", middle);
            Ui.Column(options, 6f);
            options.Size(380f, -1f, 0f);
            PageStyle.Label(options, "Pages (about)");
            Stepper(options, TargetPages + " pages, from " + steps.Count + " steps", () => { TargetPages -= 5; Repaginate(); Show(section); }, () => { TargetPages += 5; Repaginate(); Show(section); });
            PageStyle.Label(options, "Steps");
            Stepper(options, "Start at step " + fromStep, () => { fromStep--; Repaginate(); Show(section); }, () => { fromStep++; Repaginate(); Show(section); });
            Stepper(options, "End at step " + Mathf.Min(toStep, steps.Count), () => { toStep--; Repaginate(); Show(section); }, () => { toStep++; Repaginate(); Show(section); });
            PageStyle.Label(options, "Moves");
            PageStyle.Pills(options, new[] { "Leave out", "As steps" }, showMoves ? 1 : 0, i => {
                showMoves = i == 1;
                LeaveInstructions();
                fromStep = 1;
                toStep = int.MaxValue;
                Show(section);
            });
            ViewOptions(options);   // V2 (build 171): its own angle and background
            PageStyle.Label(options, "Parts");
            PageStyle.Pills(options, new[] { "Whole robot", chosen.Count > 0 ? "Chosen (" + chosen.Count + ")" : "Chosen parts" }, chosenOnly && chosen.Count > 0 ? 1 : 0, i => {
                if (i == 1 && chosen.Count == 0) {
                    Interface.Say("Choose the parts in Pictures (Parts > Chosen parts), then come back", false);
                    return;
                }
                chosenOnly = i == 1;
                Repaginate();
                Show(section);
            });
            if (page != null) {
                PageStyle.Label(options, "This page's parts");
                var list = Instructions.PartsList(page, liveParts);
                var text = list.Count == 0 ? "No new parts: parts move" : string.Join("\n", list.Take(5).Select(p => p.count + " × " + p.name)) + (list.Count > 5 ? "\n+" + (list.Count - 5) + " more" : "");   // V2 (build 171): 5 lines (the angle rows took the room)
                var box = Ui.Image(options, "List", Online.OnlineWindow.GlassRow, 8f);
                Ui.Column(box.rectTransform, 2f, new RectOffset(12, 12, 8, 8));
                var words = Ui.Text(box.transform, "Text", text, 13f, Color.white);
                words.textWrappingMode = TextWrappingModes.Normal;
                box.gameObject.AddComponent<LayoutElement>().minHeight = 0f;
            }

            var bottom = Ui.Rect("Bottom", content);
            Ui.Row(bottom, 10f);
            bottom.Size(-1, 48f);
            exportStatus = Ui.Text(bottom, "Status", "", Theme.FontSmall, PageStyle.Dim);
            exportStatus.Size(-1, 48f, 1f);
            var pictures = PageStyle.Soft(bottom, "Save Pictures", "Save pictures", () => StartCoroutine(Export(false)), 48f);
            pictures.interactable = pages.Count > 0;
            var videoButton = PageStyle.Soft(bottom, "Save Video", "Save video…", VideoDialog, 48f);
            videoButton.interactable = pages.Count > 0;
            var pdf = Ui.Button(bottom, "Save PDF", "Save PDF", () => StartCoroutine(Export(true)), true, 10f, Theme.FontTitle);
            pdf.Size(180f, 48f);
            pdf.interactable = pages.Count > 0;
        }

        private static void Stepper(RectTransform parent, string text, Action less, Action more) {
            var row = Ui.Image(parent, text, Online.OnlineWindow.GlassRow, 8f);
            Ui.Row(row.rectTransform, 6f, new RectOffset(6, 6, 0, 0));
            row.Size(-1, 38f);
            var minus = Ui.Button(row.transform, "Less", "−", less, false, 6f, Theme.FontTitle);
            ((Image)minus.targetGraphic).color = new Color(1f, 1f, 1f, 0.08f);
            minus.Size(32f, 30f);
            Ui.Text(row.transform, "Value", text, Theme.FontSmall, Color.white, null, TextAlignmentOptions.Center).Size(-1, 38f, 1f);
            var plus = Ui.Button(row.transform, "More", "+", more, false, 6f, Theme.FontTitle);
            ((Image)plus.targetGraphic).color = new Color(1f, 1f, 1f, 0.08f);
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
