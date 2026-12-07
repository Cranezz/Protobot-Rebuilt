using System.Linq;
using Protobot.Builds;
using Protobot.Online;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 104, phase E slice 1): File > Build together…: share the open build (a code to give out) or join one by
    // its code; while building together a small bar under the top bar shows the code and who's here (a dot in their color,
    // what they have selected), and opens this window again (Copy code, Stop sharing / Leave).
    // Build 105: the owner sets each person's role (Editor / Viewer), undoes their changes, removes or bans them, and
    // chooses what new people join as and how many parts editors delete at once without asking.
    public class BuildTogetherUi : MonoBehaviour {
        private static BuildTogetherUi bar;
        private static Dialog dialog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() => BuildTogether.Changed += Refresh;

        private static void Refresh() {
            if (!BuildTogether.Active) {
                if (bar != null) Destroy(bar.gameObject);
                bar = null;
            }
            else {
                if (bar == null) {
                    var root = Ui.Rect("Build Together Bar", Interface.Root);
                    root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
                    root.pivot = new Vector2(0.5f, 1f);
                    root.anchoredPosition = new Vector2(0f, -Layout.TopBarBottom - 8f);
                    bar = root.gameObject.AddComponent<BuildTogetherUi>();
                }
                bar.Rebuild();
            }
            if (dialog != null) Fill();
        }

        private void Rebuild() {
            foreach (Transform child in transform) Destroy(child.gameObject);
            var bt = BuildTogether.Current;
            var panel = Ui.Panel(transform, "Panel", Theme.Panel, 10f);
            var rect = panel.rectTransform;
            panel.transform.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;   // the fill (it was laid out as a 66 px square)
            var height = panel.gameObject.AddComponent<LayoutElement>();   // (the rounded image reports its sprite's 66 px)
            height.preferredHeight = 38f;
            height.layoutPriority = 1;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Ui.Row(rect, 12f, new RectOffset(14, 8, 6, 6));
            var title = bt.Loading ? "Joining the shared build…" : "Building together";   // V2: the code only in the window, hidden until shown
            Ui.Text(rect, "Title", title, Theme.FontSmall, Theme.Text, Theme.Medium).Size(-1, 26f);
            foreach (var p in bt.people.OrderBy(p => p.seat)) {
                var person = Ui.Rect("Person", rect);
                Ui.Row(person, 5f);
                person.Size(-1, 26f);
                var dot = Ui.Image(person, "Dot", p.Color, 5f);
                dot.Size(10f, 10f);
                var name = p.name + (p.seat == bt.Seat ? " (you)" : "") + (p.seat == 0 ? " · host" : p.Role == BuildTogether.Role.Viewer ? " · viewer" : "");
                var part = p.seat != bt.Seat && p.selected != 0 ? Timeline.Find(p.selected) : null;
                if (part != null) name += " · " + PartLabels.Short(part);
                Ui.Text(person, "Name", name, Theme.FontSmall, Theme.TextDim).Size(-1, 26f);
            }
            Ui.Button(rect, "More", "…", Open, false, 6f, Theme.FontBody).Size(34f, 26f);
        }

        // Under the top bar in the middle, or below the tool's options bar when they'd overlap (the Saw's is wide).
        private readonly Vector3[] corners = new Vector3[4];
        private void LateUpdate() {
            var root = (RectTransform)transform;
            var y = -Layout.TopBarBottom - 8f;
            var options = ToolOptions.Panel;
            if (options != null && transform.childCount > 0) {
                var canvas = GetComponentInParent<Canvas>();
                var scale = canvas != null ? canvas.scaleFactor : 1f;
                options.GetWorldCorners(corners);
                float optionsRight = corners[2].x, optionsBottom = corners[0].y;
                var own = (RectTransform)transform.GetChild(transform.childCount - 1);
                var halfWidth = own.rect.width * scale / 2f;
                if (Screen.width / 2f - halfWidth < optionsRight + 8f * scale)
                    y = -(Screen.height - optionsBottom) / scale - 8f;
            }
            if (!Mathf.Approximately(root.anchoredPosition.y, y)) root.anchoredPosition = new Vector2(0f, y);
        }

        /// <summary>The Build together window.</summary>
        public static void Open() {
            if (dialog != null) return;
            dialog = Dialog.Open("Build together", new Vector2(600f, 620f));
            dialog.OnClose = () => dialog = null;
            Fill();
        }

        private static bool codeShown;

        private static void Fill() {
            if (dialog == null) return;
            foreach (Transform child in dialog.Body) Destroy(child.gameObject);
            foreach (Transform child in dialog.Footer) Destroy(child.gameObject);
            Ui.Column(dialog.Body, 8f);
            var bt = BuildTogether.Current;
            TextMeshProUGUI Words(string text, float height, Color color) {
                var t = Ui.Text(dialog.Body, "Text", text, Theme.FontBody, color);
                t.textWrappingMode = TextWrappingModes.Normal;
                t.Size(-1, height);
                return t;
            }
            if (bt == null) {
                Ui.Text(dialog.Body, "Share", "Share this build", Theme.FontTitle, Theme.Text, Theme.Medium).Size(-1, 26f);
                Words("You get a code to give your teammates. Anyone with it joins and builds with you: everyone sees every change as it's made. The build stays yours (they get a copy).", 66f, Theme.TextDim);
                // V2: a warning before sharing (keep a backup, only trusted people).
                var warn = Ui.Image(dialog.Body, "Warning", new Color(0.98f, 0.73f, 0.23f, 0.12f), 8f);
                warn.rectTransform.Size(-1, 64f);
                // (V2 build 130: no GetChild(0) here: a plain Ui.Image has no child, and the exception stopped the
                // window halfway: an empty yellow box, no Start sharing, no Join)
                var warnText = Ui.Text(warn.transform, "Text", "Keep a backup: save a copy of your build before sharing (a version is saved for you too). Only give the code to people you trust: anyone with it can change your robot.", Theme.FontSmall, Theme.Warning);
                warnText.textWrappingMode = TextWrappingModes.Normal;
                warnText.rectTransform.Fill(12, 8, 12, 8);
                var share = Ui.Button(dialog.Body, "Start sharing", "Start sharing", async () => {
                    // a backup to go back to (V2 build 163: a failure here doesn't stop sharing)
                    try { if ((SceneBuild.ToBuildData().parts?.Length ?? 0) > 0) Versions.Save("Before sharing"); }
                    catch (System.Exception e) { Debug.LogException(e); }
                    var problem = await BuildTogether.Share();
                    if (problem != null) Interface.Say(problem, false);
                    Fill();
                }, true, 6f);
                share.Size(180f, 34f);
                Ui.Rect("Gap", dialog.Body).Size(-1, 10f);
                Ui.Text(dialog.Body, "Join", "Join a shared build", Theme.FontTitle, Theme.Text, Theme.Medium).Size(-1, 26f);
                Words("Joining opens the shared build here in place of yours: save yours first.", 26f, Theme.TextDim);
                var row = Ui.Rect("Row", dialog.Body);
                Ui.Row(row, 8f);
                row.Size(-1, 34f);
                var field = Ui.Field(row, "Code", "", null);
                field.Size(-1, 34f, 1f);
                field.characterLimit = 12;
                Ui.Button(row, "Join", "Join", () => Join(field.text), false, 6f).Size(100f, 34f);
            }
            else {
                if (bt.Loading) Words("Getting the build from the host…", 26f, Theme.TextDim);
                else {
                    Ui.Text(dialog.Body, "Code label", BuildTogether.IsHost ? "Give your teammates this code" : "The shared build's code", Theme.FontSmall, Theme.TextDim).Size(-1, 20f);
                    var code = Ui.Rect("Code", dialog.Body);
                    Ui.Row(code, 10f);
                    code.Size(-1, 44f);
                    // V2: hidden until shown (screen sharing, streams); Copy works either way.
                    var value = Ui.Text(code, "Value", codeShown ? BuildTogether.Code : "• • • • • •", 30f, Theme.Text, Theme.Medium);
                    value.Size(-1, 44f);
                    Ui.Button(code, "Show", codeShown ? "Hide" : "Show", () => { codeShown = !codeShown; Fill(); }, false, 6f).Size(90f, 34f);
                    Ui.Button(code, "Copy", "Copy code", () => GUIUtility.systemCopyBuffer = BuildTogether.Code, false, 6f).Size(120f, 34f);
                }
                Ui.Text(dialog.Body, "People", "Here now", Theme.FontSmall, Theme.TextDim).Size(-1, 20f);
                foreach (var p in bt.people.OrderBy(p => p.seat)) {
                    var row = Ui.Rect("Person", dialog.Body);
                    Ui.Row(row, 8f);
                    row.Size(-1, 32f);
                    Ui.Image(row, "Dot", p.Color, 6f).Size(12f, 12f);
                    Ui.Text(row, "Name", p.name + (p.seat == bt.Seat ? " (you)" : ""), Theme.FontBody, Theme.Text).Size(-1, 32f, 1f);
                    if (BuildTogether.IsHost && p.seat != 0) {
                        var person = p;
                        Popup.Choice(row, new[] { "Editor", "Viewer" }, p.Role == BuildTogether.Role.Viewer ? 1 : 0,
                            i => BuildTogether.SetRole(person.seat, i == 1 ? BuildTogether.Role.Viewer : BuildTogether.Role.Editor), 110f);
                        var more = Ui.Button(row, "More", "…", null, false, 6f, Theme.FontBody);
                        more.Size(34f, 32f);
                        more.onClick.AddListener(() => PersonMenu((RectTransform)more.transform, person));
                    }
                    else Ui.Text(row, "Role", BuildTogether.RoleNames[p.role], Theme.FontSmall, Theme.TextDim, null, TextAlignmentOptions.MidlineRight).Size(110f, 32f);
                }
                if (BuildTogether.IsHost) {
                    Ui.Rect("Gap", dialog.Body).Size(-1, 4f);
                    var joinRow = Dialog.Row(dialog.Body, "New people join as", 34f, 230f);
                    Popup.Choice(joinRow, new[] { "Editors", "Viewers" }, BuildTogether.JoinAs == BuildTogether.Role.Viewer ? 1 : 0,
                        i => BuildTogether.JoinAs = i == 1 ? BuildTogether.Role.Viewer : BuildTogether.Role.Editor, 150f);
                }
                Words(BuildTogether.IsHost
                    ? "Everyone's changes come into your build. Stopping ends it for everyone; they keep a copy."
                    : BuildTogether.MyRole == BuildTogether.Role.Viewer
                        ? "You're a viewer: you can look round and select parts, not change them. The owner can make you an editor."
                        : "You're an editor: your changes go to everyone. Leaving keeps the build here as an unsaved copy.", 48f, Theme.TextDim);
                Ui.Button(dialog.Footer, "Leave", BuildTogether.IsHost ? "Stop sharing" : "Leave", async () => {
                    await BuildTogether.Leave(null);
                    Fill();
                }, false, 6f).Size(-1, 34f);
            }
            Ui.Button(dialog.Footer, "Close", "Close", dialog.Close, bt != null, 6f).Size(-1, 34f);
        }

        // The owner's menu for one person.
        private static void PersonMenu(RectTransform anchor, BuildTogether.Person person) {
            var changed = BuildTogether.ChangedCount(person.seat);
            var labels = new[] {
                changed > 0 ? "Undo their changes (" + changed + (changed == 1 ? " part)" : " parts)") : "Undo their changes (none yet)",
                "Remove from the build",
                "Ban from the build",
            };
            Popup.Open(anchor, labels, -1, i => {
                if (i == 0 && changed > 0)
                    Confirm("Undo " + person.name + "'s changes?",
                        changed + (changed == 1 ? " part goes" : " parts go") + " back to how they were before " + person.name + " changed them, even if someone changed them since. A version is saved first, so you can go back to now from the Timeline tab.",
                        "Undo their changes", () => BuildTogether.RollBack(person.seat));
                else if (i == 1) BuildTogether.RemovePerson(person.seat, false);
                else if (i == 2)
                    Confirm("Ban " + person.name + "?", person.name + " leaves the build and can't join it again while you're sharing it. Their copy stays with them.",
                        "Ban", () => BuildTogether.RemovePerson(person.seat, true));
            });
        }

        private static void Confirm(string title, string text, string yes, System.Action action) {
            var ask = Dialog.Open(title, new Vector2(460f, 220f));
            Ui.Column(ask.Body, 8f);
            var t = Ui.Text(ask.Body, "Text", text, Theme.FontBody, Theme.TextDim);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.Size(-1, 80f);
            Ui.Button(ask.Footer, "Cancel", "Cancel", ask.Close, false, 6f).Size(-1, 34f);
            Ui.Button(ask.Footer, "Yes", yes, () => {
                ask.Close();
                action();
            }, true, 6f).Size(-1, 34f);
        }

        private static async void Join(string code) {
            if (string.IsNullOrWhiteSpace(code)) return;
            var builds = FindAnyObjectByType<BuildsManager>();
            if (builds != null && builds.HasUnsavedChanges()) {
                var ask = Dialog.Open("Your build isn't saved", new Vector2(460f, 200f));
                Ui.Column(ask.Body, 8f);
                var t = Ui.Text(ask.Body, "Text", "Joining opens the shared build in place of this one, and its unsaved changes are lost.", Theme.FontBody, Theme.TextDim);
                t.textWrappingMode = TextWrappingModes.Normal;
                t.Size(-1, 60f);
                Ui.Button(ask.Footer, "Cancel", "Cancel", ask.Close, false, 6f).Size(-1, 34f);
                Ui.Button(ask.Footer, "Join", "Join anyway", async () => {
                    ask.Close();
                    await DoJoin(code);
                }, true, 6f).Size(-1, 34f);
                return;
            }
            await DoJoin(code);
        }

        private static async System.Threading.Tasks.Task DoJoin(string code) {
            var problem = await BuildTogether.Join(code);
            if (problem != null) Interface.Say(problem, false);
            Fill();
        }
    }
}
