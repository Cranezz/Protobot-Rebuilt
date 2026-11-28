using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Protobot.GraphicsQuality;
using Protobot.Interface;
using Protobot.Online;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Protobot.Game {
    // V2 (build 90, the layout rework): the Play workspace's page, in place of the small "Play a game" window. It looks
    // like the Multiplayer screen and the home menu (the blurred field picture, glass, a menu down the left): Driver
    // Skills, Programming Skills and Match Practice open on the right with a picture of the robot, the time, its best
    // and the field detail; Replays lists the newest runs; Multiplayer, Events and Leaderboard go to those screens.
    // It sits under the top bar, over the build (the 3D view isn't drawn while it's open). Esc or another workspace
    // closes it.
    public class PlayPage : MonoBehaviour {
        private static PlayPage open;
        public static bool IsOpen => open != null;

        private enum Section { Skills, Programming, Match, Replays }

        private const string SectionKey = "V2.Play.Section";
        private static readonly Color Dim = new(1f, 1f, 1f, 0.7f);
        private static readonly Color Faint = new(1f, 1f, 1f, 0.5f);
        // The robot's picture is drawn on this (opaque, so the render's edges blend into its frame).
        private static readonly Color Stage = new(0.105f, 0.115f, 0.135f, 1f);

        private GameDefinition[] games;
        private bool light;
        private Section section;
        private RectTransform nav, card;
        private RenderTexture portrait;
        private string buildName, robotName, problem;
        private int parts;

        public static void Open() {
            if (SkillsGame.Active || open != null) return;
            var games = GameDefinition.All();
            if (games.Length == 0) {
                Interface.Interface.Say("No game is installed (Tools > Protobot > Build Game Definitions)", false);
                return;
            }
            var root = Ui.Rect("Play Page", Interface.Interface.Root).Fill(0, TopBar.Height, 0, 0);
            // Over the tool rail and parts list, under tooltips, dialogs and the top bar's menus.
            var tooltip = root.parent.Find("Tooltip");
            if (tooltip != null) root.SetSiblingIndex(tooltip.GetSiblingIndex());
            else root.SetAsLastSibling();
            var blocker = root.gameObject.AddComponent<Image>();
            blocker.color = new Color(0.05f, 0.06f, 0.07f, 1f);
            blocker.raycastTarget = true;
            open = root.gameObject.AddComponent<PlayPage>();
            open.games = games;
            open.light = GraphicsSettingsManager.Current != null && GraphicsSettingsManager.Current.preset <= GraphicsPreset.Low;
            open.section = (Section)Mathf.Clamp(PlayerPrefs.GetInt(SectionKey, 0), 0, 3);
            open.Measure();
            open.portrait = RobotPortrait();   // before the 3D view is hidden
            open.Build();
            ViewHider.Set(open, true);
        }

        public static void Close() {
            if (open == null) return;
            Destroy(open.gameObject);
            open = null;
        }

        private void OnDestroy() {
            ViewHider.Set(this, false);
            if (portrait != null) {
                portrait.Release();
                Destroy(portrait);
            }
            if (open == this) open = null;
        }

        private void Update() {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && Dialog.OpenCount == 0 && !Popup.IsOpen)
                Close();
        }

        private GameDefinition Game => games[0];

        private void Measure() {
            var manager = FindAnyObjectByType<Builds.BuildsManager>();
            var saved = manager != null && !string.IsNullOrEmpty(manager.buildPath);
            buildName = saved ? Path.GetFileNameWithoutExtension(manager.buildPath) : "Untitled";
            robotName = saved ? buildName : "This build (not saved yet)";
            parts = FindObjectsByType<SavedObject>(FindObjectsSortMode.None).Count(s => s.gameObject.activeInHierarchy && !s.gameObject.IsDeleted());
            problem = SkillsGame.RobotProblem();
        }

        // ------------------------------------------------------------------ the page

        private void Build() {
            // The picture, blurred and slowly drifting, darker on the left where the menu is (as Multiplayer).
            var holder = Ui.Rect("Background", transform).Fill();
            holder.gameObject.AddComponent<RectMask2D>();
            var background = Ui.Rect("Picture", holder).gameObject.AddComponent<RawImage>();
            background.raycastTarget = false;
            var picture = Backgrounds.Blurred();
            background.texture = picture;
            var fit = background.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = picture != null ? (float)picture.width / picture.height : 16f / 9f;
            background.gameObject.AddComponent<BackgroundDrift>();
            var shade = Ui.Rect("Shade", transform).Fill().gameObject.AddComponent<RawImage>();
            shade.texture = Backgrounds.Shade();
            shade.raycastTarget = false;

            var left = Ui.Rect("Menu", transform);
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0f, 1f);
            left.pivot = new Vector2(0f, 1f);
            left.offsetMin = new Vector2(56f, 56f);
            left.offsetMax = new Vector2(56f + 300f, -44f);
            Ui.Column(left, 10f);
            Ui.Text(left, "Title", "Play", 46f, Color.white, Theme.Medium).Size(-1, 58f);
            Ui.Text(left, "Sub", Game.program + " " + Game.title + " · " + Game.season, Theme.FontBody, Dim).Size(-1, 26f);
            Ui.Rect("Gap", left).Size(-1, 22f);
            nav = Ui.Rect("Pages", left);
            Ui.Column(nav, 8f);

            card = OnlineWindow.GlassPanel(transform, "Card").rectTransform;
            card.anchorMin = new Vector2(0f, 0f);
            card.anchorMax = new Vector2(1f, 1f);
            card.offsetMin = new Vector2(56f + 300f + 40f, 56f);
            card.offsetMax = new Vector2(-56f, -44f);
            Show(section);
        }

        private void Show(Section next) {
            section = next;
            PlayerPrefs.SetInt(SectionKey, (int)next);
            foreach (Transform child in nav) Destroy(child.gameObject);
            foreach (Transform child in card) Destroy(child.gameObject);

            NavButton("Driver Skills", section == Section.Skills, () => Show(Section.Skills));
            NavButton("Programming Skills", section == Section.Programming, () => Show(Section.Programming));
            NavButton("Match Practice", section == Section.Match, () => Show(Section.Match));
            NavButton("Replays", section == Section.Replays, () => Show(Section.Replays));
            Ui.Rect("Gap", nav).Size(-1, 26f);
            NavButton("Multiplayer", false, () => { Close(); OnlineWindow.Open(); });
            NavButton("Events", false, () => { Close(); OnlineWindow.OpenPage(OnlineScreen.Page.Events); });
            NavButton("Leaderboard", false, () => { Close(); OnlineWindow.OpenLeaderboard(); });

            var content = Ui.Rect("Content", card).Fill(32, 28, 32, 28);
            Ui.Column(content, 10f);
            if (section == Section.Replays) ReplaysPage(content);
            else ModePage(content);
        }

        // The Multiplayer screen's menu buttons.
        private void NavButton(string label, bool selected, Action click) {
            var button = Ui.Button(nav, label, label, click, false, 10f, Theme.FontTitle);
            button.Size(-1, 50f);
            ((Image)button.targetGraphic).color = selected ? new Color(0.157f, 0.522f, 0.957f, 0.42f) : new Color(1f, 1f, 1f, 0.06f);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.color = selected ? Color.white : new Color(1f, 1f, 1f, 0.85f);
            var layout = button.GetComponent<HorizontalLayoutGroup>();
            if (layout != null) {
                layout.padding = new RectOffset(18, 12, 0, 0);
                layout.childAlignment = TextAnchor.MiddleLeft;
            }
            if (selected) {
                var bar = Ui.Image(button.transform, "Bar", Theme.Accent, 2f);
                bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                bar.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 26f));
            }
        }

        // ------------------------------------------------------------------ a mode

        private void ModePage(RectTransform content) {
            var (title, line, time, suffix, mode) = section switch {
                Section.Programming => ("Programming Skills", "One minute and nobody at the controls: the robot's program does the driving.", "1:00", ".Programming", SkillsGame.Mode.Programming),
                Section.Match => ("Match Practice", "A match on your own: 15 seconds of autonomous, then 1:45 of driving from your Alliance's side.", "0:15 + 1:45", ".Match", SkillsGame.Mode.Match),
                _ => ("Driver Skills", "One minute on the skills field. You drive, and your best run counts on the leaderboard.", "1:00", "", SkillsGame.Mode.Skills),
            };
            Ui.Text(content, "Heading", title, 28f, Color.white, Theme.Medium).Size(-1, 38f);
            var sub = Ui.Text(content, "Line", line, Theme.FontBody, Dim);
            sub.textWrappingMode = TextWrappingModes.Normal;
            sub.Size(-1, 26f);
            Ui.Rect("Gap", content).Size(-1, 8f);

            // The robot, and what this run is.
            var middle = Ui.Rect("Middle", content);
            var row = Ui.Row(middle, 24f);
            row.childForceExpandHeight = true;
            middle.Size(-1, 380f);
            middle.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;

            var frame = Ui.Image(middle, "Robot", Stage, 12f);
            frame.Size(-1, -1, 1f);
            if (portrait != null) {
                var image = Ui.Rect("Picture", frame.transform).gameObject.AddComponent<RawImage>();
                image.texture = portrait;
                image.raycastTarget = false;
                var aspect = image.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio = (float)portrait.width / portrait.height;
            }

            var facts = Ui.Rect("Facts", middle);
            Ui.Column(facts, 6f);
            facts.Size(380f, -1f, 0f);
            Fact(facts, "Robot", robotName);
            Fact(facts, "Parts", parts.ToString(CultureInfo.InvariantCulture));
            Fact(facts, "Time", time);
            var best = PlayerPrefs.GetInt($"V2.Game.Best.{Game.title}.{buildName}{suffix}", 0);
            Fact(facts, "Best", best > 0 ? best + " points" : "No runs yet");
            Ui.Rect("Gap", facts).Size(-1, 8f);
            Ui.Text(facts, "Field Label", "Field", 13f, Faint).Size(-1, 20f);
            var detail = Ui.Rect("Field", facts);
            var detailRow = Ui.Row(detail, 6f);
            detailRow.childForceExpandWidth = true;
            detail.Size(-1, 36f);
            Pill(detail, "Full detail", !light, () => { light = false; Show(section); });
            Pill(detail, "Light", light, () => { light = true; Show(section); });
            var note = Ui.Text(facts, "Field Note", light ? "A fifth of the triangles, for laptops and older graphics cards." : "Every part of the field as VEX made it.", 13f, Faint);
            note.textWrappingMode = TextWrappingModes.Normal;
            note.Size(-1, 36f);

            if (problem != null) {
                var warning = Ui.Text(content, "Problem", problem, Theme.FontSmall, Theme.Warning);
                warning.textWrappingMode = TextWrappingModes.Normal;
                warning.Size(-1, 24f);
            }

            var bottom = Ui.Rect("Bottom", content);
            Ui.Row(bottom, 10f);
            bottom.Size(-1, 48f);
            var other = Ui.Button(bottom, "Other Robot", "Open another robot…", () => {
                Close();
                FindAnyObjectByType<Builds.BuildsManager>()?.OpenBuild();
            }, false, 10f, Theme.FontBody);
            ((Image)other.targetGraphic).color = new Color(1f, 1f, 1f, 0.08f);
            other.Size(-1, 48f);
            Ui.Rect("Space", bottom).Size(-1, -1, 1f);
            var go = Ui.Button(bottom, "Start", "Set up the field", () => Start(mode), true, 10f, Theme.FontTitle);
            go.Size(220f, 48f);
            go.interactable = problem == null;
        }

        private static void Fact(RectTransform parent, string label, string value) {
            var row = Ui.Image(parent, label, OnlineWindow.GlassRow, 8f);
            Ui.Row(row.rectTransform, 10f, new RectOffset(14, 14, 0, 0));
            row.Size(-1, 40f);
            Ui.Text(row.transform, "Label", label, Theme.FontSmall, Faint).Size(70f, 40f);
            Ui.Text(row.transform, "Value", value, Theme.FontBody, Color.white, Theme.Medium).Size(-1, 40f, 1f);
        }

        private static void Pill(RectTransform parent, string label, bool on, Action click) {
            var button = Ui.Button(parent, label, label, click, false, 8f, Theme.FontSmall);
            ((Image)button.targetGraphic).color = on ? new Color(0.157f, 0.522f, 0.957f, 0.42f) : new Color(1f, 1f, 1f, 0.06f);
            button.GetComponentInChildren<TextMeshProUGUI>().color = on ? Color.white : Dim;
            button.Size(-1, 36f, 1f);
        }

        private void Start(SkillsGame.Mode mode) {
            var lightField = light;
            Close();
            SkillsGame.Open(Game, lightField, mode);
        }

        // ------------------------------------------------------------------ replays

        private void ReplaysPage(RectTransform content) {
            Ui.Text(content, "Heading", "Replays", 28f, Color.white, Theme.Medium).Size(-1, 38f);
            Ui.Text(content, "Line", "Every skills run and practice match is saved here. The newest 30 are kept.", Theme.FontBody, Dim).Size(-1, 26f);
            Ui.Rect("Gap", content).Size(-1, 8f);
            var files = ReplayFiles();
            if (files.Length == 0)
                Ui.Text(content, "None", "Nothing yet. Play a run and it shows up here.", Theme.FontBody, Faint).Size(-1, 40f);
            foreach (var file in files.Take(8)) {
                var (score, robot, when) = Describe(file);
                var path = file.FullName;
                var row = Ui.Image(content, file.Name, OnlineWindow.GlassRow, 8f);
                Ui.Row(row.rectTransform, 14f, new RectOffset(16, 10, 0, 0));
                row.Size(-1, 52f);
                var points = Ui.Text(row.transform, "Score", score, 22f, Color.white, Theme.Medium, TextAlignmentOptions.MidlineRight);
                points.Size(56f, 52f);
                Ui.Text(row.transform, "Robot", robot, Theme.FontBody, Color.white).Size(-1, 52f, 1f);
                Ui.Text(row.transform, "When", when, Theme.FontSmall, Faint, null, TextAlignmentOptions.MidlineRight).Size(170f, 52f);
                var watch = Ui.Button(row.transform, "Watch", "Watch", () => { Close(); Replays.OpenPath(path); }, false, 8f, Theme.FontSmall);
                ((Image)watch.targetGraphic).color = new Color(1f, 1f, 1f, 0.1f);
                watch.Size(-1, 34f);
            }
            Ui.Rect("Space", content).gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            var bottom = Ui.Rect("Bottom", content);
            Ui.Row(bottom, 10f);
            bottom.Size(-1, 44f);
            var file2 = Ui.Button(bottom, "Open File", "Open a replay file…", () => { Close(); Replays.OpenFile(); }, false, 10f, Theme.FontBody);
            ((Image)file2.targetGraphic).color = new Color(1f, 1f, 1f, 0.08f);
            file2.Size(-1, 44f);
            var folder = Ui.Button(bottom, "Folder", "Show the folder", () => {
                Directory.CreateDirectory(Replays.Folder);
                Application.OpenURL("file:///" + Replays.Folder.Replace('\\', '/'));
            }, false, 10f, Theme.FontBody);
            ((Image)folder.targetGraphic).color = new Color(1f, 1f, 1f, 0.08f);
            folder.Size(-1, 44f);
        }

        private static FileInfo[] ReplayFiles() {
            try {
                if (!Directory.Exists(Replays.Folder)) return new FileInfo[0];
                return new DirectoryInfo(Replays.Folder).GetFiles("*." + Replays.Extension).OrderByDescending(f => f.LastWriteTimeUtc).ToArray();
            }
            catch {
                return new FileInfo[0];
            }
        }

        // Saved as "yyyy-MM-dd HH-mm-ss <robot> <score>.pbr" (Replays.Save): read from the name, not the file.
        private static (string score, string robot, string when) Describe(FileInfo file) {
            var name = Path.GetFileNameWithoutExtension(file.Name);
            var at = file.LastWriteTime;
            string score = "", robot = name;
            if (name.Length > 20 && DateTime.TryParseExact(name.Substring(0, 19), "yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var named)) {
                at = named;
                var rest = name.Substring(20);
                var space = rest.LastIndexOf(' ');
                if (space > 0 && int.TryParse(rest.Substring(space + 1), out var points)) {
                    score = points.ToString(CultureInfo.InvariantCulture);
                    robot = rest.Substring(0, space);
                }
                else robot = rest;
            }
            var day = at.Date == DateTime.Today ? "Today" : at.Date == DateTime.Today.AddDays(-1) ? "Yesterday" : at.ToString("MMM d", CultureInfo.InvariantCulture);
            return (score, robot, day + ", " + at.ToString("h:mm tt", CultureInfo.InvariantCulture));
        }

        // ------------------------------------------------------------------ the robot's picture

        // The robot from its front right, a little above, on the picture frame's color: the main camera is turned onto it
        // for one render and put back.
        private static RenderTexture RobotPortrait() {
            var camera = Camera.main;
            if (camera == null) return null;
            var any = false;
            var box = new Bounds();
            foreach (var part in PartsManager.FindLoadedObjects()) {
                if (part == null || part.IsDeleted()) continue;
                foreach (var r in part.GetComponentsInChildren<Renderer>()) {
                    if (!r.enabled || r is ParticleSystemRenderer) continue;
                    if (any) box.Encapsulate(r.bounds);
                    else { box = r.bounds; any = true; }
                }
            }
            if (!any) return null;
            var texture = new RenderTexture(1200, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Robot portrait" };
            var data = camera.GetUniversalAdditionalCameraData();
            var stack = data != null ? new List<Camera>(data.cameraStack) : null;
            var mask = camera.cullingMask;
            var flags = camera.clearFlags;
            var color = camera.backgroundColor;
            var post = data != null && data.renderPostProcessing;
            var position = camera.transform.position;
            var rotation = camera.transform.rotation;
            var ortho = camera.orthographic;
            var far = camera.farClipPlane;
            var projection = camera.projectionMatrix;
            try {
                data?.cameraStack.Clear();
                camera.cullingMask = mask & ~((1 << 2) | (1 << 5) | (1 << 8) | (1 << 9) | (1 << 10) | (1 << 11));
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Stage;
                if (data != null) data.renderPostProcessing = false;
                camera.orthographic = false;
                var radius = Mathf.Max(box.extents.magnitude, 1f);
                // A long lens (30°) like a product photo; the robot fits the picture's height.
                const float lens = 30f;
                var distance = radius / Mathf.Sin(lens * 0.5f * Mathf.Deg2Rad) * 0.9f;
                var from = new Vector3(0.8f, 0.6f, 1f).normalized;   // the build's front is +Z: front right, from above
                camera.transform.position = box.center + from * distance;
                camera.transform.LookAt(box.center);
                camera.farClipPlane = Mathf.Max(far, distance + radius * 2f);
                camera.targetTexture = texture;
                // The projection switcher gives the camera its own matrix (the screen's shape): set one for the
                // picture's shape, or it comes out stretched.
                camera.projectionMatrix = Matrix4x4.Perspective(lens, (float)texture.width / texture.height, Mathf.Max(0.01f, distance - radius * 2f), distance + radius * 2f);
                Rendering.OutlineFeature.Suppressed = true;
                camera.Render();
            }
            finally {
                camera.targetTexture = null;
                camera.projectionMatrix = projection;
                Rendering.OutlineFeature.Suppressed = false;
                camera.transform.SetPositionAndRotation(position, rotation);
                camera.orthographic = ortho;
                camera.farClipPlane = far;
                camera.cullingMask = mask;
                camera.clearFlags = flags;
                camera.backgroundColor = color;
                if (data != null) {
                    data.renderPostProcessing = post;
                    if (stack != null) foreach (var c in stack) data.cameraStack.Add(c);
                }
            }
            return texture;
        }
    }
}
