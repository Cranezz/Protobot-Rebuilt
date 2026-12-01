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
            Ui.Row(bar, 6f, new RectOffset(7, 7, 7, 7));
            var fit = bar.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // V2 (polish): square icon buttons, the clock, one segmented camera switch.
            var stop = IconButton("Stop", Sandbox.Stop, new Color(0.78f, 0.22f, 0.2f, 1f), (g, c) =>
                g.Quad(new Vector2(-6f, -6f), new Vector2(6f, -6f), new Vector2(6f, 6f), new Vector2(-6f, 6f), c));
            Ui.Tip(stop, "Stop", "Esc");
            var pause = IconButton("Pause", () => {
                if (Sandbox.Instance != null) Sandbox.Instance.SetPaused(!Sandbox.Instance.Paused);
            }, Theme.PanelRaised, DrawPause);
            pauseShape = pause.GetComponentInChildren<ShapeGraphic>();
            Ui.Tip(pause, "Pause / run");
            step = IconButton("Step", () => Sandbox.Instance?.StepOnce(), Theme.PanelRaised, (g, c) => {
                g.Triangle(new Vector2(-6f, -6f), new Vector2(-6f, 6f), new Vector2(3f, 0f), c);
                g.Quad(new Vector2(4f, -6f), new Vector2(6.5f, -6f), new Vector2(6.5f, 6f), new Vector2(4f, 6f), c);
            });
            Ui.Tip(step, "Step", Tools.Keybinds.Label("StepFrame"));
            var reset = IconButton("Reset", Sandbox.Reset, Theme.PanelRaised, (g, c) => {
                var pts = new List<Vector2>();
                for (var i = 0; i <= 14; i++) {
                    var a = Mathf.Deg2Rad * (60f + i * 20f);
                    pts.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6.5f);
                }
                g.Polyline(pts, c, 2f);
                var end = pts[^1];
                g.Triangle(end + new Vector2(-4.5f, 1.5f), end + new Vector2(3.5f, 3.5f), end + new Vector2(0.5f, -4f), c);
            });
            Ui.Tip(reset, "Start again");

            clock = Ui.Text(bar, "Clock", "0:00.0", Theme.FontBody, Theme.Text, Theme.Medium, TextAlignmentOptions.Center);
            clock.Size(72f, 34f);

            // The camera: one segmented control.
            var group = Ui.Panel(bar, "Camera", Theme.Field, 8f);
            group.transform.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Row((RectTransform)group.transform, 2f, new RectOffset(3, 3, 3, 3));
            var groupFit = group.gameObject.AddComponent<ContentSizeFitter>();
            groupFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var groupHeight = group.gameObject.AddComponent<LayoutElement>();
            groupHeight.preferredHeight = 34f;
            groupHeight.layoutPriority = 1;
            cameraGroup = (RectTransform)group.transform;
            View(Sandbox.CameraMode.Robot, "Follow robot", "Follow");
            View(Sandbox.CameraMode.Free, "Free camera", "Free");
            View(Sandbox.CameraMode.Part, "On a part", "Part");
            bar.gameObject.SetActive(false);
        }

        private RectTransform cameraGroup;
        private ShapeGraphic pauseShape;
        private bool pauseDrawnPaused;

        // A 34 px square button with a drawn icon (white on its color).
        private Button IconButton(string name, Action action, Color color, Action<ShapeGraphic, Color> draw) {
            var button = Ui.Button(bar, name, "", () => action(), false, 7f, Theme.FontSmall);
            ((Image)button.targetGraphic).color = color;
            button.Size(34f, 34f);
            foreach (var t in button.GetComponentsInChildren<TextMeshProUGUI>()) t.gameObject.SetActive(false);
            var holder = Ui.Rect("Icon", button.transform);
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0.5f);
            holder.sizeDelta = Vector2.zero;
            var shape = ShapeGraphic.Create(holder);
            shape.rectTransform.anchorMin = shape.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            shape.rectTransform.sizeDelta = new Vector2(20f, 20f);
            draw(shape, Color.white);
            return button;
        }

        private void DrawPause(ShapeGraphic g, Color c) {
            g.Clear();
            if (pauseDrawnPaused)
                g.Triangle(new Vector2(-4.5f, -7f), new Vector2(-4.5f, 7f), new Vector2(7f, 0f), c);
            else {
                g.Quad(new Vector2(-6f, -6.5f), new Vector2(-2f, -6.5f), new Vector2(-2f, 6.5f), new Vector2(-6f, 6.5f), c);
                g.Quad(new Vector2(2f, -6.5f), new Vector2(6f, -6.5f), new Vector2(6f, 6.5f), new Vector2(2f, 6.5f), c);
            }
        }

        private void View(Sandbox.CameraMode mode, string label, string brief) {
            var button = Ui.Button(cameraGroup, label, label, () => Sandbox.Instance?.SetCamera(mode), false, 6f, 13f);
            button.transition = Selectable.Transition.None;
            button.Size(-1, 28f);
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
                DrawPause(pauseShape, Color.white);
            }
            step.interactable = sandbox.Paused;
            foreach (var (mode, background, label) in views) {
                var on = sandbox.View == mode || (mode == Sandbox.CameraMode.Part && sandbox.Picking);
                if (mode == Sandbox.CameraMode.Free && sandbox.Picking) on = false;
                background.color = on ? Theme.Accent : new Color(0f, 0f, 0f, 0f);
                label.color = on ? Color.white : Theme.TextDim;
            }
        }
    }
}
