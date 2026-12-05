using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import): which parts of a CAD file touch (a face on a face, an edge on a face: within 0.01"),
    /// measured on the file's own surfaces: points spread over one part (and its corners) against the other's
    /// triangles. Used to hold parts with no mates as modelled, and for grounded parts.</summary>
    public static class CadContacts {
        public const float Gap = 0.01f;
        private const float Cell = 0.25f;
        // V2 (build 140): each triangle is filed in every cell within Gap of it (not only those its box covers, and not
        // cells its plane doesn't come near), so a point needs only its own cell: looking through the 27 round it, a
        // 75-part lift took 29 s to Add (the app stood still: a player took it for a crash). OldWay = as before, for tests.
        private const float FineCell = 0.1f;
        public static bool OldWay;

        private class Surface {
            public CadBody body;
            public Bounds box;
            public Dictionary<Vector3Int, List<int>> cells;   // triangle starts (index into body.triangles) per cell
            public Dictionary<Vector3Int, List<int>> fine;    // V2 (build 140): the same in FineCell cells, each within Gap of the triangle
            public Vector3[] points;
        }

        /// <summary>Pairs of keys (`key(body)`) whose bodies touch; bodies with one key are one part.</summary>
        public static HashSet<(string, string)> Touching(List<CadBody> bodies, System.Func<CadBody, string> key) {
            var surfaces = bodies.Where(b => b.triangles.Count >= 3).Select(b => new Surface { body = b, box = Recognizer.Bounds(b) }).ToList();
            var found = new HashSet<(string, string)>();
            for (var i = 0; i < surfaces.Count; i++)
            for (var j = i + 1; j < surfaces.Count; j++) {
                var a = surfaces[i];
                var b = surfaces[j];
                var ka = key(a.body);
                var kb = key(b.body);
                if (ka == kb) continue;
                var pair = string.CompareOrdinal(ka, kb) < 0 ? (ka, kb) : (kb, ka);
                if (found.Contains(pair)) continue;
                var ea = a.box;
                ea.Expand(Gap * 2f);
                if (!ea.Intersects(b.box)) continue;
                // The smaller one's points against the bigger one's triangles.
                var (small, big) = a.box.size.sqrMagnitude <= b.box.size.sqrMagnitude ? (a, b) : (b, a);
                if (Near(small, big)) found.Add(pair);
            }
            return found;
        }

        private static bool Near(Surface from, Surface to) {
            if (!OldWay) return NearFine(from, to);
            Points(from);
            Cells(to);
            var box = to.box;
            box.Expand(Gap * 2f);
            var v = to.body.vertices;
            var t = to.body.triangles;
            foreach (var p in from.points) {
                if (!box.Contains(p)) continue;
                var c = CellOf(p);
                for (var x = -1; x <= 1; x++)
                for (var y = -1; y <= 1; y++)
                for (var z = -1; z <= 1; z++) {
                    if (!to.cells.TryGetValue(c + new Vector3Int(x, y, z), out var list)) continue;
                    foreach (var s in list)
                        if ((Closest(p, v[t[s]], v[t[s + 1]], v[t[s + 2]]) - p).sqrMagnitude < Gap * Gap) return true;
                }
            }
            return false;
        }

        private static bool NearFine(Surface from, Surface to) {
            Points(from);
            Fine(to);
            var box = to.box;
            box.Expand(Gap * 2f);
            var v = to.body.vertices;
            var t = to.body.triangles;
            foreach (var p in from.points) {
                if (!box.Contains(p)) continue;
                if (!to.fine.TryGetValue(FineOf(p), out var list)) continue;
                foreach (var s in list)
                    if ((Closest(p, v[t[s]], v[t[s + 1]], v[t[s + 2]]) - p).sqrMagnitude < Gap * Gap) return true;
            }
            return false;
        }

        private static Vector3Int FineOf(Vector3 p) => new(Mathf.FloorToInt(p.x / FineCell), Mathf.FloorToInt(p.y / FineCell), Mathf.FloorToInt(p.z / FineCell));

        private static void Fine(Surface s) {
            if (s.fine != null) return;
            s.fine = new Dictionary<Vector3Int, List<int>>();
            var v = s.body.vertices;
            var t = s.body.triangles;
            var half = FineCell * 0.5f;
            var reach = half * 1.7321f + Gap;   // a cell's half diagonal and the gap: a cell further from the plane can't hold a point near it
            for (var i = 0; i < t.Count; i += 3) {
                var a = v[t[i]];
                var b = v[t[i + 1]];
                var c = v[t[i + 2]];
                var box = new Bounds(a, Vector3.zero);
                box.Encapsulate(b);
                box.Encapsulate(c);
                box.Expand(Gap * 2f);
                var normal = Vector3.Cross(b - a, c - a);
                var flat = normal.sqrMagnitude > 1e-20f;
                if (flat) normal.Normalize();
                var lo = FineOf(box.min);
                var hi = FineOf(box.max);
                for (var x = lo.x; x <= hi.x; x++)
                for (var y = lo.y; y <= hi.y; y++)
                for (var z = lo.z; z <= hi.z; z++) {
                    if (flat) {
                        var middle = new Vector3((x + 0.5f) * FineCell, (y + 0.5f) * FineCell, (z + 0.5f) * FineCell);
                        if (Mathf.Abs(Vector3.Dot(middle - a, normal)) > reach) continue;
                    }
                    var k = new Vector3Int(x, y, z);
                    if (!s.fine.TryGetValue(k, out var list)) s.fine[k] = list = new List<int>();
                    list.Add(i);
                }
            }
        }

        private static Vector3Int CellOf(Vector3 p) => new(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell), Mathf.FloorToInt(p.z / Cell));

        private static void Points(Surface s) {
            if (s.points != null) return;
            var b = s.body;
            var area = 0f;
            for (var i = 0; i < b.triangles.Count; i += 3) {
                var a = b.vertices[b.triangles[i]];
                area += Vector3.Cross(b.vertices[b.triangles[i + 1]] - a, b.vertices[b.triangles[i + 2]] - a).magnitude * 0.5f;
            }
            var count = Mathf.Clamp(Mathf.CeilToInt(area / (0.03f * 0.03f)), 500, 40000);
            var samples = PartSignatures.Sample(b.vertices, b.triangles, 0, b.triangles.Count / 3, count, 11);
            s.points = samples.Concat(b.vertices).ToArray();
        }

        private static void Cells(Surface s) {
            if (s.cells != null) return;
            s.cells = new Dictionary<Vector3Int, List<int>>();
            var v = s.body.vertices;
            var t = s.body.triangles;
            for (var i = 0; i < t.Count; i += 3) {
                var box = new Bounds(v[t[i]], Vector3.zero);
                box.Encapsulate(v[t[i + 1]]);
                box.Encapsulate(v[t[i + 2]]);
                var lo = CellOf(box.min);
                var hi = CellOf(box.max);
                for (var x = lo.x; x <= hi.x; x++)
                for (var y = lo.y; y <= hi.y; y++)
                for (var z = lo.z; z <= hi.z; z++) {
                    var k = new Vector3Int(x, y, z);
                    if (!s.cells.TryGetValue(k, out var list)) s.cells[k] = list = new List<int>();
                    list.Add(i);
                }
            }
        }

        // The point of triangle abc nearest p (Ericson, Real-Time Collision Detection 5.1.5).
        private static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
            var ab = b - a;
            var ac = c - a;
            var ap = p - a;
            var d1 = Vector3.Dot(ab, ap);
            var d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;
            var bp = p - b;
            var d3 = Vector3.Dot(ab, bp);
            var d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;
            var vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
            var cp = p - c;
            var d5 = Vector3.Dot(ab, cp);
            var d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;
            var vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
            var va = d3 * d6 - d5 * d4;
            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return b + (c - b) * ((d4 - d3) / (d4 - d3 + (d5 - d6)));
            var denom = 1f / (va + vb + vc);
            return a + ab * (vb * denom) + ac * (vc * denom);
        }
    }
}
