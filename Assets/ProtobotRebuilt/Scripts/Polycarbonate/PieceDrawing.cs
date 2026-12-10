using System;
using System.Collections.Generic;
using System.Linq;
using Protobot.Custom;
using UnityEngine;

namespace Protobot.Polycarb {
    /// <summary>V2 (#24, a team's ask: teams color their polycarbonate with markers): a drawing on a plastic piece. The
    /// strokes are kept in its sketch (`SketchData.strokes`, sketch inches) so it can be drawn on again; making the piece
    /// bakes them into a picture (`CustomPartData.drawing`, PNG, over `drawRect` in the piece's own x/z) that every copy
    /// shows on its faces through a child "Drawing" renderer (Shaders/Drawing.shader, Resources/Polycarbonate/Drawing.mat).
    /// Strokes are painted in order: marker and line (round ends), eraser, and fill (the area of one color round the
    /// click, inside the piece), clipped to the piece's outline.</summary>
    public static class PieceDrawing {
        public const int Marker = 0, Eraser = 1, Line = 2, Fill = 3;
        public const int MaxPixels = 1024;
        public const float BestPerInch = 48f;

        /// <summary>The pixel grid for a piece: its outline's box (sketch inches) and pixels per inch.</summary>
        public struct Grid {
            public Rect rect;
            public float perInch;
            public int width, height;
            public bool[] inside;

            public Vector2 ToPixel(Vector2 inches) => (inches - rect.min) * perInch;
        }

        public static Grid GridFor(List<List<Vector2>> loops) {
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var p in loops.SelectMany(l => l)) {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            if (min.x > max.x) min = max = Vector2.zero;
            var size = Vector2.Max(max - min, Vector2.one * 0.1f);
            var perInch = Mathf.Min(BestPerInch, MaxPixels / Mathf.Max(size.x, size.y));
            var grid = new Grid {
                rect = new Rect(min, size), perInch = perInch,
                width = Mathf.Clamp(Mathf.CeilToInt(size.x * perInch), 4, MaxPixels), height = Mathf.Clamp(Mathf.CeilToInt(size.y * perInch), 4, MaxPixels),
            };
            grid.inside = Mask(grid, loops);
            return grid;
        }

        // Which pixels are in the piece (even-odd across every loop: holes cut out), a row at a time.
        private static bool[] Mask(Grid g, List<List<Vector2>> loops) {
            var inside = new bool[g.width * g.height];
            var xs = new List<float>();
            for (var y = 0; y < g.height; y++) {
                var sy = g.rect.yMin + (y + 0.5f) / g.perInch;
                xs.Clear();
                foreach (var loop in loops)
                    for (var i = 0; i < loop.Count; i++) {
                        var a = loop[i];
                        var b = loop[(i + 1) % loop.Count];
                        if ((a.y > sy) == (b.y > sy)) continue;
                        xs.Add(a.x + (sy - a.y) / (b.y - a.y) * (b.x - a.x));
                    }
                xs.Sort();
                for (var k = 0; k + 1 < xs.Count; k += 2) {
                    var x0 = Mathf.Max(0, Mathf.CeilToInt((xs[k] - g.rect.xMin) * g.perInch - 0.5f));
                    var x1 = Mathf.Min(g.width - 1, Mathf.FloorToInt((xs[k + 1] - g.rect.xMin) * g.perInch - 0.5f));
                    for (var x = x0; x <= x1; x++) inside[y * g.width + x] = true;
                }
            }
            return inside;
        }

        /// <summary>Paints every stroke into the grid's pixels (transparent where nothing's drawn and outside the piece).</summary>
        public static Color[] Paint(Grid g, IEnumerable<DrawStroke> strokes) {
            var pixels = new Color[g.width * g.height];
            foreach (var s in strokes) PaintStroke(g, pixels, s);
            for (var i = 0; i < pixels.Length; i++)
                if (!g.inside[i]) pixels[i] = Color.clear;
            return pixels;
        }

