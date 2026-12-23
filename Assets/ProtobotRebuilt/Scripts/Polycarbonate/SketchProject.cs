using System;
using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using UnityEngine;

namespace Protobot.Polycarb {
    /// <summary>V2: a sketch's plane in the build (sketching on a part's face): its origin and axes. u is the
    /// sketch's x (right on screen looking at it), v its y (up), n out of the face (v = u × n, so a piece made on it
    /// is the part's x, y = n, z = v).</summary>
    public struct SketchPlane {
        public Vector3 origin, u, v, n;
        public Vector2 To2(Vector3 world) => new(Vector3.Dot(world - origin, u), Vector3.Dot(world - origin, v));
        public Vector3 To3(Vector2 p, float height = 0f) => origin + u * p.x + v * p.y + n * height;
        public float Height(Vector3 world) => Vector3.Dot(world - origin, n);
        public Quaternion Rotation => Quaternion.LookRotation(v, n);
    }

    // V2: Convert Entities (SolidWorks), or projecting geometry (Fusion, Inventor): a part's edges and holes put on
    // the sketch plane, to draw from and snap to. Mesh edges are joined where they run on in a straight line and
    // doubles dropped (a plate's front and back project to one outline); holes come in as their own shapes (a round
    // hole as a circle with its centre, a square one as its square), not the many edges of their walls.
    public static class SketchProject {
        public class Shape {
            public readonly List<(Vector2 a, Vector2 b)> segments = new();
            /// <summary>The sides of square and shaped holes (circles are always holes).</summary>
            public readonly List<(Vector2 a, Vector2 b)> holeSides = new();
            public readonly List<(Vector2 c, float r)> circles = new();
            /// <summary>V2 (#44): the round edges that aren't holes (a rounded corner, a disc's rim).</summary>
            public readonly List<FitCurve> curves = new();
            public bool Empty => curves.Count == 0 && segments.Count == 0 && holeSides.Count == 0 && circles.Count == 0;
            public int HoleCount => circles.Count + holeSides.Count;

            public void AddRange(Shape other) {
                segments.AddRange(other.segments);
                holeSides.AddRange(other.holeSides);
                circles.AddRange(other.circles);
                curves.AddRange(other.curves);
            }
        }

        /// <summary>A part's edges and holes on the plane; with <paramref name="nearDepth"/>, only those within that
        /// distance of it (in front or behind); with <paramref name="faceHeight"/>, only those lying on the plane at
        /// that height (one face).</summary>
        public static Shape Part(GameObject part, SketchPlane plane, float? nearDepth = null, float? faceHeight = null) {
            var shape = new Shape();
            if (part == null) return shape;
            bool Keep(Vector3 w, float halfDepth = 0f) {
                var h = plane.Height(w);
                if (faceHeight.HasValue) return Mathf.Abs(h - faceHeight.Value) < 0.01f + halfDepth;
                return !nearDepth.HasValue || Mathf.Abs(h) <= nearDepth.Value + halfDepth;
            }
            var holes = new List<(Vector2 c, float r)>();
            foreach (var hole in part.GetComponentsInChildren<HoleCollider>()) {
                // A hole runs through the wall: its middle is inside the metal, so it counts while it reaches the face.
                var halfDepth = Mathf.Abs(hole.transform.lossyScale.z) / 2f;
                if (!Keep(hole.transform.position, halfDepth)) continue;
                var before = shape.HoleCount;
                AddHole(shape, hole, plane);
                if (shape.HoleCount > before) {
                    var t = hole.transform;
                    holes.Add((plane.To2(t.position), Mathf.Max(Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.y)) * 0.75f));
                }
            }
            var raw = new List<(Vector2, Vector2)>();
            foreach (var (a, b) in FeaturePicker.SharpEdges(part)) {
                if (!Keep(a) || !Keep(b)) continue;
                var pa = plane.To2(a);
                var pb = plane.To2(b);
                if (Vector2.Distance(pa, pb) < 1e-3f) continue;   // along the view: a point
                // A hole's own wall edges: the hole's shape stands for them.
                if (holes.Any(h => Vector2.Distance(pa, h.c) < h.r && Vector2.Distance(pb, h.c) < h.r)) continue;
                raw.Add((pa, pb));
            }
            Outline(shape, raw);
            return shape;
        }

