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
            Ui.Column(content, 0f, new RectOffset(0, 6, 0, 12));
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
            litUid = 0;
        }

        private void Update() => Refresh(false);

        public void Refresh(bool force) {
            if (!force && shownTimeline == Timeline.Version && shownVersions == Versions.Changes && shownLimit == limit) return;
            shownTimeline = Timeline.Version;
            shownVersions = Versions.Changes;
            shownLimit = limit;
            foreach (Transform child in content) Destroy(child.gameObject);
            History();
        }

        // ------------------------------------------------------------------ V2 (polish): the history as one line

        private static readonly Color Line = new(1f, 1f, 1f, 0.12f);
        private static readonly Color VersionColor = new(0.62f, 0.5f, 0.98f, 1f);
        private const float Gutter = 28f;

        // A moment: the entries of one undo step (or one time, from the file).
        private class Moment {
            public long time;
            public readonly List<Timeline.Entry> entries = new();
        }

        private void History() {
            // Header: Play the build, Save a version.
            var head = Ui.Rect("Head", content);
            Ui.Row(head, 6f, new RectOffset(0, 0, 0, 8));
            head.Size(-1, 42f);
            var play = Ui.Button(head, "Play", "Play the build", HistoryView.Open, true, 7f, Theme.FontSmall);
            play.Size(-1, 32f, 1f);
            var save = Ui.Button(head, "Save Version", "Save a version", SaveDialog, false, 7f, Theme.FontSmall);
            save.Size(-1, 32f, 1f);

            var shown = Timeline.Entries.Where(e => e.step < 0 || e.step <= StateSystems.StateSystem.curIndex).ToList();
            var moments = new List<Moment>();
            foreach (var entry in shown.Where(e => e.time > 0)) {
                var last = moments.Count > 0 ? moments[^1] : null;
                var first = last?.entries[0];
                var together = first != null && (entry.step >= 0 ? first.step == entry.step : first.step < 0 && first.time == entry.time);
                if (!together) moments.Add(last = new Moment { time = entry.time });
                last.entries.Add(entry);
            }
            var undated = shown.Count(e => e.time == 0);
            if (moments.Count == 0 && Versions.All.Count == 0) {
                var none = Ui.Text(content, "None", "Your build's history shows here as you build: every part placed, moved, changed or removed.", 13f, Theme.TextFaint);
                none.textWrappingMode = TextWrappingModes.Normal;
                none.Size(-1, 40f);
            }
            // Newest first, versions on the line at their time, a label where the day changes.
            var items = moments.Select(m => (m.time, (object)m)).Concat(Versions.All.Select(v => (v.time, (object)v)))
                .OrderByDescending(i => i.time).ToList();
            string lastDay = null;
            var count = 0;
            foreach (var (time, item) in items) {
                if (count++ >= limit) break;
                var day = Day(time);
                if (day != lastDay) {
                    lastDay = day;
                    DayRow(day);
                }
                if (item is Moment moment) MomentRow(moment);
                else VersionNode((Versions.Version)item);
            }
            if (items.Count > limit) {
                var more = Ui.Button(content, "More", "Show older (" + (items.Count - limit) + ")", () => limit += 120, false, 6f, Theme.FontSmall);
                more.Size(-1, 30f);
            }
            if (undated > 0) {
                DayRow("Before");
                var row = Node("Before", Removed, false);
                var text = Ui.Text(row, "Text", undated + (undated == 1 ? " part" : " parts") + " from before the history was kept", 12.5f, Theme.TextDim);
                text.textWrappingMode = TextWrappingModes.Normal;
                text.Size(-1, -1, 1f);
            }
        }

        // A row with the line down its left side and a dot on it.
        private RectTransform Node(string name, Color dot, bool diamond, float height = 46f) {
            var row = Ui.Rect(name, content);
            row.Size(-1, height);
            LineIn(row);
            var mark = Ui.Image(row, "Dot", dot, diamond ? 2f : 6f);
            mark.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            mark.rectTransform.sizeDelta = diamond ? new Vector2(11f, 11f) : new Vector2(12f, 12f);
            mark.rectTransform.anchoredPosition = new Vector2(Gutter / 2f, 0f);
            if (diamond) mark.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            Ui.Row(row, 8f, new RectOffset((int)Gutter + 4, 4, 4, 4), TextAnchor.MiddleLeft);
            return row;
        }

        private static void LineIn(RectTransform row) {
            var line = Ui.Rect("Line", row);
            line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            line.anchorMin = new Vector2(0f, 0f);
            line.anchorMax = new Vector2(0f, 1f);
            line.pivot = new Vector2(0.5f, 0.5f);
            line.sizeDelta = new Vector2(2f, 0f);
            line.anchoredPosition = new Vector2(Gutter / 2f, 0f);
            var image = line.gameObject.AddComponent<Image>();
            image.color = Line;
            image.raycastTarget = false;
        }

        private void DayRow(string day) {
            var row = Ui.Rect("Day " + day, content);
            row.Size(-1, 30f);
            LineIn(row);
            Ui.Row(row, 0f, new RectOffset((int)Gutter + 4, 0, 6, 2), TextAnchor.LowerLeft);
            Ui.Text(row, "Day", day.ToUpperInvariant(), 11.5f, Theme.TextFaint, Theme.Medium).Size(-1, 20f);
        }

        private void MomentRow(Moment moment) {
            var main = moment.entries.GroupBy(e => e.kind).OrderByDescending(g => g.Count()).First().Key;
            var uids = moment.entries.Select(e => e.uid).ToList();
            var lit = litUid != 0 && uids.Contains(litUid);
            var row = Node("Moment", Of(main).color, false);
            var hover = Ui.Image(row, "Hover", lit ? new Color(Moved.r, Moved.g, Moved.b, 0.16f) : new Color(1f, 1f, 1f, 0f), 7f);
            hover.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            hover.rectTransform.Fill(Gutter - 2f, 2, 0, 2);
            hover.transform.SetAsFirstSibling();
            var words = Ui.Rect("Words", row);
            Ui.Column(words, 0f);
            words.Size(-1, -1, 1f);
            var top = Ui.Text(words, "What", Summary(moment), Theme.FontSmall, Theme.Text);
            top.textWrappingMode = TextWrappingModes.NoWrap;
            top.overflowMode = TextOverflowModes.Ellipsis;
            top.Size(-1, 20f);
            var by = moment.entries.Select(e => e.by).FirstOrDefault(b => !string.IsNullOrEmpty(b));
            Ui.Text(words, "When", Clock(moment.time) + (by != null ? " · " + by : ""), 12f, Theme.TextFaint).Size(-1, 16f);
            var button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hover;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            if (!lit) hover.gameObject.AddComponent<HoverTint>().target = hover;
            button.onClick.AddListener(() => {
                // Its parts lit in the build, and the build shown as it was then (the playback, at this point).
                var parts = uids.Select(Timeline.Find).Where(p => p != null).ToArray();
                litUid = uids[0];
                if (parts.Length > 0) Motion.Highlights.Set(HighlightKey, parts, Moved, true);
                HistoryView.OpenAt(moment.time);
                Refresh(true);
            });
        }

        private void VersionNode(Versions.Version version) {
            var open = comparing == version && comparison != null;
            var row = Node("Version " + version.name, VersionColor, true, open ? 64f : 46f);
            var words = Ui.Rect("Words", row);
            Ui.Column(words, 0f);
            words.Size(-1, -1, 1f);
            var name = Ui.Text(words, "Name", version.name, Theme.FontSmall, VersionColor, Theme.Medium);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.Size(-1, 20f);
            Ui.Text(words, "When", "Version · " + Clock(version.time) + " · " + version.parts + " parts", 12f, Theme.TextFaint).Size(-1, 16f);
            if (open) {
                var text = Ui.Text(words, "Compare", comparison, 12f, new Color(0.55f, 0.75f, 1f, 1f));
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.Size(-1, 18f);
            }
            Small(row, "Compare", comparing == version ? "Hide" : "Compare", () => {
                if (comparing == version) comparing = null;
                else {
                    comparing = version;
                    var (added, removed, moved, changed) = Versions.Compare(version);
                    comparison = added + removed + moved + changed == 0 ? "No changes since"
                        : "Since: " + string.Join(", ", new[] { (added, "added"), (removed, "removed"), (moved, "moved"), (changed, "changed") }.Where(c => c.Item1 > 0).Select(c => c.Item1 + " " + c.Item2));
                }
                Refresh(true);
            });
            Small(row, "Go back", "Go back", () => GoBackDialog(version));
            Small(row, "Remove", "\u00D7", () => {
                if (comparing == version) comparing = null;
                Versions.Remove(version);
            });
        }

        private static (string word, Color color) Of(Timeline.Kind kind) => kind switch {
            Timeline.Kind.Place => ("Placed", Placed),
            Timeline.Kind.Move => ("Moved", Moved),
            Timeline.Kind.Edit => ("Changed", Changed),
            _ => ("Removed", Removed),
        };

        // "Placed C-Channel, Screw ×4 · Moved Gear"
        private static string Summary(Moment moment) {
            var pieces = new List<string>();
            foreach (var group in moment.entries.GroupBy(e => e.kind)) {
                var names = group.Select(e => {
                    var part = Timeline.Find(e.uid);
                    return part != null ? PartLabels.Short(part) : Name(e.partId);
                }).GroupBy(n => n).OrderByDescending(g => g.Count()).Select(g => g.Count() > 1 ? g.Key + " \u00D7" + g.Count() : g.Key).ToList();
                var list = string.Join(", ", names.Take(3)) + (names.Count > 3 ? " +" + (names.Count - 3) : "");
                var (word, color) = Of(group.Key);
                pieces.Add("<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + word + "</color> " + list);
            }
            return string.Join("  ·  ", pieces);
        }

        private static void SaveDialog() {
            // V2 (build 179, Design/mockups/Dialogs.png): a Name label, the field outlined in the accent, the hint under it
            var dialog = Dialog.Open("Save a version", new Vector2(480f, 236f));
            Ui.Column(dialog.Body, 6f);
            Ui.Text(dialog.Body, "Label", "Name", Theme.FontSmall, Theme.Text, Theme.SemiBold).Size(-1, 20f);
            var field = Ui.Field(dialog.Body, "Name", "Version " + (Versions.All.Count + 1), null);
            field.Size(-1, 40f);
            var edge = field.gameObject.AddComponent<Outline>();
            edge.effectColor = Theme.Accent;
            edge.effectDistance = new Vector2(1.5f, -1.5f);
            field.Select();
            field.ActivateInputField();
            var hint = Ui.Text(dialog.Body, "Hint", "Go back to it any time from the History tab", Theme.FontSmall, Theme.TextFaint);
            hint.textWrappingMode = TextWrappingModes.Normal;
            hint.Size(-1, 20f);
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

        // ------------------------------------------------------------------ pieces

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
