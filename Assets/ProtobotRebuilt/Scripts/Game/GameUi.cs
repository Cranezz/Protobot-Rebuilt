using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using Protobot.GraphicsQuality;
using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Game {
    // V2: the game's windows, in the new interface's style: Play (pick the game, mode, robot and field detail), the
    // setup panel down the left (start position, legal-start checklist, saved starts, preload, alignment tool), the HUD
    // while a run is on (timer, live score, Match Loads, End run) and the results.
    public static class GameUi {
        private static RectTransform setup, hud, perf, controls;
        private static Dialog results;

        // FPS, frame time and the physics' share, under the view cube while a game is open.
        // The robot's control layout, top right under the performance readout (saved with the build).
        private static void ShowControls(bool editable) {
            if (controls != null) Object.Destroy(controls.gameObject);
            controls = null;
            // V2 (Phase 9): in Programming Skills the keys don't drive (the program does): no key layout.
            if (SkillsGame.Current != null && SkillsGame.Current.mode == SkillsGame.Mode.Programming) return;
            controls = (RectTransform)Motion.ControlsCard.Create(Interface.Interface.Root, Layout.TopBarBottom + 200f,
                editable ? () => Devices.DevicesPanel.Open(true) : null).transform;
        }

        private static void ShowPerf() {
            if (perf != null) return;
            perf = Ui.Rect("Game Performance", Interface.Interface.Root);
            perf.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -(Layout.TopBarBottom + 150f)), new Vector2(260f, 44f));
            perf.gameObject.AddComponent<PerfReadout>();
        }

        private class PerfReadout : MonoBehaviour {
            private TextMeshProUGUI text;
            private Unity.Profiling.ProfilerRecorder physics;
            private float smoothed = 1f / 60f, next;

            private void Awake() {
                text = Ui.Text(transform, "Text", "", Theme.FontSmall, Theme.Text, Theme.Medium, TextAlignmentOptions.TopRight);
                text.rectTransform.Fill();
                text.outlineWidth = 0.2f;
                text.outlineColor = new Color32(0, 0, 0, 200);
                physics = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Physics, "Physics.Simulate", 15);
            }

            private void OnDestroy() => physics.Dispose();

            private void Update() {
                smoothed = Mathf.Lerp(smoothed, Time.unscaledDeltaTime, 0.1f);
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 0.25f;
                var fps = 1f / Mathf.Max(smoothed, 0.0001f);
                text.color = fps >= 55f ? Theme.Success : fps >= 28f ? Theme.Warning : Theme.Danger;
                var line = $"{fps:0} FPS  ·  {smoothed * 1000f:0.0} ms";
                if (physics.Valid && physics.Count > 0) {
                    double sum = 0;
                    for (var i = 0; i < physics.Count; i++) sum += physics.GetSample(i).Value;
                    line += $"\nphysics {sum / physics.Count / 1e6:0.0} ms a frame";
                }
                text.text = line;
            }
        }

        /// <summary>V2: the run's HUD goes when the score reveal starts.</summary>
        public static void HideHud() {
            if (hud != null) Object.Destroy(hud.gameObject);
            hud = null;
        }

        public static void CloseAll() {
            if (setup != null) Object.Destroy(setup.gameObject);
            if (hud != null) Object.Destroy(hud.gameObject);
            if (results != null) {
                results.OnClose = null;
                results.Close();
            }
            if (perf != null) Object.Destroy(perf.gameObject);
            if (controls != null) Object.Destroy(controls.gameObject);
            Devices.DevicesPanel.Close();
            setup = hud = perf = controls = null;
            results = null;
        }

        // ------------------------------------------------------------------ Play

        // The launch window (the original's main menu) gets "Play game" under Open; the buttons below move up a little.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AddToLaunchWindow() {
            var launch = GameObject.Find("Launch Canvas");
            if (launch == null) return;
            var buttons = launch.GetComponentsInChildren<Button>(true);
            var open = buttons.FirstOrDefault(b => b.name == "Open Button");
            if (open == null || open.transform.parent.Find("Play Game Button") != null) return;
            var close = buttons.FirstOrDefault(b => b.name == "Close Button" && b.transform.parent.name == "Splash Screen");
            var play = Object.Instantiate(open.gameObject, open.transform.parent);
            play.name = "Play Game Button";
            ((RectTransform)play.transform).anchoredPosition = ((RectTransform)open.transform).anchoredPosition + new Vector2(0f, -25f);
            var label = play.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = "Play game";
            var icon = play.transform.Find("Icon");
            if (icon != null && icon.TryGetComponent(out Image image)) {
                image.sprite = Theme.Circle;
                image.color = Theme.Accent;
            }
            var button = play.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => {
                if (close != null) close.onClick.Invoke();
                OpenPlay();
            });
            // V2: Multiplayer under Play game (the online screen: server list, leaderboard, matches).
            var multiplayer = Object.Instantiate(open.gameObject, open.transform.parent);
            multiplayer.name = "Multiplayer Button";
            ((RectTransform)multiplayer.transform).anchoredPosition = ((RectTransform)open.transform).anchoredPosition + new Vector2(0f, -50f);
            var multiplayerLabel = multiplayer.GetComponentInChildren<TextMeshProUGUI>(true);
            if (multiplayerLabel != null) multiplayerLabel.text = "Multiplayer";
            var multiplayerButton = multiplayer.GetComponent<Button>();
            multiplayerButton.onClick = new Button.ButtonClickedEvent();
            multiplayerButton.onClick.AddListener(() => {
                if (close != null) close.onClick.Invoke();
                Online.OnlineWindow.Open();
            });
            // V2 (build 158, the owner's menu): Inventory and Shop (the Locker's two halves) under Multiplayer; Watch a
            // replay is gone from the menu (File > Open replay… still opens one).
            foreach (var (name, text, shop) in new[] { ("Inventory Button", "Inventory", false), ("Shop Button", "Shop", true) }) {
                var row = Object.Instantiate(open.gameObject, open.transform.parent);
                row.name = name;
                var rowLabel = row.GetComponentInChildren<TextMeshProUGUI>(true);
                if (rowLabel != null) rowLabel.text = text;
                var rowButton = row.GetComponent<Button>();
                rowButton.onClick = new Button.ButtonClickedEvent();
                var toShop = shop;
                rowButton.onClick.AddListener(() => {
                    if (close != null) close.onClick.Invoke();
                    Online.OnlineWindow.OpenLocker(toShop);
                });
            }
            // The recent builds list moves down to make room (it has space left at the bottom).
            // (V2: 20 more for Join the Discord)
            if (open.transform.parent.parent.Find("Builds Menu") is RectTransform recent) recent.anchoredPosition += new Vector2(0f, -80f);
            var y = ((RectTransform)open.transform).anchoredPosition.y - 100f;
            // V2: the official Discord server, with the other small links.
            var notesButton = open.transform.parent.Find("Patch Notes Button");
            if (notesButton != null && open.transform.parent.Find("Discord Button") == null) {
                var discord = Object.Instantiate(notesButton.gameObject, open.transform.parent);
                discord.name = "Discord Button";
                var discordLabel = discord.GetComponentInChildren<TextMeshProUGUI>(true);
                if (discordLabel != null) discordLabel.text = "Join the Discord";
                if (discord.transform.Find("Icon") is Transform discordIcon && discordIcon.TryGetComponent(out Image discordImage)
                    && multiplayer.transform.Find("Icon") is Transform peopleIcon && peopleIcon.TryGetComponent(out Image peopleImage)) {
                    discordImage.sprite = peopleImage.sprite;
                    discordImage.color = peopleImage.color;
                }
                var discordButton = discord.GetComponent<Button>();
                discordButton.onClick = new Button.ButtonClickedEvent();
                discordButton.onClick.AddListener(() => Application.OpenURL(Interface.LegalDocs.DiscordUrl));
            }
            foreach (var name in new[] { "Report Bugs Button", "Patch Notes Button", "Discord Button", "Credits" }) {
                var other = open.transform.parent.Find(name) as RectTransform;
                if (other == null) continue;
                other.anchoredPosition = new Vector2(other.anchoredPosition.x, y);
                y -= 20f;
            }
        }

        /// <summary>V2 (build 89): the Play workspace's page (it replaced the "Play a game" window).</summary>
        public static void OpenPlay() {
            if (SkillsGame.Active) return;
            RobotCode.CodePanel.Close();
            if (Motion.Sandbox.Running) Motion.Sandbox.Stop();
            PlayPage.Open();
        }

        // ------------------------------------------------------------------ setup

        public static void ShowSetup(SkillsGame game) {
            CloseAll();
            var panel = Ui.Panel(Interface.Interface.Root, "Game Setup", Theme.Panel, 12f).rectTransform;
            setup = panel;
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 0.5f);
            panel.offsetMin = new Vector2(12f, 12f);
            panel.offsetMax = new Vector2(12f + 360f, -(Layout.TopBarBottom + 10f));
            var builder = panel.gameObject.AddComponent<SetupPanel>();
            builder.game = game;
            builder.Build();
            ShowPerf();
            ShowControls(true);
        }

        private class SetupPanel : MonoBehaviour {
            public SkillsGame game;
            private RectTransform content;
            private bool dirty;
            private string saveName = "Start 1";
            private const string MoreKey = "V2.Setup.More";

            private void OnEnable() { if (game != null) game.Changed += MarkDirty; }
            private void OnDisable() { if (game != null) game.Changed -= MarkDirty; }
            private void MarkDirty() => dirty = true;

            private float built;

            private void LateUpdate() {
                // V2: at most ten times a second (dragging the robot changes it every frame).
                if (dirty && !InputEvents.TextInput.IsTyping && Time.unscaledTime - built > 0.1f) {
                    dirty = false;
                    Build();
                }
            }

            public void Build() {
                built = Time.unscaledTime;
                game.Changed -= MarkDirty;
                game.Changed += MarkDirty;
                // Rebuilt after every change (the wheel over a value changes it a step at a time): keep the scroll.
                var oldColumn = content != null ? content.Find("Frame/Column") as RectTransform : null;
                var scrolled = oldColumn != null ? oldColumn.anchoredPosition.y : 0f;
                if (content != null) Destroy(content.gameObject);
                var rect = (RectTransform)transform;
                // V2: the scrolling column above, and Start run / Exit in a footer that's always there (scrolling down
                // to Start run was awkward: the wheel over a row changes its value instead).
                var holder = Ui.Rect("Holder", rect).Fill(1, 1, 1, 1);
                content = holder;
                var frame = Ui.Rect("Frame", holder).Fill(1, 1, 1, 1);
                frame.offsetMin = new Vector2(0f, 62f);
                frame.gameObject.AddComponent<RectMask2D>();
                var footer = Ui.Rect("Footer", holder);
                footer.anchorMin = new Vector2(0f, 0f);
                footer.anchorMax = new Vector2(1f, 0f);
                footer.pivot = new Vector2(0.5f, 0f);
                footer.sizeDelta = new Vector2(0f, 62f);
                footer.anchoredPosition = Vector2.zero;
                Ui.Column(footer, 0f, new RectOffset(16, 16, 8, 8));
                var column = Ui.Rect("Column", frame);
                column.anchorMin = new Vector2(0f, 1f);
                column.anchorMax = new Vector2(1f, 1f);
                column.pivot = new Vector2(0.5f, 1f);
                column.sizeDelta = Vector2.zero;
                Ui.Column(column, 6f, new RectOffset(16, 16, 14, 16));
                column.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var scroll = frame.gameObject.AddComponent<ScrollRect>();
                scroll.CatchScroll();   // V2 (build 183): the wheel reaches it
                scroll.viewport = frame;
                scroll.content = column;
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 30f;

                // V2 (build 177, Design/mockups/GameSetup.png): small caps of the mode and game, then the panel's title.
                var caps = Ui.Text(column, "Caps", (game.ModeName + " · " + game.definition.Name).ToUpperInvariant(), 11.5f, Theme.TextFaint, Theme.SemiBold);
                caps.characterSpacing = 3f;
                caps.overflowMode = TextOverflowModes.Ellipsis;
                caps.Size(-1, 18f);
                var title = Ui.Text(column, "Title", "Set up your start", 21f, Theme.Text, Theme.Bold);
                title.Size(-1, 30f);
                var sub = Ui.Text(column, "Sub", game.SkillsRun ? Clock(game.definition.skillsSeconds) + (game.mode == SkillsGame.Mode.Programming ? " of robot code" : " of driving") : "0:15 autonomous + 1:45 driver", Theme.FontSmall, Theme.TextDim);
                sub.Size(-1, 20f);

                // V2 (build 80): set up as teams do it: pick the Quadrant on a map of the field, put the robot on a spot
                // lined up with the tiles, choose which way it faces, its preload; the rest is under More options.
                if (game.mode == SkillsGame.Mode.Match && game.online) {   // online, the lobby set the seat
                    var seat = Ui.Text(column, "Seat", (game.redAlliance ? "Red" : "Blue") + " Alliance · " + game.startQuadrant + " Quadrant (from the lobby)", Theme.FontSmall,
                        game.redAlliance ? new Color(0.95f, 0.45f, 0.45f) : new Color(0.45f, 0.65f, 1f), Theme.Medium);
                    seat.Size(-1, 26f);
                }
                else if (game.mode == SkillsGame.Mode.Match) {
                    // V2 (build 177): two pills in a track; the chosen one tinted in its Alliance's color with a dot
                    var track = Ui.Image(column, "Alliance", Theme.Field, Theme.Radius);
                    track.Size(-1, 40f);
                    Ui.Row(track.rectTransform, 4f, new RectOffset(4, 4, 4, 4));
                    foreach (var red in new[] { true, false }) {
                        var picked = game.redAlliance == red;
                        var c = red ? new Color(0.9f, 0.3f, 0.32f) : new Color(0.25f, 0.55f, 0.95f);
                        var b = Ui.Button(track.transform, red ? "Red" : "Blue", "", () => { game.PushUndo(); game.SetAlliance(red); }, false, Theme.RadiusSmall, Theme.FontSmall);
                        b.targetGraphic.color = picked ? new Color(c.r, c.g, c.b, 0.2f) : Color.clear;
                        b.gameObject.AddComponent<ThemeKeep>();
                        if (picked) {
                            var edge = b.gameObject.AddComponent<Outline>();
                            edge.effectColor = new Color(c.r, c.g, c.b, 0.85f);
                            edge.effectDistance = new Vector2(1f, -1f);
                        }
                        b.Size(-1, 32f, 1f);
                        foreach (var t in b.GetComponentsInChildren<TextMeshProUGUI>()) Destroy(t.gameObject);
                        var inner = Ui.Rect("Inner", b.transform).Fill();
                        Ui.Row(inner, 8f).childAlignment = TextAnchor.MiddleCenter;
                        var dot = Ui.Image(inner, "Dot", c);
                        dot.sprite = Theme.Circle;
                        dot.Size(8f, 8f);
                        var word = Ui.Text(inner, "Label", red ? "Red alliance" : "Blue alliance", Theme.FontSmall + 1f, picked ? c : Theme.TextDim, picked ? Theme.SemiBold : Theme.Medium);
                        word.Size(110f, 30f);
                        if (picked) word.gameObject.AddComponent<ThemeKeep>();
                    }
                }
                var highStakes = game.field != null && game.field.HighStakes;   // V2 (build 141): High Stakes starts on its Starting Line
                var pinnacle = game.field != null && game.field.Pinnacle;   // V2 (build 188): Pinnacle at a Loader
                if (pinnacle) {
                    var loaderNote = Ui.Text(column, "Loader note", "Your robot must touch one of your Alliance's Loaders (outlined). Drag it, or use the rows below.", Theme.FontSmall - 1f, Theme.TextFaint);
                    loaderNote.textWrappingMode = TextWrappingModes.Normal;
                    loaderNote.Size(-1, 50f);
                }
                else if (!highStakes) {
                StartMap.Make(column, game, 326f);
                var mapHint = Ui.Text(column, "Map hint", game.mode == SkillsGame.Mode.Match && !game.online
                        ? "Click your Quadrant, then along its wall"
                        : "Click along the wall to move the robot there", Theme.FontSmall - 1f, Theme.TextFaint, null, TextAlignmentOptions.Center);
                mapHint.Size(-1, 18f);
                }
                else {
                    var wip = Ui.Image(column, "Work in progress", new Color(0.98f, 0.73f, 0.23f, 0.92f), 6f);   // V2 (build 141)
                    wip.raycastTarget = false;
                    wip.Size(-1, 26f);
                    var wipText = Ui.Text(wip.transform, "Text", "Work in progress: High Stakes is still being finished",
                        Theme.FontSmall - 1f, new Color(0.12f, 0.1f, 0.05f, 1f), Theme.Medium, TextAlignmentOptions.Center);
                    wipText.rectTransform.Fill(8, 0, 8, 0);
                    wipText.raycastTarget = false;
                    var lineNote =Ui.Text(column, "Line note", "Your robot must touch or cross your Alliance's Starting Line (the white tape). Drag it along the line; the rows below move it.", Theme.FontSmall - 1f, Theme.TextFaint);
                    lineNote.textWrappingMode = TextWrappingModes.Normal;
                    lineNote.Size(-1, 50f);
                }

                // V2 (Beta 2): where along the wall, to 1/8" (the map, dragging the robot, or these), and which way it faces.
                var posRow = Labeled(column, "Spot", 36f);   // V2 (build 177): a label on the left, as the design
                var less = Ui.Button(posRow, "Less", "−", () => { game.PushUndo(); game.SlideBy(-0.125f); Audio.Sounds.Play(Audio.Sounds.Tick); }, false, 6f, Theme.FontBody);
                less.Size(34f, 30f);
                var posField = Ui.Field(posRow, "Along", Inch.Format(Mathf.Round(game.Slide * 8f) / 8f), text => {
                    var t = text.Trim().TrimEnd('"', ' ').Replace(" in", "");
                    if (float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || Inch.TryParse(t, out v)) { game.PushUndo(); game.SetSlide(v); }
                    else Interface.Interface.Say("That isn't a number", false);
                }, Theme.FontBody);
                posField.Size(-1, 30f, 1f);
                var more2 = Ui.Button(posRow, "More", "+", () => { game.PushUndo(); game.SlideBy(0.125f); Audio.Sounds.Play(Audio.Sounds.Tick); }, false, 6f, Theme.FontBody);
                more2.Size(34f, 30f);
                if (pinnacle) {   // V2 (build 188): the Alliance's other Loader instead of the wall's middle
                    var other = Ui.Button(posRow, "Other Loader", "Other Loader", () => { game.PushUndo(); game.OtherLoader(); Audio.Sounds.Play(Audio.Sounds.Tick); }, false, 6f, Theme.FontSmall);
                    other.Size(104f, 30f);
                    var spotText = Ui.Text(column, "Gaps", "From the middle of your wall", Theme.FontSmall - 1f, Theme.TextFaint);
                    spotText.Size(-1, 18f);
                }
                else {
                var centerButton = Ui.Button(posRow, "Center", "Center", () => { game.PushUndo(); game.SetSlide(0f); Audio.Sounds.Play(Audio.Sounds.Tick); }, false, 6f, Theme.FontSmall);
                centerButton.Size(70f, 30f);
                var (nearGap, farGap) = game.CornerGaps();
                var gapText = Ui.Text(column, "Gaps", "From the middle  ·  corners " + Inch.Format(Mathf.Round(nearGap * 8f) / 8f) + " / " + Inch.Format(Mathf.Round(farGap * 8f) / 8f), Theme.FontSmall - 1f, Theme.TextFaint);
                gapText.Size(-1, 18f);
                }
                if (highStakes || pinnacle) NumberRow(column, "From the wall", () => game.FromWall, v => { game.PushUndo(); game.SetFromWall(v); }, "\"");   // V2 (build 141, 188)

                var faceRow = Labeled(column, "Facing", 34f);
                foreach (var (label, turn) in new[] { ("Straight", 0f), ("45° left", -45f), ("45° right", 45f), ("Backwards", 180f) }) {
                    var on = Mathf.Abs(Mathf.DeltaAngle(game.Turn, turn)) < 0.5f;
                    var b = Ui.Button(faceRow, label, label, () => { game.PushUndo(); game.Face(turn); Audio.Sounds.Play(Audio.Sounds.Tick); }, on, 6f, Theme.FontSmall - 1f);
                    b.Size(-1, 28f);
                    foreach (var words in b.GetComponentsInChildren<TextMeshProUGUI>()) { words.rectTransform.offsetMin = new Vector2(3f, words.rectTransform.offsetMin.y); words.rectTransform.offsetMax = new Vector2(-3f, words.rectTransform.offsetMax.y); words.Fit(0.8f); }   // V2 (build 181): the four fit side by side
                }

                // Legal or not, in one line.
                var checks = game.Checks();
                var failed = checks.FirstOrDefault(c => !c.ok);
                // V2 (build 177): a tinted card: an icon, "Legal start" / "Not legal yet", and the rule to fix
                var isLegal = failed.rule == null;
                var tone = isLegal ? Theme.Success : Theme.Danger;
                var card = Ui.Image(column, "Status", new Color(tone.r, tone.g, tone.b, 0.13f), Theme.Radius);
                card.gameObject.AddComponent<ThemeKeep>();
                var cardEdge = card.gameObject.AddComponent<Outline>();
                cardEdge.effectColor = new Color(tone.r, tone.g, tone.b, 0.35f);
                cardEdge.effectDistance = new Vector2(1f, -1f);
                card.Size(-1, isLegal ? 58f : 76f);
                var cardIcon = Ui.Image(card.transform, "Icon", tone);
                cardIcon.sprite = Theme.Icon(isLegal ? "circle-check" : "circle-alert");
                cardIcon.preserveAspect = true;
                cardIcon.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(24f, -21f), new Vector2(18f, 18f));
                var statusText = Ui.Text(card.transform, "Status", isLegal ? "Legal start" : "Not legal yet", Theme.FontSmall + 1f, tone, Theme.SemiBold);
                statusText.rectTransform.anchorMin = new Vector2(0f, 1f);
                statusText.rectTransform.anchorMax = new Vector2(1f, 1f);
                statusText.rectTransform.pivot = new Vector2(0f, 1f);
                statusText.rectTransform.offsetMin = new Vector2(40f, -32f);
                statusText.rectTransform.offsetMax = new Vector2(-12f, -10f);
                var ruleText = Ui.Text(card.transform, "Rule", isLegal ? "Every start rule holds" : failed.rule   /* V2 (build 181): the list is in the tip */, Theme.FontSmall, Theme.Text);
                ruleText.textWrappingMode = TextWrappingModes.Normal;
                ruleText.overflowMode = TextOverflowModes.Ellipsis;
                ruleText.rectTransform.anchorMin = new Vector2(0f, 1f);
                ruleText.rectTransform.anchorMax = new Vector2(1f, 1f);
                ruleText.rectTransform.pivot = new Vector2(0f, 1f);
                ruleText.rectTransform.offsetMin = new Vector2(40f, isLegal ? -50f : -66f);
                ruleText.rectTransform.offsetMax = new Vector2(-12f, -30f);
                foreach (var t in new[] { cardIcon.gameObject, statusText.gameObject }) t.AddComponent<ThemeKeep>();
                card.raycastTarget = true;
                Ui.Tip(card, "The start rules", null, string.Join("\n", checks.Select(c => (c.ok ? "✓ " : "✗ ") + c.rule)));

                // The preload: placed for you against the robot's front; Move it to put it anywhere touching the robot.
                ToolOptions.Switch(column, game.preload ? Cap(game.PreloadName) : "No preload", game.preload, on => game.SetPreload(on));
                if (game.preload) {
                    var preRow = Row(column, "Preload", 32f);
                    var placing = game.setupTools != null && game.setupTools.mode == SetupTools.Mode.Preload;
                    var place = Ui.Button(preRow, "Move", placing ? "Done" : "Move the Preload", () => game.setupTools?.SetMode(placing ? SetupTools.Mode.Move : SetupTools.Mode.Preload), placing, 6f, Theme.FontSmall);
                    place.Size(-1, 30f);
                    if (game.customPreload != null) {
                        var resetPre = Ui.Button(preRow, "Reset", "Reset", () => game.ClearCustomPreload(), false, 6f, Theme.FontSmall);
                        resetPre.Size(70f, 30f);
                    }
                }

                // A match: the autonomous period.
                if (game.mode == SkillsGame.Mode.Match && !game.online) {
                    ToolOptions.Switch(column, "Autonomous first (0:15)"   /* V2 (build 181): fits the panel */, !game.skipAutonomous, on => game.SetSkipAutonomous(!on));
                }

                // V2 (build 80): everything else, folded away.
                // V2 (build 142, Docs/Arena plan.md): not in online matches: there the setup is only the map, the spot, the
                // facing, the preload and Ready, against a timer.
                var moreOpen = !game.online && UnityEngine.PlayerPrefs.GetInt(MoreKey, 0) == 1;
                if (!game.online) {
                var moreButton = Ui.Button(column, "More", "", () => {
                    UnityEngine.PlayerPrefs.SetInt(MoreKey, moreOpen ? 0 : 1);
                    dirty = true;
                }, false, 6f, Theme.FontSmall);
                moreButton.targetGraphic.color = Color.clear;   // V2 (build 177): a quiet link with a chevron
                moreButton.Size(-1, 32f);
                foreach (var t in moreButton.GetComponentsInChildren<TextMeshProUGUI>()) Destroy(t.gameObject);
                var chevron = Ui.Image(moreButton.transform, "Chevron", Theme.TextDim);
                chevron.sprite = Theme.Icon(moreOpen ? "chevron-down" : "chevron-right");
                chevron.preserveAspect = true;
                chevron.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(14f, 14f));
                var moreWords = Ui.Text(moreButton.transform, "Label", (moreOpen ? "Fewer options" : "More options")   /* V2 (build 181): what is in it is in the tip */, Theme.FontSmall + 0.5f, Theme.Text, Theme.SemiBold);
                moreWords.rectTransform.Fill(28, 0, 4, 0);
                Ui.Tip(moreButton, "More options", null, "The robot's front, exact numbers, Line up and Measure, saved starts, the alignment tool and the full checklist.");
                }
                if (moreOpen) {
                    // The robot.
                    Dialog.Heading(column, "Robot");
                    var fits = game.depth <= 18.02f && game.width <= 18.02f && game.height <= 18.02f;
                    var size = Ui.Text(column, "Size", $"{game.buildName} · length {SkillsGame.Number(game.depth)}\" · width {SkillsGame.Number(game.width)}\" · height {SkillsGame.Number(game.height)}\"", Theme.FontSmall, fits ? Theme.TextDim : Theme.Danger);
                    size.Size(-1, 20f);
                    var frontRow = Row(column, "Front", 34f);
                    foreach (var name in SkillsGame.FrontNames) {
                        var selected = game.FrontName == name;
                        var b = Ui.Button(frontRow, name, name, () => game.SetFront(name), selected, 6f, Theme.FontSmall);
                        b.Size(48f, 30f);
                    }
                    Ui.Tip(frontRow, "The robot's front", null, "Which side of the build is its front (the yellow arrow points to it). Headings are the way the front faces.");

                    // V2: the robot always touches its wall (SG1): where along it, and which way it's turned.
                    Dialog.Heading(column, "Start position");
                    var note = Ui.Text(column, "Frame", "Your robot starts touching the wall (SG1). Drag it on the field to slide it along the wall; drag the blue ring to turn it.", Theme.FontSmall - 1f, Theme.TextFaint);
                    note.textWrappingMode = TextWrappingModes.Normal;
                    note.Size(-1, 34f);
                    NumberRow(column, "Along wall", () => game.Slide, game.SetSlide, "\"");
                    // V2: how far the robot's footprint is from each end of its wall (teams measure from the corners).
                    var (toNear, toFar) = game.CornerGaps();
                    var gaps = Ui.Text(column, "Gaps", "Gap to the corners: " + Inch.Format(toNear) + " (−) · " + Inch.Format(toFar) + " (+)", Theme.FontSmall - 1f, Theme.TextDim);
                    gaps.Size(-1, 20f);
                    NumberRow(column, "Angle", () => game.Turn, game.SetTurn, "°");
                    var aiming = game.setupTools != null && game.setupTools.mode == SetupTools.Mode.Aim;
                    var aim = Ui.Button(column, "Aim", aiming ? "Click a Goal or a spot…" : "Aim at a Goal…", () => game.setupTools?.SetMode(aiming ? SetupTools.Mode.Move : SetupTools.Mode.Aim), aiming, 6f, Theme.FontSmall);
                    aim.Size(-1, 30f);
                    var nudges = Row(column, "Nudge", 32f);
                    foreach (var (label, action) in new (string, System.Action)[] {
                                 ("Slide −", () => { game.PushUndo(); game.SlideBy(-0.25f); }), ("Slide +", () => { game.PushUndo(); game.SlideBy(0.25f); }),
                                 ("Turn −", () => { game.PushUndo(); game.TurnBy(-5f); }), ("Turn +", () => { game.PushUndo(); game.TurnBy(5f); }),
                             }) {
                        var b = Ui.Button(nudges, label, label, action, false, 5f, Theme.FontSmall);
                        b.Size(-1, 30f);
                    }
                    var hint = Ui.Hint(column, "Arrows", "slide", "Q/E", "turn", "Ctrl+Z", "undo");
                    hint.Size(-1, 22f);
                    var tools = Row(column, "Tools", 34f);
                    var square = Ui.Button(tools, "Square", "Square to the wall", () => { game.PushUndo(); game.SetTurn(0f); }, false, 6f, Theme.FontSmall);
                    square.Size(-1, 30f);
                    var reset = Ui.Button(tools, "Default", "Default start", () => { game.PushUndo(); game.DefaultStart(); }, false, 6f, Theme.FontSmall);
                    reset.Size(-1, 30f);

                    // V2: Line up (a simple mate) and Measure, on the field.
                    Dialog.Heading(column, "Line up and measure");
                    var modes = Row(column, "Modes", 34f);
                    var setupTools = game.setupTools;
                    foreach (var (label, m, tip) in new[] {
                                 ("Line up", SetupTools.Mode.LineUp, "Click a face or point on your robot, then a face on the alignment tool or the field: the robot goes against it (turning to face it when you picked a face), still touching its wall."),
                                 ("Measure", SetupTools.Mode.Measure, "Click two points on the robot, the tool or the field: the distance, and how far apart they are along X, Y and up."),
                             }) {
                        var on = setupTools != null && setupTools.mode == m;
                        var b = Ui.Button(modes, label, label, () => setupTools?.SetMode(on ? SetupTools.Mode.Move : m), on, 6f, Theme.FontSmall);
                        b.Size(-1, 30f);
                        Ui.Tip(b, label, "Esc stops", tip);
                    }
                    if (setupTools != null) {
                        var instructions = Ui.Text(column, "Instructions", setupTools.Instructions, Theme.FontSmall - 1f, setupTools.mode == SetupTools.Mode.Move ? Theme.TextFaint : Theme.Accent);
                        instructions.textWrappingMode = TextWrappingModes.Normal;
                        instructions.Size(-1, 34f);
                        if (setupTools.Readout.Length > 0) {
                            var readout = Ui.Text(column, "Readout", setupTools.Readout, Theme.FontSmall, Theme.Dimension, Theme.Medium);
                            readout.textWrappingMode = TextWrappingModes.Normal;
                            readout.Size(-1, 34f);
                        }
                        if (!string.IsNullOrEmpty(setupTools.message)) {
                            var said = Ui.Text(column, "Message", setupTools.message, Theme.FontSmall - 1f, Theme.Warning);
                            said.textWrappingMode = TextWrappingModes.Normal;
                            said.Size(-1, 34f);
                        }
                    }

                    // Saved starts.
                    Dialog.Heading(column, "Saved starts");
                    var names = game.StartNames();
                    if (names.Count > 0) {
                        var useRow = Row(column, "Use", 34f);
                        // V2: a button naming the start in use (a choice with nothing picked showed blank)
                        var current = names.IndexOf(game.lastStart);
                        var use = Ui.Button(useRow, "Use", current >= 0 ? game.lastStart + "  …" : $"Use a saved start ({names.Count})…",
                            () => Popup.Open((RectTransform)useRow, names.ToArray(), current, i => game.UseStart(names[i])), current >= 0, 6f, Theme.FontSmall);
                        use.Size(200f, 30f);
                        var del = Ui.Button(useRow, "Delete", "Delete…", () => Popup.Open((RectTransform)useRow, names.ToArray(), -1, i => game.DeleteStart(names[i])), false, 6f, Theme.FontSmall);
                        del.Size(-1, 30f);
                    }
                    var saveRow = Row(column, "Save", 34f);
                    var field = Ui.Field(saveRow, "Name", saveName, v => saveName = string.IsNullOrWhiteSpace(v) ? saveName : v.Trim(), Theme.FontSmall);
                    field.Size(180f, 30f);
                    var save = Ui.Button(saveRow, "Save", "Save this start", () => game.SaveStart(saveName), false, 6f, Theme.FontSmall);
                    save.Size(-1, 30f);

                    // V2: the alignment tool from a build file or a saved group; it appears beside the robot.
                    Dialog.Heading(column, "Alignment tool");
                    if (game.tool == null) {
                        var loadRow = Row(column, "Load", 34f);
                        var load = Ui.Button(loadRow, "Load tool", "Build file…", game.LoadTool, false, 6f, Theme.FontSmall);
                        load.Size(-1, 30f);
                        Button groups = null;
                        groups = Ui.Button(loadRow, "Groups", "Saved group…", () => {
                            var names = Builds.SavedGroups.Names();
                            if (names.Count == 0) {
                                Interface.Interface.Say("No saved groups yet: in build mode, right-click a part > Save group", false);
                                return;
                            }
                            Popup.Open((RectTransform)groups.transform, names.ToArray(), -1, i => game.LoadToolGroup(names[i]));
                        }, false, 6f, Theme.FontSmall);
                        groups.Size(-1, 30f);
                        var toolNote = Ui.Text(column, "Tool Note", "Build your jig as its own build (or save it as a group). It appears beside your robot against the wall: drag it to move it (it sits flat on a wall when it's near one), drag its ring to turn it, then Line up your robot against it. It's removed when the run starts, like a real one.", Theme.FontSmall - 1f, Theme.TextFaint);
                        toolNote.textWrappingMode = TextWrappingModes.Normal;
                        toolNote.Size(-1, 66f);
                    }
                    else {
                        var toolRow = Row(column, "Tool", 32f);
                        var toolName = Ui.Text(toolRow, "Name", game.toolName, Theme.FontSmall, Theme.Text, Theme.Medium);
                        toolName.Size(-1, 30f, 1f);
                        var beside = Ui.Button(toolRow, "Beside", "Beside robot", () => { game.PushUndo(); game.ToolBesideRobot(); }, false, 6f, Theme.FontSmall);
                        beside.Size(-1, 30f);
                        var remove = Ui.Button(toolRow, "Remove", "Remove", () => game.RemoveTool(), false, 6f, Theme.FontSmall);
                        remove.Size(-1, 30f);
                        NumberRow(column, "Tool X", () => game.toolX, v => game.SetTool(v, game.toolY, game.toolHeading), "\"");
                        NumberRow(column, "Tool Y", () => game.toolY, v => game.SetTool(game.toolX, v, game.toolHeading), "\"");
                        NumberRow(column, "Tool heading", () => game.toolHeading, v => game.SetTool(game.toolX, game.toolY, v), "°");
                    }

                    // The checklist.
                    Dialog.Heading(column, game.field != null && game.field.Pinnacle ? "Legal start (Pinnacle)" : highStakes ? "Legal start (SG1, SG2, SG5)" : game.SkillsRun ? "Legal start (SG1, RSC2)" : "Legal start (SG1, SG5)");
                    foreach (var (rule, ok) in game.Checks()) {
                        var check = Row(column, "Check", 22f);
                        var dot = Ui.Image(check, "Dot", ok ? Theme.Success : Theme.Danger);
                        dot.sprite = Theme.Circle;
                        dot.Size(10f, 10f);
                        var line = Ui.Text(check, "Rule", rule, Theme.FontSmall, ok ? Theme.Text : Theme.Danger);
                        line.Size(-1, 22f, 1f);
                    }

                }

                var buttons = Row(footer, "Buttons", 46f);
                if (game.online) {   // V2: an online match: Ready (the host starts once everyone is), or leave
                    if (game.onlineLocked) {
                        var wait = Ui.Text(buttons, "Waiting", "Ready: waiting for the other players…", Theme.FontBody, Theme.Success, Theme.Medium);
                        wait.Size(-1, 40f, 1f);
                    }
                    else {
                        var ready = Ui.Button(buttons, "Ready", "Ready", () => game.onlineReady?.Invoke(), true, 7f, Theme.FontBody + 1f);
                        ready.Size(170f, 40f);
                        Ui.Tip(ready, "Ready", null, "Your start is sent to the others and can't change; the match starts when everyone is ready. "
                                                     + "When the time runs out you're made ready where you are (at the default start if yours isn't legal).");
                        // V2 (build 142): the time left to set up, on the button.
                        var label = ready.GetComponentInChildren<TextMeshProUGUI>();
                        if (label != null && game.onlineSetupUntil > 0f) label.gameObject.AddComponent<SetupCountdown>().game = game;
                    }
                    var leave = Ui.Button(buttons, "Leave", "Leave match", game.Exit, false, 7f);
                    leave.Size(-1, 40f);
                }
                else {
                // V2 (build 177): Exit on the left, the wide accent Start with a play icon
                var exit = Ui.Button(buttons, "Exit", "Exit", game.Exit, false, Theme.Radius);
                exit.Size(78f, 44f);
                var start = Ui.Button(buttons, "Start", game.mode == SkillsGame.Mode.Match ? "    Start match" : "    Start run", game.StartRun, true, Theme.Radius, Theme.FontBody + 1f);
                start.Size(-1, 44f, 1f);
                var startWords = start.GetComponentInChildren<TextMeshProUGUI>();
                if (startWords != null) startWords.fontStyle = FontStyles.Bold;
                var play = Ui.Image(start.transform, "Icon", Theme.OnAccent);
                play.sprite = Theme.Icon("play");
                play.preserveAspect = true;
                play.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;   // (the button's label layout would stretch it)
                play.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-58f, 0f), new Vector2(16f, 16f));
                }

                if (scrolled > 0f) {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(column);
                    column.anchoredPosition = new Vector2(0f, Mathf.Min(scrolled, Mathf.Max(0f, column.rect.height - frame.rect.height)));
                }
            }

            private static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

            // The next spot to the robot's left (-1) or right (+1); between spots, the nearest that way.
            private void StepSpot(int way) {
                var spots = game.Spots();
                if (spots.Count == 0) {
                    Interface.Interface.Say("No spot on the tiles is legal at this angle: square it to the wall or move it by hand", false);
                    return;
                }
                // The list runs from the robot's left to its right: work in that order's positions.
                var now = game.Slide;
                var first = spots[0].slide;
                var last = spots[spots.Count - 1].slide;
                var leftToRight = last > first ? 1f : -1f;
                var order = spots.Select((sp, i) => (sp, i)).ToList();
                var cur = order.FindIndex(o => Mathf.Abs(o.sp.slide - now) < 0.05f);
                int target;
                if (cur >= 0) target = Mathf.Clamp(cur + way, 0, spots.Count - 1);
                else {
                    var pos = now * leftToRight;
                    target = way > 0 ? order.FindIndex(o => o.sp.slide * leftToRight > pos) : order.FindLastIndex(o => o.sp.slide * leftToRight < pos);
                    if (target < 0) target = way > 0 ? spots.Count - 1 : 0;
                }
                game.PushUndo();
                game.SetSlide(spots[target].slide);
                Audio.Sounds.Play(Audio.Sounds.Tick);
            }

            // V2 (build 177): a row with its name on the left (Spot / Facing), the controls filling the rest.
            private static RectTransform Labeled(RectTransform parent, string name, float height) {
                var row = Row(parent, name, height);
                row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
                var label = Ui.Text(row, "Name", name, Theme.FontSmall + 1f, Theme.TextDim, Theme.Medium);
                label.Size(58f, height);
                return row;
            }

            private static RectTransform Row(RectTransform parent, string name, float height) {
                var row = Ui.Rect(name, parent);
                Ui.Row(row, 6f);
                row.Size(-1, height);
                return row;
            }

            private static void Nudge(RectTransform row, string label, System.Action action) {
                var b = Ui.Button(row, label, label, action, false, 5f, Theme.FontSmall);
                b.Size(44f, 30f);
            }

            // The wheel over a row steps it: inches by 1/4" (Shift 1/16", Ctrl 1"), degrees by 5° (Shift 0.5°, Ctrl 15°).
            private static void NumberRow(RectTransform parent, string label, System.Func<float> get, System.Action<float> set, string unit) {
                var value = get();
                var row = Dialog.Row(parent, label, 34f, 110f);
                var degrees = unit == "°";
                var hit = row.gameObject.AddComponent<Image>();   // the whole row takes the wheel, not just its box
                hit.color = Color.clear;
                row.gameObject.AddComponent<WheelStep>().step = direction => {
                    value = get();
                    var keyboard = UnityEngine.InputSystem.Keyboard.current;
                    var shift = keyboard != null && keyboard.shiftKey.isPressed;
                    var ctrl = keyboard != null && (keyboard.ctrlKey.isPressed || keyboard.leftCommandKey.isPressed);
                    var step = degrees ? (shift ? 0.5f : ctrl ? 15f : 5f) : (shift ? 0.0625f : ctrl ? 1f : 0.25f);
                    set(value + direction * step);
                    Audio.Sounds.Play(Audio.Sounds.Tick);
                };
                Ui.Tip(row, label, null, degrees ? "Turn the wheel over it: 5° a step (Shift 0.5°, Ctrl 15°)" : "Turn the wheel over it: 1/4\" a step (Shift 1/16\", Ctrl 1\")");
                var field = Ui.Field(row, "Value", SkillsGame.Number(value), text => {
                    var t = text.Trim().TrimEnd('"', '°', ' ').Replace(" in", "");
                    if (float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || Inch.TryParse(t, out v)) set(v);
                    else Interface.Interface.Say("That isn't a number", false);
                }, Theme.FontBody);
                field.Size(140f, 30f);
                var u = Ui.Text(row, "Unit", unit, Theme.FontBody, Theme.TextDim);
                u.Size(20f, 30f);
            }
        }

        // V2 (build 80): a top view of the field in the setup panel (Resources/Games/Override Map.png, 152" across, the
        // field frame: +X right toward blue, +Y up away from the audience). It shows the Quadrants' start zones (the ones
        // you may pick brighter, yours filled), the tile seams along your wall and the robot. Click a Quadrant of your
        // Alliance to start there; click or drag along your wall to put the robot there (snapped to the tile spots,
        // Shift: free).
        private class StartMap : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IPointerUpHandler {
            private const float MapInches = 152f;
            private SkillsGame game;
            private ShapeGraphic shapes;
            private RectTransform rect;

            public static void Make(RectTransform parent, SkillsGame game, float size) {
                var holder = Ui.Rect("Map", parent);
                holder.Size(-1, size);
                var box = Ui.Image(holder, "Frame", Color.black, 8f, true).rectTransform;
                box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
                box.sizeDelta = new Vector2(size, size);
                var picture = Ui.Rect("Picture", box).Fill(2, 2, 2, 2);
                var raw = picture.gameObject.AddComponent<RawImage>();
                raw.texture = Resources.Load<Texture2D>("Games/Override Map");
                raw.raycastTarget = true;
                var map = picture.gameObject.AddComponent<StartMap>();
                map.game = game;
                map.rect = picture;
                map.shapes = ShapeGraphic.Create(picture);
            }

            private Vector2 ToMap(Vector2 field) => field / MapInches * rect.rect.width;
            private Vector2 ToField(Vector2 local) => local / rect.rect.width * MapInches;
            private bool CanPick => game.mode == SkillsGame.Mode.Match && !game.online;

            private IEnumerable<Quadrant> Mine => game.SkillsRun ? new[] { Quadrant.Left }
                : game.redAlliance ? new[] { Quadrant.Left, Quadrant.Bottom } : new[] { Quadrant.Right, Quadrant.Top };

            private void LateUpdate() {
                if (game == null || rect == null) return;
                shapes.Clear();
                var h = GameField.Half;
                foreach (Quadrant q in new[] { Quadrant.Left, Quadrant.Bottom, Quadrant.Right, Quadrant.Top }) {
                    var a = ToMap(SkillsGame.FromLeft(q, new Vector2(-h, -h)));
                    var b = ToMap(SkillsGame.FromLeft(q, new Vector2(-h, h)));
                    var c = Vector2.zero;
                    var redSide = q == Quadrant.Left || q == Quadrant.Bottom;
                    var tint = redSide ? new Color(0.95f, 0.25f, 0.25f) : new Color(0.25f, 0.5f, 1f);
                    var mine = Mine.Contains(q);
                    var picked = q == game.StartQuadrant;
                    if (picked) shapes.Triangle(a, b, c, new Color(tint.r, tint.g, tint.b, 0.35f));
                    shapes.Polyline(new List<Vector2> { a, b, c }, new Color(tint.r, tint.g, tint.b, picked ? 1f : mine && CanPick ? 0.7f : 0.25f), picked ? 2.5f : 1.5f, true);
                }
                // The tile seams along your wall (24" apart, through the field's middle).
                var qn = game.StartQuadrant;
                foreach (var s in new[] { -48f, -24f, 0f, 24f, 48f }) {
                    var on = ToMap(SkillsGame.FromLeft(qn, new Vector2(-h, s)));
                    var inward = ToMap(SkillsGame.FromLeft(qn, new Vector2(-h + 6f, s)));
                    shapes.Line(on, inward, new Color(1f, 1f, 1f, 0.8f), 1.5f);
                }
                // The robot, its front marked.
                var corners = game.Corners().Select(ToMap).ToList();
                shapes.Quad(corners[0], corners[1], corners[2], corners[3], new Color(1f, 0.85f, 0.2f, 0.85f));
                shapes.Polyline(corners, Color.black, 1.2f, true);
                var middle = new Vector2(game.x, game.y);
                shapes.Line(ToMap(middle), ToMap(middle + SkillsGame.Dir(game.heading) * (game.depth / 2f + 4f)), Color.black, 2f);
            }

            private Vector2 Local(UnityEngine.EventSystems.PointerEventData e) {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var local);
                return local;
            }

            public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) {
                if (e.button != UnityEngine.EventSystems.PointerEventData.InputButton.Left || game.state != SkillsGame.State.Setup) return;
                var p = ToField(Local(e));
                var q = GameField.QuadrantOf(p);
                if (CanPick && q != game.StartQuadrant && Mine.Contains(q)) {
                    game.PushUndo();
                    game.SetQuadrant(q);
                    Audio.Sounds.Play(Audio.Sounds.Tick);
                    return;
                }
                game.PushUndo();
                MoveTo(p);
            }

            public void OnDrag(UnityEngine.EventSystems.PointerEventData e) {
                if (game.state != SkillsGame.State.Setup) return;
                MoveTo(ToField(Local(e)));
            }

            // Let go somewhere that breaks a start rule (a Load Zone, touching a Goal): the nearest legal spot.
            public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) {
                if (game.state != SkillsGame.State.Setup || (game.online && game.onlineLocked)) return;
                if (!game.Legal) game.KeepLegal();
            }

            private void MoveTo(Vector2 p) {
                if (game.online && game.onlineLocked) return;
                var slide = SkillsGame.ToLeft(game.StartQuadrant, p).y;
                var k = UnityEngine.InputSystem.Keyboard.current;
                if (k == null || !k.shiftKey.isPressed) slide = game.SnapSlide(slide, out _);
                game.SetSlide(slide);
            }
        }

        // ------------------------------------------------------------------ the run

        // The HUD's score card's bottom, in screen pixels from the top (0 without one).
        private static float HudBottom() {
            var card = hud != null ? hud.Find("Score Card") as RectTransform : null;
            if (card == null) return 0f;
            var corners = new Vector3[4];
            card.GetWorldCorners(corners);
            var canvas = card.GetComponentInParent<Canvas>();
            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var lowest = float.MaxValue;
            foreach (var c in corners) lowest = Mathf.Min(lowest, RectTransformUtility.WorldToScreenPoint(cam, c).y);
            return Screen.height - lowest;
        }

        public static void ShowHud(SkillsGame game) {
            CloseAll();
            var root = Ui.Rect("Game HUD", Interface.Interface.Root).Fill();
            hud = root;
            var h = root.gameObject.AddComponent<Hud>();
            h.game = game;
            h.Build();
            ShowPerf();
            ShowControls(false);
        }

        private class Hud : MonoBehaviour {
            public SkillsGame game;
            private TextMeshProUGUI clock, scoreText, details, countdown, loadsTitle, label, redScore, blueScore;
            private Image periodChip;
            private RectTransform detailsBox;
            private readonly System.Collections.Generic.Dictionary<string, TextMeshProUGUI> loadLabels = new();
            private Button loaderButton, raiseButton;

            public void Build() {
                // V2 (build 177, the approved design: Design/mockups/MatchHud.png): a match shows RED and BLUE in their
                // colors either side of the clock and its period; skills runs the clock beside the score. What scores is a
                // line under the card.
                var match = game.mode == SkillsGame.Mode.Match;
                var card = Ui.Panel(transform, "Score Card", Theme.Panel, Theme.RadiusPanel).rectTransform;
                card.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(Layout.TopBarBottom + 10f)), new Vector2(match ? 400f : 360f, 92f));
                card.gameObject.AddComponent<RectMask2D>();
                TextMeshProUGUI Side(string name, Color back, float x0, float x1, out TextMeshProUGUI caps) {
                    var block = Ui.Image(card, name, back);
                    block.gameObject.AddComponent<ThemeKeep>();
                    block.rectTransform.anchorMin = new Vector2(x0, 0f);
                    block.rectTransform.anchorMax = new Vector2(x1, 1f);
                    block.rectTransform.offsetMin = block.rectTransform.offsetMax = Vector2.zero;
                    caps = Ui.Text(block.transform, "Caps", name.ToUpperInvariant(), 12f, new Color(1f, 1f, 1f, 0.85f), Theme.Bold, TextAlignmentOptions.Center);
                    caps.characterSpacing = 4f;
                    caps.gameObject.AddComponent<ThemeKeep>();
                    caps.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(130f, 18f));
                    var number = Ui.Text(block.transform, "Score", "0", 40f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
                    number.gameObject.AddComponent<ThemeKeep>();
                    number.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(130f, 52f));
                    return number;
                }
                if (match) {
                    redScore = Side("Red", new Color(0.8f, 0.17f, 0.2f), 0f, 0.33f, out _);
                    blueScore = Side("Blue", new Color(0.04f, 0.45f, 0.82f), 0.67f, 1f, out _);
                }
                else {
                    scoreText = Side("Score", Theme.Accent, 0.55f, 1f, out _);
                }
                var middle = Ui.Rect("Middle", card);
                middle.anchorMin = new Vector2(match ? 0.33f : 0f, 0f);
                middle.anchorMax = new Vector2(match ? 0.67f : 0.55f, 1f);
                middle.offsetMin = middle.offsetMax = Vector2.zero;
                clock = Ui.Text(middle, "Clock", "1:00", 34f, Theme.Text, Theme.Bold, TextAlignmentOptions.Center);
                clock.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(140f, 44f));
                var chip = Ui.Image(middle, "Period", new Color(0.19f, 0.73f, 0.45f, 0.18f), 4f);
                chip.gameObject.AddComponent<ThemeKeep>();
                chip.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(104f, 22f));
                label = Ui.Text(chip.transform, "Label", "DRIVER", 11.5f, new Color(0.3f, 0.85f, 0.55f), Theme.Bold, TextAlignmentOptions.Center);
                label.characterSpacing = 3f;
                label.gameObject.AddComponent<ThemeKeep>();
                label.rectTransform.Fill();
                periodChip = chip;
                var detailBox = Ui.Panel(transform, "Score Details", Theme.Panel, Theme.Radius).rectTransform;
                detailBox.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(Layout.TopBarBottom + 10f + 92f + 8f)), new Vector2(560f, 40f));
                details = Ui.Text(detailBox, "Details", "", 14f, Theme.Text, Theme.Medium, TextAlignmentOptions.Center);
                details.textWrappingMode = TextWrappingModes.Normal;
                details.rectTransform.Fill(14, 4, 14, 4);
                detailsBox = detailBox;

                // Match Loads.
                var loads = Ui.Panel(transform, "Match Loads", Theme.Panel, 12f).rectTransform;
                if (game.field != null && game.field.HighStakes) loads.gameObject.SetActive(false);   // V2 (build 141): High Stakes has none
                loads.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 14f), new Vector2(300f, 118f + 38f * game.matchLoads.Count));
                var column = Ui.Rect("Column", loads).Fill(14, 12, 14, 12);
                Ui.Column(column, 6f);
                loadsTitle = Ui.Text(column, "Title", "Match Loads (" + (game.Red ? "red" : "blue") + " Loaders)", Theme.FontBody, Theme.Text, Theme.Medium);
                loadsTitle.Size(-1, 22f);
                foreach (var kind in new System.Collections.Generic.List<string>(game.matchLoads.Keys)) {   // V2: Skills' or the match's
                    var b = Ui.Button(column, kind, null, () => game.DropMatchLoad(kind), false, 6f, Theme.FontSmall);
                    b.Size(-1, 32f);
                    var text = Ui.Text(b.transform, "Text", "", Theme.FontSmall, Theme.Text, Theme.Medium, TextAlignmentOptions.Center);
                    text.rectTransform.Fill();
                    loadLabels[kind] = text;
                }
                loaderButton = Ui.Button(column, "Loader", null, () => { game.loader = 1 - game.loader; Refresh(); Interface.Interface.Say("Match Loads go into the " + (game.loader == 0 ? "first" : "second") + (game.Red ? " red" : " blue") + " Loader", true); }, false, 6f, Theme.FontSmall);
                loaderButton.Size(-1, 30f);
                var loaderText = Ui.Text(loaderButton.transform, "Text", "", Theme.FontSmall, Theme.TextDim, null, TextAlignmentOptions.Center);
                loaderText.rectTransform.Fill();
                // V2: the drive team raises the Loader so a robot can take the bottom Match Load out.
                raiseButton = Ui.Button(column, "Raise", null, game.ToggleLoader, false, 6f, Theme.FontSmall);
                raiseButton.Size(-1, 30f);
                var raiseText = Ui.Text(raiseButton.transform, "Text", "", Theme.FontSmall, Theme.Text, Theme.Medium, TextAlignmentOptions.Center);
                raiseText.rectTransform.Fill();

                // End / back.
                if (game.online) {   // V2: an online match runs to its end; leaving leaves the robot switched off
                    var leave = Ui.Button(transform, "Leave", "Leave match", game.Exit, false, 7f);
                    ((RectTransform)leave.transform).Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-14f, 14f), new Vector2(150f, 40f));
                    var players = Ui.Button(transform, "Players", "Players…", Online.OnlineMatch.PlayersDialog, false, 7f);
                    ((RectTransform)players.transform).Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-174f, 14f), new Vector2(150f, 40f));
                    Ui.Tip(players, "Players", null, "Who's playing: report a player, or vote to kick one.");
                }
                else {
                var end = Ui.Button(transform, "End", "End run (Esc)", () => game.EndRun(), false, 7f);
                ((RectTransform)end.transform).Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-14f, 14f), new Vector2(150f, 40f));
                var setupButton = Ui.Button(transform, "Setup", "Back to setup", game.BackToSetup, false, 7f);
                ((RectTransform)setupButton.transform).Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-174f, 14f), new Vector2(150f, 40f));
                }

                countdown = Ui.Text(transform, "Countdown", "", 140f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
                countdown.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(600f, 200f));
                countdown.outlineWidth = 0.15f;
                countdown.outlineColor = new Color32(0, 0, 0, 180);
                countdown.gameObject.AddComponent<ThemeKeep>();   // V2 (build 177): white in every theme

                game.Changed += Refresh;
                Refresh();
            }

            private void OnDestroy() {
                if (game != null) game.Changed -= Refresh;
            }

            private void Refresh() {
                if (details == null) return;
                var s = game.score;
                if (redScore != null) {   // V2 (build 177): a match: both Alliances in their blocks
                    redScore.text = s.red.ToString();
                    blueScore.text = s.blue.ToString();
                }
                if (scoreText != null) scoreText.text = s.total.ToString();
                details.text = s.details.Count > 0 ? string.Join("\n", s.details) : (game.state == SkillsGame.State.Countdown ? "Get ready…" : game.field != null && game.field.HighStakes
                    ? "Score Rings on stakes (Top Ring 3), put Mobile Goals in corners, climb the Ladder"   // V2 (build 141)
                    : game.field != null && game.field.Pinnacle
                    ? "Stack pins on goals: your color 5 (neutral goals 7), yellow where the zone's Roller shows your color, the center goal 10"   // V2 (build 188)
                    : "Stack pins on goals: red halves in red Quadrants, blue in blue, yellow where your Toggle is set");
                if (detailsBox != null) detailsBox.sizeDelta = new Vector2(560f, Mathf.Clamp(details.GetPreferredValues(details.text, 532f, 0f).y + 14f, 36f, 140f));
                foreach (var (kind, text) in loadLabels) {
                    game.matchLoads.TryGetValue(kind, out var left);
                    text.text = $"{char.ToUpper(SkillsGame.LoadName(kind)[0])}{SkillsGame.LoadName(kind).Substring(1)}  ({left} left)";
                }
                loaderButton.GetComponentInChildren<TextMeshProUGUI>().text = "Into the " + (game.loader == 0 ? "first" : "second") + (game.Red ? " red" : " blue") + " Loader (click to switch)";
                var key = Tools.Keybinds.Label("RaiseLoader");   // V2 (build 88): its key
                raiseButton.GetComponentInChildren<TextMeshProUGUI>().text = (game.LoaderUp ? "Lower the Loaders" : "Raise the Loaders") + (key != "" ? "  (" + key + ")" : "");
            }

            private void Update() {
                if (game == null || clock == null) return;
                // V2 (build 88): the Loader's key, while the run is on (not while typing).
                var highStakes = game.field != null && game.field.HighStakes;   // V2 (build 141): no Loaders
                if (!highStakes && game.state == SkillsGame.State.Running && !InputEvents.TextInput.IsTyping && Tools.Keybinds.Pressed("RaiseLoader")) game.ToggleLoader();
                // V2 (Beta 2): looking toward one of your Loaders (on screen, near the middle) in driver control: its key, by it
                if (!highStakes && game.state == SkillsGame.State.Running && !game.InAutonomous && game.field != null && Camera.main != null) {
                    var key = Tools.Keybinds.Label("RaiseLoader");
                    for (var i = 0; i < 2 && key != ""; i++) {
                        var world = game.field.LoaderDrop(i, game.Red);
                        var v = Camera.main.WorldToViewportPoint(world);
                        if (v.z <= 0f || v.z > 220f || v.x < 0.2f || v.x > 0.8f || v.y < 0.15f || v.y > 0.9f) continue;
                        var at = (Vector2)Camera.main.WorldToScreenPoint(world + Vector3.up * 4f);
                        // V2: never over the timer and score (the card sits above its point: keep its point under them)
                        var top = hud != null ? Screen.height - HudBottom() - 8f : Screen.height;
                        var room = 120f * Screen.height / 1080f;   // (the card and its gap above the point)
                        if (at.y > top - room) at.y = top - room;
                        KeyHint.Card(key, "Loaders", game.LoaderUp ? "Lower them" : "Raise them", at);
                        break;
                    }
                }
                // V2: a match shows its period (autonomous counts its own 0:15).
                clock.text = Clock(game.InAutonomous ? game.timeLeft - SkillsGame.DriverSeconds : game.timeLeft);
                if (label != null) {   // V2 (build 177): the period chip
                    var auto = game.mode == SkillsGame.Mode.Programming || game.InAutonomous;
                    var word = game.mode == SkillsGame.Mode.Programming ? "PROGRAM" : game.mode == SkillsGame.Mode.Skills ? "SKILLS" : game.InAutonomous ? "AUTONOMOUS" : "DRIVER";
                    if (label.text != word) {
                        label.text = word;
                        var c = auto ? new Color(0.66f, 0.55f, 1f) : new Color(0.3f, 0.85f, 0.55f);
                        label.color = c;
                        periodChip.color = new Color(c.r, c.g, c.b, 0.18f);
                    }
                }
                clock.color = game.state == SkillsGame.State.Running && game.timeLeft < 10f ? Theme.Danger : Theme.Text;
                if (game.state == SkillsGame.State.Countdown) countdown.text = Mathf.CeilToInt(game.countdown).ToString();
                else if (game.state == SkillsGame.State.Running && game.RunSeconds - game.timeLeft < 0.8f) countdown.text = game.InAutonomous || game.mode == SkillsGame.Mode.Programming ? "AUTO" : "GO";
                else if (game.state == SkillsGame.State.Ending) countdown.text = "";
                else countdown.text = "";
            }
        }

        public static string Clock(float seconds) {
            var s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }

        // ------------------------------------------------------------------ results

        public static void ShowResults(SkillsGame game, bool newBest) {
            if (results != null) {
                results.OnClose = null;
                results.Close();
            }
            var dialog = Dialog.Open("Run complete", new Vector2(520f, 420f));
            results = dialog;
            var body = dialog.Body;
            Ui.Column(body, 8f);
            var total = Ui.Text(body, "Total", game.score.total.ToString(), 72f, Theme.Accent, Theme.Bold, TextAlignmentOptions.Center);
            total.overflowMode = TextOverflowModes.Overflow;   // a line taller than its box would be hidden whole
            total.Size(-1, 92f);
            var best = Ui.Text(body, "Best", newBest ? "New best for this robot!" : $"Best for this robot: {game.best}", Theme.FontBody, newBest ? Theme.Success : Theme.TextDim, Theme.Medium, TextAlignmentOptions.Center);
            best.Size(-1, 26f);
            Dialog.Heading(body, "Points");
            var lines = game.score.details.Count > 0 ? game.score.details : new System.Collections.Generic.List<string> { "No points this time" };
            foreach (var line in lines) {
                var t = Ui.Text(body, "Line", line, Theme.FontBody, Theme.Text);
                t.Size(-1, 24f);
            }
            var placed = Ui.Text(body, "Placed", (game.field != null && game.field.HighStakes ? $"{game.score.scoredRedBlueHalves} red Rings scored, {game.score.placedCups} Mobile Goals in corners" : $"{game.score.placedPins} pins and {game.score.placedCups} cups placed"), Theme.FontSmall, Theme.TextFaint);
            placed.Size(-1, 22f);

            // Closing it (Esc, ×) goes back to setup.
            dialog.OnClose = () => {
                results = null;
                if (SkillsGame.Current == game && game.state == SkillsGame.State.Results) game.BackToSetup();
            };
            var exit = Ui.Button(dialog.Footer, "Exit", "Exit game", () => { dialog.OnClose = null; results = null; dialog.Close(); game.Exit(); }, false, 6f);
            exit.Size(-1f, 36f);
            var change = Ui.Button(dialog.Footer, "Setup", "Change start", dialog.Close, false, 6f);
            change.Size(-1f, 36f);
            var again = Ui.Button(dialog.Footer, "Again", "Run again", () => {
                dialog.OnClose = null;
                results = null;
                dialog.Close();
                game.StartRunNextFrame();
            }, true, 6f);
            again.Size(-1f, 36f);
        }
    }

    /// <summary>V2 (build 142): "Ready · 0:42" on an online match's Ready button: the setup time left.</summary>
    public class SetupCountdown : MonoBehaviour {
        public SkillsGame game;
        private TextMeshProUGUI text;
        private int shown = -1;

        private void Update() {
            if (game == null) return;
            text ??= GetComponent<TextMeshProUGUI>();
            var left = Mathf.Max(0, Mathf.CeilToInt(game.onlineSetupUntil - Time.unscaledTime));
            if (left == shown || text == null) return;
            shown = left;
            text.text = "Ready · " + left / 60 + ":" + (left % 60).ToString("00");
            text.color = left <= 10 ? new Color(1f, 0.85f, 0.4f) : Color.white;
        }
    }
}
