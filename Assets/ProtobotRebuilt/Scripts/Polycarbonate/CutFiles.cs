using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Protobot.Interface;
using SFB;
using UnityEngine;

namespace Protobot.Polycarb {
    // V2 (build 174, #25): the build's plastic pieces as flat cut files for a laser cutter or a CNC router: SVG (LightBurn,
    // Glowforge, xTool, Inkscape) or DXF (CNC CAM, CAD), laid out on the stock sheets as the Plastic sheets window shows
    // them (one file a sheet), at real size. Each piece's outline and holes are its top face's edges (a bent piece is cut
    // flat, then bent). Cut lines are red hairlines, as laser software expects.
    public static class CutFiles {
        public enum Format { Svg, Dxf }

        private static Format format = Format.Svg;
        private static bool millimeters;

        public static void Open() {
            var layout = SheetUsage.Plan();
            if (layout.pieces.Count == 0) {
                Interface.Interface.Say("No plastic pieces in this build to cut", false);
                return;
            }
            var dialog = Dialog.Open("Export for cutting", new Vector2(520f, 330f));
            Ui.Column(dialog.Body, 8f);
            void Build() {
                foreach (Transform child in dialog.Body) UnityEngine.Object.Destroy(child.gameObject);
                Dialog.Heading(dialog.Body, "Format");
                ToolOptions.Segmented(Dialog.Row(dialog.Body, ""), new[] { "SVG (laser cutters)", "DXF (CNC, CAD)" }, (int)format, i => {
                    format = (Format)i;
                    Build();
                });
                Dialog.Heading(dialog.Body, "Units");
                ToolOptions.Segmented(Dialog.Row(dialog.Body, ""), new[] { "Inches", "Millimeters" }, millimeters ? 1 : 0, i => {
                    millimeters = i == 1;
                    Build();
                });
                var sheets = layout.pieces.Where(p => p.sheet >= 0).Select(p => p.sheet).Distinct().Count();
                var loose = layout.pieces.Count(p => p.sheet < 0);
                var what = layout.pieces.Count + (layout.pieces.Count == 1 ? " piece" : " pieces") + " laid out on " + sheets
                           + (sheets == 1 ? " sheet" : " sheets") + " of " + Size(SheetUsage.Sheet) + (sheets > 1 ? " (a file each)" : "")
                           + (loose > 0 ? "; " + loose + " too big for the sheet in files of their own" : "") + ".";
                var note = Ui.Text(dialog.Body, "Note", what + " Bent pieces are cut flat.", Theme.FontSmall, Theme.TextDim);
                note.textWrappingMode = TMPro.TextWrappingModes.Normal;
                note.Size(-1, 40f);
            }
            Build();
            var export = Ui.Button(dialog.Footer, "Export", "Export…", () => {
                dialog.Close();
                Export(SheetUsage.Plan());
            }, true, 6f);
            export.Size(120f, 34f);
        }

        private static string Size(Vector2 sheet) => Inch.Format(sheet.x) + " x " + Inch.Format(sheet.y);

        private static void Export(SheetUsage.Layout layout) {
            var extension = format == Format.Svg ? "svg" : "dxf";
            var name = Builds.ModelExport.BuildName() + " plastic";
            var path = StandaloneFileBrowser.SaveFilePanel("Export plastic for cutting", "", name, extension);
            InputEvents.TextInput.AfterFileWindow();
            if (string.IsNullOrEmpty(path)) {
                Interface.Interface.Say("Export cancelled", false);
                return;
            }
            try {
                var files = Write(layout, path, format, millimeters);
                Interface.Interface.Announce("Exported " + layout.pieces.Count + (layout.pieces.Count == 1 ? " piece" : " pieces") + " to "
                                             + (files.Count == 1 ? Path.GetFileName(files[0]) : files.Count + " files") + (millimeters ? " in mm" : " in inches"));
            }
            catch (Exception e) {
                Debug.LogException(e);
                Interface.Interface.Say("Couldn't export: " + e.Message, false);
            }
        }

        /// <summary>A sheet's worth of cut loops, in inches with y up, and its size.</summary>
        public class Sheet {
            public Vector2 size;
            public List<List<Vector2>> loops = new();
        }

