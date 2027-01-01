using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode;
using UnityEngine;

namespace Protobot.Online {
    /// <summary>
    /// V2 (Phase C/D of Docs/Arena plan.md): cosmetics and Gears. Cosmetics are attached to the robot but aren't parts (no
    /// colliders, no weight, left out of the build, the sandbox, inspection and prices): a hat floating over it, an aura
    /// round it on the tiles, a trail behind it, light under it (CosmeticRig draws them). Each player has a loadout (one
    /// per kind, PlayerPrefs `V2.Cosmetics.Loadout`) that goes on whatever robot they drive, and everyone in an online match
    /// sees it (`RobotPacket.cosmetics`). Items come only from cases, bought with Gears, which are earned only by playing
    /// (Cloud Code `Locker.js`: the roll is done there; RecordMatch.js / SubmitSkillsRun.js pay the Gears). The ids must
    /// match Locker.js (cs/_lockercheck.cs).
    /// </summary>
    public static class Cosmetics {
        public enum Kind { Hat, Aura, Trail, Glow, Neon, Finish, Plate, Charm, Theme, Avatar, Banner }   // build 177: app themes, profile pictures, profile backgrounds   // build 150: charms (PartCharms)   // V2 (build 146): neon edges, plastic finishes, name plates
        public enum Rarity { Common, Rare, Epic, Legendary, Mythic }

        public class Item {
            public string id, name;
            public Kind kind;
            public Rarity rarity;
            public Color color = Color.white;
            public bool rainbow;
            // build 146: a finish's or name plate's second color and pattern (Shaders/Finish.shader), a name plate's text
            // and edge colors, and what animates (neon: pulse / flow)
            public Color color2 = Color.black, text = Color.white, edge = Color.clear;
            public int pattern;
            public float scale = 1f;
            public bool pulse, flow, glowEdge, rainbowText;
            // build 166: no longer given by any case (the old plain colors: the Color tool paints those now); owned ones still work
            public bool retired;
            // build 177: a profile picture's glyph (Theme.Icon name) and a theme's / background's look (ProfileArt)
            public string icon;
            public bool animated;
        }

        public class Case {
            public string id, name, about;
            public int price;
            public Kind[] kinds;   // null: every kind
            public int[] odds = Odds;   // percent by rarity (build 146: the tiered cases give rarer items)
            public Color art = Color.gray;   // the crate's color
            public string tier;   // the tiered cases' word on the crate ("" for a themed case)
            // build 148: a crate gives one item per slot (each slot its own kinds and odds, as Locker.js)
            public Kind[][] slotKinds;
            public int[][] slotOdds;
            public int Slots => slotOdds?.Length ?? 1;
            public bool IsCrate => slotOdds != null;
        }

        public static readonly int[] Odds = { 60, 25, 10, 4, 1 };              // percent, by rarity (as Locker.js)
        public static readonly int[] DuplicateGears = { 15, 30, 60, 120, 250 };

        // V2 (build 146): four tiered cases that can give anything (the dearer, the rarer), then one per theme. The same
        // ids, prices, kinds and odds are in Locker.js (cs/_lockercheck.cs).
        // (crate slot kinds: plain colors are Finish items whose id starts "color.", patterned skins "finish.")
        private static readonly Kind[] ColorOnly = { Kind.Finish }, SkinOnly = { Kind.Finish };
        public static readonly Case[] Cases = {
            new Case { id = "bronze", name = "Bronze case", price = 100, about = "Anything in the Locker.", art = new Color(0.80f, 0.50f, 0.26f), tier = "BRONZE" },
            new Case { id = "silver", name = "Silver case", price = 250, about = "Anything, rarer.", art = new Color(0.74f, 0.78f, 0.84f), tier = "SILVER",
                       odds = new[] { 30, 40, 20, 8, 2 } },
            new Case { id = "gold", name = "Gold case", price = 600, about = "Rare or better.", art = new Color(1f, 0.76f, 0.22f), tier = "GOLD",
                       odds = new[] { 0, 30, 45, 20, 5 } },
            new Case { id = "diamond", name = "Diamond case", price = 1500, about = "Epic or better.", art = new Color(0.45f, 0.92f, 1f), tier = "DIAMOND",
                       odds = new[] { 0, 0, 40, 45, 15 } },
            new Case { id = "hat", name = "Hat case", price = 150, about = "Hats only.", kinds = new[] { Kind.Hat }, art = new Color(0.92f, 0.32f, 0.36f), tier = "" },
            new Case { id = "neon", name = "Neon case", price = 150, about = "Neon edges for your whole robot.", kinds = new[] { Kind.Neon }, art = new Color(0.15f, 1f, 0.8f), tier = "" },
            new Case { id = "finish", name = "Skin case", price = 150, about = "Patterned skins for any part.", kinds = new[] { Kind.Finish }, art = new Color(0.62f, 0.42f, 1f), tier = "" },
            new Case { id = "color", name = "Color case", price = 60, about = "Metal flake, candy, pearl, color shift and glitter colors, lots of each.", kinds = new[] { Kind.Finish }, art = new Color(1f, 0.45f, 0.25f), tier = "",
                       odds = new[] { 80, 20, 0, 0, 0 } },
            new Case { id = "charm", name = "Charm case", price = 150, about = "Charms that swing from your robot.", kinds = new[] { Kind.Charm }, art = new Color(1f, 0.42f, 0.7f), tier = "" },
            // build 177: themes for the app, and profile pictures with backgrounds
            new Case { id = "theme", name = "Theme case", price = 200, about = "A new look for the whole app. Rarer ones move and glow.", kinds = new[] { Kind.Theme }, art = new Color(0.36f, 0.88f, 0.63f), tier = "" },
            new Case { id = "profile", name = "Profile case", price = 120, about = "Profile pictures and backgrounds others see.", kinds = new[] { Kind.Avatar, Kind.Banner }, art = new Color(0.98f, 0.66f, 0.25f), tier = "" },
            new Case { id = "plate", name = "Name plate case", price = 150, about = "Styles for your name plate.", kinds = new[] { Kind.Plate }, art = new Color(0.3f, 0.6f, 1f), tier = "" },
            // build 148: crates open in stages and give several items
            // build 157: the cheap crate a day of building pays for (Locker.js "workbench")
            new Case { id = "workbench", name = "Workbench crate", price = 120, about = "3 items: 2 colors and a skin.", art = new Color(0.85f, 0.6f, 0.32f), tier = "BENCH",
                       slotKinds = new[] { ColorOnly, ColorOnly, SkinOnly },
                       slotOdds = new[] { new[] { 80, 20, 0, 0, 0 }, new[] { 80, 20, 0, 0, 0 }, new[] { 60, 25, 10, 4, 1 } } },
            new Case { id = "pit", name = "Pit crate", price = 350, about = "4 items: 2 colors, a skin, anything.", art = new Color(0.25f, 0.8f, 0.45f), tier = "PIT",
                       slotKinds = new[] { ColorOnly, ColorOnly, SkinOnly, null },
                       slotOdds = new[] { new[] { 80, 20, 0, 0, 0 }, new[] { 80, 20, 0, 0, 0 }, new[] { 60, 25, 10, 4, 1 }, new[] { 60, 25, 10, 4, 1 } } },
            new Case { id = "champion", name = "Champion crate", price = 1100, about = "6 items, one rare or better for sure.", art = new Color(1f, 0.35f, 0.55f), tier = "CHAMP",
                       slotKinds = new[] { ColorOnly, ColorOnly, SkinOnly, SkinOnly, null, null },
                       slotOdds = new[] { new[] { 60, 40, 0, 0, 0 }, new[] { 60, 40, 0, 0, 0 }, new[] { 30, 40, 20, 8, 2 }, new[] { 30, 40, 20, 8, 2 },
                                          new[] { 30, 40, 20, 8, 2 }, new[] { 0, 30, 45, 20, 5 } } },
        };

        private static Item I(string id, string name, Kind kind, Rarity rarity, Color color, bool rainbow = false) =>
            new Item { id = id, name = name, kind = kind, rarity = rarity, color = color, rainbow = rainbow };
        private static Item F(string id, string name, Rarity rarity, int pattern, Color a, Color b, float scale = 1f) =>
            new Item { id = id, name = name, kind = Kind.Finish, rarity = rarity, pattern = pattern, color = a, color2 = b, scale = scale };
        private static Item C(string id, string name, Rarity rarity, int pattern, Color a, Color b, float scale = 1f) =>
            new Item { id = id, name = name, kind = Kind.Finish, rarity = rarity, pattern = pattern, color = a, color2 = b, scale = scale };
        // build 166: the plain colors of builds 148-165, kept so the ones players own still work; no case gives them now
        private static Item R(string id, string name, Rarity rarity, Color color) =>
            new Item { id = id, name = name, kind = Kind.Finish, rarity = rarity, pattern = 0, color = color, color2 = color, retired = true };
        // build 177: a theme (its colors come from ThemeCatalog: the accent and the window's color), a profile picture
        // (ring, disc from/to, glyph color, the Lucide glyph), a profile background (pattern, two colors)
        private static Item T(string id, string name, Rarity rarity) {
            var palette = Protobot.Interface.ThemeCatalog.Find(id);
            return new Item { id = id, name = name, kind = Kind.Theme, rarity = rarity, color = palette?.accent ?? Color.gray, color2 = palette?.window ?? Color.black,
                              animated = palette != null && palette.fx >= 0, pattern = palette?.fx ?? -1 };
        }
        private static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        private static Item A(string id, string name, Rarity rarity, string icon, string ring, string discA, string discB, string glyph, bool animated = false, bool rainbow = false) =>
            new Item { id = id, name = name, kind = Kind.Avatar, rarity = rarity, icon = icon, edge = H(ring), color = H(discA), color2 = H(discB), text = H(glyph), animated = animated, rainbow = rainbow };
        private static Item B(string id, string name, Rarity rarity, int pattern, string a, string b, bool animated = false, bool rainbow = false) =>
            new Item { id = id, name = name, kind = Kind.Banner, rarity = rarity, pattern = pattern, color = H(a), color2 = H(b), animated = animated, rainbow = rainbow };
        private static Item P(string id, string name, Rarity rarity, int pattern, Color a, Color b, Color text, Color edge, bool glowEdge = false, bool rainbowText = false) =>
            new Item { id = id, name = name, kind = Kind.Plate, rarity = rarity, pattern = pattern, color = a, color2 = b, text = text, edge = edge, glowEdge = glowEdge, rainbowText = rainbowText };

        private static readonly Color Red = new(1f, 0.22f, 0.2f), Blue = new(0.2f, 0.5f, 1f), Green = new(0.25f, 1f, 0.4f),
            Purple = new(0.7f, 0.3f, 1f), Gold = new(1f, 0.75f, 0.2f), Cyan = new(0.2f, 0.95f, 1f), Orange = new(1f, 0.5f, 0.1f);

