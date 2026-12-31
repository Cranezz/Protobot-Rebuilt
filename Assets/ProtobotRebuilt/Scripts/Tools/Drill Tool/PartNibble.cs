using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Geometry;
using Protobot.Interface;
using Protobot.StateSystems;
using Protobot.UI;
using UnityEngine;

namespace Protobot.Tools {
    // V2 (build 219, #56: "a hole nibbler tool"): the hand nibbler, for openings the drill's round holes can't make. In the
    // Drill tool, switched to Nibble: hold the button on a wall of a part (metal or plastic) and drag: the square bite eats
    // along the way, in 1/16" steps from the nearest hole (Shift: from anywhere), and it's cut when the button comes up, one
    // undo step per drag. Going round in a ring drops the middle out, as with the real tool. Kept in SavedObject.state:
    //   nib:origin xyz,axis xyz,right xyz,thickness,step|i,j,w,h|...;   (the bites as few rectangles, in steps)
    public static class PartNibble {
        private const string Prefix = "nib:";
        public const float Step = 1f / 16f;

        /// <summary>Where a drag is cut: a point in the wall's middle, the way out of its face, and the bites' own directions.</summary>
        public class Frame {
            public Vector3 origin, axis, right;
            public float thickness, step = Step;
            public Vector3 Up => Vector3.Cross(axis, right);
            public Vector3 At(float x, float y) => origin + (right * x + Up * y) * step;
        }

        public static bool CanNibble(GameObject part) => PartDrilling.CanFaceDrill(part) && !PartBend.HasStraight(part);

        /// <summary>The cells as few rectangles: runs along each row, joined with the same run in the next.</summary>
        public static List<RectInt> Rectangles(HashSet<Vector2Int> cells) {
            var done = new List<RectInt>();
            var open = new List<RectInt>();
            foreach (var row in cells.GroupBy(c => c.y).OrderBy(g => g.Key)) {
                var xs = row.Select(c => c.x).OrderBy(x => x).ToList();
                var runs = new List<RectInt>();
                for (var i = 0; i < xs.Count;) {
                    var j = i;
                    while (j + 1 < xs.Count && xs[j + 1] == xs[j] + 1) j++;
                    runs.Add(new RectInt(xs[i], row.Key, xs[j] - xs[i] + 1, 1));
                    i = j + 1;
                }
                var next = new List<RectInt>();
                foreach (var run in runs) {
                    var above = open.FindIndex(o => o.x == run.x && o.width == run.width && o.yMax == run.y);
                    if (above < 0) { next.Add(run); continue; }
                    var grown = open[above];
                    grown.height++;
                    open.RemoveAt(above);
                    next.Add(grown);
                }
                done.AddRange(open);
                open = next;
            }
            done.AddRange(open);
            return done;
        }