        /// <summary>The layout as sheets of loops: the stock sheets in use, then a sheet per piece too big for one.</summary>
        public static List<Sheet> Sheets(SheetUsage.Layout layout) {
            var result = new List<Sheet>();
            var count = layout.pieces.Count(p => p.sheet >= 0) == 0 ? 0 : layout.pieces.Where(p => p.sheet >= 0).Max(p => p.sheet) + 1;
            for (var s = 0; s < count; s++) {
                var sheet = new Sheet { size = SheetUsage.Sheet };
                foreach (var piece in layout.pieces.Where(p => p.sheet == s))
                    foreach (var loop in Loops(piece))
                        sheet.loops.Add(loop.Select(p => SheetUsage.OnSheet(piece, p)).ToList());
                if (sheet.loops.Count > 0) result.Add(sheet);
            }
            foreach (var piece in layout.pieces.Where(p => p.sheet < 0)) {
                piece.position = Vector2.zero;
                piece.turned = false;
                var loops = Loops(piece).Select(l => l.Select(p => SheetUsage.OnSheet(piece, p)).ToList()).ToList();
                if (loops.Count == 0) continue;
                var max = loops.SelectMany(l => l).Aggregate(Vector2.zero, Vector2.Max);
                result.Add(new Sheet { size = max + new Vector2(SheetUsage.Gap / 2f, SheetUsage.Gap / 2f), loops = loops });
            }
            return result;
        }

        /// <summary>A piece's cut loops in its own top view: its outline and every hole, from the top face's edges that only
        /// one top triangle has.</summary>
        public static List<List<Vector2>> Loops(SheetUsage.Piece piece) {
            var count = new Dictionary<(int, int), int>();
            var next = new Dictionary<int, List<int>>();
            for (var t = 0; t + 2 < piece.top.Count; t += 3)
                for (var k = 0; k < 3; k++) {
                    int a = piece.top[t + k], b = piece.top[t + (k + 1) % 3];
                    var key = a < b ? (a, b) : (b, a);
                    count[key] = count.TryGetValue(key, out var n) ? n + 1 : 1;
                }
            for (var t = 0; t + 2 < piece.top.Count; t += 3)
                for (var k = 0; k < 3; k++) {
                    int a = piece.top[t + k], b = piece.top[t + (k + 1) % 3];
                    if (count[a < b ? (a, b) : (b, a)] != 1) continue;
                    if (!next.TryGetValue(a, out var list)) next[a] = list = new List<int>();
                    list.Add(b);
                }
            var loops = new List<List<Vector2>>();
            var used = new HashSet<(int, int)>();
            foreach (var start in next.Keys.ToList())
                foreach (var first in next[start]) {
                    if (used.Contains((start, first))) continue;
                    var loop = new List<Vector2> { piece.points[start] };
                    used.Add((start, first));
                    var at = first;
                    var guard = 0;
                    while (at != start && guard++ < 100000) {
                        loop.Add(piece.points[at]);
                        if (!next.TryGetValue(at, out var outs)) break;
                        var go = outs.FirstOrDefault(o => !used.Contains((at, o)));
                        if (!outs.Any(o => !used.Contains((at, o)))) break;
                        used.Add((at, go));
                        at = go;
                    }
                    if (at == start && loop.Count >= 3) loops.Add(Simplify(loop));
                }
            return loops;
        }

        // Points that lie on the line through their neighbours add nothing to a cut.
        private static List<Vector2> Simplify(List<Vector2> loop) {
            var kept = new List<Vector2>();
            for (var i = 0; i < loop.Count; i++) {
                var a = loop[(i + loop.Count - 1) % loop.Count];
                var b = loop[i];
                var c = loop[(i + 1) % loop.Count];
                if ((b - a).sqrMagnitude < 1e-10f) continue;
                var cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                if (Mathf.Abs(cross) > 1e-7f * Mathf.Max(1e-4f, (c - a).magnitude)) kept.Add(b);
            }
            return kept.Count >= 3 ? kept : loop;
        }