        public static readonly Item[] All = {
            I("hat.party.red", "Party hat (red)", Kind.Hat, Rarity.Common, Red),
            I("hat.party.blue", "Party hat (blue)", Kind.Hat, Rarity.Common, Blue),
            I("hat.beanie", "Beanie", Kind.Hat, Rarity.Common, new Color(0.15f, 0.55f, 0.3f)),
            I("hat.tophat", "Top hat", Kind.Hat, Rarity.Rare, new Color(0.08f, 0.08f, 0.09f)),
            I("hat.cone", "Traffic cone", Kind.Hat, Rarity.Rare, Orange),
            I("hat.propeller", "Propeller cap", Kind.Hat, Rarity.Epic, Blue),
            I("hat.wizard", "Wizard hat", Kind.Hat, Rarity.Epic, new Color(0.3f, 0.15f, 0.6f)),
            I("hat.crown", "Crown", Kind.Hat, Rarity.Legendary, Gold),
            I("hat.halo", "Halo", Kind.Hat, Rarity.Legendary, new Color(1f, 0.95f, 0.6f)),
            I("hat.gear", "Golden gear", Kind.Hat, Rarity.Mythic, Gold),
            // build 191: more hats
            I("hat.chef", "Chef hat", Kind.Hat, Rarity.Common, new Color(0.95f, 0.95f, 0.93f)),
            I("hat.santa", "Santa hat", Kind.Hat, Rarity.Common, new Color(0.8f, 0.08f, 0.1f)),
            I("hat.cowboy", "Cowboy hat", Kind.Hat, Rarity.Rare, new Color(0.55f, 0.36f, 0.2f)),
            I("hat.viking", "Viking helmet", Kind.Hat, Rarity.Epic, new Color(0.55f, 0.57f, 0.6f)),
            I("hat.ufo", "Flying saucer", Kind.Hat, Rarity.Legendary, new Color(0.7f, 0.74f, 0.8f)),

            I("aura.white", "White aura", Kind.Aura, Rarity.Common, Color.white),
            I("aura.red", "Red aura", Kind.Aura, Rarity.Common, Red),
            I("aura.blue", "Blue aura", Kind.Aura, Rarity.Common, Blue),
            I("aura.green", "Green aura", Kind.Aura, Rarity.Rare, Green),
            I("aura.purple", "Purple aura", Kind.Aura, Rarity.Rare, Purple),
            I("aura.gold", "Gold aura", Kind.Aura, Rarity.Epic, Gold),
            I("aura.rainbow", "Rainbow aura", Kind.Aura, Rarity.Legendary, Color.white, true),
            I("aura.twin", "Twin rings", Kind.Aura, Rarity.Mythic, Color.white, true),
            // build 191
            I("aura.cyan", "Cyan aura", Kind.Aura, Rarity.Common, Cyan),
            I("aura.pink", "Pink aura", Kind.Aura, Rarity.Rare, new Color(1f, 0.35f, 0.75f)),
            I("aura.orange", "Orange aura", Kind.Aura, Rarity.Rare, Orange),
            I("aura.ice", "Ice aura", Kind.Aura, Rarity.Epic, new Color(0.7f, 0.92f, 1f)),

            I("trail.white", "White trail", Kind.Trail, Rarity.Common, Color.white),
            I("trail.red", "Red trail", Kind.Trail, Rarity.Common, Red),
            I("trail.blue", "Blue trail", Kind.Trail, Rarity.Common, Blue),
            I("trail.green", "Green trail", Kind.Trail, Rarity.Rare, Green),
            I("trail.gold", "Gold trail", Kind.Trail, Rarity.Epic, Gold),
            I("trail.rainbow", "Rainbow trail", Kind.Trail, Rarity.Legendary, Color.white, true),
            I("trail.comet", "Comet trail", Kind.Trail, Rarity.Mythic, Color.white, true),
            // build 191
            I("trail.purple", "Purple trail", Kind.Trail, Rarity.Common, Purple),
            I("trail.pink", "Pink trail", Kind.Trail, Rarity.Rare, new Color(1f, 0.35f, 0.75f)),
            I("trail.cyan", "Cyan trail", Kind.Trail, Rarity.Rare, Cyan),
            I("trail.fire", "Fire trail", Kind.Trail, Rarity.Epic, Orange),

            I("glow.cyan", "Cyan underglow", Kind.Glow, Rarity.Common, Cyan),
            I("glow.purple", "Purple underglow", Kind.Glow, Rarity.Rare, Purple),
            I("glow.orange", "Orange underglow", Kind.Glow, Rarity.Rare, Orange),
            I("glow.gold", "Gold underglow", Kind.Glow, Rarity.Epic, Gold),
            I("glow.rainbow", "Rainbow underglow", Kind.Glow, Rarity.Legendary, Color.white, true),
            // build 191
            I("glow.red", "Red underglow", Kind.Glow, Rarity.Common, Red),
            I("glow.green", "Green underglow", Kind.Glow, Rarity.Common, Green),
            I("glow.blue", "Blue underglow", Kind.Glow, Rarity.Rare, Blue),
            I("glow.pink", "Pink underglow", Kind.Glow, Rarity.Epic, new Color(1f, 0.3f, 0.75f)),

            // V2 (build 146): neon edges round every part of the robot
            I("neon.cyan", "Cyan neon", Kind.Neon, Rarity.Common, Cyan),
            I("neon.red", "Red neon", Kind.Neon, Rarity.Common, Red),
            I("neon.white", "White neon", Kind.Neon, Rarity.Common, new Color(0.85f, 0.9f, 1f)),
            I("neon.green", "Green neon", Kind.Neon, Rarity.Rare, Green),
            I("neon.pink", "Pink neon", Kind.Neon, Rarity.Rare, new Color(1f, 0.3f, 0.75f)),
            I("neon.gold", "Gold neon", Kind.Neon, Rarity.Epic, Gold),
            new Item { id = "neon.pulse", name = "Pulse neon", kind = Kind.Neon, rarity = Rarity.Epic, color = Purple, pulse = true },
            I("neon.rainbow", "Rainbow neon", Kind.Neon, Rarity.Legendary, Color.white, true),
            new Item { id = "neon.plasma", name = "Plasma", kind = Kind.Neon, rarity = Rarity.Mythic, color = Color.white, flow = true },
            // build 191
            I("neon.blue", "Blue neon", Kind.Neon, Rarity.Common, Blue),
            I("neon.orange", "Orange neon", Kind.Neon, Rarity.Rare, Orange),
            I("neon.purple", "Purple neon", Kind.Neon, Rarity.Rare, Purple),
            new Item { id = "neon.heartbeat", name = "Heartbeat neon", kind = Kind.Neon, rarity = Rarity.Epic, color = Red, pulse = true },

            // plastic finishes (on polycarbonate pieces; the plates when a robot has none)
            F("finish.stripes", "Racing stripes", Rarity.Common, 1, new Color(0.85f, 0.12f, 0.12f), new Color(0.9f, 0.9f, 0.9f), 1.2f),
            F("finish.ocean", "Ocean fade", Rarity.Common, 2, new Color(0.05f, 0.2f, 0.6f), new Color(0.1f, 0.85f, 0.8f)),
            F("finish.camo", "Camo", Rarity.Rare, 4, new Color(0.3f, 0.38f, 0.2f), new Color(0.16f, 0.13f, 0.08f)),
            F("finish.carbon", "Carbon fiber", Rarity.Rare, 3, new Color(0.06f, 0.06f, 0.07f), new Color(0.28f, 0.28f, 0.31f), 0.6f),
            F("finish.sunset", "Sunset fade", Rarity.Rare, 2, new Color(1f, 0.55f, 0.1f), new Color(0.55f, 0.1f, 0.6f)),
            F("finish.tiger", "Tiger", Rarity.Rare, 10, new Color(0.95f, 0.5f, 0.08f), new Color(0.05f, 0.04f, 0.03f), 0.9f),   // build 155
            // build 166: more fades and textures
            F("finish.fire", "Fire fade", Rarity.Common, 2, new Color(1f, 0.82f, 0.1f), new Color(0.8f, 0.05f, 0.04f)),
            F("finish.mint", "Mint fade", Rarity.Common, 2, new Color(0.6f, 1f, 0.8f), new Color(0.05f, 0.45f, 0.5f)),
            F("finish.wood", "Wood grain", Rarity.Common, 16, new Color(0.62f, 0.4f, 0.2f), new Color(0.35f, 0.2f, 0.09f)),
            F("finish.diamond", "Diamond plate", Rarity.Rare, 17, new Color(0.7f, 0.72f, 0.75f), Color.white),
            F("finish.split", "Two-tone", Rarity.Rare, 18, new Color(0.08f, 0.08f, 0.09f), new Color(0.95f, 0.75f, 0.1f)),
            F("finish.hex", "Hex grid", Rarity.Epic, 5, new Color(0.05f, 0.06f, 0.08f), new Color(0.1f, 0.9f, 1f), 0.8f),
            F("finish.marble", "Marble", Rarity.Epic, 9, new Color(0.92f, 0.92f, 0.9f), new Color(0.35f, 0.35f, 0.38f)),
            F("finish.zebra", "Zebra", Rarity.Epic, 10, new Color(0.9f, 0.9f, 0.88f), new Color(0.04f, 0.04f, 0.05f)),   // build 155
            F("finish.holo", "Holographic", Rarity.Legendary, 6, new Color(0.8f, 0.82f, 0.9f), Color.white),
            F("finish.galaxy", "Galaxy", Rarity.Legendary, 7, new Color(0.03f, 0.02f, 0.1f), new Color(0.55f, 0.2f, 0.9f)),
            F("finish.lava", "Lava", Rarity.Mythic, 8, new Color(0.08f, 0.05f, 0.05f), new Color(1f, 0.38f, 0.05f)),
            // build 182: more skins (Finish.shader patterns 19-28)
            F("finish.checker", "Checkered flag", Rarity.Common, 19, new Color(0.9f, 0.9f, 0.9f), new Color(0.05f, 0.05f, 0.06f)),
            F("finish.dots", "Polka dots", Rarity.Common, 23, new Color(0.78f, 0.1f, 0.14f), new Color(0.95f, 0.93f, 0.9f)),
            F("finish.digicamo", "Digital camo", Rarity.Common, 26, new Color(0.36f, 0.42f, 0.26f), new Color(0.14f, 0.16f, 0.1f)),
            F("finish.topo", "Topographic", Rarity.Rare, 21, new Color(0.12f, 0.2f, 0.16f), new Color(0.55f, 0.95f, 0.7f)),
            F("finish.snake", "Snakeskin", Rarity.Rare, 20, new Color(0.42f, 0.5f, 0.18f), new Color(0.08f, 0.1f, 0.04f)),
            F("finish.tiedye", "Tie-dye", Rarity.Rare, 25, new Color(1f, 0.3f, 0.55f), new Color(0.2f, 0.6f, 1f)),
            F("finish.circuit", "Circuit board", Rarity.Epic, 22, new Color(0.03f, 0.22f, 0.1f), new Color(0.35f, 1f, 0.55f)),
            F("finish.damascus", "Damascus steel", Rarity.Epic, 28, new Color(0.62f, 0.64f, 0.68f), new Color(0.2f, 0.21f, 0.24f)),
            F("finish.electric", "Electric", Rarity.Legendary, 27, new Color(0.04f, 0.05f, 0.12f), new Color(0.45f, 0.75f, 1f)),
            F("finish.aurora", "Aurora", Rarity.Mythic, 24, new Color(0.03f, 0.06f, 0.1f), new Color(0.25f, 1f, 0.7f)),
            // build 191: more skins (Finish.shader patterns 29-38)
            F("finish.plaid", "Plaid", Rarity.Common, 29, new Color(0.6f, 0.07f, 0.09f), new Color(0.06f, 0.12f, 0.08f)),
            F("finish.lowpoly", "Low poly", Rarity.Common, 32, new Color(0.1f, 0.3f, 0.7f), new Color(0.3f, 0.75f, 0.95f)),
            F("finish.chevron", "Chevrons", Rarity.Common, 38, new Color(0.95f, 0.75f, 0.1f), new Color(0.06f, 0.06f, 0.07f)),
            F("finish.pinkcamo", "Pink camo", Rarity.Common, 4, new Color(0.95f, 0.5f, 0.7f), new Color(0.55f, 0.12f, 0.35f)),
            F("finish.rust", "Rusted paint", Rarity.Rare, 34, new Color(0.15f, 0.4f, 0.55f), new Color(0.55f, 0.24f, 0.08f)),
            F("finish.leopard", "Leopard", Rarity.Rare, 30, new Color(0.85f, 0.62f, 0.3f), new Color(0.08f, 0.06f, 0.04f)),
            F("finish.scales", "Dragon scales", Rarity.Rare, 31, new Color(0.25f, 0.75f, 0.45f), new Color(0.03f, 0.18f, 0.12f)),
            F("finish.redcarbon", "Red carbon", Rarity.Rare, 3, new Color(0.12f, 0.02f, 0.03f), new Color(0.6f, 0.06f, 0.08f), 0.6f),
            F("finish.ripple", "Ripples", Rarity.Epic, 33, new Color(0.04f, 0.2f, 0.35f), new Color(0.45f, 0.85f, 1f)),
            F("finish.ice", "Cracked ice", Rarity.Epic, 37, new Color(0.75f, 0.88f, 0.95f), new Color(0.3f, 0.75f, 1f)),
            F("finish.neongrid", "Neon grid", Rarity.Legendary, 36, new Color(0.02f, 0.02f, 0.05f), new Color(1f, 0.25f, 0.85f)),
            F("finish.inferno", "Inferno", Rarity.Mythic, 35, new Color(0.05f, 0.02f, 0.02f), new Color(1f, 0.35f, 0.05f)),

            // build 166: the Color case's colors: ones no paint can give (the Color tool anodizes plain colors for free)
            C("color.flake.red", "Red metal flake", Rarity.Common, 11, new Color(0.62f, 0.05f, 0.07f), new Color(1f, 0.75f, 0.7f)),
            C("color.flake.blue", "Blue metal flake", Rarity.Common, 11, new Color(0.05f, 0.16f, 0.6f), new Color(0.7f, 0.85f, 1f)),
            C("color.flake.green", "Green metal flake", Rarity.Common, 11, new Color(0.04f, 0.4f, 0.12f), new Color(0.75f, 1f, 0.7f)),
            C("color.flake.purple", "Purple metal flake", Rarity.Common, 11, new Color(0.3f, 0.08f, 0.5f), new Color(0.9f, 0.75f, 1f)),
            C("color.flake.gunmetal", "Gunmetal flake", Rarity.Common, 11, new Color(0.16f, 0.17f, 0.19f), new Color(0.8f, 0.82f, 0.88f)),
            C("color.candy.red", "Candy apple red", Rarity.Common, 14, new Color(0.85f, 0.04f, 0.06f), new Color(1f, 0.4f, 0.35f)),
            C("color.candy.blue", "Candy blue", Rarity.Common, 14, new Color(0.06f, 0.25f, 0.95f), new Color(0.45f, 0.75f, 1f)),
            C("color.pearl.white", "Pearl white", Rarity.Common, 12, new Color(0.9f, 0.9f, 0.88f), new Color(0.75f, 0.8f, 1f)),
            C("color.brushed.gold", "Brushed gold", Rarity.Common, 13, new Color(0.85f, 0.65f, 0.25f), new Color(1f, 0.9f, 0.6f)),
            C("color.brushed.titanium", "Brushed titanium", Rarity.Common, 13, new Color(0.45f, 0.48f, 0.55f), new Color(0.8f, 0.85f, 0.95f)),
            C("color.chameleon.violet", "Chameleon violet", Rarity.Rare, 12, new Color(0.42f, 0.1f, 0.7f), new Color(0.1f, 0.85f, 0.45f)),
            C("color.chameleon.teal", "Chameleon teal", Rarity.Rare, 12, new Color(0.03f, 0.55f, 0.6f), new Color(0.95f, 0.7f, 0.1f)),
            C("color.pearl.pink", "Pink pearl", Rarity.Rare, 12, new Color(0.95f, 0.6f, 0.75f), new Color(0.65f, 0.8f, 1f)),
            C("color.glitter.black", "Black glitter", Rarity.Rare, 15, new Color(0.04f, 0.04f, 0.05f), Color.white),
            C("color.glitter.pink", "Pink glitter", Rarity.Rare, 15, new Color(0.85f, 0.3f, 0.6f), Color.white),
            C("color.brushed.rose", "Brushed rose gold", Rarity.Rare, 13, new Color(0.85f, 0.55f, 0.48f), new Color(1f, 0.85f, 0.8f)),
            // build 182
            C("color.flake.orange", "Orange metal flake", Rarity.Common, 11, new Color(0.85f, 0.32f, 0.04f), new Color(1f, 0.85f, 0.6f)),
            C("color.candy.purple", "Candy purple", Rarity.Common, 14, new Color(0.45f, 0.08f, 0.75f), new Color(0.85f, 0.5f, 1f)),
            C("color.brushed.copper", "Brushed copper", Rarity.Common, 13, new Color(0.72f, 0.38f, 0.2f), new Color(1f, 0.75f, 0.55f)),
            C("color.candy.green", "Candy green", Rarity.Common, 14, new Color(0.06f, 0.6f, 0.2f), new Color(0.55f, 1f, 0.5f)),
            C("color.chameleon.fire", "Chameleon fire", Rarity.Rare, 12, new Color(0.85f, 0.15f, 0.08f), new Color(1f, 0.85f, 0.1f)),
            C("color.glitter.blue", "Blue glitter", Rarity.Rare, 15, new Color(0.08f, 0.2f, 0.7f), Color.white),
            C("color.pearl.mint", "Mint pearl", Rarity.Rare, 12, new Color(0.6f, 0.92f, 0.8f), new Color(0.9f, 0.75f, 1f)),
            // build 191
            C("color.flake.gold", "Gold metal flake", Rarity.Common, 11, new Color(0.7f, 0.5f, 0.08f), new Color(1f, 0.92f, 0.6f)),
            C("color.candy.orange", "Candy orange", Rarity.Common, 14, new Color(0.95f, 0.35f, 0.03f), new Color(1f, 0.7f, 0.35f)),
            C("color.chameleon.ocean", "Chameleon ocean", Rarity.Rare, 12, new Color(0.05f, 0.25f, 0.7f), new Color(0.2f, 0.9f, 0.6f)),
            C("color.glitter.gold", "Gold glitter", Rarity.Rare, 15, new Color(0.6f, 0.42f, 0.06f), Color.white),

            // build 148: plain color skins (retired in build 166)
            R("color.red", "Red", Rarity.Common, new Color(0.78f, 0.08f, 0.1f)),
            R("color.blue", "Blue", Rarity.Common, new Color(0.08f, 0.25f, 0.8f)),
            R("color.green", "Green", Rarity.Common, new Color(0.1f, 0.6f, 0.2f)),
            R("color.yellow", "Yellow", Rarity.Common, new Color(0.95f, 0.8f, 0.1f)),
            R("color.orange", "Orange", Rarity.Common, new Color(0.95f, 0.42f, 0.05f)),
            R("color.purple", "Purple", Rarity.Common, new Color(0.45f, 0.15f, 0.7f)),
            R("color.white", "White", Rarity.Common, new Color(0.9f, 0.9f, 0.9f)),
            R("color.black", "Black", Rarity.Common, new Color(0.06f, 0.06f, 0.07f)),
            R("color.gray", "Gray", Rarity.Common, new Color(0.45f, 0.46f, 0.48f)),
            R("color.pink", "Pink", Rarity.Common, new Color(0.95f, 0.4f, 0.65f)),
            R("color.teal", "Teal", Rarity.Rare, new Color(0.05f, 0.6f, 0.6f)),
            R("color.lime", "Lime", Rarity.Rare, new Color(0.55f, 0.9f, 0.1f)),
            R("color.navy", "Navy", Rarity.Rare, new Color(0.04f, 0.08f, 0.3f)),
            R("color.maroon", "Maroon", Rarity.Rare, new Color(0.4f, 0.04f, 0.08f)),
            R("color.sky", "Sky blue", Rarity.Rare, new Color(0.35f, 0.7f, 1f)),
            R("color.gold", "Gold", Rarity.Rare, new Color(0.85f, 0.62f, 0.12f)),

            // name plates (over a license plate's faces; a banner over the robot when it has none)
            P("plate.classic", "Classic plate", Rarity.Common, 0, new Color(0.06f, 0.06f, 0.07f), Color.black, Color.white, new Color(0.5f, 0.5f, 0.55f)),
            P("plate.red", "Red alliance plate", Rarity.Common, 0, new Color(0.75f, 0.1f, 0.1f), Color.black, Color.white, new Color(1f, 0.85f, 0.85f)),
            P("plate.blue", "Blue alliance plate", Rarity.Common, 0, new Color(0.1f, 0.3f, 0.85f), Color.black, Color.white, new Color(0.85f, 0.9f, 1f)),
            P("plate.carbon", "Carbon plate", Rarity.Rare, 3, new Color(0.06f, 0.06f, 0.07f), new Color(0.28f, 0.28f, 0.31f), Color.white, new Color(0.7f, 0.7f, 0.75f)),
            P("plate.neon", "Neon sign", Rarity.Rare, 0, new Color(0.03f, 0.03f, 0.06f), Color.black, new Color(0.3f, 1f, 1f), Cyan, true),
            P("plate.flames", "Flames", Rarity.Epic, 2, new Color(1f, 0.85f, 0.1f), new Color(0.85f, 0.1f, 0.05f), Color.white, new Color(1f, 0.5f, 0.1f), true),
            P("plate.gold", "Gold plate", Rarity.Epic, 0, new Color(1f, 0.72f, 0.18f), Color.black, new Color(0.15f, 0.1f, 0.02f), new Color(1f, 0.9f, 0.55f), true),
            P("plate.holo", "Holo plate", Rarity.Legendary, 6, new Color(0.8f, 0.82f, 0.9f), Color.white, new Color(0.1f, 0.1f, 0.2f), Color.white, true),
            P("plate.rainbow", "Rainbow plate", Rarity.Legendary, 0, new Color(0.05f, 0.05f, 0.08f), Color.black, Color.white, Color.white, true, true),
            P("plate.galaxy", "Galaxy plate", Rarity.Mythic, 7, new Color(0.03f, 0.02f, 0.1f), new Color(0.55f, 0.2f, 0.9f), Color.white, new Color(0.75f, 0.5f, 1f), true, true),
            // build 191
            P("plate.junkyard", "Junkyard plate", Rarity.Common, 34, new Color(0.35f, 0.4f, 0.3f), new Color(0.5f, 0.22f, 0.08f), Color.white, new Color(0.45f, 0.42f, 0.38f)),
            P("plate.plaid", "Plaid plate", Rarity.Rare, 29, new Color(0.6f, 0.07f, 0.09f), new Color(0.06f, 0.12f, 0.08f), Color.white, new Color(0.95f, 0.85f, 0.6f)),
            P("plate.ice", "Ice plate", Rarity.Epic, 37, new Color(0.75f, 0.88f, 0.95f), new Color(0.3f, 0.75f, 1f), new Color(0.05f, 0.15f, 0.3f), Color.white, true),
            P("plate.grid", "Neon grid plate", Rarity.Legendary, 36, new Color(0.02f, 0.02f, 0.05f), new Color(1f, 0.25f, 0.85f), Color.white, new Color(1f, 0.4f, 0.9f), true),
            P("plate.inferno", "Inferno plate", Rarity.Mythic, 35, new Color(0.05f, 0.02f, 0.02f), new Color(1f, 0.35f, 0.05f), new Color(1f, 0.9f, 0.6f), new Color(1f, 0.5f, 0.1f), true),
            // build 150: charms, hung on the robot (PartCharms)
            I("charm.dice", "Dice", Kind.Charm, Rarity.Common, new Color(0.92f, 0.92f, 0.9f)),
            I("charm.gear", "Gold gear", Kind.Charm, Rarity.Common, new Color(1f, 0.78f, 0.15f)),
            I("charm.cone", "Traffic cone", Kind.Charm, Rarity.Common, new Color(1f, 0.45f, 0.1f)),
            I("charm.wheel", "Tiny wheel", Kind.Charm, Rarity.Rare, new Color(0.2f, 0.62f, 0.36f)),
            new Item { id = "charm.pin", name = "Mini pin", kind = Kind.Charm, rarity = Rarity.Rare, color = new Color(0.8f, 0.14f, 0.14f), color2 = new Color(1f, 0.84f, 0.1f) },
            I("charm.duck", "Rubber duck", Kind.Charm, Rarity.Epic, new Color(1f, 0.84f, 0.15f)),
            I("charm.trophy", "Trophy", Kind.Charm, Rarity.Legendary, new Color(1f, 0.74f, 0.2f)),
            I("charm.crystal", "Crystal", Kind.Charm, Rarity.Mythic, new Color(0.55f, 0.35f, 1f)),
            // build 182
            I("charm.donut", "Donut", Kind.Charm, Rarity.Common, new Color(1f, 0.55f, 0.75f)),
            I("charm.battery", "Battery", Kind.Charm, Rarity.Common, new Color(0.2f, 0.8f, 0.35f)),
            I("charm.cup", "Mini cup", Kind.Charm, Rarity.Rare, new Color(0.15f, 0.15f, 0.16f)),
            I("charm.bulb", "Light bulb", Kind.Charm, Rarity.Rare, new Color(1f, 0.9f, 0.45f)),
            I("charm.rocket", "Rocket", Kind.Charm, Rarity.Epic, new Color(0.92f, 0.92f, 0.95f)),
            I("charm.star", "Gold star", Kind.Charm, Rarity.Legendary, new Color(1f, 0.78f, 0.2f)),
            // build 191
            I("charm.mushroom", "Mushroom", Kind.Charm, Rarity.Common, new Color(0.85f, 0.12f, 0.12f)),
            I("charm.wrench", "Wrench", Kind.Charm, Rarity.Common, new Color(0.7f, 0.72f, 0.76f)),
            I("charm.ghost", "Ghost", Kind.Charm, Rarity.Rare, new Color(0.95f, 0.95f, 1f)),
            I("charm.planet", "Ringed planet", Kind.Charm, Rarity.Epic, new Color(0.95f, 0.6f, 0.3f)),

            // build 177: themes for the whole app (Interface/ThemeCatalog has their palettes; the rarer ones are animated)
            T("theme.slate", "Slate", Rarity.Common), T("theme.forest", "Forest", Rarity.Common), T("theme.crimson", "Crimson", Rarity.Common),
            T("theme.sand", "Sand", Rarity.Common),
            T("theme.ocean", "Deep ocean", Rarity.Rare), T("theme.grape", "Grape", Rarity.Rare), T("theme.red", "Red alliance", Rarity.Rare),
            T("theme.blue", "Blue alliance", Rarity.Rare), T("theme.mint", "Mint", Rarity.Rare),
            T("theme.aurora", "Aurora", Rarity.Epic), T("theme.synthwave", "Synthwave", Rarity.Epic), T("theme.circuit", "Circuit", Rarity.Epic),
            T("theme.nebula", "Nebula", Rarity.Legendary), T("theme.molten", "Molten", Rarity.Legendary),
            T("theme.prism", "Prism", Rarity.Mythic),
            // build 182: more themes (and four new animated backgrounds: code rain, city lights, snow, plasma)
            T("theme.charcoal", "Charcoal", Rarity.Common), T("theme.olive", "Olive", Rarity.Common), T("theme.cobalt", "Cobalt", Rarity.Common),
            T("theme.blossom", "Blossom", Rarity.Common),
            T("theme.sunset", "Sunset", Rarity.Rare), T("theme.coffee", "Coffee", Rarity.Rare), T("theme.lime", "Lime", Rarity.Rare),
            T("theme.glacier", "Glacier", Rarity.Rare),
            T("theme.matrix", "Code rain", Rarity.Epic), T("theme.citylights", "City lights", Rarity.Epic), T("theme.winter", "Winter", Rarity.Epic),
            T("theme.plasma", "Plasma", Rarity.Legendary), T("theme.deepspace", "Deep space", Rarity.Legendary),
            T("theme.gilded", "Gilded", Rarity.Mythic),
            // build 191
            T("theme.midnight", "Midnight", Rarity.Common), T("theme.peach", "Peach", Rarity.Common),
            T("theme.rose", "Rose", Rarity.Rare), T("theme.lagoon", "Lagoon", Rarity.Rare),
            T("theme.cyberpunk", "Cyberpunk", Rarity.Epic), T("theme.borealis", "Borealis", Rarity.Legendary),

            // build 177: profile pictures (a ring, a disc and a glyph: ProfileArt.Avatar; the rarer ones animate)
            A("avatar.gear", "Gear", Rarity.Common, "cog", "#8A94A6", "#2A303A", "#151A21", "#D6DCE6"),
            A("avatar.wrench", "Wrench", Rarity.Common, "wrench", "#F5A623", "#3A2A12", "#1E160A", "#FFD089"),
            A("avatar.leaf", "Leaf", Rarity.Common, "leaf", "#3DD68C", "#123A27", "#0A1F15", "#9BF0C6"),
            A("avatar.heart", "Heart", Rarity.Common, "heart", "#FF5C7A", "#3D1520", "#200A10", "#FFB3C1"),
            A("avatar.cat", "Cat", Rarity.Common, "cat", "#FFB03B", "#3A2A15", "#1F160A", "#FFE0A8"),
            A("avatar.dog", "Dog", Rarity.Common, "dog", "#C08A5A", "#36261A", "#1C140D", "#F0D3B5"),
            A("avatar.target", "Bullseye", Rarity.Rare, "target", "#E5343D", "#3A1014", "#1E080A", "#FFFFFF"),
            A("avatar.gamepad", "Gamepad", Rarity.Rare, "gamepad-2", "#7C5CFF", "#231A47", "#120D26", "#D2C6FF"),
            A("avatar.cpu", "Brain chip", Rarity.Rare, "cpu", "#19B6C9", "#0D3138", "#06191D", "#A6F1FA"),
            A("avatar.bird", "Bird", Rarity.Rare, "bird", "#5CC8FF", "#123247", "#091A26", "#D3F0FF"),
            A("avatar.music", "Music", Rarity.Rare, "music", "#FF7AC8", "#3D1530", "#200A19", "#FFD0EC"),
            A("avatar.rocket", "Rocket", Rarity.Epic, "rocket", "#FF7A1A", "#3B1A06", "#1C0C03", "#FFD36B", true),
            A("avatar.zap", "Lightning", Rarity.Epic, "zap", "#FFD23F", "#2E2608", "#171304", "#FFF2B3", true),
            A("avatar.ghost", "Ghost", Rarity.Epic, "ghost", "#B9C4FF", "#20244A", "#0F1126", "#FFFFFF", true),
            A("avatar.skull", "Skull", Rarity.Epic, "skull", "#E8E8E8", "#26262A", "#101012", "#FFFFFF", true),
            A("avatar.flame", "Flame", Rarity.Legendary, "flame", "#FF5A1F", "#4A1606", "#1F0802", "#FFC56B", true),
            A("avatar.atom", "Atom", Rarity.Legendary, "atom", "#36E0A0", "#0F3A2B", "#061A13", "#B8FFE3", true),
            A("avatar.crown", "Crown", Rarity.Legendary, "crown", "#FFC83D", "#3D2C08", "#1C1404", "#FFE9A3", true),
            A("avatar.gem", "Gem", Rarity.Mythic, "gem", "#FFFFFF", "#2A1650", "#0E0720", "#E3D4FF", true, true),
            A("avatar.trophy", "Champion", Rarity.Mythic, "trophy", "#FFD24A", "#3D2A05", "#140D01", "#FFF0B8", true, true),
            // build 182
            A("avatar.fish", "Fish", Rarity.Common, "fish", "#3FA9F5", "#0F2A3D", "#081620", "#BFE6FF"),
            A("avatar.mountain", "Mountain", Rarity.Common, "mountain", "#7FA37A", "#1F2B1E", "#10170F", "#D6EBD2"),
            A("avatar.anchor", "Anchor", Rarity.Common, "anchor", "#5B8DEF", "#16223D", "#0B1220", "#C9DAFF"),
            A("avatar.bot", "Robot", Rarity.Rare, "bot", "#19B6C9", "#0D2F36", "#06181C", "#B5F4FB"),
            A("avatar.puzzle", "Puzzle", Rarity.Rare, "puzzle", "#9B6BFF", "#251847", "#130C26", "#DCCBFF"),
            A("avatar.snowflake", "Snowflake", Rarity.Epic, "snowflake", "#9FD8FF", "#122638", "#08131D", "#FFFFFF", true),
            A("avatar.swords", "Swords", Rarity.Epic, "swords", "#E5484D", "#3A1214", "#1C090A", "#FFC9CB", true),
            A("avatar.moon", "Night owl", Rarity.Legendary, "moon-star", "#B9A4FF", "#1E1640", "#0C0920", "#F1EBFF", true),
            // build 191
            A("avatar.star", "Star", Rarity.Common, "star", "#FFC83D", "#3A2C0A", "#1C1505", "#FFE9A3"),
            A("avatar.sun", "Sun", Rarity.Common, "sun", "#FF9F1C", "#3D2306", "#1E1103", "#FFD9A3"),
            A("avatar.bug", "Bug", Rarity.Common, "bug", "#5CC86E", "#16301B", "#0B180E", "#C8F5D0"),
            A("avatar.shield", "Shield", Rarity.Rare, "shield", "#5B8DEF", "#16223D", "#0B1220", "#D6E2FF"),
            A("avatar.hammer", "Hammer", Rarity.Rare, "hammer", "#C9A47A", "#33281C", "#1A140E", "#F3E3CF"),
            A("avatar.magnet", "Magnet", Rarity.Epic, "magnet", "#E5484D", "#3A1214", "#1C090A", "#FFFFFF", true),
            A("avatar.infinity", "Infinity", Rarity.Legendary, "infinity", "#36E0E0", "#0F3238", "#06181C", "#C8FFFF", true, true),

            // build 177: profile backgrounds (the Profile page's header and the home menu's picture: ProfileArt.Banner)
            B("banner.steel", "Brushed steel", Rarity.Common, 0, "#3B4250", "#1A1E25"),
            B("banner.dusk", "Dusk", Rarity.Common, 0, "#3A2B5C", "#E06A4E"),
            B("banner.stripes", "Hazard stripes", Rarity.Common, 1, "#F5B83D", "#1A1A1A"),
            B("banner.field", "Field tiles", Rarity.Common, 5, "#2B2F36", "#3B414B"),
            B("banner.dots", "Polka", Rarity.Rare, 2, "#0080D6", "#0B2D4A"),
            B("banner.waves", "Waves", Rarity.Rare, 3, "#19B6C9", "#0B2540"),
            B("banner.hex", "Hex plating", Rarity.Rare, 6, "#5A6372", "#20252D"),
            B("banner.red", "Red alliance", Rarity.Rare, 1, "#E5343D", "#5A0D12"),
            B("banner.blue", "Blue alliance", Rarity.Rare, 1, "#2F7BFF", "#0D225A"),
            B("banner.stars", "Starfield", Rarity.Epic, 4, "#2A1F5C", "#05040F", true),
            B("banner.sunset", "Synth sunset", Rarity.Epic, 3, "#FF3EA5", "#2A0F45", true),
            B("banner.aurora", "Northern lights", Rarity.Legendary, 3, "#36E0A0", "#0A1A2A", true),
            B("banner.lava", "Lava", Rarity.Legendary, 2, "#FF7A1A", "#3A0A04", true),
            B("banner.prism", "Prism", Rarity.Mythic, 3, "#7C5CFF", "#0F0F14", true, true),
            // build 182
            B("banner.mint", "Mint stripes", Rarity.Common, 1, "#3DD68C", "#0F2A1E"),
            B("banner.blueprint", "Blueprint", Rarity.Common, 5, "#2F6FD6", "#0E2550"),
            B("banner.candy", "Candy", Rarity.Rare, 2, "#FF7AC8", "#3D1530"),
            B("banner.ocean", "Deep sea", Rarity.Rare, 3, "#0E8FA8", "#061A24"),
            B("banner.honey", "Honeycomb", Rarity.Epic, 6, "#F5B83D", "#2E2008", true),
            B("banner.galaxy", "Galaxy", Rarity.Legendary, 4, "#B57BFF", "#0A0718", true),
            // build 191
            B("banner.forest", "Forest", Rarity.Common, 0, "#1F5A3A", "#0B1F14"),
            B("banner.peach", "Peach stripes", Rarity.Common, 1, "#FF9F7A", "#3D1A10"),
            B("banner.circuit", "Circuit grid", Rarity.Rare, 5, "#2EE66B", "#06110B"),
            B("banner.ember", "Embers", Rarity.Epic, 2, "#FF5A1F", "#1F0802", true),
            B("banner.nebula", "Nebula", Rarity.Legendary, 4, "#FF4FA3", "#0C0A19", true),
        };

