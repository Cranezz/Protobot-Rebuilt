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
        private TextMeshProUGUI cameraLabel;
        private readonly List<(TextMeshProUGUI label, string full, string brief)> names = new();

        public static void Create(RectTransform root) {
            Ui.Rect("Simulate Bar", root).Fill().gameObject.AddComponent<SimulateBar>().Build();
        }

        private static bool Shown => Sandbox.Running && Sandbox.Instance != null && !Sandbox.Hosted && !Game.SkillsGame.Active;

        private void Build() {
            bar = Ui.Panel(transform, "Bar", Theme.Panel, 10f).rectTransform;
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -(TopBar.Height + 12f));
            bar.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Row(bar, 6f, new RectOffset(8, 8, 6, 6));
            var fit = bar.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var stop = Ui.Button(bar, "Stop", "Stop", Sandbox.Stop, true, 7f, Theme.FontSmall);
            ((Image)stop.targetGraphic).color = new Color(0.72f, 0.2f, 0.18f, 1f);
            stop.Size(-1, 34f);
            Ui.Tip(stop, "Stop", "Esc", "Back to building: the build is as it was before you pressed Simulate.");
            var pause = Ui.Button(bar, "Pause", "Pause", () => {
                if (Sandbox.Instance != null) Sandbox.Instance.SetPaused(!Sandbox.Instance.Paused);
            }, false, 7f, Theme.FontSmall);
            pause.Size(64f, 34f);
            pauseLabel = pause.GetComponentInChildren<TextMeshProUGUI>();
            Ui.Tip(pause, "Pause", null, "Stops time; Step then moves it one physics step.");
            step = Ui.Button(bar, "Step", "Step", () => Sandbox.Instance?.StepOnce(), false, 7f, Theme.FontSmall);
            step.Size(-1, 34f);
            Ui.Tip(step, "Step", Tools.Keybinds.Label("StepFrame"), "While paused: one physics step (1/240 s).");
            var reset = Ui.Button(bar, "Reset", "Reset", Sandbox.Reset, false, 7f, Theme.FontSmall);
            reset.Size(-1, 34f);
            Ui.Tip(reset, "Reset", null, "Starts the simulation again from the build.");

            Ui.Divider(bar, true).Size(1f, 22f);
            clock = Ui.Text(bar, "Clock", "0:00.0", Theme.FontBody, Theme.Text, Theme.Medium, TextAlignmentOptions.Center);
            clock.Size(70f, 34f);
            Ui.Tip(clock, "Simulated time", null, "Time inside the simulation (it stops while paused).");
            Ui.Divider(bar, true).Size(1f, 22f);

            cameraLabel = Ui.Text(bar, "Camera", "Camera", 13f, Theme.TextDim);
            cameraLabel.Size(-1, 34f);
            View(Sandbox.CameraMode.Robot, "Follow robot", "Follow", "The camera follows the robot; orbit and zoom round it.");
            View(Sandbox.CameraMode.Free, "Free", "Free", "The camera stays put: orbit, pan and zoom freely.");
            View(Sandbox.CameraMode.Part, "On a part", "Part", "Click a part or a game piece: the camera stays on it.");
            bar.gameObject.SetActive(false);
        }

        private void View(Sandbox.CameraMode mode, string label, string brief, string tip) {
            var button = Ui.Button(bar, label, label, () => Sandbox.Instance?.SetCamera(mode), false, 7f, 13f);
            button.transition = Selectable.Transition.None;
            button.Size(-1, 30f);
            Ui.Tip(button, "Camera: " + label, null, tip);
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
            cameraLabel.gameObject.SetActive(!value);
            foreach (var (label, full, brief) in names) label.text = value ? brief : full;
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
            var pauseText = sandbox.Paused ? "Run" : "Pause";
            if (pauseLabel.text != pauseText) pauseLabel.text = pauseText;
            step.interactable = sandbox.Paused;
            foreach (var (mode, background, label) in views) {
                var on = sandbox.View == mode || (mode == Sandbox.CameraMode.Part && sandbox.Picking);
                if (mode == Sandbox.CameraMode.Free && sandbox.Picking) on = false;
                background.color = on ? Theme.Accent : Theme.PanelRaised;
                label.color = on ? Color.white : Theme.TextDim;
            }
        }
    }
}
