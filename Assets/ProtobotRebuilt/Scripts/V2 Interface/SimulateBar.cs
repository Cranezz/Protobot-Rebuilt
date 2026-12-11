using System;
using System.Collections.Generic;
using Protobot.Motion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 91, the layout rework): the Simulate workspace's run bar, at the top middle of the 3D view while the
    // simulation runs (not in a game, which has its own): Stop (back to building), Pause / Run, Step (one physics step
    // while paused), Reset (start again from the build), the simulated time, and where the camera looks (follow the
    // robot, free, or a part you click). The Devices window docks on the right meanwhile (DevicesPanel).
    public class SimulateBar : MonoBehaviour {
        private RectTransform bar;
        private TextMeshProUGUI pauseLabel, clock;
        private Button step;
        private readonly List<(Sandbox.CameraMode mode, Image background, TextMeshProUGUI label)> views = new();
        private Sandbox counted;
        private float seconds;
        // Compact (the code window and the devices both docked leave a narrow view): no "Camera" label, short names.
        private bool compact;
        private TextMeshProUGUI cameraLabel;   // V2 (build 177): "Camera" before the switch
        private readonly List<(TextMeshProUGUI label, string full, string brief)> names = new();

        public static void Create(RectTransform root) {
            Ui.Rect("Simulate Bar", root).Fill().gameObject.AddComponent<SimulateBar>().Build();
        }

        private static bool Shown => Sandbox.Running && Sandbox.Instance != null && !Sandbox.Hosted && !Game.SkillsGame.Active;

        private void Build() {
            bar = Ui.Panel(transform, "Bar", Theme.Panel, Theme.RadiusPanel).rectTransform;
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -(TopBar.Height + 12f));
            bar.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Row(bar, 6f, new RectOffset(8, 8, 8, 8));
            var fit = bar.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // V2 (build 177, the approved design: Design/mockups/Simulate.png): a red Stop with its word, icon buttons with
            // Lucide icons, the clock over RUNNING / PAUSED, "Camera" and a segmented switch.
            var stop = Ui.Button(bar, "Stop", null, Sandbox.Stop, false, Theme.Radius);
            var danger = Theme.Danger;
            stop.targetGraphic.color = new Color(danger.r, danger.g, danger.b, 0.16f);
            var stopRow = Ui.Rect("Content", stop.transform).Fill();
            Ui.Row(stopRow, 8f, new RectOffset(14, 16, 0, 0), TextAnchor.MiddleCenter).childForceExpandWidth = false;
            var stopIcon = Ui.Image(stopRow, "Icon", danger);
            stopIcon.sprite = Theme.Icon("square");
            stopIcon.raycastTarget = false;
            stopIcon.Size(15f, 15f);
            var stopText = Ui.Text(stopRow, "Label", "Stop", 15f, danger, Theme.SemiBold);
            stopText.raycastTarget = false;
            stopText.Size(36f, 30f);
            stop.Size(88f, 40f);
            Ui.Tip(stop, "Stop", "Esc");
            var pause = IconButton("Pause", () => {
                if (Sandbox.Instance != null) Sandbox.Instance.SetPaused(!Sandbox.Instance.Paused);
            }, "pause");
            pauseIcon = pause.transform.Find("Icon").GetComponent<Image>();
            Ui.Tip(pause, "Pause / run");
            step = IconButton("Step", () => Sandbox.Instance?.StepOnce(), "step-forward");
            Ui.Tip(step, "Step", Tools.Keybinds.Label("StepFrame"));
            var reset = IconButton("Reset", Sandbox.Reset, "rotate-ccw");
            Ui.Tip(reset, "Start again");

            var clockBox = Ui.Rect("Clock", bar);
            Ui.Column(clockBox, -2f).childAlignment = TextAnchor.MiddleCenter;
            clockBox.Size(78f, 40f);
            clock = Ui.Text(clockBox, "Time", "0:00.0", 17f, Theme.Text, Theme.Bold, TextAlignmentOptions.Center);
            clock.Size(-1, 22f);
            runState = Ui.Text(clockBox, "State", "RUNNING", 10.5f, Theme.Success, Theme.Bold, TextAlignmentOptions.Center);
            runState.characterSpacing = 3f;
            runState.Size(-1, 14f);
            cameraLabel = Ui.Text(bar, "Camera word", "Camera", 14f, Theme.TextFaint);
            cameraLabel.Size(56f, 34f);

            // The camera: one segmented control.
            var group = Ui.Panel(bar, "Camera", Theme.Field, 8f);
            group.transform.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Row((RectTransform)group.transform, 2f, new RectOffset(3, 3, 3, 3));
            var groupFit = group.gameObject.AddComponent<ContentSizeFitter>();
            groupFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var groupHeight = group.gameObject.AddComponent<LayoutElement>();
            groupHeight.preferredHeight = 40f;
            groupHeight.layoutPriority = 1;
            cameraGroup = (RectTransform)group.transform;
            View(Sandbox.CameraMode.Robot, "Follow robot", "Follow");
            View(Sandbox.CameraMode.Free, "Free camera", "Free");
            View(Sandbox.CameraMode.Part, "On a part", "Part");
            bar.gameObject.SetActive(false);
        }

        private RectTransform cameraGroup;

        private Image pauseIcon;
        private TextMeshProUGUI runState;
        private bool pauseDrawnPaused;

        // V2 (build 177): a 40 px square button with a Lucide icon, clear until hovered.
        private Button IconButton(string name, Action action, string icon) {
            var button = Ui.Button(bar, name, null, () => action(), false, Theme.Radius);
            button.targetGraphic.color = new Color(Theme.Hover.r, Theme.Hover.g, Theme.Hover.b, 0f);
            var tint = button.gameObject.AddComponent<HoverTint>();
            tint.target = (Image)button.targetGraphic;
            tint.hover = Theme.Hover;
            button.Size(40f, 40f);
            var glyph = Ui.Image(button.transform, "Icon", Theme.Text);
            glyph.sprite = Theme.Icon(icon);
            glyph.raycastTarget = false;
            glyph.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(19f, 19f));
            return button;
        }

        private void View(Sandbox.CameraMode mode, string label, string brief) {
            var button = Ui.Button(cameraGroup, label, label, () => Sandbox.Instance?.SetCamera(mode), false, 6f, 13f);
            button.transition = Selectable.Transition.None;
            button.Size(-1, 32f);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            views.Add((mode, (Image)button.targetGraphic, text));
            names.Add((text, label, brief));
        }

        private RectTransform cube;

        // How far the view cube's left edge is from the screen's right (canvas units): the bar keeps clear of it.
        private float CubeInset(float width) {
            if (cube == null) {
                var canvas = GameObject.Find("Build Canvas");
                cube = canvas != null ? canvas.transform.Find("Camera Options/Orbit Button") as RectTransform : null;
            }
            if (cube == null || !cube.gameObject.activeInHierarchy) return 0f;
            var corners = new Vector3[4];
            cube.GetWorldCorners(corners);
            var scale = Mathf.Max(transform.lossyScale.x, 0.0001f);
            return Mathf.Max(0f, width - corners[0].x / scale + 12f);
        }

        private void SetCompact(bool value) {
            if (compact == value) return;
            compact = value;
            foreach (var (label, full, brief) in names) label.text = value ? brief : full;
            if (cameraLabel != null) cameraLabel.gameObject.SetActive(!value);
        }

        private void Update() {
            var shown = Shown;
            if (bar.gameObject.activeSelf != shown) bar.gameObject.SetActive(shown);
            if (!shown) {
                counted = null;
                return;
            }
            // In the middle of the view left between the docked code window and devices, compact when that's narrow,
            // and drawn over the docked windows.
            var width = ((RectTransform)transform).rect.width;
            var left = RobotCode.CodePanel.DockedWidth;
            var right = Mathf.Max(Devices.DevicesPanel.DockedWidth, CubeInset(width));
            var room = width - left - right - 24f;
            if (!compact && bar.rect.width > room) SetCompact(true);
            else if (compact && bar.rect.width + 170f < room) SetCompact(false);
            var x = (left - right) / 2f;
            if (!Mathf.Approximately(bar.anchoredPosition.x, x)) bar.anchoredPosition = new Vector2(x, bar.anchoredPosition.y);
            var parent = transform.parent;
            foreach (var name in new[] { "Code Panel", "Devices Panel" }) {
                var panel = parent.Find(name);
                if (panel != null && panel.GetSiblingIndex() > transform.GetSiblingIndex())
                    transform.SetSiblingIndex(panel.GetSiblingIndex());
            }
            var sandbox = Sandbox.Instance;
            if (sandbox != counted) {   // started (or Reset)
                counted = sandbox;
                seconds = 0f;
            }
            if (!sandbox.Paused) seconds += Time.deltaTime;
            var text = Mathf.FloorToInt(seconds / 60f) + ":" + (seconds % 60f).ToString("00.0", System.Globalization.CultureInfo.InvariantCulture);
            if (clock.text != text) clock.text = text;
            if (pauseDrawnPaused != sandbox.Paused) {
                pauseDrawnPaused = sandbox.Paused;
                pauseIcon.sprite = Theme.Icon(sandbox.Paused ? "play" : "pause");
                runState.text = sandbox.Paused ? "PAUSED" : "RUNNING";
                runState.color = sandbox.Paused ? Theme.Warning : Theme.Success;
            }
            step.interactable = sandbox.Paused;
            foreach (var (mode, background, label) in views) {
                var on = sandbox.View == mode || (mode == Sandbox.CameraMode.Part && sandbox.Picking);
                if (mode == Sandbox.CameraMode.Free && sandbox.Picking) on = false;
                background.color = on ? Theme.Hover : new Color(0f, 0f, 0f, 0f);   // V2 (build 177): as the design
                label.color = on ? Theme.Text : Theme.TextDim;
                label.font = on ? Theme.SemiBold : Theme.Medium;
            }
        }
    }
}