        /// <summary>Adds what the cells close in (the slug that falls out).</summary>
        public static void DropMiddles(HashSet<Vector2Int> cells) {
            if (cells.Count < 8) return;
            int x0 = cells.Min(c => c.x) - 1, x1 = cells.Max(c => c.x) + 1, y0 = cells.Min(c => c.y) - 1, y1 = cells.Max(c => c.y) + 1;
            if ((long)(x1 - x0) * (y1 - y0) > 400000) return;
            var outside = new HashSet<Vector2Int> { new(x0, y0) };
            var look = new Queue<Vector2Int>(outside);
            while (look.Count > 0) {
                var c = look.Dequeue();
                foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down }) {
                    var n = c + d;
                    if (n.x < x0 || n.x > x1 || n.y < y0 || n.y > y1 || cells.Contains(n) || !outside.Add(n)) continue;
                    look.Enqueue(n);
                }
            }
            for (var x = x0; x <= x1; x++)
                for (var y = y0; y <= y1; y++) {
                    var c = new Vector2Int(x, y);
                    if (!outside.Contains(c)) cells.Add(c);
                }
        }

        /// <summary>Cuts the rectangles out of the wall. False if there was nothing there to cut.</summary>
        public static bool Cut(GameObject part, Frame frame, List<RectInt> bites) {
            var filter = part.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable || bites.Count == 0) return false;
            const float margin = 0.002f;
            float half = frame.thickness / 2f + margin;
            var up = frame.Up;
            var cut = HoleDrilling.CutAway(filter.sharedMesh, frame.origin + frame.axis * half, frame.axis, half * 2f, frame.right, up,
                bites.Select(b => new Rect(b.x * frame.step, b.y * frame.step, b.width * frame.step, b.height * frame.step)).ToList());
            if (cut == null) return false;

            // The new edges: wherever there's material just outside the opening, as thick as it is there.
            var cells = new HashSet<Vector2Int>();
            foreach (var b in bites) foreach (var c in b.allPositionsWithin) cells.Add(c);
            var low = new Vector2(bites.Min(b => b.xMin), bites.Min(b => b.yMin));
            var high = new Vector2(bites.Max(b => b.xMax), bites.Max(b => b.yMax));
            var middle = (low + high) / 2f;
            var wall = new PartDrilling.Wall(cut, frame.At(middle.x, middle.y), (high - low).magnitude * frame.step / 2f + frame.thickness + 0.1f);
            var edges = new List<HoleDrilling.Edge>();
            (float top, float bottom) Material(Vector3 at) {
                var crossings = wall.CrossingsAlong(at + frame.axis * half, -frame.axis);
                for (var i = 0; i + 1 < crossings.Count; i += 2) {
                    float a = Mathf.Max(0f, crossings[i]), b = Mathf.Min(half * 2f, crossings[i + 1]);
                    if (b - a > 0.004f) return (half - a, half - b);
                }
                return (0f, 0f);
            }
            foreach (var (way, along) in new[] { (Vector2Int.right, Vector2Int.up), (Vector2Int.left, Vector2Int.up), (Vector2Int.up, Vector2Int.right), (Vector2Int.down, Vector2Int.right) }) {
                var rim = cells.Where(c => !cells.Contains(c + way)).OrderBy(c => way.x != 0 ? c.x : c.y).ThenBy(c => way.x != 0 ? c.y : c.x).ToList();
                HoleDrilling.Edge last = null;
                Vector2Int before = default;
                foreach (var c in rim) {
                    // the side of this cell facing "way", from its lower to its higher end
                    var corner = new Vector2(way.x > 0 ? c.x + 1 : c.x, way.y > 0 ? c.y + 1 : c.y);
                    Vector3 a = frame.At(corner.x, corner.y), b = frame.At(corner.x + along.x, corner.y + along.y);
                    var outward = frame.right * way.x + up * way.y;
                    var (top, bottom) = Material((a + b) / 2f + outward * 0.004f);
                    if (top - bottom < 0.004f) { last = null; continue; }
                    if (last != null && c == before + along && Mathf.Abs(last.top - top) < 0.001f && Mathf.Abs(last.bottom - bottom) < 0.001f) last.b = b;
                    else edges.Add(last = new HoleDrilling.Edge { a = a, b = b, facing = -outward, top = top, bottom = bottom });
                    before = c;
                }
            }
            var lined = HoleDrilling.Line(cut, frame.axis, edges);
            if (lined != cut) Object.Destroy(cut);
            filter.sharedMesh = lined;
            if (part.TryGetComponent(out MeshCollider meshCollider)) meshCollider.sharedMesh = lined;

            // A hole with nothing left round it isn't one any more: no screw holds in it.
            foreach (var hole in PartDrilling.Holes(part)) {
                if (!hole.gameObject.activeSelf || Mathf.Abs(Vector3.Dot(hole.transform.localRotation * Vector3.forward, frame.axis)) < 0.98f) continue;
                var offset = hole.transform.localPosition - frame.origin;
                if (Mathf.Abs(Vector3.Dot(offset, frame.axis)) > frame.thickness) continue;
                var radius = Mathf.Max(Mathf.Abs(hole.transform.localScale.x), Mathf.Abs(hole.transform.localScale.y)) / 2f + 0.03f;
                float x = Vector3.Dot(offset, frame.right), y = Vector3.Dot(offset, up);
                if (x < low.x * frame.step || x > high.x * frame.step || y < low.y * frame.step || y > high.y * frame.step) continue;
                var held = Enumerable.Range(0, 12).Any(k => {
                    var angle = k * Mathf.PI / 6f;
                    var (top, bottom) = Material(frame.origin + frame.right * (x + Mathf.Cos(angle) * radius) + up * (y + Mathf.Sin(angle) * radius));
                    return top - bottom > 0.004f;
                });
                if (!held) hole.gameObject.SetActive(false);
            }
            return true;
        }

        public static void Record(SavedObject saved, Frame frame, List<RectInt> bites) {
            string F(float f) => f.ToString("0.#####", CultureInfo.InvariantCulture);
            string V(Vector3 v) => F(v.x) + "," + F(v.y) + "," + F(v.z);
            saved.state += Prefix + V(frame.origin) + "," + V(frame.axis) + "," + V(frame.right) + "," + F(frame.thickness) + "," + F(frame.step)
                           + string.Concat(bites.Select(b => "|" + b.x + "," + b.y + "," + b.width + "," + b.height)) + ";";
        }

        /// <summary>Makes a saved drag again (loading a build).</summary>
        public static bool ApplyEntry(GameObject part, string entry) {
            if (entry == null || !entry.StartsWith(Prefix)) return false;
            var pieces = entry.Substring(Prefix.Length).Split('|');
            var v = pieces[0].Split(',').Select(s => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 0f).ToArray();
            if (v.Length != 11) return true;
            var frame = new Frame { origin = new Vector3(v[0], v[1], v[2]), axis = new Vector3(v[3], v[4], v[5]).normalized, right = new Vector3(v[6], v[7], v[8]).normalized, thickness = v[9], step = v[10] };
            var bites = pieces.Skip(1).Select(p => p.Split(',')).Where(p => p.Length == 4).Select(p => new RectInt(int.Parse(p[0], CultureInfo.InvariantCulture),
                int.Parse(p[1], CultureInfo.InvariantCulture), int.Parse(p[2], CultureInfo.InvariantCulture), int.Parse(p[3], CultureInfo.InvariantCulture))).ToList();
            Cut(part, frame, bites);
            return true;
        }

        // ------------------------------------------------------------------ the tool

        private const string OnKey = "V2.Nibbler", BiteKey = "V2.NibblerBite";
        public static readonly int[] Bites = { 1, 2, 3, 4, 6, 8, 12, 16 };   // in 1/16"

        public static bool On {
            get => PlayerPrefs.GetInt(OnKey, 0) == 1;
            set => PlayerPrefs.SetInt(OnKey, value ? 1 : 0);
        }

        /// <summary>How wide the bite is, in 1/16".</summary>
        public static int Bite {
            get => PlayerPrefs.GetInt(BiteKey, 4);
            set => PlayerPrefs.SetInt(BiteKey, value);
        }

        private static GameObject eating;
        private static Frame frame;
        private static readonly HashSet<Vector2Int> cells = new();
        private static Vector2Int last;
        private static GameObject preview;
        private static Mesh previewMesh;
        private static int shown;

        public static void Stop() {
            eating = null;
            cells.Clear();
            shown = 0;
            if (preview != null) preview.SetActive(false);
        }

        // The part under the mouse and the bites' frame on it: its face, or the wall of the hole pointed at.
        private static bool Under(Camera camera, MouseCast cast, bool free, out GameObject part, out Frame found) {
            part = null;
            found = null;
            var ray = camera.ScreenPointToRay(MouseInput.Position);
            var hole = cast.overObj && cast.gameObject != null ? cast.gameObject.GetComponent<HoleCollider>() : null;
            Vector3 middle, axis;
            float thickness;
            if (hole != null && hole.transform.parent != null) {
                part = hole.transform.parent.gameObject;
                axis = hole.transform.localRotation * Vector3.forward;
                if (Vector3.Dot(part.transform.TransformDirection(axis), ray.direction) > 0f) axis = -axis;
                middle = hole.transform.localPosition;
                thickness = Mathf.Abs(hole.transform.localScale.z);
            }
            else {
                if (!Physics.Raycast(ray, out var hit, Mathf.Infinity, LayerMask.GetMask("Default"))) return false;
                part = FeaturePicker.PartOf(hit.collider.gameObject);
                if (part == null) return false;
                axis = part.transform.InverseTransformDirection(hit.normal).normalized;
                if (!CanNibble(part) || !PartDrilling.FaceWall(part, part.transform.InverseTransformPoint(hit.point), axis, out middle, out thickness)) return CanNibble(part) ? false : part != null;
            }
            if (!CanNibble(part)) return true;   // (a part, but no frame: it can't be nibbled)
            Vector3 InPlane(Vector3 v) => v - axis * Vector3.Dot(v, axis);
            var wallAt = middle;
            var nearest = PartDrilling.Holes(part).Where(h => Mathf.Abs(Vector3.Dot(h.transform.localRotation * Vector3.forward, axis)) > 0.98f
                                                              && Mathf.Abs(Vector3.Dot(h.transform.localPosition - wallAt, axis)) < thickness)
                .OrderBy(h => InPlane(h.transform.localPosition - wallAt).sqrMagnitude).FirstOrDefault();
            var right = InPlane(nearest != null ? nearest.transform.localRotation * Vector3.right : Mathf.Abs(axis.x) < 0.9f ? Vector3.right : Vector3.up);
            if (right.sqrMagnitude < 0.01f) right = InPlane(Vector3.forward);
            var origin = free ? middle : nearest != null ? middle + InPlane(nearest.transform.localPosition - middle) : middle - InPlane(middle);
            found = new Frame { origin = origin, axis = axis, right = right.normalized, thickness = thickness };
            return true;
        }

        // Which bite the mouse is at, on the wall's face: its lower corner in steps.
        private static bool CellAt(Camera camera, GameObject part, Frame f, out Vector2Int cell) {
            cell = default;
            var t = part.transform;
            var plane = new Plane(t.TransformDirection(f.axis), t.TransformPoint(f.origin + f.axis * f.thickness / 2f));
            var ray = camera.ScreenPointToRay(MouseInput.Position);
            if (!plane.Raycast(ray, out var far)) return false;
            var p = t.InverseTransformPoint(ray.GetPoint(far)) - f.origin;
            var n = Bite;
            cell = new Vector2Int(Mathf.RoundToInt(Vector3.Dot(p, f.right) / f.step - n / 2f), Mathf.RoundToInt(Vector3.Dot(p, f.Up) / f.step - n / 2f));
            return true;
        }

        private static void Eat(Vector2Int at) {
            for (var x = 0; x < Bite; x++)
                for (var y = 0; y < Bite; y++) cells.Add(at + new Vector2Int(x, y));
        }

        public static void Tick(MouseCast cast, FeedbackDisplay feedback, Material material) {
            var camera = Camera.main;
            if (camera == null) return;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (eating != null) {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame || MouseInput.RightButton.wasPressedThisFrame || eating.IsDeleted()) { Stop(); return; }
                if (CellAt(camera, eating, frame, out var now)) {
                    var steps = Mathf.Max(Mathf.Abs(now.x - last.x), Mathf.Abs(now.y - last.y));
                    if (steps < 400) {
                        for (var i = 0; i <= steps; i++) Eat(steps == 0 ? now : new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(last.x, now.x, i / (float)steps)), Mathf.RoundToInt(Mathf.Lerp(last.y, now.y, i / (float)steps))));
                        last = now;
                    }
                }
                Show(eating, frame, cells, material);
                Overlay.Begin();
                var size = new Vector2(cells.Max(c => c.x) - cells.Min(c => c.x) + 1, cells.Max(c => c.y) - cells.Min(c => c.y) + 1) * frame.step;
                Overlay.MouseText(Inch.Format(size.x) + " × " + Inch.Format(size.y) + " (let go to cut, Esc: cancel)", Color.white);
                if (!MouseInput.LeftButton.isPressed) Finish(feedback);
                return;
            }
            if (!MouseInput.withinScreen || MouseInput.overUI || !Under(camera, cast, keyboard != null && keyboard.shiftKey.isPressed, out var part, out var at)) {
                if (preview != null) preview.SetActive(false);
                return;
            }
            Overlay.Begin();
            if (at == null) {
                if (preview != null) preview.SetActive(false);
                Overlay.MouseText(PartBend.HasStraight(part) ? "Nibble it before it's bent" : "This part can't be nibbled", Theme.Warning);
                return;
            }
            if (!CellAt(camera, part, at, out var cell)) return;
            var one = new HashSet<Vector2Int>();
            for (var x = 0; x < Bite; x++) for (var y = 0; y < Bite; y++) one.Add(cell + new Vector2Int(x, y));
            shown = 0;
            Show(part, at, one, material);
            Overlay.MouseText("Hold and drag to nibble", Color.white);
            if (!MouseInput.LeftButton.wasPressedThisFrame) return;
            eating = part;
            frame = at;
            last = cell;
            cells.Clear();
            Eat(cell);
        }

        private static void Finish(FeedbackDisplay feedback) {
            var part = eating;
            var eaten = new HashSet<Vector2Int>(cells);
            var at = frame;
            Stop();
            Nibble(part, at, eaten, feedback);
        }

        /// <summary>Cuts a drag's cells, with undo. False (and says so) when they missed the part.</summary>
        public static bool Nibble(GameObject part, Frame at, HashSet<Vector2Int> eaten, FeedbackDisplay feedback = null) {
            DropMiddles(eaten);
            var bites = Rectangles(eaten);
            var before = new DrillElement(part);
            if (!Cut(part, at, bites)) {
                feedback?.Show("Nothing to nibble there", FeedbackDisplay.DisplayType.alert);
                return false;
            }
            Record(part.GetComponent<SavedObject>(), at, bites);
            StateSystem.AddElement(before);
            StateSystem.AddState(new State(new List<IElement> { new DrillElement(part) }));
            SelectionSystem.HoverSelector.Changes++;
            Audio.Sounds.Play(Audio.Sounds.Clack);
            return true;
        }

        // The bites, a little thicker than the wall, in the drill's red.
        private static void Show(GameObject part, Frame f, HashSet<Vector2Int> of, Material material) {
            if (preview == null) {
                previewMesh = new Mesh { name = "Nibble Preview" };
                preview = new GameObject("Nibble Preview", typeof(MeshFilter), typeof(MeshRenderer)) { layer = LayerMask.NameToLayer("Ignore Raycast") };
                preview.GetComponent<MeshFilter>().sharedMesh = previewMesh;
                preview.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            preview.SetActive(true);
            preview.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation);
            if (shown == of.Count) return;
            shown = of.Count;
            var points = new List<Vector3>();
            var triangles = new List<int>();
            var half = f.thickness / 2f + 0.01f;
            foreach (var b in Rectangles(of)) {
                var start = points.Count;
                foreach (var z in new[] { half, -half })
                    foreach (var (x, y) in new[] { (b.xMin, b.yMin), (b.xMax, b.yMin), (b.xMax, b.yMax), (b.xMin, b.yMax) }) points.Add(f.At(x, y) + f.axis * z);
                void Quad(int p, int q, int r, int s) => triangles.AddRange(new[] { start + p, start + q, start + r, start + p, start + r, start + s, start + p, start + r, start + q, start + p, start + s, start + r });
                Quad(0, 1, 2, 3);
                Quad(4, 5, 6, 7);
                Quad(0, 1, 5, 4);
                Quad(1, 2, 6, 5);
                Quad(2, 3, 7, 6);
                Quad(3, 0, 4, 7);
            }
            previewMesh.Clear();
            previewMesh.SetVertices(points);
            previewMesh.SetTriangles(triangles, 0);
            previewMesh.RecalculateNormals();
            previewMesh.RecalculateBounds();
        }
    }
}
