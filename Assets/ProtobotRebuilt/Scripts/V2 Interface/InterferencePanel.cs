using System.Linq;
using Protobot.Builds;
using Protobot.Motion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 128): Robot > Check for collisions…: the parts placed through each other (Builds/Interference), deepest
    // first. Clicking a row outlines the two parts in red and turns the view to them.
    public static class InterferencePanel {
        private const string HighlightKey = "interference";
        private static Dialog dialog;

        public static void Open() {
            if (dialog != null) dialog.Close();
            // V2 (build 195): the same part twice in one place comes first (and isn't listed again as an overlap)
            var doubles = Interference.Doubles();
            var twice = doubles.SelectMany(d => new[] { (d.a, d.b), (d.b, d.a) }).ToHashSet();
            var hits = doubles.Concat(Interference.Check().Where(h => !twice.Contains((h.a, h.b)))).ToList();
            dialog = Dialog.Open("Check for collisions", new Vector2(620f, 560f));
            dialog.OnClose = () => {
                Highlights.Clear(HighlightKey);
                dialog = null;
            };
            var body = dialog.Body;
            Ui.Column(body, 8f);
            var intro = Ui.Text(body, "Intro", hits.Count == 0
                    ? "No parts are placed through each other. (Screws in holes, shafts in what they turn in, gears in mesh and parts that only touch don't count.)"
                    : hits.Count + (hits.Count == 1 ? " pair of parts overlaps" : " pairs of parts overlap") + " or sit in the same place: a real robot can't be built that way. Click one to see it.",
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
            Ui.Column(content, 6f, new RectOffset(12, 12, 10, 12));
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.CatchScroll();   // V2 (build 183): the wheel reaches it
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            var shown = 0;
            foreach (var hit in hits) {
                if (++shown > 100) break;
                var h = hit;
                var label = h.copies > 1 ? PartLabels.Short(h.a) + ": " + h.copies + " of them in the same place"
                    : PartLabels.Short(h.a) + " and " + PartLabels.Short(h.b) + ": " + Dynamics.Inches(h.depth) + " into each other";
                var row = Ui.Button(content, "Hit", label, () => Show(h), false, 6f, Theme.FontSmall);
                row.Size(-1, 30f);
            }
            if (hits.Count > 0) Show(hits[0]);
            Ui.Button(dialog.Footer, "Again", "Check again", Open, false, 6f).Size(130f, 34f);
            Ui.Button(dialog.Footer, "Close", "Close", dialog.Close, true, 6f).Size(110f, 34f);
        }

        private static void Show(Interference.Hit hit) {
            if (hit.a == null || hit.b == null) return;
            Highlights.Set(HighlightKey, new[] { hit.a, hit.b }, new Color(1f, 0.3f, 0.3f), true);
            PivotCamera.Main?.MoveFocusPosition(hit.where);
        }
    }
}