        /// <summary>V2 (#44): loose edges into the shape as whole lines, arcs and circles. (They came in as the mesh has
        /// them: a rounded corner was eight little lines, a gear's rim a hundred, so there was no centre to snap to.)</summary>
        public static void Outline(Shape shape, IEnumerable<(Vector2 a, Vector2 b)> edges) {
            var straight = new List<(Vector2, Vector2)>();
            foreach (var c in CurveFit.Edges(edges)) {
                if (c.kind == EntityKind.Line) straight.Add((c.a, c.b));
                else shape.curves.Add(c);
            }
            shape.segments.AddRange(Merge(straight));
        }

        /// <summary>V2 (#44): a whole part on the plane. One with a great many little edges (a motor, a brain, a wheel) comes
        /// in as its outline seen from the sketch, with its holes: that's what a piece is fitted to, and thousands of
        /// lines over each other are no use to draw from.</summary>
        public static Shape Whole(GameObject part, SketchPlane plane) {
            var shape = new Shape();
            if (FeaturePicker.SharpEdges(part).Count < 20000) shape = Part(part, plane);
            if (!shape.Empty && shape.segments.Count + shape.curves.Count <= 250) return shape;
            var outline = new Shape();
            foreach (var hole in part.GetComponentsInChildren<HoleCollider>()) AddHole(outline, hole, plane);
            var model = GuideModel.Of(part, _ => true);
            if (model == null) return outline;
            // Sheet x, y and height as x, y, z.
            var turn = Quaternion.Inverse(plane.Rotation);
            var pose = Matrix4x4.TRS(turn * (part.transform.position - plane.origin), turn * part.transform.rotation, Vector3.one);
            var swap = new Matrix4x4(new Vector4(1, 0, 0, 0), new Vector4(0, 0, 1, 0), new Vector4(0, 1, 0, 0), new Vector4(0, 0, 0, 1));
            foreach (var loop in PartOverlap.Between(model.solid, swap * pose, -1e4f, 1e4f)) {
                if (Regions.SignedArea(loop) <= 0f) continue;
                foreach (var c in CurveFit.Closed(loop)) {
                    if (c.kind == EntityKind.Line) outline.segments.Add((c.a, c.b));
                    else outline.curves.Add(c);
                }
            }
            model.Free();
            return outline;
        }

