using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Geometry;
using UnityEngine;

namespace Protobot.Polycarb {
    // V2 (build 219, #59: "cut text out of polycarbonate, and a gothic font, for team numbers"): text in a sketch. Each closed
    // outline of its letters is one entity (EntityKind.Outline) that hangs on the text's own point, so the text moves as one,
    // snaps nothing by its curves and can be patterned or mirrored like any shape. What it says is kept beside it
    // (SketchData.texts) to change it later.
    //   Bridges: the middle of a 0, 4 or A has nothing holding it once the letter is cut out, so it falls out. A stencil's
    //   bridges (thin strips of plastic left across the letter) hold it in.
    [Serializable]
    public class SketchText {
        public int point;              // the point it hangs on: the middle of the text
        public string text = "";
        public string font = "Block";  // one of ours, or a file of this computer ("file:<path>")
        public string fontName = "Block";
        public float height = 1.5f;     // of a capital, inches
        public float turn;             // degrees
        public float spacing;          // added between letters, in ems
        public bool bridges = true;

        public SketchText Copy() => (SketchText)MemberwiseClone();
    }

    public partial class SketchData {
        public List<SketchText> texts = new();

        /// <summary>The text an outline belongs to (null: loose outlines, after a pattern or a turn).</summary>
        public SketchText TextOf(SketchEntity e) => e == null || e.kind != EntityKind.Outline ? null : (texts ??= new List<SketchText>()).FirstOrDefault(t => t.point == e.a);

        /// <summary>Everything that hangs on the same point as this outline: the whole text.</summary>
        public List<SketchEntity> Together(SketchEntity e) => e.kind != EntityKind.Outline ? new List<SketchEntity> { e } : entities.Where(o => o.kind == EntityKind.Outline && o.a == e.a).ToList();

        /// <summary>Puts a text in (or makes it again after a change, where it is). Returns its outlines, or null with why.</summary>
        public List<SketchEntity> SetText(SketchText text, Vector2 at, out string why) {
            var rings = SketchLetters.Outlines(text, out why);
            if (rings.Count == 0) {
                why ??= "Type the text first";
                return null;
            }
            texts ??= new List<SketchText>();
            var construction = false;
            if (text.point != 0 && Point(text.point) != null) {
                construction = entities.Any(e => e.kind == EntityKind.Outline && e.a == text.point && e.construction);
                entities.RemoveAll(e => e.kind == EntityKind.Outline && e.a == text.point);
            }
            else text.point = AddPoint(at).id;
            texts.RemoveAll(t => t.point == text.point);
            texts.Add(text);
            var made = new List<SketchEntity>();
            foreach (var ring in rings) {
                var e = Add(EntityKind.Outline, text.point);
                e.outline = ring;
                e.construction = construction;
                made.Add(e);
            }
            return made;
        }

        /// <summary>Whether a cut-out is a letter's (not a hole for a screw).</summary>
        public bool IsLetter(List<Vector2> loop) {
            foreach (var e in entities) {
                if (e.kind != EntityKind.Outline || e.construction) continue;
                var ring = Polyline(e, out _);
                if (Enumerable.Range(0, 3).All(k => ring.Any(p => (p - loop[k * loop.Count / 3]).sqrMagnitude < 1e-5f))) return true;
            }
            return false;
        }
    }

    /// <summary>The letters: our fonts (Resources/Sketch Letters, made by Tools/SketchLetters/bake.py) and the computer's.</summary>
    public static class SketchLetters {
        public static readonly string[] Ours = { "Block", "Condensed", "Slab", "Gothic" };

        private static Dictionary<string, Dictionary<char, (float advance, List<List<Vector2>> rings)>> fonts;

        private static void Load() {
            if (fonts != null) return;
            fonts = new Dictionary<string, Dictionary<char, (float, List<List<Vector2>>)>>();
            Dictionary<char, (float, List<List<Vector2>>)> into = null;
            foreach (var line in Resources.Load<TextAsset>("Sketch Letters").text.Split('\n')) {
                if (line.Length < 3) continue;
                if (line.StartsWith("font ")) {
                    fonts[line.Substring(5).Trim()] = into = new Dictionary<char, (float, List<List<Vector2>>)>();
                    continue;
                }
                var parts = line.Substring(2).Split('|');
                into[line[0]] = (int.Parse(parts[0], CultureInfo.InvariantCulture) / 1000f, parts.Skip(1).Where(p => p.Length > 0).Select(p => p.Split(' ').Select(xy => {
                    var c = xy.IndexOf(',');
                    return new Vector2(int.Parse(xy.Substring(0, c), CultureInfo.InvariantCulture), int.Parse(xy.Substring(c + 1), CultureInfo.InvariantCulture)) / 1000f;
                }).ToList()).ToList());
            }
        }

        public static bool Letter(string font, char c, out float advance, out List<List<Vector2>> rings) {
            advance = 0f;
            rings = null;
            if (font.StartsWith("file:")) {
                var file = TrueType.Open(font.Substring(5));
                return file != null && file.Letter(c, out advance, out rings);
            }
            Load();
            if (!fonts.TryGetValue(font, out var letters)) letters = fonts["Block"];
            if (!letters.TryGetValue(c, out var letter)) return false;
            (advance, rings) = letter;
            return true;
        }