        // ------------------------------------------------------------------ stat trackers (build 182)

        /// <summary>V2 (build 182, the owner's ask): now and then a charm from a case is a stat tracker copy: it keeps one
        /// stat, chosen at random when it was won (Locker.js TRACKER_STATS), counted while it hangs on the player's robot
        /// (StatTrackers counts, Locker.js "track" keeps the number) and shown on a little tag beside the charm.</summary>
        public class Tracker {
            public string id, charm, stat;
            public long n;
        }

        public static List<Tracker> Trackers { get; private set; } = LoadTrackers();
        private const string TrackersKey = "V2.Cosmetics.Trackers";
        private static List<Tracker> LoadTrackers() {
            try { return JsonConvert.DeserializeObject<List<Tracker>>(PlayerPrefs.GetString(TrackersKey, "[]")) ?? new List<Tracker>(); }
            catch { return new List<Tracker>(); }
        }
        public static Tracker FindTracker(string id) => string.IsNullOrEmpty(id) ? null : Trackers.FirstOrDefault(t => t.id == id);
        public static IEnumerable<Tracker> TrackersOf(string charm) => Trackers.Where(t => t.charm == charm);

        /// <summary>The stats a tracker can keep (the same keys as Locker.js), and how each reads.</summary>
        public static readonly (string key, string name)[] TrackerStats = {
            ("points", "Points scored"), ("matches", "Matches played"), ("wins", "Wins"), ("runs", "Skills runs"),
            ("inches", "Inches driven"), ("parts", "Parts placed"),
        };
        public static string StatName(string key) => TrackerStats.FirstOrDefault(s => s.key == key).name ?? key;