        public static void PaintStroke(Grid g, Color[] pixels, DrawStroke s) {
            if (s == null || s.points == null || s.points.Count == 0) return;
            if (s.kind == Fill) {
                FloodFill(g, pixels, g.ToPixel(s.points[0]), s.color);
                return;
            }
            var radius = Mathf.Max(0.6f, s.width * g.perInch / 2f);
            if (s.points.Count == 1) Stamp(g, pixels, g.ToPixel(s.points[0]), radius, s);
            for (var i = 1; i < s.points.Count; i++) Segment(g, pixels, g.ToPixel(s.points[i - 1]), g.ToPixel(s.points[i]), radius, s);
        }

        /// <summary>One piece of a stroke (for drawing as the mouse moves): from a to b, pixels.</summary>
        public static void Segment(Grid g, Color[] pixels, Vector2 a, Vector2 b, float radius, DrawStroke s) {
            // Each pixel takes the strongest coverage of the segment's capsule (no darker overlaps along the stroke).
            var min = Vector2Int.FloorToInt(Vector2.Min(a, b) - Vector2.one * (radius + 1f));
            var max = Vector2Int.CeilToInt(Vector2.Max(a, b) + Vector2.one * (radius + 1f));
            min = Vector2Int.Max(min, Vector2Int.zero);
            max = Vector2Int.Min(max, new Vector2Int(g.width - 1, g.height - 1));
            var ab = b - a;
            var len2 = Mathf.Max(ab.sqrMagnitude, 1e-6f);
            for (var y = min.y; y <= max.y; y++)
                for (var x = min.x; x <= max.x; x++) {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    var d = Vector2.Distance(p, a + ab * t);
                    var cover = Mathf.Clamp01(radius + 0.5f - d);
                    if (cover <= 0f) continue;
                    Put(pixels, y * g.width + x, cover, s);
                }
        }

        private static void Stamp(Grid g, Color[] pixels, Vector2 c, float radius, DrawStroke s) => Segment(g, pixels, c, c, radius, s);

        private static void Put(Color[] pixels, int i, float cover, DrawStroke s) {
            var dst = pixels[i];
            if (s.kind == Eraser) {
                dst.a *= 1f - cover;
                pixels[i] = dst;
                return;
            }
            // Over what's there: the stroke's color by its coverage (an edge pixel blends, the middle replaces).
            var a = cover + dst.a * (1f - cover);
            if (a <= 0f) return;
            var rgb = (new Vector3(s.color.r, s.color.g, s.color.b) * cover + new Vector3(dst.r, dst.g, dst.b) * dst.a * (1f - cover)) / a;
            pixels[i] = new Color(rgb.x, rgb.y, rgb.z, a);
        }

        // The area round the click that's the same color (or as empty), inside the piece, takes the color.
        private static void FloodFill(Grid g, Color[] pixels, Vector2 at, Color color) {
            var sx = Mathf.FloorToInt(at.x);
            var sy = Mathf.FloorToInt(at.y);
            if (sx < 0 || sy < 0 || sx >= g.width || sy >= g.height || !g.inside[sy * g.width + sx]) return;
            var target = pixels[sy * g.width + sx];
            var done = new bool[pixels.Length];
            var stack = new Stack<int>();
            stack.Push(sy * g.width + sx);
            var fill = new Color(color.r, color.g, color.b, 1f);
            var edges = new List<int>();
            while (stack.Count > 0) {
                var i = stack.Pop();
                if (done[i]) continue;
                done[i] = true;
                if (!g.inside[i]) continue;
                if (!Like(pixels[i], target)) {
                    edges.Add(i);
                    continue;
                }
                pixels[i] = fill;
                var x = i % g.width;
                var y = i / g.width;
                if (x > 0) stack.Push(i - 1);
                if (x < g.width - 1) stack.Push(i + 1);
                if (y > 0) stack.Push(i - g.width);
                if (y < g.height - 1) stack.Push(i + g.width);
            }
            // The soft edge of the lines round it: the fill shows under it (no light halo between fill and line).
            foreach (var i in edges) {
                var p = pixels[i];
                if (p.a >= 0.999f) continue;
                // a half-rubbed-out pixel of the same color as the area: it's the area's (else a fringe stays)
                if (target.a > 0.15f && Mathf.Abs(p.r - target.r) + Mathf.Abs(p.g - target.g) + Mathf.Abs(p.b - target.b) < 0.25f) p = new Color(fill.r, fill.g, fill.b, p.a);
                var a = p.a + (1f - p.a);
                pixels[i] = new Color(p.r * p.a + fill.r * (1f - p.a), p.g * p.a + fill.g * (1f - p.a), p.b * p.a + fill.b * (1f - p.a), a);
            }
        }

