using System;
using System.Collections.Generic;
using System.Linq;
using Protobot.Game;
using Protobot.InputEvents;
using Protobot.StateSystems;
using Protobot.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 206, #34): View > Stacks on goals (or right-click a placed Goal): a small panel to put a number of scored pins
    // and cups on each Goal of the build's field, or on Goals placed as parts, with how high the top is above the floor: how
    // far a lift has to reach, where a blocker goes. The Goals are named on the field while it's open.
    public class GoalStacks : MonoBehaviour {
        private static GoalStacks instance;
        private static bool open;
        private RectTransform root;
        private string shown;
        private int hovered = -1;
        private float recheck;
        private List<Entry> entries = new();

        // One Goal of the field, or one placed as a part.
        private class Entry {
            public string name;
            public int count;
            public Vector3 top;      // where its label goes: the middle of the stack's top
            public float height;     // above the floor
            public Action<int> set;
        }

        public static bool IsOpen => open;

        /// <summary>Something to stack on: a field with Goals shown, or a Goal placed as a part.</summary>
        public static bool Available => BuildField.StackField != null || PlacedGoals(Placed()).Any();

        public static void Toggle() => open = !open;
        public static void Open() => open = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode) return;
            open = false;
            var go = new GameObject("Goal Stacks") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GoalStacks>();
        }

        private static SavedObject[] Placed() => FindObjectsByType<SavedObject>(FindObjectsSortMode.None);

        private static IEnumerable<GameObject> PlacedGoals(IEnumerable<SavedObject> parts) =>
            parts.Where(s => StackPlaceDisplacement.Base(s.id) && !s.gameObject.IsDeleted()).Select(s => s.gameObject);

        private static List<Entry> Entries() {
            var list = new List<Entry>();
            var field = BuildField.StackField;
            if (field != null)
                foreach (var goal in field.goals.OrderByDescending(g => g.Midfield).ThenByDescending(g => g.alliance).ThenBy(field.GoalName)) {
                    var g = goal;
                    var n = field.StackCount(g);
                    var top = GameField.StackTop(g.top, n);
                    list.Add(new Entry { name = field.GoalName(g), count = n, height = top, top = field.ToWorld(g.position, top), set = count => BuildField.SetStack(g, count) });
                }
            var parts = Placed();   // (one search of the scene for all of them)
            var placed = PlacedGoals(parts).OrderBy(PlacedName).ThenBy(g => g.transform.position.x).ThenBy(g => g.transform.position.z).ToList();
            for (var i = 0; i < placed.Count; i++) {
                var goal = placed[i];
                var stack = StackPlaceDisplacement.StackOn(goal, parts);
                var b = (stack.Count > 0 ? stack[^1] : goal).GetComponent<Renderer>().bounds;
                list.Add(new Entry {
                    name = PlacedName(goal) + (placed.Count(g => PlacedName(g) == PlacedName(goal)) > 1 ? " " + placed.Take(i + 1).Count(g => PlacedName(g) == PlacedName(goal)) : ""), count = stack.Count, height = b.max.y,
                    top = new Vector3(b.center.x, b.max.y, b.center.z), set = count => SetPlaced(goal, count),
                });
            }
            return list;
        }

        private static string PlacedName(GameObject goal) {
            var id = goal.GetComponent<SavedObject>().id;
            return "Placed " + (id.Contains("Red") ? "red" : id.Contains("Blue") ? "blue" : id.Contains("Tall") || id.StartsWith("OVTG") ? "tall" : "short") + " goal";
        }

        // Real parts on a placed Goal, in the games' order, as deep as VEX's field model has them (placed by hand they stop
        // where the models touch, up to 1.7" higher); one undo step.
        private static void SetPlaced(GameObject goal, int count) {
            count = Mathf.Clamp(count, 0, GameField.StackMax);
            var stack = StackPlaceDisplacement.StackOn(goal);
            var before = new List<IElement>();
            var after = new List<IElement>();
            static ObjectElement Element(GameObject obj, bool exists) => new(obj) { existing = exists };
            for (var i = stack.Count - 1; i >= count; i--) {
                before.Add(Element(stack[i], true));
                new ObjectElement(stack[i]).ApplyExistence(false);
                after.Add(Element(stack[i], false));
            }
            var id = goal.GetComponent<SavedObject>().id;
            for (var i = stack.Count; i < count; i++) {
                var under = i == 0 ? null : StackPlaceDisplacement.StackOn(goal)[^1].GetComponent<SavedObject>().id;
                var cup = under != null && under.StartsWith("OVPN");
                var blue = id.Contains("Blue") || !id.Contains("Red") && i / 2 % 2 == 1;
                var piece = PartsManager.GeneratePart(cup ? "OVCP" : blue ? "OVPN-Blue Yellow" : "OVPN-Red Yellow", goal.transform.position, Quaternion.identity);
                if (piece == null) break;
                // (the alliance's color and a cup's clear half up, as on the field: the red pin's model runs the other way)
                var turn = !cup && !blue ? Quaternion.identity : Quaternion.Euler(180f, 0f, 0f);
                if (!StackPlaceDisplacement.For(piece.GetComponent<MeshFilter>().sharedMesh, turn, goal, goal.transform.position, piece, out var place, i == 0 ? GameField.InGoal : GameField.Nested)) {
                    Destroy(piece);
                    break;
                }
                piece.transform.SetPositionAndRotation(place.translation.Position, place.rotation.Orientation);
                before.Add(Element(piece, false));
                after.Add(Element(piece, true));
            }
            if (after.Count == 0) return;
            StateSystem.AddElements(before);
            StateSystem.AddState(new State(after));
            FindAnyObjectByType<PartListOutput>()?.CalculatePartsList();
        }

        private static string Height(float inches) => Inch.Format(Mathf.Round(inches * 8f) / 8f);

        private void Update() {
            var show = open && !Motion.Sandbox.Running && !SkillsGame.Active && !ReplayViewer.Active && !RobotCode.CodePanel.IsOpen && !HistoryView.IsOpen;
            // (looking through the build takes a moment on a big one: five times a second, and right after a click here)
            if (show && (shown == null || Time.unscaledTime >= recheck)) {
                recheck = Time.unscaledTime + 0.2f;
                entries = Entries();
                if (entries.Count == 0) show = open = false;
            }
            if (!show) {
                if (root != null) root.gameObject.SetActive(false);
                shown = null;
                hovered = -1;
                return;
            }
            if (Interface.Root == null) return;
            var key = string.Join("|", entries.Select(e => e.name + "," + e.count + "," + e.height.ToString("F2")));
            if (key != shown || root == null || !root.gameObject.activeSelf) {
                shown = key;
                Fill(entries);
            }
            // Their names and heights on the field; the one whose row the mouse is on stands out.
            hovered = -1;
            for (var i = 0; i < rows.Count; i++)
                if (rows[i] != null && RectTransformUtility.RectangleContainsScreenPoint(rows[i], MouseInput.Position, null)) hovered = i;
            Overlay.Begin();
            for (var i = 0; i < entries.Count; i++) {
                if (hovered >= 0 && hovered != i || !Overlay.ToScreen(entries[i].top, out var at)) continue;
                Overlay.Text(at + new Vector2(0f, 20f), hovered == i ? entries[i].name + "  " + Height(entries[i].height) : Height(entries[i].height),
                    hovered == i ? Theme.Accent : Theme.Text, null, hovered == i);
            }
        }

        private readonly List<RectTransform> rows = new();

        private void Fill(List<Entry> entries) {
            if (root != null) Destroy(root.gameObject);
            rows.Clear();
            root = Ui.Rect("Goal Stacks", Interface.Root);
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(102f, -116f);
            var back = Ui.Image(root, "Fill", Theme.Panel, 8f, true);
            back.rectTransform.Fill();
            back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Column(root, 3f, new RectOffset(12, 8, 8, 10));
            var fit = root.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            root.SetSiblingIndex(Mathf.Max(0, Interface.Root.Find("Tooltip")?.GetSiblingIndex() ?? root.GetSiblingIndex()));

            var head = Ui.Rect("Head", root);
            Ui.Row(head, 6f);
            Ui.Text(head, "Title", "Stacks on goals", Theme.FontBody, Theme.Text).Size(190f, 28f, 1f);
            Ui.IconButton(head, "Close", Theme.Icon("x"), () => open = false, 28f, 14f).Size(28f, 28f);

            // A row: the name, fewer, how many, more, and how high the top is.
            void Row(string name, string count, string height, Action less, Action more) {
                var row = Ui.Rect("Goal", root);
                Ui.Row(row, 4f);
                Ui.Text(row, "Name", name, Theme.FontSmall, Theme.Text).Size(150f, 28f, 1f);
                Ui.IconButton(row, "Fewer", Theme.Icon("minus"), () => { less(); recheck = 0f; }, 28f, 14f, Theme.Field).Size(28f, 28f);
                Ui.Text(row, "Count", count, Theme.FontBody, Theme.Text, null, TextAlignmentOptions.Center).Size(28f, 28f);
                Ui.IconButton(row, "More", Theme.Icon("plus"), () => { more(); recheck = 0f; }, 28f, 14f, Theme.Field).Size(28f, 28f);
                Ui.Text(row, "Height", height, Theme.FontSmall, Theme.TextDim, null, TextAlignmentOptions.MidlineRight).Size(64f, 28f);
                rows.Add(row);
            }
            foreach (var entry in entries) {
                var e = entry;
                Row(e.name, e.count.ToString(), Height(e.height), () => e.set(e.count - 1), () => e.set(e.count + 1));
            }
            if (BuildField.StackField != null) {
                var field = BuildField.StackField;
                Ui.Divider(root);
                var counts = field.goals.Select(field.StackCount).ToList();
                Row("All goals", counts.Min() == counts.Max() ? counts[0].ToString() : "", "",
                    // (different ones are made alike first)
                    () => BuildField.SetStack(null, counts.Min() == counts.Max() ? counts[0] - 1 : counts.Min()),
                    () => BuildField.SetStack(null, counts.Min() == counts.Max() ? counts[0] + 1 : counts.Max()));
                rows.RemoveAt(rows.Count - 1);   // (not one Goal: nothing to point out)
            }
            Ui.Text(root, "Note", "Pin, cup, pin… Heights are to the top, above the floor.", 11.5f, Theme.TextFaint).Size(-1f, 20f);
        }
    }
}