        public static Item Find(string id) => string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(i => i.id == id);
        // build 166: retired items only show for players who have some
        // build 170: not even then (parts are painted any plain color with the Color tool; parts already wearing one keep it)
        public static IEnumerable<Item> Of(Kind kind) => All.Where(i => i.kind == kind && !i.retired);
        public static IEnumerable<Item> In(Case box) {
            // V2 (build 157): a crate holds what its slots can give (the Workbench crate has no hats or charms)
            if (box.IsCrate) return Enumerable.Range(0, box.slotKinds.Length).SelectMany(s => InSlot(box, s)).Distinct();
            if (box.id == "color") return All.Where(i => IsColor(i) && !i.retired);
            if (box.id == "finish") return All.Where(i => i.kind == Kind.Finish && !IsColor(i));
            return All.Where(i => !i.retired && (box.kinds == null || box.kinds.Contains(i.kind)));
        }

        /// <summary>V2 (build 148): skins (patterns and plain colors) go on a part's areas and are counted, not worn.</summary>
        public static bool IsSkin(Item item) => item != null && item.kind == Kind.Finish;
        /// <summary>A plain color (pattern 0): drawn as the part's own material in that color.</summary>
        public static bool IsPlainColor(Item item) => item != null && item.id.StartsWith("color.") && item.pattern == 0;
        /// <summary>V2 (build 166): one of the Color case's family ("color." ids: given in bulk, crates' color slots).</summary>
        public static bool IsColor(Item item) => item != null && item.id.StartsWith("color.");

