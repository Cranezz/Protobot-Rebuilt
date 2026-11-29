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
            var title = bt.Loading ? "Joining the shared build…" : "Building together" + (string.IsNullOrEmpty(BuildTogether.Code) ? "" : " · " + BuildTogether.Code);
            Ui.Text(rect, "Title", title, Theme.FontSmall, Theme.Text, Theme.Medium).Size(-1, 26f);
            foreach (var p in bt.people.OrderBy(p => p.seat)) {
                var person = Ui.Rect("Person", rect);
                Ui.Row(person, 5f);
                person.Size(-1, 26f);
                var dot = Ui.Image(person, "Dot", p.Color, 5f);
                dot.Size(10f, 10f);
                var name = p.name + (p.seat == bt.Seat ? " (you)" : "") + (p.seat == 0 ? " · host" : "");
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
            dialog = Dialog.Open("Build together", new Vector2(560f, 440f));
            dialog.OnClose = () => dialog = null;
            Fill();
        }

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
                var share = Ui.Button(dialog.Body, "Start sharing", "Start sharing", async () => {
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
                    Ui.Text(code, "Value", BuildTogether.Code, 30f, Theme.Text, Theme.Medium).Size(-1, 44f);
                    Ui.Button(code, "Copy", "Copy code", () => GUIUtility.systemCopyBuffer = BuildTogether.Code, false, 6f).Size(120f, 34f);
                }
                Ui.Text(dialog.Body, "People", "Here now", Theme.FontSmall, Theme.TextDim).Size(-1, 20f);
                foreach (var p in bt.people.OrderBy(p => p.seat)) {
                    var row = Ui.Rect("Person", dialog.Body);
                    Ui.Row(row, 8f);
                    row.Size(-1, 26f);
                    Ui.Image(row, "Dot", p.Color, 6f).Size(12f, 12f);
                    Ui.Text(row, "Name", p.name + (p.seat == bt.Seat ? " (you)" : "") + (p.seat == 0 ? " · host" : ""), Theme.FontBody, Theme.Text).Size(-1, 26f);
                }
                Words(BuildTogether.IsHost
                    ? "Everyone's changes come into your build. Stopping ends it for everyone; they keep a copy."
                    : "Your changes go to everyone. Leaving keeps the build here as an unsaved copy.", 48f, Theme.TextDim);
                Ui.Button(dialog.Footer, "Leave", BuildTogether.IsHost ? "Stop sharing" : "Leave", async () => {
                    await BuildTogether.Leave(null);
                    Fill();
                }, false, 6f).Size(-1, 34f);
            }
            Ui.Button(dialog.Footer, "Close", "Close", dialog.Close, bt != null, 6f).Size(-1, 34f);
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
