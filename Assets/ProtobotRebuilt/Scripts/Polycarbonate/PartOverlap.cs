using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Polycarb {
    // V2 (build 203, #44): the shape of a part inside a sheet's thickness, seen square on: what has to be cut away for the
    // part to go through. Not one slice: a part that gets wider inside the plastic is taken at its widest.
    // How: the outline of that shape can only run along (1) the part's section at the sheet's two faces and (2) the part's
    // own edges between them where its surface turns from facing up to facing down. Those are drawn flat, split where they
    // cross into areas (Areas), and each area is asked with a line straight through the part: is there any of the part
    // between the two faces there? Asking the part itself, area by area, keeps it right for models made of several bodies
    // through each other (a motor), which a plain section gets wrong.
    public static class PartOverlap {
        /// <summary>A part's triangles, corners at one place made one (inches, any frame; +z out of the sheet).</summary>
        public class Solid {
            public Vector3[] vertices;
            public int[] triangles;
            public bool gaps;   // its skin isn't closed (some of the VEX electronics)

            public static Solid Of(IList<Vector3> source, IList<int> sourceTriangles) {
                var ids = new Dictionary<Vector3Int, int>();
                var welded = new List<Vector3>();
                var map = new int[source.Count];
                for (var i = 0; i < source.Count; i++) {
                    var key = Vector3Int.RoundToInt(source[i] * 5000f);
                    if (!ids.TryGetValue(key, out var id)) {
                        ids[key] = id = welded.Count;
                        welded.Add(source[i]);
                    }
                    map[i] = id;
                }
                var kept = new List<int>(sourceTriangles.Count);
                for (var t = 0; t + 2 < sourceTriangles.Count; t += 3) {
                    int a = map[sourceTriangles[t]], b = map[sourceTriangles[t + 1]], c = map[sourceTriangles[t + 2]];
                    if (a == b || b == c || a == c) continue;
                    kept.Add(a);
                    kept.Add(b);
                    kept.Add(c);
                }
                // Closed: every edge is walked as often one way as the other.
                var walked = new Dictionary<long, int>(Geometry.EdgeKeys.Comparer);
                void Walk(int a, int b) {
                    var key = Geometry.EdgeKeys.Of(a, b);
                    walked.TryGetValue(key, out var n);
                    walked[key] = n + (a < b ? 1 : -1);
                }
                for (var t = 0; t < kept.Count; t += 3) {
                    Walk(kept[t], kept[t + 1]);
                    Walk(kept[t + 1], kept[t + 2]);
                    Walk(kept[t + 2], kept[t]);
                }
                return new Solid { vertices = welded.ToArray(), triangles = kept.ToArray(), gaps = walked.Values.Any(n => n != 0) };
            }
        }

        private const float Skin = 0.002f;   // a part resting on the sheet touches it: only what's really inside counts

        /// <summary>The outlines (outer ones counter-clockwise, openings clockwise) of the part between two heights;
        /// <paramref name="pose"/> takes the solid's points to the sheet (x, y on it, z above it).</summary>
        public static List<List<Vector2>> Between(Solid solid, Matrix4x4 pose, float low, float high) {
            low += Skin;
            high -= Skin;
            if (high <= low || solid.triangles.Length == 0) return new List<List<Vector2>>();
            var v = new Vector3[solid.vertices.Length];
            for (var i = 0; i < v.Length; i++) v[i] = pose.MultiplyPoint3x4(solid.vertices[i]);
            var tri = solid.triangles;
            var flip = pose.determinant < 0f ? -1 : 1;
            var segments = new List<(Vector2 a, Vector2 b)>();
            // Each edge: how the triangles on its two sides face (+1 up, -1 down, 0 upright).
            var edges = new Dictionary<long, (int first, int count, bool turns)>(Geometry.EdgeKeys.Comparer);
            var columns = new Columns(v, tri, flip, solid.gaps);
            void Side(int a, int b, int facing) {
                var key = Geometry.EdgeKeys.Of(a, b);
                if (edges.TryGetValue(key, out var e)) edges[key] = (e.first, e.count + 1, e.turns || e.first != facing);
                else edges[key] = (facing, 1, false);
            }
            for (var t = 0; t < tri.Length; t += 3) {
                int i0 = tri[t], i1 = tri[t + 1], i2 = tri[t + 2];
                Vector3 a = v[i0], b = v[i1], c = v[i2];
                var top = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                var bottom = Mathf.Min(a.z, Mathf.Min(b.z, c.z));
                if (top < low || bottom > high) continue;
                var n = Vector3.Cross(b - a, c - a);
                var facing = Mathf.Abs(n.z) < 1e-4f * n.magnitude ? 0 : n.z > 0f ? 1 : -1;
                Side(i0, i1, facing);
                Side(i1, i2, facing);
                Side(i2, i0, facing);
                Cut(v, i0, i1, i2, low, segments);
                Cut(v, i0, i1, i2, high, segments);
            }
            foreach (var (key, e) in edges) {
                if (e.count == 2 && !e.turns) continue;
                var (i, j) = ((int)(key >> 32), (int)(key & 0xffffffff));
                Vector3 a = v[i], b = v[j];
                if (a.z > b.z) (a, b) = (b, a);
                if (b.z < low || a.z > high) continue;
                if (b.z - a.z > 1e-7f) {
                    var d = b - a;
                    var from = a.z < low ? a + d * ((low - a.z) / d.z) : a;
                    var to = b.z > high ? a + d * ((high - a.z) / d.z) : b;
                    (a, b) = (from, to);
                }
                segments.Add((a, b));
            }
            return Areas.Outline(segments, p => columns.Inside(p, low, high), 1f);
        }

        // Where a triangle crosses a height. The corners are taken in one order for both triangles on an edge, so their
        // cuts end at exactly the same place.
        private static void Cut(Vector3[] v, int i0, int i1, int i2, float z, List<(Vector2, Vector2)> segments) {
            Vector2? first = null;
            void Edge(int i, int j) {
                if (i > j) (i, j) = (j, i);
                Vector3 a = v[i], b = v[j];
                if (a.z >= z == b.z >= z) return;
                var t = (z - a.z) / (b.z - a.z);
                var p = new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
                if (first == null) first = p;
                else segments.Add((first.Value, p));
            }
            Edge(i0, i1);
            Edge(i1, i2);
            Edge(i2, i0);
        }

        // The triangles by where they are on the sheet, for asking what a straight line down through the part meets.
        private class Columns {
            private readonly Vector3[] v;
            private readonly int[] tri;
            private readonly int flip;
            private readonly bool gaps;
            private readonly Vector2 min;
            private readonly float cell;
            private readonly int nx, ny;
            private readonly List<int>[] cells;

            public Columns(Vector3[] vertices, int[] triangles, int flipped, bool open) {
                gaps = open;
                v = vertices;
                tri = triangles;
                flip = flipped;
                min = new Vector2(float.MaxValue, float.MaxValue);
                var max = -min;
                foreach (var p in v) {
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
                var size = max - min;
                cell = Mathf.Max(0.01f, Mathf.Max(size.x, size.y) / 64f);
                nx = Mathf.Clamp(Mathf.CeilToInt(size.x / cell), 1, 65);
                ny = Mathf.Clamp(Mathf.CeilToInt(size.y / cell), 1, 65);
                cells = new List<int>[nx * ny];
                for (var t = 0; t < tri.Length; t += 3) {
                    Vector2 a = v[tri[t]], b = v[tri[t + 1]], c = v[tri[t + 2]];
                    var lo = Vector2.Min(a, Vector2.Min(b, c));
                    var hi = Vector2.Max(a, Vector2.Max(b, c));
                    for (var x = X(lo.x); x <= X(hi.x); x++)
                        for (var y = Y(lo.y); y <= Y(hi.y); y++)
                            (cells[x + y * nx] ??= new List<int>()).Add(t);
                }
            }

            private int X(float x) => Mathf.Clamp((int)((x - min.x) / cell), 0, nx - 1);
            private int Y(float y) => Mathf.Clamp((int)((y - min.y) / cell), 0, ny - 1);

            public bool Inside(Vector2 p, float low, float high) {
                if (p.x < min.x || p.y < min.y || p.x > min.x + nx * cell || p.y > min.y + ny * cell) return false;
                var list = cells[X(p.x) + Y(p.y) * nx];
                if (list == null) return false;
                int above = 0, below = 0;
                foreach (var t in list) {
                    Vector3 a = v[tri[t]], b = v[tri[t + 1]], c = v[tri[t + 2]];
                    double ab = Edge(a, b, p), bc = Edge(b, c, p), ca = Edge(c, a, p);
                    if (!(ab > 0 && bc > 0 && ca > 0) && !(ab < 0 && bc < 0 && ca < 0)) continue;
                    var area = ab + bc + ca;
                    var z = (a.z * bc + b.z * ca + c.z * ab) / area;
                    if (z > low && z < high) return true;     // its surface is in the sheet here
                    var way = (area > 0 ? 1 : -1) * flip;
                    if (z >= high) above += way;
                    else below -= way;
                }
                // No surface between the faces: all inside the part, or all outside it.
                if (!gaps && above != 0 == (below != 0)) return above != 0;
                // A model with gaps in its skin (the motor: open where its screws and cable go in) can look solid from
                // one side and open from the other: then all of the skin round the point decides.
                return Around(new Vector3(p.x, p.y, (low + high) / 2f)) > 0.5;
            }

            // How much of the part's skin is round a point: 1 inside a closed one, 0 outside, nearly so with small gaps
            // (the sum of the solid angles its triangles are seen under).
            private double Around(Vector3 p) {
                var sum = 0d;
                for (var t = 0; t < tri.Length; t += 3) {
                    Vector3 a = v[tri[t]] - p, b = v[tri[t + 1]] - p, c = v[tri[t + 2]] - p;
                    float la = a.magnitude, lb = b.magnitude, lc = c.magnitude;
                    var side = a.x * (b.y * c.z - b.z * c.y) + a.y * (b.z * c.x - b.x * c.z) + a.z * (b.x * c.y - b.y * c.x);
                    var across = la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(b, c) * la + Vector3.Dot(c, a) * lb;
                    sum += Math.Atan2(side, across);
                }
                return Math.Abs(sum) / (2 * Math.PI);
            }

            private static double Edge(Vector3 a, Vector3 b, Vector2 p) =>
                ((double)b.x - a.x) * ((double)p.y - a.y) - ((double)b.y - a.y) * ((double)p.x - a.x);
        }

        /// <summary>Several outlines as one: what's inside any of them.</summary>
        public static List<List<Vector2>> Union(List<List<List<Vector2>>> shapes) {
            if (shapes.Count == 1) return shapes[0];
            return Areas.Outline(shapes.SelectMany(s => s).SelectMany(Sides), p => shapes.Any(s => Inside(s, p)));
        }

        public static IEnumerable<(Vector2 a, Vector2 b)> Sides(List<Vector2> loop) {
            for (var i = 0; i < loop.Count; i++) yield return (loop[i], loop[(i + 1) % loop.Count]);
        }

        /// <summary>How many times the outlines go round a point (outer +, openings -).</summary>
        public static int Winding(List<List<Vector2>> loops, Vector2 p) {
            var winding = 0;
            foreach (var loop in loops)
                for (int i = 0, j = loop.Count - 1; i < loop.Count; j = i++) {
                    Vector2 a = loop[j], b = loop[i];
                    if (a.y <= p.y == b.y <= p.y) continue;
                    var side = ((double)b.x - a.x) * ((double)p.y - a.y) - ((double)p.x - a.x) * ((double)b.y - a.y);
                    if (b.y > a.y && side > 0) winding++;
                    else if (b.y < a.y && side < 0) winding--;
                }
            return winding;
        }

        public static bool Inside(List<List<Vector2>> loops, Vector2 p) => Winding(loops, p) > 0;

        /// <summary>The outlines grown by a clearance all round (openings shrink). Corners stay sharp.</summary>
        public static List<List<Vector2>> Grow(List<List<Vector2>> loops, float by) {
            if (by <= 1e-5f || loops.Count == 0) return loops;
            var grown = new List<List<Vector2>>();
            foreach (var loop in loops) {
                var made = new List<Vector2>();
                var n = loop.Count;
                for (var i = 0; i < n; i++) {
                    Vector2 before = loop[(i - 1 + n) % n], at = loop[i], after = loop[(i + 1) % n];
                    Vector2 u = (at - before).normalized, w = (after - at).normalized;
                    Vector2 nu = new(u.y, -u.x), nw = new(w.y, -w.x);    // out of the shape (it's on the left)
                    var turn = u.x * w.y - u.y * w.x;
                    var half = nu + nw;
                    if (turn >= -1e-4f && half.sqrMagnitude > 0.35f) {
                        // An outside corner (or straight on): where the two moved sides meet.
                        made.Add(at + half * (2f * by / half.sqrMagnitude));
                    }
                    else if (turn >= -1e-4f) {
                        // Very sharp: cut across instead of a long spike.
                        made.Add(at + (nu + u * 0.6f) * by);
                        made.Add(at + (nw - w * 0.6f) * by);
                    }
                    else {
                        // An inside corner: both moved ends, by way of the corner. Where they cross over goes away below.
                        made.Add(at + nu * by);
                        made.Add(at);
                        made.Add(at + nw * by);
                    }
                }
                grown.Add(made);
            }
            return Areas.Outline(grown.SelectMany(Sides), p => Winding(grown, p) > 0);
        }
    }

    // V2 (build 203, #44): crossing lines cut up into the areas between them, and the outline of the areas that are wanted.
    // (Regions does this for a sketch's few curves; this one is for a model's thousands of edges.)
    public static class Areas {
        private const double Same = 1.5e-4;   // points this near are one

        public static List<List<Vector2>> Outline(IEnumerable<(Vector2 a, Vector2 b)> source, Func<Vector2, bool> wanted, float bridge = 0f) {
            var px = new List<double>();
            var py = new List<double>();
            var ids = new Dictionary<(long, long), int>();
            int Point(double x, double y) {
                long kx = (long)Math.Round(x / Same), ky = (long)Math.Round(y / Same);
                var best = -1;
                var nearest = Same * Same;
                for (var dx = -1; dx <= 1; dx++)
                    for (var dy = -1; dy <= 1; dy++) {
                        if (!ids.TryGetValue((kx + dx, ky + dy), out var near)) continue;
                        double ex = px[near] - x, ey = py[near] - y;
                        if (ex * ex + ey * ey >= nearest) continue;
                        nearest = ex * ex + ey * ey;
                        best = near;
                    }
                if (best >= 0) return best;
                ids[(kx, ky)] = px.Count;
                px.Add(x);
                py.Add(y);
                return px.Count - 1;
            }
            var lines = new List<(int a, int b)>();
            var seen = new HashSet<(int, int)>();
            foreach (var (a, b) in source) {
                int i = Point(a.x, a.y), j = Point(b.x, b.y);
                if (i != j && seen.Add(i < j ? (i, j) : (j, i))) lines.Add((i, j));
            }
            if (lines.Count < 3) return new List<List<Vector2>>();

            // Split where they cross. Points made can join lines passing by, so it's done until nothing new comes.
            void Cross() {
                for (var pass = 0; pass < 4; pass++) {
                    var pieces = Split(lines, px, py, Point);
                    var same = pieces.Count == lines.Count;
                    lines = pieces;
                    if (same) break;
                }
            }
            Cross();
            if (bridge > 0f && Bridge(lines, px, py, bridge)) Cross();

            // Loose ends bound nothing.
            var degree = new int[px.Count];
            foreach (var (a, b) in lines) {
                degree[a]++;
                degree[b]++;
            }
            for (var gone = 1; gone > 0;)
                gone = lines.RemoveAll(l => {
                    if (degree[l.a] > 1 && degree[l.b] > 1) return false;
                    degree[l.a]--;
                    degree[l.b]--;
                    return true;
                });
            if (lines.Count < 3) return new List<List<Vector2>>();

            // Half-edges 2k (a to b) and 2k+1 (b to a); the area on each one's left.
            var count = lines.Count * 2;
            int From(int h) => (h & 1) == 0 ? lines[h >> 1].a : lines[h >> 1].b;
            int To(int h) => From(h ^ 1);
            var way = new double[count];
            for (var h = 0; h < count; h++) way[h] = Math.Atan2(py[To(h)] - py[From(h)], px[To(h)] - px[From(h)]);
            var around = new List<int>[px.Count];
            for (var h = 0; h < count; h++) (around[From(h)] ??= new List<int>()).Add(h);
            var next = new int[count];
            foreach (var list in around) {
                if (list == null) continue;
                list.Sort((x, y) => way[x].CompareTo(way[y]));
                for (var k = 0; k < list.Count; k++) next[list[k] ^ 1] = list[(k - 1 + list.Count) % list.Count];
            }
            var finder = new Finder(lines, px, py);
            var area = new int[count];
            for (var h = 0; h < count; h++) area[h] = -1;
            var beside = new List<Vector2>();
            for (var h = 0; h < count; h++) {
                if (area[h] >= 0) continue;
                var id = beside.Count;
                var longest = h;
                var length = 0.0;
                var g = h;
                do {
                    area[g] = id;
                    double dx = px[To(g)] - px[From(g)], dy = py[To(g)] - py[From(g)];
                    if (dx * dx + dy * dy > length) {
                        length = dx * dx + dy * dy;
                        longest = g;
                    }
                    g = next[g];
                } while (g != h);
                beside.Add(finder.Beside(longest, From(longest), To(longest)));
            }
            var want = new bool[beside.Count];
            System.Threading.Tasks.Parallel.For(0, want.Length, i => want[i] = wanted(beside[i]));
            // (An area with others inside it is walked round once for each edge ring; each ring asks beside its own edge,
            // which is in the same area, so they agree.)

            bool Border(int h) => want[area[h]] && !want[area[h ^ 1]];
            var used = new bool[count];
            var loops = new List<List<Vector2>>();
            for (var h = 0; h < count; h++) {
                if (used[h] || !Border(h)) continue;
                var loop = new List<Vector2>();
                var g = h;
                var guard = 0;
                do {
                    used[g] = true;
                    loop.Add(new Vector2((float)px[From(g)], (float)py[From(g)]));
                    var on = next[g];
                    for (var turns = 0; !Border(on) && turns < 256; turns++) on = next[on ^ 1];
                    g = on;
                } while (g != h && !used[g] && ++guard < 200000);
                if (loop.Count >= 3 && Mathf.Abs(Regions.SignedArea(loop)) > 2e-4f) loops.Add(loop);
            }
            return loops;
        }

        // Loose ends joined to the nearest ends each way round, so a gap in a model's skin (the motor's, where its screws and cable go in) doesn't
        // let its inside run out into the outside. A line too many does no harm: it only makes two areas of one.
        private static bool Bridge(List<(int a, int b)> lines, List<double> px, List<double> py, float reach) {
            var degree = new int[px.Count];
            foreach (var (a, b) in lines) {
                degree[a]++;
                degree[b]++;
            }
            var loose = Enumerable.Range(0, px.Count).Where(i => degree[i] == 1).ToList();
            if (loose.Count < 2 || loose.Count > 1500) return false;
            var had = lines.Count;
            const int Ways = 8;
            var near = new int[Ways];
            var far = new double[Ways];
            foreach (var i in loose) {
                for (var k = 0; k < Ways; k++) {
                    near[k] = -1;
                    far[k] = (double)reach * reach;
                }
                for (var j = 0; j < px.Count; j++) {
                    double dx = px[j] - px[i], dy = py[j] - py[i];
                    var d = dx * dx + dy * dy;
                    if (degree[j] == 0 || j == i || d >= (double)reach * reach) continue;
                    var k = Math.Min(Ways - 1, (int)((Math.Atan2(dy, dx) / Math.PI + 1) / 2 * Ways));
                    if (d >= far[k]) continue;
                    far[k] = d;
                    near[k] = j;
                }
                foreach (var j in near)
                    if (j >= 0) lines.Add((i, j));
            }
            return lines.Count > had;
        }

        private static List<(int a, int b)> Split(List<(int a, int b)> lines, List<double> px, List<double> py, Func<double, double, int> point) {
            var grid = new Grid(lines, px, py);
            var cuts = new List<(double t, int point)>[lines.Count];
            void Add(int line, double t, int p) {
                if (p == lines[line].a || p == lines[line].b) return;
                (cuts[line] ??= new List<(double, int)>()).Add((t, p));
            }
            grid.Pairs((i, j) => {
                var (a, b) = lines[i];
                var (c, d) = lines[j];
                double ax = px[a], ay = py[a], bx = px[b], by = py[b], cx = px[c], cy = py[c], dx = px[d], dy = py[d];
                if (Math.Max(ax, bx) + Same < Math.Min(cx, dx) || Math.Max(cx, dx) + Same < Math.Min(ax, bx)
                    || Math.Max(ay, by) + Same < Math.Min(cy, dy) || Math.Max(cy, dy) + Same < Math.Min(ay, by)) return;
                double rx = bx - ax, ry = by - ay, sx = dx - cx, sy = dy - cy;
                double lr = Math.Sqrt(rx * rx + ry * ry), ls = Math.Sqrt(sx * sx + sy * sy);
                // An end of one lying on the other (this is also how lines along each other are split).
                var touched = false;
                void End(int line, int p, double ox, double oy, double vx, double vy, double l) {
                    double qx = px[p] - ox, qy = py[p] - oy;
                    var t = (qx * vx + qy * vy) / (l * l);
                    if (t < -Same / l || t > 1 + Same / l || Math.Abs(qx * vy - qy * vx) / l > Same) return;
                    touched = true;
                    if (t > 0 && t < 1) Add(line, t, p);
                }
                End(i, c, ax, ay, rx, ry, lr);
                End(i, d, ax, ay, rx, ry, lr);
                End(j, a, cx, cy, sx, sy, ls);
                End(j, b, cx, cy, sx, sy, ls);
                if (touched) return;
                var den = rx * sy - ry * sx;
                if (Math.Abs(den) < 1e-9 * lr * ls) return;
                var u = ((cx - ax) * sy - (cy - ay) * sx) / den;
                var w = ((cx - ax) * ry - (cy - ay) * rx) / den;
                if (u <= 0 || u >= 1 || w <= 0 || w >= 1) return;
                var made = point(ax + rx * u, ay + ry * u);
                Add(i, u, made);
                Add(j, w, made);
            });
            var result = new List<(int, int)>(lines.Count);
            var seen = new HashSet<(int, int)>();
            void Piece(int a, int b) {
                if (a != b && seen.Add(a < b ? (a, b) : (b, a))) result.Add((a, b));
            }
            for (var i = 0; i < lines.Count; i++) {
                if (cuts[i] == null) {
                    Piece(lines[i].a, lines[i].b);
                    continue;
                }
                cuts[i].Sort((x, y) => x.t.CompareTo(y.t));
                var at = lines[i].a;
                foreach (var (_, p) in cuts[i]) {
                    Piece(at, p);
                    at = p;
                }
                Piece(at, lines[i].b);
            }
            return result;
        }

        // Lines by where they are.
        private class Grid {
            public readonly double x0, y0, cell;
            public readonly int nx, ny;
            public readonly List<int>[] cells;
            private readonly List<(int a, int b)> lines;
            private readonly List<double> px, py;

            public Grid(List<(int a, int b)> source, List<double> xs, List<double> ys) {
                lines = source;
                px = xs;
                py = ys;
                double x1 = double.MinValue, y1 = double.MinValue;
                x0 = y0 = double.MaxValue;
                foreach (var (a, b) in lines)
                    foreach (var p in new[] { a, b }) {
                        x0 = Math.Min(x0, px[p]);
                        y0 = Math.Min(y0, py[p]);
                        x1 = Math.Max(x1, px[p]);
                        y1 = Math.Max(y1, py[p]);
                    }
                var across = Math.Max(16, Math.Min(160, Math.Sqrt(lines.Count) * 1.5));
                cell = Math.Max(1e-3, Math.Max(x1 - x0, y1 - y0) / across);
                nx = (int)((x1 - x0) / cell) + 1;
                ny = (int)((y1 - y0) / cell) + 1;
                cells = new List<int>[nx * ny];
                for (var i = 0; i < lines.Count; i++) {
                    var (a, b) = lines[i];
                    int xa = X(Math.Min(px[a], px[b]) - Same), xb = X(Math.Max(px[a], px[b]) + Same);
                    int ya = Y(Math.Min(py[a], py[b]) - Same), yb = Y(Math.Max(py[a], py[b]) + Same);
                    double dx = px[b] - px[a], dy = py[b] - py[a], l = Math.Sqrt(dx * dx + dy * dy);
                    for (var x = xa; x <= xb; x++)
                        for (var y = ya; y <= yb; y++) {
                            // (a slanting line's box holds many cells it doesn't go through)
                            var off = Math.Abs((x0 + (x + 0.5) * cell - px[a]) * dy - (y0 + (y + 0.5) * cell - py[a]) * dx) / l;
                            if (off < cell * 0.75) (cells[x + y * nx] ??= new List<int>()).Add(i);
                        }
                }
            }

            public int X(double x) => Math.Max(0, Math.Min(nx - 1, (int)((x - x0) / cell)));
            public int Y(double y) => Math.Max(0, Math.Min(ny - 1, (int)((y - y0) / cell)));

            public void Pairs(Action<int, int> each) {
                var done = new HashSet<long>(Geometry.EdgeKeys.Comparer);
                foreach (var list in cells) {
                    if (list == null) continue;
                    for (var i = 0; i < list.Count; i++)
                        for (var j = i + 1; j < list.Count; j++)
                            if (done.Add(((long)list[i] << 32) | (uint)list[j])) each(list[i], list[j]);
                }
            }
        }

        // A point just to the left of an edge, with no other line between.
        private class Finder {
            private readonly List<(int a, int b)> lines;
            private readonly List<double> px, py;
            private readonly Grid grid;

            public Finder(List<(int a, int b)> source, List<double> xs, List<double> ys) {
                lines = source;
                px = xs;
                py = ys;
                grid = new Grid(lines, px, py);
            }

            public Vector2 Beside(int half, int from, int to) {
                double dx = px[to] - px[from], dy = py[to] - py[from], l = Math.Sqrt(dx * dx + dy * dy);
                double nx = -dy / l, ny = dx / l;
                // (not the middle: that's often straight under another edge of the model)
                double x = px[from] + dx * 0.4142, y = py[from] + dy * 0.4142;
                var reach = Math.Min(0.05, l);
                foreach (var i in Near(x, y, nx, ny, reach)) {
                    if (i == half >> 1) continue;
                    double cx = px[lines[i].a], cy = py[lines[i].a], sx = px[lines[i].b] - cx, sy = py[lines[i].b] - cy;
                    var den = nx * sy - ny * sx;
                    if (Math.Abs(den) < 1e-12) continue;
                    var t = ((cx - x) * sy - (cy - y) * sx) / den;
                    var u = ((cx - x) * ny - (cy - y) * nx) / den;
                    if (u < -1e-9 || u > 1 + 1e-9 || t <= 0) continue;
                    reach = Math.Min(reach, t);
                }
                return new Vector2((float)(x + nx * reach * 0.382), (float)(y + ny * reach * 0.382));
            }

            private IEnumerable<int> Near(double x, double y, double nx, double ny, double reach) {
                int xa = grid.X(Math.Min(x, x + nx * reach)), xb = grid.X(Math.Max(x, x + nx * reach));
                int ya = grid.Y(Math.Min(y, y + ny * reach)), yb = grid.Y(Math.Max(y, y + ny * reach));
                for (var i = xa; i <= xb; i++)
                    for (var j = ya; j <= yb; j++)
                        if (grid.cells[i + j * grid.nx] is List<int> list)
                            foreach (var line in list) yield return line;
            }
        }
    }
}