        /// <summary>The items one crate slot can give (as Locker.js: kinds by id prefix).</summary>
        public static IEnumerable<Item> InSlot(Case box, int slot) {
            if (!box.IsCrate) return In(box);
            var kinds = box.slotKinds[slot];
            if (kinds == null) return All.Where(i => !i.retired);
            return slot < 2 ? All.Where(i => IsColor(i) && !i.retired) : All.Where(i => i.kind == Kind.Finish && !IsColor(i));
        }

        public static string KindName(Kind k) => k switch {
            Kind.Hat => "Hat", Kind.Aura => "Aura", Kind.Trail => "Trail", Kind.Glow => "Underglow", Kind.Neon => "Neon", Kind.Finish => "Skin", Kind.Charm => "Charm", Kind.Theme => "Theme", Kind.Avatar => "Profile picture", Kind.Banner => "Profile background", _ => "Name plate" };
        public static string KindNames(Kind k) => k switch {
            Kind.Hat => "Hats", Kind.Aura => "Auras", Kind.Trail => "Trails", Kind.Glow => "Glows", Kind.Neon => "Neon", Kind.Finish => "Skins", Kind.Charm => "Charms", Kind.Theme => "Themes", Kind.Avatar => "Pictures", Kind.Banner => "Backgrounds", _ => "Plates" };

        public static Color RarityColor(Rarity r) => r switch {
            Rarity.Common => new Color(0.62f, 0.66f, 0.72f),
            Rarity.Rare => new Color(0.25f, 0.55f, 1f),
            Rarity.Epic => new Color(0.68f, 0.35f, 1f),
            Rarity.Legendary => new Color(1f, 0.68f, 0.15f),
            _ => new Color(1f, 0.3f, 0.45f),
        };

        // ------------------------------------------------------------------ what the player has

        private const string OwnedKey = "V2.Cosmetics.Owned", LoadoutKey = "V2.Cosmetics.Loadout", GearsKey = "V2.Cosmetics.Gears";

        /// <summary>Items the player owns (last known from the server; kept for when it can't be reached).</summary>
        public static HashSet<string> Owned { get; private set; } = new(PlayerPrefs.GetString(OwnedKey, "").Split(',').Where(s => s.Length > 0));
        public static int Gears { get; private set; } = PlayerPrefs.GetInt(GearsKey, 0);
        /// <summary>V2 (build 148): how many of each skin the player has (one skin colors one area of one part).</summary>
        public static Dictionary<string, int> Counts { get; private set; } = LoadCounts();
        private const string CountsKey = "V2.Cosmetics.Counts";
        private static Dictionary<string, int> LoadCounts() {
            try { return JsonConvert.DeserializeObject<Dictionary<string, int>>(PlayerPrefs.GetString(CountsKey, "{}")) ?? new Dictionary<string, int>(); }
            catch { return new Dictionary<string, int>(); }
        }
        public static int CountOf(string id) => Counts.TryGetValue(id, out var n) ? n : Owned.Contains(id) ? 1 : 0;
        public static bool Loaded { get; private set; }
        public static event Action Changed;

