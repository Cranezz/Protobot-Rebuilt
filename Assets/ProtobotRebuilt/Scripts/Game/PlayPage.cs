using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Protobot.GraphicsQuality;
using Protobot.Interface;
using Protobot.Online;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Game {
    // V2 (build 90, the layout rework): the Play workspace's page, in place of the small "Play a game" window. It looks
    // like the Multiplayer screen and the home menu (PageStyle: the blurred field picture, glass, a menu down the left):
    // Driver Skills, Programming Skills and Match Practice open on the right with a picture of the robot, the time, its
    // best and the field detail; Replays lists the newest runs; Multiplayer, Events and Leaderboard go to those screens.
    // It sits under the top bar, over the build (the 3D view isn't drawn while it's open). Esc or another workspace
    // closes it.
    public class PlayPage : MonoBehaviour {
        private static PlayPage open;
        public static bool IsOpen => open != null;

        private enum Section { Skills, Programming, Match, Replays, Bots, Library }   // V2 (polish): Bots and Library are "coming soon"

        private const string SectionKey = "V2.Play.Section";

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
            open = PageStyle.Create("Play Page").gameObject.AddComponent<PlayPage>();
            open.games = games;
            open.light = GraphicsSettingsManager.Current != null && GraphicsSettingsManager.Current.preset <= GraphicsPreset.Low;
            open.section = (Section)Mathf.Clamp(PlayerPrefs.GetInt(SectionKey, 0), 0, 3);
            open.Measure();
            // The robot from its front right, a little above (the build's front is +Z).
            open.portrait = PageStyle.Picture(new Vector3(0.8f, 0.6f, 1f), false, PageStyle.Stage, 1200, 900);
            open.Build();
            ViewHider.Set(open, true);
            Builds.SceneBuild.OnGenerateBuild += open.BuildOpened;   // V2 (Beta 2)
        }

        // V2 (Beta 2): another build opened while the page is open: its robot, name and picture (it kept the old one's).
        private void BuildOpened(Builds.BuildData data) {
            if (this != null) StartCoroutine(RefreshSoon());
        }

        private System.Collections.IEnumerator RefreshSoon() {
            yield return null;
            yield return null;   // (the parts are placed and their screws seated a frame or two later)
            if (this == null) yield break;
            Measure();
            if (portrait != null) {
                portrait.Release();
                Destroy(portrait);
            }
            portrait = PageStyle.Picture(new Vector3(0.8f, 0.6f, 1f), false, PageStyle.Stage, 1200, 900);
            Show(section);
        }

        public static void Close() {
            if (open == null) return;
            Destroy(open.gameObject);
            open = null;
        }

        private void OnDestroy() {
            Builds.SceneBuild.OnGenerateBuild -= BuildOpened;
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

        // V2 (build 141, issue #11): the season played offline (Skills, Programming Skills, Match practice); online play,
        // the leaderboards and events stay on the current season.
        private const string GameKey = "V2.Play.Game";
        private GameDefinition Game => games.FirstOrDefault(g => g.title == PlayerPrefs.GetString(GameKey, "")) ?? games[0];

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
            PageStyle.Backdrop(transform);
            nav = PageStyle.Menu(transform, "Play", Game.program + " " + Game.title + " · " + Game.season);
            card = PageStyle.Card(transform);
            Show(section);
        }

        private void Show(Section next) {
            section = next;
            PlayerPrefs.SetInt(SectionKey, (int)next);
            foreach (Transform child in nav) Destroy(child.gameObject);
            foreach (Transform child in card) Destroy(child.gameObject);

            PageStyle.NavButton(nav, "Driver Skills", section == Section.Skills, () => Show(Section.Skills));
            PageStyle.NavButton(nav, "Programming Skills", section == Section.Programming, () => Show(Section.Programming));
            PageStyle.NavButton(nav, "Match Practice", section == Section.Match, () => Show(Section.Match));
            PageStyle.NavButton(nav, "Replays", section == Section.Replays, () => Show(Section.Replays));
            PageStyle.NavButton(nav, "Play against bots", section == Section.Bots, () => Show(Section.Bots));
            PageStyle.NavButton(nav, "Robot library", section == Section.Library, () => Show(Section.Library));
            Ui.Rect("Gap", nav).Size(-1, 26f);
            PageStyle.NavButton(nav, "Multiplayer", false, () => { Close(); OnlineWindow.Open(); });
            PageStyle.NavButton(nav, "Events", false, () => { Close(); OnlineWindow.OpenPage(OnlineScreen.Page.Events); });
            PageStyle.NavButton(nav, "Leaderboard", false, () => { Close(); OnlineWindow.OpenLeaderboard(); });

            var content = Ui.Rect("Content", card).Fill(32, 28, 32, 28);
            Ui.Column(content, 10f);
            if (section == Section.Replays) ReplaysPage(content);
            else if (section == Section.Bots) BotsPage(content);
            else if (section == Section.Library) LibraryPage(content);
            else ModePage(content);
        }

        // ------------------------------------------------------------------ V2 (polish): coming soon

        // A "Coming soon" tag beside a page's heading, then what's planned as short lines.
        private static void Soon(RectTransform content, string title, string line, string[] planned) {
            var head = Ui.Rect("Head", content);
            Ui.Row(head, 12f);
            head.Size(-1, 38f);
            Ui.Text(head, "Heading", title, 28f, Color.white, Theme.Medium).Size(-1, 38f);
            var tag = Ui.Rect("Soon", head);   // (a rounded Image reports 66 px wide: its fill goes inside a plain rect)
            tag.Size(118f, 26f);
            var fill = Ui.Image(tag, "Fill", new Color(0.98f, 0.73f, 0.23f, 0.18f), 12f);
            fill.rectTransform.Fill();
            var tagText = Ui.Text(tag, "Text", "Coming soon", Theme.FontSmall, Theme.Warning, Theme.Medium, TextAlignmentOptions.Center);
            tagText.rectTransform.Fill();
            var sub = Ui.Text(content, "Line", line, Theme.FontBody, PageStyle.Dim);
            sub.textWrappingMode = TextWrappingModes.Normal;
            sub.Size(-1, 48f);
            Ui.Rect("Gap", content).Size(-1, 6f);
            foreach (var item in planned) {
                var row = Ui.Image(content, "Planned", OnlineWindow.GlassRow, 8f);
                Ui.Row(row.rectTransform, 12f, new RectOffset(16, 16, 0, 0));
                row.Size(-1, 44f);
                Ui.Image(row.transform, "Dot", Theme.Accent, 4f).rectTransform.Size(8f, 8f);
                Ui.Text(row.transform, "Text", item, Theme.FontBody, Color.white).Size(-1, 44f, 1f);
            }
        }

        private static void BotsPage(RectTransform content) {
            Soon(content, "Play against bots", "Practise matches against computer-driven robots when nobody else is online.", new[] {
                "Bot opponents and partners that drive, score and defend",
                "Easy, medium and hard bots",
                "Bots built from the robot library's designs",
            });
            Ui.Rect("Space", content).gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        }

        private static void LibraryPage(RectTransform content) {
            Soon(content, "Robot library", "Ready-made robots to open, drive and learn from, and to play against as bots.", new[] {
                "Starter robots: drivetrains, intakes, lifts and full competition robots",
                "Robots shared by teams, picked for the library",
                "Open one as your own copy to change it",
            });
            Ui.Rect("Space", content).gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var bottom = Ui.Rect("Bottom", content);
            Ui.Row(bottom, 10f);
            bottom.Size(-1, 48f);
            Ui.Text(bottom, "Ask", "Proud of your robot? Send it in to be one of the library's designs.", Theme.FontBody, PageStyle.Dim).Size(-1, 48f, 1f);
            var send = Ui.Button(bottom, "Request", "Submit my robot", RequestDialog, true, 10f, Theme.FontBody);
            send.Size(220f, 48f);
        }

        // The open build sent to the developer with a name and a note (Cloud Code SendReport, kind "robot").
        private static void RequestDialog() {
            var builds = FindAnyObjectByType<Builds.BuildsManager>();
            var data = Builds.SceneBuild.ToBuildData();
            if (data.parts == null || data.parts.Length == 0) {
                Interface.Interface.Say("Open your robot first: this build is empty", false);
                return;
            }
            var dialog = Dialog.Open("Submit my robot", new Vector2(560f, 330f));
            Ui.Column(dialog.Body, 8f);
            string name = builds != null ? Path.GetFileNameWithoutExtension(builds.GetFileName()) : "", team = "", note = "";
            TMP_InputField Line(string label, string start, Action<string> set) {
                var input = Ui.Field(Dialog.Row(dialog.Body, label, 36f, 110f), label, start, v => set(v));
                input.Size(-1, 34f, 1f);
                input.onValueChanged.AddListener(v => set(v));
                return input;
            }
            Line("Robot", name, v => name = v);
            Line("Team", "", v => team = v);
            Line("About it", "", v => note = v);
            var words = Ui.Text(dialog.Body, "Note", "The open build is sent with this (its parts, nothing about you). If it's picked, it's shared in the library with your team's name.", Theme.FontSmall, Theme.TextDim);
            words.textWrappingMode = TextWrappingModes.Normal;
            words.Size(-1, 40f);
            Ui.Button(dialog.Footer, "Cancel", "Cancel", dialog.Close, false, 6f).Size(-1, 34f);
            Ui.Button(dialog.Footer, "Send", "Send", async () => {
                dialog.Close();
                var file = Path.Combine(Application.temporaryCachePath, "robot request.pbb");
                byte[] bytes;
                try {
                    Builds.BuildFile.Write(file, data);
                    bytes = File.ReadAllBytes(file);
                }
                catch (Exception e) {
                    Interface.Interface.Say("Couldn't pack the build: " + e.Message, false);
                    return;
                }
                var content = "**Robot library request**\n**Robot:** " + Clip(name) + "\n**Team:** " + Clip(team) + "\n**About:** " + Clip(note) + "\n**Parts:** " + data.parts.Length;
                var problem = await Builds.BugReport.Send("robot", content, bytes, "robot.pbb");
                if (problem == null) Interface.Interface.Announce("Sent: thanks for your robot");
                else Interface.Interface.Say("Couldn't send it: " + problem, false);
            }, true, 6f).Size(-1, 34f);
        }

        private static string Clip(string s) => string.IsNullOrWhiteSpace(s) ? "-" : (s.Length > 200 ? s.Substring(0, 200) : s).Replace("@", "");

        // ------------------------------------------------------------------ a mode

        private void ModePage(RectTransform content) {
            var (title, line, time, suffix, mode) = section switch {
                Section.Programming => ("Programming Skills", "One minute and nobody at the controls: the robot's program does the driving.", "1:00", ".Programming", SkillsGame.Mode.Programming),
                Section.Match => ("Match Practice", "A match on your own: 15 seconds of autonomous, then 1:45 of driving from your Alliance's side.", "0:15 + 1:45", ".Match", SkillsGame.Mode.Match),
                _ => ("Driver Skills", Game.HighStakes ? "One minute on the skills field. You drive; your best run is kept on this computer (the leaderboard is this season's game)." : "One minute on the skills field. You drive, and your best run counts on the leaderboard.", "1:00", "", SkillsGame.Mode.Skills),
            };
            PageStyle.Heading(content, title, line);
            if (Game.HighStakes) {   // V2 (build 141): playable, but still being finished (as the controller screen's banner)
                var wip = Ui.Image(content, "Work in progress", new Color(0.98f, 0.73f, 0.23f, 0.92f), 8f);
                wip.raycastTarget = false;
                wip.Size(-1, 34f);
                var wipText = Ui.Text(wip.transform, "Text", "Work in progress: High Stakes is still being finished. You can play it, but some rules and scoring may change.",
                    Theme.FontSmall, new Color(0.12f, 0.1f, 0.05f, 1f), Theme.Medium, TextAlignmentOptions.Center);
                wipText.rectTransform.Fill(10, 0, 10, 0);
                wipText.raycastTarget = false;
            }

            // The robot, and what this run is.
            var middle = Ui.Rect("Middle", content);
            var row = Ui.Row(middle, 24f);
            row.childForceExpandHeight = true;
            middle.Size(-1, 380f);
            middle.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;

            var frame = Ui.Image(middle, "Robot", PageStyle.Stage, 12f);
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
            if (games.Length > 1) {   // V2 (build 141): earlier seasons
                PageStyle.Label(facts, "Game");
                var index = System.Array.IndexOf(games, Game);
                PageStyle.Pills(facts, games.Select(g => g.title + " " + g.season).ToArray(), index, i => {
                    PlayerPrefs.SetString(GameKey, games[i].title);
                    nav = null;
                    foreach (Transform child in transform) Destroy(child.gameObject);
                    Build();
                });
                Ui.Rect("Gap", facts).Size(-1, 6f);
            }
            PageStyle.Fact(facts, "Robot", robotName);
            PageStyle.Fact(facts, "Parts", parts.ToString(CultureInfo.InvariantCulture));
            PageStyle.Fact(facts, "Time", time);
            var best = PlayerPrefs.GetInt($"V2.Game.Best.{Game.title}.{buildName}{suffix}", 0);
            PageStyle.Fact(facts, "Best", best > 0 ? best + " points" : "No runs yet");
            Ui.Rect("Gap", facts).Size(-1, 8f);
            PageStyle.Label(facts, "Field");
            PageStyle.Pills(facts, new[] { "Full detail", "Light" }, light ? 1 : 0, i => { light = i == 1; Show(section); });
            var note = Ui.Text(facts, "Field Note", light ? "A fifth of the triangles, for laptops and older graphics cards." : "Every part of the field as VEX made it.", 13f, PageStyle.Faint);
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
            PageStyle.Soft(bottom, "Other Robot", "Open another robot…", () => {
                Close();
                FindAnyObjectByType<Builds.BuildsManager>()?.OpenBuild();
            }, 48f);
            Ui.Rect("Space", bottom).Size(-1, -1, 1f);
            var go = Chunky.Make(bottom, "Start", "Set up the field", () => SetUp(mode), Chunky.Green, 22f, 58f);   // V2 (build 149): chunky
            go.Size(250f, 58f);
            go.interactable = problem == null;
        }

        // V2 (Beta 2): not "Start": Unity took a Start with a parameter for its own and logged an error at every launch.
        private void SetUp(SkillsGame.Mode mode) {
            var lightField = light;
            Close();
            SkillsGame.Open(Game, lightField, mode);
        }

        // ------------------------------------------------------------------ replays

        private void ReplaysPage(RectTransform content) {
            PageStyle.Heading(content, "Replays", "Every skills run and practice match is saved here. The newest 30 are kept.");
            var files = ReplayFiles();
            if (files.Length == 0)
                Ui.Text(content, "None", "Nothing yet. Play a run and it shows up here.", Theme.FontBody, PageStyle.Faint).Size(-1, 40f);
            foreach (var file in files.Take(8)) {
                var (score, robot, when) = Describe(file);
                var path = file.FullName;
                var row = Ui.Image(content, file.Name, OnlineWindow.GlassRow, 8f);
                Ui.Row(row.rectTransform, 14f, new RectOffset(16, 10, 0, 0));
                row.Size(-1, 52f);
                Ui.Text(row.transform, "Score", score, 22f, Color.white, Theme.Medium, TextAlignmentOptions.MidlineRight).Size(56f, 52f);
                Ui.Text(row.transform, "Robot", robot, Theme.FontBody, Color.white).Size(-1, 52f, 1f);
                Ui.Text(row.transform, "When", when, Theme.FontSmall, PageStyle.Faint, null, TextAlignmentOptions.MidlineRight).Size(170f, 52f);
                var watch = Ui.Button(row.transform, "Watch", "Watch", () => { Close(); Replays.OpenPath(path); }, false, 8f, Theme.FontSmall);
                ((Image)watch.targetGraphic).color = new Color(1f, 1f, 1f, 0.1f);
                watch.Size(-1, 34f);
            }
            Ui.Rect("Space", content).gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            var bottom = Ui.Rect("Bottom", content);
            Ui.Row(bottom, 10f);
            bottom.Size(-1, 44f);
            PageStyle.Soft(bottom, "Open File", "Open a replay file…", () => { Close(); Replays.OpenFile(); });
            PageStyle.Soft(bottom, "Folder", "Show the folder", () => {
                Directory.CreateDirectory(Replays.Folder);
                Application.OpenURL("file:///" + Replays.Folder.Replace('\\', '/'));
            });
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
    }
}
