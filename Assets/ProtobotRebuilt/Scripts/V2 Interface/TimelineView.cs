using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Builds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 99): the parts panel's Timeline tab: the build's versions (save one, compare it with now, go back to it)
    // and its timeline, newest first: each part placed, moved, changed (cut, drilled, recolored...) or removed, with the
    // time; clicking a row lights up that part. Parts from before the timeline was kept are one line at the end.
    public class TimelineView : MonoBehaviour {
        private const string HighlightKey = "timeline";
        private static readonly Color Placed = new(0.3f, 0.76f, 0.54f, 1f);
        private static readonly Color Moved = new(0.35f, 0.62f, 0.98f, 1f);
        private static readonly Color Changed = new(0.95f, 0.64f, 0.23f, 1f);
        private static readonly Color Removed = new(0.62f, 0.65f, 0.7f, 1f);

        private RectTransform content;
        private int shownTimeline = -1, shownVersions = -1, shownLimit;
        private int limit = 80;
        private int litUid;
        private Versions.Version comparing;
        private string comparison;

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
            Ui.Column(content, 5f, new RectOffset(0, 6, 0, 12));
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollArea.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 34f;
        }

        private void OnDisable() {
            Motion.Highlights.Clear(HighlightKey);
            litUid = 0;
        }

        private void Update() => Refresh(false);

        public void Refresh(bool force) {
            if (!force && shownTimeline == Timeline.Version && shownVersions == Versions.Changes && shownLimit == limit) return;
            shownTimeline = Timeline.Version;
            shownVersions = Versions.Changes;
            shownLimit = limit;
            foreach (Transform child in content) Destroy(child.gameObject);
            VersionsSection();
            Ui.Rect("Gap", content).Size(-1, 8f);
            TimelineSection();
        }

        // ------------------------------------------------------------------ versions

        private void VersionsSection() {
            var head = Ui.Rect("Versions Head", content);
            Ui.Row(head, 8f);
            head.Size(-1, 30f);
            Ui.Text(head, "Title", "Versions", Theme.FontTitle, Theme.Text, Theme.Medium).Size(-1, 30f, 1f);
            var save = Ui.Button(head, "Save Version", "Save a version", SaveDialog, true, 6f, Theme.FontSmall);
            save.Size(-1, 28f);
            Ui.Tip(save, "Save a version", null, "Keeps the build as it is now under a name (\"before the new lift\"), inside the build file. Compare it later, or go back to it.");
            if (Versions.All.Count == 0) {
                var none = Ui.Text(content, "None", "None yet. Save one before a big change, so you can compare or go back.", 13f, Theme.TextFaint);
                none.textWrappingMode = TextWrappingModes.Normal;
                none.Size(-1, 34f);
                return;
            }
            foreach (var version in Versions.All.Reverse()) VersionRow(version);
        }

        private void VersionRow(Versions.Version version) {
            var row = Row("Version " + version.name, Theme.PanelRaised);
            var column = Ui.Rect("Words", row);
            Ui.Column(column, 2f);
            column.Size(-1, -1, 1f);
            Ui.Text(column, "Name", version.name, Theme.FontSmall, Theme.Text, Theme.Medium).Size(-1, 20f);
            Ui.Text(column, "When", When(version.time) + " · " + version.parts + " parts", 12.5f, Theme.TextDim).Size(-1, 18f);
            if (comparing == version && comparison != null) {
                var text = Ui.Text(column, "Compare", comparison, 12.5f, new Color(0.55f, 0.75f, 1f, 1f));
                text.textWrappingMode = TextWrappingModes.Normal;
            }
            var compare = Small(row, "Compare", comparing == version ? "Hide" : "Compare", () => {
                if (comparing == version) comparing = null;
                else {
                    comparing = version;
                    var (added, removed, moved, changed) = Versions.Compare(version);
                    comparison = added + removed + moved + changed == 0 ? "No changes since"
                        : "Since then: " + string.Join(", ", new[] { (added, "added"), (removed, "removed"), (moved, "moved"), (changed, "changed") }.Where(c => c.Item1 > 0).Select(c => c.Item1 + " " + c.Item2));
                }
                Refresh(true);
            });
            Ui.Tip(compare, "Compare", null, "What's been added, removed, moved and changed since this version.");
            var back = Small(row, "Go back", "Go back", () => GoBackDialog(version));
            Ui.Tip(back, "Go back to this version", null, "Makes the build this version. The build as it is now is kept as a version first.");
            var remove = Small(row, "Remove", "×", () => {
                if (comparing == version) comparing = null;
                Versions.Remove(version);
            });
            Ui.Tip(remove, "Remove this version", null, null);
        }

        private static void SaveDialog() {
            var dialog = Dialog.Open("Save a version", new Vector2(460f, 200f));
            Ui.Column(dialog.Body, 8f);
            var hint = Ui.Text(dialog.Body, "Hint", "A name you'll know it by later, like \"before the new lift\".", Theme.FontSmall, Theme.TextDim);
            hint.textWrappingMode = TextWrappingModes.Normal;
            hint.Size(-1, 22f);
            var field = Ui.Field(dialog.Body, "Name", "Version " + (Versions.All.Count + 1), null);
            field.Size(-1, 36f);
            field.Select();
            field.ActivateInputField();
            var cancel = Ui.Button(dialog.Footer, "Cancel", "Cancel", dialog.Close, false, 6f);
            cancel.Size(-1, 34f);
            var save = Ui.Button(dialog.Footer, "Save", "Save version", () => {
                Versions.Save(field.text);
                dialog.Close();
            }, true, 6f);
            save.Size(-1, 34f);
        }

        private static void GoBackDialog(Versions.Version version) {
            var dialog = Dialog.Open("Go back to \"" + version.name + "\"?", new Vector2(480f, 200f));
            Ui.Column(dialog.Body, 8f);
            var text = Ui.Text(dialog.Body, "Text", "The build becomes this version (" + When(version.time) + "). The build as it is now is kept as a version first, so you can come back to it.", Theme.FontBody, Theme.TextDim);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.Size(-1, 70f);
            var cancel = Ui.Button(dialog.Footer, "Cancel", "Cancel", dialog.Close, false, 6f);
            cancel.Size(-1, 34f);
            var go = Ui.Button(dialog.Footer, "Go back", "Go back", () => {
                dialog.Close();
                Versions.GoBack(version);
            }, true, 6f);
            go.Size(-1, 34f);
        }

        // ------------------------------------------------------------------ the timeline

        private void TimelineSection() {
            var shown = Timeline.Entries.Where(e => e.step < 0 || e.step <= StateSystems.StateSystem.curIndex).ToList();
            var dated = shown.Where(e => e.time > 0).ToList();
            var undated = shown.Count(e => e.time == 0);
            Ui.Text(content, "Timeline Title", "Timeline", Theme.FontTitle, Theme.Text, Theme.Medium).Size(-1, 28f);
            // V2 (build 99): the history played back in the build view (a timeline along the bottom).
            var play = Ui.Button(content, "Play", "Play the build", HistoryView.Open, true, 7f, Theme.FontBody);
            play.Size(-1, 38f);
            Ui.Tip(play, "Play the build", null, "Watch the robot being built, part by part, with a timeline along the bottom: play, step, or drag to any point. It only looks: the build isn't changed.");
            var today = dated.Count(e => DateTimeOffset.FromUnixTimeSeconds(e.time).LocalDateTime.Date == DateTime.Today);
            var summary = Ui.Text(content, "Summary", dated.Count == 0 ? "Changes show here as you build." : dated.Count + (dated.Count == 1 ? " change" : " changes") + (today > 0 ? ", " + today + " today" : ""), 13f, Theme.TextFaint);
            summary.Size(-1, 20f);
            string lastDay = null;
            foreach (var entry in Enumerable.Reverse(dated).Take(limit)) {
                var day = Day(entry.time);
                if (day != lastDay) {
                    lastDay = day;
                    Ui.Text(content, "Day " + day, day, 12.5f, Theme.TextDim, Theme.Medium).Size(-1, 22f);
                }
                EntryRow(entry);
            }
            if (dated.Count > limit) {
                var more = Ui.Button(content, "More", "Show older (" + (dated.Count - limit) + ")", () => limit += 120, false, 6f, Theme.FontSmall);
                more.Size(-1, 30f);
            }
            if (undated > 0) {
                var row = Row("Before", Theme.PanelRaised);
                var text = Ui.Text(row, "Text", undated + (undated == 1 ? " part" : " parts") + " placed before the timeline was kept (in the order they're in the file)", 12.5f, Theme.TextDim);
                text.textWrappingMode = TextWrappingModes.Normal;
                text.Size(-1, -1, 1f);
            }
        }

        private void EntryRow(Timeline.Entry entry) {
            var lit = litUid == entry.uid;
            var row = Row(entry.kind + " " + entry.uid, lit ? new Color(Moved.r, Moved.g, Moved.b, 0.2f) : Theme.PanelRaised);
            var (word, color) = entry.kind switch {
                Timeline.Kind.Place => ("Placed", Placed),
                Timeline.Kind.Move => ("Moved", Moved),
                Timeline.Kind.Edit => ("Changed", Changed),
                _ => ("Removed", Removed),
            };
            var pill = Ui.Image(row, "Kind", color, 9f);
            Ui.Row(pill.rectTransform, 0f, new RectOffset(6, 6, 0, 0), TextAnchor.MiddleCenter);
            pill.Size(62f, 20f);
            Ui.Text(pill.transform, "Word", word, 11.5f, new Color(0.07f, 0.08f, 0.09f, 1f), Theme.Bold, TextAlignmentOptions.Center).Size(-1, 20f);
            var part = Timeline.Find(entry.uid);
            var name = part != null ? PartLabels.Short(part) : Name(entry.partId);
            if (!string.IsNullOrEmpty(entry.by)) name += "<color=#8A93A3> · " + entry.by + "</color>";   // V2 (build 105): building together
            Ui.Text(row, "Name", name, Theme.FontSmall, Theme.Text).Size(-1, 22f, 1f);
            Ui.Text(row, "Time", Clock(entry.time), 12.5f, Theme.TextFaint, null, TextAlignmentOptions.MidlineRight).Size(64f, 22f);
            if (part == null) return;
            var button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            button.onClick.AddListener(() => {
                litUid = lit ? 0 : entry.uid;
                var target = Timeline.Find(litUid);
                if (target != null) Motion.Highlights.Set(HighlightKey, new[] { target }, Moved, true);
                else Motion.Highlights.Clear(HighlightKey);
                Refresh(true);
            });
        }

        // ------------------------------------------------------------------ pieces

        // A row: a plain rect with its layout and a rounded fill left out of it (a rounded Image reports 66 px as its height).
        private RectTransform Row(string name, Color color) {
            var row = Ui.Rect(name, content);
            var fill = Ui.Image(row, "Fill", color, 7f, true);
            fill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            fill.rectTransform.Fill();
            Ui.Row(row, 8f, new RectOffset(8, 8, 6, 6), TextAnchor.MiddleLeft);
            return row;
        }

        private static Button Small(RectTransform row, string name, string label, Action click) {
            var button = Ui.Button(row, name, label, click, false, 6f, 12.5f);
            ((Image)button.targetGraphic).color = new Color(1f, 1f, 1f, 0.08f);
            button.Size(-1, 26f);
            return button;
        }

        private static string Name(string partId) {
            if (string.IsNullOrEmpty(partId)) return "Part";
            var custom = Custom.CustomParts.Find(partId);
            if (custom != null) return custom.name;
            var type = PartsManager.GetPartType(partId);
            return type != null ? type.name : partId.Split('-')[0];
        }

        private static DateTime Local(long time) => DateTimeOffset.FromUnixTimeSeconds(time).LocalDateTime;

        private static string Clock(long time) => Local(time).ToString("h:mm tt", CultureInfo.InvariantCulture);

        private static string Day(long time) {
            var d = Local(time).Date;
            return d == DateTime.Today ? "Today" : d == DateTime.Today.AddDays(-1) ? "Yesterday" : d.ToString("ddd, MMM d", CultureInfo.InvariantCulture);
        }

        private static string When(long time) => Day(time) + ", " + Clock(time);
    }
}
