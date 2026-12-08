using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Protobot.Online {
    // V2 (build 146): the case shop, over the whole page: the Gears chip and a pill tab bar on top, a "Featured today"
    // banner (one case a day, big crate on turning light, its best items, a big Open button, a light sweep now and then),
    // then the tiered cases and the themed cases as tall cards (the case's color fading down, turning rays and a glow
    // behind a floating crate, a badge, what it can give, the odds, the price). Cards lift and brighten under the mouse.
    public partial class OnlineScreen {
        private static readonly Color ShopGold = new(1f, 0.82f, 0.38f);

        private void GearsChip(RectTransform parent) {
            var chip = Ui.Image(parent, "Gears", new Color(0.12f, 0.09f, 0.02f, 0.85f), 28f).rectTransform;
            chip.Size(250f, 56f);
            chip.GetComponent<LayoutElement>().flexibleWidth = 0f;
            var edge = chip.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(1f, 0.75f, 0.25f, 0.55f);
            edge.effectDistance = new Vector2(1.5f, -1.5f);
            var icon = At(chip, "Icon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(52f, 52f));
            Picture(icon, GearIcon());
            var amount = Ui.Text(chip, "Amount", Cosmetics.Gears.ToString("N0"), 28f, ShopGold, Theme.Bold, TextAlignmentOptions.MidlineLeft);
            Stretch(amount.rectTransform, 66f, 10f);
            var word = Ui.Text(chip, "Word", "GEARS", 14f, new Color(1f, 0.82f, 0.38f, 0.6f), Theme.Bold, TextAlignmentOptions.MidlineRight);
            word.characterSpacing = 6f;
            Stretch(word.rectTransform, 60f, 20f);
            // V2 (build 159): as wide as the amount needs ("1,000,035" ran into GEARS).
            chip.Size(Mathf.Max(250f, 66f + amount.GetPreferredValues(amount.text).x + 20f + word.GetPreferredValues("GEARS").x + 26f), 56f);
            Ui.Tip(chip, "Gears", null, "Earned by playing: 10 for every 5 minutes in Protobot (up to 120 a day), 25 a match, 25 more for a win, 50 for your first match of the day, 15 a skills run. They can't be bought.");
        }

        private void TabBar(RectTransform parent) {
            var bar = Ui.Image(parent, "Tabs", new Color(0f, 0f, 0f, 0.35f), 26f).rectTransform;
            Ui.Row(bar, 6f, new RectOffset(6, 6, 6, 6)).childForceExpandHeight = true;
            bar.Size(-1, 56f);
            var barElement = bar.GetComponent<LayoutElement>();
            barElement.minHeight = 56f;
            barElement.flexibleHeight = 0f;
            foreach (LockerTab tab in System.Enum.GetValues(typeof(LockerTab))) {
                var on = lockerTab == tab;
                string label;
                if (tab == LockerTab.Cases) label = "Shop";
                else {
                    var kind = (Cosmetics.Kind)((int)tab - 1);
                    var all = Cosmetics.Of(kind).ToList();
                    label = Cosmetics.KindNames(kind) + "  <alpha=#80><size=13>" + all.Count(i => Cosmetics.Owned.Contains(i.id)) + "/" + all.Count;
                }
                var b = Ui.Button(bar, tab.ToString(), "", () => { lockerTab = tab; Rebuild(); }, false, 20f);
                b.targetGraphic.color = on ? new Color(0.16f, 0.52f, 0.96f, 0.95f) : new Color(1f, 1f, 1f, 0.04f);
                b.Size(-1, 44f, tab == LockerTab.Cases ? 1.2f : 1f);
                var text = Ui.Text(b.transform, "Label", label, 17f, on ? Color.white : new Color(1f, 1f, 1f, 0.75f), on ? Theme.Bold : Theme.Medium, TextAlignmentOptions.Center);
                text.rectTransform.Fill();
                text.richText = true;
            }
        }

        private void ShopPage(RectTransform parent) {
            var list = ListIn(parent);
            list.parent.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var motion = list.gameObject.AddComponent<ShopMotion>();
            var featured = Cosmetics.Cases[System.DateTime.UtcNow.DayOfYear % Cosmetics.Cases.Length];
            Hero(list, featured, motion);
            Heading(list, "TIERED CASES", "Anything in the Locker. The dearer the case, the rarer the item.");
            CardRow(list, Cosmetics.Cases.Where(c => !string.IsNullOrEmpty(c.tier) && !c.IsCrate), motion);
            Heading(list, "CRATES", "Several items in one, turned over card by card.");   // V2 (build 148)
            CardRow(list, Cosmetics.Cases.Where(c => c.IsCrate), motion);
            Heading(list, "THEMED CASES", "One kind each. Skins and colors come several at a time.");
            CardRow(list, Cosmetics.Cases.Where(c => string.IsNullOrEmpty(c.tier)), motion);
            var note = Ui.Text(list, "Note", "Gears come only from playing and can't be bought, traded or cashed out. The odds are on every case. A duplicate gives Gears back: 15 common, 30 rare, 60 epic, 120 legendary, 250 mythic.",
                14f, RoomFaint, null, TextAlignmentOptions.Center);
            note.textWrappingMode = TextWrappingModes.Normal;
            note.Size(-1, 50f);
            if (Accounts.IsGuest) GuestBanner(list);
        }

        // V2 (build 170): only accounts earn Gears and open cases: a guest sees the shop greyed out under a banner.
        private void GuestBanner(RectTransform list) {
            var dim = list.gameObject.AddComponent<CanvasGroup>();
            dim.alpha = 0.3f;
            dim.interactable = false;
            var frame = (RectTransform)list.parent;
            var banner = Ui.Image(frame, "Guest Banner", new Color(0.07f, 0.08f, 0.1f, 0.96f), 16f, true);
            banner.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(760f, 206f));
            var edge = banner.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(1f, 1f, 1f, 0.16f);
            edge.effectDistance = new Vector2(1f, -1f);
            Ui.Column(banner.rectTransform, 12f, new RectOffset(34, 34, 26, 26)).childAlignment = TextAnchor.UpperCenter;
            var title = Ui.Text(banner.rectTransform, "Title", "Make a free account to use the Shop", 26f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
            title.Size(-1, 34f);
            var body = Ui.Text(banner.rectTransform, "Body", "Only accounts earn Gears and open cases. Everything you've done as a guest stays yours: the account is made from this guest.",
                16f, new Color(1f, 1f, 1f, 0.75f), null, TextAlignmentOptions.Center);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.Size(-1, 48f);
            var row = Ui.Rect("Buttons", banner.rectTransform);
            row.Size(-1, 56f);
            Ui.Row(row, 0f, null, TextAnchor.MiddleCenter).childForceExpandWidth = false;
            var make = Chunky.Make(row, "Make an account", "Make an account", () => Show(Page.Account), Theme.Accent, 20f, 52f);
            ((RectTransform)make.transform).Size(300f, 52f);
        }

        private void Heading(RectTransform parent, string title, string about) {
            var head = Ui.Rect(title, parent);
            head.Size(-1, 54f);
            var t = Ui.Text(head, "Title", title, 22f, Color.white, Theme.Bold);
            t.characterSpacing = 6f;
            At(t.rectTransform, null, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(6f, -4f), new Vector2(260f, 0f));
            var a = Ui.Text(head, "About", about, 15f, RoomFaint);
            At(a.rectTransform, null, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(260f, -4f), new Vector2(-260f, 0f));
            var line = Ui.Image(head, "Line", new Color(1f, 1f, 1f, 0.08f));
            At(line.rectTransform, null, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(-12f, 2f));
        }

        // ------------------------------------------------------------------ the featured case

        private void Hero(RectTransform parent, Cosmetics.Case box, ShopMotion motion) {
            var art = box.art;
            var hero = Ui.Image(parent, "Featured", new Color(0.04f, 0.045f, 0.07f, 0.96f), 22f, true).rectTransform;
            hero.Size(-1, 360f);
            hero.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var wash = Picture(At(hero, "Wash", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), CaseFx.Horizontal);
            wash.color = new Color(art.r * 0.8f, art.g * 0.8f, art.b * 0.8f, 0.55f);
            var rays = Picture(At(hero, "Rays", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(230f, 0f), new Vector2(900f, 900f)), CaseFx.Rays);
            rays.color = new Color(art.r, art.g, art.b, 0.35f);
            motion.Spin(rays.rectTransform, 9f);
            var glow = Picture(At(hero, "Glow", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(230f, 0f), new Vector2(520f, 520f)), CaseFx.Glow);
            glow.color = new Color(art.r, art.g, art.b, 0.75f);
            var crate = Picture(At(hero, "Crate", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(230f, 4f), new Vector2(330f, 330f)), CaseArt.Picture(box));
            motion.Bob(crate.rectTransform, 7f, 0f);

            var pill = Ui.Image(hero, "Tag", new Color(1f, 0.82f, 0.25f), 14f).rectTransform;
            At(pill, null, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(440f, -34f), new Vector2(190f, 30f));
            var tag = Ui.Text(pill, "Label", "FEATURED TODAY", 14f, new Color(0.15f, 0.1f, 0f), Theme.Bold, TextAlignmentOptions.Center);
            tag.characterSpacing = 4f;
            tag.rectTransform.Fill();
            var name = Ui.Text(hero, "Name", box.name.ToUpperInvariant(), 64f, Color.white, Theme.Bold);
            name.characterSpacing = 4f;
            At(name.rectTransform, null, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(440f, -70f), new Vector2(-480f, 76f));
            var about = Ui.Text(hero, "About", box.about + "  ·  " + Cosmetics.In(box).Count() + " items", 20f, new Color(1f, 1f, 1f, 0.75f));
            At(about.rectTransform, null, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(442f, -146f), new Vector2(-480f, 30f));

            // its best items, rarest first
            var best = Cosmetics.In(box).OrderByDescending(i => i.rarity).ThenBy(i => i.name).Take(6).ToList();
            var caps = Ui.Text(hero, "Best", "TOP PULLS", 13f, new Color(1f, 1f, 1f, 0.5f), Theme.Bold);
            caps.characterSpacing = 6f;
            At(caps.rectTransform, null, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(442f, -186f), new Vector2(300f, 20f));
            for (var i = 0; i < best.Count; i++) MiniItem(hero, best[i], new Vector2(442f + i * 90f, -210f), 78f, motion, i * 0.7f);

            OddsBar(hero, box, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(442f, 34f), new Vector2(-800f, 26f));
            var open = OpenButton(hero, box, 26f);
            At(open, null, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 26f), new Vector2(300f, 76f));

            var shine = Picture(At(hero, "Shine", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 120f)), CaseFx.Shine);
            shine.color = new Color(1f, 1f, 1f, 0.08f);
            shine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            motion.Sweep(shine.rectTransform, hero, 6f);
        }

        // ------------------------------------------------------------------ case cards

        private void CardRow(RectTransform parent, IEnumerable<Cosmetics.Case> cases, ShopMotion motion) {
            var row = Ui.Rect("Cards", parent);
            var layout = Ui.Row(row, 16f, new RectOffset(2, 2, 6, 10));
            layout.childForceExpandWidth = true;
            layout.childControlWidth = true;
            row.Size(-1, 480f);
            var k = 0f;
            foreach (var box in cases) Card(row, box, motion, k += 0.9f);
        }

        private void Card(RectTransform parent, Cosmetics.Case box, ShopMotion motion, float phase) {
            var art = box.art;
            var card = Ui.Image(parent, box.name, new Color(0.045f, 0.05f, 0.075f, 0.95f), 20f, true);
            card.rectTransform.Size(-1, 464f, 1f);
            card.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var rect = card.rectTransform;
            var wash = Picture(At(rect, "Wash", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), CaseFx.Vertical);
            wash.color = new Color(art.r * 0.85f, art.g * 0.85f, art.b * 0.85f, 0.6f);
            var rays = Picture(At(rect, "Rays", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(560f, 560f)), CaseFx.Rays);
            rays.color = new Color(art.r, art.g, art.b, 0.22f);
            motion.Spin(rays.rectTransform, 6f + phase);
            var glow = Picture(At(rect, "Glow", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(320f, 320f)), CaseFx.Glow);
            glow.color = new Color(art.r, art.g, art.b, 0.55f);
            var crate = Picture(At(rect, "Crate", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(230f, 230f)), CaseArt.Picture(box));
            motion.Bob(crate.rectTransform, 5f, phase);

            // badge and item count
            var badge = Ui.Image(rect, "Badge", new Color(0f, 0f, 0f, 0.45f), 12f).rectTransform;
            At(badge, null, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -14f), new Vector2(110f, 26f));
            var tierWord = box.IsCrate ? box.Slots + " ITEMS" : string.IsNullOrEmpty(box.tier) ? "THEMED" : "TIER " + (System.Array.IndexOf(Cosmetics.Cases, box) + 1);
            var bt = Ui.Text(badge, "Label", tierWord, 12f, new Color(art.r * 0.5f + 0.5f, art.g * 0.5f + 0.5f, art.b * 0.5f + 0.5f), Theme.Bold, TextAlignmentOptions.Center);
            bt.characterSpacing = 4f;
            bt.rectTransform.Fill();
            var count = Ui.Text(rect, "Count", Cosmetics.In(box).Count() + " items", 13f, new Color(1f, 1f, 1f, 0.55f), Theme.Medium, TextAlignmentOptions.MidlineRight);
            At(count.rectTransform, null, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -14f), new Vector2(120f, 26f));

            var name = Ui.Text(rect, "Name", box.name.ToUpperInvariant(), 25f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
            name.characterSpacing = 3f;
            At(name.rectTransform, null, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 196f), new Vector2(-20f, 34f));
            var about = Ui.Text(rect, "About", box.about, 14f, new Color(1f, 1f, 1f, 0.6f), null, TextAlignmentOptions.Center);
            At(about.rectTransform, null, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 174f), new Vector2(-20f, 22f));

            // what it can give: its rarest items
            var best = Cosmetics.In(box).OrderByDescending(i => i.rarity).ThenBy(i => i.name).Take(4).ToList();
            var strip = Ui.Rect("Contains", rect);
            At(strip, null, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(best.Count * 58f, 54f));
            for (var i = 0; i < best.Count; i++) MiniItem(strip, best[i], new Vector2(i * 58f, 0f), 52f, null, 0f, true);

            OddsBar(rect, box, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(18f, 74f), new Vector2(-36f, 22f));
            var open = OpenButton(rect, box, 20f);
            At(open, null, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(-32f, 56f));

            var hover = card.gameObject.AddComponent<ShopCard>();
            hover.glow = glow;
            hover.rays = rays;
        }

        // A small item tile: its picture on a rarity-colored frame with a glow (shows its name on hover).
        private void MiniItem(RectTransform parent, Cosmetics.Item item, Vector2 topLeft, float size, ShopMotion motion, float phase, bool bottomAnchored = false) {
            var color = Cosmetics.RarityColor(item.rarity);
            var tile = Ui.Image(parent, item.id, new Color(color.r * 0.25f, color.g * 0.25f, color.b * 0.25f, 0.9f), 10f, true).rectTransform;
            if (bottomAnchored) At(tile, null, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), topLeft, new Vector2(size, size));
            else At(tile, null, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, new Vector2(size, size));
            var edge = tile.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(color.r, color.g, color.b, 0.9f);
            edge.effectDistance = new Vector2(1.5f, -1.5f);
            var glow = Picture(At(tile, "Glow", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), CaseFx.Glow);
            glow.color = new Color(color.r, color.g, color.b, 0.45f);
            var pic = Picture(At(tile, "Picture", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, -8f)), Icon(item));
            if (motion != null) motion.Bob(pic.rectTransform, 3f, phase);
            Ui.Tip(tile, item.name, null, item.rarity + " " + Cosmetics.KindName(item.kind).ToLowerInvariant());
        }

        private void OddsBar(RectTransform parent, Cosmetics.Case box, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size) {
            var items = Cosmetics.In(box).ToList();
            var odds = box.IsCrate ? box.slotOdds[box.slotOdds.Length - 1] : box.odds;   // a crate: its best slot's
            var holder = Ui.Rect("Odds", parent);
            At(holder, null, anchorMin, anchorMax, new Vector2(0f, 0f), position, size);
            var bar = Ui.Rect("Bar", holder);
            At(bar, null, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 6f));
            var row = Ui.Row(bar, 3f);
            row.childForceExpandWidth = false;
            row.childControlWidth = true;
            var labels = Ui.Rect("Labels", holder);
            At(labels, null, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(0f, -8f));
            var labelRow = Ui.Row(labels, 3f);
            labelRow.childForceExpandWidth = false;
            labelRow.childControlWidth = true;
            for (var r = 0; r < 5; r++) {
                if (odds[r] <= 0 || !items.Any(i => (int)i.rarity == r)) continue;
                var color = Cosmetics.RarityColor((Cosmetics.Rarity)r);
                Ui.Image(bar, "R" + r, color, 3f).Size(-1, 6f, odds[r]);
                var label = Ui.Text(labels, "R" + r, odds[r] + "%", 12f, color, Theme.Bold, TextAlignmentOptions.Center);
                label.Size(-1, 16f, odds[r]);
                label.overflowMode = TextOverflowModes.Overflow;
            }
        }

        private RectTransform OpenButton(RectTransform parent, Cosmetics.Case box, float fontSize) {
            var need = box.price - Cosmetics.Gears;
            var can = !opening && !revealing && need <= 0 && Cosmetics.Loaded;
            // V2 (build 149): a chunky green button on a darker lip (the holder is what callers place)
            var holder = Ui.Rect("Open", parent);
            var lipImage = Ui.Image(holder, "Lip", Chunky.Darker(OpenGreen), 12f);
            lipImage.rectTransform.Fill();
            var button = Ui.Button(holder, "Face", "", () => OpenCase(box), true, 14f);
            button.targetGraphic.color = OpenGreen;
            if (need > 0 || !can) button.onClick.RemoveAllListeners();
            var rect = (RectTransform)button.transform;
            rect.Fill(0f, 0f, 0f, Chunky.Lip);
            var short_ = need > 0;
            if (short_) {
                button.targetGraphic.color = new Color(0.1f, 0.11f, 0.15f, 0.95f);
                var edge = button.gameObject.AddComponent<Outline>();
                edge.effectColor = new Color(1f, 0.82f, 0.38f, 0.35f);
                edge.effectDistance = new Vector2(1.5f, -1.5f);
                lipImage.color = new Color(0.04f, 0.045f, 0.06f, 0.95f);
            }
            var iconSize = fontSize * 1.3f;
            var line = Ui.Rect("Line", rect);
            At(line, null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, short_ ? fontSize * 0.32f : 0f), new Vector2(400f, fontSize * 1.4f));
            var row = Ui.Row(line, 8f, null, TextAnchor.MiddleCenter);
            if (opening) Ui.Text(line, "Word", "Opening…", fontSize, Color.white, Theme.Bold).Size(-1, fontSize * 1.4f);
            else {
                if (!short_) Ui.Text(line, "Word", "OPEN", fontSize, Color.white, Theme.Bold).Size(-1, fontSize * 1.4f);
                var icon = Ui.Rect("Gear", line);
                icon.Size(iconSize, iconSize);
                Picture(icon, GearIcon());
                Ui.Text(line, "Price", box.price.ToString("N0"), fontSize, short_ ? ShopGold : Color.white, Theme.Bold).Size(-1, fontSize * 1.4f);
            }
            if (short_) {
                var sub = Ui.Text(rect, "Need", need.ToString("N0") + " more Gears to open", fontSize * 0.55f, new Color(1f, 1f, 1f, 0.5f), Theme.Medium, TextAlignmentOptions.Center);
                At(sub.rectTransform, null, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -fontSize * 0.62f), new Vector2(0f, fontSize));
            }
            return holder;
        }

        private static readonly Color OpenGreen = new(0.2f, 0.74f, 0.36f);

        private static Texture2D GearIcon() => Icon(Cosmetics.Find("hat.gear"));

        // ------------------------------------------------------------------ layout helpers

        private static RectTransform At(RectTransform rect, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size) {
            if (name != null) rect = Ui.Rect(name, rect);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var element = rect.GetComponent<LayoutElement>() ?? rect.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
            return rect;
        }

        private static void Stretch(RectTransform rect, float left, float right) {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, 0f);
            rect.offsetMax = new Vector2(-right, 0f);
            var element = rect.GetComponent<LayoutElement>() ?? rect.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
        }

        private static RawImage Picture(RectTransform rect, Texture texture) {
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }
    }

    /// <summary>V2 (build 146): the shop's slow motion: rays turning, crates and items bobbing, light sweeping.</summary>
    public class ShopMotion : MonoBehaviour {
        private readonly List<(RectTransform rect, float speed)> spins = new();
        private readonly List<(RectTransform rect, Vector2 home, float amount, float phase)> bobs = new();
        private readonly List<(RectTransform rect, RectTransform within, float period)> sweeps = new();

        public void Spin(RectTransform rect, float degreesPerSecond) => spins.Add((rect, degreesPerSecond));
        public void Bob(RectTransform rect, float amount, float phase) => bobs.Add((rect, rect.anchoredPosition, amount, phase));
        public void Sweep(RectTransform rect, RectTransform within, float period) => sweeps.Add((rect, within, period));

        private void Update() {
            var t = Time.unscaledTime;
            foreach (var (rect, speed) in spins) if (rect != null) rect.localRotation = Quaternion.Euler(0f, 0f, -t * speed);
            foreach (var (rect, home, amount, phase) in bobs) if (rect != null) rect.anchoredPosition = home + new Vector2(0f, Mathf.Sin(t * 1.7f + phase) * amount);
            foreach (var (rect, within, period) in sweeps) {
                if (rect == null || within == null) continue;
                var k = Mathf.Repeat(t, period) / period;   // a quick pass, then a rest
                var w = within.rect.width;
                rect.anchoredPosition = new Vector2(Mathf.Lerp(-300f, w + 300f, Mathf.Clamp01(k * 2.5f)), 0f);
            }
        }
    }

    /// <summary>V2 (build 146): a case card lifting and brightening under the mouse.</summary>
    public class ShopCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
        public Graphic glow, rays;
        private bool over;
        private float k;
        private float glowAlpha = -1f, raysAlpha;

        public void OnPointerEnter(PointerEventData e) {
            over = true;
            Audio.Sounds.Play(Audio.Sounds.Tick, 0.15f);
        }
        public void OnPointerExit(PointerEventData e) => over = false;

        private void Update() {
            if (glowAlpha < 0f && glow != null && rays != null) { glowAlpha = glow.color.a; raysAlpha = rays.color.a; }
            k = Mathf.MoveTowards(k, over ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            transform.localScale = Vector3.one * (1f + 0.03f * Mathf.SmoothStep(0f, 1f, k));
            if (glow != null) { var c = glow.color; c.a = glowAlpha * (1f + 0.6f * k); glow.color = c; }
            if (rays != null) { var c = rays.color; c.a = raysAlpha * (1f + 1.2f * k); rays.color = c; }
        }
    }
}