        // How tall the font's capitals are, in ems (sizes are typed as a capital's height: what's measured on the plastic).
        private static float CapHeight(string font) {
            foreach (var c in "HE0A1")
                if (Letter(font, c, out _, out var rings) && rings.Count > 0) return Mathf.Max(0.05f, rings.Max(r => r.Max(p => p.y)) - Mathf.Min(0f, font == "Gothic" ? 0f : rings.Min(r => r.Min(p => p.y))));
            return 0.72f;
        }

        /// <summary>How wide a bridge is for letters this tall.</summary>
        public static float BridgeWidth(float height) => Mathf.Clamp(height * 0.075f, 1f / 16f, 3f / 16f);

        /// <summary>The text's outlines round its middle, turned, in inches. Letters the font hasn't are named in why.</summary>
        public static List<List<Vector2>> Outlines(SketchText text, out string why) {
            why = null;
            var made = new List<List<Vector2>>();
            var missing = "";
            var scale = text.height / CapHeight(text.font);
            float x = 0f, y = 0f;
            foreach (var c in text.text ?? "") {
                if (c == '\n') { x = 0f; y -= text.height * 1.45f; continue; }
                if (!Letter(text.font, c, out var advance, out var rings)) {
                    if (c == ' ') x += 0.3f * scale;
                    else if (!missing.Contains(c)) missing += c;
                    continue;
                }
                var letter = rings.Select(r => r.Select(p => p * scale).ToList()).ToList();
                foreach (var loop in Clean(letter, text.bridges ? BridgeWidth(text.height) : 0f)) made.Add(loop.Select(p => p + new Vector2(x, y)).ToList());
                x += (advance + text.spacing) * scale;
            }
            if (missing.Length > 0 && text.font.StartsWith("file:") && TrueType.Open(text.font.Substring(5)) == null) why = "The font " + text.fontName + " isn't on this computer: pick another one to change this text";
            else if (missing.Length > 0) why = "This font has no " + string.Join(" ", missing.ToCharArray());
            if (made.Count == 0) return made;
            var min = new Vector2(made.Min(r => r.Min(p => p.x)), made.Min(r => r.Min(p => p.y)));
            var max = new Vector2(made.Max(r => r.Max(p => p.x)), made.Max(r => r.Max(p => p.y)));
            var middle = (min + max) / 2f;
            var turn = Quaternion.Euler(0f, 0f, text.turn);
            return made.Select(r => r.Select(p => (Vector2)(turn * (p - middle))).ToList()).ToList();
        }

        private static int Winding(List<List<Vector2>> rings, Vector2 p) {
            var n = 0;
            foreach (var ring in rings)
                for (var i = 0; i < ring.Count; i++) {
                    Vector2 a = ring[i], b = ring[(i + 1) % ring.Count];
                    if (a.y <= p.y == b.y <= p.y) continue;
                    var side = (b.x - a.x) * (p.y - a.y) - (p.x - a.x) * (b.y - a.y);
                    if (a.y <= p.y) { if (side > 0f) n++; }
                    else if (side < 0f) n--;
                }
            return n;
        }

        // One letter's outlines joined where they overlap, with bridges across it wherever it has a middle.
        private static List<List<Vector2>> Clean(List<List<Vector2>> rings, float bridge) {
            IEnumerable<(Vector2, Vector2)> Lines(IEnumerable<List<Vector2>> of) => of.SelectMany(r => r.Select((p, i) => (p, r[(i + 1) % r.Count])));
            var joined = Areas.Outline(Lines(rings), p => Winding(rings, p) != 0);
            if (bridge <= 0f) return joined;
            var middles = joined.Where(l => Regions.SignedArea(l) < 0f).ToList();
            if (middles.Count == 0) return joined;
            var bars = new List<Rect>();
            foreach (var m in middles) {
                var x = (m.Min(p => p.x) + m.Max(p => p.x)) / 2f;
                // From the middle up and down, through the letter to where it ends.
                float Out(float from, float step) {
                    var solid = false;
                    var y = from;
                    for (var i = 0; i < 4000; i++, y += step) {
                        var ink = Winding(rings, new Vector2(x, y)) != 0;
                        if (ink) solid = true;
                        else if (solid) return y + step * 4f + Mathf.Sign(step) * bridge * 0.6f;
                        if (y < rings.Min(r => r.Min(p => p.y)) - 1f || y > rings.Max(r => r.Max(p => p.y)) + 1f) break;
                    }
                    return y;
                }
                var step = Mathf.Max(0.002f, bridge / 12f);
                var middle = (m.Min(p => p.y) + m.Max(p => p.y)) / 2f;
                var low = Out(middle, -step);
                var high = Out(middle, step);
                bars.Add(Rect.MinMaxRect(x - bridge / 2f, low, x + bridge / 2f, high));
            }
            var boxes = bars.Select(b => new List<Vector2> { new(b.xMin, b.yMin), new(b.xMax, b.yMin), new(b.xMax, b.yMax), new(b.xMin, b.yMax) });
            return Areas.Outline(Lines(joined.Concat(boxes)), p => Winding(joined, p) != 0 && !bars.Any(b => b.Contains(p)))
                .Where(l => Mathf.Abs(Regions.SignedArea(l)) > 0.0006f).ToList();   // (crumbs a bar leaves beside a curve)
        }
    }
}
