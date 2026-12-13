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
        private static Color RoomDim => Theme.TextDim;     // V2 (build 177): theme text
        private static Color RoomFaint => Theme.TextFaint;

        private static TextMeshProUGUI Caps(Transform parent, string text, Color color) {
            var label = Ui.Text(parent, "Label", text, LabelSize, color, Theme.Medium);
            label.characterSpacing = 4f;
            label.Size(-1, 22f);
            return label;
        }

        // V2 (build 177): the approved design (Design/mockups/Multiplayer.png): a header with the players online and
        // Refresh, three ways in as tiles (Quick match, Create room, Join with a code), then the open rooms as a table
        // (room, mode, seats, status, version, an action) with a mode filter.
        private static int roomFilter;   // 0 all, 1 2v2, 2 1v1

        private void Rooms() {
            var head = Row(46f);
            Ui.Text(head, "Heading", "Play online", 36f, Theme.Text, Theme.Bold).Size(-1, 46f, 1f);
            var online = Presence.Online;
            var rooms = matches.Count(m => m.SameVersion);
            var dot = ColorUtility.ToHtmlStringRGB(Theme.Success);
            var count = Ui.Text(head, "Online", (online >= 0 ? "<color=#" + dot + ">●</color>  " + online.ToString("N0") + (online == 1 ? " player" : " players") + " online · " : "")
                                                + rooms + (rooms == 1 ? " room" : " rooms"), 16f, Theme.TextDim, null, TextAlignmentOptions.MidlineRight);
            count.textWrappingMode = TextWrappingModes.NoWrap;
            count.Size(-1, 46f, 1f);
            var refresh = IconTextButton(head, "refresh-cw", loading ? "Loading…" : "Refresh", Refresh);
            refresh.interactable = !loading;
            var sub = Ui.Text(content, "Sub", "Drive your own robot against other players on the Override field.", 17f, Theme.TextDim);
            sub.Size(-1, 26f);
            Ui.Rect("Space", content).Size(-1, 12f);
            LookingToPlayStrip();   // V2 (build 183): the waiting list
            Ui.Rect("Space", content).Size(-1, 14f);

            // Three ways in, side by side.
            var tiles = Ui.Rect("Ways in", content);
            var tileRow = Ui.Row(tiles, 20f);
            tileRow.childForceExpandHeight = true;
            tiles.Size(-1, 158f);
            tiles.GetComponent<LayoutElement>().flexibleHeight = 0f;
            var quick = WayTile(tiles, "zap", busy ? "Finding a room…" : "Quick match", "Join an open 2v2 room, or start one", true, QuickMatch);
            quick.interactable = !busy;
            Ui.Tip(quick, "Quick match", null, "Joins the open 2v2 room with the most players, or makes one that others can join.");
            var create = WayTile(tiles, "plus", "Create room", "1v1 or 2v2, private, with a password", false, CreateRoomDialog);
            create.interactable = !busy;

            var joinBox = Ui.Image(tiles, "Join", Theme.PanelRaised, Theme.RadiusPanel, true);
            Edge(joinBox);
            var joinRect = joinBox.rectTransform;
            var joinColumn = Ui.Column(joinRect, 10f, new RectOffset(24, 24, 22, 20));
            joinColumn.childAlignment = TextAnchor.UpperLeft;
            joinRect.Size(-1, 158f, 1f);
            Caps(joinRect, "JOIN WITH A CODE", Theme.TextFaint);
            var joinRow = Ui.Rect("Row", joinRect);
            Ui.Row(joinRow, 10f);
            joinRow.Size(-1, 48f);
            var field = Ui.Field(joinRow, "Code", code, v => code = v, 19f);
            field.onValueChanged.AddListener(v => code = v);
            field.characterLimit = 12;
            if (field.placeholder == null) {
                var hint = Ui.Text(field.textViewport, "Placeholder", "Room code", 19f, Theme.TextFaint);
                hint.rectTransform.Fill();
                hint.characterSpacing = 6f;
                field.placeholder = hint;
            }
            field.onSubmit.AddListener(_ => JoinCode());
            field.Size(-1, 48f, 1f);
            var joinButton = Ui.Button(joinRow, "Join", "Join", JoinCode, false, Theme.Radius, 17f);
            joinButton.targetGraphic.color = Theme.Hover;
            joinButton.Size(78f, 48f);
            Ui.Text(joinRect, "Hint", "The code is at the top of a friend's room", 14f, Theme.TextFaint).Size(-1, 20f);
            Ui.Tip(joinButton, "Join with a code", "Enter", "Type the code a friend sent you (it's at the top of their room).");

            // The open rooms, filling the rest.
            Ui.Rect("Space", content).Size(-1, 18f);
            var listHead = Row(36f);
            Caps(listHead, "OPEN ROOMS", Theme.TextFaint).Size(-1, 36f, 1f);
            var filter = Ui.Rect("Filter", listHead);
            filter.Size(200f, 36f, 0f);
            Ui.Row(filter, 0f, null, TextAnchor.MiddleRight).childForceExpandWidth = false;
            ToolOptions.Segmented(filter, new[] { "All", "2v2", "1v1" }, roomFilter, i => { roomFilter = i; dirty = true; }, 58f);
            var table = Ui.Image(content, "Rooms", Theme.Field, Theme.RadiusPanel, true);
            Edge(table);
            table.Size(-1, 200f);
            table.GetComponent<LayoutElement>().flexibleHeight = 1f;
            var tableRect = table.rectTransform;
            var header = Ui.Rect("Header", tableRect).Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 50f));
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.sizeDelta = new Vector2(0f, 50f);
            Columns(header, (Ui.Text(header, "Room", "Room", 15f, Theme.TextFaint, Theme.Medium), 0),
                (Ui.Text(header, "Mode", "Mode", 15f, Theme.TextFaint, Theme.Medium), 1),
                (Ui.Text(header, "Seats", "Seats", 15f, Theme.TextFaint, Theme.Medium), 2),
                (Ui.Text(header, "Status", "Status", 15f, Theme.TextFaint, Theme.Medium), 3),
                (Ui.Text(header, "Version", "Version", 15f, Theme.TextFaint, Theme.Medium), 4));
            var line = Ui.Image(tableRect, "Line", Theme.Divider);
            line.rectTransform.anchorMin = new Vector2(0f, 1f);
            line.rectTransform.anchorMax = new Vector2(1f, 1f);
            line.rectTransform.pivot = new Vector2(0.5f, 1f);
            line.rectTransform.anchoredPosition = new Vector2(0f, -50f);
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);
            var body = Ui.Rect("Body", tableRect).Fill(0f, 51f, 0f, 0f);
            var list = ListIn(body);
            var shown = matches.Where(m => roomFilter == 0 || ShortMode(m.mode) == (roomFilter == 1 ? "2v2" : "1v1")).ToList();
            var problem = listProblem ?? (OnlineServices.Problem.Length > 0 ? OnlineServices.Problem : null);
            if (problem != null) Empty(list, "Can't list rooms", problem, Theme.Danger);
            else if (loading && shown.Count == 0) Empty(list, "Looking for rooms…", "", Theme.TextDim);
            else if (shown.Count == 0) Empty(list, "No open rooms yet", "Press Quick match and a room is made for you. Other players find it the same way.", Theme.TextDim);
            foreach (var match in shown) RoomRow(list, match);
            if (problem == null && shown.Count > 0) {
                var end = Ui.Rect("End", list);
                end.Size(-1, 110f);
                var c = Ui.Column(end, 6f, new RectOffset(20, 20, 30, 0));
                c.childAlignment = TextAnchor.UpperCenter;
                Ui.Text(end, "Title", "That's every open room", 17f, Theme.TextDim, Theme.SemiBold, TextAlignmentOptions.Center).Size(-1, 26f);
                Ui.Text(end, "Line", "Quick match puts you in the fullest one, or starts a new room others can find.", 15f, Theme.TextFaint, null, TextAlignmentOptions.Center).Size(-1, 22f);
            }
        }

        // The table's columns: x and width as fractions of the row (room, mode, seats, status, version; the action
        // button sits at the right end).
        private static readonly float[] ColX = { 0f, 0.38f, 0.5f, 0.64f, 0.76f }, ColW = { 0.37f, 0.11f, 0.14f, 0.12f, 0.12f };

        private static void Columns(RectTransform row, params (Component item, int column)[] items) {
            foreach (var (item, column) in items) {
                var rect = (RectTransform)item.transform;
                rect.anchorMin = new Vector2(ColX[column], 0f);
                rect.anchorMax = new Vector2(ColX[column] + ColW[column], 1f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.offsetMin = new Vector2(column == 0 ? 24f : 0f, 0f);
                rect.offsetMax = Vector2.zero;
                if (item is TMP_Text t) {
                    t.alignment = TextAlignmentOptions.MidlineLeft;
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    t.overflowMode = TextOverflowModes.Ellipsis;
                }
            }
        }

        private static void Edge(Graphic graphic) {
            var edge = graphic.gameObject.AddComponent<Outline>();
            edge.effectColor = Theme.Border;
            edge.effectDistance = new Vector2(1f, -1f);
        }

        // A button with an icon and a label (Refresh).
        private static Button IconTextButton(Transform parent, string icon, string label, Action click, bool main = false) {
            var button = Ui.Button(parent, label, null, click, main, Theme.Radius);
            var row = Ui.Rect("Content", button.transform).Fill();
            var layout = Ui.Row(row, 8f, new RectOffset(16, 18, 0, 0), TextAnchor.MiddleCenter);
            layout.childForceExpandWidth = false;
            var glyph = Ui.Image(row, "Icon", main ? Theme.OnAccent : Theme.Text);
            glyph.sprite = Theme.Icon(icon);
            glyph.raycastTarget = false;
            glyph.Size(17f, 17f);
            var text = Ui.Text(row, "Label", label, 16f, main ? Theme.OnAccent : Theme.Text, Theme.SemiBold);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.Size(text.preferredWidth + 2f, 30f);
            button.Size(text.preferredWidth + 17f + 8f + 34f + 4f, 44f, 0f);
            return button;
        }

        // A big tile: an icon in a small square, a bold title and a line under it.
        private static Button WayTile(Transform parent, string icon, string title, string line, bool main, Action click) {
            var button = Ui.Button(parent, title, null, click, main, Theme.RadiusPanel);
            if (!main) {
                button.targetGraphic.color = Theme.PanelRaised;
                Edge(button.targetGraphic);
            }
            var rect = (RectTransform)button.transform;
            rect.Size(-1, 158f, 1f);
            var square = Ui.Image(rect, "Icon Back", main ? new Color(1f, 1f, 1f, 0.18f) : Theme.AccentSoft, 10f);
            square.raycastTarget = false;
            square.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(48f, 48f));
            if (main) square.gameObject.AddComponent<ThemeKeep>();
            var glyph = Ui.Image(square.transform, "Icon", main ? Theme.OnAccent : Theme.AccentText);
            glyph.sprite = Theme.Icon(icon);
            glyph.raycastTarget = false;
            glyph.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f));
            var name = Ui.Text(rect, "Title", title, 25f, main ? Theme.OnAccent : Theme.Text, Theme.Bold);
            name.raycastTarget = false;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 50f), new Vector2(380f, 34f));
            var sub = Ui.Text(rect, "Line", line, 16f, main ? new Color(Theme.OnAccent.r, Theme.OnAccent.g, Theme.OnAccent.b, 0.88f) : Theme.TextDim, Theme.Medium);
            sub.raycastTarget = false;
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 22f), new Vector2(380f, 24f));
            return button;
        }

        // A message in the middle of an empty list.
        private static void Empty(RectTransform list, string title, string line, Color color) {
            var middle = Ui.Rect("Empty", list.parent);
            middle.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            middle.Fill();
            var column = Ui.Column(middle, 8f, new RectOffset(40, 40, 0, 0));
            column.childAlignment = TextAnchor.MiddleCenter;
            Ui.Text(middle, "Title", title, 22f, Theme.Text, Theme.SemiBold, TextAlignmentOptions.Center).Size(-1, 32f);
            if (line.Length == 0) return;
            var text = Ui.Text(middle, "Line", line, 16f, color, null, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.Size(-1, 48f);
        }

        // A scrolling list that fills the space left in a column.
        private static RectTransform ListIn(RectTransform parent) {
            var frame = Ui.Image(parent, "List", new Color(0f, 0f, 0f, 0f), 0f, true);
            frame.rectTransform.Fill();
            var viewport = frame.rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();
            var column = Ui.Rect("Column", viewport);
            column.anchorMin = new Vector2(0f, 1f);
            column.anchorMax = new Vector2(1f, 1f);
            column.pivot = new Vector2(0.5f, 1f);
            column.sizeDelta = Vector2.zero;
            Ui.Column(column, 0f);
            column.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.CatchScroll();   // V2 (build 183): the wheel reaches it
            scroll.viewport = viewport;
            scroll.content = column;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            return column;
        }

        private static readonly Color[] HostColors = {
            new(0f, 0.47f, 0.78f), new(0.55f, 0.36f, 0.96f), new(0.96f, 0.5f, 0.15f), new(0.18f, 0.7f, 0.45f), new(0.9f, 0.3f, 0.4f), new(0.1f, 0.65f, 0.75f),
        };

        private void RoomRow(RectTransform parent, MatchInfo match) {
            var row = Ui.Image(parent, "Room", new Color(Theme.Hover.r, Theme.Hover.g, Theme.Hover.b, 0f), 0f, true);
            var tint = row.gameObject.AddComponent<Interface.HoverTint>();
            tint.target = row;
            tint.hover = new Color(Theme.Hover.r, Theme.Hover.g, Theme.Hover.b, 0.5f);
            var rect = row.rectTransform;
            rect.Size(-1, 78f);
            var same = match.SameVersion;
            var hostName = NameFilter.Shown(string.IsNullOrEmpty(match.host) ? match.name : match.host, "Host");

            // room: a colored initial, its name and who hosts it
            var who = Ui.Rect("Who", rect);
            var initial = Ui.Image(who, "Initial", HostColors[Mathf.Abs(hostName.GetHashCode()) % HostColors.Length]);
            initial.sprite = Theme.Circle;
            initial.raycastTarget = false;
            initial.gameObject.AddComponent<ThemeKeep>();
            initial.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(38f, 38f));
            var letter = Ui.Text(initial.transform, "Letter", hostName.Length > 0 ? char.ToUpperInvariant(hostName.Trim()[0]).ToString() : "?", 17f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
            letter.rectTransform.Fill();
            var title = Ui.Text(who, "Name", NameFilter.Shown(match.name, "Room"), 18f, same ? Theme.Text : Theme.TextDim, Theme.SemiBold);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(54f, 1f), new Vector2(420f, 26f));
            var sub = Ui.Text(who, "Host", "Hosted by " + hostName + (match.password ? " · Password" : ""), 14.5f, Theme.TextFaint);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            sub.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(match.password ? 74f : 54f, -1f), new Vector2(400f, 22f));
            if (match.password) {
                var lockIcon = Ui.Image(who, "Lock", Theme.TextFaint);
                lockIcon.sprite = Theme.Icon("lock");
                lockIcon.raycastTarget = false;
                lockIcon.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(54f, -3f), new Vector2(15f, 15f));
            }
            Badges.Beside(title, match.hostBadges);

            var mode = Ui.Text(rect, "Mode", ShortMode(match.mode) + " match", 16f, Theme.Text);
            var seats = Ui.Rect("Seats", rect);
            Pips(seats, match.seats, match.players, match.max, match.mode);
            var statusBox = Ui.Rect("Status", rect);
            var waitingColor = match.playing ? Theme.Warning : Theme.Success;
            var pill = Ui.Image(statusBox, "Pill", new Color(waitingColor.r, waitingColor.g, waitingColor.b, 0.16f), 6f);
            pill.raycastTarget = false;
            pill.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(match.playing ? 90f : 82f, 26f));
            var pillText = Ui.Text(pill.transform, "Text", match.playing ? "IN MATCH" : "WAITING", 13f, waitingColor, Theme.Bold, TextAlignmentOptions.Center);
            pillText.rectTransform.Fill();
            pillText.characterSpacing = 3f;
            var version = Ui.Text(rect, "Version", "Build " + match.build, 16f, same ? Theme.Text : Theme.TextFaint);
            Columns(rect, (who, 0), (mode, 1), (seats, 2), (statusBox, 3), (version, 4));

            Button action;
            if (same) {
                var full = match.players >= match.max;
                var watch = match.playing;
                action = Ui.Button(rect, "Action", full ? "Full" : watch ? "Watch" : "Join", () => JoinListed(match), !full && !watch, Theme.Radius, 16f);
                if (full || watch) action.targetGraphic.color = Theme.Hover;
                action.interactable = !busy && !full;
                if (watch) Ui.Tip(action, "In a match", null, "They're playing now. You'll be in the room when the match ends.");
            }
            else {
                action = Ui.Button(rect, "Version", "Why?", () => OnlineWindow.VersionDialog(MatchSessions.VersionProblem("Build " + match.build, match.build)), false, Theme.Radius, 16f);
                action.targetGraphic.color = Theme.Hover;
            }
            var a = (RectTransform)action.transform;
            Destroy(action.GetComponent<HorizontalLayoutGroup>());
            a.anchorMin = a.anchorMax = a.pivot = new Vector2(1f, 0.5f);
            a.anchoredPosition = new Vector2(-24f, 0f);
            a.sizeDelta = new Vector2(84f, 40f);
            var divider = Ui.Image(rect, "Divider", Theme.Divider);
            divider.raycastTarget = false;
            divider.rectTransform.anchorMin = new Vector2(0f, 0f);
            divider.rectTransform.anchorMax = new Vector2(1f, 0f);
            divider.rectTransform.pivot = new Vector2(0.5f, 0f);
            divider.rectTransform.sizeDelta = new Vector2(0f, 1f);
        }

        private static string ShortMode(string mode) => mode == MatchSessions.Modes[0] ? "2v2" : mode == MatchSessions.Modes[1] ? "1v1" : string.IsNullOrEmpty(mode) ? "Match" : mode;

        // The seats as small squares, red then blue: filled = someone sits there, an outline = free; then "3 / 4".
        private static void Pips(RectTransform box, string seats, int players, int max, string mode) {
            var order = MatchSessions.SeatsOf(mode);
            var x = 0f;
            for (var i = 0; i < order.Length; i++) {
                var seat = order[i];
                var taken = seats.Length == 4 ? seats[seat] == '1' : i < players;
                var color = MatchSessions.SeatIsRed(seat) ? RedSeat : BlueSeat;
                var pip = Ui.Image(box, "Seat " + seat, color, 4f);
                pip.raycastTarget = false;
                pip.gameObject.AddComponent<ThemeKeep>();
                pip.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(16f, 16f));
                if (!taken) {
                    var hole = Ui.Image(pip.transform, "Free", Theme.Field, 3f);
                    hole.raycastTarget = false;
                    hole.rectTransform.Fill(2.5f, 2.5f, 2.5f, 2.5f);
                }
                x += 24f;
                if (i == order.Length / 2 - 1) x += 6f;
            }
            var count = Ui.Text(box, "Count", players + " / " + max, 15f, Theme.TextDim);
            count.textWrappingMode = TextWrappingModes.NoWrap;
            count.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x + 4f, 0f), new Vector2(70f, 24f));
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
            // V2 (build 177): the approved design (Design/mockups/Room.png).
            var session = MatchSessions.Current;
            var seats = MatchSessions.Seats;
            if (seats.Length == 0) {   // a Skills race: everyone on their own field, no seats
                Lobby();
                return;
            }
            var me = session.CurrentPlayer;
            var auton = MatchSessions.SessionProp(MatchSessions.AutonKey) == "1";

            // Top: back, the room's name and chips; the code (Copy) and the host's Rules.
            var head = Row(64f);
            head.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            var back = IconButton(head, "arrow-left", "Leave room", () => {
                _ = MatchSessions.Leave(null);
                Show(Page.Servers);
            });
            back.Size(40f, 40f);
            var titles = Ui.Rect("Titles", head);
            Ui.Column(titles, 8f);
            titles.Size(-1, 64f, 1f);
            var title = Ui.Text(titles, "Heading", NameFilter.Shown(session.Name, "Room"), 32f, Theme.Text, Theme.Bold);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.Size(-1, 36f);
            var chips = Ui.Rect("Chips", titles);
            Ui.Row(chips, 6f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            chips.Size(-1, 24f);
            foreach (var chip in new[] { ShortMode(MatchSessions.SessionProp(MatchSessions.ModeKey)) + " match", "Override 2026-27", auton ? "Autonomous on" : "No autonomous",
                         "Build " + BuildInfo.Build, session.IsPrivate ? "Private" : null, session.HasPassword ? "Password" : null }) {
                if (chip == null) continue;
                Chip(chips, chip);
            }
            var codeBox = Ui.Image(head, "Code", Theme.Field, Theme.Radius, true);
            Edge(codeBox);
            var codeRect = codeBox.rectTransform;
            Ui.Row(codeRect, 10f, new RectOffset(14, 5, 5, 5), TextAnchor.MiddleLeft).childForceExpandWidth = false;
            codeRect.Size(250f, 50f, 0f);
            var codeText = Ui.Rect("Text", codeRect);
            Ui.Column(codeText, 0f).childAlignment = TextAnchor.MiddleLeft;
            codeText.Size(-1, 40f, 1f);
            var codeLabel = Ui.Text(codeText, "Label", "ROOM CODE", 11f, Theme.TextFaint, Theme.SemiBold);
            codeLabel.characterSpacing = 4f;
            codeLabel.Size(-1, 15f);
            var code = Ui.Text(codeText, "Code", session.Code, 20f, Theme.Text, Theme.Bold);
            code.characterSpacing = 8f;
            code.Size(-1, 24f);
            var copy = IconTextButton(codeRect, "copy", copiedUntil > Time.unscaledTime ? "Copied" : "Copy", () => {
                GUIUtility.systemCopyBuffer = OnlineWindow.InviteText(session);
                Audio.Sounds.Play(Audio.Sounds.Tick);
                copiedUntil = Time.unscaledTime + 2f;
                Rebuild();
                Invoke(nameof(Rebuild), 2.05f);
            });
            copy.targetGraphic.color = Theme.Hover;
            ((RectTransform)copy.transform).Size(96f, 40f, 0f);
            Ui.Tip(copy, "Copy invite", null, "Copies a message with the code to paste in Discord or a chat.");
            if (session.IsHost) {
                var rules = IconTextButton(head, "sliders-horizontal", "Rules", null);
                ((RectTransform)rules.transform).Size(108f, 50f, 0f);
                rules.onClick.AddListener(() => Popup.Open((RectTransform)rules.transform,
                    new[] { "Autonomous period: " + (auton ? "on" : "off"), "Private (code only): " + (session.IsPrivate ? "on" : "off") }, -1, i => {
                        if (i == 0) SetRoomProperty(MatchSessions.AutonKey, auton ? "0" : "1");
                        else SetPrivate(!session.IsPrivate);
                    }));
            }
            Ui.Rect("Space", content).Size(-1, 18f);

            // The seats: red on the left, blue on the right.
            var field = Ui.Rect("Seats", content);
            var columns = Ui.Row(field, 24f);
            columns.childForceExpandHeight = false;
            columns.childAlignment = TextAnchor.UpperLeft;
            field.Size(-1, 300f);
            field.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            foreach (var red in new[] { true, false }) {
                var side = Ui.Rect(red ? "Red" : "Blue", field);
                var sideLayout = Ui.Column(side, 14f);
                sideLayout.childForceExpandHeight = false;
                side.Size(-1, 300f, 1f);
                var mine = seats.Where(s => MatchSessions.SeatIsRed(s) == red).ToArray();
                var taken = mine.Count(s => MatchSessions.InSeat(s) != null);
                var label = Ui.Rect("Label", side);
                Ui.Row(label, 10f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
                label.Size(-1, 24f);
                var square = Ui.Image(label, "Square", red ? RedSeat : BlueSeat, 3f);
                square.gameObject.AddComponent<ThemeKeep>();
                square.Size(13f, 13f);
                var name = Ui.Text(label, "Name", red ? "RED" : "BLUE", 16f, red ? RedSeat : BlueSeat, Theme.Bold);
                name.characterSpacing = 4f;
                name.gameObject.AddComponent<ThemeKeep>();
                name.Size(name.preferredWidth + 4f, 24f);
                Ui.Text(label, "Count", taken + " of " + mine.Length, 15f, Theme.TextFaint).Size(80f, 24f);
                foreach (var seat in mine) SeatCard(side, seat, session);
            }

            // Facts about the match.
            var facts = Ui.Rect("Facts", content);
            Ui.Row(facts, 16f).childForceExpandHeight = true;
            facts.Size(-1, 78f);
            facts.GetComponent<LayoutElement>().flexibleHeight = 0f;
            Fact(facts, "timer", "Match", auton ? "0:15 + 1:45" : "1:45");
            Fact(facts, "grid-3x3", "Field", "Full detail");
            Fact(facts, "mic", "Voice", Voice.CanHear ? "Your alliance only" : "Off for you");
            Fact(facts, "users", "Starts", "When all are ready");
            Ui.Rect("Space", content).Size(-1, 6f);

            // Bottom: your robot, Ready, Start.
            var mySeat = MatchSessions.SeatOf(me);
            var myReady = MatchSessions.Get(me, MatchSessions.ReadyKey) == "1";
            var myRobot = MatchSessions.Get(me, MatchSessions.RobotKey);
            var waiting = Waiting(session);
            var barImage = Ui.Image(content, "You", Theme.PanelRaised, Theme.RadiusPanel, true);
            Edge(barImage);
            var bar = barImage.rectTransform;
            Ui.Row(bar, 16f, new RectOffset(18, 18, 14, 14), TextAnchor.MiddleLeft).childForceExpandWidth = false;
            bar.Size(-1, 104f);
            bar.GetComponent<LayoutElement>().flexibleHeight = 0f;
            var thumbBack = Ui.Image(bar, "Picture", Theme.Field, Theme.Radius);
            thumbBack.Size(116f, 76f);
            if (!string.IsNullOrEmpty(myRobot)) {
                var picture = RobotPicture(myRobot);
                if (picture != null) {
                    var raw = new GameObject("Robot", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                    raw.transform.SetParent(thumbBack.transform, false);
                    raw.texture = picture;
                    raw.raycastTarget = false;
                    raw.rectTransform.Fill(4f, 4f, 4f, 4f);
                    raw.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                    raw.GetComponent<AspectRatioFitter>().aspectRatio = 1.6f;
                }
            }
            else {
                var glyph = Ui.Image(thumbBack.transform, "Icon", Theme.TextFaint);
                glyph.sprite = Theme.Icon("bot");
                glyph.raycastTarget = false;
                glyph.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 32f));
            }
            var robotLabel = Ui.Rect("Robot", bar);
            Ui.Column(robotLabel, 2f).childAlignment = TextAnchor.MiddleLeft;
            robotLabel.Size(-1, 76f, 1f);
            Caps(robotLabel, "YOUR ROBOT", Theme.TextFaint).Size(-1, 18f);
            var robotName = Ui.Text(robotLabel, "Name", string.IsNullOrEmpty(myRobot) ? "None yet: choose one" : myRobot, 20f, string.IsNullOrEmpty(myRobot) ? Theme.Warning : Theme.Text, Theme.Bold);
            robotName.textWrappingMode = TextWrappingModes.NoWrap;
            robotName.overflowMode = TextOverflowModes.Ellipsis;
            robotName.Size(-1, 28f);
            var status = waiting ?? (session.IsHost ? "Everyone is ready: start the match" : "Everyone is ready: the host starts the match");
            if (!string.IsNullOrEmpty(myRobot) && waiting != null && myReady) status = "Ready · " + waiting;
            var statusText = Ui.Text(robotLabel, "Status", status, 14.5f, waiting == null ? Theme.Success : Theme.TextDim);
            statusText.textWrappingMode = TextWrappingModes.NoWrap;
            statusText.overflowMode = TextOverflowModes.Ellipsis;
            statusText.Size(-1, 22f);
            var change = IconTextButton(bar, "folder-open", string.IsNullOrEmpty(myRobot) ? "Choose robot" : "Change robot", null);
            ((RectTransform)change.transform).Size(178f, 52f, 0f);
            change.onClick.AddListener(() => RobotMenu((RectTransform)change.transform));
            Ui.Tip(change, "Your robot", null, "One of your builds, or the sample " + SampleRobot + ". It needs a V5 Brain: on the field the robot is the Brain and everything connected to it.");
            var readyButton = IconTextButton(bar, myReady ? "check" : "circle-check", myReady ? "Ready" : "Ready up", () => {
                if (!myReady && mySeat < 0) {
                    Interface.Interface.Say("Pick a seat first", false);
                    return;
                }
                if (!myReady && string.IsNullOrEmpty(MatchSessions.RobotName())) {
                    Interface.Interface.Say(Game.SkillsGame.RobotProblem() ?? "Choose your robot first", false);
                    return;
                }
                MatchSessions.Set(MatchSessions.ReadyKey, myReady ? "0" : "1");
            });
            ((RectTransform)readyButton.transform).Size(136f, 52f, 0f);
            if (myReady) {
                var green = Theme.Success;
                readyButton.targetGraphic.color = new Color(green.r, green.g, green.b, 0.14f);
                var o = readyButton.targetGraphic.gameObject.AddComponent<Outline>();
                o.effectColor = green;
                o.effectDistance = new Vector2(1.5f, -1.5f);
                foreach (var g in readyButton.GetComponentsInChildren<Graphic>()) if (g != readyButton.targetGraphic) g.color = green;
                Ui.Tip(readyButton, "Ready", null, "Click to take it back.");
            }
            if (session.IsHost) {
                var start = IconTextButton(bar, "play", "Start match", () => {
                    var problem = OnlineMatch.HostStart();
                    if (problem != null) Interface.Interface.Say(problem, false);
                }, true);
                ((RectTransform)start.transform).Size(170f, 52f, 0f);
                start.interactable = waiting == null;
            }
        }

        // A small round-cornered label ("2v2 match").
        private static void Chip(Transform parent, string text) {
            var chip = Ui.Image(parent, text, Theme.Hover, 6f);
            chip.raycastTarget = false;
            var label = Ui.Text(chip.transform, "Text", text, 13.5f, Theme.TextDim, Theme.Medium, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.Fill();
            chip.Size(label.preferredWidth + 20f, 24f);
        }

        // A fact tile: an icon square, a small label and a bold value.
        private static void Fact(Transform parent, string icon, string label, string value) {
            var tile = Ui.Image(parent, label, Theme.PanelRaised, Theme.RadiusPanel);
            tile.raycastTarget = false;
            Edge(tile);
            tile.Size(-1, 78f, 1f);
            var square = Ui.Image(tile.transform, "Icon Back", Theme.Hover, 8f);
            square.raycastTarget = false;
            square.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(38f, 38f));
            var glyph = Ui.Image(square.transform, "Icon", Theme.TextDim);
            glyph.sprite = Theme.Icon(icon);
            glyph.raycastTarget = false;
            glyph.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 18f));
            var small = Ui.Text(tile.transform, "Label", label, 14f, Theme.TextFaint);
            small.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(68f, 11f), new Vector2(240f, 20f));
            var big = Ui.Text(tile.transform, "Value", value, 16.5f, Theme.Text, Theme.SemiBold);
            big.textWrappingMode = TextWrappingModes.NoWrap;
            big.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(68f, -10f), new Vector2(240f, 24f));
        }

        // A square button with only an icon.
        private static Button IconButton(Transform parent, string icon, string tip, Action click) {
            var button = Ui.Button(parent, tip, null, click, false, Theme.Radius);
            button.targetGraphic.color = Theme.Hover;
            var glyph = Ui.Image(button.transform, "Icon", Theme.Text);
            glyph.sprite = Theme.Icon(icon);
            glyph.raycastTarget = false;
            glyph.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 18f));
            Ui.Tip(button, tip, null, null);
            return button;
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
            // V2 (build 177): the approved design: a card with the alliance's bar on its left, the player's picture, name,
            // badges, quadrant, robot, a READY / CHOOSING pill and a ••• menu; an empty seat is dashed with Sit here.
            var player = MatchSessions.InSeat(seat);
            var me = session.CurrentPlayer;
            var mine = player != null && player.Id == me?.Id;
            var red = MatchSessions.SeatIsRed(seat);
            var color = red ? RedSeat : BlueSeat;
            var card = Ui.Image(parent, "Seat " + seat, player == null ? new Color(0f, 0f, 0f, 0f) : Theme.PanelRaised, Theme.RadiusPanel, true);
            var rect = card.rectTransform;
            rect.Size(-1, 104f);
            if (player == null) {
                var dash = Ui.Image(rect, "Dashed", Theme.Border, Theme.RadiusPanel);
                dash.sprite = Theme.DashedRounded;
                dash.type = Image.Type.Tiled;
                dash.pixelsPerUnitMultiplier = 1f;
                dash.raycastTarget = false;
                dash.rectTransform.Fill();
            }
            else {
                Edge(card);
                var bar = Ui.Image(rect, "Bar", color, 2f);
                bar.raycastTarget = false;
                bar.gameObject.AddComponent<ThemeKeep>();
                bar.rectTransform.anchorMin = new Vector2(0f, 0f);
                bar.rectTransform.anchorMax = new Vector2(0f, 1f);
                bar.rectTransform.pivot = new Vector2(0f, 0.5f);
                bar.rectTransform.offsetMin = new Vector2(0f, 0f);
                bar.rectTransform.offsetMax = new Vector2(4f, 0f);
            }
            var pic = Ui.Rect("Picture", rect).Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(64f, 64f));
            if (player == null) {
                var ring = Ui.Image(pic, "Ring", Theme.Border);
                ring.sprite = Theme.CircleOutline;
                ring.raycastTarget = false;
                ring.rectTransform.Fill();
                var plus = Ui.Image(pic, "Plus", Theme.TextFaint);
                plus.sprite = Theme.Icon("plus");
                plus.raycastTarget = false;
                plus.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
                var open = Ui.Text(rect, "Open", "Open seat", 18f, Theme.TextDim, Theme.SemiBold);
                open.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(100f, 11f), new Vector2(260f, 26f));
                var where0 = Ui.Text(rect, "Where", MatchSessions.SeatName(seat) + " quadrant", 14.5f, Theme.TextFaint);
                where0.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(100f, -12f), new Vector2(260f, 22f));
                if (me != null && MatchSessions.SeatOf(me) != seat) {
                    var sit = Ui.Button(rect, "Sit here", "Sit here", () => MatchSessions.TakeSeat(seat), false, Theme.Radius, 15f);
                    sit.targetGraphic.color = Theme.Hover;
                    var s = (RectTransform)sit.transform;
                    s.anchorMin = s.anchorMax = s.pivot = new Vector2(1f, 0.5f);
                    s.anchoredPosition = new Vector2(-18f, 0f);
                    s.sizeDelta = new Vector2(92f, 40f);
                }
                return;
            }
            var avatar = AvatarView.Make(pic, 64f);
            var who = MatchSessions.Get(player, MatchSessions.NameKey);
            if (string.IsNullOrEmpty(who)) who = "Player";
            avatar.Show(Cosmetics.Find(MatchSessions.Get(player, MatchSessions.AvatarKey)), who);

            var nameLine = Ui.Rect("Name", rect).Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(98f, 24f), new Vector2(300f, 28f));
            nameLine.anchorMax = new Vector2(1f, 0.5f);
            nameLine.offsetMax = new Vector2(-170f, nameLine.offsetMax.y);
            Ui.Row(nameLine, 8f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            if (!MatchSessions.CanHear(player)) OnlineWindow.CantHearIcon(nameLine, mine ? "You can't hear voice chat" : who + " can't hear voice chat", 20f);
            var name = Ui.Text(nameLine, "Name", who + (mine ? " (you)" : ""), 18f, Theme.Text, Theme.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.Size(-1, 28f, 1f);
            Badges.Beside(name, MatchSessions.Get(player, MatchSessions.BadgesKey));
            Ranked.Beside(name, MatchSessions.Get(player, Ranked.RankKey));   // V2 (build 156): hidden until ranked opens
            var where = Ui.Text(rect, "Where", MatchSessions.SeatName(seat) + " quadrant" + (player.Id == session.Host ? " · host" : ""), 14.5f, Theme.TextFaint);
            where.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(98f, 0f), new Vector2(300f, 22f));
            var robot = MatchSessions.Get(player, MatchSessions.RobotKey);
            var robotIcon = Ui.Image(rect, "Robot icon", Theme.TextDim);
            robotIcon.sprite = Theme.Icon("box");
            robotIcon.raycastTarget = false;
            robotIcon.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(98f, -24f), new Vector2(15f, 15f));
            var robotText = Ui.Text(rect, "Robot", string.IsNullOrEmpty(robot) ? "No robot yet" : robot, 15.5f, string.IsNullOrEmpty(robot) ? Theme.TextFaint : Theme.TextDim);
            robotText.textWrappingMode = TextWrappingModes.NoWrap;
            robotText.overflowMode = TextOverflowModes.Ellipsis;
            robotText.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(120f, -24f), new Vector2(280f, 22f));
            robotText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            robotText.rectTransform.offsetMax = new Vector2(-170f, robotText.rectTransform.offsetMax.y);

            var ready = MatchSessions.Get(player, MatchSessions.ReadyKey) == "1";
            var tint = ready ? Theme.Success : Theme.TextFaint;
            var pill = Ui.Image(rect, "Ready", new Color(tint.r, tint.g, tint.b, ready ? 0.16f : 0.12f), 6f);
            pill.raycastTarget = false;
            pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = pill.rectTransform.pivot = new Vector2(1f, 0.5f);
            pill.rectTransform.anchoredPosition = new Vector2(mine ? -18f : -66f, 0f);
            var pillText = Ui.Text(pill.transform, "Text", ready ? "READY" : string.IsNullOrEmpty(robot) ? "CHOOSING" : "NOT READY", 12.5f, ready ? Theme.Success : Theme.TextDim, Theme.Bold, TextAlignmentOptions.Center);
            pillText.characterSpacing = 3f;
            pillText.textWrappingMode = TextWrappingModes.NoWrap;
            pillText.rectTransform.Fill();
            pill.rectTransform.sizeDelta = new Vector2(pillText.preferredWidth + 22f, 26f);
            if (mine) return;
            // Another player: Report, Vote kick and (the host) Remove, folded into one menu.
            var id = player.Id;
            var more = IconButton(rect, "ellipsis", who, null);
            more.targetGraphic.color = new Color(0f, 0f, 0f, 0f);
            var m = (RectTransform)more.transform;
            m.anchorMin = m.anchorMax = m.pivot = new Vector2(1f, 0.5f);
            m.anchoredPosition = new Vector2(-14f, 0f);
            m.sizeDelta = new Vector2(40f, 40f);
            Ui.Tip(more, who, null, "Profile, add friend, report, vote to kick" + (session.IsHost ? ", remove" : ""));
            more.onClick.AddListener(() => {
                // V2 (build 183): their profile and friends first
                var labels = new System.Collections.Generic.List<string> { "View profile" };
                var isFriend = Friends.List.Any(f => f.id == id);
                if (!Accounts.IsGuest && !isFriend && !Friends.Outgoing.Any(f => f.id == id)) labels.Add("Add friend");
                labels.Add("Report " + who);
                if (MatchSessions.CanVoteKick(id)) labels.Add((MatchSessions.VotedFor(id) ? "Take back vote to kick" : "Vote to kick") + " (" + MatchSessions.KickVotes(id) + "/" + MatchSessions.KickVotesNeeded() + ")");
                if (session.IsHost) labels.Add("Remove from the room");
                Popup.Open((RectTransform)more.transform, labels.ToArray(), -1, i => {
                    var chosen = labels[i];
                    if (chosen == "View profile") ShowPlayer(id);
                    else if (chosen == "Add friend") FriendAction("request", id, null, "Friend request sent to " + who);
                    else if (chosen.StartsWith("Report")) PlayerReports.Open(id, who);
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