        /// <summary>V2 (#44): the whole edge a small piece of it belongs to: on along the straight, or round the curve.
        /// (A round edge is many short ones in the mesh: pointing at a motor's rounded corner picked one of them, 1/64"
        /// long.)</summary>
        public static List<(Vector3 a, Vector3 b)> Chain(List<(Vector3 a, Vector3 b)> edges, (Vector3 a, Vector3 b) start) {
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 1000f);
            var at = new Dictionary<Vector3Int, List<(Vector3 a, Vector3 b)>>();
            foreach (var e in edges)
                foreach (var k in new[] { Key(e.a), Key(e.b) }) {
                    if (!at.TryGetValue(k, out var list)) at[k] = list = new List<(Vector3, Vector3)>();
                    list.Add(e);
                }
            var chain = new List<(Vector3 a, Vector3 b)> { start };
            var used = new HashSet<(Vector3Int, Vector3Int)> { (Key(start.a), Key(start.b)), (Key(start.b), Key(start.a)) };
            foreach (var forward in new[] { true, false }) {
                var (from, to) = forward ? (start.a, start.b) : (start.b, start.a);
                while (chain.Count < 2000 && at.TryGetValue(Key(to), out var next)) {
                    var way = to - from;
                    var best = 35f;
                    Vector3? on = null;
                    foreach (var e in next) {
                        var other = Key(e.a) == Key(to) ? e.b : e.a;
                        if (used.Contains((Key(to), Key(other)))) continue;
                        var angle = Vector3.Angle(way, other - to);
                        var ratio = way.magnitude / Mathf.Max((other - to).magnitude, 1e-5f);
                        if (angle >= best || angle > 1f && (ratio > 2.5f || ratio < 0.4f)) continue;
                        best = angle;
                        on = other;
                    }
                    if (on == null) break;
                    used.Add((Key(to), Key(on.Value)));
                    used.Add((Key(on.Value), Key(to)));
                    chain.Add((to, on.Value));
                    (from, to) = (to, on.Value);
                }
            }
            return chain;
        }

        /// <summary>One edge on the plane (V2: whole, see Chain).</summary>
        public static Shape Edge(List<(Vector3 a, Vector3 b)> chain, SketchPlane plane) {
            var shape = new Shape();
            Outline(shape, chain.Select(e => (plane.To2(e.a), plane.To2(e.b))).Where(e => Vector2.Distance(e.Item1, e.Item2) > 1e-4f));
            return shape;
        }

        /// <summary>A hole on the plane: round as a circle, square as its square, any other as its outline.</summary>
        public static Shape Hole(HoleCollider hole, SketchPlane plane) {
            var shape = new Shape();
            AddHole(shape, hole, plane);
            return shape;
        }

        private static void AddHole(Shape shape, HoleCollider hole, SketchPlane plane) {
            var t = hole.transform;
            if (Mathf.Abs(Vector3.Dot(t.forward, plane.n)) < 0.9f) return;  // a hole across the view
            var center = plane.To2(t.position);
            var w = Mathf.Abs(t.lossyScale.x);
            var h = Mathf.Abs(t.lossyScale.y);
            var data = hole.holeData;
            var outline = data?.outline;
            var square = data != null && HoleShapes.instance != null && data.shape == HoleShapes.instance.GetShapeMesh("square");
            Vector2 Corner(float x, float y) => plane.To2(t.position + t.right * x + t.up * y);
            if (outline != null && outline.Length >= 3) {
                for (var i = 0; i < outline.Length; i++)
                    shape.holeSides.Add((Corner(outline[i].x, outline[i].y), Corner(outline[(i + 1) % outline.Length].x, outline[(i + 1) % outline.Length].y)));
            }
            else if (square || Mathf.Abs(w - h) > 1e-3f) {
                var corners = new[] { Corner(-w / 2f, -h / 2f), Corner(w / 2f, -h / 2f), Corner(w / 2f, h / 2f), Corner(-w / 2f, h / 2f) };
                for (var i = 0; i < 4; i++) shape.holeSides.Add((corners[i], corners[(i + 1) % 4]));
            }
            else shape.circles.Add((center, w / 2f));
        }

        // Pieces joined where one runs straight on into another, and doubles dropped.
        public static List<(Vector2 a, Vector2 b)> Merge(List<(Vector2 a, Vector2 b)> segments) {
            Vector2Int Key(Vector2 p) => new(Mathf.RoundToInt(p.x * 2000f), Mathf.RoundToInt(p.y * 2000f));
            var unique = new Dictionary<(Vector2Int, Vector2Int), (Vector2, Vector2)>();
            foreach (var (a, b) in segments) {
                var ka = Key(a);
                var kb = Key(b);
                if (ka == kb) continue;
                var key = ka.x < kb.x || ka.x == kb.x && ka.y < kb.y ? (ka, kb) : (kb, ka);
                unique[key] = (a, b);
            }
            // (V2 (#44): each corner once. It started over after every join, so a motor's thousands of edges froze the app.)
            var list = unique.Values.Select(v => (a: v.Item1, b: v.Item2, on: true)).ToList();
            var at = new Dictionary<Vector2Int, List<int>>();
            for (var i = 0; i < list.Count; i++)
                foreach (var k in new[] { Key(list[i].a), Key(list[i].b) }) {
                    if (!at.TryGetValue(k, out var l)) at[k] = l = new List<int>();
                    l.Add(i);
                }
            foreach (var pair in at) {
                if (pair.Value.Count != 2 || pair.Value[0] == pair.Value[1]) continue;
                var (i, j) = (pair.Value[0], pair.Value[1]);
                var (a1, b1, _) = list[i];
                var (a2, b2, _) = list[j];
                var d1 = (b1 - a1).normalized;
                var d2 = (b2 - a2).normalized;
                if (Mathf.Abs(d1.x * d2.y - d1.y * d2.x) > 0.004f) continue;
                // The two far ends.
                var far1 = Key(a1) == pair.Key ? b1 : a1;
                var far2 = Key(a2) == pair.Key ? b2 : a2;
                if (Key(far1) == Key(far2)) continue;
                list[i] = (far1, far2, true);
                list[j] = (a2, b2, false);
                var other = at[Key(far2)];
                other[other.IndexOf(j)] = i;
            }
            return list.Where(l => l.on).Select(l => (l.a, l.b)).ToList();
        }

        /// <summary>Adds the shape to the sketch as converted entities: purple, fixed where they are; edges as
        /// construction (reference) or cut lines as asked, holes as cut lines (holes in the piece made over them) unless
        /// <paramref name="holesAsReference"/>; what's already there isn't added twice. Returns how many were added.</summary>
        public static int Add(SketchData sketch, Shape shape, bool construction, bool holesAsReference = false) {
            var added = 0;
            // (V2 (#44): points by place and lines by their ends, not a search through the whole sketch for each.)
            var places = new Dictionary<Vector2Int, List<(Vector2 p, int id)>>();
            Vector2Int Cell(Vector2 p) => new(Mathf.FloorToInt(p.x * 100f), Mathf.FloorToInt(p.y * 100f));
            void Keep(Vector2 p, int id) {
                if (!places.TryGetValue(Cell(p), out var l)) places[Cell(p)] = l = new List<(Vector2, int)>();
                l.Add((p, id));
            }
            foreach (var id in sketch.entities.Where(e => e.projected).SelectMany(sketch.PointsOf).Distinct().ToList()) Keep(sketch.P(id), id);
            int PointAt(Vector2 p) {
                var cell = Cell(p);
                for (var x = -1; x <= 1; x++)
                    for (var y = -1; y <= 1; y++)
                        if (places.TryGetValue(new Vector2Int(cell.x + x, cell.y + y), out var l))
                            foreach (var (q, id) in l)
                                if (Vector2.Distance(q, p) < 1e-4f) return id;
                var made = sketch.AddPoint(p).id;
                Keep(p, made);
                return made;
            }
            var lines = new HashSet<(int, int)>();
            foreach (var e in sketch.entities)
                if (e.projected && e.kind == EntityKind.Line) lines.Add((Mathf.Min(e.a, e.b), Mathf.Max(e.a, e.b)));
            foreach (var (a, b, hole) in shape.segments.Select(x => (x.a, x.b, false)).Concat(shape.holeSides.Select(x => (x.a, x.b, true)))) {
                var (from, to) = (PointAt(a), PointAt(b));
                if (from == to || !lines.Add((Mathf.Min(from, to), Mathf.Max(from, to)))) continue;
                var line = sketch.Add(EntityKind.Line, from, to);
                line.projected = true;
                line.construction = hole ? holesAsReference : construction;
                sketch.Relate(RelationKind.Fix, line.id);
                added++;
            }
            foreach (var c in shape.curves) {   // V2 (#44)
                if (sketch.entities.Any(e => e.projected && e.kind == c.kind && Vector2.Distance(sketch.P(e.a), c.center) < 1e-3f && Mathf.Abs(e.radius - c.radius) < 1e-3f
                                             && (c.kind == EntityKind.Circle || Vector2.Distance(sketch.P(e.b), c.a) < 1e-3f && Vector2.Distance(sketch.P(e.c), c.b) < 1e-3f))) continue;
                var round = c.kind == EntityKind.Circle ? sketch.Add(EntityKind.Circle, PointAt(c.center), radius: c.radius)
                    : sketch.Add(EntityKind.Arc, PointAt(c.center), PointAt(c.a), PointAt(c.b), radius: c.radius);
                round.projected = true;
                round.construction = construction;
                sketch.Relate(RelationKind.Fix, round.id);
                added++;
            }
            foreach (var (c, r) in shape.circles) {
                if (sketch.entities.Any(e => e.projected && e.kind == EntityKind.Circle && Vector2.Distance(sketch.P(e.a), c) < 1e-4f && Mathf.Abs(e.radius - r) < 1e-4f)) continue;
                var circle = sketch.Add(EntityKind.Circle, PointAt(c), radius: r);
                circle.projected = true;
                circle.construction = holesAsReference;
                sketch.Relate(RelationKind.Fix, circle.id);
                added++;
            }
            return added;
        }
    }
}
