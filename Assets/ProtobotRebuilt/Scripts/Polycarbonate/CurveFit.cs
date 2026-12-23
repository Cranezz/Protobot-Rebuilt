using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Polycarb {
    /// <summary>V2 (build 203, #44): a line, an arc (counter-clockwise from a to b) or a circle found in a run of points.</summary>
    public struct FitCurve {
        public EntityKind kind;    // Line, Arc or Circle
        public Vector2 a, b;       // the ends (Line, Arc)
        public Vector2 center;     // Arc, Circle
        public float radius;

        /// <summary>The curve as points (as the sketch draws it).</summary>
        public List<Vector2> Points() {
            if (kind == EntityKind.Line) return new List<Vector2> { a, b };
            var start = kind == EntityKind.Circle ? 0f : Mathf.Atan2(a.y - center.y, a.x - center.x);
            var sweep = Mathf.PI * 2f;
            if (kind == EntityKind.Arc) {
                sweep = Mathf.Atan2(b.y - center.y, b.x - center.x) - start;
                while (sweep <= 0f) sweep += Mathf.PI * 2f;
            }
            var n = Mathf.Max(6, Mathf.CeilToInt(sweep / (Mathf.PI * 2f) * 64f));
            var list = new List<Vector2>();
            for (var i = 0; i <= (kind == EntityKind.Circle ? n - 1 : n); i++) {
                var angle = start + sweep * i / n;
                list.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
            return list;
        }
    }

    // V2 (build 203, #44): a model's round edges are many short straight ones. This turns an outline back into what a
    // person would draw: circles, arcs and long lines (the plastic editor's part cut-outs and Convert entities).
    public static class CurveFit {
        private const float OnCircle = 0.0025f;    // how far a point may be off a circle (inches) and still be on it
        private const float Straight = 0.0004f;    // how far a point may be off a line and still be on it
        private const int MostArcs = 40;           // an outline with more (a gear's teeth) stays short lines: hundreds of arcs make a sketch slow

        /// <summary>A closed outline as curves.</summary>
        public static List<FitCurve> Closed(IList<Vector2> loop) {
            var p = Clean(loop, true);
            if (p.Count < 3) return new List<FitCurve>();
            if (IsCircle(p, out var center, out var radius))
                return new List<FitCurve> { new() { kind = EntityKind.Circle, center = center, radius = radius } };
            // Start where the outline turns most, so no arc is split by the first point.
            var first = 0;
            var most = -1f;
            for (var i = 0; i < p.Count; i++) {
                var turn = Mathf.Abs(Turn(p[(i - 1 + p.Count) % p.Count], p[i], p[(i + 1) % p.Count]));
                var lengths = Vector2.Distance(p[i], p[(i + 1) % p.Count]) + Vector2.Distance(p[i], p[(i - 1 + p.Count) % p.Count]);
                var score = turn + lengths * 0.05f;
                if (score > most) {
                    most = score;
                    first = i;
                }
            }
            var open = new List<Vector2>();
            for (var i = 0; i <= p.Count; i++) open.Add(p[(first + i) % p.Count]);
            return Open(open);
        }

        /// <summary>A run of points (not closed) as curves.</summary>
        public static List<FitCurve> Open(IList<Vector2> run) {
            var p = Clean(run, false);
            var curves = Fit(p, true);
            return curves.Count(c => c.kind == EntityKind.Arc) > MostArcs ? Fit(p, false) : curves;
        }

        private static List<FitCurve> Fit(List<Vector2> p, bool arcs) {
            var result = new List<FitCurve>();
            var straight = new List<Vector2>();
            void Lines() {
                var kept = Simplify(straight, arcs ? Straight : 0.0012f);
                for (var k = 0; k + 1 < kept.Count; k++)
                    if (Vector2.Distance(kept[k], kept[k + 1]) > 1e-4f)
                        result.Add(new FitCurve { kind = EntityKind.Line, a = kept[k], b = kept[k + 1] });
                straight.Clear();
            }
            var i = 0;
            if (p.Count > 0) straight.Add(p[0]);
            while (i + 1 < p.Count) {
                var end = arcs ? ArcFrom(p, i, out var center, out var radius) : ArcNone(out center, out radius);
                if (end > i) {
                    Lines();
                    var ccw = Turn(p[i], p[i + 1], p[i + 2]) > 0f;
                    result.Add(new FitCurve { kind = EntityKind.Arc, a = ccw ? p[i] : p[end], b = ccw ? p[end] : p[i], center = center, radius = radius });
                    i = end;
                    straight.Add(p[i]);
                    continue;
                }
                i++;
                straight.Add(p[i]);
            }
            Lines();
            return result;
        }

        private static int ArcNone(out Vector2 center, out float radius) {
            center = default;
            radius = 0f;
            return -1;
        }

        // The last point of the arc starting at i (-1: none starts there): at least four short steps the same way round,
        // every point on one circle.
        private static int ArcFrom(List<Vector2> p, int i, out Vector2 center, out float radius) {
            center = default;
            radius = 0f;
            const int Least = 4;
            if (i + Least >= p.Count) return -1;
            var sign = Mathf.Sign(Turn(p[i], p[i + 1], p[i + 2]));
            var best = -1;
            var longest = Vector2.Distance(p[i], p[i + 1]);
            var shortest = longest;
            for (var j = i + 1; j < p.Count; j++) {
                var step = Vector2.Distance(p[j - 1], p[j]);
                longest = Mathf.Max(longest, step);
                // (the first and last step can be cut short where another edge crosses)
                if (j > i + 1 && j > i + 2) shortest = Mathf.Min(shortest, Vector2.Distance(p[j - 2], p[j - 1]));
                else if (j == i + 2) shortest = Vector2.Distance(p[j - 1], p[j]);
                if (j >= i + 2) {
                    var turn = Turn(p[j - 2], p[j - 1], p[j]);
                    if (turn * sign <= 0f || Mathf.Abs(turn) > 38f * Mathf.Deg2Rad) break;
                }
                if (j < i + Least) continue;
                // (uneven steps are fine up to a point: growing an outline puts a tiny one at each of its corners)
                if (longest > shortest * 9f) break;
                if (!CircleThrough(p[i], p[(i + j) / 2], p[j], out var c, out var r) || r > 60f) break;
                if (longest > shortest * 3.2f && longest > r * 0.65f) break;
                var off = 0f;
                for (var k = i; k <= j; k++) off = Mathf.Max(off, Mathf.Abs(Vector2.Distance(p[k], c) - r));
                if (off > Mathf.Min(OnCircle, r * 0.02f + 0.0004f)) break;
                best = j;
                center = c;
                radius = r;
            }
            if (best < 0) return -1;
            // A sliver of a big circle is as good as a line.
            var sweep = 0f;
            for (var k = i; k < best; k++) sweep += 2f * Mathf.Asin(Mathf.Clamp01(Vector2.Distance(p[k], p[k + 1]) / (2f * radius)));
            return sweep < 12f * Mathf.Deg2Rad ? -1 : best;
        }

        /// <summary>Whether a closed outline is a circle: many corners, all on it, spread all the way round.</summary>
        public static bool IsCircle(IList<Vector2> p, out Vector2 center, out float radius) {
            center = default;
            radius = 0f;
            if (p.Count < 9) return false;
            Vector2 min = p[0], max = p[0];
            foreach (var q in p) {
                min = Vector2.Min(min, q);
                max = Vector2.Max(max, q);
            }
            var size = max - min;
            if (Mathf.Min(size.x, size.y) < 1e-3f || Mathf.Abs(size.x - size.y) > Mathf.Max(size.x, size.y) * 0.06f) return false;
            if (!BestCircle(p, out center, out radius)) return false;
            // (corners made where two round edges of the model cross are a hair inside the circle; its own are on it)
            var c = center;
            var distances = p.Select(q => Vector2.Distance(q, c)).OrderBy(d => d).ToList();
            var allowed = Mathf.Max(0.0025f, radius * 0.012f);
            if (distances[^1] - distances[0] > allowed) return false;
            radius = distances[distances.Count * 3 / 4];
            var angles = p.Select(q => Mathf.Atan2(q.y - c.y, q.x - c.x)).OrderBy(x => x).ToList();
            for (var i = 0; i < angles.Count; i++) {
                var gap = i + 1 < angles.Count ? angles[i + 1] - angles[i] : angles[0] + Mathf.PI * 2f - angles[i];
                if (gap > 42f * Mathf.Deg2Rad) return false;
            }
            return true;
        }

        // Least squares (Kasa), about the points' middle.
        private static bool BestCircle(IList<Vector2> p, out Vector2 center, out float radius) {
            center = default;
            radius = 0f;
            double mx = p.Average(q => (double)q.x), my = p.Average(q => (double)q.y);
            double xx = 0, xy = 0, yy = 0, xz = 0, yz = 0, zz = 0;
            foreach (var q in p) {
                double x = q.x - mx, y = q.y - my, z = x * x + y * y;
                xx += x * x; xy += x * y; yy += y * y; xz += x * z; yz += y * z; zz += z;
            }
            var det = xx * yy - xy * xy;
            if (System.Math.Abs(det) < 1e-18) return false;
            var a = (xz * yy - yz * xy) / det / 2;
            var b = (yz * xx - xz * xy) / det / 2;
            center = new Vector2((float)(a + mx), (float)(b + my));
            radius = (float)System.Math.Sqrt(a * a + b * b + zz / p.Count);
            return true;
        }

        private static bool CircleThrough(Vector2 a, Vector2 b, Vector2 c, out Vector2 center, out float radius) {
            center = default;
            radius = 0f;
            double bx = b.x - a.x, by = b.y - a.y, cx = c.x - a.x, cy = c.y - a.y;
            var d = 2 * (bx * cy - by * cx);
            if (System.Math.Abs(d) < 1e-12) return false;
            var ux = (cy * (bx * bx + by * by) - by * (cx * cx + cy * cy)) / d;
            var uy = (bx * (cx * cx + cy * cy) - cx * (bx * bx + by * by)) / d;
            center = new Vector2((float)(ux + a.x), (float)(uy + a.y));
            radius = (float)System.Math.Sqrt(ux * ux + uy * uy);
            return true;
        }

        // How far the way turns at b (radians, left +).
        private static float Turn(Vector2 a, Vector2 b, Vector2 c) {
            Vector2 u = b - a, v = c - b;
            return Mathf.Atan2(u.x * v.y - u.y * v.x, u.x * v.x + u.y * v.y);
        }

        private static List<Vector2> Clean(IList<Vector2> points, bool closed) {
            var list = new List<Vector2>();
            foreach (var q in points)
                if (list.Count == 0 || Vector2.Distance(list[^1], q) > 6e-4f) list.Add(q);
            if (closed)
                while (list.Count > 1 && Vector2.Distance(list[^1], list[0]) <= 6e-4f) list.RemoveAt(list.Count - 1);
            // Points on a straight run go (never the ends of an open one).
            var changed = true;
            while (changed && list.Count > (closed ? 3 : 2)) {
                changed = false;
                for (var i = closed ? 0 : 1; i < list.Count - (closed ? 0 : 1) && list.Count > 3; i++) {
                    var a = list[(i - 1 + list.Count) % list.Count];
                    var b = list[i];
                    var c = list[(i + 1) % list.Count];
                    if (Mathf.Abs(Turn(a, b, c)) > 0.2f * Mathf.Deg2Rad) continue;
                    list.RemoveAt(i);
                    i--;
                    changed = true;
                }
            }
            return list;
        }

        // Douglas-Peucker: the fewest corners within a distance of the run.
        private static List<Vector2> Simplify(List<Vector2> p, float tolerance) {
            if (p.Count < 3) return new List<Vector2>(p);
            var keep = new bool[p.Count];
            keep[0] = keep[^1] = true;
            var stack = new Stack<(int, int)>();
            stack.Push((0, p.Count - 1));
            while (stack.Count > 0) {
                var (a, b) = stack.Pop();
                var far = -1;
                var most = tolerance;
                for (var i = a + 1; i < b; i++) {
                    // (from the piece between the two, not the endless line: a run may come back to where it began)
                    var ab = p[b] - p[a];
                    var t = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector2.Dot(p[i] - p[a], ab) / ab.sqrMagnitude) : 0f;
                    var d = Vector2.Distance(p[i], p[a] + ab * t);
                    if (d > most) {
                        most = d;
                        far = i;
                    }
                }
                if (far < 0) continue;
                keep[far] = true;
                stack.Push((a, far));
                stack.Push((far, b));
            }
            return p.Where((_, i) => keep[i]).ToList();
        }

        /// <summary>Loose edges joined into runs (ending where three or more meet, or where the way turns sharply when
        /// asked), then made into curves.</summary>
        public static List<FitCurve> Edges(IEnumerable<(Vector2 a, Vector2 b)> edges) {
            var result = new List<FitCurve>();
            foreach (var (run, closed) in Runs(edges))
                result.AddRange(closed ? Closed(run) : Open(run));
            return result;
        }

        public static List<(List<Vector2> points, bool closed)> Runs(IEnumerable<(Vector2 a, Vector2 b)> edges) {
            Vector2Int Key(Vector2 p) => new(Mathf.RoundToInt(p.x * 2000f), Mathf.RoundToInt(p.y * 2000f));
            var place = new Dictionary<Vector2Int, Vector2>();
            var unique = new HashSet<(Vector2Int, Vector2Int)>();
            foreach (var (a, b) in edges) {
                Vector2Int ka = Key(a), kb = Key(b);
                if (ka == kb) continue;
                place.TryAdd(ka, a);
                place.TryAdd(kb, b);
                unique.Add(ka.x < kb.x || ka.x == kb.x && ka.y < kb.y ? (ka, kb) : (kb, ka));
            }
            var at = new Dictionary<Vector2Int, List<Vector2Int>>();
            void Join(Vector2Int a, Vector2Int b) {
                if (!at.TryGetValue(a, out var list)) at[a] = list = new List<Vector2Int>();
                list.Add(b);
            }
            foreach (var (a, b) in unique) {
                Join(a, b);
                Join(b, a);
            }
            var used = new HashSet<(Vector2Int, Vector2Int)>();
            (Vector2Int, Vector2Int) Edge(Vector2Int a, Vector2Int b) => a.x < b.x || a.x == b.x && a.y < b.y ? (a, b) : (b, a);
            var runs = new List<(List<Vector2>, bool)>();
            List<Vector2> Walk(Vector2Int from, Vector2Int to) {
                var run = new List<Vector2> { place[from], place[to] };
                used.Add(Edge(from, to));
                while (at[to].Count == 2) {
                    var on = at[to][0] == from ? at[to][1] : at[to][0];
                    if (!used.Add(Edge(to, on))) break;
                    run.Add(place[on]);
                    (from, to) = (to, on);
                }
                return run;
            }
            foreach (var pair in at) {
                if (pair.Value.Count == 2) continue;
                foreach (var next in pair.Value)
                    if (!used.Contains(Edge(pair.Key, next))) runs.Add((Walk(pair.Key, next), false));
            }
            // What's left are rings.
            foreach (var (a, b) in unique) {
                if (used.Contains((a, b))) continue;
                var ring = Walk(a, b);
                if (ring.Count > 1 && Key(ring[0]) == Key(ring[^1])) ring.RemoveAt(ring.Count - 1);
                runs.Add((ring, true));
            }
            return runs;
        }
    }
}
