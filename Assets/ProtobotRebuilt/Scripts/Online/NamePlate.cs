using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Protobot.Online {
    /// <summary>
    /// V2 (cosmetics, build 146): a name plate: a panel in the item's finish with an edge in its color and the text (a
    /// license plate's team number, or the player's name) on it. Made in inches, facing -z (seen by a camera looking along
    /// its +z), centred on its origin. CosmeticRig puts one over each face of a license plate, or floats one over the
    /// robot; the Locker renders one for the item's picture.
    /// </summary>
    public class NamePlate : MonoBehaviour {
        private readonly List<Mesh> made = new();
        private TextMeshPro label;
        private bool rainbow;

        /// <summary><paramref name="depth"/>: how far the slab goes back behind its face (0: the thin default).</summary>
        public static GameObject Make(Cosmetics.Item item, string text, float width, float height, float depth = 0f) {
            var root = new GameObject("Name plate " + item.id);
            var plate = root.AddComponent<NamePlate>();
            var edgeColor = item.edge.a > 0f ? item.edge : item.text;
            var edgeMaterial = Cosmetics.FinishFor("plate-edge|" + ColorUtility.ToHtmlStringRGB(edgeColor) + (item.glowEdge ? "g" : ""), item.glowEdge ? 5 : 0,
                item.glowEdge ? edgeColor * 0.6f : edgeColor, edgeColor * 1.4f, 0.5f);
            var faceMaterial = Cosmetics.FinishFor("plate|" + item.id, item.pattern, item.color, item.color2, Mathf.Max(0.3f, height * 0.35f));
            // V2 (build 154): no depth offset (it's for overlays drawn over a part's own faces): at an angle it pulled the
            // face in front of the text standing on it
            foreach (var m in new[] { faceMaterial, edgeMaterial })
                if (m != null && m.HasProperty("_OffsetFactor")) {
                    m.SetFloat("_OffsetFactor", 0f);
                    m.SetFloat("_OffsetUnits", 0f);
                }

            // V2 (build 153): each style is its own 3D plate (the owner wanted styles that change the model): a slab in
            // the style's outline, a raised rim round its face, bolts on some, the text standing on the face.
            var shape = ShapeOf(item.id, width, height);
            var mesh = Build(shape, height, depth > 0f ? depth : Depth);
            mesh.name = "Name plate " + item.id;
            plate.made.Add(mesh);
            var go = new GameObject("Plate");
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { faceMaterial, edgeMaterial };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Cosmetics.FitFinish(renderer, mesh, Vector3.one);

            var label = new GameObject("Text");
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(shape.textCenter.x, shape.textCenter.y, -Lift - 0.004f);
            var tmp = label.AddComponent<TextMeshPro>();
            tmp.rectTransform.sizeDelta = shape.textSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.1f;
            tmp.fontSizeMax = 400f;
            tmp.text = Clean(text);
            tmp.color = item.text;
            // V2 (build 154): the app's font and its shared material (an outline made a material copy that kept a stale
            // dynamic atlas: the text turned to stray glyphs once other text added characters)
            if (Protobot.Interface.Theme.Bold != null) tmp.font = Protobot.Interface.Theme.Bold;
            plate.label = tmp;
            plate.rainbow = item.rainbowText;
            return root;
        }

        private static string Clean(string text) {
            text = (text ?? "").Replace("<", "").Replace(">", "").Trim();
            return text.Length > 18 ? text.Substring(0, 18) : text;
        }

        // ------------------------------------------------------------------ the 3D plate

        private const float Depth = 0.03f;   // the slab, behind its face (z > 0: toward what it's on)
        private const float Lift = 0.012f;   // the text's height over the face

        private class Shape {
            public List<Vector2> outline;      // the slab, counterclockwise
            public List<Vector2> rim;          // the rim's outer line (null: no rim)
            public float rimWidth, rimHeight;
            public List<Vector2> bolts = new();
            public float boltRadius;
            public Vector2 textCenter, textSize;
        }

        private static List<Vector2> Rounded(float w, float h, float r, int steps = 6, float cy = 0f) {
            r = Mathf.Min(r, Mathf.Min(w, h) / 2f - 0.001f);
            var list = new List<Vector2>();
            var corners = new[] { new Vector2(w / 2f - r, -h / 2f + r), new Vector2(w / 2f - r, h / 2f - r), new Vector2(-w / 2f + r, h / 2f - r), new Vector2(-w / 2f + r, -h / 2f + r) };
            for (var c = 0; c < 4; c++)
                for (var i = 0; i <= steps; i++) {
                    var a = (c * 90f - 90f + 90f * i / steps) * Mathf.Deg2Rad;
                    list.Add(corners[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r + new Vector2(0f, cy));
                }
            return list;
        }

        private static List<Vector2> Chamfered(float w, float h, float c) {
            float x = w / 2f, y = h / 2f;
            return new List<Vector2> { new(-x + c, -y), new(x - c, -y), new(x, -y + c), new(x, y - c), new(x - c, y), new(-x + c, y), new(-x, y - c), new(-x, -y + c) };
        }

        private static List<Vector2> Scalloped(float w, float h, float r) {
            // corners bitten out in quarter circles (an old brass plate)
            float x = w / 2f, y = h / 2f;
            var list = new List<Vector2>();
            var centers = new[] { new Vector2(x, -y), new Vector2(x, y), new Vector2(-x, y), new Vector2(-x, -y) };
            var start = new[] { 180f, 270f, 0f, 90f };
            for (var c = 0; c < 4; c++)
                for (var i = 0; i <= 6; i++) {
                    var a = (start[c] - 90f * i / 6f) * Mathf.Deg2Rad;
                    list.Add(centers[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            return list;
        }

        private static Shape ShapeOf(string id, float w, float h) {
            var s = new Shape { rimWidth = Mathf.Clamp(Mathf.Min(w, h) * 0.07f, 0.05f, 0.22f), rimHeight = 0.035f };
            s.textCenter = Vector2.zero;
            s.textSize = new Vector2(w - s.rimWidth * 4f, h - s.rimWidth * 3f);
            void Bolts(float inset) {
                s.boltRadius = Mathf.Clamp(h * 0.05f, 0.04f, 0.14f);
                foreach (var sx in new[] { -1f, 1f }) foreach (var sy in new[] { -1f, 1f })
                    s.bolts.Add(new Vector2(sx * (w / 2f - inset), sy * (h / 2f - inset)));
                s.textSize.x -= inset * 2.4f;
            }
            switch (id) {
                case "plate.carbon":   // chamfered corners, a thin rim
                    s.outline = Chamfered(w, h, h * 0.18f);
                    s.rimWidth *= 0.7f;
                    break;
                case "plate.neon":   // a sign: rounded, a thick glowing tube for a rim
                    s.outline = Rounded(w, h, h * 0.3f);
                    s.rimWidth *= 1.4f;
                    s.rimHeight = 0.06f;
                    break;
                case "plate.flames": {   // flames licking up off the top
                    var body = h * 0.72f;
                    var y0 = -h / 2f + body;
                    var bottom = Rounded(w, body, h * 0.1f, 4, -h / 2f + body / 2f);
                    var list = new List<Vector2>();
                    foreach (var v in bottom) if (v.y < y0 - h * 0.1f + 0.0001f) list.Add(v);   // the lower corners
                    // the right side up to the top, then tongues of flame right to left
                    list.Add(new Vector2(w / 2f, y0));
                    var tongues = Mathf.Max(3, Mathf.RoundToInt(w / h * 3f));
                    for (var i = 0; i < tongues; i++) {
                        var xr = w / 2f - w * i / tongues;
                        var xl = w / 2f - w * (i + 1) / tongues;
                        var top = h / 2f - (i % 2 == 0 ? 0f : h * 0.08f);
                        var lean = (xr - xl) * 0.25f;
                        list.Add(new Vector2(Mathf.Lerp(xr, xl, 0.15f), y0 + (top - y0) * 0.45f));
                        list.Add(new Vector2(Mathf.Lerp(xr, xl, 0.5f) - lean, top));
                        list.Add(new Vector2(Mathf.Lerp(xr, xl, 0.55f), y0 + (top - y0) * 0.35f));
                        list.Add(new Vector2(Mathf.Lerp(xr, xl, 0.85f) - lean * 0.5f, y0 + (top - y0) * 0.7f));
                        list.Add(new Vector2(xl, y0 + (i == tongues - 1 ? 0f : (top - y0) * 0.1f)));
                    }
                    s.outline = Dedupe(list);
                    s.rim = Rounded(w, body, h * 0.1f, 4, -h / 2f + body / 2f);
                    s.textCenter = new Vector2(0f, -h / 2f + body / 2f);
                    s.textSize = new Vector2(w - s.rimWidth * 4f, body - s.rimWidth * 3f);
                    break;
                }
                case "plate.gold":   // brass: bitten corners and four bolts
                    s.outline = Scalloped(w, h, h * 0.16f);
                    s.rim = Rounded(w - h * 0.32f, h - h * 0.32f, h * 0.06f);
                    s.textSize = new Vector2(w - h * 0.32f - s.rimWidth * 3f, h - h * 0.32f - s.rimWidth * 2f);
                    s.boltRadius = Mathf.Clamp(h * 0.05f, 0.04f, 0.14f);
                    foreach (var sx in new[] { -1f, 1f }) foreach (var sy in new[] { -1f, 1f })
                        s.bolts.Add(new Vector2(sx * (w / 2f - h * 0.3f), sy * (h / 2f - h * 0.08f)));
                    break;
                case "plate.holo":   // thin, very rounded, no rim: all face
                    s.outline = Rounded(w, h, h * 0.22f);
                    s.rimWidth = 0f;
                    break;
                case "plate.rainbow":   // a stadium (round ends)
                    s.outline = Rounded(w, h, h * 0.5f, 10);
                    s.textSize.x -= h * 0.5f;
                    break;
                case "plate.galaxy": {   // a shield pointed at both ends
                    float x = w / 2f, y = h / 2f, p = h * 0.35f;
                    s.outline = new List<Vector2> { new(-x + p, -y), new(x - p, -y), new(x, 0f), new(x - p, y), new(-x + p, y), new(-x, 0f) };
                    s.textSize.x -= p * 1.6f;
                    break;
                }
                default:   // classic, red, blue: a rounded license plate with four bolts
                    s.outline = Rounded(w, h, h * 0.12f);
                    Bolts(h * 0.16f);
                    break;
            }
            if (s.rim == null && s.rimWidth > 0f) s.rim = s.outline;
            s.textSize = Vector2.Max(s.textSize, new Vector2(0.2f, 0.1f));
            return s;
        }

        private static List<Vector2> Dedupe(List<Vector2> list) {
            var result = new List<Vector2>();
            foreach (var v in list) if (result.Count == 0 || (result[result.Count - 1] - v).sqrMagnitude > 1e-8f) result.Add(v);
            if (result.Count > 1 && (result[0] - result[result.Count - 1]).sqrMagnitude < 1e-8f) result.RemoveAt(result.Count - 1);
            return result;
        }

        // A loop moved inward by d (each corner along its corners' mitred normal, the miter kept short).
        private static List<Vector2> Inset(List<Vector2> loop, float d) {
            var n = loop.Count;
            var result = new List<Vector2>(n);
            for (var i = 0; i < n; i++) {
                var prev = loop[(i + n - 1) % n];
                var here = loop[i];
                var next = loop[(i + 1) % n];
                var e0 = (here - prev).normalized;
                var e1 = (next - here).normalized;
                var n0 = new Vector2(-e0.y, e0.x);   // inward for a counterclockwise loop
                var n1 = new Vector2(-e1.y, e1.x);
                var m = (n0 + n1);
                var len = m.magnitude;
                if (len < 1e-4f) { result.Add(here + n0 * d); continue; }
                m /= len;
                var k = d / Mathf.Max(0.35f, Vector2.Dot(m, n0));
                result.Add(here + m * k);
            }
            return result;
        }

        private static float Area(List<Vector2> loop) {
            var a = 0f;
            for (var i = 0; i < loop.Count; i++) {
                var p = loop[i];
                var q = loop[(i + 1) % loop.Count];
                a += p.x * q.y - q.x * p.y;
            }
            return a / 2f;
        }

        private class Builder {
            public readonly List<Vector3> v = new();
            public readonly List<Vector3> n = new();
            public readonly List<int>[] t = { new(), new() };

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, int sub) {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f) (b, c) = (c, b);
                var i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(normal); n.Add(normal); n.Add(normal);
                t[sub].Add(i); t[sub].Add(i + 1); t[sub].Add(i + 2);
            }

            // A flat cap at z (normal along -z when front, +z when back), the area inside outer and outside hole.
            public void Cap(List<Vector2> outer, List<Vector2> hole, float z, bool front, int sub) {
                var xy = new List<double>();
                foreach (var p in outer) { xy.Add(p.x); xy.Add(p.y); }
                var holes = new List<int>();
                var all = new List<Vector2>(outer);
                if (hole != null) {
                    holes.Add(outer.Count);
                    foreach (var p in hole) { xy.Add(p.x); xy.Add(p.y); }
                    all.AddRange(hole);
                }
                var tris = Protobot.Geometry.Earcut.Triangulate(xy, holes);
                var normal = front ? Vector3.back : Vector3.forward;
                for (var i = 0; i + 2 < tris.Count; i += 3) {
                    Vector3 P(int k) => new(all[tris[i + k]].x, all[tris[i + k]].y, z);
                    Tri(P(0), P(1), P(2), normal, sub);
                }
            }

            // The walls along a loop from z0 to z1, facing out (or in, for a hole's walls).
            public void Walls(List<Vector2> loop, float z0, float z1, bool outward, int sub) {
                for (var i = 0; i < loop.Count; i++) {
                    var p = loop[i];
                    var q = loop[(i + 1) % loop.Count];
                    var e = (q - p).normalized;
                    var normal = new Vector3(e.y, -e.x, 0f) * (outward ? 1f : -1f);   // outward for a counterclockwise loop
                    Vector3 a = new(p.x, p.y, z0), b = new(q.x, q.y, z0), c = new(q.x, q.y, z1), d = new(p.x, p.y, z1);
                    Tri(a, b, c, normal, sub);
                    Tri(a, c, d, normal, sub);
                }
            }

            public Mesh Mesh() {
                var mesh = new Mesh();
                mesh.SetVertices(v);
                mesh.SetNormals(n);
                var uv = new List<Vector2>();
                foreach (var p in v) uv.Add(new Vector2(p.x, p.y));
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = 2;
                mesh.SetTriangles(t[0], 0);
                mesh.SetTriangles(t[1], 1);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static Mesh Build(Shape s, float height, float depth) {
            var b = new Builder();
            var outline = s.outline;
            if (Area(outline) < 0f) outline.Reverse();
            // the slab: its face in the finish, its sides and back in the edge color
            if (s.rim != null && s.rimWidth > 0f) {
                var rim = new List<Vector2>(s.rim);
                if (Area(rim) < 0f) rim.Reverse();
                var inner = Inset(rim, s.rimWidth);
                if (ReferenceEquals(s.rim, s.outline)) {
                    // the rim is the slab's own edge: the face is inside it, the rim stands round it
                    b.Cap(inner, null, 0f, true, 0);
                    b.Cap(rim, inner, -s.rimHeight, true, 1);
                    b.Walls(rim, -s.rimHeight, depth, true, 1);
                    b.Walls(inner, -s.rimHeight, 0f, false, 1);
                }
                else {
                    // a rim inside a bigger slab (flames, brass): face round and inside it
                    b.Cap(outline, rim, 0f, true, 0);
                    b.Cap(inner, null, 0f, true, 0);
                    b.Cap(rim, inner, -s.rimHeight, true, 1);
                    b.Walls(rim, -s.rimHeight, 0f, true, 1);
                    b.Walls(inner, -s.rimHeight, 0f, false, 1);
                    b.Walls(outline, 0f, depth, true, 1);
                }
            }
            else {
                b.Cap(outline, null, 0f, true, 0);
                b.Walls(outline, 0f, depth, true, 1);
            }
            b.Cap(outline, null, depth, false, 1);
            // bolts: low round heads standing on the face
            foreach (var at in s.bolts) {
                var head = new List<Vector2>();
                for (var i = 0; i < 12; i++) {
                    var a = i * Mathf.PI * 2f / 12f;
                    head.Add(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s.boltRadius);
                }
                var top = -Mathf.Max(0.03f, s.boltRadius * 0.5f);
                b.Cap(head, null, top, true, 1);
                b.Walls(head, top, 0f, true, 1);
            }
            return b.Mesh();
        }

        private void Update() {
            if (rainbow && label != null) label.color = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.2f, 1f), 0.75f, 1f);
        }

        private void OnDestroy() {
            foreach (var m in made) if (m != null) Destroy(m);
        }
    }
}
