using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Protobot.Polycarb {
    // V2 (build 219, #59): letter outlines read straight from a font file on this computer (.ttf, .ttc), so text can be cut
    // in any font the person has (Old English, their team's own). Only TrueType outlines ("glyf"): PostScript fonts (.otf)
    // aren't listed. Nothing of the font is kept but the outlines of the letters used, in the sketch.
    public class TrueType {
        private readonly byte[] d;
        private readonly Dictionary<string, (int at, int length)> tables = new();
        private readonly int perEm, metrics;
        private readonly bool longLoca;
        private int cmap4 = -1, cmap12 = -1;
        private bool symbol;

        private int U8(int at) => d[at];
        private int U16(int at) => d[at] << 8 | d[at + 1];
        private int S16(int at) => (short)U16(at);
        private long U32(int at) => (long)U16(at) << 16 | (long)U16(at + 2);

        private TrueType(byte[] bytes) {
            d = bytes;
            ReadTables();
            var head = tables["head"].at;
            perEm = U16(head + 18);
            longLoca = S16(head + 50) == 1;
            metrics = U16(tables["hhea"].at + 34);
            var cmap = tables["cmap"].at;
            for (var i = 0; i < U16(cmap + 2); i++) {
                int platform = U16(cmap + 4 + i * 8), encoding = U16(cmap + 6 + i * 8);
                var at = cmap + (int)U32(cmap + 8 + i * 8);
                if (platform != 3 && platform != 0) continue;
                var format = U16(at);
                if (format == 12) cmap12 = at;
                else if (format == 4 && (cmap4 < 0 || platform == 3)) {
                    cmap4 = at;
                    symbol = platform == 3 && encoding == 0;
                }
            }
        }

        private void ReadTables() {
            var start = Tag(0) == "ttcf" ? (int)U32(12) : 0;
            for (var i = 0; i < U16(start + 4); i++) {
                var at = start + 12 + i * 16;
                tables[Tag(at)] = ((int)U32(at + 8), (int)U32(at + 12));
            }
        }

        private string Tag(int at) => Encoding.ASCII.GetString(d, at, 4);

        private static readonly Dictionary<string, TrueType> open = new();

        /// <summary>The font in a file, or null when it can't be read (or isn't TrueType).</summary>
        public static TrueType Open(string path) {
            if (path == null) return null;
            if (open.TryGetValue(path, out var had)) return had;
            TrueType font = null;
            try {
                font = new TrueType(File.ReadAllBytes(path));
                if (!font.tables.ContainsKey("glyf") || !font.tables.ContainsKey("loca") || !font.tables.ContainsKey("hmtx") || font.cmap4 < 0 && font.cmap12 < 0) font = null;
            }
            catch (Exception) { font = null; }
            return open[path] = font;
        }

        private int GlyphOf(int c) {
            if (cmap12 >= 0) {
                var groups = (int)U32(cmap12 + 12);
                for (var i = 0; i < groups; i++) {
                    var at = cmap12 + 16 + i * 12;
                    if (c >= U32(at) && c <= U32(at + 4)) return (int)(U32(at + 8) + c - U32(at));
                }
            }
            if (cmap4 < 0) return 0;
            var glyph = In4(c);
            return glyph == 0 && symbol && c < 256 ? In4(0xF000 + c) : glyph;
        }

        private int In4(int c) {
            var twice = U16(cmap4 + 6);
            for (var i = 0; i < twice; i += 2) {
                if (c > U16(cmap4 + 14 + i)) continue;
                var first = U16(cmap4 + 16 + twice + i);
                if (c < first) return 0;
                var delta = U16(cmap4 + 16 + twice * 2 + i);
                var rangeAt = cmap4 + 16 + twice * 3 + i;
                var range = U16(rangeAt);
                if (range == 0) return c + delta & 0xFFFF;
                var glyph = U16(rangeAt + range + (c - first) * 2);
                return glyph == 0 ? 0 : glyph + delta & 0xFFFF;
            }
            return 0;
        }

        /// <summary>A letter's outlines and how far the next one starts, in ems; false when the font doesn't have it.</summary>
        public bool Letter(char c, out float advance, out List<List<Vector2>> rings) {
            rings = new List<List<Vector2>>();
            advance = 0f;
            try {
                var glyph = GlyphOf(c);
                if (glyph == 0) return false;
                advance = U16(tables["hmtx"].at + Mathf.Min(glyph, metrics - 1) * 4) / (float)perEm;
                Read(glyph, Matrix4x4.identity, rings, 0);
                for (var r = 0; r < rings.Count; r++) rings[r] = rings[r].Select(p => p / perEm).ToList();
                return true;
            }
            catch (Exception) { return false; }
        }

        private void Read(int glyph, Matrix4x4 map, List<List<Vector2>> rings, int deep) {
            var loca = tables["loca"].at;
            var from = longLoca ? (int)U32(loca + glyph * 4) : U16(loca + glyph * 2) * 2;
            var to = longLoca ? (int)U32(loca + glyph * 4 + 4) : U16(loca + glyph * 2 + 2) * 2;
            if (to <= from || deep > 5) return;
            var at = tables["glyf"].at + from;
            var contours = S16(at);
            at += 10;
            if (contours < 0) {
                // Made of other letters (an accent on an A).
                int flags;
                do {
                    flags = U16(at);
                    var part = U16(at + 2);
                    at += 4;
                    float dx, dy;
                    if ((flags & 1) != 0) { dx = S16(at); dy = S16(at + 2); at += 4; }
                    else { dx = (sbyte)U8(at); dy = (sbyte)U8(at + 1); at += 2; }
                    if ((flags & 2) == 0) dx = dy = 0f;   // (placed by point numbers: rare, left where it is)
                    float a = 1f, b = 0f, c = 0f, e = 1f;
                    float Next() { at += 2; return S16(at - 2) / 16384f; }
                    if ((flags & 8) != 0) a = e = Next();
                    else if ((flags & 0x40) != 0) { a = Next(); e = Next(); }
                    else if ((flags & 0x80) != 0) { a = Next(); b = Next(); c = Next(); e = Next(); }
                    var m = Matrix4x4.identity;
                    m.m00 = a; m.m10 = b; m.m01 = c; m.m11 = e; m.m03 = dx; m.m13 = dy;
                    Read(part, map * m, rings, deep + 1);
                } while ((flags & 0x20) != 0);
                return;
            }
            var ends = new int[contours];
            for (var i = 0; i < contours; i++) ends[i] = U16(at + i * 2);
            at += contours * 2;
            at += 2 + U16(at);
            var count = contours == 0 ? 0 : ends[contours - 1] + 1;
            var marks = new int[count];
            for (var i = 0; i < count; i++) {
                marks[i] = U8(at++);
                if ((marks[i] & 8) == 0) continue;
                var repeat = U8(at++);
                for (var mark = marks[i]; repeat > 0 && i + 1 < count; repeat--) marks[++i] = mark;
            }
            var x = new float[count];
            var y = new float[count];
            void Along(float[] into, int small, int same) {
                var v = 0;
                for (var i = 0; i < count; i++) {
                    if ((marks[i] & small) != 0) v += (marks[i] & same) != 0 ? U8(at++) : -U8(at++);
                    else if ((marks[i] & same) == 0) { v += S16(at); at += 2; }
                    into[i] = v;
                }
            }
            Along(x, 2, 16);
            Along(y, 4, 32);
            var first = 0;
            foreach (var end in ends) {
                var n = end - first + 1;
                if (n >= 3) {
                    var ring = new List<Vector2>();
                    Vector2 P(int i) => map.MultiplyPoint3x4(new Vector3(x[first + i % n], y[first + i % n], 0f));
                    bool On(int i) => (marks[first + i % n] & 1) != 0;
                    var start = Enumerable.Range(0, n).FirstOrDefault(On);
                    var pen = On(start) ? P(start) : (P(0) + P(n - 1)) / 2f;
                    var begin = On(start) ? start + 1 : 0;
                    ring.Add(pen);
                    for (var i = begin; i < begin + n - (On(start) ? 0 : 0); i++) {
                        if (On(i)) { pen = P(i); ring.Add(pen); continue; }
                        var control = P(i);
                        var next = On(i + 1) ? P(i + 1) : (control + P(i + 1)) / 2f;
                        for (var k = 1; k <= 5; k++) {
                            var t = k / 5f;
                            ring.Add((1 - t) * (1 - t) * pen + 2 * (1 - t) * t * control + t * t * next);
                        }
                        pen = next;
                        if (On(i + 1)) i++;
                    }
                    rings.Add(ring);
                }
                first = end + 1;
            }
        }

        // ------------------------------------------------------------------ the fonts on this computer

        private static System.Threading.Tasks.Task<List<(string name, string path)>> installed;

        /// <summary>Every TrueType font installed, by its full name.</summary>
        public static List<(string name, string path)> Installed() {
            LookForFonts();
            return installed.Result;
        }

        /// <summary>Starts reading their names on another thread (hundreds of files: about two seconds the first time).</summary>
        public static void LookForFonts() {
            if (installed != null) return;
            var paths = Font.GetPathsToOSFonts();
            installed = System.Threading.Tasks.Task.Run(() => Names(paths));
        }

        private static List<(string name, string path)> Names(string[] paths) {
            var found = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in paths) {
                if (!path.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".ttc", StringComparison.OrdinalIgnoreCase)) continue;
                var name = NameIn(path);
                if (!string.IsNullOrEmpty(name) && !found.ContainsKey(name)) found[name] = path;
            }
            return found.Select(f => (f.Key, f.Value)).ToList();
        }

        // The full name ("Old English Text MT") without reading the letters: the table list, then the name table.
        private static string NameIn(string path) {
            try {
                using var file = File.OpenRead(path);
                byte[] Bytes(long at, int count) {
                    var b = new byte[count];
                    file.Seek(at, SeekOrigin.Begin);
                    var got = 0;
                    while (got < count) {
                        var n = file.Read(b, got, count - got);
                        if (n <= 0) break;
                        got += n;
                    }
                    return b;
                }
                int W(byte[] b, int at) => b[at] << 8 | b[at + 1];
                long L(byte[] b, int at) => (long)W(b, at) << 16 | (long)W(b, at + 2);
                var top = Bytes(0, 16);
                long start = Encoding.ASCII.GetString(top, 0, 4) == "ttcf" ? L(top, 12) : 0;
                var list = Bytes(start, 12 + 64 * 16);
                long at = 0;
                var glyf = false;
                for (var i = 0; i < Math.Min(64, W(list, 4)); i++) {
                    var tag = Encoding.ASCII.GetString(list, 12 + i * 16, 4);
                    if (tag == "name") at = L(list, 12 + i * 16 + 8);
                    if (tag == "glyf") glyf = true;
                }
                if (at == 0 || !glyf) return null;
                var head = Bytes(at, 6);
                var records = Bytes(at + 6, W(head, 2) * 12);
                string best = null;
                for (var i = 0; i < W(head, 2); i++) {
                    if (W(records, i * 12 + 6) != 4) continue;   // 4: the full name
                    var platform = W(records, i * 12);
                    var english = platform == 3 && W(records, i * 12 + 4) == 0x409;
                    if (best != null && !english) continue;
                    var text = Bytes(at + W(head, 4) + W(records, i * 12 + 10), W(records, i * 12 + 8));
                    best = platform == 1 ? Encoding.ASCII.GetString(text) : Encoding.BigEndianUnicode.GetString(text);
                }
                return best?.Trim();
            }
            catch (Exception) { return null; }
        }
    }
}
