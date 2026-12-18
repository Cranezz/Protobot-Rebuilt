using System.Linq;
using UnityEngine;

namespace Protobot.Interface {
    /// <summary>
    /// V2 (build 177): the themes that come from cases (Cosmetics Kind.Theme, ids "theme.*"). Each is a whole palette
    /// for the interface (the same roles as Default, Super dark and Light, so ThemeSwap repaints everything), and the
    /// rarer ones have an animated background (ThemeFx, Shaders/ThemeFx.shader) behind the home menu, the Multiplayer
    /// screen, the Play page and dialogs, plus a glowing edge under the top bar. Only owned ones are offered
    /// (Appearance, Inventory); a saved theme the player no longer owns falls back to Default.
    /// </summary>
    public static class ThemeCatalog {
        private static Color Hex(string hex, float alpha = 1f) {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = alpha;
            return c;
        }

        private static Color Mix(Color a, Color b, float t, float alpha = 1f) {
            var c = Color.Lerp(a, b, t);
            c.a = alpha;
            return c;
        }

        private static float Luma(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        /// <summary>A dark palette from its background and accent (the other roles worked out like Default's).</summary>
        public static Theme.Palette Dark(string id, string name, string bg, string accent, int fx = -1, string a = null, string b = null, string c = null,
                                         float speed = 1f, float strength = 1f) {
            var back = Hex(bg);
            var acc = Hex(accent);
            var text = Mix(Color.white, acc, 0.05f);
            return new Theme.Palette {
                id = id, name = name,
                backdrop = new Color(0f, 0f, 0f, 0.5f), window = back, panel = Mix(back, Color.white, 0.05f, 0.97f), raised = Mix(back, Color.white, 0.09f),
                field = Mix(back, Color.black, 0.3f), hover = Mix(back, Color.white, 0.14f), pressed = Mix(back, Color.white, 0.19f),
                border = new Color(1f, 1f, 1f, 0.10f), divider = new Color(1f, 1f, 1f, 0.07f),
                accent = acc, accentHover = Mix(acc, Color.white, 0.12f), accentSoft = new Color(acc.r, acc.g, acc.b, 0.17f),
                accentText = Mix(acc, Color.white, 0.25f), onAccent = Luma(acc) > 0.62f ? Hex("#101114") : Color.white,
                text = text, textDim = Mix(text, back, 0.28f), textFaint = Mix(text, back, 0.45f),
                danger = Hex("#E5484D"), success = Hex("#3DD68C"), warning = Hex("#F5B83D"),
                fx = fx, glowA = a != null ? Hex(a) : acc, glowB = b != null ? Hex(b) : acc, glowC = c != null ? Hex(c) : acc,
                fxSpeed = speed, fxStrength = strength,
            };
        }

        /// <summary>A light palette from its background and accent.</summary>
        public static Theme.Palette LightFrom(string id, string name, string bg, string accent, string ink) {
            var back = Hex(bg);
            var acc = Hex(accent);
            var text = Hex(ink);
            var line = new Color(text.r, text.g, text.b, 0.14f);
            return new Theme.Palette {
                id = id, name = name, light = true,
                backdrop = new Color(text.r, text.g, text.b, 0.3f), window = back, panel = Mix(back, Color.white, 0.78f, 0.98f), raised = Mix(back, Color.white, 0.4f),
                field = Mix(back, Color.white, 0.55f), hover = Mix(back, text, 0.06f), pressed = Mix(back, text, 0.11f),
                border = line, divider = new Color(text.r, text.g, text.b, 0.09f),
                accent = acc, accentHover = Mix(acc, Color.black, 0.1f), accentSoft = new Color(acc.r, acc.g, acc.b, 0.13f),
                accentText = Mix(acc, Color.black, 0.08f), onAccent = Color.white,
                text = text, textDim = Mix(text, back, 0.3f), textFaint = Mix(text, back, 0.47f),
                danger = Hex("#C4282D"), success = Hex("#17784A"), warning = Hex("#9A5B00"),
            };
        }

        public static readonly Theme.Palette[] All = {
            // common: plain recolors
            Dark("theme.slate", "Slate", "#1B2028", "#5B8DEF"),
            Dark("theme.forest", "Forest", "#151E19", "#2FB36A"),
            Dark("theme.crimson", "Crimson", "#1F1617", "#E04B54"),
            LightFrom("theme.sand", "Sand", "#ECE4D6", "#B85F12", "#221A10"),
            // rare: a few with a slow wave behind the menus
            Dark("theme.ocean", "Deep ocean", "#0D1B23", "#19B6C9", 5, "#0E8FA8", "#1E5FD0", "#2AD6C0", 0.6f, 0.55f),
            Dark("theme.grape", "Grape", "#1B1525", "#9B6BFF"),
            Dark("theme.red", "Red alliance", "#1E1213", "#E5343D", 5, "#E5343D", "#7A0F18", "#FF7A5C", 0.6f, 0.5f),
            Dark("theme.blue", "Blue alliance", "#0F1626", "#2F7BFF", 5, "#2F7BFF", "#0E2D7A", "#5CC8FF", 0.6f, 0.5f),
            LightFrom("theme.mint", "Mint", "#E2F0EA", "#0F8A67", "#0F1F19"),
            // epic: animated
            Dark("theme.aurora", "Aurora", "#0A1317", "#36E0A0", 0, "#36E0A0", "#8A5CFF", "#2AA8FF", 1f, 1f),
            Dark("theme.synthwave", "Synthwave", "#150E22", "#FF3EA5", 1, "#FF3EA5", "#9B4DFF", "#FFB23E", 1f, 1f),
            Dark("theme.circuit", "Circuit", "#06110B", "#2EE66B", 4, "#2EE66B", "#2EE66B", "#C8FFD8", 1f, 1f),
            // legendary
            Dark("theme.nebula", "Nebula", "#0C0A19", "#B57BFF", 2, "#6A3CFF", "#FF4FA3", "#CFE3FF", 1f, 1.1f),
            Dark("theme.molten", "Molten", "#190E09", "#FF7A1A", 3, "#FF8A1F", "#5A1606", "#FFD36B", 1f, 1.1f),
            // mythic
            Dark("theme.prism", "Prism", "#0F0F14", "#7C5CFF", 6, null, null, null, 1f, 0.8f),
            // build 182: more themes. Common: plain recolors
            Dark("theme.charcoal", "Charcoal", "#1E1F22", "#8AB4F8"),
            Dark("theme.olive", "Olive", "#191B13", "#A3B84A"),
            Dark("theme.cobalt", "Cobalt", "#0E1524", "#3D7EFF"),
            LightFrom("theme.blossom", "Blossom", "#F6E9EE", "#C2417A", "#2A1420"),
            // rare
            Dark("theme.sunset", "Sunset", "#1C1216", "#FF7A59", 5, "#FF7A59", "#B8336A", "#FFC46B", 0.6f, 0.55f),
            Dark("theme.coffee", "Coffee", "#1B1512", "#C8894B"),
            Dark("theme.lime", "Lime", "#11180D", "#8BDE2E"),
            LightFrom("theme.glacier", "Glacier", "#E4EEF4", "#1F7FB8", "#0E1D27"),
            // epic: animated (7 code rain, 8 city lights, 9 snow)
            Dark("theme.matrix", "Code rain", "#040A05", "#3DFF6E", 7, "#3DFF6E", "#0E7A2A", "#D8FFE0", 1f, 1f),
            Dark("theme.citylights", "City lights", "#0D0F1A", "#FFB347", 8, "#FFB347", "#FF5C8A", "#5CC8FF", 1f, 1f),
            Dark("theme.winter", "Winter", "#0E1624", "#9FD8FF", 9, "#FFFFFF", "#5C8FD0", "#CFE8FF", 1f, 1.5f),
            // legendary
            Dark("theme.plasma", "Plasma", "#100818", "#FF4FD8", 10, "#FF4FD8", "#5C2BFF", "#29D7FF", 1f, 1f),
            Dark("theme.deepspace", "Deep space", "#05060C", "#5CC8FF", 2, "#1E3A8A", "#0E7490", "#FFFFFF", 0.8f, 1.2f),
            // mythic
            Dark("theme.gilded", "Gilded", "#14100A", "#FFC83D", 8, "#FFC83D", "#FF9F1C", "#FFF1B8", 0.8f, 1.2f),
            // build 191
            Dark("theme.midnight", "Midnight", "#10121A", "#7AA2F7"),
            LightFrom("theme.peach", "Peach", "#F7EDE6", "#C8552F", "#2A1A12"),
            Dark("theme.rose", "Rose", "#1E1418", "#FF6F91"),
            Dark("theme.lagoon", "Lagoon", "#0B1A1A", "#2BC4B4", 5, "#2BC4B4", "#0E6F8A", "#7CF0D8", 0.6f, 0.55f),
            Dark("theme.cyberpunk", "Cyberpunk", "#0E0B14", "#FCE94F", 1, "#FCE94F", "#00E5FF", "#FF2E88", 1f, 1f),
            Dark("theme.borealis", "Borealis", "#07121A", "#5CFFB8", 0, "#5CFFB8", "#3D8BFF", "#E05CFF", 1f, 1.1f),
        };

        public static Theme.Palette Find(string id) => All.FirstOrDefault(p => p.id == id);
    }
}