        /// <summary>What the player wears: one item id per kind (owned items only).</summary>
        public static string Loadout {
            get => string.Join(",", PlayerPrefs.GetString(LoadoutKey, "").Split(',').Where(id => Owned.Contains(id) && Find(id) != null && !IsSkin(Find(id))));
            private set => PlayerPrefs.SetString(LoadoutKey, value);
        }

        public static Item Equipped(Kind kind) => Parse(Loadout).FirstOrDefault(i => i.kind == kind);

        /// <summary>Puts an item on (taking off the one of its kind), or takes it off when it's on.</summary>
        public static void Toggle(Item item) {
            if (item == null || !Owned.Contains(item.id) || IsSkin(item) || item.kind == Kind.Charm) return;
            var list = Parse(Loadout).ToList();
            var on = list.Any(i => i.id == item.id);
            list.RemoveAll(i => i.kind == item.kind);
            if (!on) list.Add(item);
            Loadout = string.Join(",", list.Select(i => i.id));
            PlayerPrefs.Save();
            Builds.ActionLog.Write("online", "loadout " + Loadout);
            Changed?.Invoke();
        }

        /// <summary>A loadout's items (unknown ids left out: a newer version's).</summary>
        public static IEnumerable<Item> Parse(string loadout) =>
            (loadout ?? "").Split(',').Select(s => Find(s.Trim())).Where(i => i != null).GroupBy(i => i.kind).Select(g => g.First());

        private static void Store(JObject result) {
            if (result == null) return;
            if (result.TryGetValue("gears", out var g)) Gears = g.Value<int>();
            if (result.TryGetValue("owned", out var o) && o is JArray list) Owned = new HashSet<string>(list.Select(x => x.ToString()));
            if (result.TryGetValue("counts", out var c) && c is JObject counts) Counts = counts.Properties().ToDictionary(x => x.Name, x => x.Value.Value<int>());
            if (result.TryGetValue("trackers", out var tr) && tr is JArray trackers) {   // build 182
                Trackers = trackers.OfType<JObject>().Select(t => new Tracker { id = t.Value<string>("id"), charm = t.Value<string>("charm"), stat = t.Value<string>("stat"),
                                                                                n = t.Value<long?>("n") ?? 0 }).Where(t => !string.IsNullOrEmpty(t.id)).ToList();
                PlayerPrefs.SetString(TrackersKey, JsonConvert.SerializeObject(Trackers));
            }
            StoreSolo(result);   // build 219
            StoreTogether(result);   // build 220
            PlayerPrefs.SetString(OwnedKey, string.Join(",", Owned));
            PlayerPrefs.SetString(CountsKey, JsonConvert.SerializeObject(Counts));
            PlayerPrefs.SetInt(GearsKey, Gears);
            Loaded = true;
            Changed?.Invoke();
        }

        /// <summary>The player's Gears and items from the server (null: it couldn't be reached).</summary>
        public static async Task<string> Refresh() {
            RefreshedAt = Time.realtimeSinceStartup;
            if (!await OnlineServices.Start()) return OnlineServices.Problem ?? "Not connected";
            try {
                var json = await CloudCodeService.Instance.CallEndpointAsync("Locker", new Dictionary<string, object> { { "action", "get" } });
                Store(JsonConvert.DeserializeObject<JObject>(json));
                return null;
            }
            catch (Exception e) {
                Debug.LogWarning("[Online] locker: " + e.Message);
                return "The locker couldn't be reached";
            }
        }

        public class Opened {
            public Item item;
            public bool duplicate;
            public int refund;
            public int count = 1;        // build 148: skins come several at a time
            public string problem;
            public List<Opened> items;   // build 148: a crate's items (the first is `item`)
            public Tracker tracker;      // build 182: the charm came as a stat tracker
        }

        /// <summary>Opens a case (the server takes its price and rolls the item).</summary>
        public static async Task<Opened> Open(Case box) {
            if (!await OnlineServices.Start()) return new Opened { problem = OnlineServices.Problem ?? "Not connected" };
            try {
                var json = await CloudCodeService.Instance.CallEndpointAsync("Locker", new Dictionary<string, object> { { "action", "open" }, { "box", box.id } });
                var result = JsonConvert.DeserializeObject<JObject>(json);
                if (result == null) return new Opened { problem = "No answer from the server" };
                if (result.TryGetValue("error", out var error)) {
                    Store(result);
                    return new Opened { problem = error.ToString() };
                }
                Store(result);
                var item = Find(result.Value<string>("item"));
                Builds.ActionLog.Write("online", "case " + box.id + ": " + result.Value<string>("item") + (result.Value<bool>("duplicate") ? " (duplicate)" : ""));
                var opened = new Opened { item = item, duplicate = result.Value<bool>("duplicate"), refund = result.Value<int>("refund"),
                                          count = Math.Max(1, result.Value<int?>("count") ?? 1), tracker = TrackerIn(result),
                                          problem = item == null ? "That item needs a newer version of Protobot" : null };
                if (result.TryGetValue("items", out var many) && many is JArray got)
                    opened.items = got.OfType<JObject>().Select(g => new Opened { item = Find(g.Value<string>("item")), duplicate = g.Value<bool>("duplicate"),
                                                                                    refund = g.Value<int>("refund"), count = Math.Max(1, g.Value<int?>("count") ?? 1),
                                                                                    tracker = TrackerIn(g) })
                                      .Where(g => g.item != null).ToList();
                return opened;
            }
            catch (Exception e) {
                Debug.LogWarning("[Online] case: " + e.Message);
                return new Opened { problem = "The case couldn't be opened: " + e.Message };
            }
        }

        private static Tracker TrackerIn(JObject result) {
            if (!(result.GetValue("tracker") is JObject t)) return null;
            return FindTracker(t.Value<string>("id")) ?? new Tracker { id = t.Value<string>("id"), charm = result.Value<string>("item"), stat = t.Value<string>("stat") };
        }

        /// <summary>V2 (build 182): adds counted stats to the player's trackers (Locker.js "track"); true when the server
        /// took them.</summary>
        public static async Task<bool> Track(Dictionary<string, long> adds) {
            if (adds == null || adds.Count == 0) return true;
            if (!await OnlineServices.Start()) return false;
            try {
                var json = await CloudCodeService.Instance.CallEndpointAsync("Locker", new Dictionary<string, object> {
                    { "action", "track" }, { "adds", JsonConvert.SerializeObject(adds) } });
                var result = JsonConvert.DeserializeObject<JObject>(json);
                if (result == null || result.ContainsKey("error")) return false;
                Store(result);
                return true;
            }
            catch (Exception e) {
                Debug.LogWarning("[Online] trackers: " + e.Message);
                return false;
            }
        }

        /// <summary>Gears a match or skills run just paid (from RecordMatch / SubmitSkillsRun's answer).</summary>
        public static int Earned(JObject gears, bool announce) {
            if (gears == null) return 0;
            var earned = gears.Value<int>("earned");
            // V2 (build 170): a guest earns none (the server says guest; its Gears count isn't sent)
            if (gears.Value<bool?>("guest") == true) {
                if (announce) Interface.Interface.Say("Make a free account (Multiplayer > Profile) to earn Gears", false);
                return 0;
            }
            Gears = gears.Value<int>("gears");
            PlayerPrefs.SetInt(GearsKey, Gears);
            StoreSolo(gears);   // build 219
            StoreTogether(gears);   // build 220
            Changed?.Invoke();
            // V2 (build 220): and the daily quests the match finished
            var quests = (gears["quests"] as JArray)?.Count ?? 0;
            if (announce && earned > 0) Interface.Interface.Announce("+" + earned + " Gears"
                + (quests == 0 ? "" : quests == 1 ? " with a daily quest" : " with " + quests + " daily quests") + " (" + Gears + " in your Locker)");
            // V2 (build 155): the same players pay Gears 3 times a day (RecordMatch.js REPEAT_CAP)
            else if (announce && gears.Value<bool?>("repeat") == true) Interface.Interface.Say("No Gears this time: matches with the same players pay Gears 3 times a day", false);
            return earned;
        }

        // ------------------------------------------------------------------ Gears alone (V2, build 219, issue #62)

        /// <summary>What a player on their own has earned today (Locker.js / SubmitSkillsRun.js "solo"): the daily goals a
        /// skills run can meet, the runs that paid and the time in Protobot.</summary>
        public class SoloDay {
            public class Goal { public string id; public int gears; public bool done; }
            public string day;
            public List<Goal> goals = new();
            public int runs, runsMost, runGears, earned, cap, played, playedMost;
        }

        private static SoloDay solo;
        private static string soloPlayer;
        /// <summary>When the server was last asked for the Locker (realtimeSinceStartup).</summary>
        public static float RefreshedAt { get; private set; } = float.NegativeInfinity;

        /// <summary>Today so far; null when the server hasn't said (not asked yet, or scripts from before the goals), so
        /// goals are only shown while they pay. A new day (UTC, as the server counts) starts them over.</summary>
        public static SoloDay Solo {
            get {
                if (solo == null || soloPlayer != OnlineServices.PlayerId) return null;
                var today = DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                if (solo.day != today) {
                    solo.day = today;
                    solo.runs = solo.earned = solo.played = 0;
                    foreach (var g in solo.goals) g.done = false;
                }
                return solo;
            }
        }

        private static void StoreSolo(JObject result) {
            if (!(result.GetValue("solo") is JObject told)) return;
            try {
                var now = told.ToObject<SoloDay>();
                if (now?.goals == null || now.goals.Count == 0) return;
                now.goals.RemoveAll(g => g == null || GoalName(g.id) == null);   // (a newer version's goal)
                if (now.playedMost == 0 && Solo != null) {   // a run's answer leaves the time out
                    now.played = solo.played;
                    now.playedMost = solo.playedMost;
                }
                solo = now;
                soloPlayer = OnlineServices.PlayerId;
            }
            catch (Exception e) { Debug.LogWarning("[Online] solo goals: " + e.Message); }
        }

        public static string GoalName(string id) => id switch {
            "score" => "Score points in a skills run",
            "program" => "Score points with your robot's program",
            "best" => "Beat your best skills score",
            _ => null,
        };
        public static string GoalAbout(string id) => id switch {
            "score" => "Driver Skills or Programming Skills, any score above 0.",
            "program" => "One Programming Skills run where the code does the driving.",
            "best" => "Driver and Programming Skills each have their own best. Your first run sets it.",
            _ => "",
        };

        // ------------------------------------------------------------------ daily quests with others (V2, build 220)

        /// <summary>Today's quests for online matches (Locker.js / RecordMatch.js "together").</summary>
        public class QuestDay {
            public class Quest { public string id; public int gears, need, have; public bool done; }
            public string day;
            public List<Quest> quests = new();
        }

        private static QuestDay together;
        private static string togetherPlayer;

