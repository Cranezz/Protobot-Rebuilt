using System;
using System.Linq;
using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Online {
    // V2 (build 219, issue #62: Gears are hard to earn when nobody is online): the Shop's Earn Gears page: today's solo
    // goals with what each pays, the multiplayer quests (build 220), then everything else that pays, with how much of its day is used. The goals and the
    // numbers come from the server (`Cosmetics.Solo`, null with scripts that don't know them: the page then lists only
    // what pays anyway). Nothing here counts down, reminds or is lost by missing a day.
    public partial class OnlineScreen {
        private static readonly Color GearGold = new(1f, 0.78f, 0.25f);   // (as GearsPill's icon)

        private void EarnScreen() {
            // the day's numbers move while the app is open: asked again after a minute (LoadLocker rebuilds the page)
            if (!lockerLoading && Cosmetics.Loaded && Time.realtimeSinceStartup - Cosmetics.RefreshedAt > 60f) LoadLocker();
            PageHead("Earn Gears", "You don't need anyone online: skills runs, building and driving all pay.", GearsPill);
            if (lockerProblem != null) Ui.Text(content, "Problem", lockerProblem, 15f, Theme.Danger).Size(-1, 22f);
            Ui.Rect("Space", content).Size(-1, 8f);
            // (above the list, so they're in view however long it is)
            if (MatchSessions.Current == null && !Game.SkillsGame.Active) {
                var buttons = Ui.Rect("Buttons", content);
                Ui.Row(buttons, 10f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
                buttons.Size(-1, 46f);
                buttons.GetComponent<LayoutElement>().flexibleHeight = 0f;
                IconTextButton(buttons, "play", "Play a skills run", () => {
                    Close();
                    Game.GameUi.OpenPlay();
                }, true);
                IconTextButton(buttons, "users", "Play online", () => Show(Page.Servers));   // V2 (build 220)
                Ui.Rect("Space", content).Size(-1, 8f);
            }
            var list = ListIn(ListFrame());
            Ui.Column(list, 14f, new RectOffset(0, 10, 0, 16));

            var guest = Accounts.IsGuest;
            var solo = guest ? null : Cosmetics.Solo;
            if (guest) AccountCard(list);
            if (solo != null && solo.goals.Count > 0) {
                var over = DateTime.UtcNow.Date.AddDays(1).ToLocalTime().ToString("t");
                EarnHead(list, "TODAY'S GOALS", "New every day at " + over);
                var card = EarnCard(list, solo.goals.Count);
                for (var i = 0; i < solo.goals.Count; i++) {
                    var goal = solo.goals[i];
                    EarnRow(card, goal.done ? "circle-check" : "circle", Cosmetics.GoalName(goal.id), Cosmetics.GoalAbout(goal.id),
                        goal.done ? "Done" : null, "+" + goal.gears, goal.done, i < solo.goals.Count - 1);
                }
            }
            EarnHead(list, "ON YOUR OWN", "Every day");
            var own = EarnCard(list, 2);
            EarnRow(own, "gamepad-2", "Skills runs", "Your first " + (solo?.runsMost ?? 10) + " runs of the day, driven or programmed.",
                solo != null ? solo.runs + " of " + solo.runsMost : null, "+" + (solo?.runGears ?? 15) + " each", false, true);
            EarnRow(own, "clock", "Time in Protobot", "For every 5 minutes of building or driving, up to 120 a day.",
                solo != null && solo.playedMost > 0 ? solo.played + " of " + solo.playedMost : null, "+10", false, false);
            // V2 (build 220): with today's quests, when the server has them (the first is the day's first-match bonus)
            var quests = guest ? null : Cosmetics.Together?.quests;
            EarnHead(list, quests != null ? "TODAY'S MULTIPLAYER QUESTS" : "WITH OTHERS", "When someone is online");
            var others = EarnCard(list, 1 + (quests?.Count ?? 0));
            if (quests != null) foreach (var q in quests)
                EarnRow(others, q.done ? "circle-check" : "circle", Cosmetics.QuestName(q.id), Cosmetics.QuestAbout(q.id),
                    q.done ? "Done" : q.need > 1 ? q.have + " of " + q.need : null, "+" + q.gears, q.done, true);
            EarnRow(others, "users", "Online matches", quests != null ? "25 more for a win." : "25 more for a win, and 50 more for your first match of the day.",
                null, "+25 each", false, false);

            var note = Ui.Text(list, "Note", "Skills runs pay in " + SeasonName + ", with a robot inside the 18-inch starting size. "
                + "Goals, quests, runs and matches together pay up to " + (solo?.cap ?? 500) + " a day. Gears can't be bought, traded or cashed out.",
                14f, Theme.TextFaint);
            note.textWrappingMode = TextWrappingModes.Normal;
            note.Size(-1, 44f);
        }

        private static string SeasonName => Game.GameDefinition.Current != null ? Game.GameDefinition.Current.Name : "V5RC Override";

        // The Shop's first page points at it, under the featured case.
        private void EarnStrip(RectTransform list) {
            var solo = Accounts.IsGuest ? null : Cosmetics.Solo;
            var strip = Ui.Image(list, "Earn", Theme.PanelRaised, Theme.RadiusPanel);
            Edge(strip);
            strip.Size(-1, 68f);
            var done = solo?.goals.Count(g => g.done) ?? 0;
            EarnWords(strip.rectTransform, "trophy", GearGold, "Earn Gears on your own",
                "Skills runs and time in Protobot pay" + (solo == null ? "." : ", and so do daily goals: " + done + " of " + solo.goals.Count + " done today."), 200f);
            var see = Ui.Button(strip.transform, "See", "See how", () => { shopSection = ShopSection.Earn; Rebuild(); }, false, Theme.Radius, 16f);
            see.targetGraphic.color = Theme.Hover;
            ((RectTransform)see.transform).Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(120f, 42f));
        }

        // V2 (build 220): one quiet line on the Play online page: how many of today's quests are done; click: the Earn Gears
        // page. Nothing for guests (they earn no Gears) or while the server hasn't said.
        private void QuestStrip() {
            if (Accounts.IsGuest) return;
            if (!Cosmetics.Loaded && !lockerLoading && lockerProblem == null) LoadLocker();
            var quests = Cosmetics.Together?.quests;
            if (quests == null) return;
            var done = quests.Count(q => q.done);
            var all = done == quests.Count;
            Ui.Rect("Space", content).Size(-1, 10f);
            var strip = Ui.Button(content, "Quests", "", () => { SetLockerTab(true); shopSection = ShopSection.Earn; Show(Page.Locker); }, false, Theme.RadiusPanel, 15f);
            strip.targetGraphic.color = Theme.PanelRaised;
            Edge(strip.targetGraphic);
            strip.Size(-1, 44f);
            strip.GetComponent<LayoutElement>().flexibleHeight = 0f;
            var icon = Ui.Image(strip.transform, "Icon", all ? Theme.Success : GearGold);
            icon.sprite = Theme.Icon(all ? "circle-check" : "trophy");
            icon.raycastTarget = false;
            icon.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(20f, 20f));
            Ui.Text(strip.transform, "Words", "Today's quests: " + (all ? "done" : done + " of " + quests.Count + " done"), 15f, Theme.Text, Theme.SemiBold)
                .rectTransform.Fill(52f, 0f, 260f, 0f);
            Ui.Text(strip.transform, "See", "See what pays", 14.5f, Theme.TextDim, null, TextAlignmentOptions.MidlineRight).rectTransform.Fill(260f, 0f, 20f, 0f);
        }

        // A guest earns none: said once, plainly, on top.
        private void AccountCard(RectTransform list) {
            var card = Ui.Image(list, "Account", Theme.PanelRaised, Theme.RadiusPanel);
            Edge(card);
            card.Size(-1, 68f);
            EarnWords(card.rectTransform, "user", Theme.TextDim, "Gears need a free account",
                "It's made from this guest, so everything you've done stays yours.", 220f);
            var make = Ui.Button(card.transform, "Make", "Make an account", () => Show(Page.Account), true, Theme.Radius, 16f);
            ((RectTransform)make.transform).Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(180f, 42f));
        }

        private static void EarnHead(RectTransform list, string title, string about) {
            var head = Ui.Rect(title, list);
            head.Size(-1, 26f);
            var t = Ui.Text(head, "Title", title, 13.5f, Theme.TextFaint, Theme.SemiBold);
            t.characterSpacing = 4f;
            t.rectTransform.Fill();
            Ui.Text(head, "About", about, 14f, Theme.TextFaint, null, TextAlignmentOptions.MidlineRight).rectTransform.Fill();
        }

        private static RectTransform EarnCard(RectTransform list, int rows) {
            var card = Ui.Image(list, "Card", Theme.PanelRaised, Theme.RadiusPanel);
            Edge(card);
            Ui.Column(card.rectTransform, 0f);
            card.Size(-1, rows * 68f);
            return card.rectTransform;
        }

        // A row: what to do and a line about it, how far it is, what it pays.
        private static void EarnRow(RectTransform card, string icon, string title, string about, string progress, string pays, bool done, bool divider) {
            var row = Ui.Rect(title, card);
            row.Size(-1, 68f);
            EarnWords(row, icon, done ? Theme.Success : Theme.TextDim, title, about, 286f);
            if (progress != null) {
                var p = Ui.Text(row, "Progress", progress, 15f, done ? Theme.Success : Theme.TextDim, Theme.SemiBold, TextAlignmentOptions.MidlineRight);
                p.textWrappingMode = TextWrappingModes.NoWrap;
                p.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-156f, 0f), new Vector2(120f, 30f));
            }
            var pill = Ui.Image(row, "Pays", Theme.Hover, 15f);
            pill.raycastTarget = false;
            pill.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(128f, 32f));
            var cog = Ui.Image(pill.transform, "Icon", new Color(GearGold.r, GearGold.g, GearGold.b, done ? 0.45f : 1f));
            cog.sprite = Theme.Icon("cog");
            cog.raycastTarget = false;
            cog.gameObject.AddComponent<ThemeKeep>();
            cog.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(17f, 17f));
            var amount = Ui.Text(pill.transform, "Amount", pays, 15.5f, done ? Theme.TextFaint : Theme.Text, Theme.Bold);
            amount.textWrappingMode = TextWrappingModes.NoWrap;
            amount.rectTransform.Fill(34f, 0f, 8f, 0f);
            if (!divider) return;
            var line = Ui.Image(row, "Divider", Theme.Divider);
            line.raycastTarget = false;
            line.rectTransform.anchorMin = Vector2.zero;
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.offsetMin = Vector2.zero;
            line.rectTransform.offsetMax = new Vector2(0f, 1f);
        }

        // An icon, a title and a line under it, down the left of a 68 high row; `right` is kept free.
        private static void EarnWords(RectTransform row, string icon, Color tint, string title, string about, float right) {
            var glyph = Ui.Image(row, "Icon", tint);
            glyph.sprite = Theme.Icon(icon);
            glyph.raycastTarget = false;
            glyph.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(24f, 24f));
            var words = Ui.Rect("Words", row).Fill(62f, 0f, right, 0f);
            Ui.Column(words, 0f).childAlignment = TextAnchor.MiddleLeft;
            var name = Ui.Text(words, "Name", title, 16.5f, Theme.Text, Theme.SemiBold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.Size(-1, 24f);
            var line = Ui.Text(words, "Line", about, 14f, Theme.TextDim);
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.overflowMode = TextOverflowModes.Ellipsis;
            line.Fit(0.75f);
            line.Size(-1, 20f);
        }
    }
}
