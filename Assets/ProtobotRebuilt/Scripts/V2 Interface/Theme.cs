using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Protobot.Interface {
    // V2: colours, sizes and shapes shared by the new interface (tool rail, tool options, saw, measure, paint,
    // parts browser). Dark graphite panels with the original's blue as the accent.
    public static class Theme {
        // V2 (build 176, the theme template): colors come from the chosen palette (Default = Protobot's original greys
        // and blues, Super dark, Light; more from cases later). Read them each time: switching repaints the interface
        // (ThemeSwap) and anything that sets colors every frame picks the new ones up by itself.
        public sealed class Palette {
            public string id, name;
            public bool light;
            public Color backdrop, window, panel, raised, field, hover, pressed, border, divider;
            public Color accent, accentHover, accentSoft, accentText, onAccent;
            public Color text, textDim, textFaint, danger, success, warning;
            // build 177: case themes' animated background (ThemeFx: -1 none, 0 aurora, 1 synthwave, 2 stars, 3 embers,
            // 4 circuit, 5 waves, 6 prism) and its colors
            public int fx = -1;
            public Color glowA, glowB, glowC;
            public float fxSpeed = 1f, fxStrength = 1f;
        }

        private static Color Hex(string hex, float alpha = 1f) {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = alpha;
            return c;
        }

        public static readonly Palette Default = new() {
            id = "default", name = "Default",
            backdrop = new Color(0f, 0f, 0f, 0.45f), window = Hex("#1A1A1A"), panel = Hex("#242424", 0.97f), raised = Hex("#2E2E2E"),
            field = Hex("#1C1C1C"), hover = Hex("#383838"), pressed = Hex("#424242"), border = new Color(1f, 1f, 1f, 0.10f),
            divider = new Color(1f, 1f, 1f, 0.07f), accent = Hex("#0080D6"), accentHover = Hex("#1A93E8"),
            accentSoft = Hex("#0098FF", 0.16f), accentText = Hex("#33A8FF"), onAccent = Color.white,
            text = Hex("#F5F5F5"), textDim = Hex("#BDBDBD"), textFaint = Hex("#949494"),
            danger = Hex("#E5484D"), success = Hex("#3DD68C"), warning = Hex("#F5B83D"),
        };

        public static readonly Palette SuperDark = new() {
            id = "dark", name = "Super dark",
            backdrop = new Color(0f, 0f, 0f, 0.6f), window = Hex("#000000"), panel = Hex("#0A0A0B", 0.98f), raised = Hex("#121214"),
            field = Hex("#050506"), hover = Hex("#1A1A1D"), pressed = Hex("#222226"), border = new Color(1f, 1f, 1f, 0.08f),
            divider = new Color(1f, 1f, 1f, 0.05f), accent = Hex("#0080D6"), accentHover = Hex("#1A93E8"),
            accentSoft = Hex("#0098FF", 0.14f), accentText = Hex("#3DADFF"), onAccent = Color.white,
            text = Hex("#F2F2F2"), textDim = Hex("#A8A8AD"), textFaint = Hex("#85858B"),
            danger = Hex("#E5484D"), success = Hex("#3DD68C"), warning = Hex("#F5B83D"),
        };

        public static readonly Palette Light = new() {
            id = "light", name = "Light", light = true,
            backdrop = new Color(0.063f, 0.094f, 0.157f, 0.32f), window = Hex("#E9EBEE"), panel = Hex("#FFFFFF", 0.98f), raised = Hex("#F1F2F4"),
            field = Hex("#F4F5F7"), hover = Hex("#E3E6EA"), pressed = Hex("#D8DCE1"), border = new Color(0.063f, 0.094f, 0.157f, 0.14f),
            divider = new Color(0.063f, 0.094f, 0.157f, 0.09f), accent = Hex("#0077C8"), accentHover = Hex("#0069B0"),
            accentSoft = Hex("#0077C8", 0.12f), accentText = Hex("#0071BD"), onAccent = Color.white,
            text = Hex("#15171A"), textDim = Hex("#474D57"), textFaint = Hex("#69707A"),
            danger = Hex("#C4282D"), success = Hex("#17784A"), warning = Hex("#9A5B00"),
        };

        public static readonly Palette[] BuiltIn = { Default, SuperDark, Light };
        private const string PaletteKey = "V2.Theme";
        private static Palette current;

        /// <summary>The palette in use (the saved choice, Default the first time).</summary>
        public static Palette Current {
            get {
                if (current != null) return current;
                var id = PlayerPrefs.GetString(PaletteKey, "default");
                current = System.Array.Find(BuiltIn, p => p.id == id);
                // build 177: a theme from a case, while the player owns it
                if (current == null && Protobot.Online.Cosmetics.CountOf(id) > 0) current = ThemeCatalog.Find(id);
                current ??= Default;
                return current;
            }
        }

        /// <summary>V2 (build 177): reads another palette's colors until disposed, without saving or repainting (a panel that is
        /// dark in every theme builds itself with Default's): <c>using (Theme.Borrow(Theme.Default)) Build();</c></summary>
        public static System.IDisposable Borrow(Palette palette) => new Borrowed(palette);

        private sealed class Borrowed : System.IDisposable {
            private readonly Palette before;
            public Borrowed(Palette palette) { before = Current; current = palette; }
            public void Dispose() => current = before;
        }

        /// <summary>Raised after the palette changed and the interface was repainted.</summary>
        public static event System.Action Changed;

        /// <summary>Switches palette: saved, the open interface repainted (every color that was the old palette's).</summary>
        public static void Use(Palette next) {
            if (next == null || next == Current) return;
            var old = Current;
            current = next;
            PlayerPrefs.SetString(PaletteKey, next.id);
            ThemeSwap.Repaint(old, next);
            Changed?.Invoke();
        }

        public static Color Backdrop => Current.backdrop;
        public static Color Window => Current.window;
        public static Color Panel => Current.panel;
        public static Color PanelRaised => Current.raised;
        public static Color Field => Current.field;
        public static Color Hover => Current.hover;
        public static Color Pressed => Current.pressed;
        public static Color Border => Current.border;
        public static Color Divider => Current.divider;
        public static Color Accent => Current.accent;
        public static Color AccentHover => Current.accentHover;
        public static Color AccentSoft => Current.accentSoft;
        /// <summary>Blue for words and icons on a panel (links, a chosen tab's label): lighter than Accent in dark themes.</summary>
        public static Color AccentText => Current.accentText;
        public static Color OnAccent => Current.onAccent;
        public static Color Text => Current.text;
        public static Color TextDim => Current.textDim;
        public static Color TextFaint => Current.textFaint;
        public static Color Danger => Current.danger;
        public static Color Success => Current.success;
        public static Color Warning => Current.warning;
        public static bool IsLight => Current.light;
        public static readonly Color AxisX = new(0.93f, 0.29f, 0.29f, 1f);
        public static readonly Color AxisY = new(0.38f, 0.8f, 0.36f, 1f);
        public static readonly Color AxisZ = new(0.27f, 0.55f, 0.98f, 1f);
        public static readonly Color Dimension = new(1f, 0.78f, 0.2f, 1f);

        public static Color Axis(int axis) => axis == 0 ? AxisX : axis == 1 ? AxisY : AxisZ;

        // The template's sizes (canvas pixels at 1080 high): 4 px grid; corners 6 chips, 8 controls, 12 panels, 16 windows.
        public const float Radius = 8f;
        public const float RadiusSmall = 6f;
        public const float RadiusPanel = 12f;
        public const float RadiusWindow = 16f;
        public const float RowHeight = 32f;
        public const float FontBody = 16f;
        public const float FontSmall = 14f;
        public const float FontTitle = 18f;

        public static TMP_FontAsset Regular, Medium, SemiBold, Bold;

        /// <summary>A Lucide icon (Resources/Icons/Lucide, white strokes on clear: tint it), or null.</summary>
        public static Sprite Icon(string name) {
            if (string.IsNullOrEmpty(name)) return null;
            if (icons.TryGetValue(name, out var sprite)) return sprite;
            sprite = Resources.Load<Sprite>("Icons/Lucide/" + name);
            icons[name] = sprite;
            return sprite;
        }
        private static readonly Dictionary<string, Sprite> icons = new();

        // A white rounded rectangle, 9-sliced (Image.type = Sliced); pixelsPerUnitMultiplier sets the radius.
        private static Sprite rounded, circle;
        private const int SpriteRadius = 32;

        public static Sprite Rounded => rounded ??= MakeRounded(SpriteRadius);
        public static Sprite Circle => circle ??= MakeCircle(64);

        /// <summary>V2 (build 177): white, clear at the top and solid at the bottom (washes under text on pictures).</summary>
        public static Sprite FadeUp => fadeUp ??= MakeFade();
        private static Sprite fadeUp;

        private static Sprite MakeFade() {
            var texture = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (var y = 0; y < 64; y++) {
                var t = 1f - y / 63f;
                var a = t * t * (3f - 2f * t);   // smooth
                for (var x = 0; x < 4; x++) texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f));
        }

        /// <summary>V2 (build 177): a dashed 1.5 px outline with 12 px corners, for Image.Type.Tiled (empty seats, drop
        /// spots): its edges repeat dashes instead of stretching them.</summary>
        public static Sprite DashedRounded => dashedRounded ??= MakeDashed();
        /// <summary>V2 (build 177): a dashed ring (an empty seat's picture).</summary>
        public static Sprite CircleOutline => circleOutline ??= MakeDashedRing(96, 2f, 20);
        private static Sprite dashedRounded, circleOutline;

        private static Sprite MakeDashed() {
            const int r = 12, mid = 16, size = r * 2 + mid;
            const float w = 1.5f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "V2 Dashed" };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++) {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var cx = Mathf.Clamp(px, r, size - r);
                    var cy = Mathf.Clamp(py, r, size - r);
                    var inCorner = (px < r || px > size - r) && (py < r || py > size - r);
                    float a;
                    if (inCorner) {
                        var d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                        a = Mathf.Clamp01(w * 0.5f + 0.5f - Mathf.Abs(r - w * 0.5f - d));
                    }
                    else {
                        // distance to the nearest edge line, dashes along it (8 on, 8 off over the middle part)
                        var dEdge = Mathf.Min(Mathf.Min(px, size - px), Mathf.Min(py, size - py));
                        a = Mathf.Clamp01(w + 0.5f - dEdge);
                        var along = px < r || px > size - r ? py - r : px - r;
                        if (along >= 0f && along <= mid && (along % 16f) > 8f) a = 0f;
                    }
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        private static Sprite MakeDashedRing(int size, float width, int dashes) {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "V2 Dashed Ring" };
            var pixels = new Color32[size * size];
            var c = size / 2f;
            var radius = c - width;
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++) {
                    var v = new Vector2(x + 0.5f - c, y + 0.5f - c);
                    var a = Mathf.Clamp01(width * 0.5f + 0.5f - Mathf.Abs(v.magnitude - radius));
                    var turn = (Mathf.Atan2(v.y, v.x) / (2f * Mathf.PI) + 1f) * dashes;
                    if (turn % 1f > 0.55f) a = 0f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>pixelsPerUnitMultiplier for a corner radius in canvas pixels.</summary>
        public static float RadiusMultiplier(float radius) => SpriteRadius / Mathf.Max(radius, 0.5f);

        private static Sprite MakeRounded(int r) {
            var size = r * 2 + 4;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "V2 Rounded"
            };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++) {
                    // Distance outside the rounded square (corners only), anti-aliased over one pixel.
                    var cx = Mathf.Clamp(x + 0.5f, r, size - r);
                    var cy = Mathf.Clamp(y + 0.5f, r, size - r);
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    var a = Mathf.Clamp01(r - d + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(r + 1, r + 1, r + 1, r + 1));
        }

        private static Sprite MakeCircle(int size) {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "V2 Circle"
            };
            var pixels = new Color32[size * size];
            var c = size / 2f;
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++) {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(c - d) * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // Recently used colours (paint), newest first, kept between sessions.
        private const string RecentKey = "V2.RecentColors";
        private static List<Color> recentColors;

        public static List<Color> RecentColors {
            get {
                if (recentColors != null)
                    return recentColors;
                recentColors = new List<Color>();
                foreach (var code in PlayerPrefs.GetString(RecentKey, "").Split(';'))
                    if (ColorUtility.TryParseHtmlString("#" + code, out var c))
                        recentColors.Add(c);
                return recentColors;
            }
        }

        public static void AddRecentColor(Color color) {
            var list = RecentColors;
            list.RemoveAll(c => ColorUtility.ToHtmlStringRGB(c) == ColorUtility.ToHtmlStringRGB(color));
            list.Insert(0, color);
            if (list.Count > 16)
                list.RemoveRange(16, list.Count - 16);
            PlayerPrefs.SetString(RecentKey, string.Join(";", list.ConvertAll(ColorUtility.ToHtmlStringRGB)));
        }
    }
}