        /// <summary>Null when the server hasn't said (not asked yet, or scripts from before the quests). A new day (UTC, as
        /// the server counts) starts them over.</summary>
        public static QuestDay Together {
            get {
                if (together == null || togetherPlayer != OnlineServices.PlayerId) return null;
                var today = DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                if (together.day != today) {
                    together.day = today;
                    foreach (var q in together.quests) { q.done = false; q.have = 0; }
                }
                return together;
            }
        }

        private static void StoreTogether(JObject result) {
            if (!(result.GetValue("together") is JObject told)) return;
            try {
                var now = told.ToObject<QuestDay>();
                if (now?.quests == null) return;
                now.quests.RemoveAll(q => q == null || QuestName(q.id) == null);   // (a newer version's quest)
                together = now.quests.Count > 0 ? now : null;
                togetherPlayer = OnlineServices.PlayerId;
            }
            catch (Exception e) { Debug.LogWarning("[Online] quests: " + e.Message); }
        }

        public static string QuestName(string id) => id switch {
            "match" => "Play an online match",
            "three" => "Play 3 online matches",
            _ => null,
        };
        public static string QuestAbout(string id) => id switch {
            "match" => "Any match with at least one other player. Win or lose.",
            "three" => "The same friends are fine. Win or lose.",
            _ => "",
        };

        /// <summary>How Gears are earned, in a sentence or two (tooltips).</summary>
        public static string HowToEarn => "Earned by playing, alone or online: 15 a skills run (10 runs a day), "
            + (Solo != null ? "daily goals, " : "") + "10 for every 5 minutes in Protobot (up to 120 a day), 25 a match, 25 more for a win and "
            + "50 for your first match of the day. They can't be bought.";

        // ------------------------------------------------------------------ models

        private static readonly Dictionary<string, Mesh> meshes = new();
        private static Material glow;
        private static readonly Dictionary<string, Material> materials = new();

        /// <summary>The additive glow material for an item (Resources/Cosmetics/Glow, Protobot/Glow).</summary>
        public static Material GlowFor(Item item, float pulse = 0f, int mode = 0, float intensity = 1.2f) {
            var key = item.id + "|" + pulse + "|" + mode + "|" + intensity;
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            if (glow == null) glow = Resources.Load<Material>("Cosmetics/Glow");
            if (glow == null) {
                var shader = Shader.Find("Protobot/Glow");
                if (shader == null) return null;
                glow = new Material(shader);
            }
            m = new Material(glow) { name = "Glow " + item.id };
            m.SetColor("_Color", item.color);
            m.SetFloat("_Rainbow", item.rainbow ? 1f : 0f);
            m.SetFloat("_Pulse", pulse);
            m.SetFloat("_Mode", mode);
            m.SetFloat("_Intensity", intensity);
            materials[key] = m;
            return m;
        }

        /// <summary>V2 (build 146): neon edges (Shaders/Neon.shader through Resources/Cosmetics/Neon).</summary>
        public static Material NeonFor(Item item, float intensity = 1.6f) {
            var key = "neon|" + item.id + "|" + intensity;
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            var source = Resources.Load<Material>("Cosmetics/Neon");
            if (source == null) { var shader = Shader.Find("Protobot/Neon"); if (shader == null) return null; source = new Material(shader); }
            m = new Material(source) { name = "Neon " + item.id };
            m.SetColor("_Color", item.color);
            m.SetFloat("_Intensity", intensity);
            m.SetFloat("_Rainbow", item.rainbow ? 1f : 0f);
            m.SetFloat("_Pulse", item.pulse ? 3f : 0f);
            m.SetFloat("_Flow", item.flow ? 1f : 0f);
            materials[key] = m;
            return m;
        }

        /// <summary>V2 (build 146): a finish or a name plate's back (Shaders/Finish.shader through Resources/Cosmetics/Finish).
        /// The part's box goes in per renderer (<see cref="FitFinish"/>).</summary>
        public static Material FinishFor(Item item) => FinishFor(item.id, item.pattern, item.color, item.color2, item.scale);

        public static Material FinishFor(string id, int pattern, Color a, Color b, float scale = 1f) {
            var key = "finish|" + id;
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            var source = Resources.Load<Material>("Cosmetics/Finish");
            if (source == null) { var shader = Shader.Find("Protobot/Finish"); if (shader == null) return null; source = new Material(shader); }
            m = new Material(source) { name = "Finish " + id };
            m.SetColor("_ColorA", a);
            m.SetColor("_ColorB", b);
            m.SetFloat("_Pattern", pattern);
            m.SetFloat("_Scale", scale);
            materials[key] = m;
            return m;
        }

