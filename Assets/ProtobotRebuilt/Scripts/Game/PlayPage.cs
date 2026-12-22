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

        private enum Section { Skills, Programming, Match, Replays, Bots, Library }

        // V2 (build 198): Play against bots and the Robot library are kept out of the menu until they work.
        private static readonly bool ShowBots = false, ShowLibrary = false;

        private const string SectionKey = "V2.Play.Section";

        private GameDefinition[] games;
        private bool light;
        private Section section;
        private RectTransform nav, card;
        private RenderTexture portrait;
        private string buildName, robotName, problem;
        private int parts;
        // V2 (build 198): nothing is built or open: the page offers the sample robot in its place, ready to play.
        private bool offered;
        private const string Sample = Builds.SampleRobots.Clawbot;   // (one with a Brain: a game needs it)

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
            offered = parts == 0;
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

            // V2 (build 188): Pinnacle's own names (RECF's Solo Driving / Solo Coding)
            PageStyle.NavButton(nav, Game.Pinnacle ? "Solo Driving" : "Driver Skills", section == Section.Skills, () => Show(Section.Skills));
            PageStyle.NavButton(nav, Game.Pinnacle ? "Solo Coding" : "Programming Skills", section == Section.Programming, () => Show(Section.Programming));
            PageStyle.NavButton(nav, "Match Practice", section == Section.Match, () => Show(Section.Match));
            PageStyle.NavButton(nav, "Replays", section == Section.Replays, () => Show(Section.Replays));
            if (ShowBots) PageStyle.NavButton(nav, "Play against bots", section == Section.Bots, () => Show(Section.Bots));
            if (ShowLibrary) PageStyle.NavButton(nav, "Robot library", section == Section.Library, () => Show(Section.Library));
            var divider = Ui.Image(nav, "Line", Theme.Divider);   // V2 (build 177)
            divider.Size(-1, 1f);
            Ui.Rect("Gap", nav).Size(-1, 6f);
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
            Ui.Text(head, "Heading", title, 30f, Theme.Text, Theme.Bold).Size(-1, 42f);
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
                Ui.Text(row.transform, "Text", item, Theme.FontBody, Theme.Text).Size(-1, 44f, 1f);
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
                Section.Programming => (Game.Pinnacle ? "Solo Coding" : "Programming Skills", "One minute and nobody at the controls: the robot's program does the driving.", "1:00", ".Programming", SkillsGame.Mode.Programming),
                Section.Match => ("Match Practice", Game.Pinnacle ? "A match on your own: 15 seconds of autonomous, then 1:45 of driving from your Alliance's Loader." : "A match on your own: 15 seconds of autonomous, then 1:45 of driving from your Alliance's side.", "0:15 + 1:45", ".Match", SkillsGame.Mode.Match),
                _ => (Game.Pinnacle ? "Solo Driving" : "Driver Skills", Game.Pinnacle ? "One minute from the red Loader. You drive; your best run is kept on this computer." : Game.HighStakes ? "One minute on the skills field. You drive; your best run is kept on this computer (the leaderboard is this season's game)." : "One minute on the skills field. You drive, and your best run counts on the leaderboard.", "1:00", "", SkillsGame.Mode.Skills),
            };
            if (offered) buildName = robotName = Sample;
            // V2 (build 177, the approved design: Design/mockups/Play.png): the title with the season switch on the right;
            // the robot (picture, legal chip, size, stats, how the run goes) on the left; the run's settings, a big Set up
            // the field and this mode's recent runs on the right.
            var head = Ui.Rect("Head", content);
            Ui.Row(head, 12f).childAlignment = TextAnchor.UpperLeft;
            head.Size(-1, 76f);
            var titles = Ui.Rect("Titles", head);
            Ui.Column(titles, 2f);
            titles.Size(-1, 76f, 1f);
            Ui.Text(titles, "Heading", title, 34f, Theme.Text, Theme.Bold).Size(-1, 48f);
            var sub = Ui.Text(titles, "Line", line, 16.5f, Theme.TextDim);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            sub.Fit(0.75f);   // V2 (build 181): shrink before "…"
            sub.Size(-1, 24f);
            if (games.Length > 1) {   // V2 (build 141): earlier seasons
                var index = Array.IndexOf(games, Game);
                var labels = games.Select(g => g.title + " " + g.season).ToArray();
                var seg = ToolOptions.Segmented(head, labels, index, i => {
                    PlayerPrefs.SetString(GameKey, games[i].title);
                    nav = null;
                    foreach (Transform child in transform) Destroy(child.gameObject);
                    Build();
                });
                seg.Size(labels.Sum(l => l.Length) * 9.5f + 60f, 44f, 0f);
            }
            if (Game.Pinnacle) {   // V2 (build 188): new, from RECF's manual
                var note = Ui.Image(content, "New game", new Color(0.36f, 0.62f, 0.98f, 0.92f), 8f);
                note.raycastTarget = false;
                note.gameObject.AddComponent<ThemeKeep>();
                note.Size(-1, 34f);
                var noteText = Ui.Text(note.transform, "Text", "New: RECF's Pinnacle (2026-27) on VEX's Override field elements. Its field, start and scoring follow RECF's game manual.",
                    Theme.FontSmall, new Color(0.04f, 0.08f, 0.16f, 1f), Theme.Medium, TextAlignmentOptions.Center);
                noteText.rectTransform.Fill(10, 0, 10, 0);
                noteText.raycastTarget = false;
            }
            if (Game.HighStakes) {   // V2 (build 141): playable, but still being finished (as the controller screen's banner)
                var wip = Ui.Image(content, "Work in progress", new Color(0.98f, 0.73f, 0.23f, 0.92f), 8f);
                wip.raycastTarget = false;
                wip.gameObject.AddComponent<ThemeKeep>();
                wip.Size(-1, 34f);
                var wipText = Ui.Text(wip.transform, "Text", "Work in progress: High Stakes is still being finished. You can play it, but some rules and scoring may change.",
                    Theme.FontSmall, new Color(0.12f, 0.1f, 0.05f, 1f), Theme.Medium, TextAlignmentOptions.Center);
                wipText.rectTransform.Fill(10, 0, 10, 0);
                wipText.raycastTarget = false;
            }
            Ui.Rect("Gap", content).Size(-1, 6f);

            var middle = Ui.Rect("Middle", content);
            Ui.Row(middle, 26f).childForceExpandHeight = true;
            middle.Size(-1, 400f);
            middle.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;

            // left: the robot
            var left = Ui.Rect("Robot side", middle);
            Ui.Column(left, 14f);
            left.Size(-1, -1, 1f);
            var frame = Ui.Image(left, "Robot", PageStyle.Stage, Theme.RadiusPanel);
            frame.gameObject.AddComponent<ThemeKeep>();
            frame.Size(-1, 200f);
            frame.GetComponent<LayoutElement>().flexibleHeight = 1f;
            frame.gameObject.AddComponent<RectMask2D>();
            if (offered) SamplesWindow.FillPicture(Ui.Rect("Sample", frame.transform).Fill(10, 24, 10, 10), Sample);
            else if (portrait != null) {
                var image = Ui.Rect("Picture", frame.transform).gameObject.AddComponent<RawImage>();
                image.texture = portrait;
                image.raycastTarget = false;
                var aspect = image.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                aspect.aspectRatio = (float)portrait.width / portrait.height;
            }
            var legal = problem == null && Builds.RuleSet.Checks && Builds.Inspection.Problems == 0;
            var chipText = offered ? "Sample robot" : problem != null ? "Can't play yet" : legal ? "Legal for V5RC" : Builds.RuleSet.Checks ? Builds.Inspection.Problems + " to fix for V5RC" : "Free build";
            var chipColor = offered ? new Color(0.55f, 0.76f, 1f) : problem != null ? Theme.Danger : legal ? Theme.Success : Theme.Warning;
            var chip = Ui.Image(frame.transform, "Chip", new Color(0f, 0f, 0f, 0.55f), 14f);
            chip.gameObject.AddComponent<ThemeKeep>();
            var chipRow = Ui.Rect("Row", chip.transform).Fill();
            Ui.Row(chipRow, 6f, new RectOffset(10, 12, 0, 0), TextAnchor.MiddleLeft).childForceExpandWidth = false;
            var chipIcon = Ui.Image(chipRow, "Icon", chipColor);
            chipIcon.sprite = Theme.Icon(offered ? "bot" : problem != null ? "circle-alert" : legal ? "circle-check" : "circle-alert");
            chipIcon.Size(15f, 15f);
            var chipLabel = Ui.Text(chipRow, "Text", chipText, 13.5f, chipColor, Theme.SemiBold);
            chipLabel.textWrappingMode = TextWrappingModes.NoWrap;
            chipLabel.Size(chipLabel.preferredWidth + 2f, 28f);
            chip.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -14f), new Vector2(chipLabel.preferredWidth + 2f + 15f + 6f + 22f, 28f));

            var nameRow = Ui.Rect("Name", left);
            Ui.Row(nameRow, 10f, null, TextAnchor.MiddleLeft);
            nameRow.Size(-1, 52f);
            var names = Ui.Rect("Names", nameRow);
            Ui.Column(names, 0f);
            names.Size(-1, 52f, 1f);
            var nameText = Ui.Text(names, "Robot", robotName, 21f, Theme.Text, Theme.Bold);
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            nameText.overflowMode = TextOverflowModes.Ellipsis;
            nameText.Fit(0.75f);   // V2 (build 181): shrink before "…"
            nameText.Size(-1, 28f);
            var factsText = Ui.Text(names, "Facts", offered ? section == Section.Programming ? "VEX's starter robot, with a short program to run" : "VEX's starter robot, with an arm and a claw" : RobotFacts(), 15f, Theme.TextDim);
            factsText.textWrappingMode = TextWrappingModes.NoWrap;
            factsText.overflowMode = TextOverflowModes.Ellipsis;
            factsText.Fit(0.75f);   // V2 (build 181): shrink before "…"
            factsText.Size(-1, 22f);
            if (offered) {
                var others = PageStyle.Soft(nameRow, "Other Samples", "Other samples", SamplesWindow.Open, 40f);
                others.GetComponentInChildren<TextMeshProUGUI>().fontSize = 15f;
                others.Size(150f, 40f);
            }
            var change = PageStyle.Soft(nameRow, "Other Robot", offered ? "Open my robot" : "Change robot", () => {
                Close();
                FindAnyObjectByType<Builds.BuildsManager>()?.OpenBuild();
            }, 40f);
            change.GetComponentInChildren<TextMeshProUGUI>().fontSize = 15f;
            change.Size(150f, 40f);

            var best = PlayerPrefs.GetInt($"V2.Game.Best.{Game.title}.{buildName}{suffix}", 0);
            var runs = ReplayFiles().Select(f => (file: f, d: Describe(f))).ToArray();
            var stats = Ui.Rect("Stats", left);
            Ui.Row(stats, 12f).childForceExpandHeight = true;
            stats.Size(-1, 78f);
            stats.GetComponent<LayoutElement>().flexibleHeight = 0f;   // (a row that expands its children's height would take a share)
            Stat(stats, "Best score", best > 0 ? best.ToString(CultureInfo.InvariantCulture) : "–");
            Stat(stats, "Last run", runs.Length > 0 && runs[0].d.score != "" ? runs[0].d.score : "–");
            Stat(stats, "Runs saved", runs.Length.ToString(CultureInfo.InvariantCulture));
            HowItRuns(left, mode);

            // right: the run's settings, Set up the field, recent runs
            var right = Ui.Rect("Run side", middle);
            Ui.Column(right, 14f);
            right.Size(-1, -1, 1.15f);
            var settings = Ui.Image(right, "Settings", Theme.PanelRaised, Theme.RadiusPanel);
            Edge(settings);
            Ui.Column(settings.rectTransform, 0f);
            var settingRows = mode == SkillsGame.Mode.Match ? 2 : 2;
            settings.Size(-1, settingRows * 68f);
            Setting(settings.rectTransform, "Time", mode == SkillsGame.Mode.Match ? "0:15 of robot code, then 1:45 of driving" : mode == SkillsGame.Mode.Programming ? "One minute of your robot's program" : "One minute: you drive",
                r => { var t = Ui.Text(r, "Value", time, 17f, Theme.Text, Theme.Bold, TextAlignmentOptions.MidlineRight); t.Size(120f, 40f); }, true);
            Setting(settings.rectTransform, "Field detail", light ? "A fifth of the triangles, for laptops and older graphics cards" : "Every part of the field as VEX made it",
                r => ToolOptions.Segmented(r, new[] { "Full", "Light" }, light ? 1 : 0, i => { light = i == 1; Show(section); }).Size(150f, 38f, 0f), false);
            if (mode == SkillsGame.Mode.Match) {
                var note = Ui.Text(right, "Note", "Alliance, starting spot and autonomous are chosen on the field next.", 14f, Theme.TextFaint);
                note.Size(-1, 20f);
            }
            var withSample = problem != null;   // V2 (build 198): no robot to play: the sample one, never a dead button
            var go = Ui.Button(right, "Start", null, () => { if (withSample) SetUpSample(mode); else SetUp(mode); }, true, Theme.Radius);
            var goRow = Ui.Rect("Row", go.transform).Fill();
            Ui.Row(goRow, 10f, null, TextAnchor.MiddleCenter).childForceExpandWidth = false;
            var goIcon = Ui.Image(goRow, "Icon", Theme.OnAccent);
            goIcon.sprite = Theme.Icon("play");
            goIcon.Size(20f, 20f);
            var goText = Ui.Text(goRow, "Label", withSample ? "Play with the " + Sample : "Set up the field", 18f, Theme.OnAccent, Theme.Bold);
            goText.textWrappingMode = TextWrappingModes.NoWrap;
            goText.Size(goText.preferredWidth + 2f, 40f);
            go.Size(-1, 56f);
            if (withSample) {
                var warning = Ui.Text(right, "Problem", offered ? "You don't have a robot open, so this puts a copy of the sample on the field. Open yours any time."
                    : "Your build can't play yet. " + problem, Theme.FontSmall, offered ? Theme.TextFaint : Theme.Warning);
                warning.textWrappingMode = TextWrappingModes.Normal;
                warning.Size(-1, 36f);
            }
            var recentHead = Ui.Rect("Recent head", right);
            recentHead.Size(-1, 24f);
            var caps = Ui.Text(recentHead, "Caps", "RECENT RUNS", 13f, Theme.TextFaint, Theme.SemiBold);
            caps.characterSpacing = 4f;
            caps.rectTransform.Fill();
            var all = Ui.Button(recentHead, "All", "All replays", () => Show(Section.Replays), false, 4f, 14f);
            all.targetGraphic.color = new Color(0f, 0f, 0f, 0f);
            all.GetComponentInChildren<TextMeshProUGUI>().color = Theme.AccentText;
            Destroy(all.GetComponent<HorizontalLayoutGroup>());
            ((RectTransform)all.transform).Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(110f, 24f));
            all.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.MidlineRight;
            all.GetComponentInChildren<TextMeshProUGUI>().rectTransform.Fill();
            if (runs.Length == 0) {
                var none = Ui.Text(right, "None", "No runs yet. Play one and it shows up here to watch again.", 15f, Theme.TextFaint);
                none.Size(-1, 40f);
            }
            foreach (var (file, d) in runs.Take(5)) RunRow(right, file, d);
            Ui.Rect("Space", right).gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
        }

        private string RobotFacts() {
            var box = PageStyle.RobotBounds();
            var size = box.HasValue ? $"{box.Value.size.x:0.0} × {box.Value.size.z:0.0} × {box.Value.size.y:0.0} in" : "";
            var motors = FindObjectsByType<Motion.MotorDrive>(FindObjectsSortMode.None).Count(m => m.gameObject.activeInHierarchy && !m.gameObject.IsDeleted());
            var parts2 = size + (size != "" ? " · " : "") + parts + " parts";
            return parts2 + (motors > 0 ? " · " + motors + (motors == 1 ? " motor" : " motors") : "");
        }

        private static void Edge(Graphic g) {
            var outline = g.gameObject.AddComponent<Outline>();
            outline.effectColor = Theme.Border;
            outline.effectDistance = new Vector2(1f, -1f);
        }

        private static void Stat(RectTransform parent, string label, string value) {
            var tile = Ui.Image(parent, label, Theme.PanelRaised, Theme.RadiusPanel);
            Edge(tile);
            tile.Size(-1, 78f, 1f);
            Ui.Text(tile.transform, "Label", label, 14f, Theme.TextDim).rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(200f, 20f));
            Ui.Text(tile.transform, "Value", value, 26f, Theme.Text, Theme.Bold).rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -34f), new Vector2(200f, 36f));
        }

        // How the run goes: a bar split into its periods.
        private static void HowItRuns(RectTransform parent, SkillsGame.Mode mode) {
            var box = Ui.Image(parent, "How", Theme.PanelRaised, Theme.RadiusPanel);
            Edge(box);
            box.Size(-1, 96f);
            var r = box.rectTransform;
            var caps = Ui.Text(r, "Caps", mode == SkillsGame.Mode.Match ? "HOW THE MATCH RUNS" : "HOW THE RUN GOES", 13f, Theme.TextFaint, Theme.SemiBold);
            caps.characterSpacing = 4f;
            caps.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(400f, 20f));
            var bar = Ui.Rect("Bar", r);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.offsetMin = new Vector2(18f, -50f);
            bar.offsetMax = new Vector2(-18f, -42f);
            Ui.Row(bar, 3f).childForceExpandHeight = true;
            void Piece(Color c, float flex) {
                var piece = Ui.Image(bar, "Piece", c, 4f);
                piece.gameObject.AddComponent<ThemeKeep>();
                piece.Size(-1, 8f, flex);
            }
            var auto = new Color(0.66f, 0.55f, 1f);
            if (mode == SkillsGame.Mode.Match) { Piece(auto, 15f); Piece(Theme.Accent, 105f); }
            else Piece(mode == SkillsGame.Mode.Programming ? auto : Theme.Accent, 1f);
            var words = Ui.Rect("Words", r);
            words.anchorMin = new Vector2(0f, 0f);
            words.anchorMax = new Vector2(1f, 0f);
            words.pivot = new Vector2(0.5f, 0f);
            words.offsetMin = new Vector2(18f, 12f);
            words.offsetMax = new Vector2(-18f, 36f);
            var (a, b) = mode switch {
                SkillsGame.Mode.Match => ("<b>0:15</b> Autonomous   ·   <b>1:45</b> Driver control", "Then the score"),
                SkillsGame.Mode.Programming => ("<b>1:00</b> of your robot's program", "Then the score"),
                _ => ("<b>1:00</b> Driver control", "Then the score"),
            };
            var left = Ui.Text(words, "Left", a, 14.5f, Theme.TextDim);
            left.richText = true;
            left.rectTransform.Fill();
            var right = Ui.Text(words, "Right", b, 14.5f, Theme.TextDim, null, TextAlignmentOptions.MidlineRight);
            right.rectTransform.Fill();
        }

        // A settings row: name and a line on the left, the control on the right.
        private static void Setting(RectTransform parent, string name, string line, Action<RectTransform> control, bool divider) {
            var row = Ui.Rect(name, parent);
            row.Size(-1, 68f);
            var words = Ui.Rect("Words", row);
            words.anchorMin = Vector2.zero;
            words.anchorMax = Vector2.one;
            words.offsetMin = new Vector2(18f, 0f);
            words.offsetMax = new Vector2(-190f, 0f);
            Ui.Column(words, 0f).childAlignment = TextAnchor.MiddleLeft;
            Ui.Text(words, "Name", name, 16.5f, Theme.Text, Theme.SemiBold).Size(-1, 24f);
            var l = Ui.Text(words, "Line", line, 14f, Theme.TextDim);
            l.textWrappingMode = TextWrappingModes.NoWrap;
            l.overflowMode = TextOverflowModes.Ellipsis;
            l.Fit(0.75f);   // V2 (build 181): shrink before "…"
            l.Size(-1, 20f);
            var holder = Ui.Rect("Control", row);
            holder.anchorMin = new Vector2(1f, 0f);
            holder.anchorMax = new Vector2(1f, 1f);
            holder.pivot = new Vector2(1f, 0.5f);
            holder.sizeDelta = new Vector2(180f, 0f);
            holder.anchoredPosition = new Vector2(-16f, 0f);
            Ui.Row(holder, 0f, null, TextAnchor.MiddleRight).childForceExpandWidth = false;
            control(holder);
            if (divider) {
                var line2 = Ui.Image(row, "Divider", Theme.Divider);
                line2.rectTransform.anchorMin = new Vector2(0f, 0f);
                line2.rectTransform.anchorMax = new Vector2(1f, 0f);
                line2.rectTransform.offsetMin = new Vector2(0f, 0f);
                line2.rectTransform.offsetMax = new Vector2(0f, 1f);
            }
        }

        private void RunRow(RectTransform parent, FileInfo file, (string score, string robot, string when) d) {
            var path = file.FullName;
            var row = Ui.Image(parent, file.Name, Theme.PanelRaised, Theme.Radius);
            row.Size(-1, 50f);
            var score = Ui.Text(row.transform, "Score", d.score == "" ? "–" : d.score, 19f, Theme.Text, Theme.Bold);
            score.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(60f, 30f));
            var robot = Ui.Text(row.transform, "Robot", d.robot, 15f, Theme.Text);
            robot.textWrappingMode = TextWrappingModes.NoWrap;
            robot.overflowMode = TextOverflowModes.Ellipsis;
            robot.Fit(0.75f);   // V2 (build 181): shrink before "…"
            robot.rectTransform.anchorMin = new Vector2(0f, 0f);
            robot.rectTransform.anchorMax = new Vector2(1f, 1f);
            robot.rectTransform.offsetMin = new Vector2(84f, 0f);
            robot.rectTransform.offsetMax = new Vector2(-290f, 0f);
            var when = Ui.Text(row.transform, "When", d.when, 13.5f, Theme.TextFaint, null, TextAlignmentOptions.MidlineRight);
            when.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-110f, 0f), new Vector2(170f, 30f));
            var watch = Ui.Button(row.transform, "Watch", null, () => { Close(); Replays.OpenPath(path); }, false, Theme.Radius);
            watch.targetGraphic.color = Theme.Hover;
            var wr = Ui.Rect("Row", watch.transform).Fill();
            Ui.Row(wr, 6f, null, TextAnchor.MiddleCenter).childForceExpandWidth = false;
            var wi = Ui.Image(wr, "Icon", Theme.Text);
            wi.sprite = Theme.Icon("video");
            wi.Size(15f, 15f);
            Ui.Text(wr, "Label", "Watch", 14f, Theme.Text, Theme.SemiBold).Size(46f, 30f);
            ((RectTransform)watch.transform).Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(94f, 34f));
        }

        // V2 (Beta 2): not "Start": Unity took a Start with a parameter for its own and logged an error at every launch.
        private void SetUp(SkillsGame.Mode mode) {
            var lightField = light;
            Close();
            SkillsGame.Open(Game, lightField, mode);
        }

        // (it backs off before each turn: the Preload in front of the claw stops it from turning)
        private const string SampleProgram = @"from vex import *

