using System;
using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Online {
    // V2 (build 183): the Friends page, other players' profiles and the "looking to play" waiting list (Friends.cs, Cloud
    // Code Friends.js), in the Multiplayer screen's style.
    public partial class OnlineScreen {
        private string friendUser = "";
        private string shownPlayer;                 // the profile page's player id
        private Friends.ProfileData shownProfile;   // null while it loads
        private bool profileLoading, friendsBusy;
        private Page profileBack = Page.Friends;

        private void WatchFriends() {
            Friends.Changed -= FriendsChanged;
            Friends.Changed += FriendsChanged;
        }

        private void FriendsChanged() {
            if (this != null && (page == Page.Friends || page == Page.Servers || page == Page.Lobby)) dirty = true;
        }

        /// <summary>Opens a player's profile (from a room's seat, the friends list, the waiting list, the leaderboard).</summary>
        public void ShowPlayer(string id) {
            if (string.IsNullOrEmpty(id)) return;
            if (page != Page.Player) profileBack = page == Page.Lobby || page == Page.Leaderboard || page == Page.Servers ? page : Page.Friends;
            shownPlayer = id;
            shownProfile = null;
            LoadProfile(id);
            Show(Page.Player);
        }

        private async void LoadProfile(string id) {
            profileLoading = true;
            var data = await Friends.Profile(id);
            if (this == null || shownPlayer != id) return;
            profileLoading = false;
            shownProfile = data;
            dirty = true;
        }

        private async void FriendAction(string action, string to, Dictionary<string, object> extra = null, string done = null) {
            if (friendsBusy) return;
            friendsBusy = true;
            dirty = true;
            var said = await Friends.Do(action, to, extra);
            friendsBusy = false;
            if (this == null) return;
            if (said != null) Interface.Interface.Say(said, false);
            else if (done != null) Interface.Interface.Announce(done);
            if (page == Page.Player && shownPlayer != null) LoadProfile(shownPlayer);
            dirty = true;
        }

        // ------------------------------------------------------------------ the Friends page

        private void FriendsPage() {
            WatchFriends();
            var head = Row(46f);
            Ui.Text(head, "Heading", "Friends", 36f, Theme.Text, Theme.Bold).Size(-1, 46f, 1f);
            var online = Friends.List.Count(f => f.online);
            Ui.Text(head, "Count", Friends.List.Count == 0 ? "" : online + " of " + Friends.List.Count + " online", 16f, Theme.TextDim, null, TextAlignmentOptions.MidlineRight).Size(220f, 46f);
            var sub = Ui.Text(content, "Sub", "Add friends, see when they're online, join their rooms and invite them to yours.", 17f, Theme.TextDim);
            sub.Size(-1, 26f);
            Ui.Rect("Space", content).Size(-1, 8f);

            if (Accounts.IsGuest) {
                var card = OnlineWindow.GlassPanel(content, "Guest", Theme.PanelRaised, Theme.RadiusPanel);
                card.Size(-1, 92f);
                var col = Ui.Rect("Column", card.transform).Fill(22, 14, 22, 14);
                Ui.Column(col, 6f);
                Ui.Text(col, "Title", "Friends need an account", 20f, Theme.Text, Theme.SemiBold).Size(-1, 28f);
                var line = Ui.Rect("Line", col);
                Ui.Row(line, 10f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
                line.Size(-1, 34f);
                Ui.Text(line, "Text", "A guest is tied to this computer. Make a free account and your friends come with you.", 15f, Theme.TextDim).Size(-1, 34f, 1f);
                Ui.Button(line, "Make", "Make an account", () => Show(Page.Account), true, Theme.Radius, 15f).Size(170f, 34f);
                Ui.Rect("Space", content).Size(-1, 10f);
            }
            else {
                // Add by username.
                var add = Row(44f);
                Ui.Text(add, "Label", "Add a friend", 16f, Theme.TextDim, Theme.Medium).Size(130f, 44f);
                var field = DarkField(add, "Username", friendUser, v => friendUser = v, 17f);
                field.characterLimit = 20;
                if (field.placeholder == null) {
                    var hint = Ui.Text(field.textViewport, "Placeholder", "Their username", 17f, Theme.TextFaint);
                    hint.rectTransform.Fill();
                    field.placeholder = hint;
                }
                field.onSubmit.AddListener(_ => AddByUsername());
                field.Size(320f, 44f);
                var send = Ui.Button(add, "Send", friendsBusy ? "Sending…" : "Send request", AddByUsername, true, Theme.Radius, 16f);
                send.Size(160f, 44f);
                send.interactable = !friendsBusy;
                Ui.Rect("Fill", add).Size(-1, 44f, 1f);
                var hintLine = Ui.Text(content, "Hint", "Or add someone from a room: the ••• on their seat, or their profile.", 14f, Theme.TextFaint);
                hintLine.Size(-1, 22f);
            }
            if (Friends.Problem.Length > 0) Ui.Text(content, "Problem", Friends.Problem, 15f, Theme.Warning).Size(-1, 22f);

            var list = ScrollList(300f);
            if (!Friends.Loaded) {
                Friends.RefreshSoon();
                FriendNote(list, "Loading your friends…");
                return;
            }
            if (Friends.Incoming.Count > 0) {
                FriendCaps(list, "FRIEND REQUESTS · " + Friends.Incoming.Count, Theme.AccentText);
                foreach (var p in Friends.Incoming) PersonRow(list, p, "Wants to be your friend", Theme.AccentText, r => {
                    FriendButton(r, "Accept", true, () => FriendAction("accept", p.id, null, "You and " + p.name + " are friends"));
                    FriendButton(r, "Decline", false, () => FriendAction("decline", p.id));
                });
                FriendGap(list);
            }
            FriendCaps(list, "FRIENDS · " + Friends.List.Count, Theme.TextFaint);
            if (Friends.List.Count == 0) FriendNote(list, Accounts.IsGuest ? "Make an account to add friends." : "No friends yet. Send a request by username, or from a room.");
            var session = MatchSessions.Current;
            foreach (var f in Friends.List) {
                var status = !f.online ? "Offline" : f.room.Length > 0 ? "In a room" + (f.roomname.Length > 0 ? ": " + f.roomname : "") : f.waiting ? "Looking to play" : "Online";
                var color = !f.online ? Theme.TextFaint : f.waiting ? Theme.Warning : Theme.Success;
                PersonRow(list, f, status, color, r => {
                    if (f.online && f.room.Length > 0 && session == null) FriendButton(r, "Join", true, () => OnlineWindow.JoinRoom(f.room));
                    if (session != null && f.online) FriendButton(r, "Invite", true, () => FriendAction("invite", f.id, new Dictionary<string, object> { { "code", session.Code ?? "" }, { "roomname", session.Name ?? "" } }, "Invited " + f.name));
                    MoreMenu(r, f, true);
                }, f.online);
            }
            if (Friends.Outgoing.Count > 0) {
                FriendGap(list);
                FriendCaps(list, "SENT REQUESTS · " + Friends.Outgoing.Count, Theme.TextFaint);
                foreach (var p in Friends.Outgoing) PersonRow(list, p, "Waiting for them to accept", Theme.TextDim, r => FriendButton(r, "Cancel", false, () => FriendAction("cancel", p.id)));
            }
            if (Friends.Blocked.Count > 0) {
                FriendGap(list);
                FriendCaps(list, "BLOCKED · " + Friends.Blocked.Count, Theme.TextFaint);
                foreach (var p in Friends.Blocked) PersonRow(list, p, "Their requests and invites don't reach you", Theme.TextFaint, r => FriendButton(r, "Unblock", false, () => FriendAction("unblock", p.id)));
            }
        }

        private void AddByUsername() {
            var user = (friendUser ?? "").Trim();
            if (user.Length < 3) {
                Interface.Interface.Say("Type your friend's username first", false);
                return;
            }
            friendUser = "";
            FriendAction("request", null, new Dictionary<string, object> { { "user", user } }, "Friend request sent to " + user);
        }

        private static void FriendCaps(RectTransform parent, string text, Color color) {
            var label = Ui.Text(parent, "Caps", text, 14f, color, Theme.Medium);
            label.characterSpacing = 4f;
            label.Size(-1, 30f);
        }

        private static void FriendGap(RectTransform parent) => Ui.Rect("Gap", parent).Size(-1, 12f);

        private static void FriendNote(RectTransform parent, string text) {
            var t = Ui.Text(parent, "Note", text, 15f, Theme.TextDim);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.Size(-1, 30f);
        }

        // A person: picture, name, a status line, then the row's buttons (from `buttons`). Clicking the name opens their profile.
        private void PersonRow(RectTransform list, Friends.Person p, string status, Color statusColor, Action<RectTransform> buttons, bool lit = true) {
            var row = Ui.Image(list, "Person", Theme.PanelRaised, Theme.Radius, true);
            row.Size(-1, 64f);
            var rect = row.rectTransform;
            var layout = Ui.Row(rect, 12f, new RectOffset(12, 12, 8, 8), TextAnchor.MiddleLeft);
            layout.childForceExpandWidth = false;
            var pictureBox = Ui.Rect("Picture", rect);
            pictureBox.Size(46f, 46f);
            AvatarView.Make(pictureBox, 46f).Show(Cosmetics.Find(p.avatar), p.name);
            if (!lit) pictureBox.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
            var words = Ui.Rect("Words", rect);
            Ui.Column(words, 2f);
            words.Size(-1, 48f, 1f);
            var nameButton = Ui.Button(words, "Name", null, () => ShowPlayer(p.id), false, 4f);
            nameButton.targetGraphic.color = new Color(0f, 0f, 0f, 0f);
            nameButton.Size(-1, 24f);
            var name = Ui.Text(nameButton.transform, "Text", p.name, 18f, Theme.Text, Theme.SemiBold);
            name.rectTransform.Fill();
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            Ui.Tip(nameButton, p.name, null, "Open their profile");
            var dot = ColorUtility.ToHtmlStringRGB(statusColor);
            var line = Ui.Text(words, "Status", "<color=#" + dot + ">●</color>  " + status, 14f, Theme.TextDim);
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.overflowMode = TextOverflowModes.Ellipsis;
            line.Size(-1, 20f);
            buttons?.Invoke(rect);
        }

        private Button FriendButton(RectTransform row, string label, bool main, Action click) {
            var b = Ui.Button(row, label, label, click, main, Theme.Radius, 15f);
            if (!main) b.targetGraphic.color = Theme.Hover;
            b.Size(Mathf.Max(84f, label.Length * 9f + 30f), 36f);
            b.interactable = !friendsBusy;
            return b;
        }

        // ••• on a friend: profile, remove, block.
        private void MoreMenu(RectTransform row, Friends.Person p, bool friend) {
            var more = Ui.Button(row, "More", "•••", null, false, Theme.Radius, 15f);
            more.targetGraphic.color = Theme.Hover;
            more.Size(46f, 36f);
            more.onClick.AddListener(() => {
                var labels = new List<string> { "View profile" };
                if (friend) labels.Add("Remove friend");
                labels.Add("Block");
                Popup.Open((RectTransform)more.transform, labels.ToArray(), -1, i => {
                    var chosen = labels[i];
                    if (chosen == "View profile") ShowPlayer(p.id);
                    else if (chosen == "Remove friend") Confirm("Remove " + p.name + "?", "You won't be friends any more (they aren't told).", "Remove", () => FriendAction("remove", p.id));
                    else Confirm("Block " + p.name + "?", "They're taken off your friends, and their requests and invites won't reach you. You can unblock them later.", "Block", () => FriendAction("block", p.id));
                });
            });
        }

        private static void Confirm(string title, string text, string yes, Action act) {
            var dialog = OnlineWindow.GlassDialog(title, new Vector2(460f, 230f));
            var line = Ui.Text(dialog.Body, "Text", text, Theme.FontBody, Theme.TextDim);
            line.textWrappingMode = TextWrappingModes.Normal;
            line.rectTransform.Fill();
            Ui.Button(dialog.Footer, "Cancel", "Cancel", dialog.Close, false, 6f).Size(-1, 34f);
            Ui.Button(dialog.Footer, yes, yes, () => { dialog.Close(); act(); }, true, 6f).Size(-1, 34f);
        }

        // ------------------------------------------------------------------ looking to play (on the Play online page)

        private void LookingToPlayStrip() {
            WatchFriends();
            var strip = OnlineWindow.GlassPanel(content, "Looking to play", Theme.PanelRaised, Theme.RadiusPanel);
            strip.Size(-1, 78f);
            var row = Ui.Rect("Row", strip.transform).Fill();
            var layout = Ui.Row(row, 12f, new RectOffset(20, 16, 10, 10), TextAnchor.MiddleLeft);
            layout.childForceExpandWidth = false;
            var waiting = Friends.Waiting.Count + (Friends.LookingToPlay ? 1 : 0);
            var on = Friends.LookingToPlay;
            var dot = ColorUtility.ToHtmlStringRGB(waiting > 0 ? Theme.Warning : Theme.TextFaint);
            var who = Friends.Waiting.Take(3).Select(w => w.name).ToList();
            var line = on
                ? (Friends.Waiting.Count == 0 ? "You're on the waiting list: the next player who wants to play hears about it." : "You and " + Friends.Waiting.Count + " more are waiting: Quick match puts you together.")
                : waiting == 0 ? "Nobody's waiting. Join the list and the next player who wants to play is told."
                : string.Join(", ", who) + (Friends.Waiting.Count > 3 ? " and " + (Friends.Waiting.Count - 3) + " more" : "") + (waiting == 1 ? " is" : " are") + " looking to play.";
            var words = Ui.Rect("Words", row);
            Ui.Column(words, 2f);
            words.Size(-1, 56f, 1f);
            var title = Ui.Text(words, "Title", "<color=#" + dot + ">●</color>  LOOKING TO PLAY · " + waiting, 15f, Theme.Text, Theme.SemiBold);
            title.characterSpacing = 2f;
            title.Size(-1, 24f);
            var text = Ui.Text(words, "Text", line, 15f, Theme.TextDim);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.Size(-1, 24f);
            var join = Ui.Button(row, "Wait", on ? "Leave the list" : "Join the waiting list", async () => {
                await Friends.SetLookingToPlay(!Friends.LookingToPlay);
                dirty = true;
            }, !on, Theme.Radius, 15f);
            if (on) join.targetGraphic.color = Theme.Hover;
            join.Size(on ? 150f : 190f, 40f);
            Ui.Tip(join, "Waiting list", null, "While you're on it, players who want to play (and your friends) get a card saying so, and you hear when someone else joins it.");
            var tell = Ui.Button(row, "Tell friends", "Tell my friends", () => FriendAction("play", null, null, "Your friends online were told"), false, Theme.Radius, 15f);
            tell.targetGraphic.color = Theme.Hover;
            tell.Size(150f, 40f);
            tell.interactable = !Accounts.IsGuest && !friendsBusy;
            Ui.Tip(tell, "Tell my friends", null, Accounts.IsGuest ? "Friends need an account." : "Your friends who are online get a card saying you want to play (once in 5 minutes).");
            var bell = Ui.Rect("Tell me", row);
            bell.Size(150f, 40f);
            var sw = ToolOptions.Switch(bell, "Tell me", Friends.TellMe, v => Friends.TellMe = v);
            Ui.Tip(sw, "Tell me when someone waits", null, "A card when a player joins the waiting list, even when you aren't on it.");
        }

        // ------------------------------------------------------------------ a player's profile

        private void PlayerPage() {
            var p = shownProfile;
            var back = Row(40f);
            var backButton = IconTextButton(back, "arrow-left", profileBack == Page.Lobby ? "Back to the room" : profileBack == Page.Leaderboard ? "Back to the leaderboard" : profileBack == Page.Servers ? "Back to Play online" : "Back to friends", () => Show(profileBack));
            backButton.targetGraphic.color = Theme.Hover;
            Ui.Rect("Fill", back).Size(-1, 40f, 1f);
            if (p == null) {
                Heading(profileLoading ? "Loading profile…" : "Couldn't load this profile", profileLoading ? null : "Check your connection and try again.");
                return;
            }
            var me = shownPlayer == OnlineServices.PlayerId;
            var card = Ui.Image(content, "Who", Theme.PanelRaised, Theme.RadiusPanel);
            Edge(card);
            card.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            card.Size(-1, 170f);
            var bannerBox = Ui.Rect("Banner", card.transform).Fill();
            BannerView.Make(bannerBox).Show(Cosmetics.Find(p.banner));
            var fade = Ui.Image(card.transform, "Fade", new Color(0f, 0f, 0f, 0.55f));
            fade.sprite = Theme.FadeUp;
            fade.raycastTarget = false;
            fade.gameObject.AddComponent<ThemeKeep>();
            fade.rectTransform.Fill();
            var pictureBox = Ui.Rect("Picture", card.transform).Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(100f, 100f));
            AvatarView.Make(pictureBox, 100f).Show(Cosmetics.Find(p.avatar), p.name);
            var nameLine = Ui.Rect("Name line", card.transform).Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(142f, 62f), new Vector2(700f, 38f));
            Ui.Row(nameLine, 8f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            var name = Ui.Text(nameLine, "Name", p.name, 30f, Color.white, Theme.Bold);
            name.gameObject.AddComponent<ThemeKeep>();
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.Size(name.preferredWidth + 2f, 38f);
            Badges.Beside(name, string.Join(",", p.badges));
            var status = (p.online ? "<color=#" + ColorUtility.ToHtmlStringRGB(Theme.Success) + ">●</color>  Online" : "Offline")
                         + "  ·  " + (p.account ? "Account" : "Guest") + (p.friends > 0 ? "  ·  " + p.friends + (p.friends == 1 ? " friend" : " friends") : "");
            var statusLine = Ui.Text(card.transform, "Status", status, 15f, new Color(1f, 1f, 1f, 0.85f));
            statusLine.gameObject.AddComponent<ThemeKeep>();
            statusLine.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(142f, 34f), new Vector2(600f, 22f));

            // What you can do.
            var actions = Ui.Rect("Actions", card.transform).Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 24f), new Vector2(520f, 40f));
            actions.pivot = new Vector2(1f, 0f);
            var aRow = Ui.Row(actions, 8f, null, TextAnchor.MiddleRight);
            aRow.childForceExpandWidth = false;
            if (!me) {
                void Act(string label, bool main, Action click) {
                    var b = Ui.Button(actions, label, label, click, main, Theme.Radius, 15f);
                    if (!main) {
                        b.targetGraphic.color = new Color(0f, 0f, 0f, 0.45f);
                        b.targetGraphic.gameObject.AddComponent<ThemeKeep>();
                        b.GetComponentInChildren<TextMeshProUGUI>().color = Color.white;
                    }
                    b.Size(Mathf.Max(100f, label.Length * 9f + 34f), 38f);
                    b.interactable = !friendsBusy;
                }
                var session = MatchSessions.Current;
                switch (p.relation) {
                    case "friend":
                        if (session != null && p.online) Act("Invite to my room", true, () => FriendAction("invite", p.id, new Dictionary<string, object> { { "code", session.Code ?? "" }, { "roomname", session.Name ?? "" } }, "Invited " + p.name));
                        var room = Friends.List.FirstOrDefault(f => f.id == p.id)?.room ?? "";
                        if (session == null && room.Length > 0) Act("Join their room", true, () => OnlineWindow.JoinRoom(room));
                        Act("Remove friend", false, () => Confirm("Remove " + p.name + "?", "You won't be friends any more (they aren't told).", "Remove", () => FriendAction("remove", p.id)));
                        break;
                    case "incoming":
                        Act("Accept friend request", true, () => FriendAction("accept", p.id, null, "You and " + p.name + " are friends"));
                        Act("Decline", false, () => FriendAction("decline", p.id));
                        break;
                    case "outgoing":
                        Act("Cancel request", false, () => FriendAction("cancel", p.id));
                        break;
                    case "blocked":
                        Act("Unblock", false, () => FriendAction("unblock", p.id));
                        break;
                    default:
                        if (!Accounts.IsGuest && p.account) Act("Add friend", true, () => FriendAction("request", p.id, null, "Friend request sent to " + p.name));
                        break;
                }
                if (p.relation != "blocked") Act("Block", false, () => Confirm("Block " + p.name + "?", "Their requests and invites won't reach you. You can unblock them later.", "Block", () => FriendAction("block", p.id)));
            }

            Ui.Rect("Space", content).Size(-1, 14f);
            var title = Ui.Text(content, "Stats title", "MATCH STATS", 14f, Theme.TextFaint, Theme.Medium);
            title.characterSpacing = 4f;
            title.Size(-1, 26f);
            if (p.stats == null) {
                FriendNote(content, p.hidden ? p.name + " keeps their match stats private." : "No stats yet.");
                return;
            }
            var s = p.stats;
            var played = s.wins + s.losses + s.ties;
            var rate = played > 0 ? Mathf.RoundToInt(100f * (s.wins + 0.5f * s.ties) / played) + "%" : "–";
            var grid = Row(76f);
            foreach (var (label, value) in new[] { ("Matches", s.matches.ToString("N0")), ("Won", s.wins.ToString("N0")), ("Lost", s.losses.ToString("N0")), ("Tied", s.ties.ToString("N0")), ("Win rate", rate) })
                StatTile(grid, label, value);
            var grid2 = Row(76f);
            var perMatch = s.matches > 0 ? (s.points / (float)s.matches).ToString("0.#") : "–";
            foreach (var (label, value) in new[] { ("Points", s.points.ToString("N0")), ("Points a match", perMatch), ("Skills runs", s.skillsRuns.ToString("N0")), ("Skills best", s.skillsBest.ToString("N0")), ("Programming best", s.programmingBest.ToString("N0")) })
                StatTile(grid2, label, value);
            if (me) FriendNote(content, Friends.HideStats ? "Your stats are hidden from others (Profile page)." : "This is how others see your profile.");
        }

        private static void StatTile(RectTransform row, string label, string value) {
            var tile = OnlineWindow.GlassPanel(row, label, OnlineWindow.GlassDeep, 10f);
            tile.Size(-1, 72f, 1f);
            var column = Ui.Rect("Column", tile.transform).Fill(14, 8, 14, 8);
            Ui.Column(column, 0f);
            Ui.Text(column, "Label", label, Theme.FontSmall, Theme.TextDim).Size(-1, 22f);
            var v = Ui.Text(column, "Value", value, 26f, Theme.Text, Theme.SemiBold);
            v.Size(-1, 34f);
        }
    }
}
