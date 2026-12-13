using System.Collections.Generic;
using System.Linq;
using Protobot.Builds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 94): the parts panel's Inspect tab: the robot rules (Builds/Inspection) as an inspection sheet, problems
    // first, then what passes, then what to check by hand. Clicking a problem lights up its parts (click again, or
    // another row, to let go). It follows the build as it changes.
    public class InspectView : MonoBehaviour {
        private const string HighlightKey = "inspect";
        private static readonly Color Pass = new(0.3f, 0.76f, 0.54f, 1f);
        private static readonly Color Fix = new(0.95f, 0.64f, 0.23f, 1f);
        private static readonly Color Hand = new(0.55f, 0.58f, 0.63f, 1f);

        private RectTransform content;
        private List<Inspection.Row> shown;
        private Inspection.Row lit;

        private void Awake() {
            var scrollArea = (RectTransform)transform;
            var viewport = Ui.Rect("Viewport", scrollArea).Fill();
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            content = Ui.Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            Ui.Column(content, 6f, new RectOffset(0, 6, 0, 12));
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollArea.gameObject.AddComponent<ScrollRect>();
            scroll.CatchScroll();   // V2 (build 183): the wheel reaches it
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 34f;
        }

        private void OnDisable() {
            Motion.Highlights.Clear(HighlightKey);
            lit = null;
        }

        private void Update() => Refresh(false);

        public void Refresh(bool force) {
            var rows = Inspection.Rows;
            if (!force && ReferenceEquals(rows, shown)) return;
            shown = rows;
            if (lit != null) {   // the same rule again, with its parts now
                var again = rows.FirstOrDefault(r => r.rule == lit.rule && r.name == lit.name);
                lit = again != null && again.state == Inspection.State.Problem ? again : null;
                if (lit != null) Motion.Highlights.Set(HighlightKey, lit.parts, Fix, true);
                else Motion.Highlights.Clear(HighlightKey);
            }
            foreach (Transform child in content) Destroy(child.gameObject);

            // V2 (build 168, GitHub #19): a free build checks nothing
            if (!Builds.RuleSet.Checks) {
                var free = Ui.Text(content, "Free", "Free build", Theme.FontTitle, Theme.Text, Theme.Medium);
                free.Size(-1, 26f);
                var why = Ui.Text(content, "Why", "No rules are checked and nothing is warned about. Switch to V5RC to check the robot as an inspector would (also in Settings > Preferences > Rules).", Theme.FontSmall, Theme.TextFaint);
                why.textWrappingMode = TextWrappingModes.Normal;
                why.Size(-1, 54f);
                var check = Ui.Button(content, "Check V5RC", "Check V5RC rules", () => { Builds.RuleSet.Current = Builds.RuleSet.Kind.V5RC; Refresh(true); }, true, 6f, Theme.FontSmall);
                check.Size(-1, 32f);
                return;
            }
            var problems = rows.Count(r => r.state == Inspection.State.Problem);
            var summary = Ui.Text(content, "Summary", problems == 0 ? "Nothing to fix" : problems + (problems == 1 ? " thing" : " things") + " to fix",
                Theme.FontTitle, problems == 0 ? Pass : Fix, Theme.Medium);
            summary.Size(-1, 26f);
            var game = Ui.Text(content, "Game", Inspection.Game + " · robot rules"   /* V2 (build 181): fits on one line */, Theme.FontSmall, Theme.TextFaint);
            game.textWrappingMode = TextWrappingModes.Normal;
            game.Size(-1, 20f);
            Ui.Rect("Gap", content).Size(-1, 4f);

            foreach (var row in rows.Where(r => r.state == Inspection.State.Problem)) Row(row);
            foreach (var row in rows.Where(r => r.state == Inspection.State.Pass)) Row(row);
            var hand = rows.Where(r => r.state == Inspection.State.Hand).ToList();
            if (hand.Count > 0) {
                Ui.Rect("Gap", content).Size(-1, 6f);
                Ui.Text(content, "By hand", "Check by hand", Theme.FontSmall, Theme.TextDim, Theme.Medium).Size(-1, 22f);
                foreach (var row in hand) Row(row);
            }
        }

        private void Row(Inspection.Row row) {
            var problem = row.state == Inspection.State.Problem;
            var on = lit != null && lit.rule == row.rule && lit.name == row.name;
            // The row is a plain rect with its layout; the rounded fill is a child left out of it (a rounded Image
            // reports its sprite's 66 px as its height: rows were taller than their text).
            var background = Ui.Rect(row.rule + " " + row.name, content);
            var fill = Ui.Image(background, "Fill", on ? new Color(Fix.r, Fix.g, Fix.b, 0.22f) : problem ? new Color(Fix.r, Fix.g, Fix.b, 0.1f) : Theme.PanelRaised, 8f, true);
            fill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            fill.rectTransform.Fill();
            Ui.Row(background, 10f, new RectOffset(10, 10, 8, 8), TextAnchor.UpperLeft);
            var color = row.state == Inspection.State.Pass ? Pass : problem ? Fix : Hand;
            var pill = Ui.Image(background, "State", color, 9f);
            Ui.Row(pill.rectTransform, 0f, new RectOffset(8, 8, 0, 0), TextAnchor.MiddleCenter);
            pill.Size(52f, 20f);
            var word = Ui.Text(pill.transform, "Word", row.state == Inspection.State.Pass ? "Pass" : problem ? "Fix" : "Check", 11.5f,
                new Color(0.07f, 0.08f, 0.09f, 1f), Theme.Bold, TextAlignmentOptions.Center);
            word.Size(-1, 20f);

            var words = Ui.Rect("Words", background);
            Ui.Column(words, 2f);
            words.Size(-1, -1, 1f);
            var title = Ui.Text(words, "Name", row.name + (string.IsNullOrEmpty(row.rule) ? "" : "  <color=#7F8896>" + row.rule + "</color>"), Theme.FontSmall, Theme.Text, Theme.Medium);
            title.Size(-1, 20f);
            var text = Ui.Text(words, "Text", row.text, 13f, problem ? new Color(0.97f, 0.78f, 0.5f, 1f) : Theme.TextDim);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;

            if (problem && row.parts.Count > 0) {
                var button = background.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                var nav = button.navigation;
                nav.mode = Navigation.Mode.None;
                button.navigation = nav;
                button.onClick.AddListener(() => {
                    lit = on ? null : row;
                    if (lit != null) Motion.Highlights.Set(HighlightKey, lit.parts, Fix, true);
                    else Motion.Highlights.Clear(HighlightKey);
                    Refresh(true);
                });
                Ui.Tip(button, on ? "Let go of the parts" : "Show the parts", null, null);
            }
        }
    }
}