        /// <summary>Tells a finish drawn on this renderer its mesh's box and how many inches an object unit is.</summary>
        public static void FitFinish(Renderer renderer, Mesh mesh, Vector3 lossyScale) {
            if (renderer == null || mesh == null) return;
            var b = mesh.bounds;
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetVector("_BoundsMin", b.min);
            block.SetVector("_BoundsMax", b.max);
            block.SetFloat("_Unit", Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z), 1e-4f));
            renderer.SetPropertyBlock(block);
        }

        /// <summary>A plain lit material for hats.</summary>
        public static Material Lit(Color color, float metallic = 0f, float smooth = 0.35f, float glow = 0f) {
            var key = "lit|" + ColorUtility.ToHtmlStringRGB(color) + "|" + metallic + "|" + smooth + "|" + glow;
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Hat" };
            m.SetColor("_BaseColor", color);
            m.color = color;
            m.SetFloat("_Metallic", Mathf.Min(metallic, 0.35f));   // (the app has no reflections to show: full metal draws black)
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Cull", 0f);   // both sides (crowns and blades are open shapes)
            if (glow > 0f) {   // lights itself (the halo)
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * glow);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            materials[key] = m;
            return m;
        }

        /// <summary>A hat's model (bottom middle at the origin, up +y, about 4" across), with its parts named for
        /// what moves ("Spin": propeller blades and the gear turn).</summary>
        public static GameObject MakeHat(Item item) {
            var root = new GameObject("Hat " + item.id);
            void Part(Mesh mesh, Material mat, Vector3 at, string name = "Part", Quaternion? turn = null) {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = at;
                go.transform.localRotation = turn ?? Quaternion.identity;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            var c = item.color;
            switch (item.id) {
                case "hat.party.red":
                case "hat.party.blue":
                    Part(Cached("cone", () => Lathe(new[] { (1.6f, 0f), (0f, 4.2f) }, 32)), Lit(c), Vector3.zero);
                    Part(Cached("pompom", () => Sphere(0.45f)), Lit(Color.white), new Vector3(0f, 4.25f, 0f));
                    Part(Cached("partyband", () => Torus(1.35f, 0.12f)), Lit(new Color(1f, 0.9f, 0.3f)), new Vector3(0f, 0.6f, 0f));
                    break;
                case "hat.beanie":
                    Part(Cached("dome", () => Lathe(Dome(2f, 2f), 32)), Lit(c, 0f, 0.1f), Vector3.zero);
                    Part(Cached("beaniecuff", () => Lathe(new[] { (2.1f, 0f), (2.1f, 0.7f), (0f, 0.7f) }, 32)), Lit(c * 0.8f, 0f, 0.1f), Vector3.zero);
                    Part(Cached("pompom", () => Sphere(0.45f)), Lit(Color.white, 0f, 0.05f), new Vector3(0f, 2.1f, 0f));
                    break;
                case "hat.tophat":
                    Part(Cached("tophat", () => Lathe(new[] { (2.6f, 0f), (2.6f, 0.15f), (1.5f, 0.15f), (1.6f, 3.6f), (0f, 3.6f) }, 40)), Lit(c, 0f, 0.6f), Vector3.zero);
                    Part(Cached("topband", () => Lathe(new[] { (1.53f, 0.2f), (1.55f, 0.75f) }, 40)), Lit(new Color(0.7f, 0.1f, 0.1f)), Vector3.zero);
                    break;
                case "hat.cone":
                    Part(Cached("trafficcone", () => Lathe(new[] { (1.9f, 0f), (1.9f, 0.25f), (1.2f, 0.25f), (0.25f, 4.6f), (0f, 4.6f) }, 32)), Lit(c, 0f, 0.5f), Vector3.zero);
                    Part(Cached("conestripe", () => Lathe(new[] { (0.83f, 1.8f), (0.6f, 2.7f) }, 32)), Lit(Color.white, 0f, 0.5f), Vector3.zero);
                    break;
                case "hat.propeller":
                    Part(Cached("dome", () => Lathe(Dome(2f, 2f), 32)), Lit(c), Vector3.zero);
                    Part(Cached("stalk", () => Lathe(new[] { (0.12f, 0f), (0.12f, 0.6f), (0f, 0.6f) }, 12)), Lit(Color.gray, 0.8f, 0.6f), new Vector3(0f, 1.95f, 0f));
                    Part(Cached("blades", () => Blades(2.4f, 0.45f, 0.06f)), Lit(new Color(1f, 0.25f, 0.2f)), new Vector3(0f, 2.55f, 0f), "Spin");
                    break;
                case "hat.wizard":
                    Part(Cached("wizard", () => Lathe(new[] { (2.8f, 0f), (2.8f, 0.12f), (1.5f, 0.12f), (0.9f, 2.5f), (0.35f, 4.4f), (0f, 5.6f) }, 32)), Lit(c, 0f, 0.2f), Vector3.zero);
                    Part(Cached("wizardband", () => Torus(1.42f, 0.14f)), Lit(Gold, 0.9f, 0.7f), new Vector3(0f, 0.4f, 0f));
                    break;
                case "hat.crown":
                    Part(Cached("crown", () => Crown(1.8f, 1.2f, 7)), Lit(c, 1f, 0.75f), Vector3.zero);
                    Part(Cached("gem", () => Sphere(0.28f)), Lit(new Color(0.85f, 0.1f, 0.2f), 0f, 0.9f), new Vector3(0f, 0.6f, -1.8f));
                    break;
                case "hat.halo":
                    Part(Cached("halo", () => Torus(1.8f, 0.2f)), Lit(c, 0.2f, 0.5f, 0.8f), new Vector3(0f, 1.2f, 0f));
                    break;
                case "hat.gear":
                    Part(Cached("gear", () => GearMesh(2.2f, 1.75f, 12, 0.6f, 0.6f)), Lit(c, 1f, 0.8f), new Vector3(0f, 2.6f, 0f), "Spin");
                    break;
                // V2 (build 191)
                case "hat.chef":
                    Part(Cached("chefband", () => Lathe(new[] { (1.7f, 0f), (1.75f, 1.2f), (0f, 1.2f) }, 32)), Lit(c, 0f, 0.15f), Vector3.zero);
                    Part(Cached("chefpuff", () => Lathe(new[] { (0f, 0f), (1.9f, 0.2f), (2.4f, 0.9f), (2.3f, 1.6f), (1.6f, 2.1f), (0f, 2.25f) }, 32)), Lit(c, 0f, 0.15f), new Vector3(0f, 1.1f, 0f));
                    break;
                case "hat.santa": {
                    var lean = Quaternion.Euler(0f, 0f, -12f);
                    Part(Cached("santacone", () => Lathe(new[] { (1.6f, 0f), (1.05f, 2.2f), (0f, 4f) }, 32)), Lit(c, 0f, 0.15f), Vector3.zero, "Part", lean);
                    Part(Cached("santacuff", () => Torus(1.6f, 0.35f)), Lit(Color.white, 0f, 0.05f), new Vector3(0f, 0.2f, 0f));
                    Part(Cached("pompom", () => Sphere(0.45f)), Lit(Color.white, 0f, 0.05f), lean * new Vector3(0f, 4.05f, 0f));
                    break;
                }
                case "hat.cowboy":
                    Part(Cached("cowboybrim", () => Lathe(new[] { (3.2f, 0.45f), (2.6f, 0.05f), (1.5f, 0f), (1.5f, 0.12f), (2.6f, 0.17f), (3.2f, 0.6f) }, 40)), Lit(c, 0f, 0.2f), Vector3.zero);
                    Part(Cached("cowboycrown", () => Lathe(new[] { (1.55f, 0f), (1.6f, 2.2f), (1.1f, 2.6f), (0f, 2.3f) }, 40)), Lit(c, 0f, 0.2f), Vector3.zero);
                    Part(Cached("cowboyband", () => Lathe(new[] { (1.58f, 0.15f), (1.6f, 0.55f) }, 40)), Lit(new Color(0.15f, 0.08f, 0.04f)), Vector3.zero);
                    break;
                case "hat.viking": {
                    Part(Cached("dome", () => Lathe(Dome(2f, 2f), 32)), Lit(c, 0.3f, 0.6f), Vector3.zero);
                    Part(Cached("vikingrim", () => Torus(2f, 0.18f)), Lit(new Color(0.75f, 0.55f, 0.2f), 0.3f, 0.6f), new Vector3(0f, 0.15f, 0f));
                    var horn = Cached("vikinghorn", () => Lathe(new[] { (0.42f, 0f), (0.3f, 1f), (0.15f, 1.8f), (0f, 2.3f) }, 20));
                    var ivory = Lit(new Color(0.95f, 0.9f, 0.78f), 0f, 0.4f);
                    Part(horn, ivory, new Vector3(1.5f, 1.1f, 0f), "Part", Quaternion.Euler(0f, 0f, -40f));
                    Part(horn, ivory, new Vector3(-1.5f, 1.1f, 0f), "Part", Quaternion.Euler(0f, 0f, 40f));
                    break;
                }
                case "hat.ufo":
                    Part(Cached("ufosaucer", () => Lathe(new[] { (0f, 0f), (1.6f, 0.1f), (3f, 0.55f), (1.8f, 0.95f), (0f, 1f) }, 48)), Lit(c, 0.35f, 0.8f), new Vector3(0f, 0.6f, 0f), "Spin");
                    Part(Cached("ufodome", () => Lathe(Dome(1.2f, 1.1f), 32)), Lit(new Color(0.2f, 0.8f, 0.45f), 0f, 0.9f, 0.45f), new Vector3(0f, 1.55f, 0f));
                    Part(Cached("uforing", () => Torus(2.4f, 0.08f)), Lit(new Color(0.4f, 1f, 0.7f), 0f, 0.5f, 2f), new Vector3(0f, 0.85f, 0f));
                    break;
                default:
                    Part(Cached("cone", () => Lathe(new[] { (1.6f, 0f), (0f, 4.2f) }, 32)), Lit(c), Vector3.zero);
                    break;
            }
            return root;
        }

        internal static Mesh Cached(string key, Func<Mesh> make) {
            if (meshes.TryGetValue(key, out var m) && m != null) return m;
            m = make();
            m.name = "Cosmetic " + key;
            meshes[key] = m;
            return m;
        }

        private static (float r, float y)[] Dome(float r, float h) {
            var points = new List<(float, float)>();
            for (var i = 0; i <= 10; i++) {
                var a = i / 10f * Mathf.PI / 2f;
                points.Add((Mathf.Cos(a) * r, Mathf.Sin(a) * h));
            }
            return points.ToArray();
        }

        /// <summary>A shape turned round +y from a profile of (radius, height) points (outer surface, bottom to top;
        /// a first point at radius > 0 and height 0 gets a bottom).</summary>
        public static Mesh Lathe((float r, float y)[] profile, int sides) {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (var i = 0; i < profile.Length - 1; i++) {
                var (r0, y0) = profile[i];
                var (r1, y1) = profile[i + 1];
                for (var s = 0; s < sides; s++) {
                    float a0 = s * Mathf.PI * 2f / sides, a1 = (s + 1) * Mathf.PI * 2f / sides;
                    var b = v.Count;
                    v.Add(new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0));
                    v.Add(new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0));
                    v.Add(new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1));
                    v.Add(new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1));
                    t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                }
            }
            if (profile[0].r > 0f) {   // the bottom
                var center = v.Count;
                v.Add(new Vector3(0f, profile[0].y, 0f));
                for (var s = 0; s < sides; s++) {
                    float a0 = s * Mathf.PI * 2f / sides, a1 = (s + 1) * Mathf.PI * 2f / sides;
                    var b = v.Count;
                    v.Add(new Vector3(Mathf.Cos(a0) * profile[0].r, profile[0].y, Mathf.Sin(a0) * profile[0].r));
                    v.Add(new Vector3(Mathf.Cos(a1) * profile[0].r, profile[0].y, Mathf.Sin(a1) * profile[0].r));
                    t.AddRange(new[] { center, b, b + 1 });
                }
            }
            return Finish(v, t);
        }

        public static Mesh Sphere(float r) {
            var profile = new List<(float, float)>();
            for (var i = 0; i <= 12; i++) {
                var a = -Mathf.PI / 2f + i / 12f * Mathf.PI;
                profile.Add((Mathf.Cos(a) * r, Mathf.Sin(a) * r));
            }
            profile[0] = (0f, -r);
            return Lathe(profile.ToArray(), 20);
        }

        public static Mesh Torus(float radius, float tube, int sides = 48, int around = 12) {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (var i = 0; i <= sides; i++)
                for (var j = 0; j <= around; j++) {
                    float a = i * Mathf.PI * 2f / sides, b = j * Mathf.PI * 2f / around;
                    var r = radius + Mathf.Cos(b) * tube;
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(b) * tube, Mathf.Sin(a) * r));
                }
            for (var i = 0; i < sides; i++)
                for (var j = 0; j < around; j++) {
                    int p = i * (around + 1) + j, q = (i + 1) * (around + 1) + j;
                    t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 });
                }
            return Finish(v, t);
        }

        private static Mesh Crown(float r, float h, int points) {
            var v = new List<Vector3>();
            var t = new List<int>();
            var n = points * 2;
            for (var i = 0; i <= n; i++) {
                var a = i * Mathf.PI * 2f / n;
                var top = i % 2 == 0 ? h * 1.6f : h;
                v.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                v.Add(new Vector3(Mathf.Cos(a) * r, top, Mathf.Sin(a) * r));
            }
            for (var i = 0; i < n; i++) {
                int b = i * 2;
                t.AddRange(new[] { b, b + 1, b + 2, b + 2, b + 1, b + 3 });   // outside
                t.AddRange(new[] { b, b + 2, b + 1, b + 2, b + 3, b + 1 });   // inside
            }
            return Finish(v, t);
        }

        private static Mesh Blades(float length, float width, float thick) {
            var v = new List<Vector3>();
            var t = new List<int>();
            void Box(Vector3 c, Vector3 s) {
                var b = v.Count;
                for (var k = 0; k < 8; k++) v.Add(c + Vector3.Scale(s / 2f, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                int[] f = { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 };
                foreach (var i in f) t.Add(b + i);
            }
            Box(new Vector3(length / 4f, 0f, 0f), new Vector3(length / 2f, thick, width));
            Box(new Vector3(-length / 4f, 0f, 0f), new Vector3(length / 2f, thick, width));
            return Finish(v, t);
        }

        /// <summary>A gear standing up (its axle along z), teeth tips at `outer`, roots at `inner`.</summary>
        internal static Mesh GearMesh(float outer, float inner, int teeth, float thick, float hole) {
            var outline = new List<Vector2>();
            for (var i = 0; i < teeth; i++) {
                var a = i * Mathf.PI * 2f / teeth;
                var w = Mathf.PI / teeth;
                outline.Add(new Vector2(Mathf.Cos(a - w * 0.5f), Mathf.Sin(a - w * 0.5f)) * inner);
                outline.Add(new Vector2(Mathf.Cos(a - w * 0.3f), Mathf.Sin(a - w * 0.3f)) * outer);
                outline.Add(new Vector2(Mathf.Cos(a + w * 0.3f), Mathf.Sin(a + w * 0.3f)) * outer);
                outline.Add(new Vector2(Mathf.Cos(a + w * 0.5f), Mathf.Sin(a + w * 0.5f)) * inner);
            }
            var v = new List<Vector3>();
            var t = new List<int>();
            var n = outline.Count;
            // faces: a ring between the outline and the hole (one hole point per outline point)
            foreach (var z in new[] { -thick / 2f, thick / 2f }) {
                var b = v.Count;
                for (var i = 0; i < n; i++) {
                    var a = Mathf.Atan2(outline[i].y, outline[i].x);
                    v.Add(new Vector3(outline[i].x, outline[i].y, z));
                    v.Add(new Vector3(Mathf.Cos(a) * hole, Mathf.Sin(a) * hole, z));
                }
                for (var i = 0; i < n; i++) {
                    int p = b + i * 2, q = b + (i + 1) % n * 2;
                    if (z > 0) t.AddRange(new[] { p, q, p + 1, q, q + 1, p + 1 });
                    else t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 });
                }
            }
            // the rim and the hole's wall
            var s = v.Count;
            for (var i = 0; i < n; i++) {
                var a = Mathf.Atan2(outline[i].y, outline[i].x);
                v.Add(new Vector3(outline[i].x, outline[i].y, -thick / 2f));
                v.Add(new Vector3(outline[i].x, outline[i].y, thick / 2f));
                v.Add(new Vector3(Mathf.Cos(a) * hole, Mathf.Sin(a) * hole, -thick / 2f));
                v.Add(new Vector3(Mathf.Cos(a) * hole, Mathf.Sin(a) * hole, thick / 2f));
            }
            for (var i = 0; i < n; i++) {
                int p = s + i * 4, q = s + (i + 1) % n * 4;
                t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 });
                t.AddRange(new[] { p + 2, q + 2, p + 3, q + 2, q + 3, p + 3 });
            }
            return Finish(v, t);
        }

        private static Mesh Finish(List<Vector3> v, List<int> t) {
            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
