using System.Collections.Generic;
using System.Linq;
using Protobot.Geometry;
using TMPro;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (#50): a license plate's number as a real shape, for File > Export 3D model (the app draws it with TextMesh Pro:
    // flat squares with the letters in a picture, which other programs show as white boxes). The letters' outlines come
    // from Resources/Plate Letters (the plate's four fonts, read by Tools/PlateLetters/bake.py) and sit exactly where the
    // text shows them.
    public static class PlateLetters {
        private static readonly string[] Fonts = { "Bold", "Medium", "Regular", "Classic" };   // (LicensePlate.FontNames)
        private static Dictionary<(string font, char letter), List<List<Vector2>>> shapes;

        // Every letter's rings, in the font's em: the first solid ones, each followed by the holes in it.
        private static List<List<Vector2>> RingsOf(int font, char letter) {
            if (shapes == null) {
                shapes = new Dictionary<(string, char), List<List<Vector2>>>();
                var file = Resources.Load<TextAsset>("Plate Letters");
                var name = "";
                foreach (var line in (file != null ? file.text : "").Split('\n')) {
                    if (line.StartsWith("font ")) name = line.Substring(5).Trim();
                    else if (line.Length > 2)
                        shapes[(name, line[0])] = line.Substring(2).Trim().Split('|').Select(ring => ring.Split(' ').Select(p => {
                            var comma = p.IndexOf(',');
                            return new Vector2(int.Parse(p.Substring(0, comma)), int.Parse(p.Substring(comma + 1))) / 1000f;
                        }).ToList()).ToList();
                }
            }
            return shapes.TryGetValue((Fonts[Mathf.Clamp(font, 0, Fonts.Length - 1)], letter), out var rings) ? rings : null;
        }

        private static float Area(List<Vector2> ring) {
            var sum = 0f;
            for (var i = 0; i < ring.Count; i++) {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Count];
                sum += a.x * b.y - b.x * a.y;
            }
            return sum / 2f;
        }

        private static bool Inside(Vector2 p, List<Vector2> ring) {
            var inside = false;
            for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
                if (ring[i].y > p.y != ring[j].y > p.y && p.x < (ring[j].x - ring[i].x) * (p.y - ring[i].y) / (ring[j].y - ring[i].y) + ring[i].x) inside = !inside;
            return inside;
        }

        /// <summary>The text's letters as a mesh in its own space (the reader looks along +z): their faces at
        /// <paramref name="front"/>; with <paramref name="back"/> past it, solid letters that deep. Null with none.</summary>
        public static Mesh Build(TMP_Text text, int font, float front, float back) {
            text.ForceMeshUpdate();
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Triangle(Vector3 a, Vector3 b, Vector3 c, bool turn) {
                if (turn) (b, c) = (c, b);
                foreach (var p in new[] { a, b, c }) {
                    triangles.Add(vertices.Count);
                    vertices.Add(p);
                }
            }
            var solid = back > front + 1e-5f;
            for (var i = 0; i < text.textInfo.characterCount; i++) {
                var info = text.textInfo.characterInfo[i];
                if (!info.isVisible || info.fontAsset == null) continue;
                var rings = RingsOf(font, info.character);
                if (rings == null) continue;
                var em = info.fontAsset.faceInfo.pointSize * info.scale;
                var at = new Vector2(info.origin, info.baseLine);
                foreach (var outer in rings.Where(r => Area(r) < 0f)) {
                    // (a hole goes with the smallest solid ring round it)
                    var holes = rings.Where(r => Area(r) > 0f && Inside(r[0], outer)
                        && !rings.Any(o => o != outer && Area(o) < 0f && Mathf.Abs(Area(o)) < Mathf.Abs(Area(outer)) && Inside(r[0], o))).ToList();
                    var points = new List<Vector2>(outer);
                    var starts = new List<int>();
                    foreach (var hole in holes) {
                        starts.Add(points.Count);
                        points.AddRange(hole);
                    }
                    var flat = Earcut.Triangulate(points.SelectMany(p => new[] { (double)p.x, p.y }).ToList(), starts);
                    Vector3 At(Vector2 p, float z) => new(at.x + p.x * em, at.y + p.y * em, z);
                    // (Earcut's triangles all run the same way; asked one by one, a sliver could come out turned over)
                    var way = 0f;
                    for (var t = 0; t + 2 < flat.Count; t += 3) {
                        Vector2 a = points[flat[t]], ab = points[flat[t + 1]] - a, ac = points[flat[t + 2]] - a;
                        way += ab.x * ac.y - ab.y * ac.x;
                    }
                    for (var t = 0; t + 2 < flat.Count; t += 3) {
                        Triangle(At(points[flat[t]], front), At(points[flat[t + 1]], front), At(points[flat[t + 2]], front), way > 0f);
                        if (solid) Triangle(At(points[flat[t]], back), At(points[flat[t + 1]], back), At(points[flat[t + 2]], back), way < 0f);
                    }
                    if (!solid) continue;
                    foreach (var ring in holes.Prepend(outer))
                        for (var k = 0; k < ring.Count; k++) {
                            Vector2 a = ring[k], b = ring[(k + 1) % ring.Count];
                            // solid rings run clockwise and holes the other way: the metal is on the right, out is to the left
                            Triangle(At(a, front), At(b, front), At(b, back), true);
                            Triangle(At(a, front), At(b, back), At(a, back), true);
                        }
                }
            }
            if (triangles.Count == 0) return null;
            var mesh = new Mesh { name = "Plate number" };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }
    }
}
