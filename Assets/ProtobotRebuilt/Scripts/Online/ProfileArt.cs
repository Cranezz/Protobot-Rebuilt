using System.Collections.Generic;
using Protobot.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Online {
    /// <summary>
    /// V2 (build 177): how profile pictures (Kind.Avatar) and profile backgrounds (Kind.Banner) are drawn: textures made
    /// at runtime (a round two-color gradient for a picture's disc, a turning light sweep for animated rings, banner
    /// gradients with stripes, dots, waves or stars), cached by colors.
    /// </summary>
    public static class ProfileArt {
        private static Sprite sweep;
        private static readonly Dictionary<string, Sprite> discs = new(), banners = new();

        /// <summary>A ring of light fading round the circle (turned each frame for animated pictures).</summary>
        public static Sprite Sweep => sweep ??= MakeSweep();

        private static Sprite MakeSweep() {
            const int n = 128;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var c = (n - 1) * 0.5f;
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++) {
                    var dx = x - c; var dy = y - c;
                    var r = Mathf.Sqrt(dx * dx + dy * dy) / c;
                    var a = Mathf.Repeat(Mathf.Atan2(dy, dx) / (2f * Mathf.PI), 1f);
                    var ring = Mathf.Clamp01((1f - r) * c * 0.5f) * Mathf.Clamp01((r - 0.78f) * 18f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, ring * a * a));
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        /// <summary>A disc from color a in the middle to color b at the edge.</summary>
        public static Sprite Disc(Color a, Color b) {
            var key = ColorUtility.ToHtmlStringRGBA(a) + ColorUtility.ToHtmlStringRGBA(b);
            if (discs.TryGetValue(key, out var s) && s != null) return s;
            const int n = 96;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var c = (n - 1) * 0.5f;
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++) {
                    var dx = x - c; var dy = y - c * 0.7f;   // light from a little above the middle
                    var r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / (c * 1.25f));
                    var edge = Mathf.Clamp01((c - Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c))) * 0.9f);
                    var color = Color.Lerp(a, b, r);
                    color.a = edge;
                    texture.SetPixel(x, y, color);
                }
            texture.Apply();
            return discs[key] = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Colors a picture's ring, disc and glyph.</summary>
        public static void Avatar(Cosmetics.Item item, Image ring, Image disc, Image glyph) {
            ring.color = item.edge.a > 0f ? item.edge : item.color;
            disc.color = Color.white;
            disc.sprite = Disc(item.color, item.color2);
            glyph.color = item.text;
            glyph.sprite = Theme.Icon(string.IsNullOrEmpty(item.icon) ? "bot" : item.icon);
        }

        /// <summary>A profile background: a diagonal gradient with the item's pattern (0 plain, 1 stripes, 2 dots,
        /// 3 waves, 4 stars, 5 grid, 6 hex). V2 (build 183): made at the shape it's shown at (aspect = width / height),
        /// so a wide profile header isn't a stretched 256 x 96 picture; patterns keep their size in pixels.</summary>
        public static Sprite Banner(Cosmetics.Item item, float aspect = 256f / 96f) {
            const int h = 96;
            var w = Mathf.Clamp(Mathf.RoundToInt(h * Mathf.Max(aspect, 0.5f) / 32f) * 32, 64, 1024);
            var key = item.id + "|" + w;
            if (banners.TryGetValue(key, out var s) && s != null) return s;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var rng = new System.Random(item.id.GetHashCode());
            var stars = new List<Vector3>();
            if (item.pattern == 4) for (var i = 0; i < 60 * w / 256; i++) stars.Add(new Vector3(rng.Next(w), rng.Next(h), 0.4f + (float)rng.NextDouble() * 1.4f));
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++) {
                    var t = Mathf.Clamp01((x / (float)w) * 0.75f + (1f - y / (float)h) * 0.25f);
                    var color = Color.Lerp(item.color, item.color2, t);
                    var mark = 0f;
                    switch (item.pattern) {
                        case 1: mark = Mathf.Repeat((x + y) / 14f, 1f) < 0.5f ? 0.12f : 0f; break;
                        case 2: {
                            var cx = Mathf.Repeat(x, 16f) - 8f; var cy = Mathf.Repeat(y, 16f) - 8f;
                            mark = cx * cx + cy * cy < 5f ? 0.22f : 0f;
                            break;
                        }
                        case 3: mark = Mathf.Abs(Mathf.Sin(x / 18f + Mathf.Sin(y / 11f) * 1.5f)) < 0.12f ? 0.25f : 0f; break;
                        case 4:
                            foreach (var star in stars) {
                                var d = (x - star.x) * (x - star.x) + (y - star.y) * (y - star.y);
                                if (d < star.z * star.z * 2f) mark = Mathf.Max(mark, 0.85f * (1f - d / (star.z * star.z * 2f)));
                            }
                            break;
                        case 5: mark = (x % 16 == 0 || y % 16 == 0) ? 0.14f : 0f; break;
                        case 6: {
                            var hx = Mathf.Repeat(x + (Mathf.Floor(y / 13f) % 2) * 7.5f, 15f) - 7.5f;
                            var hy = Mathf.Repeat(y, 13f) - 6.5f;
                            mark = Mathf.Abs(Mathf.Max(Mathf.Abs(hx) * 0.87f + Mathf.Abs(hy) * 0.5f, Mathf.Abs(hy)) - 5.5f) < 0.8f ? 0.18f : 0f;
                            break;
                        }
                    }
                    color = Color.Lerp(color, item.text, mark);
                    color.a = 1f;
                    texture.SetPixel(x, y, color);
                }
            texture.Apply();
            return banners[key] = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }
    }
}