# {devices}
# {/devices}
drivetrain.set_drive_velocity(100, PERCENT)
drivetrain.set_turn_velocity(100, PERCENT)

# Push the pin forward, back away from it, turn, and go again. Change the numbers and see what happens!
for side in range(4):
    drivetrain.drive_for(FORWARD, 24, INCHES)
    drivetrain.drive_for(REVERSE, 10, INCHES)
    drivetrain.turn(RIGHT)
    wait(1.5, SECONDS)
    drivetrain.stop()

print(""Done in"", round(brain.timer.time(SECONDS), 1), ""seconds"")
";

        // V2 (build 198): the same with a copy of the sample robot, opened first.
        private void SetUpSample(SkillsGame.Mode mode) {
            var lightField = light;
            var game = Game;
            SampleDrive.Begin(Sample, () => {
                // Programming Skills needs a program: the sample gets a short one, written for its own motors
                if (mode == SkillsGame.Mode.Programming && string.IsNullOrWhiteSpace(RobotCode.CodeStore.Source))
                    RobotCode.CodeStore.Set(RobotCode.Examples.Fill(SampleProgram));
                SkillsGame.Open(game, lightField, mode);
            });
        }

        // ------------------------------------------------------------------ replays

        private void ReplaysPage(RectTransform content) {
            PageStyle.Heading(content, "Replays", "Every skills run and practice match is saved here. The newest 30 are kept.");
            var files = ReplayFiles();
            if (files.Length == 0)
                Ui.Text(content, "None", "Nothing yet. Play a run and it shows up here.", Theme.FontBody, PageStyle.Faint).Size(-1, 40f);
            foreach (var file in files.Take(10)) RunRow(content, file, Describe(file));   // V2 (build 177)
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
