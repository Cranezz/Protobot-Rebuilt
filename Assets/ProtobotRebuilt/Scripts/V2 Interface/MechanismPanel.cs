using System.Linq;
using Protobot.Motion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 106, phase F rough version): Robot > Mechanism check…, or right-click a motor > Mechanism check: a card per
    // motor-driven mechanism (Motion/MechanismCheck): its kind, a colored verdict with the answer in a sentence, then the
    // numbers (hover one for how it's worked out). Clicking a card's title outlines what it moves. The motor right-clicked
    // comes first.
    public static class MechanismPanel {
        private const string HighlightKey = "mechanism";
        private static Dialog dialog;
        private static readonly Color GoodColor = new(0.35f, 0.82f, 0.45f), TightColor = new(1f, 0.75f, 0.25f), FailColor = new(1f, 0.38f, 0.35f);

        public static void Open() => Open(null);

        public static void Open(MotorDrive first) {
            if (dialog != null) dialog.Close();
            var results = MechanismCheck.All();
            if (first != null) results = results.OrderBy(r => r.motors.Contains(first) ? 0 : 1).ToList();
            dialog = Dialog.Open("Mechanism check", new Vector2(720f, 640f));
            dialog.OnClose = () => {
                Highlights.Clear(HighlightKey);
                dialog = null;
            };
            var body = dialog.Body;
            Ui.Column(body, 8f);
            var intro = Ui.Text(body, "Intro", "What each motor-driven part of the robot can do, worked out from the build: weights, gearing and the motors. Hover a number to see how.",
                Theme.FontSmall, Theme.TextDim);
            intro.textWrappingMode = TextWrappingModes.Normal;
            intro.Size(-1, 40f);
            var frame = Ui.Image(body, "List", Theme.Field, 8f);
            frame.Size(-1, -1).GetComponent<LayoutElement>().flexibleHeight = 1f;
            var viewport = frame.rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Ui.Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            Ui.Column(content, 14f, new RectOffset(16, 16, 14, 16));
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.CatchScroll();   // V2 (build 183): the wheel reaches it
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            if (results.Count == 0) {
                var none = Ui.Text(content, "None", "No motors in the build yet.", Theme.FontBody, Theme.TextDim);
                none.Size(-1, 30f);
            }
            foreach (var result in results) Card(content, result);
            Ui.Button(dialog.Footer, "Close", "Close", dialog.Close, true, 6f).Size(110f, 34f);
        }

        private static void Card(RectTransform parent, MechanismCheck.Result result) {
            // a plain rect with its layout; the rounded fill left out of it (a rounded Image reports 66 px)
            var card = Ui.Rect("Card " + result.title, parent);
            var fill = Ui.Image(card, "Fill", Theme.Panel, 8f, true);
            fill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            fill.rectTransform.Fill();
            Ui.Column(card, 6f, new RectOffset(14, 14, 10, 12));
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var head = Ui.Rect("Head", card);
            Ui.Row(head, 10f);
            head.Size(-1, 28f);
            var color = result.verdict switch {
                MechanismCheck.Verdict.Good => GoodColor,
                MechanismCheck.Verdict.Tight => TightColor,
                MechanismCheck.Verdict.Fails => FailColor,
                _ => Theme.TextFaint,
            };
            Ui.Image(head, "Dot", color, 6f).Size(12f, 12f);
            var title = Ui.Text(head, "Title", result.title, Theme.FontBody + 1f, Theme.Text, Theme.Medium);
            title.Size(-1, 28f, 1f);
            var kind = result.kind switch {
                MechanismCheck.Kind.Drivetrain => "Drivetrain",
                MechanismCheck.Kind.Arm => "Arm",
                MechanismCheck.Kind.Lift => "Lift",
                _ => "Spins freely",
            };
            Ui.Text(head, "Kind", kind, Theme.FontSmall, Theme.TextDim, null, TextAlignmentOptions.MidlineRight).Size(110f, 28f);
            var button = head.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            var lit = false;
            button.onClick.AddListener(() => {
                lit = !lit;
                if (lit && result.parts.Count > 0) Highlights.Set(HighlightKey, result.parts, color, true);
                else Highlights.Clear(HighlightKey);
            });
            Ui.Tip(button, result.title, null, "Click to outline what it moves.");

            if (!string.IsNullOrEmpty(result.summary)) {
                var summary = Ui.Text(card, "Summary", result.summary, Theme.FontBody, result.verdict == MechanismCheck.Verdict.Good ? Theme.Text : color);
                summary.textWrappingMode = TextWrappingModes.Normal;
                summary.Size(-1, -1);
            }
            foreach (var line in result.lines) {
                var row = Ui.Rect("Line", card);
                Ui.Row(row, 10f);
                row.Size(-1, 24f);
                Ui.Text(row, "Label", line.label, Theme.FontSmall, Theme.TextDim).Size(170f, 24f);
                var value = Ui.Text(row, "Value", line.value, Theme.FontSmall, Theme.Text);
                value.Size(-1, 24f, 1f);
                if (!string.IsNullOrEmpty(line.tip)) {
                    var tipTarget = row.gameObject.AddComponent<Image>();
                    tipTarget.color = new Color(0f, 0f, 0f, 0f);
                    Ui.Tip(tipTarget, line.label, null, line.tip);
                }
            }
        }
    }
}
