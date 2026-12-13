using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Tools {
    // V2: bending a straight part (a high strength shaft, a standoff, a plate), as teams bend HS axles, standoffs and plates. A bend is
    // where it starts along the part (inches from the part's low end along its length), how far it turns, which way
    // (degrees round the part's length from its "up"), and its radius: the part is cut into thin slices across the
    // bend and every point is wrapped round the bend's radius (the inside squeezed, the outside stretched), so it
    // curves like real metal instead of creasing at a sharp corner. What's past the bend turns with it, straight.
    // Saved as "bend:start,angle,toward,radius;" and replayed by PartDrilling.ApplySaved (all bends at once, in the
    // straight part's frame). A standoff keeps a threaded hole in each straight end.
    public static class PartBend {
        public const string Prefix = "bend:";
        public const string LinkId = "VXHARDWARE-Rubber Link";

        public static bool IsLink(GameObject part) => part != null && part.TryGetComponent(out SavedObject saved) && saved.id == LinkId;

        /// <summary>The rubber link's rubber: where it starts from the low end (the far stud's tip) and how long it
        /// is (inches). Its studs are the thin ends.</summary>
        public static (float start, float length) LinkRubber(GameObject part) {
            var mesh = Straight(part);
            if (rubbers.TryGetValue(mesh, out var known)) return known;
            float low = float.MaxValue, high = float.MinValue;
            foreach (var v in mesh.vertices)
                if (new Vector2(v.x, v.y).magnitude > 0.12f) {
                    low = Mathf.Min(low, v.z);
                    high = Mathf.Max(high, v.z);
                }
            var result = low < high ? (low - mesh.bounds.min.z, high - low) : (mesh.bounds.size.z * 0.3f, mesh.bounds.size.z * 0.4f);
            return rubbers[mesh] = result;
        }

        private static readonly Dictionary<Mesh, (float, float)> rubbers = new();

        /// <summary>A bend of the rubber link: in its rubber, the rubber's whole length curving round.</summary>
        public static Bend LinkBend(GameObject part, float angle, float toward) {
            var (start, length) = LinkRubber(part);
            var radians = Mathf.Max(1f, Mathf.Abs(angle)) * Mathf.Deg2Rad;
            return new Bend { start = start, angle = angle, toward = toward, radius = length / radians };
        }

        public struct Bend {
            public float start, angle, toward, radius;
        }

        public static bool IsBendable(GameObject part) {
            if (part == null || !part.TryGetComponent(out SavedObject saved) || saved.id == null) return false;
            var id = saved.id;
            if (id.StartsWith("SNDF")) return true;
            if (id == LinkId) return true;   // the rubber link bends in its rubber
            if (id.StartsWith("SHFT") && id.Contains("High Strength")) return true;
            if (IsPlate(part)) return true;   // V2: plates bend across their length, about their thin side
            return id.Contains("HS Shaft");
        }

        /// <summary>V2: a flat plate (the original's plates and base plate), bent across its length into a bracket as
        /// teams do: the bend turns about the plate's thin side, and every hole goes round with the metal.</summary>
        public static bool IsPlate(GameObject part) {
            if (part == null || !part.TryGetComponent(out SavedObject saved) || saved.id == null) return false;
            return saved.id.StartsWith("PLTE") || saved.id.StartsWith("BSPT") || saved.id.StartsWith("POLY-");   // V2 (build 174, #26): plastic pieces too
        }

        /// <summary>V2 (build 174, #26): which way a plate's bend line runs: saved as "baxis:N;" (N = the part's own axis
        /// the bends go along, never its thin one). Without it, a plate bends across its longest side.</summary>
        public const string AxisPrefix = "baxis:";

        private static bool ChosenAxis(GameObject part, out int axis) {
            axis = -1;
            if (!part.TryGetComponent(out SavedObject saved) || string.IsNullOrEmpty(saved.state)) return false;
            foreach (var entry in saved.state.Split(';'))
                if (entry.StartsWith(AxisPrefix) && int.TryParse(entry.Substring(AxisPrefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out axis) && axis >= 0 && axis <= 2)
                    return true;
            return false;
        }

        /// <summary>V2 (build 183, the user: plastic only bent two ways): a plate's bend line can run at any angle in its
        /// face: "bline:deg;" turns the bend frame about the plate's thin side (0 = across its length, 90 = lengthwise).
        /// The bend math runs in that turned frame (<see cref="Frame"/>, <see cref="CenterAt"/>, the mesh) and every
        /// result comes back into the part's own space.</summary>
        public const string LinePrefix = "bline:";

        public static float LineAngle(GameObject part) {
            if (part == null || !IsPlate(part) || !part.TryGetComponent(out SavedObject saved) || string.IsNullOrEmpty(saved.state)) return 0f;
            foreach (var entry in saved.state.Split(';'))
                if (entry.StartsWith(LinePrefix) && float.TryParse(entry.Substring(LinePrefix.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return d;
            return 0f;
        }

        /// <summary>The bend frame's turn in the part's space (with its scale): identity unless a plate's line is turned.</summary>
        public static Quaternion LineTurn(GameObject part) {
            var degrees = LineAngle(part);
            if (Mathf.Abs(degrees) < 1e-4f) return Quaternion.identity;
            var size = Vector3.Scale(Straight(part).bounds.size, Abs(part.transform.localScale));
            var thin = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
            var about = Vector3.zero;
            about[thin] = 1f;
            return Quaternion.AngleAxis(degrees, about);
        }

        /// <summary>V2 (build 183): sets a plate's bend line angle (only before it has bends): 0 across, 90 lengthwise.</summary>
        public static bool SetLineAngle(GameObject part, float degrees) {
            if (!IsPlate(part) || SavedBends(part).Count > 0) return false;
            degrees = Mathf.Repeat(degrees + 90f, 180f) - 90f;   // a line at 100° is the one at -80°
            var saved = part.GetComponent<SavedObject>();
            var kept = (saved.state ?? "").Split(';').Where(e => e.Length > 0 && !e.StartsWith(AxisPrefix) && !e.StartsWith(LinePrefix));
            saved.state = string.Join("", kept.Select(e => e + ";"))
                          + (Mathf.Abs(degrees) < 1e-3f ? "" : LinePrefix + degrees.ToString("0.##", CultureInfo.InvariantCulture) + ";");
            return true;
        }

        /// <summary>The bend's directions in the part's own space (with its scale), the line's turn included.</summary>
        public static (Vector3 along, Vector3 toward, Vector3 about) DirectionsOn(GameObject part, float towardDegrees) {
            var t = LineTurn(part);
            var (a, w, b) = Directions(Frame(part, Straight(part)).axis, towardDegrees);
            return (t * a, t * w, t * b);
        }

        // The straight mesh's bounds in the turned frame (inches), per mesh, scale and turn.
        private static readonly Dictionary<(int, Vector3, Quaternion), Bounds> frameBounds = new();

        private static Bounds FrameBounds(Mesh mesh, Vector3 scale, Quaternion turn) {
            if (turn == Quaternion.identity) {
                var b = mesh.bounds;
                return new Bounds(Vector3.Scale(b.center, scale), Vector3.Scale(b.size, Abs(scale)));
            }
            var key = (mesh.GetInstanceID(), scale, turn);
            if (frameBounds.TryGetValue(key, out var known)) return known;
            var inverse = Quaternion.Inverse(turn);
            var vertices = mesh.vertices;
            var result = new Bounds(inverse * Vector3.Scale(vertices.Length > 0 ? vertices[0] : Vector3.zero, scale), Vector3.zero);
            foreach (var v in vertices) result.Encapsulate(inverse * Vector3.Scale(v, scale));
            if (frameBounds.Count > 64) frameBounds.Clear();
            return frameBounds[key] = result;
        }

        /// <summary>V2: turns a plate's bend line a quarter turn (only before it has bends).</summary>
        public static bool TurnBendLine(GameObject part) {
            if (!IsPlate(part) || SavedBends(part).Count > 0) return false;
            var straight = Straight(part);
            var size = Vector3.Scale(straight.bounds.size, Abs(part.transform.localScale));
            var thin = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
            var (axis, _, _, _) = Frame(part, straight);
            var other = 3 - thin - axis;
            var saved = part.GetComponent<SavedObject>();
            var kept = (saved.state ?? "").Split(';').Where(e => e.Length > 0 && !e.StartsWith(AxisPrefix));
            saved.state = string.Join("", kept.Select(e => e + ";")) + AxisPrefix + other.ToString(CultureInfo.InvariantCulture) + ";";
            return true;
        }

        /// <summary>V2: a plate's way to bend: its "toward" (degrees round its length) that points along its thin side.</summary>
        public static float PlateToward(GameObject part) {
            var (axis, _, _, _) = Frame(part, Straight(part));
            var size = FrameBounds(Straight(part), part.transform.localScale, LineTurn(part)).size;
            return size[(axis + 1) % 3] <= size[(axis + 2) % 3] ? 0f : 90f;
        }

        /// <summary>The part's length axis (its longest side, scale included) in its own space, its low end along it
        /// and its length.</summary>
        public static (int axis, float low, float length, Vector3 middle) Frame(GameObject part, Mesh straight) {
            var s = part.transform.localScale;
            var b = straight.bounds;
            var size = Vector3.Scale(b.size, Abs(s));
            var axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            if (IsPlate(part) && ChosenAxis(part, out var chosen)) {   // V2 (#26): the bend line turned
                var thin = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
                if (chosen != thin) axis = chosen;
            }
            // V2 (build 183): a plate's line at an angle: low, length and middle in the turned frame.
            var framed = FrameBounds(straight, s, LineTurn(part));
            var middle = framed.center;
            return (axis, middle[axis] - framed.size[axis] / 2f, framed.size[axis], middle);
        }

        private static Vector3 Abs(Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        /// <summary>The part's thickness across its length (for the default radius): a plate's is its thin side.</summary>
        public static float Thickness(GameObject part, Mesh straight) {
            var (axis, _, _, _) = Frame(part, straight);
            var size = FrameBounds(straight, part.transform.localScale, LineTurn(part)).size;
            return IsPlate(part) ? Mathf.Min(size[(axis + 1) % 3], size[(axis + 2) % 3]) : Mathf.Max(size[(axis + 1) % 3], size[(axis + 2) % 3]);
        }

        /// <summary>V2: how wide the part is across its length (its widest side: the rings round a plate span it).</summary>
        public static float Width(GameObject part, Mesh straight) {
            var (axis, _, _, _) = Frame(part, straight);
            var size = FrameBounds(straight, part.transform.localScale, LineTurn(part)).size;
            return Mathf.Max(size[(axis + 1) % 3], size[(axis + 2) % 3]);
        }

        /// <summary>The bend's directions in the part's (scaled) space: along, toward (the way it bends), and the
        /// axis it turns about.</summary>
        public static (Vector3 along, Vector3 toward, Vector3 about) Directions(int axis, float towardDegrees) {
            var along = Vector3.zero;
            along[axis] = 1f;
            var up = Vector3.zero;
            up[(axis + 1) % 3] = 1f;
            var side = Vector3.Cross(along, up);
            var a = towardDegrees * Mathf.Deg2Rad;
            var toward = (up * Mathf.Cos(a) + side * Mathf.Sin(a)).normalized;
            return (along, toward, Vector3.Cross(along, toward));
        }

        // ------------------------------------------------------------------ the mesh

        /// <summary>A bent copy of the straight mesh (vertices in the mesh's own units: the part's scale is taken out
        /// again after bending in inches).</summary>
        public static Mesh Bent(Mesh straight, Vector3 scale, IList<Bend> bends) => Bent(straight, scale, bends, 0, true);

        // V2 (the user: bending got laggy with several bends): the straight mesh cut at the first `fixedCount` bends' slices
        // (the bends already made) is kept, so a preview only cuts it again at the bend being dragged.
        private static Mesh cutFor;
        private static string cutKey;
        private static Mesh cutMesh;

        private static List<float> Cuts(IEnumerable<Bend> bends, float low) {
            var cuts = new List<float>();
            foreach (var bend in bends) {
                var arc = bend.radius * Mathf.Abs(bend.angle) * Mathf.Deg2Rad;
                var n = Mathf.Max(8, Mathf.CeilToInt(Mathf.Abs(bend.angle) / 4f));
                for (var k = 0; k <= n; k++) cuts.Add(low + bend.start + arc * k / n);
            }
            return cuts;
        }

        // V2 (build 183): a plate's line at an angle: the straight mesh in the turned frame (inches), kept per mesh/scale/turn.
        private static Mesh framedFor, framedMesh;
        private static (Vector3, Quaternion) framedKey;

        public static Mesh Bent(Mesh straight, Vector3 scale, IList<Bend> bends, int fixedCount, bool tangents, int alongAxis, Quaternion turn) {
            if (turn == Quaternion.identity) return Bent(straight, scale, bends, fixedCount, tangents, alongAxis);
            var inverse = Quaternion.Inverse(turn);
            if (framedFor != straight || framedKey != (scale, turn) || framedMesh == null) {
                if (framedMesh != null) Object.Destroy(framedMesh);
                var v = straight.vertices;
                var n = straight.normals;
                for (var i = 0; i < v.Length; i++) {
                    v[i] = inverse * Vector3.Scale(v[i], scale);
                    if (i < n.Length) n[i] = inverse * Div(n[i], scale).normalized;
                }
                framedMesh = new Mesh { indexFormat = straight.indexFormat, name = straight.name };
                framedMesh.SetVertices(v);
                if (n.Length == v.Length) framedMesh.SetNormals(n);
                if (straight.uv.Length == v.Length) framedMesh.SetUVs(0, straight.uv);
                framedMesh.subMeshCount = straight.subMeshCount;
                for (var m = 0; m < straight.subMeshCount; m++) framedMesh.SetTriangles(straight.GetTriangles(m), m);
                framedMesh.RecalculateBounds();
                framedFor = straight;
                framedKey = (scale, turn);
            }
            var mesh = Bent(framedMesh, Vector3.one, bends, fixedCount, false, alongAxis);
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            for (var i = 0; i < vertices.Length; i++) {
                vertices[i] = Div(turn * vertices[i], scale);
                if (i < normals.Length) normals[i] = Vector3.Scale(turn * normals[i], scale).normalized;
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            if (tangents) mesh.RecalculateTangents();
            mesh.name = straight.name + " (bent)";
            return mesh;
        }

        public static Mesh Bent(Mesh straight, Vector3 scale, IList<Bend> bends, int fixedCount, bool tangents, int alongAxis = -1) {
            var b = straight.bounds;
            var size = Vector3.Scale(b.size, Abs(scale));
            var axis = alongAxis >= 0 ? alongAxis : size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            var middle = Vector3.Scale(b.center, scale);
            var low = middle[axis] - size[axis] / 2f;

            // Slices across each bend (about every 4°, at least 8), so the curve is smooth.
            Mesh mesh;
            fixedCount = Mathf.Clamp(fixedCount, 0, bends.Count);
            if (fixedCount > 0) {
                var key = scale.ToString("F5") + "|" + axis + "|" + string.Join(";", bends.Take(fixedCount).Select(Entry));
                if (cutFor != straight || cutKey != key || cutMesh == null) {
                    if (cutMesh != null) Object.Destroy(cutMesh);
                    cutMesh = Subdivide(straight, scale, axis, Cuts(bends.Take(fixedCount), low));
                    cutFor = straight;
                    cutKey = key;
                }
                mesh = Subdivide(cutMesh, scale, axis, Cuts(bends.Skip(fixedCount), low));
            }
            else mesh = Subdivide(straight, scale, axis, Cuts(bends, low));

            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var original = new float[vertices.Length];
            for (var i = 0; i < vertices.Length; i++) {
                vertices[i] = Vector3.Scale(vertices[i], scale);
                normals[i] = Div(normals[i], scale).normalized;
                original[i] = vertices[i][axis];
            }
            // Farthest bend first, each choosing what it moves by where the point was on the straight part.
            foreach (var bend in bends.OrderByDescending(x => x.start)) {
                var (along, toward, about) = Directions(axis, bend.toward);
                var angle = bend.angle * Mathf.Deg2Rad;
                var arc = bend.radius * Mathf.Abs(angle);
                var sign = Mathf.Sign(angle);
                var start = low + bend.start;
                var o = middle;
                o[axis] = start;
                var center = o + toward * (bend.radius * sign);
                for (var i = 0; i < vertices.Length; i++) {
                    var s = original[i];
                    if (s <= start) continue;
                    float turn;
                    Vector3 p = vertices[i];
                    if (s <= start + arc) {
                        // On the bend: its slice (moved back to the bend's start) turned round the centre.
                        turn = (s - start) / bend.radius * sign;
                        p -= along * (s - start);
                    }
                    else {
                        turn = angle;
                        p -= along * arc;
                    }
                    var q = Quaternion.AngleAxis(turn * Mathf.Rad2Deg, about);
                    vertices[i] = center + q * (p - center);
                    normals[i] = q * normals[i];
                }
            }
            for (var i = 0; i < vertices.Length; i++) {
                vertices[i] = Div(vertices[i], scale);
                normals[i] = Vector3.Scale(normals[i], scale).normalized;
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            if (tangents) mesh.RecalculateTangents();
            mesh.name = straight.name + " (bent)";
            return mesh;
        }

        private static Vector3 Div(Vector3 v, Vector3 s) => new(v.x / (s.x == 0f ? 1f : s.x), v.y / (s.y == 0f ? 1f : s.y), v.z / (s.z == 0f ? 1f : s.z));

        // Every triangle crossing one of the cuts (planes across the axis, in inches) is split there, both sides kept.
        private static Mesh Subdivide(Mesh source, Vector3 scale, int axis, List<float> cuts) {
            var verts = new List<Vector3>(source.vertices);
            var norms = new List<Vector3>(source.normals);
            var uvs = new List<Vector2>(source.uv);
            var hasUv = uvs.Count == verts.Count;
            if (norms.Count != verts.Count) {
                source.RecalculateNormals();
                norms = new List<Vector3>(source.normals);
            }
            float S(int i) => verts[i][axis] * scale[axis];
            var subs = new List<List<int>>();
            for (var m = 0; m < source.subMeshCount; m++) subs.Add(new List<int>(source.GetTriangles(m)));
            var edgeCache = new Dictionary<(int, int, float), int>();
            int Mid(int a, int b, float cut) {
                var key = a < b ? (a, b, cut) : (b, a, cut);
                if (edgeCache.TryGetValue(key, out var made)) return made;
                var t = (cut - S(a)) / (S(b) - S(a));
                verts.Add(Vector3.Lerp(verts[a], verts[b], t));
                norms.Add(Vector3.Lerp(norms[a], norms[b], t).normalized);
                if (hasUv) uvs.Add(Vector2.Lerp(uvs[a], uvs[b], t));
                return edgeCache[key] = verts.Count - 1;
            }
            // V2 (the user: several bends got laggy): each triangle is cut into its bands between the cuts in one pass.
            // Cutting at one plane after another split a long triangle into pieces that each crossed the next plane, so
            // the triangles grew with every cut (66k vertices and 130 ms a frame with five bends). Every new corner lies
            // on one of the triangle's own edges at a cut, so it's shared with the triangle across that edge.
            var sorted = cuts.Distinct().OrderBy(c => c).ToArray();
            const float Eps = 1e-5f;
            var lower = new List<(int i, int ea, int eb)>(8);
            var upper = new List<(int i, int ea, int eb)>(8);
            var poly = new List<(int i, int ea, int eb)>(8);
            for (var m = 0; m < subs.Count; m++) {
                var tris = subs[m];
                var result = new List<int>(tris.Count + 64);
                for (var t = 0; t + 2 < tris.Count; t += 3) {
                    int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                    float sa = S(a), sb = S(b), sc = S(c);
                    var lo = Mathf.Min(sa, Mathf.Min(sb, sc));
                    var hi = Mathf.Max(sa, Mathf.Max(sb, sc));
                    var first = System.Array.BinarySearch(sorted, lo + Eps);
                    if (first < 0) first = ~first;
                    if (first >= sorted.Length || sorted[first] >= hi - Eps) {
                        result.Add(a); result.Add(b); result.Add(c);
                        continue;
                    }
                    poly.Clear();
                    poly.Add((a, a, a)); poly.Add((b, b, b)); poly.Add((c, c, c));
                    // The original edge two polygon corners both lie on (each corner: a triangle corner, or a point on one edge).
                    (int, int) EdgeOf((int i, int ea, int eb) u, (int i, int ea, int eb) v) {
                        foreach (var (x, y) in new[] { (a, b), (b, c), (c, a) }) {
                            bool On((int i, int ea, int eb) w) => w.ea == w.eb ? (w.i == x || w.i == y) : ((w.ea == x && w.eb == y) || (w.ea == y && w.eb == x));
                            if (On(u) && On(v)) return (x, y);
                        }
                        return (-1, -1);
                    }
                    for (var k = first; k < sorted.Length && sorted[k] < hi - Eps; k++) {
                        var cut = sorted[k];
                        lower.Clear();
                        upper.Clear();
                        for (var j = 0; j < poly.Count; j++) {
                            var u = poly[j];
                            var v = poly[(j + 1) % poly.Count];
                            float du = S(u.i) - cut, dv = S(v.i) - cut;
                            if (du <= Eps) lower.Add(u);
                            if (du >= -Eps) upper.Add(u);
                            if ((du < -Eps && dv > Eps) || (du > Eps && dv < -Eps)) {
                                var (x, y) = EdgeOf(u, v);
                                var mid = x >= 0 ? Mid(x, y, cut) : Mid(u.i, v.i, cut);
                                var w = x >= 0 ? (mid, Mathf.Min(x, y), Mathf.Max(x, y)) : (mid, mid, mid);
                                lower.Add(w);
                                upper.Add(w);
                            }
                        }
                        for (var j = 1; j + 1 < lower.Count; j++) { result.Add(lower[0].i); result.Add(lower[j].i); result.Add(lower[j + 1].i); }
                        poly.Clear();
                        poly.AddRange(upper);
                        if (poly.Count < 3) break;
                    }
                    for (var j = 1; j + 1 < poly.Count; j++) { result.Add(poly[0].i); result.Add(poly[j].i); result.Add(poly[j + 1].i); }
                }
                subs[m] = result;
            }
            var mesh = new Mesh { indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            if (hasUv) mesh.SetUVs(0, uvs);
            mesh.subMeshCount = subs.Count;
            for (var m = 0; m < subs.Count; m++) mesh.SetTriangles(subs[m], m);
            return mesh;
        }

        // ------------------------------------------------------------------ on a part

        private static readonly Dictionary<GameObject, Mesh> straightMeshes = new();

        /// <summary>The part's mesh before any bend.</summary>
        public static Mesh Straight(GameObject part) {
            if (straightMeshes.TryGetValue(part, out var mesh) && mesh != null) return mesh;
            return part.GetComponent<MeshFilter>().sharedMesh;
        }

        public static List<Bend> SavedBends(GameObject part) {
            var list = new List<Bend>();
            if (!part.TryGetComponent(out SavedObject saved) || string.IsNullOrEmpty(saved.state)) return list;
            foreach (var entry in saved.state.Split(';'))
                if (TryParse(entry, out var bend)) list.Add(bend);
            return list;
        }

        public static bool TryParse(string entry, out Bend bend) {
            bend = default;
            if (entry == null || !entry.StartsWith(Prefix)) return false;
            var v = entry.Substring(Prefix.Length).Split(',');
            if (v.Length != 4) return false;
            var f = new float[4];
            for (var i = 0; i < 4; i++)
                if (!float.TryParse(v[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i])) return false;
            bend = new Bend { start = f[0], angle = f[1], toward = f[2], radius = Mathf.Max(0.05f, f[3]) };
            return true;
        }

        public static string Entry(Bend b) => Prefix + string.Join(",", new[] { b.start, b.angle, b.toward, b.radius }.Select(x => x.ToString("0.####", CultureInfo.InvariantCulture)));

        /// <summary>Shows the part with these bends (its saved bends are not changed): the preview while bending.</summary>
        public static void Show(GameObject part, IList<Bend> bends) => Show(part, bends, false);

        /// <summary>V2: a preview (dragging) keeps the old collider and skips tangents (cheap); the last Show cooks it.</summary>
        public static void Show(GameObject part, IList<Bend> bends, bool preview) {
            var filter = part.GetComponent<MeshFilter>();
            if (!straightMeshes.ContainsKey(part) || straightMeshes[part] == null) straightMeshes[part] = filter.sharedMesh;
            var straight = straightMeshes[part];
            var old = filter.sharedMesh;
            var clicks = part.TryGetComponent(out MeshCollider hitCollider) ? hitCollider.sharedMesh : null;
            var mesh = bends.Count == 0 ? straight : Bent(straight, part.transform.localScale, bends, preview ? bends.Count - 1 : 0, !preview, Frame(part, straight).axis, LineTurn(part));
            filter.sharedMesh = mesh;
            if (!preview && part.TryGetComponent(out MeshCollider collider)) {
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
            }
            // V2: a preview leaves the collider on the mesh it had: never free that one (clicks fell through the part).
            var colliderMesh = hitCollider != null ? hitCollider.sharedMesh : null;
            if (old != straight && old != mesh && old != colliderMesh && !keep.Contains(old)) Object.Destroy(old);
            if (!preview && clicks != null && clicks != old && clicks != mesh && clicks != straight && !keep.Contains(clicks)) Object.Destroy(clicks);
            PlaceHoles(part, straight, bends);
            PlaceDrilled(part, bends);   // V2: holes drilled across it go where the bends carry them
            if (part.TryGetComponent(out Motion.RubberLinkPart link)) link.Refresh(bends);
        }

        // Meshes an undo step still points at (not freed).
        private static readonly HashSet<Mesh> keep = new();

        /// <summary>Applies the part's saved bends (loading a build, or after a bend is added).</summary>
        public static void ApplySaved(GameObject part) {
            var bends = SavedBends(part);
            if (bends.Count > 0) Show(part, bends);
        }

        /// <summary>Adds a bend to the part: one undo step, saved in its state.</summary>
        public static void Add(GameObject part, Bend bend) {
            var before = new BendElement(part);
            var saved = part.GetComponent<SavedObject>();
            saved.state = (saved.state ?? "") + Entry(bend) + ";";
            Show(part, SavedBends(part));
            if (part.TryGetComponent(out Parts_List.PartName partName) && !partName.name.EndsWith("(bent)")) partName.name += " (bent)";
            StateSystem.AddElement(before);
            StateSystem.AddState(new State(new List<IElement> { new BendElement(part) }));
            SelectionSystem.HoverSelector.Changes++;
        }

        // A standoff's threaded hole: one in each straight end (from the end to the first bend, and past the last).
        private static void PlaceHoles(GameObject part, Mesh straight, IList<Bend> bends) {
            var holes = part.GetComponentsInChildren<HoleCollider>(true).Where(h => h.transform.parent == part.transform && h.GetComponent<DrilledHole>() == null).ToList();
            if (holes.Count == 0) return;
            if (IsPlate(part)) {
                PlacePlateHoles(part, straight, holes, bends);
                return;
            }
            var state = holeStates.TryGetValue(part, out var known) ? known : null;
            if (state == null) {
                var main = holes[0];
                state = new HoleState { position = main.transform.localPosition, rotation = main.transform.localRotation, scale = main.transform.localScale };
                holeStates[part] = state;
            }
            // Back to one straight hole.
            for (var i = 1; i < holes.Count; i++)
                if (holes[i].name == "Bent End Hole") {
                    holes[i].transform.SetParent(null);
                    Object.Destroy(holes[i].gameObject);
                }
            var first = holes[0];
            first.transform.localPosition = state.position;
            first.transform.localRotation = state.rotation;
            first.transform.localScale = state.scale;
            if (bends.Count == 0) {
                first.Refresh();
                return;
            }
            var (axis, low, length, middle) = Frame(part, straight);
            var scale = part.transform.localScale;
            var sorted = bends.OrderBy(b => b.start).ToList();
            var firstStart = Mathf.Clamp(sorted[0].start, 0.02f, length);
            var lastEnd = sorted.Max(b => b.start + b.radius * Mathf.Abs(b.angle) * Mathf.Deg2Rad);
            var tail = Mathf.Max(0.02f, length - lastEnd);
            // The low end: from the end to the first bend.
            var lowCenter = middle;
            lowCenter[axis] = low + firstStart / 2f;
            SetHole(first.transform, Div(lowCenter, scale), state.rotation, state.scale, firstStart / Mathf.Abs(scale[axis] == 0f ? 1f : scale[axis]), axis, part);
            first.Refresh();
            // The high end, where the bends have carried it.
            var copy = Object.Instantiate(first.gameObject, part.transform);
            copy.name = "Bent End Hole";
            var highCenter = middle;
            highCenter[axis] = low + length - tail / 2f;
            var (p, q) = Carry(highCenter, axis, low, middle, bends);
            copy.transform.localPosition = Div(p, scale);
            copy.transform.localRotation = q * state.rotation;
            var ls = state.scale;
            ls.z = tail / Mathf.Abs(scale[axis] == 0f ? 1f : scale[axis]) * (state.scale.z / Mathf.Max(1e-5f, state.scale.z));
            copy.transform.localScale = new Vector3(state.scale.x, state.scale.y, tail);
            var hc = copy.GetComponent<HoleCollider>();
            if (hc != null) hc.Refresh();
        }

        private static void SetHole(Transform t, Vector3 position, Quaternion rotation, Vector3 scale, float depth, int axis, GameObject part) {
            t.localPosition = position;
            t.localRotation = rotation;
            t.localScale = new Vector3(scale.x, scale.y, depth * Mathf.Abs(part.transform.localScale[axis]));
        }

        /// <summary>The middle line's point at <paramref name="s"/> (inches from the low end) after these bends, in
        /// the part's space with its scale (world = position + rotation * this), and how it's turned there.</summary>
        public static (Vector3 point, Quaternion turn) CenterAt(GameObject part, float s, IList<Bend> bends) {
            var (axis, low, _, middle) = Frame(part, Straight(part));
            var p = middle;
            p[axis] = low + s;
            return Carry(p, axis, low, middle, bends, LineTurn(part));
        }

        /// <summary>The part's length way in its own space (with its scale), straight.</summary>
        public static Vector3 AlongLocal(GameObject part) {
            var (axis, _, _, _) = Frame(part, Straight(part));
            var v = Vector3.zero;
            v[axis] = 1f;
            return LineTurn(part) * v;
        }

        public static Vector3 ToWorld(GameObject part, Vector3 local) => part.transform.position + part.transform.rotation * local;
        public static Vector3 ToLocal(GameObject part, Vector3 world) => Quaternion.Inverse(part.transform.rotation) * (world - part.transform.position);

        /// <summary>Where a world point lies along the (bent) part: inches from its low end, by the middle line.</summary>
        public static float Along(GameObject part, Vector3 world, IList<Bend> bends) {
            var (_, _, length, _) = Frame(part, Straight(part));
            var local = ToLocal(part, world);
            float best = 0f, bestDistance = float.MaxValue;
            var steps = Mathf.Clamp(Mathf.CeilToInt(length / 0.02f), 20, 2000);
            for (var i = 0; i <= steps; i++) {
                var s = length * i / steps;
                var d = (CenterAt(part, s, bends).point - local).sqrMagnitude;
                if (d < bestDistance) {
                    bestDistance = d;
                    best = s;
                }
            }
            return best;
        }

        /// <summary>The mesh before any bend is replaced (a hole drilled across the straight part).</summary>
        public static void SetStraight(GameObject part, Mesh mesh) {
            if (part == null) return;
            if (straightMeshes.ContainsKey(part)) straightMeshes[part] = mesh;
        }

        public static bool HasStraight(GameObject part) => part != null && straightMeshes.ContainsKey(part) && straightMeshes[part] != null;

        /// <summary>V2: which side of a bend moves and what goes with it, worked out once (from where things are
        /// now) so the bend tool can show the parts on that side moving while a ring is dragged, and put them back.</summary>
        public class Plan {
            public GameObject part;
            public float cut;
            public bool moveHigh, tied, partMoves;
            public string note = "";
            public List<GameObject> movers = new();   // saved parts that move (not the bent part)
            public Vector3 origin;
            public Quaternion rotation;
            public readonly Dictionary<GameObject, (Vector3 position, Quaternion rotation)> poses = new();
            public readonly List<Collider> paused = new();
            public IEnumerable<GameObject> Moving => partMoves ? movers.Append(part) : movers;
        }

        /// <summary>The side of the bend at <paramref name="cut"/> (inches from the part's end) that moves: the
        /// lighter side (fewer parts), never a grounded one; the rubber link's far stud.</summary>
        public static Plan MakePlan(GameObject part, float cut) => MakePlan(part, cut, 0);

        /// <summary>V2 (build 175): <paramref name="keep"/> = which end stays still: 0 the heavier side (as before), 1 the
        /// low end (end A), 2 the high end (end B). A grounded side never moves.</summary>
        public static Plan MakePlan(GameObject part, float cut, int keep) {
            var before = SavedBends(part);
            var plan = new Plan { part = part, cut = cut, origin = part.transform.position, rotation = part.transform.rotation };
            // What's on each side of the change, by where it touches the part.
            var lowSeeds = new List<GameObject>();
            var highSeeds = new List<GameObject>();
            var detector = part.TryGetComponent(out ConnectingPart own) ? own.holeDetector : null;
            foreach (var neighbour in GroupManager.Neighbours(part)) {
                if (neighbour == null || neighbour.IsDeleted()) continue;
                var points = new List<Vector3>();
                if (detector != null)
                    foreach (var hole in detector.holes)
                        if (hole != null && hole.holeData != null && hole.holeData.part == neighbour) points.Add(hole.transform.position);
                if (neighbour.TryGetComponent(out ConnectingPart other) && other.holeDetector != null)
                    foreach (var hole in other.holeDetector.holes)
                        if (hole != null && hole.holeData != null && hole.holeData.part == part) points.Add(hole.transform.position);
                // The neighbour's own middle too: a long hole (a standoff's thread runs its whole length) has its
                // middle where a middle bend is, so a coupler in the far end counted as the near side.
                points.Add(neighbour.TryGetComponent(out Renderer shown) ? shown.bounds.center : neighbour.transform.position);
                var s = points.Select(x => Along(part, x, before)).OrderBy(x => Mathf.Abs(x - cut)).Last();
                (s > cut ? highSeeds : lowSeeds).Add(neighbour);
            }
            var stop = new List<GameObject> { part };
            var lowSet = Motion.Dynamics.Fastened(lowSeeds, stop, null, out _);
            var highSet = Motion.Dynamics.Fastened(highSeeds, stop, null, out _);
            var tied = lowSet.Overlaps(highSet);
            bool moveHigh;
            if (IsLink(part)) moveHigh = false;   // the stud it was put in by stays; the far stud bends
            else if (keep == 1) moveHigh = true;
            else if (keep == 2) moveHigh = false;
            else moveHigh = highSet.Count <= lowSet.Count;
            if (!tied) {
                if (moveHigh && highSet.Any(Motion.Linkage.IsGrounded)) moveHigh = false;
                else if (!moveHigh && lowSet.Any(Motion.Linkage.IsGrounded)) moveHigh = true;
                if ((moveHigh ? highSet : lowSet).Any(Motion.Linkage.IsGrounded)) {
                    tied = true;
                    plan.note = " (both ends are held by grounded parts: what's on it stayed)";
                }
            }
            else plan.note = " (what's on each end is fastened together: it stayed where it was)";
            plan.tied = tied;
            plan.moveHigh = moveHigh;
            plan.movers = tied ? new List<GameObject>() : (moveHigh ? highSet : lowSet).Where(o => o != null && o != part && o.GetComponent<SavedObject>() != null).ToList();
            plan.partMoves = !tied && !moveHigh;
            foreach (var o in plan.Moving) plan.poses[o] = (o.transform.position, o.transform.rotation);
            return plan;
        }

        /// <summary>Puts the moving side where it goes when the part's bends change from <paramref name="before"/> to
        /// <paramref name="after"/> (from the poses the plan was made at).</summary>
        public static void Pose(Plan plan, IList<Bend> before, IList<Bend> after) {
            if (plan == null || plan.tied || plan.part == null) return;
            var part = plan.part;
            var (axis, low, length, middle) = Frame(part, Straight(part));
            var highEnd = middle;
            highEnd[axis] = low + length;
            var line = LineTurn(part);
            var (p0, q0) = Carry(highEnd, axis, low, middle, before, line);
            var (p1, q1) = Carry(highEnd, axis, low, middle, after, line);
            var turn = q1 * Quaternion.Inverse(q0);
            var rotation = plan.rotation;
            var origin = plan.origin;
            Vector3 MovePoint(Vector3 world) => origin + rotation * (p1 + turn * (Quaternion.Inverse(rotation) * (world - origin) - p0));
            var worldTurn = rotation * turn * Quaternion.Inverse(rotation);
            // The low side moving: everything there (the part too) takes the inverse move, so the high end stays.
            var inverseTurn = Quaternion.Inverse(worldTurn);
            Vector3 InversePoint(Vector3 world) {
                var b = origin + rotation * p0;
                var a = MovePoint(b);
                return b + inverseTurn * (world - a);
            }
            foreach (var pair in plan.poses) {
                var o = pair.Key;
                if (o == null) continue;
                if (plan.moveHigh) o.transform.SetPositionAndRotation(MovePoint(pair.Value.position), worldTurn * pair.Value.rotation);
                else o.transform.SetPositionAndRotation(InversePoint(pair.Value.position), inverseTurn * pair.Value.rotation);
            }
        }

        /// <summary>V2: where the moving end of the part ends up and which way it points (out of the part), when its
        /// bends change from <paramref name="before"/> to <paramref name="after"/>: the far end when that side moves,
        /// the near end when the near side does (aiming a bend at a point uses it).</summary>
        public static (Vector3 point, Vector3 direction) EndRay(Plan plan, IList<Bend> before, IList<Bend> after) {
            var part = plan.part;
            var (axis, low, length, middle) = Frame(part, Straight(part));
            var highEnd = middle;
            highEnd[axis] = low + length;
            var lowEnd = middle;
            lowEnd[axis] = low;
            var alongLocal = Vector3.zero;
            alongLocal[axis] = 1f;
            var line = LineTurn(part);
            lowEnd = line * lowEnd;
            alongLocal = line * alongLocal;
            var (p0, q0) = Carry(highEnd, axis, low, middle, before, line);
            var (p1, q1) = Carry(highEnd, axis, low, middle, after, line);
            var rotation = plan.rotation;
            var origin = plan.origin;
            if (!plan.partMoves)
                return (origin + rotation * p1, rotation * (q1 * alongLocal));
            // The near side moves: the far end stays where it is now, the near end swings round it.
            var turn = q1 * Quaternion.Inverse(q0);
            var worldTurn = rotation * turn * Quaternion.Inverse(rotation);
            var inverseTurn = Quaternion.Inverse(worldTurn);
            var b = origin + rotation * p0;
            var a2 = origin + rotation * (p1 + turn * (p0 - p0));
            var lowWorld = origin + rotation * lowEnd;
            return (b + inverseTurn * (lowWorld - a2), inverseTurn * (rotation * -alongLocal));
        }

        /// <summary>While previewing: the hole detectors of the part and of the screws moving with it paused, so
        /// moving them doesn't make or break connections (switching a trigger off sends no exit).</summary>
        public static void Pause(Plan plan) {
            if (plan == null || plan.paused.Count > 0) return;
            foreach (var o in plan.Moving.Append(plan.part).Distinct())
                if (o != null && o.TryGetComponent(out ConnectingPart connecting) && connecting.holeDetector != null)
                    foreach (var collider in connecting.holeDetector.GetComponentsInChildren<Collider>(true))
                        if (collider.enabled) {
                            collider.enabled = false;
                            plan.paused.Add(collider);
                        }
            // The bent part's own holes too: they move with the preview, and a screw left behind would let go.
            if (plan.part != null)
                foreach (var hole in plan.part.GetComponentsInChildren<HoleCollider>(true))
                    if (hole.TryGetComponent(out Collider collider) && collider.enabled) {
                        collider.enabled = false;
                        plan.paused.Add(collider);
                    }
        }

        /// <summary>Everything back where the plan found it.</summary>
        public static void Restore(Plan plan) {
            if (plan == null) return;
            foreach (var pair in plan.poses)
                if (pair.Key != null) pair.Key.transform.SetPositionAndRotation(pair.Value.position, pair.Value.rotation);
            foreach (var collider in plan.paused)
                if (collider != null) collider.enabled = true;
            plan.paused.Clear();
        }

        /// <summary>Changes the part's bends (adds one, or straightens it) and moves what's fastened to the side that
        /// moves (<see cref="MakePlan"/>). One undo step. Returns a note for the message ("" or what was left behind).</summary>
        public static string ChangeBends(GameObject part, List<Bend> after, float cut, int keep = 0) {
            var before = SavedBends(part);
            var plan = MakePlan(part, cut, keep);
            var movers = plan.Moving.ToList();
            var elementsBefore = movers.Select(o => (IElement)new ObjectElement(o)).ToList();
            elementsBefore.Add(new BendElement(part));

            var saved = part.GetComponent<SavedObject>();
            var kept = (saved.state ?? "").Split(';').Where(e => e.Length > 0 && !e.StartsWith(Prefix)).ToList();
            kept.AddRange(after.Select(Entry));
            saved.state = kept.Count > 0 ? string.Join(";", kept) + ";" : "";
            Pose(plan, before, after);
            Show(part, after);
            if (part.TryGetComponent(out Parts_List.PartName partName)) {
                if (after.Count > 0 && !partName.name.EndsWith("(bent)")) partName.name += " (bent)";
                if (after.Count == 0 && partName.name.EndsWith(" (bent)")) partName.name = partName.name.Substring(0, partName.name.Length - 7);
            }
            StateSystem.AddElements(elementsBefore);
            var elementsAfter = movers.Select(o => (IElement)new ObjectElement(o)).ToList();
            elementsAfter.Add(new BendElement(part));
            StateSystem.AddState(new State(elementsAfter));
            SelectionSystem.HoverSelector.Changes++;
            var note = plan.note;
            var moved = plan.movers.Count;
            if (moved > 0) note = " (" + moved + (moved == 1 ? " part" : " parts") + " on its " + (plan.moveHigh ? "far" : "other") + " end moved with it)" + note;
            return note;
        }

        // Where a point of the straight part (inches, part space) goes, and how it's turned, after the bends.
        // V2 (build 183): `point` is in the bend frame (a plate's turned line); the result is in the part's own space.
        private static (Vector3, Quaternion) Carry(Vector3 point, int axis, float low, Vector3 middle, IList<Bend> bends, Quaternion line) {
            var (p, q) = Carry(point, axis, low, middle, bends);
            return line == Quaternion.identity ? (p, q) : (line * p, line * q * Quaternion.Inverse(line));
        }

        private static (Vector3, Quaternion) Carry(Vector3 point, int axis, float low, Vector3 middle, IList<Bend> bends) {
            var p = point;
            var turnAll = Quaternion.identity;
            var s = point[axis];
            foreach (var bend in bends.OrderByDescending(x => x.start)) {
                var (along, toward, about) = Directions(axis, bend.toward);
                var angle = bend.angle * Mathf.Deg2Rad;
                var arc = bend.radius * Mathf.Abs(angle);
                var sign = Mathf.Sign(angle);
                var start = low + bend.start;
                if (s <= start) continue;
                var o = middle;
                o[axis] = start;
                var center = o + toward * (bend.radius * sign);
                float turn;
                if (s <= start + arc) {
                    turn = (s - start) / bend.radius * sign;
                    p -= along * (s - start);
                }
                else {
                    turn = angle;
                    p -= along * arc;
                }
                var q = Quaternion.AngleAxis(turn * Mathf.Rad2Deg, about);
                p = center + q * (p - center);
                turnAll = q * turnAll;
            }
            return (p, turnAll);
        }

        // Holes drilled across the part (PartDrilling.CrossDrill) are kept in the straight part's frame.
        private static void PlaceDrilled(GameObject part, IList<Bend> bends) {
            var (axis, low, _, middle) = Frame(part, Straight(part));
            var scale = part.transform.localScale;
            var line = LineTurn(part);
            foreach (var hole in part.GetComponentsInChildren<DrilledHole>(true)) {
                var (p, q) = Carry(Quaternion.Inverse(line) * Vector3.Scale(hole.straightPosition, scale), axis, low, middle, bends, line);
                hole.transform.localPosition = Div(p, scale);
                hole.transform.localRotation = q * hole.straightRotation;
                if (hole.TryGetComponent(out HoleCollider collider)) collider.Refresh();
            }
        }

        // V2: a plate's holes: each one where the bends carry the metal it was in (its place on the straight plate kept).
        private static readonly Dictionary<HoleCollider, (Vector3 position, Quaternion rotation)> straightHoles = new();

        private static void PlacePlateHoles(GameObject part, Mesh straight, List<HoleCollider> holes, IList<Bend> bends) {
            var (axis, low, _, middle) = Frame(part, straight);
            var scale = part.transform.localScale;
            var line = LineTurn(part);
            foreach (var hole in holes) {
                if (!straightHoles.TryGetValue(hole, out var pose)) straightHoles[hole] = pose = (hole.transform.localPosition, hole.transform.localRotation);
                var (p, q) = Carry(Quaternion.Inverse(line) * Vector3.Scale(pose.position, scale), axis, low, middle, bends, line);
                hole.transform.localPosition = Div(p, scale);
                hole.transform.localRotation = q * pose.rotation;
                hole.Refresh();
            }
        }

        private class HoleState {
            public Vector3 position, scale;
            public Quaternion rotation;
        }

        private static readonly Dictionary<GameObject, HoleState> holeStates = new();

        // Undo/redo: the part's bends (its state) and how it looks.
        public class BendElement : IElement {
            private readonly GameObject part;
            private readonly string state, name;

            public BendElement(GameObject part) {
                this.part = part;
                state = part.GetComponent<SavedObject>().state;
                if (part.TryGetComponent(out Parts_List.PartName partName)) name = partName.name;
            }

            public void Load() {
                if (part == null) return;
                part.GetComponent<SavedObject>().state = state;
                if (name != null && part.TryGetComponent(out Parts_List.PartName partName)) partName.name = name;
                Show(part, SavedBends(part));
            }
        }
    }
}