        /// <summary>Writes the files (path, or "name sheet N.ext" when there are several) and returns their paths.</summary>
        public static List<string> Write(SheetUsage.Layout layout, string path, Format format, bool mm) {
            var sheets = Sheets(layout);
            var files = new List<string>();
            var folder = Path.GetDirectoryName(path) ?? "";
            var stem = Path.GetFileNameWithoutExtension(path);
            var ext = Path.GetExtension(path);
            if (string.IsNullOrEmpty(ext)) ext = format == Format.Svg ? ".svg" : ".dxf";
            for (var i = 0; i < sheets.Count; i++) {
                var file = sheets.Count == 1 ? Path.Combine(folder, stem + ext) : Path.Combine(folder, stem + " sheet " + (i + 1) + ext);
                File.WriteAllText(file, format == Format.Svg ? Svg(sheets[i], mm) : Dxf(sheets[i], mm), new UTF8Encoding(false));
                files.Add(file);
            }
            return files;
        }

        private static string F(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);

        public static string Svg(Sheet sheet, bool mm) {
            var k = mm ? 25.4f : 1f;
            var unit = mm ? "mm" : "in";
            float w = sheet.size.x * k, h = sheet.size.y * k;
            var b = new StringBuilder();
            b.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            b.AppendLine("<!-- Protobot " + Application.version + ": plastic pieces, " + F(w) + " x " + F(h) + " " + unit + ". Red lines are cuts. -->");
            b.AppendLine("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"" + F(w) + unit + "\" height=\"" + F(h) + unit + "\" viewBox=\"0 0 " + F(w) + " " + F(h) + "\">");
            b.AppendLine("  <g id=\"cut\" fill=\"none\" stroke=\"#ff0000\" stroke-width=\"" + F(0.001f * k) + "\">");
            foreach (var loop in sheet.loops) {
                b.Append("    <path d=\"M");
                for (var i = 0; i < loop.Count; i++) {
                    if (i > 0) b.Append(" L");
                    b.Append(F(loop[i].x * k)).Append(' ').Append(F(h - loop[i].y * k));   // SVG's y runs down
                }
                b.AppendLine(" Z\"/>");
            }
            b.AppendLine("  </g>");
            b.AppendLine("</svg>");
            return b.ToString();
        }

        // DXF R12 (read by every CAD and CAM program): a closed POLYLINE per loop on layer CUT.
        public static string Dxf(Sheet sheet, bool mm) {
            var k = mm ? 25.4f : 1f;
            var b = new StringBuilder();
            void Pair(int code, string value) => b.Append(code).Append("\r\n").Append(value).Append("\r\n");
            Pair(0, "SECTION"); Pair(2, "HEADER");
            Pair(9, "$ACADVER"); Pair(1, "AC1009");
            Pair(9, "$INSUNITS"); Pair(70, mm ? "4" : "1");
            Pair(9, "$EXTMIN"); Pair(10, "0"); Pair(20, "0"); Pair(30, "0");
            Pair(9, "$EXTMAX"); Pair(10, F(sheet.size.x * k)); Pair(20, F(sheet.size.y * k)); Pair(30, "0");
            Pair(0, "ENDSEC");
            Pair(0, "SECTION"); Pair(2, "TABLES");
            Pair(0, "TABLE"); Pair(2, "LAYER"); Pair(70, "1");
            Pair(0, "LAYER"); Pair(2, "CUT"); Pair(70, "0"); Pair(62, "1"); Pair(6, "CONTINUOUS");
            Pair(0, "ENDTAB");
            Pair(0, "ENDSEC");
            Pair(0, "SECTION"); Pair(2, "ENTITIES");
            foreach (var loop in sheet.loops) {
                Pair(0, "POLYLINE"); Pair(8, "CUT"); Pair(66, "1"); Pair(10, "0"); Pair(20, "0"); Pair(30, "0"); Pair(70, "1");
                foreach (var p in loop) {
                    Pair(0, "VERTEX"); Pair(8, "CUT"); Pair(10, F(p.x * k)); Pair(20, F(p.y * k)); Pair(30, "0");
                }
                Pair(0, "SEQEND"); Pair(8, "CUT");
            }
            Pair(0, "ENDSEC");
            Pair(0, "EOF");
            return b.ToString();
        }
    }
}
