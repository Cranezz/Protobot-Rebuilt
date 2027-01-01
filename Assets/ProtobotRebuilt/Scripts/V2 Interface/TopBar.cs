using System;
using System.Collections.Generic;
using System.Linq;
using Protobot.Builds;
using Protobot.InputEvents;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2: the top bar in the new interface's style (replaces the original's, which stays hidden and still does
    // the work: these buttons press its buttons and toggles, so saving, preferences, undo and the view toggles
    // behave as before). Menus (File, Edit, View, Robot, Help) open like a desktop app's: once one is open, moving
    // over another opens that one. V2 (build 89, the layout rework): in the middle the workspaces (Build, Simulate,
    // Code, Play, Notebook); on the right the build's name (a dot while unsaved), chips for plastic (when there is
    // some), weight and size, and the settings gear. The grid/holes/shadows toggles moved under the view cube.
    public class TopBar : MonoBehaviour {
        public const float Height = 48f;   // V2 (build 176): the theme template
        public static TopBar Instance { get; private set; }

        /// <summary>V2 (build 93): the weight chip's text ("9.41 lb"), or null.</summary>
        public static string Weight => Instance != null && Instance.weight != null ? Instance.weight.text : null;

        private Transform old;
        private RectTransform bar, openMenu;
        private string openName;
        private readonly Dictionary<string, RectTransform> menuButtons = new();
        private TextMeshProUGUI title, weight, plastic, size;
        private TMP_Text oldTitle, oldWeight;
        private Image plasticChip, unsavedDot;
        private Button sizeChip, inspectChip;
        private TextMeshProUGUI inspectText;
        private LayoutElement titleLayout;
        private Toggle gridToggle, holesToggle, shadowsToggle, fullscreenToggle;
        private readonly List<(Workspace.Kind kind, Image background, TextMeshProUGUI label, RectTransform rect)> spaces = new();
        private BuildsManager builds;
        private int plasticFrame;
        private long checkedVersion = long.MinValue, sizedVersion = long.MinValue;
        private float dirtyAt = -1f;
        private bool unsaved;

        private struct Item {
            public string label, shortcut;
            public Action action;
            public bool divider;
            public bool? check;   // V2 (build 89): a tick column (View menu)
            public bool note;     // V2 (build 89): a faint line that isn't clickable
        }

        public static void Create(RectTransform root) {
            Instance = Ui.Rect("Top Bar", root).Fill().gameObject.AddComponent<TopBar>();
            Instance.Build();
        }

        private Button OldButton(string path) {
            var t = old != null ? old.Find(path) : null;
            return t != null ? t.GetComponent<Button>() : null;
        }

        private Toggle OldToggle(string path) {
            var t = old != null ? old.Find(path) : null;
            return t != null ? t.GetComponent<Toggle>() : null;
        }

        private static void Press(Button button) {
            if (button != null) button.onClick.Invoke();
        }

        private static string Key(string inputEvent) {
            var e = FindObjectsByType<InputEvent>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(i => i.name == inputEvent);
            if (e == null) return "";
            try {
                return e.CurrentKeysText;   // V2: after a change in Edit > Keyboard shortcuts
            }
            catch {
                return "";
            }
        }

        private void Build() {
            var buildCanvas = GameObject.Find("Build Canvas");
            old = buildCanvas != null ? buildCanvas.transform.Find("Top Bar") : null;
            Builds.PartsListWindow.TextExport = () => Press(OldButton("Export Parts List"));   // V2: in the Parts list window now
            builds = FindFirstObjectByType<BuildsManager>(FindObjectsInactive.Include);
            if (old != null) {
                var group = old.gameObject.GetOrAdd<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
                oldTitle = old.Find("Build Title")?.GetComponent<TMP_Text>();
                oldWeight = old.Find("Estimated Weight Label")?.GetComponent<TMP_Text>();
            }

            bar = Ui.Image(transform, "Bar", Theme.Panel).rectTransform;
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.sizeDelta = new Vector2(0f, Height);
            bar.anchoredPosition = Vector2.zero;
            bar.GetComponent<Image>().raycastTarget = true;
            var line = Ui.Image(bar, "Border", Theme.Border);
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = new Vector2(0.5f, 0f);
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);
            // V2 (build 177): a case theme with a moving background glows along the bar's bottom edge
            var glow = (RectTransform)ThemeFx.Edge(bar).transform;
            glow.anchorMin = new Vector2(0f, 0f);
            glow.anchorMax = new Vector2(1f, 0f);
            glow.pivot = new Vector2(0.5f, 0.5f);
            glow.sizeDelta = new Vector2(0f, 2f);
            glow.anchoredPosition = Vector2.zero;

            // Left: logo, menus, quick actions.
            var left = Ui.Rect("Left", bar);
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0f, 1f);
            left.pivot = new Vector2(0f, 0.5f);
            left.anchoredPosition = new Vector2(8f, 0f);
            Ui.Row(left, 2f);
            left.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            var splash = OldButton("Splash Screen Button");
            var logo = Ui.IconButton(left, "Logo", splash != null ? splash.GetComponent<Image>().sprite : null, () => Press(splash), 34f, 22f);
            logo.Size(34f, 34f);
            logo.transform.Find("Icon").GetComponent<Image>().color = Theme.Text;   // V2 (build 176): follows the theme
            Ui.Tip(logo, "Protobot", null, "The start window: recent builds and news");

            MenuButton(left, "File", FileMenu);
            MenuButton(left, "Edit", EditMenu);
            MenuButton(left, "View", ViewMenu);    // V2 (build 89): the view toggles, full screen, the origin
            MenuButton(left, "Robot", RobotMenu);  // V2 (build 89): devices, chains, string, plastic, parts and cost
            MenuButton(left, "Help", HelpMenu);
            Ui.Divider(left, true).Size(1f, 22f);

            var undo = OldButton("Functions Bar/Undo");
            var redo = OldButton("Functions Bar/Redo");
            // V2 (build 176): Lucide's undo/redo arrows (the original's one sprite had to be mirrored for undo).
            QuickButton(left, "Undo", Theme.Icon("undo-2"), () => Press(undo), "Undo", Key("Undo"));
            QuickButton(left, "Redo", Theme.Icon("redo-2"), () => Press(redo), "Redo", Key("Redo"));

            // V2 (build 89): the grid, holes-only and shadow toggles sit under the view cube now (ViewToggles);
            // they're in the View menu too.
            gridToggle = OldToggle("Functions Bar/Grid Toggle");
            holesToggle = OldToggle("Functions Bar/Select Hole Mode");
            shadowsToggle = OldToggle("Functions Bar/Toggle Shadows");
            fullscreenToggle = OldToggle("Fullscreen Toggle");

            // Middle (V2, build 89): the workspaces. Each shows only its own tools: Build (the tools and parts),
            // Simulate (the sandbox), Code (the robot code window), Play (games on the field), Notebook (pictures,
            // parts list, exports).
            var middle = Ui.Rect("Workspaces", bar);
            middle.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 34f));
            var segment = middle.gameObject.AddComponent<Image>();
            segment.sprite = Theme.Rounded;
            segment.type = Image.Type.Sliced;
            segment.pixelsPerUnitMultiplier = Theme.RadiusMultiplier(8f);
            segment.color = Theme.Field;
            Ui.Row(middle, 2f, new RectOffset(3, 3, 3, 3));
            middle.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            foreach (Workspace.Kind kind in Enum.GetValues(typeof(Workspace.Kind))) {
                var k = kind;
                var button = Ui.Button(middle, kind.ToString(), kind.ToString(), () => OnWorkspace(k), false, Theme.RadiusSmall, Theme.FontSmall);
                button.transition = Selectable.Transition.None;
                button.targetGraphic.color = new Color(1f, 1f, 1f, 0f);
                button.Size(-1, 28f);
                var label = button.GetComponentInChildren<TextMeshProUGUI>();
                label.font = Theme.SemiBold;
                ((HorizontalLayoutGroup)button.GetComponent<HorizontalLayoutGroup>()).padding = new RectOffset(14, 14, 0, 0);
                Ui.Tip(button, kind.ToString(), null, Workspace.Describe(kind));
                spaces.Add((kind, (Image)button.targetGraphic, label, (RectTransform)button.transform));
            }

            // Right: the build's name (a dot while it has unsaved changes), status chips, settings.
            var right = Ui.Rect("Right", bar);
            right.anchorMin = new Vector2(1f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.pivot = new Vector2(1f, 0.5f);
            right.anchoredPosition = new Vector2(-8f, 0f);
            Ui.Row(right, 6f, null, TextAnchor.MiddleRight);
            right.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            title = Ui.Text(right, "Build", "", Theme.FontSmall, Theme.Text, Theme.Medium, TextAlignmentOptions.MidlineRight);
            title.Size(-1, Height);
            titleLayout = title.gameObject.AddComponent<LayoutElement>();
            unsavedDot = Ui.Image(right, "Unsaved", Theme.Warning);
            unsavedDot.sprite = Theme.Circle;
            unsavedDot.Size(7f, 7f);
            unsavedDot.raycastTarget = true;
            Ui.Tip(unsavedDot, "Unsaved changes", Key("Save"), "Changes since the build was last saved");
            unsavedDot.enabled = false;
            var gap = Ui.Rect("Gap", right);
            gap.Size(6f, 1f);

            var chip = Chip(right, "Plastic", () => Polycarb.SheetsDialog.Open(), out plastic);
            plasticChip = (Image)chip.targetGraphic;
            var sheetIcon = Ui.Image(chip.transform, "Icon", new Color(0.7f, 0.85f, 1f, 1f));
            sheetIcon.sprite = Interface.Instance.sheetsIcon;
            sheetIcon.preserveAspect = true;
            sheetIcon.Size(14f, 14f);
            sheetIcon.transform.SetAsFirstSibling();
            Ui.Tip(chip, "Plastic", null, "The polycarbonate in this build, against the rules: click to see it laid out on sheets.");

            // V2 (build 94): the robot rules (Builds/Inspection): "Legal" or how many things to fix; opens the Inspect tab.
            inspectChip = Chip(right, "Inspect", () => {
                Workspace.Switch(Workspace.Kind.Build);
                PartsBrowser.ShowInspect();
            }, out inspectText);
            Ui.Tip(inspectChip, "Inspection", null, "The robot checked against this season's robot rules, as at an event: size, motors, electronics, plastic, pneumatics and more. Click for the list.");
            var weightChip = Chip(right, "Weight", Builds.PartsListWindow.Open, out weight);
            Ui.Tip(weightChip, "Weight", null, "The robot's estimated weight, from every part's VEX weight. Click for the parts list and cost.");
            sizeChip = Chip(right, "Size", null, out size);
            Ui.Tip(sizeChip, "Size", null, "The box round every part: across × front to back × height. A robot must start inside 18 × 18 × 18 in; a side over 18 in shows in yellow.");

            // V2 (build 176): hidden until there's something to show (an empty build showed two blank pills).
            inspectChip.gameObject.SetActive(false);
            sizeChip.gameObject.SetActive(false);

            // V2 (build 77): every setting in one window.
            var settings = QuickButton(right, "Settings", Theme.Icon("settings"), SettingsWindow.Open, "Settings", null);
            Ui.Tip(settings, "Settings", null, "Preferences, camera speeds, graphics, keyboard shortcuts and the controller, all in one window.");

            Polycarb.SheetUsage.Changed += UpdatePlastic;
            UpdatePlastic();
            if (builds != null) builds.OnSaveBuild.AddListener(OnSaved);
            ViewToggles.Create(new[] {
                (gridToggle, "Grid", Key("Toggle Grid"), "Show the grid under the build"),
                (holesToggle, "Holes only", Key("Toggle Holes Only"), "Clicks pick holes, not parts"),
                (shadowsToggle, "Shadows", (string)null, "Shadows on the build"),
            });
        }

        private void OnDestroy() {
            Polycarb.SheetUsage.Changed -= UpdatePlastic;
            if (builds != null) builds.OnSaveBuild.RemoveListener(OnSaved);
        }

        private void OnSaved(BuildData _) {
            unsaved = false;
            checkedVersion = Motion.Dynamics.Version;
            dirtyAt = -1f;
        }

        // V2 (build 89): a small rounded chip with a text (and a click, when given).
        private static Button Chip(RectTransform parent, string name, Action onClick, out TextMeshProUGUI text) {
            var chip = Ui.Button(parent, name, null, onClick, false, 14f);
            ((Image)chip.targetGraphic).color = Theme.Field;
            if (onClick == null) chip.transition = Selectable.Transition.None;
            Ui.Row((RectTransform)chip.transform, 5f, new RectOffset(10, 10, 0, 0));
            text = Ui.Text(chip.transform, "Text", "", 13.5f, Theme.TextDim, Theme.Medium);
            text.overflowMode = TextOverflowModes.Overflow;
            text.Size(-1, 26f);
            chip.Size(-1, 26f);
            return chip;
        }

        private void OnWorkspace(Workspace.Kind kind) {
            CloseMenu();
            Workspace.Switch(kind);
        }

        // ------------------------------------------------------------------ menus

        private List<Item> FileMenu() => new() {
            new Item { label = "New build", action = () => Press(OldButton("File Menu/New Button")) },
            new Item { label = "Open…", action = () => Press(OldButton("File Menu/Open Button")) },
            new Item { label = "Sample robots…", action = SamplesWindow.Open },   // V2 (build 197)
            new Item { label = Online.BuildTogether.Active ? "Building together…" : "Build together…", action = BuildTogetherUi.Open },   // V2 (build 104)
            new Item { divider = true },
            new Item { label = "Save", shortcut = Key("Save"), action = () => Press(OldButton("File Menu/Save Button")) },
            new Item { label = "Save as…", action = () => Press(OldButton("File Menu/Save As Button")) },
            new Item { label = "Autosave: " + (Builds.AutoSave.Current == Builds.AutoSave.Mode.EveryChange ? "after every change" : Builds.AutoSave.Current == Builds.AutoSave.Mode.EveryMinute ? "every minute" : "off") + "…",
                       action = () => SettingsWindow.Open(SettingsWindow.Section.Preferences) },   // V2 (build 98): three choices, in Preferences
            new Item { label = "Open backups folder", action = () => {
                System.IO.Directory.CreateDirectory(Builds.BuildFile.BackupFolder);
                Application.OpenURL("file:///" + Builds.BuildFile.BackupFolder.Replace('\\', '/'));
            } },
            new Item { divider = true },
            new Item { label = "Import part…", action = Custom.ImportDialog.Choose },
            new Item { label = "Import robot from CAD…", action = CadImport.CadImporter.Choose },   // V2: CAD import
            new Item { label = "Custom parts library…", action = Custom.LibraryDialog.Open },
            new Item { divider = true },
            new Item { label = "Save picture…", action = Builds.PictureSaver.Open },   // V2
            new Item { label = "Export 3D model (OBJ, STL)…", action = Builds.ModelExport.Open },   // V2
            new Item { label = "Open replay…", action = Game.Replays.OpenFile },   // V2
            new Item { divider = true },
            new Item { label = "Exit", action = () => Press(OldButton("File Menu/Exit Button")) },
        };

        // V2 (build 89): Devices, the chain and Robot code went to the Robot menu, the origin to View.
        private List<Item> EditMenu() => new() {
            new Item { label = "Undo", shortcut = Key("Undo"), action = () => Press(OldButton("Functions Bar/Undo")) },
            new Item { label = "Redo", shortcut = Key("Redo"), action = () => Press(OldButton("Functions Bar/Redo")) },
            new Item { divider = true },
            new Item { label = "Copy", shortcut = Tools.Keybinds.Label("CopyPart"), action = () => Tools.PartClipboard.Copy(Tools.SelectTool.SelectedPart) },
            new Item { label = "Paste", shortcut = Tools.Keybinds.Label("PastePart"), action = Tools.PartClipboard.Paste },
            new Item { label = "Mirror", shortcut = Tools.Keybinds.Label("Mirror"), action = Tools.MirrorTool.Open },
            new Item { divider = true },
            // V2 (build 77): preferences, graphics, keys and the controller are one Settings window (also the gear).
            new Item { label = "Settings…", action = SettingsWindow.Open },
        };

        // V2 (build 89): what the top bar's toggles were, with ticks.
        private List<Item> ViewMenu() {
            var list = ViewItems();
            // V2 (build 168, GitHub #20): build on a field (Game/BuildField): it stands round the build and Simulate runs on it
            var at = list.FindIndex(i => i.divider);
            var names = Game.BuildField.Names();
            var fieldItems = new List<Item>();
            for (var i = 0; i < names.Length; i++) {
                var choice = i;
                fieldItems.Add(new Item { label = i == 0 ? "No field" : "Field: " + names[i], check = Game.BuildField.Choice == choice, action = () => Game.BuildField.Choice = choice });
            }
            if (Game.BuildField.Choice > 0) fieldItems.Add(new Item { label = "Move the field to the robot", action = Game.BuildField.Place });
            if (GoalStacks.Available) fieldItems.Add(new Item { label = "Stacks on goals…", check = GoalStacks.IsOpen, action = GoalStacks.Toggle });   // V2 (build 206, #34)
            // V2 (build 204, #43): the floor as a stop, and the robot onto it (Tools/FloorStop)
            fieldItems.Add(new Item { divider = true });
            fieldItems.Add(new Item { label = "Keep parts above the floor", check = Tools.FloorStop.On, action = () => Tools.FloorStop.On = !Tools.FloorStop.On });
            fieldItems.Add(new Item { label = "Set the robot on the floor", action = () => Tools.FloorStop.SetOnFloor(false) });
            if (Tools.SelectTool.SelectedPart != null) fieldItems.Add(new Item { label = "Set the selection on the floor", action = () => Tools.FloorStop.SetOnFloor(true) });
            fieldItems.Insert(0, new Item { divider = true });
            list.InsertRange(at < 0 ? list.Count : at, fieldItems);
            return list;
        }

        private List<Item> ViewItems() => new() {
            new Item { label = "Grid", shortcut = Key("Toggle Grid"), check = gridToggle != null && gridToggle.isOn, action = () => Flip(gridToggle) },
            new Item { label = "Holes only", shortcut = Key("Toggle Holes Only"), check = holesToggle != null && holesToggle.isOn, action = () => Flip(holesToggle) },
            new Item { label = "Shadows", check = shadowsToggle != null && shadowsToggle.isOn, action = () => Flip(shadowsToggle) },
            new Item { label = "Even light (no shadows or dark sides)", shortcut = Tools.Keybinds.Label("EvenLight"), check = ViewLook.EvenLight, action = () => ViewLook.EvenLight = !ViewLook.EvenLight },   // V2 (build 219)
            new Item { label = "Size box (18 in, or any size)", check = SizeBox.On, action = () => SizeBox.On = !SizeBox.On },   // V2 (build 219, #60)
            new Item { label = "Practice field (does it reach?)", check = PracticeField.On, action = () => PracticeField.On = !PracticeField.On },   // V2 (build 219, #45)
            new Item { label = "Hide the interface", shortcut = Tools.Keybinds.Label("HideInterface"), action = () => ViewLook.Hide(true) },   // V2 (build 219)
            new Item { label = "Full screen", check = fullscreenToggle != null && fullscreenToggle.isOn, action = () => Flip(fullscreenToggle) },
            new Item { label = "Advanced view", check = AdvancedView.On, action = () => AdvancedView.On = !AdvancedView.On },   // V2 (build 95)
            new Item { label = "Build history (play it back)", check = HistoryView.IsOpen, action = () => { if (HistoryView.IsOpen) HistoryView.Close(); else HistoryView.Open(); } },   // V2 (build 99)
            new Item { divider = true },
            // V2 (build 163): Onshape's standard views (ViewSnap; clicking the view cube's faces, edges and corners too).
            new Item { label = "Front view", shortcut = Tools.Keybinds.Label("ViewFront"), action = () => ViewSnap.Snap(Vector3.forward) },
            new Item { label = "Back view", shortcut = Tools.Keybinds.Label("ViewBack"), action = () => ViewSnap.Snap(Vector3.back) },
            new Item { label = "Left view", shortcut = Tools.Keybinds.Label("ViewLeft"), action = () => ViewSnap.Snap(Vector3.left) },
            new Item { label = "Right view", shortcut = Tools.Keybinds.Label("ViewRight"), action = () => ViewSnap.Snap(Vector3.right) },
            new Item { label = "Top view", shortcut = Tools.Keybinds.Label("ViewTop"), action = () => ViewSnap.Snap(Vector3.up) },
            new Item { label = "Bottom view", shortcut = Tools.Keybinds.Label("ViewBottom"), action = () => ViewSnap.Snap(Vector3.down) },
            new Item { label = "Isometric view", shortcut = Tools.Keybinds.Label("ViewIso"), action = () => ViewSnap.Snap(Vector3.one) },
            new Item { divider = true },
            new Item { label = "Look at the origin", action = () => {
                // V2 (the original's issue #93): back to the build's middle.
                if (PivotCamera.Main != null) PivotCamera.Main.MoveFocusPosition(Vector3.zero);
            } },
        };

        // V2 (build 89): everything about the robot that isn't a tool: its electronics, chains and string,
        // plastic, and what it's made of.
        private List<Item> RobotMenu() => new() {
            new Item { label = "Devices (motors, sensors, pneumatics)…", action = () => Devices.DevicesPanel.Open() },
            new Item { label = "Controller…", action = Devices.ControllerScreen.Open },
            new Item { label = "Mechanism check…", action = MechanismPanel.Open },   // V2 (build 106)
            new Item { label = "Check for collisions…", action = InterferencePanel.Open },   // V2 (build 128)
            new Item { label = "Robot code…", action = () => Workspace.Switch(Workspace.Kind.Code) },
            new Item { divider = true },
            new Item { label = "Make a chain…", action = () => Motion.ChainTool.Begin() },
            new Item { label = "String or open chain…", action = () => Motion.StringTool.Begin() },
            new Item { divider = true },
            new Item { label = "New polycarbonate piece…", action = Polycarb.SheetEditor.Open },
            new Item { label = "Plastic sheets…", action = () => Polycarb.SheetsDialog.Open() },
            new Item { label = "Export plastic for cutting…", action = () => Polycarb.CutFiles.Open() },   // V2 (build 174, #25)
            new Item { divider = true },
            new Item { label = "Parts list and cost…", action = Builds.PartsListWindow.Open },
        };


        private static void Flip(Toggle toggle) {
            if (toggle != null) toggle.isOn = !toggle.isOn;
        }

        private List<Item> HelpMenu() => new() {
            new Item { label = "Report a bug…", action = () => Builds.CrashGuard.ReportDialog(false) },   // V2: with the bug log
            new Item { label = "Request a part…", action = () => Builds.CrashGuard.ReportDialog(true) },   // V2
            new Item { label = "Suggest a feature…", action = () => Builds.CrashGuard.ReportDialog(true, true) },   // V2 (build 200)
            new Item { label = "Open bug log folder", action = () => Application.OpenURL("file:///" + Builds.CrashGuard.LogFolder.Replace('\\', '/')) },
            new Item { label = "Check for updates…", action = () => _ = Builds.Updater.Check(true) },   // V2
            new Item { label = "Patch notes", action = PatchNotes.Open },   // V2: this version's notes
            new Item { label = "Privacy Policy", action = () => LegalDocs.Open(LegalDocs.Doc.Privacy) },   // V2
            new Item { label = "Terms of Use", action = () => LegalDocs.Open(LegalDocs.Doc.Terms) },   // V2
            new Item { label = "Credits and licenses", action = () => LegalDocs.Open(LegalDocs.Doc.Credits) },   // V2
            new Item { label = "Join the Protobot Discord", action = () => Application.OpenURL(LegalDocs.DiscordUrl) },   // V2
            new Item { label = "Protobot V2 on GitHub", action = () => Application.OpenURL("https://github.com/Cranezz/Protobot-Rebuilt") },  // V2 (build 170): was the original's old website
        };

        private void MenuButton(RectTransform parent, string name, Func<List<Item>> items) {
            var button = Ui.Button(parent, name, name, null, false, 6f, Theme.FontBody);
            button.transition = Selectable.Transition.None;
            button.targetGraphic.color = new Color(1f, 1f, 1f, 0f);
            button.gameObject.AddComponent<HoverTint>().target = (Image)button.targetGraphic;
            button.Size(-1, 32f);
            var rect = (RectTransform)button.transform;
            menuButtons[name] = rect;
            button.onClick.AddListener(() => {
                if (openName == name) CloseMenu();
                else OpenMenu(name, rect, items());
            });
            // Moving onto another menu while one is open opens it.
            button.gameObject.AddComponent<FlyoutItem>().onEnter = () => {
                if (openName != null && openName != name) OpenMenu(name, rect, items());
            };
        }

        // V2 (build 177, Design/mockups/Menus.png): a Lucide icon before each menu item (by its words).
        private static readonly (string start, string icon)[] MenuIcons = {
            ("New build", "file-plus"), ("Sample robots", "bot"), ("Build together", "users"), ("Multiplayer", "users"), ("Open replay", "video"), ("Open backups", "history"), ("Open bug log", "bug"), ("Open", "folder-open"),
            ("Save picture", "image"), ("Save as", "save-all"), ("Save", "save"), ("Autosave", "clock"),
            ("Import robot", "download"), ("Import part", "package-open"), ("Export plastic", "scissors"), ("Export 3D", "box"),
            ("Custom parts", "library"), ("Exit", "log-out"), ("Undo", "undo-2"), ("Redo", "redo-2"), ("Copy", "copy"), ("Paste", "clipboard"),
            ("Mirror", "flip-horizontal-2"), ("Settings", "settings"), ("Controller", "gamepad-2"), ("Devices", "cpu"), ("Robot code", "code"),
            ("Make a chain", "link"), ("String", "spline"), ("Mechanism check", "gauge"), ("Check for collisions", "scan-search"),
            ("Even light", "sun"), ("Size box", "box"), ("Practice field", "target"), ("Hide the interface", "eye"),
            ("Parts list", "list"), ("Plastic sheets", "layout-grid"), ("New polycarbonate", "pen-tool"), ("Look at the origin", "crosshair"),
            ("Move the field", "map"), ("Report a bug", "bug"), ("Request a part", "package"), ("Suggest a feature", "sparkles"), ("Patch notes", "scroll-text"),
            ("Check for updates", "refresh-cw"), ("Join the Protobot Discord", "message-square"), ("Protobot V2 on GitHub", "external-link"),
            ("Privacy", "shield"), ("Terms", "file-text"), ("Credits", "award"), ("Top view", "square"), ("Front view", "square"),
            ("Back view", "square"), ("Left view", "square"), ("Right view", "square"), ("Bottom view", "square"), ("Isometric", "box"),
        };

        private static string MenuIcon(string label) {
            foreach (var (start, icon) in MenuIcons)
                if (label.StartsWith(start, StringComparison.Ordinal)) return icon;
            return null;
        }

        private void OpenMenu(string name, RectTransform anchor, List<Item> items) {
            CloseMenu();
            openName = name;
            ((Image)anchor.GetComponent<Button>().targetGraphic).color = Theme.Hover;
            var height = items.Sum(i => i.divider ? 9f : 34f) + 12f;
            // Above everything else (the tool rail and options sit under the menus).
            openMenu = Ui.Panel(Interface.Root, name + " Menu", Theme.PanelRaised, Theme.RadiusPanel).rectTransform;
            openMenu.SetAsLastSibling();
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            var bottomLeft = Layout.FromScreen(corners[0]);
            var checks = items.Any(i => i.check.HasValue);
            // V2 (build 181): as wide as its longest item (labels were cut off with "…" at a fixed 272).
            var probe = Ui.Text(openMenu, "Probe", "", Theme.FontSmall, Theme.Text);
            var shortProbe = Ui.Text(openMenu, "Probe", "", 12.5f, Theme.TextFaint);
            var width = 272f;
            foreach (var item in items) {
                if (item.divider) continue;
                var indent = item.note ? 12f : checks ? 34f : 42f;
                var label = item.note ? 0f : probe.GetPreferredValues(item.label).x;
                if (item.note) { shortProbe.fontSize = 13f; label = shortProbe.GetPreferredValues(item.label).x; shortProbe.fontSize = 12.5f; }
                var right = string.IsNullOrEmpty(item.shortcut) ? 10f : shortProbe.GetPreferredValues(item.shortcut).x + 30f;
                width = Mathf.Max(width, indent + label + right + 16f);
            }
            DestroyImmediate(probe.gameObject);
            DestroyImmediate(shortProbe.gameObject);
            width = Mathf.Min(Mathf.Ceil(width), 520f);
            var canvasWidth = ((RectTransform)Interface.Root).rect.width;
            bottomLeft.x = Mathf.Min(bottomLeft.x, canvasWidth - width - 8f);
            openMenu.Place(Vector2.zero, new Vector2(0f, 1f), bottomLeft + new Vector2(0f, -6f), new Vector2(width, height));
            var y = -6f;
            foreach (var item in items) {
                if (item.divider) {
                    var line = Ui.Image(openMenu, "Divider", Theme.Divider);
                    line.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, y - 4f), new Vector2(width - 24f, 1f));
                    y -= 9f;
                    continue;
                }
                var row = Ui.Image(openMenu, item.label, new Color(1f, 1f, 1f, 0f), Theme.RadiusSmall, true);
                row.rectTransform.anchorMin = new Vector2(0f, 1f);
                row.rectTransform.anchorMax = new Vector2(1f, 1f);
                row.rectTransform.pivot = new Vector2(0.5f, 1f);
                row.rectTransform.anchoredPosition = new Vector2(0f, y);
                row.rectTransform.sizeDelta = new Vector2(-12f, 32f);
                if (item.note) {
                    // V2 (build 89): a faint line, not clickable.
                    Ui.Text(row.transform, "Label", item.label, 13f, Theme.TextFaint).rectTransform.Fill(12, 0, 10, 0);
                    y -= 34f;
                    continue;
                }
                row.gameObject.AddComponent<HoverTint>().target = row;
                var iconName = checks ? null : MenuIcon(item.label);
                var indent = checks ? 34 : iconName != null && Theme.Icon(iconName) != null ? 42 : 12;                if (indent == 42) {
                    var glyph = Ui.Image(row.transform, "Icon", Theme.TextDim);
                    glyph.sprite = Theme.Icon(iconName);
                    glyph.preserveAspect = true;
                    glyph.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(16f, 16f));
                }
                if (item.check.HasValue) {
                    // V2 (build 176): a tick when the setting is on, as desktop menus show it.
                    if (item.check.Value) {
                        var tick = Ui.Image(row.transform, "Check", Theme.AccentText);
                        tick.sprite = Theme.Icon("check");
                        tick.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(16f, 16f));
                    }
                }
                Ui.Text(row.transform, "Label", item.label, Theme.FontSmall, Theme.Text).rectTransform.Fill(indent, 0, string.IsNullOrEmpty(item.shortcut) ? 10 : 80, 0);
                if (!string.IsNullOrEmpty(item.shortcut))
                    Ui.Text(row.transform, "Shortcut", item.shortcut, 12.5f, Theme.TextFaint, null, TextAlignmentOptions.MidlineRight).rectTransform.Fill(0, 0, 12, 0);
                var button = row.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                var nav = button.navigation;
                nav.mode = Navigation.Mode.None;
                button.navigation = nav;
                var action = item.action;
                button.onClick.AddListener(() => {
                    CloseMenu();
                    action?.Invoke();
                });
                y -= 34f;
            }
        }

        private void CloseMenu() {
            if (openName != null && menuButtons.TryGetValue(openName, out var anchor))
                ((Image)anchor.GetComponent<Button>().targetGraphic).color = new Color(1f, 1f, 1f, 0f);
            if (openMenu != null) Destroy(openMenu.gameObject);
            openMenu = null;
            openName = null;
        }

        // ------------------------------------------------------------------ buttons

        private static Button QuickButton(RectTransform parent, string name, Sprite icon, Action action, string tip, string key) {
            var button = Ui.IconButton(parent, name, icon, action, 34f, 18f);
            button.Size(34f, 34f);
            button.transform.Find("Icon").GetComponent<Image>().color = Theme.TextDim;
            Ui.Tip(button, tip, key);
            return button;
        }

        private long plasticVersion = -1;

        private void UpdatePlastic() {
            if (plastic == null) return;
            // V2 (build 134): only when the build changed (it searched every part twice a second: a 5 ms hitch)
            var key = Motion.Dynamics.Version * 4 + (long)Polycarb.SheetUsage.CurrentRules;
            if (plasticVersion == key) return;
            plasticVersion = key;
            var pieces = Polycarb.SheetUsage.PiecesInBuild().Count;
            var current = Polycarb.SheetUsage.CurrentRules == Polycarb.SheetUsage.Rules.Current;
            plastic.text = current ? "Plastic " + pieces + "/" + Polycarb.SheetUsage.MaxPieces : "Plastic " + pieces + (pieces == 1 ? " piece" : " pieces");
            var over = current ? pieces > Polycarb.SheetUsage.MaxPieces : pieces > 0 && Polycarb.SheetUsage.Plan().OverSheet;
            plastic.color = over ? Theme.Danger : pieces > 0 ? Theme.Text : Theme.TextDim;
            // V2 (build 89): only shown when the build has plastic (Robot > Plastic sheets otherwise).
            if (plasticChip.gameObject.activeSelf != pieces > 0) plasticChip.gameObject.SetActive(pieces > 0);
        }

        // V2 (build 89): the workspace the app is in is lit blue; the mouse over another lightens it.
        private void UpdateSpaces() {
            var current = Workspace.Current;
            var mouse = Mouse.current;
            var point = mouse != null ? mouse.position.ReadValue() : new Vector2(-1f, -1f);
            foreach (var (kind, background, label, rect) in spaces) {
                var on = kind == current;
                var over = !on && RectTransformUtility.RectangleContainsScreenPoint(rect, point);
                var color = on ? Theme.Accent : over ? Theme.Hover : new Color(1f, 1f, 1f, 0f);
                if (background.color != color) background.color = color;
                var text = on ? Theme.OnAccent : over ? Theme.Text : Theme.TextDim;
                if (label.color != text) label.color = text;
            }
        }

        // V2 (build 89): the dot beside the name. Comparing the build with the saved one costs a few milliseconds on
        // a big robot, so it's done once the build has stopped changing for a moment, and on saving.
        private void UpdateUnsaved() {
            if (builds == null || Motion.Sandbox.Running || Game.SkillsGame.Active) return;
            var version = Motion.Dynamics.Version;
            if (version != checkedVersion) {
                checkedVersion = version;
                dirtyAt = Time.unscaledTime + 0.75f;
            }
            if (dirtyAt > 0f && Time.unscaledTime >= dirtyAt) {
                dirtyAt = -1f;
                try {
                    unsaved = builds.HasUnsavedChanges();
                }
                catch (Exception e) {
                    Debug.LogWarning("[TopBar] unsaved check: " + e.Message);
                }
            }
            if (unsavedDot.enabled != unsaved) unsavedDot.enabled = unsaved;
        }

        // V2 (build 94): the inspection chip.
        private void UpdateInspect() {
            if (inspectText == null) return;
            var any = Builds.Inspection.Rows.Count > 1;
            if (inspectChip.gameObject.activeSelf != any) inspectChip.gameObject.SetActive(any);
            var problems = Builds.Inspection.Problems;
            var text = problems == 0 ? "Legal" : problems + " to fix";
            if (inspectText.text != text) inspectText.text = text;
            inspectText.color = problems == 0 ? Theme.Success : Theme.Warning;
        }

        // V2 (build 89): the box round every part, in inches (across x front to back x height).
        private void UpdateSize() {
            if (Motion.Sandbox.Running || Game.SkillsGame.Active) return;
            var version = Motion.Dynamics.Version;
            if (version == sizedVersion || plasticFrame % 15 != 0) return;
            sizedVersion = version;
            var any = false;
            var box = new Bounds();
            foreach (var part in PartsManager.FindLoadedObjects()) {
                if (part == null || part.IsDeleted()) continue;
                foreach (var renderer in part.GetComponentsInChildren<Renderer>()) {
                    if (!renderer.enabled || renderer is ParticleSystemRenderer) continue;
                    if (any) box.Encapsulate(renderer.bounds);
                    else {
                        box = renderer.bounds;
                        any = true;
                    }
                }
            }
            sizeChip.gameObject.SetActive(any);
            if (!any) return;
            var s = box.size;
            string F(float v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            size.text = F(s.x) + " × " + F(s.z) + " × " + F(s.y) + " in";
            var over = s.x > 18.005f || s.y > 18.005f || s.z > 18.005f;
            size.color = over ? Theme.Warning : Theme.TextDim;
        }

        private void Update() {
            if (oldTitle != null) {
                var name = oldTitle.text.Trim();
                if (title.text != name) title.text = name;
                titleLayout.preferredWidth = Mathf.Min(title.preferredWidth, 240f);
            }
            if (oldWeight != null) {
                // "Total Weight: 9.41 lb" -> "9.41 lb" (the chip's tip says what it is).
                var w = oldWeight.text.Trim();
                var colon = w.LastIndexOf(':');
                if (colon >= 0) w = w.Substring(colon + 1);
                w = w.Replace("lbs", "lb").Trim();
                if (weight.text != w) weight.text = w;
            }
            if (++plasticFrame % 30 == 0) UpdatePlastic();
            UpdateSpaces();
            UpdateUnsaved();
            UpdateSize();
            if (plasticFrame % 15 == 7) UpdateInspect();

            // Clicking anywhere else closes the menu.
            var mouse = Mouse.current;
            if (openMenu != null && mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) {
                var point = mouse.position.ReadValue();
                var onMenu = RectTransformUtility.RectangleContainsScreenPoint(openMenu, point);
                var onButton = menuButtons.Values.Any(b => RectTransformUtility.RectangleContainsScreenPoint(b, point));
                if (!onMenu && !onButton) CloseMenu();
            }
            if (openMenu != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) CloseMenu();
        }
    }
}
