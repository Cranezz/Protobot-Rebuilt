using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Interface;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 114): zip ties, as teams use them (VEX's product page: "hold together and manage cables, band rubber
    // cords, attach to rollers or tank tread", "tie larger objects to metal"; legal for any purpose since 2023, only in
    // VEX's sizes): a cable tied to the structure (through two holes or round the member), cables bundled, a sensor,
    // battery or polycarbonate piece tied to metal, a tie cinched round a shaft as a collar, and a loose tie holding two
    // things at a distance (a cylinder's tubing, a tether). A loop round its posts like a rubber band (BandPost,
    // BandShape), drawn as the real thing: a flat strap with its teeth on the inside and the locking head, its tail
    // always cut flush. Pulled tight round parts that touch it holds them together (they move as one, in the build and
    // the simulation); round parts apart, or loose, it only stops them going further apart.
    public class ZipTieKind {
        public string key, name, sku;
        public float length, width, thick, maxLoop, rating, grams, packPrice;
        public Vector3 head;   // across the strap, out from it, along it
        public int pack;

        // VEX's two (vexrobotics.com/zip-ties.html): 4" x 0.100" x 0.042", 18 lb; 11" x 0.1875" x 0.055", 30 lb.
        public static readonly ZipTieKind[] All = {
            new() { key = "4", name = "4\" zip tie", sku = "276-1032", length = 4f, width = 0.100f, thick = 0.042f, maxLoop = 3.4f, rating = 18f,
                    grams = 0.4f, head = new Vector3(0.17f, 0.13f, 0.20f), pack = 100, packPrice = 6.29f },
            new() { key = "11", name = "11\" zip tie", sku = "275-0125", length = 11f, width = 0.1875f, thick = 0.055f, maxLoop = 10f, rating = 30f,
                    grams = 2.2f, head = new Vector3(0.30f, 0.22f, 0.32f), pack = 100, packPrice = 8.79f },
        };

        public static ZipTieKind Of(string key) => All.FirstOrDefault(k => k.key == key) ?? All[0];

        /// <summary>The smallest that goes round a loop this long, or null.</summary>
        public static ZipTieKind Fitting(float loop) => All.FirstOrDefault(k => loop <= k.maxLoop);

        /// <summary>V2 (build 115): the smallest that goes round a loop this long and still has a tail this long left.</summary>
        public static ZipTieKind Fitting(float loop, float tail) => All.FirstOrDefault(k => loop <= k.maxLoop && tail <= k.TailRoom(loop) + 0.001f);

        /// <summary>The strap left past the head once it's round a loop this long (what an intake flap can be cut to).</summary>
        public float TailRoom(float loop) => Mathf.Max(0f, length - loop - head.z - 0.15f);
    }

    public class ZipTie : MonoBehaviour {
        public ZipTieKind kind = ZipTieKind.All[0];
        public readonly List<BandPost> posts = new();
        public float slack;              // inches of strap beyond a tight loop (0: pulled tight)
        // V2 (build 115): an intake flap: the tail left this long instead of cut flush, and the way its head faces in
        // the first post's part (so a flap on a roller turns with it); zero: the head goes on the longest straight run.
        public float tail;
        public Vector3 headLocal;
        private Vector3 fallbackNormal = Vector3.up;

        public static readonly List<ZipTie> All = new();
        public TieShape Shape { get; private set; }

        private Mesh mesh, hitMesh;
        private MeshCollider hit;
        private string parsedToken;
        private long seenVersion = -1;
        private Vector3[] lastCenters = new Vector3[0];
        private readonly List<GameObject> linked = new();

        /// <summary>Parts a tight tie goes round that come this close are pressed together and held as one.</summary>
        public const float ClampGap = 0.1f;

        public bool Tight => slack < 0.01f;

        private void Awake() {
            All.Add(this);
            mesh = new Mesh { name = "Zip tie" };
            hitMesh = new Mesh { name = "Zip tie (clicks)" };
            GetComponent<MeshFilter>().sharedMesh = mesh;
            var child = transform.Find("Strap");
            if (child == null) {
                child = new GameObject("Strap") { layer = gameObject.layer }.transform;
                child.SetParent(transform, false);
                child.gameObject.AddComponent<SelectAs>().target = gameObject;
            }
            child.GetComponent<SelectAs>().target = gameObject;
            hit = child.gameObject.GetOrAdd<MeshCollider>();
            hit.sharedMesh = null;
        }

        private void OnDestroy() {
            All.Remove(this);
            Unlink();
            if (mesh != null) Destroy(mesh);
            if (hitMesh != null) Destroy(hitMesh);
        }

        // ------------------------------------------------------------------ the loop

        public class TieShape {
            public BandShape loop;
            public Vector3 headAt, along, outward;   // the head's place on the strap, the strap's way there, out of the loop
            public float length;
            public float tail;                         // V2 (build 115): an intake flap's tail (0: cut flush)
            public readonly List<Vector3> tailLine = new();   // its middle line, from the head out to the cut end
            public string problem;
            public bool Valid => problem == null && loop != null && loop.Valid;
        }

        /// <summary>The loop round these posts (world), tight or with slack, and where its head sits; with a tail
        /// (an intake flap), the strap left that long out of the head.</summary>
        public static TieShape ShapeOf(IList<(Vector3 center, Vector3 axis, float radius, bool hole)> posts, ZipTieKind kind, float slack, Vector3 fallback, Vector3? headNear = null, float tail = 0f) {
            var shape = new TieShape { tail = tail > 0.01f ? tail : 0f };
            if (posts.Count == 0) {
                shape.problem = "Click what it goes round";
                return shape;
            }
            var half = kind.thick / 2f;
            BandShape loop;
            if (posts.Count == 1) {
                // Cinched round one thing (a shaft, a standoff, a cable bundle): a ring square to it.
                var p = posts[0];
                if (p.axis == Vector3.zero || p.hole) {
                    shape.problem = "Click something else it goes round too";
                    return shape;
                }
                loop = Ring(p.center, p.axis, p.radius + half);
            }
            else {
                // Through a hole: round the metal behind it, away from the other things it goes round.
                var middle = Vector3.zero;
                foreach (var p in posts) middle += p.center;
                middle /= posts.Count;
                var list = new List<(Vector3, Vector3, float, bool, bool)>();
                foreach (var p in posts) {
                    if (p.hole && p.axis != Vector3.zero) {
                        var side = Vector3.Dot(middle - p.center, p.axis) >= 0f ? 1f : -1f;
                        list.Add((p.center - p.axis * side * (p.radius / 2f + kind.thick), p.axis, 0.02f, false, true));
                    }
                    else list.Add((p.center, p.axis, p.radius, false, false));
                }
                loop = BandShape.Of(list, fallback, half);
            }
            if (!loop.Valid) {
                shape.problem = loop.problem;
                return shape;
            }
            if (slack > 0.01f) loop = Loosen(loop, slack);
            shape.loop = loop;
            shape.length = loop.length;
            if (shape.length > kind.maxLoop + 0.01f) {
                var bigger = ZipTieKind.Fitting(shape.length);
                shape.problem = bigger == null ? "Too long for one zip tie (" + Inch.Format(Mathf.Round(shape.length * 4f) / 4f) + " round): split it into two"
                                               : "Too long for a " + kind.name + ": use an " + bigger.name;
                return shape;
            }
            if (shape.tail > kind.TailRoom(shape.length) + 0.001f) {
                var longer = ZipTieKind.Fitting(shape.length, shape.tail);
                var room = kind.TailRoom(shape.length);
                shape.problem = longer != null && longer != kind ? "A " + kind.name + " has only " + Inch.Format(Mathf.Floor(room * 8f) / 8f) + " left for a flap: use an " + longer.name
                                                                 : "Too long a flap: " + Inch.Format(Mathf.Floor(room * 8f) / 8f) + " of strap is left past the head";
                return shape;
            }
            Head(shape, headNear);
            if (shape.tail > 0f) TailPoints(shape, kind);
            return shape;
        }

        // V2 (build 115): an intake flap's tail. The strap comes out of the top of the head, square to the loop (as a
        // cinched tie's tail stands out of it), leaning back a little and curling a little more toward its end (the set
        // nylon takes on the reel).
        private static void TailPoints(TieShape shape, ZipTieKind kind) {
            shape.tailLine.Clear();
            var headCenter = shape.headAt + shape.outward * (kind.thick / 2f + kind.head.y / 2f - kind.thick * 0.6f);
            var p = headCenter + shape.outward * (kind.head.y / 2f - kind.thick) + shape.along * SlotOffset(kind);
            var start = (shape.outward * 0.97f - shape.along * 0.24f).normalized;
            var curled = (shape.outward * 0.85f - shape.along * 0.53f).normalized;
            var n = Mathf.Clamp(Mathf.CeilToInt(shape.tail / 0.2f), 2, 24);
            var step = shape.tail / n;
            shape.tailLine.Add(p);
            for (var i = 0; i < n; i++) {
                var t = (i + 0.5f) / n;
                p += Vector3.Slerp(start, curled, t * t) * step;
                shape.tailLine.Add(p);
            }
        }

        private static BandShape Ring(Vector3 center, Vector3 axis, float radius) {
            var ring = new BandShape { normal = axis.normalized };
            var u = Vector3.ProjectOnPlane(Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right, axis).normalized;
            var v = Vector3.Cross(axis.normalized, u);
            const int Steps = 48;
            for (var i = 0; i < Steps; i++) {
                var a = i * Mathf.PI * 2f / Steps;
                ring.line.Add(center + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius);
            }
            ring.length = 2f * Mathf.PI * radius;
            return ring;
        }

        // Loose: the loop moved out all round so it's `slack` longer (a convex loop moved out by d grows by 2 pi d).
        private static BandShape Loosen(BandShape loop, float slack) {
            var middle = loop.line.Aggregate(Vector3.zero, (s, p) => s + p) / loop.line.Count;
            var d = slack / (2f * Mathf.PI);
            var looser = new BandShape { normal = loop.normal, length = loop.length + slack };
            var n = loop.line.Count;
            for (var i = 0; i < n; i++) {
                var tangent = Strands.Tangent(loop.line, i, true);
                var outward = Vector3.Cross(tangent, loop.normal).normalized;
                if (Vector3.Dot(outward, loop.line[i] - middle) < 0f) outward = -outward;
                looser.line.Add(loop.line[i] + outward * d);
            }
            foreach (var s in loop.spans) looser.spans.Add(s);
            return looser;
        }

        // The head: on the longest straight run (clear of what it's round), or nearest the given point.
        private static void Head(TieShape shape, Vector3? near) {
            var line = shape.loop.line;
            var middle = line.Aggregate(Vector3.zero, (s, p) => s + p) / line.Count;
            var at = 0;
            if (near != null) {
                var best = float.MaxValue;
                for (var i = 0; i < line.Count; i++) {
                    var d = (line[i] - near.Value).sqrMagnitude;
                    if (d < best) { best = d; at = i; }
                }
            }
            else {
                // the middle of the longest straight run between corners
                var bestRun = -1f;
                var n = line.Count;
                var start = 0;
                for (var i = 1; i <= n; i++) {
                    var a = Strands.Tangent(line, (i - 1) % n, true);
                    var b = Strands.Tangent(line, i % n, true);
                    if (Vector3.Angle(a, b) < 3f && i < n) continue;
                    var run = 0f;
                    for (var k = start; k < i; k++) run += Vector3.Distance(line[k % n], line[(k + 1) % n]);
                    if (run > bestRun) {
                        bestRun = run;
                        at = (start + i) / 2 % n;
                    }
                    start = i;
                }
            }
            shape.headAt = line[at];
            shape.along = Strands.Tangent(line, at, true);
            var outward = Vector3.Cross(shape.along, shape.loop.normal).normalized;
            if (Vector3.Dot(outward, line[at] - middle) < 0f) outward = -outward;
            shape.outward = outward;
        }

        /// <summary>The things a tight tie goes round, in order round the loop (it follows their outline, whatever
        /// order they were picked in); one inside the outline of the others (a tight tie doesn't touch it) is left out.</summary>
        public static List<BandPost> Order(IList<BandPost> picked) {
            var list = picked.Where(p => p != null).ToList();
            if (list.Count < 3) return list;
            var centers = list.Select(p => p.Center).ToList();
            var middle = centers.Aggregate(Vector3.zero, (a, b) => a + b) / centers.Count;
            // the loop's plane: square to the posts' axes (not holes'), else to the points' own spread
            var normal = Vector3.zero;
            foreach (var p in list)
                if (!p.hole && p.HasAxis) normal += Vector3.Dot(p.Axis, normal) < 0f ? -p.Axis : p.Axis;
            if (normal.sqrMagnitude < 1e-6f)
                for (var i = 1; i + 1 < centers.Count && normal.sqrMagnitude < 1e-6f; i++)
                    normal = Vector3.Cross(centers[i] - centers[0], centers[i + 1] - centers[0]);
            if (normal.sqrMagnitude < 1e-6f) return list;
            normal.Normalize();
            var u = Vector3.ProjectOnPlane(centers[0] - middle, normal);
            if (u.sqrMagnitude < 1e-8f) u = Vector3.ProjectOnPlane(Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right, normal);
            u.Normalize();
            var v = Vector3.Cross(normal, u);
            var flat = list.Select(p => new Vector2(Vector3.Dot(p.Center - middle, u), Vector3.Dot(p.Center - middle, v))).ToList();
            var order = Enumerable.Range(0, list.Count).OrderBy(i => Mathf.Atan2(flat[i].y, flat[i].x)).ToList();
            // out: a point well inside the outline of its neighbours (the tie runs past it)
            var changed = true;
            while (changed && order.Count > 3) {
                changed = false;
                for (var k = 0; k < order.Count; k++) {
                    var a = flat[order[(k - 1 + order.Count) % order.Count]];
                    var b = flat[order[k]];
                    var c = flat[order[(k + 1) % order.Count]];
                    var turn = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);   // > 0: b out past the line a-c (counterclockwise loop)
                    var reach = (c - a).magnitude;
                    if (turn / Mathf.Max(reach, 1e-4f) < -(list[order[k]].radius + 0.01f)) {
                        order.RemoveAt(k);
                        changed = true;
                        break;
                    }
                }
            }
            return order.Select(i => list[i]).ToList();
        }

        // ------------------------------------------------------------------ drawing

        /// <summary>The strap (teeth inside), the head and the cut-off tail, relative to origin.</summary>
        public static void BuildMesh(Mesh mesh, TieShape shape, ZipTieKind kind, Vector3 origin) {
            mesh.Clear();
            if (shape == null || !shape.Valid) return;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var loop = shape.loop;
            var line = loop.line.Select(p => p - origin).ToList();
            Strands.Ribbon(line, loop.normal, kind.width, kind.thick, vertices, normals, triangles);
            // The teeth: small ridges across the inside of the strap.
            var middle = line.Aggregate(Vector3.zero, (s, p) => s + p) / line.Count;
            var pitch = kind.width * 0.55f;
            var walked = 0f;
            var next = pitch;
            for (var i = 0; i < line.Count; i++) {
                var a = line[i];
                var b = line[(i + 1) % line.Count];
                var seg = Vector3.Distance(a, b);
                while (walked + seg >= next) {
                    var t = (next - walked) / Mathf.Max(seg, 1e-5f);
                    var p = Vector3.Lerp(a, b, t);
                    var along = (b - a).normalized;
                    var inward = Vector3.Cross(along, loop.normal).normalized;
                    if (Vector3.Dot(inward, middle - p) < 0f) inward = -inward;
                    // not under the head
                    if ((p + origin - shape.headAt).magnitude > kind.head.z * 0.7f)
                        Box(vertices, normals, triangles, p + inward * (kind.thick / 2f + kind.thick * 0.12f), along, loop.normal, inward,
                            new Vector3(pitch * 0.35f, kind.width * 0.86f, kind.thick * 0.24f), 0f);
                    next += pitch;
                }
                walked += seg;
            }
            // The head (V2, build 116: modelled as the real one): a block with rounded corners and a rounded top edge on
            // the outside of the strap, the strap's slot open in its top.
            var headCenter = shape.headAt - origin + shape.outward * (kind.thick / 2f + kind.head.y / 2f - kind.thick * 0.6f);
            HeadMesh(vertices, normals, triangles, headCenter, shape.along, loop.normal, shape.outward, kind);
            if (shape.tail > 0f && shape.tailLine.Count > 1) {
                // V2 (build 115): an intake flap: the tail left long, cut square at its end, its teeth on one face.
                var tl = shape.tailLine;
                walked = 0f;
                next = pitch * 2f;
                for (var i = 0; i + 1 < tl.Count; i++) {
                    var a = tl[i] - origin;
                    var b = tl[i + 1] - origin;
                    var seg = Vector3.Distance(a, b);
                    if (seg < 1e-5f) continue;
                    var dir = (b - a) / seg;
                    var face = Vector3.Cross(loop.normal, dir).normalized;
                    if (Vector3.Dot(face, shape.along) < 0f) face = -face;
                    // a little longer than the segment, so the joints between them close
                    Box(vertices, normals, triangles, (a + b) / 2f, dir, loop.normal, face, new Vector3(seg + kind.thick * 0.5f, kind.width, kind.thick), 0f);
                    while (walked + seg >= next && next < shape.tail - pitch) {
                        var p = Vector3.Lerp(a, b, (next - walked) / seg);
                        Box(vertices, normals, triangles, p + face * (kind.thick / 2f + kind.thick * 0.12f), dir, loop.normal, face,
                            new Vector3(pitch * 0.35f, kind.width * 0.86f, kind.thick * 0.24f), 0f);
                        next += pitch;
                    }
                    walked += seg;
                }
            }
            else {
                // The tail, cut off flush: the strap's cut end in the slot, level with the top of the head.
                var slot = headCenter + shape.along * SlotOffset(kind);
                var depth = kind.head.y * 0.5f;
                Box(vertices, normals, triangles, slot + shape.outward * (kind.head.y / 2f - 0.004f - depth / 2f), shape.along, loop.normal, shape.outward,
                    new Vector3(kind.thick, kind.width * 0.98f, depth), 0f);
            }
            mesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        /// <summary>V2 (build 115): an intake flap on a chain link, in the link's own frame (x along the chain, y into the
        /// loop, z across it): a tie pulled tight round the link at x (its section halfW across, halfH deep), its head on
        /// the outside and its tail standing out of the loop. The smallest tie that leaves that tail; null if none does.</summary>
        public static (TieShape shape, ZipTieKind kind) LinkFlap(Mesh mesh, float x, float halfW, float halfH, float tail, ZipTieKind size = null) {
            var corners = new List<(Vector3, Vector3, float, bool)>();
            foreach (var (y, z) in new[] { (1f, 1f), (1f, -1f), (-1f, -1f), (-1f, 1f) })
                corners.Add((new Vector3(x, y * halfH, z * halfW), Vector3.zero, 0.01f, false));
            var near = new Vector3(x, -halfH - 1f, 0f);
            foreach (var kind in size != null ? new[] { size } : ZipTieKind.All) {
                var shape = ShapeOf(corners, kind, 0f, Vector3.right, near, tail);
                if (!shape.Valid) continue;
                if (mesh != null) BuildMesh(mesh, shape, kind, Vector3.zero);
                return (shape, kind);
            }
            if (mesh != null) mesh.Clear();
            return (null, null);
        }

        // V2 (build 116): where the strap's slot is along the head (from its middle): toward the strap's free end.
        private static float SlotOffset(ZipTieKind kind) => -kind.head.z * 0.16f;

        // A rounded rectangle (half sizes ha along a, hb along b, corner radius r), counterclockwise, `per` points a corner.
        private static List<Vector2> RoundedRect(float ha, float hb, float r, int per) {
            r = Mathf.Min(r, Mathf.Min(ha, hb) * 0.95f);
            var list = new List<Vector2>();
            var corners = new[] { new Vector2(ha - r, hb - r), new Vector2(-ha + r, hb - r), new Vector2(-ha + r, -hb + r), new Vector2(ha - r, -hb + r) };
            for (var c = 0; c < 4; c++)
                for (var k = 0; k <= per; k++) {
                    var angle = (c * 90f + k * 90f / per) * Mathf.Deg2Rad;
                    list.Add(corners[c] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r);
                }
            return list;
        }

        /// <summary>V2 (build 116): a zip tie's head, as the real one: rounded corners, its top edge rounded over, and
        /// the slot the strap goes through open in its top (a walls and a floor, so it reads as a hole).</summary>
        private static void HeadMesh(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, Vector3 center, Vector3 a, Vector3 b, Vector3 c, ZipTieKind kind) {
            a.Normalize(); b.Normalize(); c.Normalize();
            var ha = kind.head.z / 2f;
            var hb = kind.head.x / 2f;
            var h = kind.head.y;
            const int Per = 4;
            var outline = RoundedRect(ha, hb, Mathf.Min(ha, hb) * 0.45f, Per);
            var n = outline.Count;
            var fillet = h * 0.28f;
            Vector3 At(Vector2 q, float up) => center + a * q.x + b * q.y + c * (up - h / 2f);
            Vector2 Normal2(List<Vector2> loop, int i) {
                var prev = loop[(i - 1 + loop.Count) % loop.Count];
                var next = loop[(i + 1) % loop.Count];
                var t = (next - prev).normalized;
                return new Vector2(t.y, -t.x);   // (counterclockwise loop: out)
            }
            // rings from the bottom up: the straight side, then round the fillet to the top face (inset by the fillet)
            const int Arc = 4;
            var rings = new List<(float inset, float up, float lean)>();   // lean: 0 = side, 1 = straight up
            rings.Add((0f, 0f, 0f));
            for (var k = 0; k <= Arc; k++) {
                var t = k * 90f / Arc * Mathf.Deg2Rad;
                rings.Add((fillet * (1f - Mathf.Cos(t)), h - fillet + fillet * Mathf.Sin(t), t / (Mathf.PI / 2f)));
            }
            var start = vertices.Count;
            var outward = new List<Vector2>();
            for (var i = 0; i < n; i++) outward.Add(Normal2(outline, i));
            foreach (var (inset, up, lean) in rings)
                for (var i = 0; i < n; i++) {
                    var q = outline[i] - outward[i] * inset;
                    vertices.Add(At(q, up));
                    var side = a * outward[i].x + b * outward[i].y;
                    var angle = lean * Mathf.PI / 2f;
                    normals.Add((side * Mathf.Cos(angle) + c * Mathf.Sin(angle)).normalized);
                }
            for (var r = 0; r + 1 < rings.Count; r++)
                for (var i = 0; i < n; i++) {
                    int p0 = start + r * n + i, p1 = start + r * n + (i + 1) % n, q0 = p0 + n, q1 = p1 + n;
                    AddFacing(vertices, triangles, p0, p1, q1, normals[p0]);
                    AddFacing(vertices, triangles, p0, q1, q0, normals[p0]);
                }
            // the top: from the top ring in to the slot's rim
            var top = start + (rings.Count - 1) * n;
            var slotCenter = new Vector2(SlotOffset(kind), 0f);
            var slot = RoundedRect(kind.thick * 0.68f, kind.width * 0.54f, kind.thick * 0.2f, Per).Select(q => q + slotCenter).ToList();
            var rim = vertices.Count;
            foreach (var q in slot) {
                vertices.Add(At(q, h));
                normals.Add(c);
            }
            var topFlat = vertices.Count;
            for (var i = 0; i < n; i++) {
                vertices.Add(vertices[top + i]);
                normals.Add(c);
            }
            for (var i = 0; i < n; i++) {
                int o0 = topFlat + i, o1 = topFlat + (i + 1) % n, i0 = rim + i, i1 = rim + (i + 1) % n;
                AddFacing(vertices, triangles, o0, o1, i1, c);
                AddFacing(vertices, triangles, o0, i1, i0, c);
            }
            // the slot's walls down to its floor (the strap in it)
            var depth = h * 0.55f;
            var walls = vertices.Count;
            for (var i = 0; i < n; i++) {
                var inward = -Normal2(slot, i);
                var wn = a * inward.x + b * inward.y;
                vertices.Add(At(slot[i], h));
                normals.Add(wn);
                vertices.Add(At(slot[i], h - depth));
                normals.Add(wn);
            }
            for (var i = 0; i < n; i++) {
                int t0 = walls + i * 2, b0 = t0 + 1, t1 = walls + (i + 1) % n * 2, b1 = t1 + 1;
                AddFacing(vertices, triangles, t0, b0, b1, normals[t0]);
                AddFacing(vertices, triangles, t0, b1, t1, normals[t0]);
            }
            var floor = vertices.Count;
            foreach (var q in slot) {
                vertices.Add(At(q, h - depth));
                normals.Add(c);
            }
            for (var i = 1; i + 1 < n; i++) AddFacing(vertices, triangles, floor, floor + i, floor + i + 1, c);
            // the bottom
            var bottom = vertices.Count;
            foreach (var q in outline) {
                vertices.Add(At(q, 0f));
                normals.Add(-c);
            }
            for (var i = 1; i + 1 < n; i++) AddFacing(vertices, triangles, bottom, bottom + i, bottom + i + 1, -c);
        }

        // A triangle wound to face along `normal`.
        private static void AddFacing(List<Vector3> vertices, List<int> triangles, int i0, int i1, int i2, Vector3 normal) {
            if (Vector3.Dot(Vector3.Cross(vertices[i1] - vertices[i0], vertices[i2] - vertices[i0]), normal) >= 0f) triangles.AddRange(new[] { i0, i1, i2 });
            else triangles.AddRange(new[] { i0, i2, i1 });
        }

        // A box (size along x, y, z = a, b, c axes) with its edges along a cut off by `bevel` of the smaller side.
        private static void Box(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, Vector3 center, Vector3 a, Vector3 b, Vector3 c, Vector3 size, float bevel) {
            a.Normalize(); b.Normalize(); c.Normalize();
            var hx = size.x / 2f;
            var hy = size.y / 2f;
            var hz = size.z / 2f;
            var cut = Mathf.Min(hy, hz) * bevel;
            // the cross-section (b, c) as an octagon when bevelled, a square otherwise
            var section = cut > 1e-5f
                ? new[] { new Vector2(hy - cut, hz), new Vector2(-hy + cut, hz), new Vector2(-hy, hz - cut), new Vector2(-hy, -hz + cut),
                          new Vector2(-hy + cut, -hz), new Vector2(hy - cut, -hz), new Vector2(hy, -hz + cut), new Vector2(hy, hz - cut) }
                : new[] { new Vector2(hy, hz), new Vector2(-hy, hz), new Vector2(-hy, -hz), new Vector2(hy, -hz) };
            Vector3 P(Vector2 s, float x) => center + a * x + b * s.x + c * s.y;
            var m = section.Length;
            for (var i = 0; i < m; i++) {
                var s0 = section[i];
                var s1 = section[(i + 1) % m];
                var mid = (s0 + s1) / 2f;
                var edge = s1 - s0;
                var outward2 = new Vector2(edge.y, -edge.x).normalized;
                if (Vector2.Dot(outward2, mid) < 0f) outward2 = -outward2;
                var normal = (b * outward2.x + c * outward2.y).normalized;
                var start = vertices.Count;
                vertices.Add(P(s0, -hx)); vertices.Add(P(s1, -hx)); vertices.Add(P(s1, hx)); vertices.Add(P(s0, hx));
                for (var k = 0; k < 4; k++) normals.Add(normal);
                Quad(vertices, triangles, start, normal);
            }
            foreach (var end in new[] { -1f, 1f }) {
                var start = vertices.Count;
                foreach (var s in section) {
                    vertices.Add(P(s, hx * end));
                    normals.Add(a * end);
                }
                for (var i = 1; i + 1 < m; i++) {
                    var t0 = start;
                    var t1 = start + i;
                    var t2 = start + i + 1;
                    // facing out of the end
                    if (Vector3.Dot(Vector3.Cross(vertices[t1] - vertices[t0], vertices[t2] - vertices[t0]), a * end) < 0f) (t1, t2) = (t2, t1);
                    triangles.AddRange(new[] { t0, t1, t2 });
                }
            }
        }

        private static void Quad(List<Vector3> vertices, List<int> triangles, int start, Vector3 normal) {
            var t = new[] { start, start + 1, start + 2, start, start + 2, start + 3 };
            if (Vector3.Dot(Vector3.Cross(vertices[start + 1] - vertices[start], vertices[start + 2] - vertices[start]), normal) < 0f)
                t = new[] { start, start + 2, start + 1, start, start + 3, start + 2 };
            triangles.AddRange(t);
        }

        private void Draw() {
            mesh.Clear();
            hitMesh.Clear();
            if (Shape == null || !Shape.Valid) {
                hit.sharedMesh = null;
                return;
            }
            var origin = transform.position;
            BuildMesh(mesh, Shape, kind, origin);
            var hv = new List<Vector3>();
            var hn = new List<Vector3>();
            var ht = new List<int>();
            Strands.Tube(Shape.loop.line.Select(p => p - origin).ToList(), true, Mathf.Max(0.07f, kind.width * 0.8f), 6, hv, hn, ht, Shape.loop.normal);
            if (Shape.tailLine.Count > 1)   // V2 (build 115): a flap's tail is clicked too
                Strands.Tube(Shape.tailLine.Select(p => p - origin).ToList(), false, Mathf.Max(0.07f, kind.width * 0.8f), 6, hv, hn, ht, Shape.loop.normal);
            hitMesh.SetVertices(hv);
            hitMesh.SetNormals(hn);
            hitMesh.SetTriangles(ht, 0);
            hitMesh.RecalculateBounds();
            hit.sharedMesh = null;
            hit.sharedMesh = hitMesh;
        }

        // ------------------------------------------------------------------ what it holds

        /// <summary>Each pair of things next to each other round the loop on different parts: held together (tight
        /// and touching) or only kept from going further apart than now (+ its slack).</summary>
        public List<(BandPost a, BandPost b, bool clamp, float most)> Pairs() {
            var list = new List<(BandPost, BandPost, bool, float)>();
            if (Shape == null || !Shape.Valid || posts.Count < 2) return list;
            for (var i = 0; i < posts.Count; i++) {
                var a = posts[i];
                var b = posts[(i + 1) % posts.Count];
                if (posts.Count == 2 && i == 1) break;
                if (a.part == null || b.part == null || a.part == b.part || IsCable(a.part) || IsCable(b.part)) continue;
                var apart = Vector3.Distance(a.Center, b.Center);
                list.Add((a, b, Tight && Touching(a.part, b.part), apart + slack / 2f + 0.01f));
            }
            return list;
        }

        /// <summary>V2 (build 201, issue #38): the pairs of tight ties round the axles of two gears in mesh, each post on one gear's line (a
        /// lift's 60T gears turning on a standoff that is zip-tied to the pinion's shaft, nothing else holding that standoff).
        /// The strap keeps the axles from parting and the teeth keep them from closing in, so the tie holds the gears in mesh
        /// as a bearing would. (A tie's pull alone held them only from going further apart: the axle dropped round the
        /// pinion's shaft in Simulate and the pinion turned without the gears.)</summary>
        public static List<(BandPost a, Rotor ra, BandPost b, Rotor rb)> MeshPairs(List<Rotor> rotors) {
            var found = new List<(BandPost, Rotor, BandPost, Rotor)>();
            var geared = rotors.Where(r => r.gears.Count > 0).ToList();
            if (geared.Count < 2) return found;
            static bool OnLine(BandPost post, Rotor r) =>
                Mathf.Abs(Vector3.Dot(post.Axis, r.axis.normalized)) > 0.99f && Vector3.ProjectOnPlane(post.Center - r.start, r.axis).magnitude < 0.1f;
            foreach (var tie in All) {
                if (tie == null || !tie.Tight || !tie.gameObject.activeInHierarchy || tie.gameObject.IsDeleted()) continue;
                foreach (var (a, b, clamp, _) in tie.Pairs()) {
                    if (clamp || !a.HasAxis || !b.HasAxis || Mathf.Abs(Vector3.Dot(a.Axis, b.Axis)) < 0.99f) continue;
                    var pair = (from ra in geared where OnLine(a, ra)
                                from rb in geared where rb != ra && OnLine(b, rb) && !OnLine(a, rb)
                                where ra.gears.Any(ga => rb.gears.Any(gb => GearTrain.Meshes(ga, gb)))
                                select (ra, rb)).FirstOrDefault();
                    if (pair.ra != null) found.Add((a, pair.ra, b, pair.rb));
                }
            }
            return found;
        }

        private static bool IsCable(GameObject part) => part.GetComponent<PneumaticTube>() != null;

        private static readonly Dictionary<(GameObject, GameObject), (long version, bool touching)> touchingSeen = new();

        /// <summary>Two parts touch (within ClampGap of each other): a tight tie round them presses them together.
        /// A few hundred of one's points against the other's own (Default layer) mesh collider; kept until the build changes.</summary>
        public static bool Touching(GameObject a, GameObject b) {
            if (a == null || b == null) return false;
            if (touchingSeen.TryGetValue((a, b), out var seen) && seen.version == Dynamics.Version) return seen.touching;
            var touching = Near(a, b) || Near(b, a);
            touchingSeen[(a, b)] = (Dynamics.Version, touching);
            return touching;
        }

        private static readonly Collider[] around = new Collider[16];

        private static bool Near(GameObject from, GameObject to) {
            var renderers = to.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return false;
            var box = renderers[0].bounds;
            foreach (var r in renderers) box.Encapsulate(r.bounds);
            box.Expand(ClampGap * 2f);
            foreach (var filter in from.GetComponentsInChildren<MeshFilter>()) {
                if (filter.sharedMesh == null || !filter.sharedMesh.isReadable || filter.GetComponent<HoleCollider>() != null) continue;
                var vertices = filter.sharedMesh.vertices;
                var step = Mathf.Max(1, vertices.Length / 400);
                var m = filter.transform.localToWorldMatrix;
                for (var i = 0; i < vertices.Length; i += step) {
                    var p = m.MultiplyPoint3x4(vertices[i]);
                    if (!box.Contains(p)) continue;
                    var count = Physics.OverlapSphereNonAlloc(p, ClampGap, around, 1, QueryTriggerInteraction.Ignore);
                    for (var k = 0; k < count; k++) {
                        var owner = SelectAs.Resolve(around[k].gameObject) ?? around[k].GetComponentInParent<SavedObject>()?.gameObject;
                        if (owner == to) return true;
                    }
                }
            }
            return false;
        }

        // Parts held together move as one in the build: linked through the tie.
        private void Relink() {
            Unlink();
            if (gameObject.IsDeleted()) return;
            foreach (var (a, b, clamp, _) in Pairs()) {
                if (!clamp) continue;
                foreach (var p in new[] { a.part, b.part })
                    if (!linked.Contains(p)) {
                        GroupManager.Link(gameObject, p);
                        linked.Add(p);
                    }
            }
        }

        private void Unlink() {
            foreach (var p in linked) GroupManager.Unlink(gameObject, p);
            linked.Clear();
        }

        public string Describe() {
            if (Shape == null) return "";
            if (!Shape.Valid) return Shape.problem;
            return Describe(kind, Shape.length, slack, Pairs(), tail);
        }

        public static string Describe(ZipTieKind kind, float loop, float slack, List<(BandPost a, BandPost b, bool clamp, float most)> pairs, float tail = 0f) {
            var text = kind.name + " · " + Inch.Format(Mathf.Round(loop * 8f) / 8f) + " round" + (slack > 0.01f ? " · loose by " + Inch.Format(Mathf.Round(slack * 8f) / 8f) : " · pulled tight");
            if (tail > 0.01f) text += "\nIntake flap: tail cut to " + Inch.Format(Mathf.Round(tail * 16f) / 16f);
            var held = pairs.Where(p => p.clamp).Select(p => Both(p.a.part, p.b.part)).Distinct().ToList();
            var tethered = pairs.Where(p => !p.clamp).Select(p => Both(p.a.part, p.b.part)).Distinct().ToList();
            if (held.Count > 0) text += "\nHolds the " + string.Join(", ", held) + " together";
            if (tethered.Count > 0) text += "\nKeeps the " + string.Join(", ", tethered) + " from going further apart";
            return text;
        }

        // "the C-Channel and Distance Sensor", the same whichever way round
        private static string Both(GameObject a, GameObject b) {
            var names = new[] { PartLabels.Short(a), PartLabels.Short(b) }.OrderBy(n => n).ToArray();
            return names[0] + " and " + names[1];
        }

        // ------------------------------------------------------------------ saving

        private static string F(float f) => f.ToString("0.####", CultureInfo.InvariantCulture);
        private static string V(Vector3 v) => F(v.x) + "," + F(v.y) + "," + F(v.z);

        /// <summary>"kind|slack|normal|posts" (posts relative to the tie's place: center, axis, radius, flags), then for
        /// an intake flap "|tail|head" (the head's way in the first post's part).</summary>
        public string Token() {
            var origin = transform.position;
            var list = posts.Select(p => V(p.Center - origin) + "," + V(p.Axis) + "," + F(p.radius) + "," + (p.hole ? 2 : 0));
            var token = kind.key + "|" + F(slack) + "|" + V(fallbackNormal) + "|" + string.Join("/", list);
            if (tail > 0.01f) token += "|" + F(tail) + "|" + V(headLocal);
            return token;
        }

        private void Save() {
            var token = Token();
            Dynamics.SetToken(gameObject, "ziptie", token);
            parsedToken = token;
        }

        /// <summary>Sets it round these posts (world), then saves it.</summary>
        public void Set(IList<BandPost> newPosts, ZipTieKind newKind, float newSlack, Vector3 normal, float newTail = 0f, Vector3? headWorld = null) {
            posts.Clear();
            foreach (var p in newPosts) posts.Add(p.Copy());
            UseKind(newKind);
            slack = Mathf.Max(0f, newSlack);
            tail = Mathf.Max(0f, newTail);
            headLocal = Vector3.zero;
            if (headWorld is Vector3 h && h.sqrMagnitude > 1e-8f && posts.Count > 0)
                headLocal = posts[0].part != null ? posts[0].part.transform.InverseTransformDirection(h.normalized) : h.normalized;
            if (normal.sqrMagnitude > 1e-6f) fallbackNormal = normal.normalized;
            if (posts.Count > 0) transform.SetPositionAndRotation(posts[0].Center, Quaternion.identity);
            Save();
            Refresh(true);
        }

        /// <summary>Another size or slack (its posts stay).</summary>
        public void Change(ZipTieKind newKind, float newSlack, float newTail) {
            UseKind(newKind);
            slack = Mathf.Max(0f, newSlack);
            if (newTail > 0.01f && tail <= 0.01f && headLocal == Vector3.zero && Shape != null && Shape.Valid && posts.Count > 0) {
                // a tie made into a flap keeps its head where it is (and turns with its part from now on)
                var h = Shape.outward;
                headLocal = posts[0].part != null ? posts[0].part.transform.InverseTransformDirection(h) : h;
            }
            tail = Mathf.Max(0f, newTail);
            Save();
            Refresh(true);
        }

        private void UseKind(ZipTieKind k) {
            kind = k ?? ZipTieKind.All[0];
            var saved = GetComponent<SavedObject>();
            if (saved != null && saved.id != "ZIPT-" + kind.key) saved.id = "ZIPT-" + kind.key;
            if (TryGetComponent(out Parts_List.PartName partName)) {
                partName.name = "Zip Tie " + kind.length.ToString("0", CultureInfo.InvariantCulture) + "\"";
                partName.weightInGrams = kind.grams;
            }
        }

        private static bool Parse3(string[] f, int at, out Vector3 v) {
            v = default;
            if (f.Length < at + 3) return false;
            var ok = float.TryParse(f[at], NumberStyles.Float, CultureInfo.InvariantCulture, out var x)
                     & float.TryParse(f[at + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y)
                     & float.TryParse(f[at + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out var z);
            v = new Vector3(x, y, z);
            return ok;
        }

        private void Load(string token) {
            parsedToken = token;
            posts.Clear();
            var origin = transform.position;
            var fields = token.Split('|');
            if (fields.Length < 4) return;
            UseKind(ZipTieKind.Of(fields[0]));
            float.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out slack);
            if (Parse3(fields[2].Split(','), 0, out var n) && n.sqrMagnitude > 1e-6f) fallbackNormal = n.normalized;
            foreach (var entry in fields[3].Split('/')) {
                var f = entry.Split(',');
                if (f.Length < 8 || !Parse3(f, 0, out var c) || !Parse3(f, 3, out var axis)) continue;
                float.TryParse(f[6], NumberStyles.Float, CultureInfo.InvariantCulture, out var r);
                int.TryParse(f[7], out var flags);
                posts.Add(Attach(origin + c, axis, r, (flags & 2) != 0));
            }
            tail = 0f;
            headLocal = Vector3.zero;
            if (fields.Length >= 6 && float.TryParse(fields[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var t)) {   // V2 (build 115)
                tail = Mathf.Max(0f, t);
                if (Parse3(fields[5].Split(','), 0, out var h)) headLocal = h;
            }
        }

        private BandPost Attach(Vector3 center, Vector3 axis, float radius, bool hole) {
            // V2 (#47): a point on a chain's links is the chain's (a sprocket or channel whose box reaches there took it), and
            // a round post or a hole never is (the standoff a chain was tied to came back as the chain).
            var part = IsPoint(axis, radius, hole) ? OnChain(center, OnLinks).chain?.gameObject : null;
            var reach = Mathf.Max(0.25f, (hole ? 0.05f : radius) + 0.15f);
            bool Not(GameObject p) => p == gameObject || p.GetComponent<ZipTie>() != null || p.GetComponent<ElasticBand>() != null || p.GetComponent<ChainLoop>() != null;
            // A thin round post is a standoff, a spacer or a shaft before it's the sprocket beside it (whose box covers it: the
            // tie went round with the sprocket when the chain was run).
            if (part == null && !hole && radius > 0.01f && radius < 0.25f) part = Strands.PartAt(center, reach, p => Not(p) || ChainFamily.ForSprocket(p) != null);
            if (part == null) part = Strands.PartAt(center, reach, Not);
            return new BandPost {
                part = part,
                local = part != null ? part.transform.InverseTransformPoint(center) : center,
                axisLocal = axis.sqrMagnitude < 1e-8f ? Vector3.zero : part != null ? part.transform.InverseTransformDirection(axis) : axis,
                radius = radius, hole = hole,
            };
        }

        // V2 (#47): how far from a chain's middle line a tie round its links can be, and how far a tie's other end can be
        // from the chain it was tied to.
        private const float OnLinks = 0.35f, NearChain = 1f;

        private static bool IsPoint(Vector3 axis, float radius, bool hole) => !hole && radius < 0.01f && axis.sqrMagnitude < 1e-8f;

        /// <summary>V2 (#47): the chain whose links run nearest a point (within reach), and where on them.</summary>
        private static (ChainLoop chain, Vector3 at) OnChain(Vector3 point, float reach) {
            (ChainLoop chain, Vector3 at) best = (null, point);
            foreach (var chain in ChainLoop.All) {
                if (chain == null || chain.gameObject.IsDeleted() || chain.Path == null || !chain.Path.Valid) continue;
                var local = chain.transform.InverseTransformPoint(point);
                var half = chain.family.WidthFor(chain.style) / 2f;
                var path = chain.Path.points;
                for (var i = 0; i < path.Count; i++) {
                    Vector2 a = path[i], ab = path[(i + 1) % path.Count] - a, flat = local;
                    var on = a + ab * Mathf.Clamp01(Vector2.Dot(flat - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f));
                    var at = new Vector3(on.x, on.y, Mathf.Clamp(local.z, -half, half));
                    var d = Vector3.Distance(at, local);
                    if (d >= reach) continue;
                    reach = d;
                    best = (chain, chain.transform.TransformPoint(at));
                }
            }
            return best;
        }

        // V2 (#47): a build being opened may not have all its parts in the physics yet when a tie looks for what it's on: it
        // was on nothing from then on (a chain's tie carried nothing in Simulate, about every other time). It looks again
        // some frames later; the chains are on their sprockets by the second look.
        private static readonly int[] Looks = { 1, 4, 20, 60 };
        private int loadedAt, looks = Looks.Length;

        // V2 (#47): builds up to 208 turned a chain round with its sprocket when it was run, and the end of a tie on it went
        // along: too long to draw, it looked gone. That end goes back on the chain, beside the tie's other end.
        private void Mend() {
            if (Shape == null || Shape.Valid || posts.Count != 2) return;
            for (var i = 0; i < 2; i++) {
                BandPost lost = posts[i], held = posts[1 - i];
                if (!IsPoint(lost.axisLocal, lost.radius, lost.hole) || OnChain(lost.Center, OnLinks).chain != null) continue;
                var (chain, at) = OnChain(held.Center, NearChain);
                if (chain == null) continue;
                posts[i] = new BandPost { part = chain.gameObject, local = chain.transform.InverseTransformPoint(at) };
                var saved = GetComponent<SavedObject>();
                var before = saved.state;
                Save();
                Builds.BuildsManager.Rewritten(saved, before);   // (build 214: not the player's change)
                Refresh(true);
                return;
            }
        }

        // ------------------------------------------------------------------ following its parts

        private void LateUpdate() {
            if (looks < Looks.Length && Time.frameCount >= loadedAt + Looks[looks] && !Sandbox.Running) {
                looks++;
                var found = false;
                Physics.SyncTransforms();
                for (var i = 0; i < posts.Count; i++) {
                    // V2 (#39): so does an end on a chain's links that something beside them took: the first build opened after
                    // the app starts has its chains laid out later than this looked, the sprocket got the tie, and the lift
                    // it pulls stayed down.
                    var taken = posts[i].part != null && posts[i].part.GetComponent<ChainLoop>() == null && IsPoint(posts[i].axisLocal, posts[i].radius, posts[i].hole)
                        && OnChain(posts[i].Center, OnLinks).chain != null;
                    if (posts[i].part != null && !taken) continue;
                    posts[i] = Attach(posts[i].Center, posts[i].Axis, posts[i].radius, posts[i].hole);
                    found |= posts[i].part != null;
                }
                if (found) Refresh(true);
                if (looks > 1) Mend();
            }
            var token = Dynamics.Token(gameObject, "ziptie");
            if (token == null) return;
            if (token != parsedToken) {
                Load(token);
                loadedAt = Time.frameCount;
                looks = 0;
                lastCenters = new Vector3[0];
            }
            if (seenVersion != Dynamics.Version) {
                seenVersion = Dynamics.Version;
                for (var i = 0; i < posts.Count; i++)
                    if (posts[i].part != null && posts[i].part.IsDeleted()) posts[i] = Attach(posts[i].Center, posts[i].Axis, posts[i].radius, posts[i].hole);
                Refresh(true);
                return;
            }
            Refresh(false);
        }

        /// <summary>World centers and axes of its posts now (in the simulation, where their bodies are; a cable's
        /// point on the cable as it runs now).</summary>
        public List<(Vector3 center, Vector3 axis, float radius, bool hole)> PostsNow() {
            var running = Sandbox.Running;
            var list = new List<(Vector3, Vector3, float, bool)>();
            foreach (var p in posts) {
                var c = p.Center;
                var axis = p.Axis;
                if (p.part != null && p.part.TryGetComponent(out PneumaticTube tube) && tube.Line.Count > 1) (c, axis) = OnCable(tube, c, axis);
                // V2 (build 188, issue #27): on a chain: its link, where the chain has run it to
                else if (running && p.part != null && p.part.GetComponent<ChainLoop>() != null && Sandbox.ChainPoint(p.part, c, out var onChain)) c = onChain;
                else if (running && p.part != null) {
                    c = Sandbox.SimPoint(p.part, c);
                    if (axis != Vector3.zero) axis = Sandbox.SimDirection(p.part, axis);
                }
                list.Add((c, axis, p.radius, p.hole));
            }
            return list;
        }

        /// <summary>The nearest point of a cable (or tubing) to a point, and its way there.</summary>
        public static (Vector3 point, Vector3 along) OnCable(PneumaticTube tube, Vector3 near, Vector3 fallback) {
            var line = tube.Line;   // (world)
            var best = float.MaxValue;
            Vector3 point = near, along = fallback;
            for (var i = 0; i + 1 < line.Count; i++) {
                var a = line[i];
                var b = line[i + 1];
                var ab = b - a;
                var t = Mathf.Clamp01(Vector3.Dot(near - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f));
                var p = a + ab * t;
                var d = (p - near).sqrMagnitude;
                if (d < best) {
                    best = d;
                    point = p;
                    along = ab.normalized;
                }
            }
            return (point, along);
        }

        /// <summary>V2 (build 115): where the head goes now: the way it faces in its part (turning with a roller), or
        /// null (the longest straight run).</summary>
        public Vector3? HeadNear(List<(Vector3 center, Vector3 axis, float radius, bool hole)> now) {
            if (headLocal == Vector3.zero || now.Count == 0) return null;
            var part = posts[0].part;
            var dir = part != null ? part.transform.TransformDirection(headLocal) : headLocal;
            if (Sandbox.Running && part != null) dir = Sandbox.SimDirection(part, dir);
            return now[0].center + dir.normalized * (now[0].radius + 0.25f);
        }

        private Vector3 lastHead;

        public void Refresh(bool force) {
            if (posts.Count == 0) return;
            var now = PostsNow();
            var head = HeadNear(now);
            var moved = force || now.Count != lastCenters.Length || (head ?? Vector3.zero) != lastHead;
            for (var i = 0; i < now.Count && !moved; i++)
                if ((now[i].center - lastCenters[i]).sqrMagnitude > 1e-9f) moved = true;
            if (!moved) return;
            lastCenters = now.Select(p => p.center).ToArray();
            lastHead = head ?? Vector3.zero;
            if (!Sandbox.Running && posts[0].part != null && (transform.position - posts[0].Center).sqrMagnitude > 1e-9f) {
                transform.position = posts[0].Center;
                Save();
            }
            Shape = ShapeOf(now, kind, slack, fallbackNormal, head, tail);
            if (!Shape.Valid && tail > 0f) Shape = ShapeOf(now, kind, slack, fallbackNormal, head, Mathf.Min(tail, kind.TailRoom(Shape.length > 0f ? Shape.length : 0f)));
            Draw();
            if (!Sandbox.Running) Relink();
        }

        // ------------------------------------------------------------------ undo

        public class TieElement : IElement {
            private readonly ZipTie tie;
            private readonly string token;
            private readonly Vector3 position;

            public TieElement(ZipTie tie) {
                this.tie = tie;
                token = Dynamics.Token(tie.gameObject, "ziptie");
                position = tie.transform.position;
            }

            public void Load() {
                if (tie == null) return;
                tie.transform.position = position;
                Dynamics.SetToken(tie.gameObject, "ziptie", token);
            }
        }
    }

    // The part type "ZIPT-<size>", made at start-up like the bands.
    public class ZipTiePartGenerator : PartGenerator {
        public static PartType CreateType() {
            var obj = new GameObject("Zip Tie");
            obj.SetActive(false);
            Object.DontDestroyOnLoad(obj);
            var type = obj.AddComponent<PartType>();
            type.id = "ZIPT";
            type.group = PartType.PartGroup.Motion;
            var generator = obj.AddComponent<ZipTiePartGenerator>();
            generator.param1 = new Parameter { name = "Size", value = "4" };
            generator.param2 = new Parameter { name = "" };
            return type;
        }

        public override List<string> GetParam1Options() => ZipTieKind.All.Select(k => k.key).ToList();
        public override List<string> GetParam2Options() => new();

        private static Mesh empty;
        private static Mesh Empty => empty != null ? empty : empty = new Mesh { name = "Zip tie (made round what it holds)" };
        public override Mesh GetMesh() => Empty;

        /// <summary>Black nylon.</summary>
        public static Material Material => ElasticPartGenerator.MaterialFor("Zip tie", new Color(0.035f, 0.035f, 0.04f), 0.42f);

        public override GameObject Generate(Vector3 position, Quaternion rotation) {
            var kind = ZipTieKind.Of(param1.value);
            var obj = new GameObject("Zip Tie");
            obj.SetActive(false);
            obj.transform.SetPositionAndRotation(position, Quaternion.identity);
            obj.AddComponent<MeshFilter>().sharedMesh = Empty;
            obj.AddComponent<MeshRenderer>().sharedMaterial = new Material(Material);
            var name = obj.AddComponent<Parts_List.PartName>();
            name.name = "Zip Tie " + kind.length.ToString("0", CultureInfo.InvariantCulture) + "\"";
            name.weightInGrams = kind.grams;
            obj.AddComponent<ZipTie>().kind = kind;
            obj.SetActive(true);
            SetId(obj);
            return obj;
        }
    }
}
