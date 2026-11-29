using System.Collections.Generic;
using System.Linq;
using Protobot.Builds;
using UnityEngine;

namespace Protobot.Interface {
    // V2 (build 100, phase D): the build's timeline as step-by-step instructions (the Notebook's Build instructions).
    // From the timeline's steps (StandIns.Steps: a part with its screws and nuts is one step), only those in the chosen
    // range (from, to: step numbers) and, when parts are chosen, only their entries; then neighbouring steps are merged,
    // the two smallest together each time, until there are at most `target` pages, as BrickLink Studio's instruction maker
    // fits steps to pages. Each page shows the build up to its last step with its own parts outlined.
    public static class Instructions {
        public class Page {
            public int number;
            public readonly List<Timeline.Entry> entries = new();
            public int lastStep;      // index into the steps (the build is shown up to here)
            public int firstStep;     // index of its first step
        }

        public static List<Page> Pages(List<List<Timeline.Entry>> steps, int from, int to, HashSet<int> only, int target) {
            var pages = new List<Page>();
            from = Mathf.Clamp(from, 1, Mathf.Max(1, steps.Count));
            to = Mathf.Clamp(to, from, Mathf.Max(from, steps.Count));
            for (var i = from - 1; i < to && i < steps.Count; i++) {
                var entries = steps[i].Where(e => only == null || only.Count == 0 || only.Contains(e.uid)).ToList();
                if (entries.Count == 0) continue;
                var page = new Page { lastStep = i, firstStep = i };
                page.entries.AddRange(entries);
                pages.Add(page);
            }
            target = Mathf.Max(1, target);
            while (pages.Count > target) {
                var best = 0;
                var smallest = float.MaxValue;
                for (var i = 0; i + 1 < pages.Count; i++) {
                    var size = Weight(pages[i]) + Weight(pages[i + 1]);
                    if (size < smallest) {
                        smallest = size;
                        best = i;
                    }
                }
                pages[best].entries.AddRange(pages[best + 1].entries);
                pages[best].lastStep = pages[best + 1].lastStep;
                pages.RemoveAt(best + 1);
            }
            for (var i = 0; i < pages.Count; i++) pages[i].number = i + 1;
            return pages;
        }

        // How much work a page is: a part 1, a screw, nut or spacer a quarter (a channel and its 8 screws and nuts isn't
        // nine times a gear: counting entries left single gears to be merged ten to a page).
        private static float Weight(Page page) => page.entries.Sum(e => AssemblyOrder.IsFastenerId(e.partId) ? 0.25f : 1f);

        /// <summary>Where each part stands at the end of <paramref name="page"/>: every step up to it (parts placed before
        /// the range are already built), only the chosen parts when some are.</summary>
        public static Dictionary<int, (Vector3 position, Quaternion rotation)> PosesAt(List<List<Timeline.Entry>> steps, Page page, HashSet<int> only) {
            var poses = StandIns.PosesAfter(steps, page.lastStep + 1);
            if (only != null && only.Count > 0)
                foreach (var uid in poses.Keys.ToList())
                    if (!only.Contains(uid)) poses.Remove(uid);
            return poses;
        }

        /// <summary>A page's parts to get out: placed parts counted by their full name ("2 x C-Channel 1x2x1, 25 holes").</summary>
        public static List<(int count, string name)> PartsList(Page page, Dictionary<int, GameObject> parts) =>
            page.entries.Where(e => e.kind == Timeline.Kind.Place)
                .Select(e => parts.TryGetValue(e.uid, out var part) && part != null ? FullName(part) : e.partId)
                .GroupBy(n => n).Select(g => (g.Count(), g.Key)).OrderByDescending(p => p.Item1).ToList();

        public static string FullName(GameObject part) {
            if (part.TryGetComponent(out Parts_List.PartName name) && !string.IsNullOrEmpty(name.name)) return name.name;
            return PartLabels.Short(part);
        }
    }
}