        private static bool Like(Color a, Color b) {
            if (a.a < 0.15f && b.a < 0.15f) return true;   // both empty
            return Mathf.Abs(a.a - b.a) < 0.3f && Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.25f;
        }

        // ------------------------------------------------------------------ the piece

        /// <summary>Making the piece: its strokes as a picture over its own x/z (the mesh is centred on `center`).</summary>
        public static void Bake(CustomPartData part, SketchData sketch, List<List<Vector2>> loops, Vector2 center) {
            part.drawing = null;
            part.drawRect = Vector4.zero;
            if (sketch?.strokes == null || sketch.strokes.Count == 0 || loops == null || loops.Count == 0) return;
            var grid = GridFor(loops);
            var pixels = Paint(grid, sketch.strokes);
            if (!pixels.Any(p => p.a > 0.01f)) return;
            var texture = new Texture2D(grid.width, grid.height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            part.drawing = Convert.ToBase64String(texture.EncodeToPNG());
            UnityEngine.Object.Destroy(texture);
            part.drawRect = new Vector4(grid.rect.xMin - center.x, grid.rect.yMin - center.y, grid.rect.width, grid.rect.height);
        }

        private static Material template;
        private static readonly Dictionary<string, Material> materials = new();

        private static Material MaterialOf(CustomPartData part) {
            var key = part.key + ":" + part.drawing.Length + ":" + part.drawing.GetHashCode();
            if (materials.TryGetValue(key, out var made) && made != null) return made;
            if (template == null) template = Resources.Load<Material>("Polycarbonate/Drawing");
            if (template == null) return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Drawing " + part.key };
            texture.LoadImage(Convert.FromBase64String(part.drawing));
            texture.wrapMode = TextureWrapMode.Clamp;
            var material = new Material(template) { name = "Drawing " + part.key };
            material.SetTexture("_MainTex", texture);
            material.SetVector("_Rect", part.drawRect);
            // A see-through plastic shows the drawing from both sides, as a marker on clear polycarbonate does.
            var plastic = PlasticMaterials.Find(part.finish ?? PlasticMaterials.Default);
            material.SetFloat("_BothSides", plastic.Opaque ? 0f : 1f);
            materials[key] = material;
            return material;
        }

        /// <summary>Puts the piece's drawing on a copy of it in the scene (or takes it off when there's none).</summary>
        public static void Apply(GameObject obj, CustomPartData part) {
            if (obj == null || part == null) return;
            var existing = obj.transform.Find("Drawing");
            if (part.kind != CustomParts.Polycarbonate || string.IsNullOrEmpty(part.drawing)) {
                if (existing != null) {
                    existing.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(existing.gameObject);
                }
                return;
            }
            var material = MaterialOf(part);
            if (material == null) return;
            var child = existing != null ? existing.gameObject : new GameObject("Drawing");
            if (existing == null) {
                child.transform.SetParent(obj.transform, false);
                child.AddComponent<MeshFilter>();
                child.AddComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                child.AddComponent<DrawingFollow>();
            }
            child.layer = obj.layer;
            child.GetComponent<MeshFilter>().sharedMesh = obj.GetComponent<MeshFilter>().sharedMesh;
            child.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>Whether a renderer is a piece's drawing (exports, pictures and outlines skip it).</summary>
        public static bool IsDrawing(Component c) => c != null && c.name == "Drawing" && c.GetComponent<DrawingFollow>() != null;
    }

    /// <summary>Keeps a piece's drawing with it: its layer (hidden while dragged or deleted), on only while the piece is
    /// drawn, the same mesh (a saw cut or an edit swaps it).</summary>
    public class DrawingFollow : MonoBehaviour {
        private MeshRenderer own, piece;
        private MeshFilter ownFilter, pieceFilter;
        // V2 (build 174, #26): a bent piece's drawing is drawn on its faces only (its cut edges left out by their flat
        // x, z: an edge's corners share them), since a face's normal no longer says which face it is.
        private Mesh source, faces;
        private MaterialPropertyBlock block;

        private void LateUpdate() {
            var parent = transform.parent;
            if (parent == null) return;
            if (piece == null) {
                piece = parent.GetComponent<MeshRenderer>();
                pieceFilter = parent.GetComponent<MeshFilter>();
                own = GetComponent<MeshRenderer>();
                ownFilter = GetComponent<MeshFilter>();
                if (piece == null) return;
            }
            if (gameObject.layer != parent.gameObject.layer) gameObject.layer = parent.gameObject.layer;
            var on = piece.enabled && !piece.forceRenderingOff;
            if (own.enabled != on) own.enabled = on;
            if (pieceFilter == null) return;
            var mesh = pieceFilter.sharedMesh;
            if (mesh != source) {
                source = mesh;
                if (faces != null) Destroy(faces);
                faces = null;
                var bent = Tools.PartBend.HasStraight(parent.gameObject) && Tools.PartBend.Straight(parent.gameObject) != mesh;
                if (bent && mesh != null) faces = FacesOf(mesh, own.sharedMaterial != null && own.sharedMaterial.GetFloat("_BothSides") > 0.5f);
                block ??= new MaterialPropertyBlock();
                own.GetPropertyBlock(block);
                block.SetFloat("_Filtered", faces != null ? 1f : 0f);
                own.SetPropertyBlock(block);
            }
            var wanted = faces != null ? faces : source;
            if (ownFilter.sharedMesh != wanted) ownFilter.sharedMesh = wanted;
        }

        private void OnDestroy() {
            if (faces != null) Destroy(faces);
        }

        // The top face's triangles (and the bottom's on see-through plastic), told apart by their flat x, z's winding.
        private static Mesh FacesOf(Mesh mesh, bool bothSides) {
            var uv = mesh.uv;
            var vertices = mesh.vertices;
            if (uv.Length != vertices.Length) return null;
            var kept = new List<int>();
            for (var m = 0; m < mesh.subMeshCount; m++) {
                var tris = mesh.GetTriangles(m);
                for (var t = 0; t + 2 < tris.Length; t += 3) {
                    Vector2 a = uv[tris[t]], b = uv[tris[t + 1]], c = uv[tris[t + 2]];
                    var cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    // A face pointing up (y) has a negative cross of its x, z; the bottom positive; edges none.
                    if (cross < -1e-7f || (bothSides && cross > 1e-7f)) {
                        kept.Add(tris[t]); kept.Add(tris[t + 1]); kept.Add(tris[t + 2]);
                    }
                }
            }
            var faces = new Mesh { name = "Drawing faces", indexFormat = mesh.indexFormat };
            faces.SetVertices(vertices);
            faces.SetNormals(mesh.normals);
            faces.SetUVs(0, uv);
            faces.SetTriangles(kept, 0);
            faces.bounds = mesh.bounds;
            return faces;
        }
    }
}
