using System.Collections.Generic;
using System.Linq;
using Protobot.InputEvents;
using Protobot.Tools;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 170, a player's ask): the keys that do something right now, in the bottom-left corner of the view. It
    // follows what the mouse is over and what's selected: over a hole, C (with the screw and nut it puts in, each a
    // click away), Shift+C, F and E; over a screw, F and E; placing, R / T / Esc; a part selected, Shift+click, Ctrl+C,
    // Delete, M, the arrows. While the mouse is on the panel it holds still, so its choices can be clicked.
    // Settings > Preferences > General > Key hints switches it off.
    public class ContextKeys : MonoBehaviour {
        private const string PrefKey = "V2.KeyHints";
        private static ContextKeys instance;
        private RectTransform root, list;
        private CanvasGroup group;
        private string shown = "";
        private float nextLook;

        public static bool Enabled {
            get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
            set {
                PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                if (instance != null) instance.shown = "";
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode) return;
            var go = new GameObject("Context Keys") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ContextKeys>();
        }

        private struct Line {
            public string keys, words;
            public bool screwChoice;
        }

        private static bool Hidden() =>
            !Enabled || Game.SkillsGame.Active || Game.ReplayViewer.Active || Motion.Sandbox.Running || RobotCode.CodePanel.IsOpen
            || HistoryView.IsOpen || TextInput.ShortcutsPaused || Camera.main == null || Placement.Instance == null;

        private static string Key(string id, string fallback) {
            var label = Keybinds.Label(id);
            return string.IsNullOrEmpty(label) ? fallback : label;
        }

        // What to show now.
        private static List<Line> Lines() {
            var lines = new List<Line>();
            void Add(string keys, string words, bool choice = false) => lines.Add(new Line { keys = keys, words = words, screwChoice = choice });
            if (QuickPlace.Holding()) {
                Add("Wheel", "Size");
                Add("Let go", "Place it");
                return lines;
            }
            if (Placement.IsPlacing) {
                Add("Click", "Place it");
                Add("R", "Turn it (rings)");
                Add(Key("ResetTurn", "T"), "Turn it back");
                Add("Ctrl+Wheel", "Longer / shorter, or the next size");
                Add("Esc", "Stop placing");
                return lines;
            }
            // V2 (#40): the Cut tool says its own (they were on its options bar).
            foreach (var (keys, words) in Tools.PartSaw.Keys()) Add(keys, words);
            if (lines.Count > 0) return lines;
            switch (QuickPlace.Target()) {
                case 1:
                    Add(Key("QuickScrew", "C"), "Screw it together", true);
                    Add(Key("QuickScrewAll", "Shift+C"), "Through every hole in line");
                    Add(Key("HoldScrew", "F") + " hold", "Pick a screw (wheel: length)");
                    Add(Key("HoldSpacer", "E") + " hold", "Spacer (wheel: length)");
                    return lines;
                case 2:
                    Add(Key("HoldScrew", "F") + " hold", "Pick a nut (wheel: kind)");
                    Add(Key("HoldSpacer", "E") + " hold", "Spacer on it (wheel: length)");
                    return lines;
                case 3:
                    Add(Key("PlaceTubing", "E"), "Run tubing from this port");
                    return lines;
                case 4:
                    Add(Key("PlaceTubing", "E"), "Run a cable from this port");
                    return lines;
            }
            var selected = SelectTool.SelectedPart;
            if (selected != null && selected.activeInHierarchy) {
                Add("Shift+Click", MultiSelect.Active ? "Add or take out parts (" + (MultiSelect.Extra.Count + 1) + " picked)" : "Pick more parts");
                Add(Key("CopyPart", "Ctrl+C"), "Copy");
                Add("Delete", "Delete");
                Add(Key("Mirror", "M"), "Mirror");
                Add("Arrows", "Nudge (Ctrl: turn)");
                Add("Right-click", "More");
                Add("Esc", "Deselect");
                return lines;
            }
            Add("Click", "Select a part");
            Add("Right-click", "Its menu");
            if (PartClipboard.HasCopy) Add(Key("PastePart", "Ctrl+V"), "Paste");
            return lines;
        }

        private void Update() {
            if (root == null) {
                if (Interface.Root == null) return;
                Build();
            }
            var hide = Hidden();
            if (root.gameObject.activeSelf == hide) root.gameObject.SetActive(!hide);
            if (hide) return;
            var left = 76f;
            root.anchoredPosition = new Vector2(left, Mathf.Max(44f, Mathf.Max(AdvancedView.CardTop, SizeBox.CardTop, PracticeField.CardTop) + 10f));   // V2 (build 219): over the cards in this corner
            // Hold still while the mouse is on it (its choices can be clicked) or a choice list is open.
            var over = RectTransformUtility.RectangleContainsScreenPoint(root, MouseInput.Position, null);
            group.alpha = Mathf.MoveTowards(group.alpha, over ? 1f : 0.86f, Time.unscaledDeltaTime * 4f);
            if (over || Popup.IsOpen || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.08f;
            var lines = Lines();
            var key = string.Join("|", lines.Select(l => l.keys + "=" + l.words)) + "|" + QuickPlace.ScrewStyle + "," + QuickPlace.NutChoice;
            if (key == shown) return;
            shown = key;
            Fill(lines);
        }

        private void Build() {
            root = Ui.Rect("Context Keys", Interface.Root);
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.pivot = Vector2.zero;
            group = root.gameObject.AddComponent<CanvasGroup>();
            var back = Ui.Image(root, "Fill", new Color(Theme.Panel.r, Theme.Panel.g, Theme.Panel.b, 0.82f), 8f, true);
            back.rectTransform.Fill();
            back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Column(root, 3f, new RectOffset(9, 10, 7, 8));
            var fit = root.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            list = root;
            root.SetSiblingIndex(Mathf.Max(0, (Interface.Root.Find("Tooltip")?.GetSiblingIndex() ?? root.GetSiblingIndex())));
        }

        private void Fill(List<Line> lines) {
            for (var i = list.childCount - 1; i >= 0; i--) {
                var child = list.GetChild(i);
                if (child.name != "Fill") Destroy(child.gameObject);
            }
            foreach (var line in lines) {
                var row = Ui.Rect("Line", list);
                Ui.Row(row, 7f);
                var caps = Ui.Rect("Keys", row);
                Ui.Row(caps, 3f);
                caps.gameObject.AddComponent<LayoutElement>().minWidth = 74f;
                foreach (var k in line.keys.Split(' ')) {
                    if (k == "hold") {
                        Ui.Text(caps, "Hold", "hold", 11f, Theme.TextFaint);
                        continue;
                    }
                    Ui.Key(caps, k);
                }
                Ui.Text(row, "Words", line.words, 12.5f, Theme.Text);
                if (line.screwChoice) ScrewChoice(list);
            }
        }

        // The screw and nut C puts in, each a button opening a short list (also in Settings > Preferences > Building).
        private static void ScrewChoice(RectTransform parent) {
            var row = Ui.Rect("Choice", parent);
            Ui.Row(row, 5f, new RectOffset(81, 0, 0, 2));
            Chip(row, QuickPlace.ScrewStyles[Mathf.Clamp(QuickPlace.ScrewStyle, 0, QuickPlace.ScrewStyles.Length - 1)],
                QuickPlace.ScrewStyles, QuickPlace.ScrewStyle, i => QuickPlace.ScrewStyle = i, "The screw C puts in");
            var nuts = QuickPlace.Nuts.Select(n => n.name.Replace(" nut", "")).ToArray();
            Chip(row, nuts[Mathf.Clamp(QuickPlace.NutChoice, 0, nuts.Length - 1)], nuts, QuickPlace.NutChoice, i => QuickPlace.NutChoice = i, "The nut C puts on");
        }

        private static void Chip(RectTransform parent, string label, string[] choices, int selected, System.Action<int> set, string tip) {
            // (a rect with the rounded fill as a child: a rounded Image asks the layout for its sprite's 66 px)
            var rect = Ui.Rect("Chip", parent);
            var fill = Ui.Image(rect, "Fill", Theme.PanelRaised, 6f, true);
            fill.rectTransform.Fill();
            fill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            fill.gameObject.AddComponent<HoverTint>().target = fill;
            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = fill;
            var layout = Ui.Row(rect, 5f, new RectOffset(9, 8, 2, 2));
            layout.childAlignment = TextAnchor.MiddleLeft;
            var size = rect.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 22f;
            Ui.Text(rect, "Label", label, 11.5f, Theme.Text, Theme.Medium);
            var arrow = Ui.Image(rect, "Arrow", Theme.TextDim);
            arrow.sprite = Interface.Instance != null ? Interface.Instance.chevronIcon : null;
            arrow.preserveAspect = true;
            var arrowSize = arrow.gameObject.AddComponent<LayoutElement>();
            arrowSize.preferredWidth = arrowSize.minWidth = 9f;
            arrowSize.preferredHeight = 9f;
            arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f);   // the icon points up
            button.onClick.AddListener(() => Popup.Open(rect, choices, selected, i => {
                set(i);
                if (instance != null) instance.shown = "";
            }));
            Ui.Tip(rect, tip, null, "Also in Settings > Preferences > Building");
        }
    }
}
