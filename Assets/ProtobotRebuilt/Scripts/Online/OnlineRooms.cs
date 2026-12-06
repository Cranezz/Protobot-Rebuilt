using System;
using System.IO;
using System.Linq;
using Protobot.Builds;
using Protobot.Interface;
using TMPro;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Online {
    // V2 (build 142, Docs/Arena plan.md Phase A): the online pages made simpler, laid out like VSim's: one page of rooms
    // (Quick match, Create room, Join with code, the open rooms with their seats), and one room page (four seats, your
    // robot, Ready, Start). Seats are player properties (MatchSessions.SeatKey); the host's match starts each robot in its
    // seat's Quadrant.
    public partial class OnlineScreen {
        private static readonly Color RedSeat = new(0.86f, 0.25f, 0.27f, 1f), BlueSeat = new(0.24f, 0.47f, 0.95f, 1f);
        public const string SampleRobot = "V5 Clawbot";

        // ------------------------------------------------------------------ the rooms page

        // Text sizes for these pages (V2 build 142 redesign: the owner found them small with a lot of empty space).
        private const float TitleSize = 40f, SubSize = 20f, LabelSize = 15f, NameSize = 24f, DetailSize = 17f, ButtonSize = 20f;
        private static readonly Color RoomDim = new(1f, 1f, 1f, 0.65f), RoomFaint = new(1f, 1f, 1f, 0.45f);

        private static TextMeshProUGUI Caps(Transform parent, string text, Color color) {
            var label = Ui.Text(parent, "Label", text, LabelSize, color, Theme.Medium);
            label.characterSpacing = 4f;
            label.Size(-1, 22f);
            return label;
        }

        private void Rooms() {
            var head = Row(52f);
            Ui.Text(head, "Heading", "Play online", TitleSize, Color.white, Theme.Medium).Size(-1, 52f, 1f);
            var online = Presence.Online;
            var rooms = matches.Count(m => m.SameVersion);
            var count = Ui.Text(head, "Online", (online >= 0 ? "<color=#3DDC84>●</color>  " + online + (online == 1 ? " player" : " players") + " online   ·   " : "")
                                                + rooms + (rooms == 1 ? " room" : " rooms"), DetailSize + 1f, RoomDim, null, TextAlignmentOptions.MidlineRight);
            count.Size(-1, 52f, 1f);
            var refresh = Ui.Button(head, "Refresh", loading ? "Loading…" : "Refresh", Refresh, false, 10f, DetailSize);
            refresh.targetGraphic.color = new Color(1f, 1f, 1f, 0.08f);
            refresh.Size(120f, 44f);
            refresh.interactable = !loading;
            Ui.Text(content, "Sub", "V5RC Override · 2026-27 · drive your own robot against other players", SubSize, RoomDim).Size(-1, 30f);

            // Three big ways in, side by side.
            var tiles = Ui.Rect("Ways in", content);
            var tileRow = Ui.Row(tiles, 16f);
            tileRow.childForceExpandHeight = true;
            tiles.Size(-1, 150f);
            tiles.GetComponent<LayoutElement>().flexibleHeight = 0f;   // (the rounded tiles ask to stretch: the list below takes the space)
            var quick = Ui.Button(tiles, "Quick match", "x", QuickMatch, true, 14f, ButtonSize);
            quick.GetComponentInChildren<TextMeshProUGUI>().text = busy ? "<size=34><b>Finding a room…</b></size>"
                : "<size=34><b>Quick match</b></size>\n<size=18><alpha=#D0>Join an open 2v2 room, or start one</size>";
            quick.Size(-1, 150f, 1.3f);
            quick.interactable = !busy;
            Ui.Tip(quick, "Quick match", null, "Joins the open 2v2 room with the most players, or makes one that others can join.");
            var create = Ui.Button(tiles, "Create room", "x", CreateRoomDialog, false, 14f, ButtonSize);
            create.GetComponentInChildren<TextMeshProUGUI>().text = "<size=28><b>Create room</b></size>\n<size=18><alpha=#A0>1v1 or 2v2, private, password</size>";
            create.targetGraphic.color = new Color(1f, 1f, 1f, 0.1f);
            create.Size(-1, 150f, 1f);
            create.interactable = !busy;

            var joinBox = OnlineWindow.GlassPanel(tiles, "Join", OnlineWindow.GlassDeep, 14f).rectTransform;
            Ui.Column(joinBox, 10f, new RectOffset(20, 20, 16, 16)).childAlignment = TextAnchor.MiddleLeft;
            joinBox.Size(-1, 150f, 1f);
            Caps(joinBox, "JOIN WITH CODE", RoomFaint);
            var joinRow = Ui.Rect("Row", joinBox);
            Ui.Row(joinRow, 10f);
            joinRow.Size(-1, 60f);
            var field = DarkField(joinRow, "Code", code, v => code = v, 30f);
            field.characterLimit = 12;
            field.onSubmit.AddListener(_ => JoinCode());
            field.Size(-1, 60f, 1f);
            var joinButton = Ui.Button(joinRow, "Join", "Join", JoinCode, false, 10f, ButtonSize);
            joinButton.targetGraphic.color = new Color(1f, 1f, 1f, 0.14f);
            joinButton.Size(100f, 60f);
            Ui.Text(joinBox, "Hint", "The code is at the top of a friend's room", DetailSize - 1f, RoomFaint).Size(-1, 22f);
            Ui.Tip(joinButton, "Join with a code", "Enter", "Type the code a friend sent you (it's at the top of their room).");

            // The open rooms, filling the rest.
            Ui.Rect("Space", content).Size(-1, 4f);
            Caps(content, "OPEN ROOMS", RoomFaint);
            var list = ListIn(content);
            var problem = listProblem ?? (OnlineServices.Problem.Length > 0 ? OnlineServices.Problem : null);
            if (problem != null) Empty(list, "Can't list rooms", problem, new Color(1f, 0.6f, 0.56f, 1f));
            else if (loading && matches.Count == 0) Empty(list, "Looking for rooms…", "", RoomDim);
            else if (matches.Count == 0) Empty(list, "No open rooms yet", "Press Quick match and a room is made for you. Other players find it the same way.", RoomDim);
            foreach (var match in matches) RoomRow(list, match);
        }

        // A message in the middle of an empty list.
        private static void Empty(RectTransform list, string title, string line, Color color) {
            var middle = Ui.Rect("Empty", list.parent);
            middle.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            middle.Fill();
            var column = Ui.Column(middle, 8f, new RectOffset(40, 40, 0, 0));
            column.childAlignment = TextAnchor.MiddleCenter;
            Ui.Text(middle, "Title", title, 30f, Color.white, Theme.Medium, TextAlignmentOptions.Center).Size(-1, 40f);
            if (line.Length == 0) return;
            var text = Ui.Text(middle, "Line", line, SubSize, color, null, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.Size(-1, 56f);
        }

        // A scrolling list that fills the space left in a column.
        private static RectTransform ListIn(RectTransform parent) {
            var frame = Ui.Image(parent, "List", OnlineWindow.GlassDeep, 10f, true);
            frame.Size(-1, 200f);
            frame.GetComponent<LayoutElement>().flexibleHeight = 1f;
            var viewport = frame.rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();
            var column = Ui.Rect("Column", viewport);
            column.anchorMin = new Vector2(0f, 1f);
            column.anchorMax = new Vector2(1f, 1f);
            column.pivot = new Vector2(0.5f, 1f);
            column.sizeDelta = Vector2.zero;
            Ui.Column(column, 4f, new RectOffset(8, 8, 8, 8));
            column.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = column;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            return column;
        }

        private void RoomRow(RectTransform parent, MatchInfo match) {
            var row = Ui.Image(parent, "Room", OnlineWindow.GlassRow, 10f, true).rectTransform;
            Ui.Row(row, 18f, new RectOffset(20, 16, 10, 10));
            row.Size(-1, 88f);
            var same = match.SameVersion;
            Pips(row, match.seats, match.players, match.max, match.mode);

            var names = Ui.Rect("Names", row);
            Ui.Column(names, 4f);
            names.Size(-1, 66f, 1f);
            var hostLine = Ui.Rect("Host", names);
            Ui.Row(hostLine, 8f, null, TextAnchor.MiddleLeft);
            hostLine.Size(-1, 34f);
            var host = Ui.Text(hostLine, "Name", string.IsNullOrEmpty(match.host) ? match.name : match.host, NameSize, same ? Color.white : RoomFaint, Theme.Medium);
            host.Size(-1, 34f, 1f);
            Badges.Beside(host, match.hostBadges);
            var state = Ui.Rect("State", names);
            Ui.Row(state, 10f, null, TextAnchor.MiddleLeft);
            state.Size(-1, 26f);
            var pill = Ui.Image(state, "Status", match.playing ? new Color(0.98f, 0.73f, 0.23f, 0.9f) : new Color(1f, 1f, 1f, 0.14f), 5f);
            pill.rectTransform.Size(match.playing ? 100f : 90f, 24f);
            var pillText = Ui.Text(pill.transform, "Text", match.playing ? "IN MATCH" : "WAITING", 13f, match.playing ? new Color(0.12f, 0.1f, 0.05f) : Color.white, Theme.Medium, TextAlignmentOptions.Center);
            pillText.rectTransform.Fill();
            pillText.characterSpacing = 2f;
            var detail = ShortMode(match.mode) + " · " + match.players + "/" + match.max + " drivers" + (match.password ? " · password" : "") + (same ? "" : " · " + (match.build > BuildInfo.Build ? "newer version" : "older version"));
            Ui.Text(state, "Detail", detail, DetailSize, RoomDim).Size(-1, 26f, 1f);

            if (same) {
                var full = match.players >= match.max;
                var join = Ui.Button(row, "Join", full ? "Full" : "Join", () => JoinListed(match), !full && !match.playing, 10f, ButtonSize);
                if (full || match.playing) join.targetGraphic.color = new Color(1f, 1f, 1f, 0.12f);
                join.Size(130f, 52f);
                join.interactable = !busy && !full;
                if (match.playing) Ui.Tip(join, "In a match", null, "They're playing now. You'll be in the room when the match ends.");
            }
            else {
                var other = Ui.Button(row, "Version", "Why?", () => OnlineWindow.VersionDialog(MatchSessions.VersionProblem("Build " + match.build, match.build)), false, 10f, ButtonSize);
                other.targetGraphic.color = new Color(1f, 1f, 1f, 0.06f);
                other.Size(130f, 52f);
            }
        }

        private static string ShortMode(string mode) => mode == MatchSessions.Modes[0] ? "2v2" : mode == MatchSessions.Modes[1] ? "1v1" : string.IsNullOrEmpty(mode) ? "Match" : mode;

        // The seats as pips, red then blue: filled = someone sits there.
        private static void Pips(Transform parent, string seats, int players, int max, string mode) {
            var box = Ui.Rect("Seats", parent);
            Ui.Row(box, 5f, null, TextAnchor.MiddleLeft);
            var order = MatchSessions.SeatsOf(mode);
            if (order.Length == 0) {
                box.Size(70f, 56f);
                Ui.Text(box, "Count", players + "/" + max, NameSize, Color.white, Theme.Medium, TextAlignmentOptions.Center).Size(70f, 56f);
                return;
            }
            box.Size(order.Length * 23f + 8f, 56f);
            for (var i = 0; i < order.Length; i++) {
                var seat = order[i];
                var taken = seats.Length == 4 ? seats[seat] == '1' : i < players;
                var color = MatchSessions.SeatIsRed(seat) ? RedSeat : BlueSeat;
                if (!taken) color.a = 0.22f;
                var pip = Ui.Image(box, "Seat " + seat, color, 4f);
                pip.raycastTarget = false;
                pip.Size(18f, 44f);
                if (i == order.Length / 2 - 1) Ui.Rect("Gap", box).Size(5f, 4f);
            }
        }

        private async void QuickMatch() {
            if (busy) return;
            busy = true;
            Rebuild();
            var problem = await MatchSessions.QuickMatch();
            busy = false;
            if (this == null) return;
            if (problem != null) {
                Interface.Interface.Say(problem, false);
                Rebuild();
                return;
            }
            Show(Page.Lobby);
        }

        private void CreateRoomDialog() {
            var o = hostOptions = new MatchSessions.HostOptions { name = OnlineServices.Name + "'s room", mode = 0, maxPlayers = 4 };
            var dialog = OnlineWindow.GlassDialog("Create room", new Vector2(500f, 340f));
            Ui.Column(dialog.Body, 10f);
            var mode = Dialog.Row(dialog.Body, "Mode", 36f, 110f);
            ToolOptions.Segmented(mode, MatchSessions.Modes, o.mode, i => {
                o.mode = i;
                o.maxPlayers = MatchSessions.ModePlayers[i];
            }, 112f);
            var who = Dialog.Row(dialog.Body, "", 36f, 0f);
            ToolOptions.Switch(who, "Private: only players with the code can join", o.inviteOnly, v => o.inviteOnly = v);
            var auton = Dialog.Row(dialog.Body, "", 36f, 0f);
            ToolOptions.Switch(auton, "Autonomous period (0:15 of each robot's program)", o.autonomous, v => {
                o.autonomous = v;
                PlayerPrefs.SetInt("V2.Online.Autonomous", v ? 1 : 0);
            });
            var passwordRow = Dialog.Row(dialog.Body, "Password", 36f, 110f);
            var password = Ui.Field(passwordRow, "Password", "", v => o.password = v);
            password.onValueChanged.AddListener(v => o.password = v);
            password.contentType = TMP_InputField.ContentType.Password;
            password.Size(-1, 34f, 1f);
            Ui.Text(passwordRow, "Note", "optional", Theme.FontSmall, Theme.TextFaint).Size(60f, 34f);
            Ui.Button(dialog.Footer, "Cancel", "Cancel", dialog.Close, false, 6f).Size(-1, 34f);
            Ui.Button(dialog.Footer, "Create", "Create room", async () => {
                if (busy) return;
                dialog.Close();
                busy = true;
                Rebuild();
                var problem = await MatchSessions.Host(o);
                busy = false;
                if (this == null) return;
                if (problem != null) {
                    Interface.Interface.Say(problem, false);
                    Rebuild();
                    return;
                }
                Show(Page.Lobby);
            }, true, 6f).Size(-1, 34f);
        }

        // ------------------------------------------------------------------ the room

        private void Room() {
            var session = MatchSessions.Current;
            var seats = MatchSessions.Seats;
            if (seats.Length == 0) {   // a Skills race: everyone on their own field, no seats
                Lobby();
                return;
            }
            var me = session.CurrentPlayer;
            var auton = MatchSessions.SessionProp(MatchSessions.AutonKey) == "1";

            // Top: the room, its code (Copy) and the host's Rules.
            var head = Row(60f);
            Ui.Text(head, "Heading", NameFilter.Shown(session.Name, "Room"), TitleSize, Color.white, Theme.Medium).Size(-1, 60f, 1f);
            var codeBox = OnlineWindow.GlassPanel(head, "Code", OnlineWindow.GlassDeep, 10f).rectTransform;
            Ui.Row(codeBox, 12f, new RectOffset(18, 8, 6, 6), TextAnchor.MiddleLeft);
            codeBox.Size(390f, 60f, 0f);
            Ui.Text(codeBox, "Label", "CODE", LabelSize, RoomFaint, Theme.Medium).Size(50f, 48f);
            var code = Ui.Text(codeBox, "Code", OnlineWindow.Spaced(session.Code), 30f, Color.white, Theme.Medium);
            code.characterSpacing = 6f;
            code.Size(-1, 48f, 1f);
            var copy = Ui.Button(codeBox, "Copy", copiedUntil > Time.unscaledTime ? "Copied" : "Copy", () => {
                GUIUtility.systemCopyBuffer = OnlineWindow.InviteText(session);
                Audio.Sounds.Play(Audio.Sounds.Tick);
                copiedUntil = Time.unscaledTime + 2f;
                Rebuild();
                Invoke(nameof(Rebuild), 2.05f);
            }, false, 8f, DetailSize + 1f);
            copy.targetGraphic.color = new Color(1f, 1f, 1f, 0.14f);
            copy.Size(100f, 46f);
            Ui.Tip(copy, "Copy invite", null, "Copies a message with the code to paste in Discord or a chat.");
            if (session.IsHost) {
                var rules = Ui.Button(head, "Rules", "Rules", null, false, 10f, DetailSize + 1f);
                rules.targetGraphic.color = new Color(1f, 1f, 1f, 0.1f);
                rules.Size(120f, 60f);
                rules.onClick.AddListener(() => Popup.Open((RectTransform)rules.transform,
                    new[] { "Autonomous period: " + (auton ? "on" : "off"), "Private (code only): " + (session.IsPrivate ? "on" : "off") }, -1, i => {
                        if (i == 0) SetRoomProperty(MatchSessions.AutonKey, auton ? "0" : "1");
                        else SetPrivate(!session.IsPrivate);
                    }));
            }
            Ui.Text(content, "Sub", ShortMode(MatchSessions.SessionProp(MatchSessions.ModeKey)) + " · " + session.PlayerCount + "/" + session.MaxPlayers + " drivers · "
                                    + (auton ? "0:15 autonomous + 1:45 driver" : "1:45 driver") + (session.IsPrivate ? " · private" : "") + (session.HasPassword ? " · password" : ""),
                SubSize, RoomDim).Size(-1, 30f);

            // The seats: red on the left, blue on the right, filling the page's height.
            var field = Ui.Rect("Seats", content);
            var columns = Ui.Row(field, 20f);
            columns.childForceExpandHeight = true;
            field.Size(-1, 260f);
            field.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            foreach (var red in new[] { true, false }) {
                var side = Ui.Rect(red ? "Red" : "Blue", field);
                Ui.Column(side, 14f);
                side.Size(-1, -1, 1f);
                Caps(side, red ? "RED ALLIANCE" : "BLUE ALLIANCE", red ? RedSeat : BlueSeat);
                foreach (var seat in seats.Where(s => MatchSessions.SeatIsRed(s) == red)) SeatCard(side, seat, session);
            }

            // Bottom: your robot, Ready, Start.
            var mySeat = MatchSessions.SeatOf(me);
            var myReady = MatchSessions.Get(me, MatchSessions.ReadyKey) == "1";
            var myRobot = MatchSessions.Get(me, MatchSessions.RobotKey);
            var bar = OnlineWindow.GlassPanel(content, "You", OnlineWindow.GlassDeep, 14f).rectTransform;
            Ui.Row(bar, 16f, new RectOffset(24, 16, 12, 12), TextAnchor.MiddleLeft);
            bar.Size(-1, 100f);
            var robotLabel = Ui.Rect("Robot", bar);
            Ui.Column(robotLabel, 2f);
            robotLabel.Size(-1, 70f, 1f);
            Caps(robotLabel, "YOUR ROBOT", RoomFaint);
            Ui.Text(robotLabel, "Name", string.IsNullOrEmpty(myRobot) ? "None yet: choose one" : myRobot, 30f, string.IsNullOrEmpty(myRobot) ? Theme.Warning : Color.white, Theme.Medium).Size(-1, 42f);
            var change = Ui.Button(bar, "Change robot", string.IsNullOrEmpty(myRobot) ? "Choose robot" : "Change robot", null, string.IsNullOrEmpty(myRobot), 12f, ButtonSize);
            if (!string.IsNullOrEmpty(myRobot)) change.targetGraphic.color = new Color(1f, 1f, 1f, 0.12f);
            change.Size(210f, 68f);
            change.onClick.AddListener(() => RobotMenu((RectTransform)change.transform));
            Ui.Tip(change, "Your robot", null, "One of your builds, or the sample " + SampleRobot + ". It needs a V5 Brain: on the field the robot is the Brain and everything connected to it.");
            var readyButton = Chunky.Make(bar, "Ready", myReady ? "Not ready" : "Ready", () => {
                if (!myReady && mySeat < 0) {
                    Interface.Interface.Say("Pick a seat first", false);
                    return;
                }
                if (!myReady && string.IsNullOrEmpty(MatchSessions.RobotName())) {
                    Interface.Interface.Say(Game.SkillsGame.RobotProblem() ?? "Choose your robot first", false);
                    return;
                }
                MatchSessions.Set(MatchSessions.ReadyKey, myReady ? "0" : "1");
            }, myReady ? Chunky.Gray : Chunky.Green, 24f, 68f);   // V2 (build 149): chunky
            readyButton.Size(200f, 68f);
            var waiting = Waiting(session);
            if (session.IsHost) {
                var start = Chunky.Make(bar, "Start", "Start match", () => {
                    var problem = OnlineMatch.HostStart();
                    if (problem != null) Interface.Interface.Say(problem, false);
                }, Chunky.Blue, 24f, 68f);
                start.Size(230f, 68f);
                start.interactable = waiting == null;
            }
            var note = Ui.Text(content, "Waiting", waiting ?? (session.IsHost ? "Everyone is ready: start the match." : "Everyone is ready: the host starts the match."),
                DetailSize + 1f, waiting == null ? Theme.Success : RoomDim, null, TextAlignmentOptions.MidlineRight);
            note.Size(-1, 28f);
        }

        // What the match waits for (null: everyone is seated, has a robot and is ready).
        private static string Waiting(ISession session) {
            if (session.Players.Count < 2) return "Waiting for another driver: send them the code, or wait for Quick match to bring one.";
            foreach (var p in session.Players) {
                var who = MatchSessions.Get(p, MatchSessions.NameKey);
                if (MatchSessions.SeatOf(p) < 0) return "Waiting for " + who + " to take a seat.";
                if (string.IsNullOrEmpty(MatchSessions.Get(p, MatchSessions.RobotKey))) return "Waiting for " + who + " to choose a robot.";
                if (MatchSessions.Get(p, MatchSessions.ReadyKey) != "1") return "Waiting for " + who + " to be ready.";
            }
            return null;
        }

        // A picture of this computer's robot for its seat card (others' robots aren't loaded until the match).
        private static RenderTexture robotPicture;
        private static string robotPictureFor;

        private static Texture RobotPicture(string robot) {
            var key = robot + "#" + PartsManager.FindLoadedObjects().Count();
            if (robotPicture != null && robotPictureFor == key) return robotPicture;
            robotPicture = PageStyle.Picture(new Vector3(0.8f, 0.55f, 1f), false, new Color(0f, 0f, 0f, 0f), 720, 450, robotPicture);
            robotPictureFor = key;
            return robotPicture;
        }

        private void SeatCard(RectTransform parent, int seat, ISession session) {
            var player = MatchSessions.InSeat(seat);
            var me = session.CurrentPlayer;
            var mine = player != null && player.Id == me?.Id;
            var red = MatchSessions.SeatIsRed(seat);
            var color = red ? RedSeat : BlueSeat;
            var card = Ui.Image(parent, "Seat " + seat, mine ? new Color(1f, 1f, 1f, 0.13f) : OnlineWindow.GlassRow, 14f, true).rectTransform;
            card.Size(-1, 130f);
            card.GetComponent<LayoutElement>().flexibleHeight = 1f;
            var bar = Ui.Image(card, "Bar", new Color(color.r, color.g, color.b, player != null ? 1f : 0.35f), 4f);
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            bar.rectTransform.anchorMin = new Vector2(0f, 0f);
            bar.rectTransform.anchorMax = new Vector2(0f, 1f);
            bar.rectTransform.offsetMin = new Vector2(0f, 12f);
            bar.rectTransform.offsetMax = new Vector2(7f, -12f);
            var layout = Ui.Row(card, 16f, new RectOffset(30, 20, 16, 16), TextAnchor.MiddleLeft);
            layout.childForceExpandHeight = false;

            var info = Ui.Rect("Info", card);
            var column = Ui.Column(info, 6f);
            column.childAlignment = TextAnchor.MiddleLeft;
            info.Size(-1, 100f, 1f);
            var where = Ui.Text(info, "Where", MatchSessions.SeatName(seat).ToUpperInvariant() + " QUADRANT", LabelSize - 1f, RoomFaint, Theme.Medium);
            where.characterSpacing = 3f;
            where.Size(-1, 20f);
            if (player == null) {
                Ui.Text(info, "Open", "Open seat", 30f, new Color(1f, 1f, 1f, 0.35f), Theme.Medium).Size(-1, 42f);
                if (me != null && MatchSessions.SeatOf(me) != seat) {
                    var sit = Ui.Button(card, "Sit here", "Sit here", () => MatchSessions.TakeSeat(seat), false, 10f, ButtonSize);
                    sit.targetGraphic.color = new Color(color.r, color.g, color.b, 0.45f);
                    sit.Size(150f, 56f);
                }
                return;
            }
            var who = MatchSessions.Get(player, MatchSessions.NameKey);
            if (string.IsNullOrEmpty(who)) who = "Player";
            var nameLine = Ui.Rect("Name", info);
            Ui.Row(nameLine, 8f, null, TextAnchor.MiddleLeft);
            nameLine.Size(-1, 44f);
            if (!MatchSessions.CanHear(player)) OnlineWindow.CantHearIcon(nameLine, mine ? "You can't hear voice chat" : who + " can't hear voice chat", 26f);
            var name = Ui.Text(nameLine, "Name", who, 34f, Color.white, Theme.Medium);
            name.Size(-1, 44f, 1f);
            Badges.Beside(name, MatchSessions.Get(player, MatchSessions.BadgesKey));
            Ranked.Beside(name, MatchSessions.Get(player, Ranked.RankKey));   // V2 (build 156): hidden until ranked opens
            var tags = (mine ? "You" : "") + (player.Id == session.Host ? (mine ? " · host" : "Host") : "");
            var robot = MatchSessions.Get(player, MatchSessions.RobotKey);
            var robotLine = (string.IsNullOrEmpty(robot) ? "<alpha=#80>No robot yet" : robot) + (tags.Length > 0 ? "<alpha=#80>   ·   " + tags : "");
            Ui.Text(info, "Robot", robotLine, SubSize, new Color(1f, 1f, 1f, 0.8f)).Size(-1, 28f);

            if (mine && !string.IsNullOrEmpty(robot)) {
                var picture = RobotPicture(robot);
                if (picture != null) {
                    var raw = new GameObject("Robot picture", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                    raw.transform.SetParent(card, false);
                    raw.texture = picture;
                    raw.raycastTarget = false;
                    raw.Size(320f, 200f);
                }
            }

            var ready = MatchSessions.Get(player, MatchSessions.ReadyKey) == "1";
            var pill = Ui.Image(card, "Ready", ready ? new Color(0.19f, 0.64f, 0.42f, 0.95f) : new Color(1f, 1f, 1f, 0.1f), 8f);
            pill.rectTransform.Size(130f, 40f);
            var pillText = Ui.Text(pill.transform, "Text", ready ? "READY" : "NOT READY", 15f, ready ? Color.white : new Color(1f, 1f, 1f, 0.6f), Theme.Medium, TextAlignmentOptions.Center);
            pillText.rectTransform.Fill();
            pillText.characterSpacing = 2f;
            if (mine) return;
            // Another player: Report, Vote kick and (the host) Remove, folded into one menu.
            var id = player.Id;
            var more = Ui.Button(card, "More", "•••", null, false, 8f, ButtonSize);
            more.targetGraphic.color = new Color(1f, 1f, 1f, 0.08f);
            more.Size(56f, 40f);
            Ui.Tip(more, who, null, "Report, vote to kick" + (session.IsHost ? ", remove" : ""));
            more.onClick.AddListener(() => {
                var labels = new System.Collections.Generic.List<string> { "Report " + who };
                if (MatchSessions.CanVoteKick(id)) labels.Add((MatchSessions.VotedFor(id) ? "Take back vote to kick" : "Vote to kick") + " (" + MatchSessions.KickVotes(id) + "/" + MatchSessions.KickVotesNeeded() + ")");
                if (session.IsHost) labels.Add("Remove from the room");
                Popup.Open((RectTransform)more.transform, labels.ToArray(), -1, i => {
                    var chosen = labels[i];
                    if (chosen.StartsWith("Report")) PlayerReports.Open(id, who);
                    else if (chosen.StartsWith("Remove")) MatchSessions.Kick(id);
                    else MatchSessions.VoteKick(id);
                });
            });
        }

        // Change robot: a build file, or the sample robot.
        private void RobotMenu(RectTransform anchor) {
            Popup.Open(anchor, new[] { "Open one of my builds…", SampleRobot + " (sample robot)" }, -1, i => {
                if (i == 0) ChooseRobot();
                else UseSample();
            });
        }

        /// <summary>Opens the sample robot as the build (a copy written to persistentDataPath "Sample robots", so saving changes only that copy).</summary>
        public void UseSample() {
            var manager = FindAnyObjectByType<BuildsManager>();
            if (manager == null) return;
            // Shipped inside the app (Resources/Samples, the .pbb file renamed .bytes), so every copy has it (the Mac app
            // and test builds have no Sample Builds folder).
            var sample = Resources.Load<TextAsset>("Samples/" + SampleRobot);
            if (sample == null) {
                Interface.Interface.Say("The sample robot isn't in this copy of Protobot: open one of your builds", false);
                return;
            }
            try {
                var folder = Path.Combine(Application.persistentDataPath, "Sample robots");
                Directory.CreateDirectory(folder);
                var copy = Path.Combine(folder, SampleRobot + ".pbb");
                File.WriteAllBytes(copy, sample.bytes);
                Resources.UnloadAsset(sample);
                var data = BuildsManager.ParsePath(copy);
                if (data == null) return;
                if (MatchSessions.Get(MatchSessions.Current?.CurrentPlayer, MatchSessions.ReadyKey) == "1") MatchSessions.Set(MatchSessions.ReadyKey, "0");
                manager.AttemptLoad(data, copy);
                robotSignature = null;
                ActionLog.Write("online", "using the sample robot " + SampleRobot);
            }
            catch (Exception e) {
                Debug.LogWarning("[Online] Sample robot: " + e);
                Interface.Interface.Say("Couldn't open the sample robot: " + e.Message, false);
            }
        }

        private static async void SetRoomProperty(string key, string value) {
            if (!MatchSessions.IsHost) return;
            var host = MatchSessions.Current.AsHost();
            host.SetProperty(key, new SessionProperty(value, VisibilityPropertyOptions.Public));
            try { await host.SavePropertiesAsync(); }
            catch (Exception e) { Interface.Interface.Say("Couldn't change the rules: " + OnlineServices.Explain(e), false); }
            if (key == MatchSessions.AutonKey) PlayerPrefs.SetInt("V2.Online.Autonomous", value == "1" ? 1 : 0);
        }

        private static async void SetPrivate(bool isPrivate) {
            if (!MatchSessions.IsHost) return;
            var host = MatchSessions.Current.AsHost();
            host.IsPrivate = isPrivate;
            try { await host.SavePropertiesAsync(); }
            catch (Exception e) { Interface.Interface.Say("Couldn't change the room: " + OnlineServices.Explain(e), false); }
        }
    }
}
