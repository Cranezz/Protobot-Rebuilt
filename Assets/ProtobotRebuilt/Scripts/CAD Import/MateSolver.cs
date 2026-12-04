using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import with mates): how two parts may move against each other under all the mates between them,
    /// worked out as SolidWorks or Inventor does: each mate takes some of the six freedoms away (a concentric mate the two
    /// moves and two turns across its axis, a face-to-face coincident the move along its normal and the two turns about
    /// lines in the face...). Every mate is written as rows on the relative motion (a turn w and a move v, a point x then
    /// moving at v + w × x); what no row stops is what the pair can still do: nothing (rigid), one turn about a line
    /// (revolute), one move (slider), a turn and a move along one line (cylindrical), or more (free).</summary>
    public static class MateSolver {
        public enum Kind { Rigid, Revolute, Slider, Cylindrical, Free }

        public class Pair {
            public string a, b;
            public Kind kind;
            public Vector3 point, axis;              // revolute/cylindrical: the line; slider: its way
            public int freedoms;
            public readonly List<CadMate> mates = new();
            public bool unknown;                     // a mate this can't read took part (couplings are fine)
            /// <summary>The same pair held rigid (both in one rigid sub-assembly).</summary>
            public Pair AsRigid() {
                var p = new Pair { a = a, b = b, kind = Kind.Rigid, freedoms = 0, unknown = unknown };
                p.mates.AddRange(mates);
                return p;
            }
            public override string ToString() => a + " / " + b + ": " + kind + (kind is Kind.Revolute or Kind.Cylindrical ? " about " + point.ToString("F2") + " along " + axis.ToString("F2") : kind == Kind.Slider ? " along " + axis.ToString("F2") : "");
        }

        // Couplings between parts that take no freedom away (they make parts turn together: Protobot works that out from
        // the parts themselves).
        private static readonly HashSet<string> Couplings = new() { "gear", "rackpinion", "screw", "cam", "path", "coupler", "universal", "slot", "symmetric", "magnetic", "profilecenter" };

        /// <summary>Every two parts that have mates between them, with what those mates leave them free to do.</summary>
        public static List<Pair> Pairs(IEnumerable<CadMate> mates) {
            var byPair = new Dictionary<(string, string), Pair>();
            foreach (var mate in mates) {
                if (mate.a == null || mate.b == null || mate.a == mate.b) continue;
                var key = string.CompareOrdinal(mate.a, mate.b) < 0 ? (mate.a, mate.b) : (mate.b, mate.a);
                if (!byPair.TryGetValue(key, out var pair)) byPair[key] = pair = new Pair { a = key.Item1, b = key.Item2 };
                pair.mates.Add(mate);
            }
            foreach (var pair in byPair.Values) Solve(pair);
            return byPair.Values.ToList();
        }

        public static void Solve(Pair pair) {
            // Points about the mates' middle (rows stay well scaled).
            var points = pair.mates.SelectMany(m => m.entities.Select(e => e.origin).Concat(m.hasFrame ? new[] { m.origin } : Array.Empty<Vector3>())).ToList();
            var center = points.Count > 0 ? points.Aggregate(Vector3.zero, (s, p) => s + p) / points.Count : Vector3.zero;
            var rows = new List<double[]>();
            foreach (var mate in pair.mates) {
                if (Couplings.Contains(mate.type)) continue;
                if (!Rows(mate, center, rows)) pair.unknown = true;
            }
            var free = NullSpace(rows);
            pair.freedoms = free.Count;
            Classify(pair, free, center);
        }

        // ------------------------------------------------------------------ rows

        // A row stops the motion whose turn part dotted with w plus move part dotted with v is nonzero.
        private static void Move(List<double[]> rows, Vector3 at, Vector3 u) {
            // u · (v + w × at) = u·v + w·(at × u)
            var c = Vector3.Cross(at, u);
            rows.Add(new double[] { c.x, c.y, c.z, u.x, u.y, u.z });
        }

        private static void TurnRow(List<double[]> rows, Vector3 w) => rows.Add(new double[] { w.x, w.y, w.z, 0, 0, 0 });

        private static (Vector3 a, Vector3 b) Across(Vector3 d) {
            var a = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            return (a, Vector3.Cross(d, a).normalized);
        }

        private static void PointFixed(List<double[]> rows, Vector3 p) {
            Move(rows, p, Vector3.right);
            Move(rows, p, Vector3.up);
            Move(rows, p, Vector3.forward);
        }

        private static void PlaneOnPlane(List<double[]> rows, Vector3 p, Vector3 n) {
            Move(rows, p, n);
            var (a, b) = Across(n);
            TurnRow(rows, a);
            TurnRow(rows, b);
        }

        private static void OnAxis(List<double[]> rows, Vector3 p, Vector3 d) {
            var (a, b) = Across(d);
            Move(rows, p, a);
            Move(rows, p, b);
            TurnRow(rows, a);
            TurnRow(rows, b);
        }

        private static void LineInPlane(List<double[]> rows, Vector3 p, Vector3 d, Vector3 n) {
            Move(rows, p, n);
            var w = Vector3.Cross(d, n);
            if (w.sqrMagnitude > 1e-6f) TurnRow(rows, w.normalized);
        }

        /// <summary>The mate's rows; false when it's of a kind this doesn't read.</summary>
        private static bool Rows(CadMate mate, Vector3 c, List<double[]> rows) {
            var p0 = mate.origin - c;
            var d0 = mate.axis;
            switch (mate.type) {
                case "rigid":
                case "lock":
                case "fastened":
                    PointFixed(rows, Vector3.zero);
                    TurnRow(rows, Vector3.right);
                    TurnRow(rows, Vector3.up);
                    TurnRow(rows, Vector3.forward);
                    return true;
                case "revolute":
                case "hinge":
                    if (!mate.hasFrame) break;
                    PointFixed(rows, p0);
                    var (ra, rb) = Across(d0);
                    TurnRow(rows, ra);
                    TurnRow(rows, rb);
                    return true;
                case "slider":
                    if (!mate.hasFrame) break;
                    TurnRow(rows, Vector3.right);
                    TurnRow(rows, Vector3.up);
                    TurnRow(rows, Vector3.forward);
                    var (sa, sb) = Across(d0);
                    Move(rows, p0, sa);
                    Move(rows, p0, sb);
                    return true;
                case "cylindrical":
                    if (!mate.hasFrame) break;
                    OnAxis(rows, p0, d0);
                    return true;
                case "pinslot":
                    if (!mate.hasFrame) break;
                    var (pa, pb) = Across(d0);
                    TurnRow(rows, pa);
                    TurnRow(rows, pb);
                    Move(rows, p0, d0);
                    Move(rows, p0, Vector3.Cross(d0, mate.axis2).normalized);
                    return true;
                case "planar":
                    if (!mate.hasFrame) break;
                    PlaneOnPlane(rows, p0, d0);
                    return true;
                case "ball":
                    if (!mate.hasFrame) break;
                    PointFixed(rows, p0);
                    return true;
            }
            if (mate.entities.Count < 2) return false;
            var e1 = mate.entities[0];
            var e2 = mate.entities[1];
            // Points first, then axes, then planes (fewer cases).
            int Rank(CadEntity e) => e.IsPoint ? 0 : e.IsAxis ? 1 : e.IsPlane ? 2 : 3;
            if (Rank(e1) > Rank(e2)) (e1, e2) = (e2, e1);
            var p1 = e1.origin - c;
            var p2 = e2.origin - c;
            var d1 = e1.dir;
            var d2 = e2.dir;
            if (Rank(e1) == 3 || Rank(e2) == 3) return false;
            switch (mate.type) {
                case "coincident":
                case "distance":
                case "insert":
                    if (e1.IsPoint && e2.IsPoint) { PointFixed(rows, p1); return true; }
                    if (e1.IsPoint && e2.IsAxis) {
                        var (a, b) = Across(d2);
                        Move(rows, p1, a);
                        Move(rows, p1, b);
                        return true;
                    }
                    if (e1.IsPoint && e2.IsPlane) { Move(rows, p1, d2); return true; }
                    if (e1.IsAxis && e2.IsAxis) {
                        OnAxis(rows, p1, d1);
                        // Two circular edges together (or Inventor's insert): their planes too.
                        if (mate.type == "insert" || (e1.geom == "circle" && e2.geom == "circle")) Move(rows, p1, d1);
                        return true;
                    }
                    if (e1.IsAxis && e2.IsPlane) {
                        // A circle (or a hole's edge) on a face lies in it; a line along it lies in it.
                        if (e1.geom == "circle" || Mathf.Abs(Vector3.Dot(d1, d2)) > 0.9f) PlaneOnPlane(rows, p1, d2);
                        else LineInPlane(rows, p1, d1, d2);
                        return true;
                    }
                    if (e1.IsPlane && e2.IsPlane) { PlaneOnPlane(rows, p1, d1); return true; }
                    return false;
                case "concentric":
                    if (e1.IsPoint && e2.IsPoint) { PointFixed(rows, p1); return true; }
                    if (e1.IsPoint && e2.IsAxis) {
                        var (a, b) = Across(d2);
                        Move(rows, p1, a);
                        Move(rows, p1, b);
                        return true;
                    }
                    if (e1.IsAxis && e2.IsAxis) {
                        OnAxis(rows, p1, d1);
                        if (mate.lockRotation) TurnRow(rows, d1);
                        return true;
                    }
                    return false;
                case "parallel":
                    if (e1.IsAxis && e2.IsAxis) { var (a, b) = Across(d1); TurnRow(rows, a); TurnRow(rows, b); return true; }
                    if (e1.IsPlane && e2.IsPlane) { var (a, b) = Across(d1); TurnRow(rows, a); TurnRow(rows, b); return true; }
                    if (e1.IsAxis && e2.IsPlane) { var w = Vector3.Cross(d1, d2); if (w.sqrMagnitude > 1e-6f) TurnRow(rows, w.normalized); return true; }
                    return false;
                case "perpendicular":
                case "angle":
                    if ((e1.IsAxis || e1.IsPlane) && (e2.IsAxis || e2.IsPlane)) {
                        if (e1.IsAxis && e2.IsPlane && mate.type == "perpendicular") { var (a, b) = Across(d1); TurnRow(rows, a); TurnRow(rows, b); return true; }
                        var w = Vector3.Cross(d1, d2);
                        if (w.sqrMagnitude > 1e-6f) TurnRow(rows, w.normalized);
                        return true;
                    }
                    return false;
                case "tangent":
                    if (e1.IsAxis && e2.IsPlane) { LineInPlane(rows, p1, d1, d2); return true; }
                    if (e1.IsAxis && e2.IsAxis) {
                        var (a, b) = Across(d1);
                        TurnRow(rows, a);
                        TurnRow(rows, b);
                        var between = Vector3.ProjectOnPlane(p2 - p1, d1);
                        if (between.sqrMagnitude > 1e-6f) Move(rows, p1, between.normalized);
                        return true;
                    }
                    return false;
                case "width":
                    if (e1.IsPlane) { Move(rows, p1, d1); return true; }
                    return false;
            }
            return false;
        }

        // ------------------------------------------------------------------ what's left

        /// <summary>The motions no row stops (each a turn w and a move v), as unit vectors.</summary>
        private static List<double[]> NullSpace(List<double[]> rows) {
            var m = new double[6, 6];
            foreach (var r in rows) {
                double len = 0;
                for (var i = 0; i < 6; i++) len += r[i] * r[i];
                len = Math.Sqrt(len);
                if (len < 1e-9) continue;
                for (var i = 0; i < 6; i++)
                for (var j = 0; j < 6; j++)
                    m[i, j] += r[i] * r[j] / (len * len);
            }
            Jacobi(m, out var values, out var vectors);
            var max = Math.Max(1e-9, values.Max());
            var free = new List<double[]>();
            for (var k = 0; k < 6; k++)
                if (values[k] < 1e-6 * Math.Max(1.0, max)) free.Add(Enumerable.Range(0, 6).Select(i => vectors[i, k]).ToArray());
            return free;
        }

        private static void Classify(Pair pair, List<double[]> free, Vector3 center) {
            pair.kind = Kind.Free;
            if (free.Count == 0) {
                pair.kind = Kind.Rigid;
                return;
            }
            Vector3 W(double[] t) => new((float)t[0], (float)t[1], (float)t[2]);
            Vector3 Vv(double[] t) => new((float)t[3], (float)t[4], (float)t[5]);
            if (free.Count == 1) {
                var w = W(free[0]);
                var v = Vv(free[0]);
                if (w.magnitude < 1e-3f * Mathf.Max(1e-6f, v.magnitude)) {
                    pair.kind = Kind.Slider;
                    pair.axis = v.normalized;
                    pair.point = center;
                    return;
                }
                pair.kind = Kind.Revolute;
                pair.axis = w.normalized;
                pair.point = center + Vector3.Cross(w, v) / w.sqrMagnitude;
                return;
            }
            if (free.Count == 2) {
                // A turn and a move along one line: some mix has no turn in it (the move), another the turn.
                var w1 = W(free[0]);
                var w2 = W(free[1]);
                Vector3 move, turn;
                double[] turnTwist;
                if (w1.magnitude < 1e-4f && w2.magnitude < 1e-4f) return;   // two moves (planar slide)
                // The mix a*t1 + b*t2 whose turn is zero: (a, b) across (w1, w2) when they're parallel.
                if (Vector3.Cross(w1, w2).magnitude > 1e-3f * Mathf.Max(w1.magnitude, w2.magnitude)) return;   // two turns
                var (big, small) = w1.magnitude >= w2.magnitude ? (free[0], free[1]) : (free[1], free[0]);
                var wb = W(big);
                var ratio = Vector3.Dot(W(small), wb) / wb.sqrMagnitude;
                var mix = Enumerable.Range(0, 6).Select(i => small[i] - ratio * big[i]).ToArray();
                move = Vv(mix);
                turn = wb;
                turnTwist = big;
                if (move.magnitude < 1e-4f) return;
                if (Vector3.Cross(move.normalized, turn.normalized).magnitude > 0.05f) return;   // not along the turn's line
                pair.kind = Kind.Cylindrical;
                pair.axis = turn.normalized;
                pair.point = center + Vector3.Cross(turn, Vv(turnTwist)) / turn.sqrMagnitude;
            }
        }

        // Symmetric eigen decomposition (cyclic Jacobi), n x n.
        private static void Jacobi(double[,] a, out double[] values, out double[,] v) {
            var n = a.GetLength(0);
            v = new double[n, n];
            for (var i = 0; i < n; i++) v[i, i] = 1;
            for (var sweep = 0; sweep < 100; sweep++) {
                double off = 0, diag = 0;
                for (var i = 0; i < n; i++) {
                    diag += Math.Abs(a[i, i]);
                    for (var j = i + 1; j < n; j++) off += Math.Abs(a[i, j]);
                }
                if (off < 1e-15 * (diag + 1e-30)) break;
                for (var p = 0; p < n - 1; p++)
                for (var q = p + 1; q < n; q++) {
                    if (Math.Abs(a[p, q]) < 1e-30) continue;
                    var theta = (a[q, q] - a[p, p]) / (2 * a[p, q]);
                    var t = Math.Sign(theta) / (Math.Abs(theta) + Math.Sqrt(theta * theta + 1));
                    if (theta == 0) t = 1;
                    var cs = 1 / Math.Sqrt(t * t + 1);
                    var sn = t * cs;
                    for (var k = 0; k < n; k++) {
                        var akp = a[k, p];
                        var akq = a[k, q];
                        a[k, p] = cs * akp - sn * akq;
                        a[k, q] = sn * akp + cs * akq;
                    }
                    for (var k = 0; k < n; k++) {
                        var apk = a[p, k];
                        var aqk = a[q, k];
                        a[p, k] = cs * apk - sn * aqk;
                        a[q, k] = sn * apk + cs * aqk;
                    }
                    for (var k = 0; k < n; k++) {
                        var vkp = v[k, p];
                        var vkq = v[k, q];
                        v[k, p] = cs * vkp - sn * vkq;
                        v[k, q] = sn * vkp + cs * vkq;
                    }
                }
            }
            values = new double[n];
            for (var i = 0; i < n; i++) values[i] = a[i, i];
        }
    }
}
