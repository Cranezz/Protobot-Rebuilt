using System;
using System.Collections.Generic;
using System.Linq;
using Protobot.InputEvents;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2: the tool rail on the left, in groups (arrange / shop / inspect), with each tool's key on its button and
    // a tooltip. It drives the original sidebar's toggles (now hidden), so tools switch exactly as before. The
    // active tool's settings show in the tool options bar beside it.
    public class ToolRail : MonoBehaviour {
        private class Tool {
            public string name, sidebarName, keyEvent, description;
            public int group;
            public Toggle sidebarToggle;
            public InputEvent input;
            public Image background, icon, marker;
            public TextMeshProUGUI keyLabel, nameLabel;
        }

        // V2 (build 176, the theme template): what each tool is called on the rail and its Lucide icon. The saw is
        // "Cut" to players (the user's ask); its name in code stays "Saw".
        private static readonly Dictionary<string, (string label, string icon)> Looks = new() {
            ["Transform"] = ("Transform", "mouse-pointer-2"), ["Move"] = ("Move", "move"), ["Paint"] = ("Color", "paintbrush"),
            ["Saw"] = ("Cut", "scissors"), ["Drill"] = ("Drill", "drill"), ["Bend"] = ("Bend", "bend"), ["Measure"] = ("Measure", "ruler"),
        };

        /// <summary>What players call a tool ("Cut" for the saw).</summary>
        public static string LabelOf(string tool) => Looks.TryGetValue(tool, out var look) ? look.label : tool;

        private static readonly (string name, string sidebar, string keyEvent, int group, string description)[] Tools = {
            ("Select", "Select Tool", "Enable Select Tool", 0, "Click parts to select them. Esc in any tool comes back here. Plastic pieces and imported parts can be edited from here."),
            ("Transform", "Transform Tool", "Enable Transform Tool", 0, "Move and turn parts with the arrows and rings. Snapping and local/global are in the options above."),
            ("Move", "Move Tool", "Enable Move Tool", 0, "Click a hole, then the hole it goes into. Or click a face, then the face it goes flat against."),
            ("Paint", "Color Tool", "Enable Color Tool", 0, "Click parts to paint them. Pick the color in the options above."),
            ("Saw", "Saw Tool", "Enable Saw Tool", 1, "Click a part to place a cut. Drag the plane or type its distance, then press Enter to cut."),
            ("Drill", "Drill Tool", "Enable Drill Tool", 1, "Click a hole to drill it out round, or the side of a standoff or HS shaft to drill a hole across it. Choose the bit size above."),
            ("Bend", "Bend Tool", "Enable Bend Tool", 1, "Bend HS shafts, standoffs, plates and the rubber link: click where it bends, then drag the blue ring (angle) and the green ring (which way). Enter bends it."),
            ("Measure", "Measure Tool", "Enable Measure Tool", 2, "Click two points, edges or holes to measure the distance between them."),
        };

        public static ToolRail Instance { get; private set; }
        private static readonly Dictionary<string, Action<RectTransform>> optionBuilders = new();

        private readonly List<Tool> tools = new();
        private RectTransform panel;
        private Transform oldSidebar;
        private Tool shown;
        private string currentName;

        /// <summary>The active tool's name ("Saw"), or null.</summary>
        public static string Current => Instance != null ? Instance.currentName : null;

        private static readonly Dictionary<string, Func<bool>> busyChecks = new();
        private bool busyLastFrame;
        private Placement placement;

        /// <summary>Lets a tool say it has something under way that Esc steps back (then Esc doesn't switch tools).</summary>
        public static void RegisterBusy(string tool, Func<bool> busy) => busyChecks[tool] = busy;

        /// <summary>Lets a tool fill the options bar while it's active.</summary>
        public static void RegisterOptions(string tool, Action<RectTransform> build) => optionBuilders[tool] = build;

        /// <summary>Rebuilds the options bar for the active tool (after its settings changed).</summary>
        public static void RefreshOptions() {
            if (Instance != null)
                Instance.shown = null;
        }

        public static void Create(RectTransform root) {
            Instance = Ui.Rect("Tool Rail", root).Fill().gameObject.AddComponent<ToolRail>();
            Instance.Build();
        }

        /// <summary>Switches to a tool by name (as its rail button does).</summary>
        public static void Select(string name) {
            if (name == "Select") name = "Transform";   // V2: no cursor tool
            var tool = Instance?.tools.FirstOrDefault(t => t.name == name);
            if (tool?.sidebarToggle != null)
                tool.sidebarToggle.isOn = true;
        }

        private void Build() {
            var buildCanvas = GameObject.Find("Build Canvas");
            oldSidebar = buildCanvas != null ? buildCanvas.transform.Find("Tools Sidebar") : null;
            var keybindings = FindObjectsByType<InputEvent>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            panel = Ui.Panel(transform, "Panel", Theme.Panel, Theme.RadiusPanel).rectTransform;
            panel.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Column(panel, 4f, new RectOffset(5, 5, 5, 5));
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            panel.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -60f), new Vector2(VTile + 10f, 0f));

            var group = -1;
            foreach (var def in Tools) {
                if (def.name == "Select") continue;   // V2: the cursor tool is gone: right-click a part for its menu
                var sidebarButton = oldSidebar != null ? oldSidebar.Find(def.sidebar) : null;
                if (sidebarButton == null)
                    continue;
                if (group != -1 && def.group != group)
                    Ui.Divider(panel).Size(-1, 1f);
                group = def.group;
                var tool = new Tool {
                    name = def.name, sidebarName = def.sidebar, keyEvent = def.keyEvent, group = def.group,
                    description = def.description,
                    sidebarToggle = sidebarButton.GetComponent<Toggle>(),
                    input = keybindings.FirstOrDefault(e => e.name == def.keyEvent),
                };
                BuildButton(tool, IconOf(sidebarButton, def.name));
                tools.Add(tool);
            }

            // The original sidebar stays (its toggles switch the tools) but out of sight.
            if (oldSidebar != null) {
                var group2 = oldSidebar.gameObject.GetOrAdd<CanvasGroup>();
                group2.alpha = 0f;
                group2.blocksRaycasts = false;
                group2.interactable = true;
            }
        }

        private const float VTile = 66f, HTile = 60f;

        /// <summary>The rail's right edge from the screen's left (canvas pixels): panels beside it start past this.</summary>
        public const float Right = 14f + VTile + 10f;

        private static Sprite IconOf(Transform sidebarButton, string name) {
            if (Looks.TryGetValue(name, out var look) && Theme.Icon(look.icon) is Sprite lucide)
                return lucide;
            if (name == "Measure" && Interface.Instance.measureIcon != null)
                return Interface.Instance.measureIcon;
            if (name == "Saw" && Interface.Instance.sawIcon != null)
                return Interface.Instance.sawIcon;
            if (name == "Select" && Interface.Instance.selectIcon != null)
                return Interface.Instance.selectIcon;
            var icon = sidebarButton.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.name.EndsWith("Icon"));
            return icon != null ? icon.sprite : null;
        }

        private void BuildButton(Tool tool, Sprite icon) {
            tool.background = Ui.Image(panel, tool.name, new Color(1f, 1f, 1f, 0f), Theme.Radius, true);
            tool.background.Size(VTile, HTile);
            var button = tool.background.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(() => {
                if (tool.sidebarToggle != null)
                    tool.sidebarToggle.isOn = true;
            });
            var hover = tool.background.gameObject.AddComponent<HoverTint>();
            hover.target = tool.background;

            tool.marker = Ui.Image(tool.background.transform, "Marker", Theme.Accent, 2f);
            tool.marker.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-6f, 0f), new Vector2(3f, 20f));

            tool.icon = Ui.Image(tool.background.transform, "Icon", Theme.TextDim);
            tool.icon.sprite = icon;
            tool.icon.preserveAspect = true;
            tool.icon.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -11f), new Vector2(24f, 24f));

            // The tool's name under its icon (a rail of bare icons was hard to read) and its key in the corner.
            tool.nameLabel = Ui.Text(tool.background.transform, "Name", LabelOf(tool.name), 12f, Theme.TextDim, Theme.SemiBold,
                TextAlignmentOptions.Bottom);
            tool.nameLabel.rectTransform.Fill(2, 0, 2, 8);
            tool.keyLabel = Ui.Text(tool.background.transform, "Key", "", 11f, Theme.TextFaint, Theme.SemiBold, TextAlignmentOptions.TopRight);
            tool.keyLabel.rectTransform.Fill(0, 5, 6, 0);
            Ui.Tip(tool.background, LabelOf(tool.name), null, tool.description);
        }

        private void LateUpdate() {
            if (placement == null) placement = FindFirstObjectByType<Placement>(FindObjectsInactive.Include);
            busyLastFrame = (placement != null && placement.placing) || Popup.IsOpen || PartsFlyout.IsOpen
                            || (currentName != null && busyChecks.TryGetValue(currentName, out var busy) && busy());
        }

        private void Update() {
            // Below the original top bar, wherever the screen size puts it.
            panel.anchoredPosition = new Vector2(14f, -(Layout.TopBarBottom + 14f));

            Tool active = null;
            foreach (var tool in tools) {
                var on = tool.sidebarToggle != null && tool.sidebarToggle.isOn;
                if (on) active = tool;
                tool.background.color = on ? Theme.Accent : new Color(1f, 1f, 1f, 0f);
                tool.icon.color = on ? Theme.OnAccent : Theme.TextDim;
                tool.nameLabel.color = on ? Theme.OnAccent : Theme.TextDim;
                tool.marker.enabled = false;
                var key = tool.input != null ? tool.input.GetCurrentKeybind() : "";
                if (tool.keyLabel.text != key) {
                    tool.keyLabel.text = key;
                    var tip = tool.background.GetComponent<TipSource>();
                    if (tip != null) tip.shortcut = key;
                }
                tool.keyLabel.color = on ? new Color(1f, 1f, 1f, 0.75f) : Theme.TextFaint;
                tool.background.GetComponent<HoverTint>().enabled = !on;
            }

            currentName = active?.name;
            // The app starts in the Transform tool (and comes back to it when no tool is on). V2: the Select tool
            // (cursor) was removed: its key or anything that switches to it lands on Transform.
            var selectOn = oldSidebar != null && oldSidebar.Find("Select Tool") is Transform selectButton && selectButton.GetComponent<Toggle>() is Toggle selectToggle && selectToggle.isOn;
            // V2 (build 166): the color tool is back on the rail (build 147 had taken it off).
            if ((active == null || selectOn) && Time.frameCount > 2 && tools.Any(t => t.name == "Transform")) {
                Select("Transform");
                return;
            }

            // Esc with nothing under way in the tool (no part being placed, no cut or measurement started, no menu
            // open) goes back to the Transform tool.
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !busyLastFrame && currentName != "Transform"
                && !TextInput.IsTyping && !TextInput.ShortcutsPaused) {
                Select("Transform");
            }
            if (active != shown) {
                if (shown != null && active != null && placement != null && placement.placing && active.name != "Move" && active.name != "Transform")
                    placement.StopPlacing();
                shown = active;
                if (active != null && optionBuilders.TryGetValue(active.name, out var build))
                    ToolOptions.Show(active.name, build);
                else
                    ToolOptions.Hide();
            }
        }
    }

    // Lightens an image while the mouse is over it.
    public class HoverTint : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler {
        public Image target;
        public Color hover = Theme.Hover;
        private bool over, tinted;
        private Color rest;

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => over = true;
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => over = false;

        // The colour it had before the mouse came is put back when the mouse leaves.
        private void LateUpdate() {
            if (target == null) return;
            if (over) {
                if (!tinted) rest = target.color;
                tinted = true;
                target.color = hover;
            }
            else Restore();
        }

        private void Restore() {
            if (tinted && target != null && target.color == hover) target.color = rest;
            tinted = false;
        }

        private void OnDisable() {
            over = false;
            Restore();
        }
    }
}
