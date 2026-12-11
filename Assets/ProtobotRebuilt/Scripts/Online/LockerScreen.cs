using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Online {
    // V2 (build 177): the Shop and the Inventory as the approved design has them (Design/mockups/Shop.png,
    // CaseDetail.png, Inventory.png, InventoryEmpty.png). Each takes over the Multiplayer screen's sidebar with its own
    // sections. The Inventory shows only what the player owns (the user's rule: no locked items); a case's window shows
    // what can come out of it, with its odds.
    public partial class OnlineScreen {
        private enum ShopSection { Featured, Themes, Profile, Robot, Skins, Crates }
        private enum InvSection { Themes, Profile, Skins, Charms, Effects }
        private ShopSection shopSection;
        private InvSection invSection;
        private bool shopMode = true;
        private string invSelected, invFilter = "All", invSearch = "";
        private RectTransform caseWindow;
        private TextMeshProUGUI menuTitle, menuSub;

        private static readonly string[] ShopNames = { "Featured", "Theme cases", "Profile cases", "Robot cases", "Skins and colors", "Crates" };
        private static readonly string[] ShopIcons = { "star", "palette", "user", "sparkles", "paintbrush", "package" };
        private static readonly string[] InvNames = { "Themes", "Profile", "Skins", "Charms", "Robot effects" };
        private static readonly string[] InvIcons = { "palette", "user", "paintbrush", "link", "sparkles" };

        private static IEnumerable<Cosmetics.Case> CasesOf(ShopSection section) => section switch {
            ShopSection.Themes => Cosmetics.Cases.Where(c => c.id == "theme"),
            ShopSection.Profile => Cosmetics.Cases.Where(c => c.id == "profile"),
            ShopSection.Robot => Cosmetics.Cases.Where(c => c.id == "charm" || c.id == "hat" || c.id == "neon" || c.id == "plate"),
            ShopSection.Skins => Cosmetics.Cases.Where(c => c.id == "finish" || c.id == "color"),
            ShopSection.Crates => Cosmetics.Cases.Where(c => !string.IsNullOrEmpty(c.tier)),
            _ => Cosmetics.Cases,
        };

        private static Cosmetics.Kind[] KindsOf(InvSection section) => section switch {
            InvSection.Themes => new[] { Cosmetics.Kind.Theme },
            InvSection.Profile => new[] { Cosmetics.Kind.Avatar, Cosmetics.Kind.Banner },
            InvSection.Skins => new[] { Cosmetics.Kind.Finish },
            InvSection.Charms => new[] { Cosmetics.Kind.Charm },
            _ => new[] { Cosmetics.Kind.Hat, Cosmetics.Kind.Aura, Cosmetics.Kind.Trail, Cosmetics.Kind.Glow, Cosmetics.Kind.Neon, Cosmetics.Kind.Plate },
        };

        private static List<Cosmetics.Item> OwnedIn(InvSection section) {
            var kinds = KindsOf(section);
            return Cosmetics.All.Where(i => kinds.Contains(i.kind) && Cosmetics.CountOf(i.id) > 0).OrderByDescending(i => i.rarity).ThenBy(i => i.name).ToList();
        }

        // ------------------------------------------------------------------ the sidebar

        private void SetMenuTitle(string title, string sub) {
            if (menuTitle != null) menuTitle.text = title;
            if (menuSub != null) menuSub.text = sub;
        }

        private void LockerNav() {
            if (shopMode) {
                SetMenuTitle("Shop", "Cases open with Gears");
                for (var i = 0; i < ShopNames.Length; i++) {
                    var s = (ShopSection)i;
                    NavRow(ShopNames[i], ShopIcons[i], shopSection == s, () => { shopSection = s; Rebuild(); }, -1);
                }
            }
            else {
                SetMenuTitle("Inventory", "Everything you own");
                for (var i = 0; i < InvNames.Length; i++) {
                    var s = (InvSection)i;
                    var count = OwnedIn(s).Count + (s == InvSection.Themes ? Theme.BuiltIn.Length : 0);
                    NavRow(InvNames[i], InvIcons[i], invSection == s, () => { invSection = s; invSelected = null; invFilter = "All"; invSearch = ""; Rebuild(); }, count);
                }
            }
            var line = Ui.Image(nav, "Line", Theme.Divider);
            line.Size(-1, 1f);
            Ui.Rect("Gap", nav).Size(-1, 8f);
            if (shopMode) NavRow("Inventory", "package", false, () => { shopMode = false; Rebuild(); }, -1);
            else NavRow("Shop", "shopping-bag", false, () => { shopMode = true; Rebuild(); }, -1);
            NavRow("Back", "arrow-left", false, () => Show(Page.Servers), -1);
        }

        // A sidebar row as NavButton draws it, with a count on the right.
        private void NavRow(string label, string icon, bool selected, System.Action click, int count) {
            NavButton(label, selected, click, icon);
            if (count < 0) return;
            var row = (RectTransform)nav.GetChild(nav.childCount - 1);
            var badge = Ui.Image(row, "Count", selected ? new Color(1f, 1f, 1f, 0.22f) : Theme.Hover, 9f);
            badge.raycastTarget = false;
            if (selected) badge.gameObject.AddComponent<ThemeKeep>();
            var text = Ui.Text(badge.transform, "Text", count.ToString(), 12.5f, selected ? Theme.OnAccent : Theme.TextDim, Theme.SemiBold, TextAlignmentOptions.Center);
            text.rectTransform.Fill();
            badge.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(Mathf.Max(24f, text.preferredWidth + 14f), 20f));
        }

        // A grid cell: every cell of a row the same width, whatever it holds.
        private static void Cell(RectTransform cell, float height) {
            var le = cell.gameObject.GetOrAdd<LayoutElement>();
            le.minWidth = 0f;
            le.preferredWidth = 0f;
            le.flexibleWidth = 1f;
            le.preferredHeight = le.minHeight = height;
        }

        // ------------------------------------------------------------------ the page

        private void LockerScreenPage() {
            if (!Cosmetics.Loaded && !lockerLoading && lockerProblem == null) LoadLocker();
            StopPreview();
            if (shopMode) ShopScreen();
            else InventoryScreen();
        }

        private void GearsPill(RectTransform parent) {
            var pill = Ui.Image(parent, "Gears", Theme.PanelRaised, 22f);
            Edge(pill);
            var rect = pill.rectTransform;
            var icon = Ui.Image(rect, "Icon", new Color(1f, 0.78f, 0.25f));
            icon.sprite = Theme.Icon("cog");
            icon.raycastTarget = false;
            icon.gameObject.AddComponent<ThemeKeep>();
            icon.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(20f, 20f));
            var amount = Ui.Text(rect, "Amount", Cosmetics.Gears.ToString("N0"), 19f, Theme.Text, Theme.Bold);
            amount.textWrappingMode = TextWrappingModes.NoWrap;
            var aw = amount.preferredWidth;
            amount.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46f, 0f), new Vector2(aw + 4f, 30f));
            var word = Ui.Text(rect, "Word", "Gears", 15f, Theme.TextFaint);
            word.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46f + aw + 8f, 0f), new Vector2(60f, 30f));
            pill.Size(46f + aw + 8f + 46f + 12f, 44f, 0f);
            Ui.Tip(pill, "Gears", null, "Earned by playing: 10 for every 5 minutes in Protobot (up to 120 a day), 25 a match, 25 more for a win, 50 for your first match of the day, 15 a skills run. They can't be bought.");
        }

        private void PageHead(string title, string sub, System.Action<RectTransform> right) {
            var head = Row(74f);
            head.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            var titles = Ui.Rect("Titles", head);
            Ui.Column(titles, 2f);
            titles.Size(-1, 74f, 1f);
            Ui.Text(titles, "Heading", title, 34f, Theme.Text, Theme.Bold).Size(-1, 48f);   // (a box shorter than the line hides it)
            var line = Ui.Text(titles, "Sub", sub, 16.5f, Theme.TextDim);
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.Size(-1, 22f);
            right?.Invoke(head);
        }

        // ------------------------------------------------------------------ the Shop

        private void ShopScreen() {
            PageHead(shopSection == ShopSection.Featured ? "Shop" : ShopNames[(int)shopSection],
                "Earn Gears by playing. Every case shows its odds.", GearsPill);
            if (lockerProblem != null) Ui.Text(content, "Problem", lockerProblem, 15f, Theme.Danger).Size(-1, 22f);
            Ui.Rect("Space", content).Size(-1, 8f);
            var list = ListIn(ListFrame());
            Ui.Column(list, 14f, new RectOffset(0, 10, 0, 16));
            if (shopSection == ShopSection.Featured) {
                Hero2(list, Cosmetics.Cases.First(c => c.id == "theme"));
                Group(list, "THEME AND PROFILE CASES", "New: themes, profile pictures and backgrounds", CasesOf(ShopSection.Themes).Concat(CasesOf(ShopSection.Profile)));
                Group(list, "ROBOT CASES", "Charms, hats, neon and name plates", CasesOf(ShopSection.Robot));
                Group(list, "SKINS AND COLORS", "Several at a time: each copy goes on one part", CasesOf(ShopSection.Skins));
                Group(list, "TIERED CASES AND CRATES", "Crates hold several items at once", CasesOf(ShopSection.Crates));
            }
            else Group(list, null, null, CasesOf(shopSection));
            var note = Ui.Text(list, "Note", "Gears come only from playing and can't be bought, traded or cashed out. A duplicate gives Gears back: 15 common, 30 rare, 60 epic, 120 legendary, 250 mythic.",
                14f, Theme.TextFaint, null, TextAlignmentOptions.Center);
            note.textWrappingMode = TextWrappingModes.Normal;
            note.Size(-1, 44f);
            if (Accounts.IsGuest) GuestBanner(list);
        }

        // A frame that fills the rest of the page (the list scrolls inside it).
        private RectTransform ListFrame() {
            var frame = Ui.Rect("Frame", content);
            frame.Size(-1, 200f);
            frame.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            return frame;
        }

        private void Group(RectTransform list, string title, string about, IEnumerable<Cosmetics.Case> cases) {
            if (title != null) {
                var head = Ui.Rect(title, list);
                head.Size(-1, 26f);
                var t = Ui.Text(head, "Title", title, 13.5f, Theme.TextFaint, Theme.SemiBold);
                t.characterSpacing = 4f;
                t.rectTransform.Fill();
                var a = Ui.Text(head, "About", about, 14f, Theme.TextFaint, null, TextAlignmentOptions.MidlineRight);
                a.rectTransform.Fill();
            }
            var all = cases.ToList();
            for (var start = 0; start < all.Count; start += 5) {
                var row = Ui.Rect("Row", list);
                Ui.Row(row, 16f).childForceExpandHeight = true;
                row.Size(-1, 236f);
                for (var i = start; i < start + 5; i++) {
                    if (i < all.Count) CaseCard(row, all[i]);
                    else Cell(Ui.Rect("Empty", row), 236f);
                }
            }
        }

        private static string CaseKinds(Cosmetics.Case box) {
            if (box.IsCrate) return box.Slots + " items at once";
            if (box.kinds == null) return "Anything";
            return string.Join(", ", box.kinds.Select(Cosmetics.KindNames));
        }

        private void CaseCard(RectTransform row, Cosmetics.Case box) {
            var card = Ui.Button(row, box.name, null, () => CaseDetail(box), false, Theme.RadiusPanel);
            card.targetGraphic.color = Theme.PanelRaised;
            Edge(card.targetGraphic);
            var rect = (RectTransform)card.transform;
            Cell(rect, 236f);
            var glow = Ui.Image(rect, "Glow", new Color(box.art.r, box.art.g, box.art.b, 0.16f));
            glow.sprite = Theme.Circle;
            glow.raycastTarget = false;
            glow.gameObject.AddComponent<ThemeKeep>();
            glow.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -72f), new Vector2(170f, 110f));
            var art = Ui.Rect("Crate", rect).Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -72f), new Vector2(116f, 116f));
            var raw = art.gameObject.AddComponent<RawImage>();
            raw.texture = CaseArt.Picture(box);
            raw.raycastTarget = false;
            var badge = box.IsCrate ? box.Slots + " ITEMS" : box.id == "theme" || box.id == "profile" ? "NEW" : !string.IsNullOrEmpty(box.tier) ? box.tier : null;
            if (badge != null) {
                var b = Ui.Image(rect, "Badge", badge == "NEW" ? Theme.Accent : Theme.Hover, 5f);
                b.raycastTarget = false;
                var bt = Ui.Text(b.transform, "Text", badge, 11.5f, badge == "NEW" ? Theme.OnAccent : Theme.TextDim, Theme.Bold, TextAlignmentOptions.Center);
                bt.characterSpacing = 3f;
                bt.textWrappingMode = TextWrappingModes.NoWrap;
                bt.rectTransform.Fill();
                b.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f), new Vector2(bt.preferredWidth + 16f, 22f));
            }
            var name = Ui.Text(rect, "Name", box.name, 17f, Theme.Text, Theme.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.Fit(0.75f);   // V2 (build 181): shrink before "…"
            name.rectTransform.anchorMin = new Vector2(0f, 0f);
            name.rectTransform.anchorMax = new Vector2(1f, 0f);
            name.rectTransform.pivot = new Vector2(0f, 0f);
            name.rectTransform.offsetMin = new Vector2(14f, 74f);
            name.rectTransform.offsetMax = new Vector2(-14f, 98f);
            var count = Cosmetics.In(box).Count();
            var sub = Ui.Text(rect, "Sub", CaseKinds(box) + " · " + count, 14f, Theme.TextFaint);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            sub.Fit(0.75f);   // V2 (build 181): shrink before "…"
            sub.rectTransform.anchorMin = new Vector2(0f, 0f);
            sub.rectTransform.anchorMax = new Vector2(1f, 0f);
            sub.rectTransform.pivot = new Vector2(0f, 0f);
            sub.rectTransform.offsetMin = new Vector2(14f, 54f);
            sub.rectTransform.offsetMax = new Vector2(-14f, 74f);
            ThinOdds(rect, box, 40f);
            var price = Ui.Rect("Price", rect);
            price.anchorMin = new Vector2(0f, 0f);
            price.anchorMax = new Vector2(1f, 0f);
            price.pivot = new Vector2(0f, 0f);
            price.offsetMin = new Vector2(14f, 10f);
            price.offsetMax = new Vector2(-14f, 32f);
            var afford = Cosmetics.Gears >= box.price;
            var gear = Ui.Image(price, "Gear", new Color(1f, 0.78f, 0.25f, afford ? 1f : 0.5f));
            gear.sprite = Theme.Icon("cog");
            gear.raycastTarget = false;
            gear.gameObject.AddComponent<ThemeKeep>();
            gear.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
            var amount = Ui.Text(price, "Amount", box.price.ToString("N0"), 16f, afford ? Theme.Text : Theme.TextFaint, Theme.Bold);
            amount.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(100f, 22f));
            var open = Ui.Text(price, "Open", "Open", 14.5f, Theme.AccentText, Theme.SemiBold, TextAlignmentOptions.MidlineRight);
            open.rectTransform.Fill();
        }

        // The case's odds as one thin bar, colored by rarity.
        private static void ThinOdds(RectTransform card, Cosmetics.Case box, float y) {
            var items = Cosmetics.In(box).ToList();
            var odds = box.IsCrate ? box.slotOdds[box.slotOdds.Length - 1] : box.odds;
            var bar = Ui.Rect("Odds", card);
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0f, 0f);
            bar.offsetMin = new Vector2(14f, y);
            bar.offsetMax = new Vector2(-14f, y + 4f);
            var row = Ui.Row(bar, 2f);
            row.childForceExpandHeight = true;
            for (var r = 0; r < 5; r++) {
                if (odds[r] <= 0 || !items.Any(i => (int)i.rarity == r)) continue;
                var piece = Ui.Image(bar, "R" + r, Cosmetics.RarityColor((Cosmetics.Rarity)r), 2f);
                piece.raycastTarget = false;
                piece.gameObject.AddComponent<ThemeKeep>();
                piece.Size(-1, 4f, odds[r]);
            }
        }

        private void Hero2(RectTransform list, Cosmetics.Case box) {
            var hero = Ui.Image(list, "Featured", Color.Lerp(Theme.Window, box.art, 0.12f), 14f, true);
            Edge(hero);
            hero.gameObject.AddComponent<RectMask2D>();
            var rect = hero.rectTransform;
            rect.Size(-1, 250f);
            var fx = ThemeFx.Custom(rect, 0, box.art, new Color(0.55f, 0.36f, 1f), Color.Lerp(box.art, Color.white, 0.4f), 0.55f, 0.7f);
            ((RectTransform)fx.transform).Fill();
            var chips = Ui.Rect("Chips", rect).Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -30f), new Vector2(400f, 24f));
            Ui.Row(chips, 6f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            HeroChip(chips, "NEW", Theme.Accent, Theme.OnAccent);
            HeroChip(chips, box.name.ToUpperInvariant(), new Color(0f, 0f, 0f, 0.4f), Color.white);
            var title = Ui.Text(rect, "Title", box.name, 38f, Theme.Text, Theme.Bold);
            title.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -62f), new Vector2(760f, 50f));
            var about = Ui.Text(rect, "About", box.about + " " + Cosmetics.In(box).Count() + " to find, and the Inventory shows only what you have.", 17f, Theme.TextDim);
            about.textWrappingMode = TextWrappingModes.Normal;
            about.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -116f), new Vector2(620f, 50f));
            var buttons = Ui.Rect("Buttons", rect).Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 30f), new Vector2(500f, 46f));
            Ui.Row(buttons, 10f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            var open = IconTextButton(buttons, "cog", "Open for " + box.price.ToString("N0"), () => OpenCase(box), true);
            ((RectTransform)open.transform).Size(190f, 46f, 0f);
            open.interactable = !opening && !revealing && Cosmetics.Gears >= box.price && Cosmetics.Loaded;
            var inside = Ui.Button(buttons, "Inside", "See what's inside", () => CaseDetail(box), false, Theme.Radius, 16f);
            inside.targetGraphic.color = Theme.Hover;
            inside.Size(180f, 46f);
            var crate = Ui.Rect("Crate", rect).Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-90f, 0f), new Vector2(220f, 220f));
            var raw = crate.gameObject.AddComponent<RawImage>();
            raw.texture = CaseArt.Picture(box);
            raw.raycastTarget = false;
        }

        private static void HeroChip(Transform parent, string text, Color back, Color ink) {
            var chip = Ui.Image(parent, text, back, 5f);
            chip.raycastTarget = false;
            chip.gameObject.AddComponent<ThemeKeep>();
            var label = Ui.Text(chip.transform, "Text", text, 12.5f, ink, Theme.Bold, TextAlignmentOptions.Center);
            label.characterSpacing = 3f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.Fill();
            label.gameObject.AddComponent<ThemeKeep>();
            chip.Size(label.preferredWidth + 18f, 24f);
        }

        // ------------------------------------------------------------------ a case's window

        private void CaseDetail(Cosmetics.Case box) {
            CloseCaseWindow();
            var shade = Ui.Image(root, "Case Window", new Color(0f, 0f, 0f, 0.55f), 0f, true);
            shade.gameObject.AddComponent<ThemeKeep>();
            caseWindow = shade.rectTransform;
            caseWindow.Fill();
            var shadeButton = shade.gameObject.AddComponent<Button>();
            shadeButton.transition = Selectable.Transition.None;
            shadeButton.onClick.AddListener(CloseCaseWindow);

            var window = Ui.Image(caseWindow, "Window", Theme.Panel, Theme.RadiusWindow, true);
            Edge(window);
            var w = window.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1340f, 860f));
            window.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;   // clicks inside don't close it

            // left: the crate, its name and Open
            var left = Ui.Image(w, "Left", Color.Lerp(Theme.Window, box.art, 0.14f), Theme.RadiusWindow);
            left.rectTransform.anchorMin = new Vector2(0f, 0f);
            left.rectTransform.anchorMax = new Vector2(0f, 1f);
            left.rectTransform.pivot = new Vector2(0f, 0.5f);
            left.rectTransform.offsetMin = Vector2.zero;
            left.rectTransform.offsetMax = new Vector2(430f, 0f);
            left.gameObject.AddComponent<RectMask2D>();
            var leftFx = ThemeFx.Custom(left.transform, 2, box.art, Color.Lerp(box.art, Color.black, 0.4f), Color.white, 0.5f, 0.6f);
            ((RectTransform)leftFx.transform).Fill();
            var l = left.rectTransform;
            var chips = Ui.Rect("Chips", l).Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -36f), new Vector2(360f, 24f));
            Ui.Row(chips, 6f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            HeroChip(chips, box.IsCrate ? "CRATE" : "CASE", new Color(0f, 0f, 0f, 0.45f), Color.white);
            if (Cosmetics.In(box).Any(i => i.animated)) HeroChip(chips, "ANIMATED", Theme.AccentSoft, Theme.AccentText);
            var glow = Ui.Image(l, "Glow", new Color(box.art.r, box.art.g, box.art.b, 0.22f));
            glow.sprite = Theme.Circle;
            glow.raycastTarget = false;
            glow.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(320f, 230f));
            var crate = Ui.Rect("Crate", l).Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(270f, 270f));
            var raw = crate.gameObject.AddComponent<RawImage>();
            raw.texture = CaseArt.Picture(box);
            raw.raycastTarget = false;
            var name = Ui.Text(l, "Name", box.name, 30f, Theme.Text, Theme.Bold);
            name.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -420f), new Vector2(370f, 40f));
            var about = Ui.Text(l, "About", box.about + (box.kinds != null && box.kinds.Contains(Cosmetics.Kind.Theme)
                ? " Themes change the colors of every window; the layout never changes." : ""), 16f, Theme.TextDim);
            about.textWrappingMode = TextWrappingModes.Normal;
            about.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -470f), new Vector2(362f, 120f));
            var open = IconTextButton(l, "cog", opening ? "Opening…" : "Open for " + box.price.ToString("N0"), () => {
                CloseCaseWindow();
                OpenCase(box);
            }, true);
            var o = (RectTransform)open.transform;
            o.anchorMin = new Vector2(0f, 0f);
            o.anchorMax = new Vector2(1f, 0f);
            o.pivot = new Vector2(0.5f, 0f);
            o.offsetMin = new Vector2(34f, 70f);
            o.offsetMax = new Vector2(-34f, 126f);
            open.interactable = !opening && !revealing && Cosmetics.Gears >= box.price && Cosmetics.Loaded && !Accounts.IsGuest;
            var have = Ui.Text(l, "Have", "You have " + Cosmetics.Gears.ToString("N0") + " Gears", 14.5f, Theme.TextDim);
            have.rectTransform.anchorMin = new Vector2(0f, 0f);
            have.rectTransform.anchorMax = new Vector2(1f, 0f);
            have.rectTransform.offsetMin = new Vector2(34f, 34f);
            have.rectTransform.offsetMax = new Vector2(-34f, 58f);
            var times = box.price > 0 ? Cosmetics.Gears / box.price : 0;
            var enough = Ui.Text(l, "Enough", Accounts.IsGuest ? "Accounts only" : times > 0 ? "Enough for " + times.ToString("N0") : (box.price - Cosmetics.Gears).ToString("N0") + " more needed", 14.5f, Theme.TextDim, null, TextAlignmentOptions.MidlineRight);
            enough.rectTransform.anchorMin = new Vector2(0f, 0f);
            enough.rectTransform.anchorMax = new Vector2(1f, 0f);
            enough.rectTransform.offsetMin = new Vector2(34f, 34f);
            enough.rectTransform.offsetMax = new Vector2(-34f, 58f);

            // right: what can come out
            var right = Ui.Rect("Right", w);
            right.anchorMin = new Vector2(0f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.offsetMin = new Vector2(430f + 34f, 30f);
            right.offsetMax = new Vector2(-34f, -30f);
            var title = Ui.Text(right, "Title", "What can come out", 24f, Theme.Text, Theme.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 1f);
            title.rectTransform.offsetMin = new Vector2(0f, -36f);
            title.rectTransform.offsetMax = new Vector2(-50f, 0f);
            var close = IconButton(right, "x", "Close", CloseCaseWindow);
            close.targetGraphic.color = new Color(0f, 0f, 0f, 0f);
            ((RectTransform)close.transform).Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(6f, 4f), new Vector2(40f, 40f));

            var items = Cosmetics.In(box).OrderByDescending(i => i.rarity).ThenBy(i => i.name).ToList();
            var odds = box.IsCrate ? box.slotOdds[box.slotOdds.Length - 1] : box.odds;
            var tiles = Ui.Rect("Odds", right);
            tiles.anchorMin = new Vector2(0f, 1f);
            tiles.anchorMax = new Vector2(1f, 1f);
            tiles.pivot = new Vector2(0.5f, 1f);
            tiles.offsetMin = new Vector2(0f, -150f);
            tiles.offsetMax = new Vector2(0f, -56f);
            Ui.Row(tiles, 12f).childForceExpandHeight = true;
            var word = OddsWord(box);
            for (var r = 0; r < 5; r++) {
                var n = items.Count(i => (int)i.rarity == r);
                if (odds[r] <= 0 || n == 0) continue;
                var color = Cosmetics.RarityColor((Cosmetics.Rarity)r);
                var tile = Ui.Image(tiles, "R" + r, Theme.PanelRaised, 10f);
                tile.Size(-1, 94f, 1f);
                var top = Ui.Image(tile.transform, "Top", color, 2f);
                top.gameObject.AddComponent<ThemeKeep>();
                top.rectTransform.anchorMin = new Vector2(0f, 1f);
                top.rectTransform.anchorMax = new Vector2(1f, 1f);
                top.rectTransform.pivot = new Vector2(0.5f, 1f);
                top.rectTransform.offsetMin = new Vector2(6f, -3f);
                top.rectTransform.offsetMax = new Vector2(-6f, 0f);
                var rn = Ui.Text(tile.transform, "Rarity", ((Cosmetics.Rarity)r).ToString(), 14f, color, Theme.SemiBold);
                rn.gameObject.AddComponent<ThemeKeep>();
                rn.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -12f), new Vector2(160f, 20f));
                Ui.Text(tile.transform, "Odds", odds[r] + "%", 24f, Theme.Text, Theme.Bold).rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -32f), new Vector2(160f, 32f));
                Ui.Text(tile.transform, "Count", n + " " + (n == 1 ? word.one : word.many), 13.5f, Theme.TextFaint).rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -64f), new Vector2(170f, 20f));
            }
            var caps = Ui.Text(right, "Caps", items.Count + " " + word.many.ToUpperInvariant() + ", RAREST FIRST", 13.5f, Theme.TextFaint, Theme.SemiBold);
            caps.characterSpacing = 4f;
            caps.rectTransform.anchorMin = new Vector2(0f, 1f);
            caps.rectTransform.anchorMax = new Vector2(1f, 1f);
            caps.rectTransform.pivot = new Vector2(0f, 1f);
            caps.rectTransform.offsetMin = new Vector2(0f, -192f);
            caps.rectTransform.offsetMax = new Vector2(0f, -166f);
            var listFrame = Ui.Rect("List", right);
            listFrame.anchorMin = Vector2.zero;
            listFrame.anchorMax = Vector2.one;
            listFrame.offsetMin = new Vector2(0f, 70f);
            listFrame.offsetMax = new Vector2(0f, -200f);
            var list = ListIn(listFrame);
            for (var start = 0; start < items.Count; start += 4) {
                var row = Ui.Rect("Row", list);
                Ui.Row(row, 12f, new RectOffset(0, 8, 0, 12)).childForceExpandHeight = true;
                row.Size(-1, 168f);
                for (var i = start; i < start + 4; i++) {
                    if (i < items.Count) PreviewTile(row, items[i]);
                    else Cell(Ui.Rect("Empty", row), 156f);
                }
            }
            var foot = Ui.Image(right, "Note", Theme.PanelRaised, 10f);
            foot.rectTransform.anchorMin = new Vector2(0f, 0f);
            foot.rectTransform.anchorMax = new Vector2(1f, 0f);
            foot.rectTransform.pivot = new Vector2(0.5f, 0f);
            foot.rectTransform.offsetMin = Vector2.zero;
            foot.rectTransform.offsetMax = new Vector2(0f, 52f);
            var info = Ui.Image(foot.transform, "Icon", Theme.TextDim);
            info.sprite = Theme.Icon("info");
            info.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(18f, 18f));
            var footText = Ui.Text(foot.transform, "Text", box.id == "color" || box.id == "finish" || box.IsCrate
                ? "Skins and colors you already have add a copy, one for each part. Everything you get shows up in your Inventory."
                : "One you already own gives Gears back instead: 15 to 250 by rarity. Everything you get shows up in your Inventory.", 14f, Theme.TextDim);
            footText.textWrappingMode = TextWrappingModes.Normal;   // V2 (build 181): two lines if it needs them
            footText.overflowMode = TextOverflowModes.Ellipsis;
            footText.Fit(0.75f);   // V2 (build 181): shrink before "…"
            footText.rectTransform.Fill(48f, 0f, 16f, 0f);
        }

        private static (string one, string many) OddsWord(Cosmetics.Case box) =>
            box.kinds != null && box.kinds.Length == 1 && box.kinds[0] == Cosmetics.Kind.Theme ? ("theme", "themes")
            : box.kinds != null && box.kinds.Length == 1 && box.kinds[0] == Cosmetics.Kind.Charm ? ("charm", "charms")
            : box.id == "color" ? ("color", "colors") : box.id == "finish" ? ("skin", "skins") : ("item", "items");

        private void CloseCaseWindow() {
            if (caseWindow != null) Destroy(caseWindow.gameObject);
            caseWindow = null;
        }

        // A case window's tile: the item's picture, name, rarity and kind; OWNED on ones the player has.
        private void PreviewTile(RectTransform row, Cosmetics.Item item) {
            var color = Cosmetics.RarityColor(item.rarity);
            var tile = Ui.Image(row, item.id, Theme.PanelRaised, 10f);
            Cell(tile.rectTransform, 156f);
            Edge(tile);
            var bottom = Ui.Image(tile.transform, "Rarity", color, 2f);
            bottom.gameObject.AddComponent<ThemeKeep>();
            bottom.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottom.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottom.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottom.rectTransform.offsetMin = new Vector2(2f, 0f);
            bottom.rectTransform.offsetMax = new Vector2(-2f, 3f);
            var artBox = Ui.Rect("Art", tile.transform);
            artBox.anchorMin = new Vector2(0f, 1f);
            artBox.anchorMax = new Vector2(1f, 1f);
            artBox.pivot = new Vector2(0.5f, 1f);
            artBox.offsetMin = new Vector2(8f, -90f);
            artBox.offsetMax = new Vector2(-8f, -8f);
            ItemArt(artBox, item);
            if (Cosmetics.CountOf(item.id) > 0) {
                var owned = Ui.Image(artBox, "Owned", new Color(0f, 0f, 0f, 0.65f), 4f);
                owned.gameObject.AddComponent<ThemeKeep>();
                var ot = Ui.Text(owned.transform, "Text", "✓ OWNED", 11f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
                ot.gameObject.AddComponent<ThemeKeep>();
                ot.rectTransform.Fill();
                owned.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(6f, 6f), new Vector2(72f, 20f));
            }
            var name = Ui.Text(tile.transform, "Name", item.name, 15f, Theme.Text, Theme.SemiBold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.Fit(0.75f);   // V2 (build 181): shrink before "…"
            name.rectTransform.anchorMin = new Vector2(0f, 0f);
            name.rectTransform.anchorMax = new Vector2(1f, 0f);
            name.rectTransform.offsetMin = new Vector2(10f, 32f);
            name.rectTransform.offsetMax = new Vector2(-10f, 54f);
            var sub = Ui.Text(tile.transform, "Sub", "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + item.rarity + "</color> · " + Detail(item), 13f, Theme.TextFaint);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            sub.Fit(0.75f);   // V2 (build 181): shrink before "…"
            sub.rectTransform.anchorMin = new Vector2(0f, 0f);
            sub.rectTransform.anchorMax = new Vector2(1f, 0f);
            sub.rectTransform.offsetMin = new Vector2(10f, 10f);
            sub.rectTransform.offsetMax = new Vector2(-10f, 30f);
        }

        // A few words on what an item is.
        private static string Detail(Cosmetics.Item item) {
            switch (item.kind) {
                case Cosmetics.Kind.Theme:
                    var p = ThemeCatalog.Find(item.id);
                    if (p == null) return "Theme";
                    return p.fx switch { 0 => "Moving lights", 1 => "Moving grid", 2 => "Drifting stars", 3 => "Rising embers", 4 => "Running circuits", 5 => "Slow waves", 6 => "Rainbow sheen", _ => p.light ? "Light colors" : "Colors" };
                case Cosmetics.Kind.Avatar: return item.animated ? "Animated picture" : "Picture";
                case Cosmetics.Kind.Banner: return item.animated ? "Animated background" : "Background";
                case Cosmetics.Kind.Finish: return Cosmetics.IsColor(item) ? "Color" : "Skin";
                default: return Cosmetics.KindName(item.kind);
            }
        }

        // An item's picture filling a rect: a theme as a small window in its colors, a picture or background as itself,
        // the rest as their rendered icons.
        private void ItemArt(RectTransform box, Cosmetics.Item item, Theme.Palette builtIn = null) {
            var back = Ui.Image(box, "Back", Theme.Field, 8f);
            back.raycastTarget = false;
            back.rectTransform.Fill();
            back.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var inner = back.rectTransform;
            var palette = builtIn ?? (item != null && item.kind == Cosmetics.Kind.Theme ? ThemeCatalog.Find(item.id) : null);
            if (palette != null) {
                MiniWindow(inner, palette);
                return;
            }
            if (item == null) return;
            switch (item.kind) {
                case Cosmetics.Kind.Avatar: {
                    back.color = Color.Lerp(Theme.Field, item.color, 0.25f);
                    var holder = Ui.Rect("Avatar", inner).Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
                    var size = Mathf.Min(box.rect.height > 1f ? box.rect.height * 0.8f : 64f, 140f);
                    holder.sizeDelta = new Vector2(size, size);
                    AvatarView.Make(holder, size).Show(item);
                    return;
                }
                case Cosmetics.Kind.Banner:
                    BannerView.Make(inner).Show(item);
                    return;
                default: {
                    var c = Cosmetics.RarityColor(item.rarity);
                    back.color = Color.Lerp(Theme.Field, c, 0.12f);
                    back.gameObject.AddComponent<ThemeKeep>();
                    var pic = Ui.Rect("Icon", inner).Fill(6f, 4f, 6f, 4f);
                    var raw = pic.gameObject.AddComponent<RawImage>();
                    raw.texture = Icon(item);
                    raw.raycastTarget = false;
                    var fit = pic.gameObject.AddComponent<AspectRatioFitter>();
                    fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                    fit.aspectRatio = 1f;
                    return;
                }
            }
        }

        // A small window in a palette's colors (top bar, rail, panel, the accent), animated themes moving behind it.
        private static void MiniWindow(RectTransform inner, Theme.Palette palette) {
            var bg = Ui.Image(inner, "Window", palette.window);
            bg.raycastTarget = false;
            bg.gameObject.AddComponent<ThemeKeep>();
            bg.rectTransform.Fill();
            if (palette.fx >= 0) {
                var fx = ThemeFx.Custom(bg.transform, palette.fx, palette.glowA, palette.glowB, palette.glowC, palette.fxStrength, palette.fxSpeed);
                ((RectTransform)fx.transform).Fill();
            }
            var keep = new List<Graphic>();
            var top = Ui.Image(bg.transform, "Top", palette.panel);
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.sizeDelta = new Vector2(0f, 12f);
            keep.Add(top);
            var tab = Ui.Image(top.transform, "Tab", palette.accent, 2f);
            tab.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 6f));
            keep.Add(tab);
            var rail = Ui.Image(bg.transform, "Rail", palette.panel, 3f);
            rail.rectTransform.anchorMin = new Vector2(0f, 0f);
            rail.rectTransform.anchorMax = new Vector2(0f, 1f);
            rail.rectTransform.pivot = new Vector2(0f, 0.5f);
            rail.rectTransform.offsetMin = new Vector2(5f, 6f);
            rail.rectTransform.offsetMax = new Vector2(17f, -17f);
            keep.Add(rail);
            var tool = Ui.Image(rail.transform, "Tool", palette.accent, 2f);
            tool.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(8f, 8f));
            keep.Add(tool);
            var side = Ui.Image(bg.transform, "Panel", palette.panel, 3f);
            side.rectTransform.anchorMin = new Vector2(0.62f, 0f);
            side.rectTransform.anchorMax = new Vector2(1f, 1f);
            side.rectTransform.offsetMin = new Vector2(0f, 6f);
            side.rectTransform.offsetMax = new Vector2(-5f, -17f);
            keep.Add(side);
            for (var i = 0; i < 3; i++) {
                var row = Ui.Image(side.transform, "Row", i == 0 ? palette.accentSoft : palette.raised, 2f);
                row.rectTransform.anchorMin = new Vector2(0f, 1f);
                row.rectTransform.anchorMax = new Vector2(1f, 1f);
                row.rectTransform.pivot = new Vector2(0.5f, 1f);
                row.rectTransform.offsetMin = new Vector2(4f, -14f - i * 13f);
                row.rectTransform.offsetMax = new Vector2(-4f, -4f - i * 13f);
                keep.Add(row);
            }
            foreach (var g in keep) {
                g.raycastTarget = false;
                g.gameObject.AddComponent<ThemeKeep>();
            }
        }

        // ------------------------------------------------------------------ the Inventory

        private static string[] FiltersOf(InvSection section) => section switch {
            InvSection.Themes => new[] { "All", "Dark", "Light", "Animated" },
            InvSection.Profile => new[] { "All", "Pictures", "Backgrounds", "Animated" },
            InvSection.Skins => new[] { "All", "Colors", "Patterns" },
            InvSection.Effects => new[] { "All", "Hats", "Auras", "Trails", "Glows", "Neon", "Plates" },
            _ => new[] { "All" },
        };

        private static bool Passes(Cosmetics.Item item, Theme.Palette builtIn, string filter) {
            if (filter == "All") return true;
            var palette = builtIn ?? (item?.kind == Cosmetics.Kind.Theme ? ThemeCatalog.Find(item.id) : null);
            switch (filter) {
                case "Dark": return palette != null && !palette.light;
                case "Light": return palette != null && palette.light;
                case "Animated": return palette != null ? palette.fx >= 0 : item != null && item.animated;
                case "Pictures": return item?.kind == Cosmetics.Kind.Avatar;
                case "Backgrounds": return item?.kind == Cosmetics.Kind.Banner;
                case "Colors": return item != null && Cosmetics.IsColor(item);
                case "Patterns": return item != null && !Cosmetics.IsColor(item);
                case "Hats": return item?.kind == Cosmetics.Kind.Hat;
                case "Auras": return item?.kind == Cosmetics.Kind.Aura;
                case "Trails": return item?.kind == Cosmetics.Kind.Trail;
                case "Glows": return item?.kind == Cosmetics.Kind.Glow;
                case "Neon": return item?.kind == Cosmetics.Kind.Neon;
                case "Plates": return item?.kind == Cosmetics.Kind.Plate;
            }
            return true;
        }

        // One entry of the inventory: an item, or (Themes) a built-in palette everyone has.
        private struct Entry {
            public Cosmetics.Item item;
            public Theme.Palette builtIn;
            public string Id => item != null ? item.id : "builtin." + builtIn.id;
            public string Name => item != null ? item.name : builtIn.name;
        }

        private void InventoryScreen() {
            var entries = new List<Entry>();
            if (invSection == InvSection.Themes) entries.AddRange(Theme.BuiltIn.Select(p => new Entry { builtIn = p }));
            entries.AddRange(OwnedIn(invSection).Select(i => new Entry { item = i }));
            var name = InvNames[(int)invSection];
            if (entries.Count == 0) {
                PageHead(name, "Only what you own shows here", null);
                EmptyInventory();
                return;
            }
            var subs = invSection switch {
                InvSection.Themes => entries.Count + " themes · the built-in three are everyone's",
                InvSection.Profile => entries.Count + " pictures and backgrounds · others see them beside your name",
                InvSection.Skins => entries.Count + " skins you own · each copy goes on one part",
                InvSection.Charms => entries.Count + " charms · each copy hangs on one part",
                _ => entries.Count + " effects · one of each kind on your robot at a time",
            };
            PageHead(name, subs, head => {
                var field = Ui.Field(head, "Search", invSearch, v => { }, 15f);
                field.onValueChanged.AddListener(v => invSearch = v);
                field.onEndEdit.AddListener(_ => Rebuild());
                field.onSubmit.AddListener(_ => Rebuild());
                field.Searchable("Search your " + name.ToLowerInvariant());
                field.Size(260f, 40f, 0f);
            });
            var shown = entries.Where(e => Passes(e.item, e.builtIn, invFilter) && (invSearch.Length == 0 || e.Name.IndexOf(invSearch, System.StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            var filters = FiltersOf(invSection);
            if (filters.Length > 1) {
                var pills = Ui.Rect("Filters", content);
                Ui.Row(pills, 8f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
                pills.Size(-1, 36f);
                foreach (var f in filters) {
                    var n = entries.Count(e => Passes(e.item, e.builtIn, f));
                    if (n == 0 && f != "All") continue;
                    var on = f == invFilter;
                    var pill = Ui.Button(pills, f, null, () => { invFilter = f; Rebuild(); }, on, 17f);
                    if (!on) pill.targetGraphic.color = Theme.Hover;
                    var label = Ui.Text(pill.transform, "Label", f + "  <color=#" + ColorUtility.ToHtmlStringRGB(on ? Theme.OnAccent : Theme.TextFaint) + "><size=13>" + n, 15f, on ? Theme.OnAccent : Theme.Text, Theme.SemiBold, TextAlignmentOptions.Center);
                    label.richText = true;
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.rectTransform.Fill();
                    pill.Size(label.preferredWidth + 28f, 34f);
                }
            }
            Ui.Rect("Space", content).Size(-1, 6f);
            var body = Ui.Rect("Body", content);
            Ui.Row(body, 24f).childForceExpandHeight = true;
            body.Size(-1, 300f);
            body.GetComponent<LayoutElement>().flexibleHeight = 1f;
            var gridFrame = Ui.Rect("Grid", body);
            gridFrame.Size(-1, 300f, 1f);
            var list = ListIn(gridFrame);
            if (!shown.Any(e => e.Id == invSelected)) invSelected = shown.Count > 0 ? shown[Mathf.Max(0, shown.FindIndex(InUse))].Id : null;
            const int columns = 5;
            for (var start = 0; start < shown.Count; start += columns) {
                var row = Ui.Rect("Row", list);
                Ui.Row(row, 14f, new RectOffset(0, 8, 0, 14)).childForceExpandHeight = true;
                row.Size(-1, 168f);
                for (var i = start; i < start + columns; i++) {
                    if (i < shown.Count) OwnedTile(row, shown[i]);
                    else Cell(Ui.Rect("Empty", row), 154f);
                }
            }
            if (shown.Count == 0) Empty(list, "Nothing matches", "Try another filter or search.", Theme.TextDim);
            var selected = shown.FirstOrDefault(e => e.Id == invSelected);
            if (selected.item != null || selected.builtIn != null) DetailPanel(body, selected);
        }

        private void OwnedTile(RectTransform row, Entry entry) {
            var item = entry.item;
            var on = entry.Id == invSelected;
            var color = item != null ? Cosmetics.RarityColor(item.rarity) : Theme.TextFaint;
            var tile = Ui.Button(row, entry.Id, null, () => { invSelected = entry.Id; Rebuild(); }, false, 10f);
            tile.targetGraphic.color = on ? Theme.AccentSoft : Theme.PanelRaised;
            var edge = tile.targetGraphic.gameObject.AddComponent<Outline>();
            edge.effectColor = on ? Theme.Accent : Theme.Border;
            edge.effectDistance = on ? new Vector2(2f, -2f) : new Vector2(1f, -1f);
            var rect = (RectTransform)tile.transform;
            Cell(rect, 154f);
            var bottom = Ui.Image(rect, "Rarity", color, 2f);
            bottom.raycastTarget = false;
            bottom.gameObject.AddComponent<ThemeKeep>();
            bottom.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottom.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottom.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottom.rectTransform.offsetMin = new Vector2(2f, 0f);
            bottom.rectTransform.offsetMax = new Vector2(-2f, 3f);
            var artBox = Ui.Rect("Art", rect);
            artBox.anchorMin = new Vector2(0f, 1f);
            artBox.anchorMax = new Vector2(1f, 1f);
            artBox.pivot = new Vector2(0.5f, 1f);
            artBox.offsetMin = new Vector2(8f, -92f);
            artBox.offsetMax = new Vector2(-8f, -8f);
            ItemArt(artBox, item, entry.builtIn);
            var counted = item != null && (Cosmetics.IsSkin(item) || item.kind == Cosmetics.Kind.Charm);
            if (counted) {
                var badge = Ui.Image(artBox, "Count", new Color(0f, 0f, 0f, 0.7f), 5f);
                badge.raycastTarget = false;
                badge.gameObject.AddComponent<ThemeKeep>();
                var bt = Ui.Text(badge.transform, "Text", "×" + Cosmetics.CountOf(item.id), 12f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
                bt.gameObject.AddComponent<ThemeKeep>();
                bt.rectTransform.Fill();
                badge.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(34f, 20f));
            }
            var inUse = InUse(entry);
            if (inUse) {
                var badge = Ui.Image(artBox, "In use", Theme.Accent, 5f);
                badge.raycastTarget = false;
                var bt = Ui.Text(badge.transform, "Text", entry.item?.kind == Cosmetics.Kind.Theme || entry.builtIn != null ? "IN USE" : "WEARING", 11f, Theme.OnAccent, Theme.Bold, TextAlignmentOptions.Center);
                bt.characterSpacing = 2f;
                bt.rectTransform.Fill();
                badge.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(6f, 6f), new Vector2(76f, 20f));
            }
            var name = Ui.Text(rect, "Name", entry.Name, 15.5f, Theme.Text, Theme.SemiBold);
            name.raycastTarget = false;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.Fit(0.75f);   // V2 (build 181): shrink before "…"
            name.rectTransform.anchorMin = new Vector2(0f, 0f);
            name.rectTransform.anchorMax = new Vector2(1f, 0f);
            name.rectTransform.offsetMin = new Vector2(10f, 30f);
            name.rectTransform.offsetMax = new Vector2(-10f, 52f);
            var status = item == null ? "Built in" : "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + item.rarity + "</color> · " + Usage(item);
            var sub = Ui.Text(rect, "Sub", status, 13f, Theme.TextFaint);
            sub.raycastTarget = false;
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            sub.Fit(0.75f);   // V2 (build 181): shrink before "…"
            sub.rectTransform.anchorMin = new Vector2(0f, 0f);
            sub.rectTransform.anchorMax = new Vector2(1f, 0f);
            sub.rectTransform.offsetMin = new Vector2(10f, 10f);
            sub.rectTransform.offsetMax = new Vector2(-10f, 30f);
        }

        private static bool InUse(Entry entry) {
            if (entry.builtIn != null) return Theme.Current == entry.builtIn;
            if (entry.item.kind == Cosmetics.Kind.Theme) return Theme.Current.id == entry.item.id;
            if (Cosmetics.IsSkin(entry.item) || entry.item.kind == Cosmetics.Kind.Charm) return false;
            return Cosmetics.Equipped(entry.item.kind)?.id == entry.item.id;
        }

        private static string Usage(Cosmetics.Item item) {
            if (Cosmetics.IsSkin(item)) {
                var left = PartSkins.Left(item.id);
                var used = PartSkins.Used(item.id);
                return used == 0 ? "none used" : left + " left";
            }
            if (item.kind == Cosmetics.Kind.Charm) {
                var used = PartCharms.Used(item.id);
                return used == 0 ? "none hung" : PartCharms.Left(item.id) + " left";
            }
            return Detail(item);
        }

        private static string Describe(Entry entry) {
            if (entry.builtIn != null)
                return entry.builtIn == Theme.Default ? "Protobot's own greys and blues." : entry.builtIn == Theme.SuperDark ? "Near black, for dark rooms." : "Bright, for daylight.";
            var item = entry.item;
            switch (item.kind) {
                case Cosmetics.Kind.Theme:
                    var p = ThemeCatalog.Find(item.id);
                    return "Changes the colors of every window" + (p != null && p.fx >= 0 ? ", with a background that moves behind the menus and a glow under the top bar." : ".");
                case Cosmetics.Kind.Avatar: return "Your picture beside your name in rooms, in matches and on your profile." + (item.animated ? " It moves." : "");
                case Cosmetics.Kind.Banner: return "The background of your profile, behind your name and badges." + (item.animated ? " It moves." : "");
                case Cosmetics.Kind.Finish: return (Cosmetics.IsColor(item) ? "A special paint" : "A pattern") + " for any area of a part: metal or plastic. Each copy goes on one part.";
                case Cosmetics.Kind.Charm: return "Hangs off any part of your robot and swings as it moves. Each copy hangs on one part.";
                case Cosmetics.Kind.Hat: return "Sits on top of your robot in games, Simulate and online matches.";
                case Cosmetics.Kind.Aura: return "A ring of light round your robot.";
                case Cosmetics.Kind.Trail: return "A streak of light behind your robot as it drives.";
                case Cosmetics.Kind.Glow: return "Light under your robot, on the field tiles.";
                case Cosmetics.Kind.Neon: return "Glowing edges on every part of your robot.";
                case Cosmetics.Kind.Plate: return "A style for your name on your robot's license plates.";
            }
            return "";
        }

        private void DetailPanel(RectTransform body, Entry entry) {
            var item = entry.item;
            var panel = Ui.Image(body, "Detail", Theme.PanelRaised, Theme.RadiusPanel);
            Edge(panel);
            panel.Size(380f, -1f, 0f);
            var p = panel.rectTransform;
            var artBox = Ui.Rect("Art", p);
            artBox.anchorMin = new Vector2(0f, 1f);
            artBox.anchorMax = new Vector2(1f, 1f);
            artBox.pivot = new Vector2(0.5f, 1f);
            artBox.offsetMin = new Vector2(18f, -220f);
            artBox.offsetMax = new Vector2(-18f, -18f);
            ItemArt(artBox, item, entry.builtIn);
            var nameRow = Ui.Rect("Name", p);
            nameRow.anchorMin = new Vector2(0f, 1f);
            nameRow.anchorMax = new Vector2(1f, 1f);
            nameRow.pivot = new Vector2(0f, 1f);
            nameRow.offsetMin = new Vector2(18f, -270f);
            nameRow.offsetMax = new Vector2(-18f, -236f);
            Ui.Row(nameRow, 10f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            var name = Ui.Text(nameRow, "Name", entry.Name, 24f, Theme.Text, Theme.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.Size(Mathf.Min(name.preferredWidth + 2f, 250f), 34f);
            if (item != null) {
                var c = Cosmetics.RarityColor(item.rarity);
                HeroChip(nameRow, item.rarity.ToString().ToUpperInvariant(), new Color(c.r, c.g, c.b, 0.2f), c);
            }
            var about = Ui.Text(p, "About", Describe(entry), 15f, Theme.TextDim);
            about.textWrappingMode = TextWrappingModes.Normal;
            about.rectTransform.anchorMin = new Vector2(0f, 1f);
            about.rectTransform.anchorMax = new Vector2(1f, 1f);
            about.rectTransform.pivot = new Vector2(0f, 1f);
            about.rectTransform.offsetMin = new Vector2(18f, -350f);
            about.rectTransform.offsetMax = new Vector2(-18f, -280f);

            if (item != null && (Cosmetics.IsSkin(item) || item.kind == Cosmetics.Kind.Charm)) {
                var stats = Ui.Rect("Stats", p);
                stats.anchorMin = new Vector2(0f, 1f);
                stats.anchorMax = new Vector2(1f, 1f);
                stats.pivot = new Vector2(0.5f, 1f);
                stats.offsetMin = new Vector2(18f, -440f);
                stats.offsetMax = new Vector2(-18f, -362f);
                Ui.Row(stats, 10f).childForceExpandHeight = true;
                var skin = Cosmetics.IsSkin(item);
                var used = skin ? PartSkins.Used(item.id) : PartCharms.Used(item.id);
                var left = skin ? PartSkins.Left(item.id) : PartCharms.Left(item.id);
                Stat(stats, Cosmetics.CountOf(item.id).ToString(), "You own");
                Stat(stats, used.ToString(), "On this robot");
                Stat(stats, Mathf.Max(0, left).ToString(), "Left to use");
                // V2 (build 182): its stat tracker copies, each with its number and a Hang button
                var trackers = Cosmetics.TrackersOf(item.id).Take(4).ToList();
                for (var k = 0; k < trackers.Count; k++) {
                    var t = trackers[k];
                    var row = Ui.Image(p, "Tracker " + k, new Color(1f, 0.6f, 0.15f, 0.12f), 10f);
                    row.rectTransform.anchorMin = new Vector2(0f, 1f);
                    row.rectTransform.anchorMax = new Vector2(1f, 1f);
                    row.rectTransform.pivot = new Vector2(0.5f, 1f);
                    row.rectTransform.offsetMin = new Vector2(18f, -490f - k * 46f);
                    row.rectTransform.offsetMax = new Vector2(-18f, -452f - k * 46f);
                    var caption = Ui.Text(row.transform, "Stat", "<color=#FF9A26><b>STAT TRACKER</b></color>  " + Cosmetics.StatName(t.stat), 13.5f, Theme.Text).Fit(0.75f);
                    caption.rectTransform.Fill(12, 0, 150, 0);
                    caption.textWrappingMode = TextWrappingModes.NoWrap;
                    var value = Ui.Text(row.transform, "Value", StatTrackers.Digits(StatTrackers.Value(t.id)), 16f, new Color(1f, 0.62f, 0.18f), Theme.Bold, TextAlignmentOptions.Right).Fit(0.7f);
                    value.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-74f, 0f), new Vector2(76f, 30f));
                    var hung = PartCharms.TrackerHung(t.id);
                    var trackerId = t.id;
                    var hang = Ui.Button(row.rectTransform, "Hang", hung ? "On" : "Hang", () => {
                        if (PartCharms.TrackerHung(trackerId)) return;
                        OnlineWindow.Close();
                        OnlineLaunch.CloseLaunchWindow();
                        PartCharms.BeginPlacing(item, trackerId);
                    }, !hung, 8f, 13f);
                    ((RectTransform)hang.transform).Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(60f, 28f));
                    hang.interactable = !hung;
                }
            }

            // the action
            var inUse = InUse(entry);
            string label, icon, hint;
            System.Action act;
            if (entry.builtIn != null || item.kind == Cosmetics.Kind.Theme) {
                var palette = entry.builtIn ?? ThemeCatalog.Find(item.id);
                label = inUse ? "In use" : "Use this theme";
                icon = inUse ? "check" : "palette";
                hint = "Settings > Appearance switches themes too.";
                act = () => {
                    if (palette == null || Theme.Current == palette) return;
                    Audio.Sounds.Play(Audio.Sounds.Tick);
                    Theme.Use(palette);
                    Rebuild();
                };
            }
            else if (Cosmetics.IsSkin(item)) {
                label = "Put it on a part";
                icon = "paintbrush";
                hint = "Or select a part in Build and pick it under Style.";
                act = () => {
                    OnlineWindow.Close();
                    OnlineLaunch.CloseLaunchWindow();
                    Interface.Interface.Say("Select a part, then pick " + item.name + " under Style in its panel", false);
                };
            }
            else if (item.kind == Cosmetics.Kind.Charm) {
                // V2 (build 182): plain copies here; stat trackers hang from their own rows
                var plainOwned = Cosmetics.CountOf(item.id) - Cosmetics.TrackersOf(item.id).Count();
                label = plainOwned <= 0 ? "Hang a tracker above" : PartCharms.PlainLeft(item.id) > 0 ? "Hang it on your robot" : "All copies hung";
                icon = "link";
                hint = "Click a part to hang it; Esc stops.";
                act = () => {
                    if (PartCharms.PlainLeft(item.id) <= 0) return;
                    OnlineWindow.Close();
                    OnlineLaunch.CloseLaunchWindow();
                    PartCharms.BeginPlacing(item);
                };
            }
            else {
                label = inUse ? "Take it off" : "Wear it";
                icon = inUse ? "x" : "check";
                hint = item.kind == Cosmetics.Kind.Avatar || item.kind == Cosmetics.Kind.Banner ? "Others see it in rooms and matches." : "It goes on whatever robot you drive.";
                act = () => {
                    Cosmetics.Toggle(item);
                    if (item.kind == Cosmetics.Kind.Avatar && MatchSessions.Current != null)
                        MatchSessions.Set(MatchSessions.AvatarKey, Cosmetics.Equipped(Cosmetics.Kind.Avatar)?.id ?? "");
                    Rebuild();
                };
            }
            var button = IconTextButton(p, icon, label, act, !(inUse && (entry.builtIn != null || item.kind == Cosmetics.Kind.Theme)));
            var b = (RectTransform)button.transform;
            b.anchorMin = new Vector2(0f, 0f);
            b.anchorMax = new Vector2(1f, 0f);
            b.pivot = new Vector2(0.5f, 0f);
            b.offsetMin = new Vector2(18f, 48f);
            b.offsetMax = new Vector2(-18f, 98f);
            var hintText = Ui.Text(p, "Hint", hint, 13.5f, Theme.TextFaint, null, TextAlignmentOptions.Center);
            hintText.rectTransform.anchorMin = new Vector2(0f, 0f);
            hintText.rectTransform.anchorMax = new Vector2(1f, 0f);
            hintText.rectTransform.offsetMin = new Vector2(18f, 16f);
            hintText.rectTransform.offsetMax = new Vector2(-18f, 40f);
        }

        private static void Stat(RectTransform parent, string value, string label) {
            var tile = Ui.Image(parent, label, Theme.Field, 10f);
            tile.Size(-1, 78f, 1f);
            Ui.Text(tile.transform, "Value", value, 24f, Theme.Text, Theme.Bold).rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(90f, 32f));
            Ui.Text(tile.transform, "Label", label, 13f, Theme.TextFaint).rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -46f), new Vector2(110f, 20f));
        }

        private void EmptyInventory() {
            var middle = Ui.Rect("Empty", content);
            middle.Size(-1, 300f);
            middle.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            var column = Ui.Rect("Column", middle).Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(520f, 290f));
            Ui.Column(column, 12f).childAlignment = TextAnchor.UpperCenter;
            var square = Ui.Image(column, "Icon", Theme.Hover, 14f);
            square.Size(72f, 72f);
            var layout = column.GetComponent<VerticalLayoutGroup>();
            layout.childForceExpandWidth = false;
            var glyph = Ui.Image(square.transform, "Glyph", Theme.TextDim);
            glyph.sprite = Theme.Icon(InvIcons[(int)invSection]);
            glyph.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 32f));
            var what = InvNames[(int)invSection].ToLowerInvariant();
            var title = Ui.Text(column, "Title", "No " + what + " yet", 22f, Theme.Text, Theme.Bold, TextAlignmentOptions.Center);
            title.Size(520f, 32f);
            var words = invSection switch {
                InvSection.Charms => "Charms hang off any part of your robot and swing as it moves. They come from Charm cases and crates; ones you get show up here.",
                InvSection.Skins => "Skins and special colors go on any part's areas. They come from Skin and Color cases and crates; ones you get show up here.",
                InvSection.Profile => "Profile pictures and backgrounds show beside your name. They come from Profile cases; ones you get show up here.",
                _ => "Hats, auras, trails, underglow, neon and name plates go on whatever robot you drive. They come from cases; ones you get show up here.",
            };
            var line = Ui.Text(column, "Words", words, 16f, Theme.TextDim, null, TextAlignmentOptions.Center);
            line.textWrappingMode = TextWrappingModes.Normal;
            line.Size(520f, 72f);
            var buttons = Ui.Rect("Buttons", column);
            Ui.Row(buttons, 10f, null, TextAnchor.MiddleCenter).childForceExpandWidth = false;
            buttons.Size(520f, 46f);
            var section = invSection switch { InvSection.Charms => ShopSection.Robot, InvSection.Skins => ShopSection.Skins, InvSection.Profile => ShopSection.Profile, InvSection.Themes => ShopSection.Themes, _ => ShopSection.Robot };
            var see = Ui.Button(buttons, "See", "See the cases", () => { shopMode = true; shopSection = section; Rebuild(); }, true, Theme.Radius, 16f);
            see.Size(170f, 44f);
            var earn = Ui.Button(buttons, "Earn", "How to earn Gears", () => {
                var d = OnlineWindow.GlassDialog("Earning Gears", new Vector2(520f, 260f));
                var t = Ui.Text(d.Body, "Text", "10 for every 5 minutes in Protobot (up to 120 a day), 25 a match, 25 more for a win, 50 for your first match of the day, 15 a skills run. Only accounts earn Gears, and they can't be bought.", 16f, Theme.TextDim);
                t.textWrappingMode = TextWrappingModes.Normal;
                t.rectTransform.Fill();
                Ui.Button(d.Footer, "OK", "OK", d.Close, true, Theme.Radius).Size(90f, 36f);
            }, false, Theme.Radius, 16f);
            earn.targetGraphic.color = Theme.Hover;
            earn.Size(190f, 44f);
        }
    }
}
