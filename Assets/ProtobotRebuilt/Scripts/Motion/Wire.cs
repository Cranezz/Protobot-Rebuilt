using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Interface;
using UnityEngine;

namespace Protobot.Motion {
    // V2: wiring, routed like pneumatic tubing (it is one: same route, points, bending, editing, saving): from a port on
    // a device or the brain (TubeNode.Port: its mouth and the way out) through points and holes to another port. A
    // device wired to a brain port takes that port's number (WirePorts.BrainPortOf: "Motor 11"). Parts "WIRE-V5",
    // "WIRE-3W", "WIRE-PW".
    // V2 (build 116, remade from VEX's product pictures):
    // - V5 Smart Cable: flat 4-conductor modular cable (4.1 x 1.5 mm) with a clear 6P4C RJ-style plug on each end (9.65 mm
    //   wide, 6.6 mm deep, its latch on one face, four gold contacts at its tip and the four colored conductors showing
    //   through it); in a socket only the plug's back shows. Teams crimp them to any length from VEX's cable stock, so a
    //   cable is as long as its route (V2, build 117: no stock lengths).
    // - 3-wire cable: black, red and white wires bonded side by side; in a brain 3-wire port its housing goes all the
    //   way in (only the wires come out of the slot); at a sensor it's the sensor's own lead (no plug: a small boot).
    // - V5 battery cable (VEX's Power Cable Assortment 276-4817: 500 mm the longest): four black wires side by side with a
    //   black 4-pin latching housing on each end standing well out of the socket, the brain's power socket to the
    //   battery's. Past 500 mm the rest is drawn in see-through red (it can't be made).
    public class Wire : PneumaticTube {
        public WireKind kind;
        public static readonly List<Wire> Wires = new();

        // ------------------------------------------------------------------ sizes

        // A V5 Smart Cable's flat 4-conductor cable, its edges round.
        public const float FlatWidth = 0.28f, FlatThick = 0.08f;   // V2 (build 121): nearly as wide as the plug, as VEX's (it was 0.16")
        public const float WireRadius = 0.024f;     // a 3-wire cable's wires
        public const float PowerRadius = 0.045f;    // a battery cable's wires

        /// <summary>A plug: its long side (along the socket's "up"), its short side, its length, how far it goes in.</summary>
        public struct PlugSize {
            public float width, height, length, inside;
            public float Out => length - inside;
        }

        public static PlugSize Plug(WireKind kind, bool inBrain = true) => kind switch {
            // (V2, build 120: plugs fill their sockets: the brain model's openings, mapped along their 45 degree axis, are
            // 0.31" x 0.28"; a motor's or V5 sensor's socket is 0.441" x 0.315")
            // (V2, polish: VEX's Smart Cable plugs are standard 4P4C (VEX Q&A): 7.6 mm x 6.6 mm x 13.3 mm, the same
            // plug at both ends; in a brain socket it goes 0.32" in, into a motor's or sensor's 0.4")
            WireKind.Smart => inBrain ? new PlugSize { width = 0.3f, height = 0.26f, length = 0.52f, inside = 0.32f }
                                      : new PlugSize { width = 0.3f, height = 0.26f, length = 0.52f, inside = 0.4f },
            // (V2, build 118: a 1x4 receptacle housing like a Mini-Fit's, sized to the brain's and battery's headers: four
            // cavities 0.223" apart, their latch ramp beside the row; its square pegs go 0.2" into the cavities and its
            // front sits flush on the header's face, the body standing 0.55" out)
            WireKind.Power => new PlugSize { width = 0.94f, height = 0.3f, length = 0.75f, inside = 0.2f },
            // all the way into a brain port; at a sensor there's no plug (its lead comes out of it)
            _ => new PlugSize { width = 0.31f, height = 0.15f, length = 0.56f, inside = 0.56f },
        };

        /// <summary>A port node's depth so the cable leaves straight out of the plug's back (BuildLine: depth / 2 + Lead).</summary>
        public static float PortDepth(WireKind kind) => 2f * (Plug(kind).Out + 0.06f - Lead);

        public const float MmPerInch = 25.4f;

        /// <summary>The cable a route takes, end to end (inches): the route between the sockets plus the plugs in them.</summary>
        public static float Needed(WireKind kind, float route) => route + 2f * Mathf.Min(0.3f, Plug(kind).inside);

        /// <summary>V2 (build 117): the longest battery cable VEX makes (its Power Cable Assortment: 180, 300, 500 mm).</summary>
        public const int BatteryMaxMm = 500;

        /// <summary>The longest route (socket to socket, inches) a cable of this kind can take: only battery cables have one.</summary>
        public static float MaxRoute(WireKind kind) => kind == WireKind.Power ? BatteryMaxMm / MmPerInch - 2f * Mathf.Min(0.3f, Plug(kind).inside) : float.PositiveInfinity;

        public static string LengthText(float inches) => Inch.Format(Mathf.Round(inches * 8f) / 8f) + " (" + Mathf.RoundToInt(inches * MmPerInch) + " mm)";

        /// <summary>A battery cable longer than VEX makes.</summary>
        public bool TooLong => Length > MaxRoute(kind) + 0.01f;

        protected override float WeightNow => CableLength * WeightPerInch;
        public override float WeightPerInch => kind == WireKind.Smart ? 0.12f : kind == WireKind.Power ? 0.55f : 0.25f;
        public override string Title => TitleOf(kind);
        public static string TitleOf(WireKind kind) => kind == WireKind.Smart ? "V5 Smart Cable" : kind == WireKind.Power ? "V5 Battery Cable" : "3-wire cable";

        /// <summary>The cable's own length (inches): its route plus the plugs.</summary>
        public float CableLength => Needed(kind, Length);

        public override string Describe(float length) {
            string text;
            if (kind == WireKind.ThreeWire) text = Inch.Format(Mathf.Round(length * 8f) / 8f) + " of 3-wire cable";
            else if (kind == WireKind.Power && length > MaxRoute(kind) + 0.01f)
                text = "Too long for a battery cable: " + Inch.Format(Mathf.Round((length - MaxRoute(kind)) * 8f) / 8f) + " past VEX's longest (" + BatteryMaxMm + " mm)";
            else text = TitleOf(kind) + ", " + LengthText(Needed(kind, length));
            var ends = new[] { nodes.FirstOrDefault(), nodes.LastOrDefault() }.Where(n => n != null && n.kind == TubeNode.Port && n.part != null)
                .Select(n => EndName(n)).ToList();
            return ends.Count == 2 ? text + "\n" + ends[0] + " to " + ends[1] : text;
        }

        private string EndName(TubeNode n) {
            var port = WirePorts.Near(n.part, n.Position(transform), 0.2f);
            var name = WirePorts.IsBrain(n.part) ? "the brain" : n.part.TryGetComponent(out MotorDrive motor) ? motor.Label : PartLabels.Short(n.part);
            return port != null && port.brain ? name + " " + port.label.Replace("Port ", "port ") : name;
        }

        protected override void Awake() {
            base.Awake();
            Wires.Add(this);
        }

        protected override void OnDestroy() {
            Wires.Remove(this);
            base.OnDestroy();
        }

        // ------------------------------------------------------------------ drawing

        protected override void Draw(bool clicks = true) {
            mesh.Clear();
            if (clicks) hitMesh.Clear();
            if (Line.Count < 2) {
                hit.sharedMesh = null;
                return;
            }
            var origin = transform.position;
            var start = End(0, out var startOut, out var startUp);
            Vector3 endOut = default, endUp = default;
            var end = nodes.Count > 1 ? End(nodes.Count - 1, out endOut, out endUp) : null;
            BuildMesh(mesh, Line, kind, origin, start, startOut, startUp, end, endOut, endUp, InBrain(0), InBrain(nodes.Count - 1));
            AppendTies(mesh, origin);   // V2: zip ties
            if (!Sandbox.Running && TryGetComponent(out Parts_List.PartName partName)) {
                partName.name = kind == WireKind.ThreeWire ? "3-Wire Cable" : TitleOf(kind) + (TooLong ? " (too long)" : "");
                partName.weightInGrams = CableLength * WeightPerInch;
            }
            if (!clicks) return;
            var hv = new List<Vector3>();
            var hn = new List<Vector3>();
            var ht = new List<int>();
            Strands.Tube(Line.Select(p => p - origin).ToList(), false, 0.11f, 6, hv, hn, ht);
            hitMesh.SetVertices(hv);
            hitMesh.SetNormals(hn);
            hitMesh.SetTriangles(ht, 0);
            hitMesh.RecalculateBounds();
            hit.sharedMesh = null;
            hit.sharedMesh = hitMesh;
        }

        // Sub-meshes (Materials gives each its material).
        private const int Cable = 0, Body = 1, Gold = 2, Red = 3, Green = 4, Yellow = 5;   // (a smart cable's; 3-wire: 2 red, 3 white; power: 2 too long)
        private const int Over = 2;   // a battery cable's length past BatteryMaxMm

        /// <summary>The cable along a line (world points, the mesh relative to origin) with a plug in each socket given
        /// (its mouth, the way out of it, its long side): the cable itself and the routing tool's preview. A battery cable
        /// longer than VEX makes is drawn normally up to the longest one and in see-through red past it (with its far plug).</summary>
        public static void BuildMesh(Mesh mesh, List<Vector3> world, WireKind kind, Vector3 origin, Vector3? start, Vector3 startOut, Vector3 startUp,
                                     Vector3? end, Vector3 endOut, Vector3 endUp, bool startInBrain = false, bool endInBrain = false) {
            mesh.Clear();
            if (world.Count < 2) return;
            var subs = new List<int>[kind == WireKind.Smart ? 6 : kind == WireKind.ThreeWire ? 4 : 3];
            for (var i = 0; i < subs.Length; i++) subs[i] = new List<int>();
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var line = world.Select(p => p - origin).ToList();
            // The cable starts at the plug's back (a 3-wire cable at a brain port or a sensor: at the mouth itself).
            float Cut(bool inBrain) => kind == WireKind.ThreeWire ? 0f : Plug(kind, inBrain).Out - 0.03f;
            var cutStart = start != null ? Cut(startInBrain) : 0f;
            if (start != null) line = Trim(line, true, cutStart);
            if (end != null) line = Trim(line, false, Cut(endInBrain));
            var up0 = start != null ? startUp : Vector3.zero;
            if (kind == WireKind.Power) line = Densify(line, FanLength + 0.1f, 0.05f);   // (points near the ends for the fan)
            line = Densify(line, float.MaxValue, 0.25f);   // V2 (build 121): points all along it, so its twist is smooth
            var sides = Sides(line, up0);
            if (end != null) TwistTo(line, sides, endUp);   // V2 (build 121): meet the far plug square too
            // V2 (build 117): a battery cable past VEX's longest: the rest in see-through red
            var over = kind == WireKind.Power && Strands.Length(world) > MaxRoute(kind) + 0.01f;
            if (kind == WireKind.Smart) Flat(line, sides, FlatWidth, FlatThick, vertices, normals, subs[Cable]);
            else if (over) {
                var (ok, okSides, past, pastSides) = SplitAt(line, sides, MaxRoute(kind) - cutStart);
                var total = Strands.Length(line);
                Round(kind, ok, okSides, vertices, normals, subs, Cable, 0f, total, start != null, end != null);
                Round(kind, past, pastSides, vertices, normals, subs, Over, MaxRoute(kind) - cutStart, total, start != null, end != null);
            }
            else Round(kind, line, sides, vertices, normals, subs, Cable, 0f, Strands.Length(line), start != null, end != null);
            if (start != null) PlugMesh(kind, start.Value - origin, startOut, startUp, startInBrain, vertices, normals, subs);
            if (end != null) PlugMesh(kind, end.Value - origin, endOut, endUp, endInBrain, vertices, normals, subs, over);
            mesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = subs.Length;
            for (var i = 0; i < subs.Length; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateBounds();
        }

        // Round wires bonded side by side: 3-wire (black, red, white) or the battery cable's four black ones (or all in
        // `sub` for the red past a battery cable's longest).
        // V2 (build 118): a battery cable's four wires are separate (not bonded): they leave the housing at its cavities'
        // spacing and close up into a loose flat bundle over FanLength, as VEX's do. from/total: where this piece of the
        // line starts along the whole line and the whole line's length (a piece past the longest is drawn on its own).
        private static void Round(WireKind kind, List<Vector3> line, List<Vector3> sides, List<Vector3> vertices, List<Vector3> normals, List<int>[] subs, int sub,
                                  float from, float total, bool startPlug, bool endPlug) {
            if (line.Count < 2) return;
            var count = kind == WireKind.Power ? 4 : 3;
            var r = kind == WireKind.Power ? PowerRadius : WireRadius;
            var along = new float[line.Count];
            for (var i = 1; i < line.Count; i++) along[i] = along[i - 1] + Vector3.Distance(line[i - 1], line[i]);
            float Spacing(int i) {
                if (kind != WireKind.Power) return r * 1.86f;
                var d = from + along[i];
                var near = Mathf.Min(startPlug ? d : 99f, endPlug ? total - d : 99f);
                var t = Mathf.Clamp01(near / FanLength);
                return Mathf.Lerp(PowerPitch, r * 2.2f, t * t * (3f - 2f * t));
            }
            for (var w = 0; w < count; w++) {
                var shifted = new List<Vector3>();
                for (var i = 0; i < line.Count; i++) shifted.Add(line[i] + sides[i] * ((w - (count - 1) / 2f) * Spacing(i)));
                var into = sub != Cable || kind == WireKind.Power || w == 0 ? sub : w == 1 ? 2 : 3;   // (3-wire: black, red, white)
                Strands.Tube(shifted, false, r, 10, vertices, normals, subs[into]);
            }
        }

        /// <summary>V2 (build 118): the battery header's cavities apart, and how far from a plug its wires close up.</summary>
        public const float PowerPitch = 0.223f, FanLength = 0.7f;

        // The line with points every `step` within `reach` of either end (straight runs have only their ends).
        private static List<Vector3> Densify(List<Vector3> line, float reach, float step) {
            if (line.Count < 2) return line;
            var total = Strands.Length(line);
            var result = new List<Vector3> { line[0] };
            var gone = 0f;
            for (var i = 1; i < line.Count; i++) {
                var seg = Vector3.Distance(line[i - 1], line[i]);
                var steps = Mathf.CeilToInt(seg / step);
                for (var k = 1; k < steps; k++) {
                    var at = gone + seg * k / steps;
                    if (at < reach || at > total - reach) result.Add(Vector3.Lerp(line[i - 1], line[i], (float)k / steps));
                }
                result.Add(line[i]);
                gone += seg;
            }
            return result;
        }

        // A line (and its sides) cut in two `at` inches along it.
        private static (List<Vector3>, List<Vector3>, List<Vector3>, List<Vector3>) SplitAt(List<Vector3> line, List<Vector3> sides, float at) {
            var a = new List<Vector3> { line[0] };
            var aSides = new List<Vector3> { sides[0] };
            var b = new List<Vector3>();
            var bSides = new List<Vector3>();
            var gone = 0f;
            for (var i = 1; i < line.Count; i++) {
                var seg = Vector3.Distance(line[i - 1], line[i]);
                if (b.Count == 0 && gone + seg >= at) {
                    var t = seg > 1e-6f ? Mathf.Clamp01((at - gone) / seg) : 0f;
                    var mid = Vector3.Lerp(line[i - 1], line[i], t);
                    var side = Vector3.Slerp(sides[i - 1], sides[i], t);
                    a.Add(mid);
                    aSides.Add(side);
                    b.Add(mid);
                    bSides.Add(side);
                }
                if (b.Count == 0) {
                    a.Add(line[i]);
                    aSides.Add(sides[i]);
                }
                else {
                    b.Add(line[i]);
                    bSides.Add(sides[i]);
                }
                gone += seg;
            }
            return (a, aSides, b, bSides);
        }

        // V2 (build 117): a cable end in a brain port sits on the port as measured now (the smart ports moved 0.1" in build
        // 117: older cables' ends follow).
        protected override void Loaded() {
            foreach (var node in nodes) {
                if (node.kind != TubeNode.Port || node.part == null || !WirePorts.IsBrain(node.part)) continue;
                var port = WirePorts.Of(node.part).Where(q => q.kind == kind).OrderBy(q => (q.local - node.local).sqrMagnitude).FirstOrDefault();
                if (port == null || (port.local - node.local).sqrMagnitude > 0.25f * 0.25f) continue;
                node.local = port.local;
                node.dirLocal = port.outLocal;
            }
        }

        // V2: whether a node is plugged into the brain.
        private bool InBrain(int index) => index >= 0 && index < nodes.Count && nodes[index].kind == TubeNode.Port && WirePorts.IsBrain(nodes[index].part);

        // A plugged end: its socket mouth (world), the way out and its long side.
        private Vector3? End(int index, out Vector3 outward, out Vector3 up) {
            outward = up = Vector3.zero;
            if (index < 0 || index >= nodes.Count || nodes[index].kind != TubeNode.Port) return null;
            var (p, d, _, _) = World(nodes[index]);
            outward = d.sqrMagnitude > 1e-6f ? d : Vector3.up;
            var port = nodes[index].part != null ? WirePorts.Near(nodes[index].part, nodes[index].Position(transform), 0.2f) : null;
            up = port != null ? port.Up : Vector3.zero;
            if (port != null && Sandbox.Running) up = Sandbox.SimDirection(nodes[index].part, up);
            up = Vector3.ProjectOnPlane(up.sqrMagnitude > 1e-6f ? up : Mathf.Abs(outward.y) < 0.9f ? Vector3.up : Vector3.forward, outward);
            if (up.sqrMagnitude < 1e-6f) up = Vector3.ProjectOnPlane(Vector3.right, outward);
            up.Normalize();
            return p;
        }

        // The line without its first (or last) stretch (inside the plug).
        private static List<Vector3> Trim(List<Vector3> line, bool atStart, float length) {
            if (length <= 0f) return line;
            var list = atStart ? line : Enumerable.Reverse(line).ToList();
            var left = length;
            var i = 0;
            while (i + 1 < list.Count) {
                var seg = Vector3.Distance(list[i], list[i + 1]);
                if (seg > left) break;
                left -= seg;
                i++;
            }
            var result = new List<Vector3>();
            if (i + 1 < list.Count) result.Add(Vector3.Lerp(list[i], list[i + 1], left / Mathf.Max(1e-6f, Vector3.Distance(list[i], list[i + 1]))));
            for (var k = i + 1; k < list.Count; k++) result.Add(list[k]);
            if (result.Count < 2) result = list.Skip(list.Count - 2).ToList();
            if (!atStart) result.Reverse();
            return result;
        }

        /// <summary>V2 (build 121): turns the cable's sideways directions a little more at each point along it (the most
        /// at its far end) so it arrives with its width along the far plug's long side, as a flat cable twists between two
        /// plugs (half a turn either way is the same for a symmetric cable: the smaller twist is taken).</summary>
        private static void TwistTo(List<Vector3> line, List<Vector3> sides, Vector3 endUp) {
            var n = line.Count;
            if (n < 2 || endUp.sqrMagnitude < 1e-8f) return;
            var lastTangent = Strands.Tangent(line, n - 1, false);
            var want = Vector3.ProjectOnPlane(endUp, lastTangent);
            if (want.sqrMagnitude < 1e-8f) return;
            var angle = Vector3.SignedAngle(sides[n - 1], want.normalized, lastTangent);
            if (angle > 90f) angle -= 180f;
            else if (angle < -90f) angle += 180f;
            if (Mathf.Abs(angle) < 0.5f) return;
            var along = new float[n];
            for (var i = 1; i < n; i++) along[i] = along[i - 1] + Vector3.Distance(line[i - 1], line[i]);
            var total = Mathf.Max(1e-5f, along[n - 1]);
            for (var i = 1; i < n; i++)
                sides[i] = Quaternion.AngleAxis(angle * along[i] / total, Strands.Tangent(line, i, false)) * sides[i];
        }

        // The cable's sideways direction along its line, carried smoothly from its first end's plug.
        private static List<Vector3> Sides(IList<Vector3> line, Vector3 up0) {
            var sides = new List<Vector3>();
            var side = Vector3.zero;
            for (var i = 0; i < line.Count; i++) {
                var t = Strands.Tangent(line, i, false);
                if (i == 0) side = up0.sqrMagnitude > 1e-6f ? up0 : Vector3.Cross(t, Mathf.Abs(t.y) < 0.9f ? Vector3.up : Vector3.right);
                side = Vector3.ProjectOnPlane(side, t);
                if (side.sqrMagnitude < 1e-8f) side = Vector3.Cross(t, Vector3.up);
                side.Normalize();
                sides.Add(side);
            }
            return sides;
        }

        // ------------------------------------------------------------------ the cable and its plugs

        // A flat cable: width along its side, thickness across, its two edges round (a stadium-shaped section).
        private static void Flat(IList<Vector3> line, List<Vector3> sides, float width, float thick, List<Vector3> v, List<Vector3> n, List<int> t) {
            if (line.Count < 2) return;
            var r = thick / 2f;
            var half = width / 2f - r;
            var profile = new List<(Vector2 p, Vector2 normal)>();
            const int Arc = 5;
            for (var k = 0; k <= Arc; k++) {
                var a = -Mathf.PI / 2f + Mathf.PI * k / Arc;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                profile.Add((new Vector2(half, 0f) + dir * r, dir));
            }
            for (var k = 0; k <= Arc; k++) {
                var a = Mathf.PI / 2f + Mathf.PI * k / Arc;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                profile.Add((new Vector2(-half, 0f) + dir * r, dir));
            }
            var ring = profile.Count;
            var start = v.Count;
            for (var i = 0; i < line.Count; i++) {
                var tan = Strands.Tangent(line, i, false);
                var s0 = sides[i];
                var across = Vector3.Cross(tan, s0).normalized;
                foreach (var (p, normal) in profile) {
                    v.Add(line[i] + s0 * p.x + across * p.y);
                    n.Add((s0 * normal.x + across * normal.y).normalized);
                }
            }
            for (var i = 0; i + 1 < line.Count; i++)
                for (var k = 0; k < ring; k++) {
                    var a = start + i * ring + k;
                    var b = start + i * ring + (k + 1) % ring;
                    var c = a + ring;
                    var d = b + ring;
                    t.AddRange(new[] { a, b, c, b, d, c });
                }
            // the cut ends, flat
            foreach (var end in new[] { 0, line.Count - 1 }) {
                var tan = Strands.Tangent(line, end, false) * (end == 0 ? -1f : 1f);
                var first = v.Count;
                for (var k = 0; k < ring; k++) {
                    v.Add(v[start + end * ring + k]);
                    n.Add(tan);
                }
                for (var k = 1; k + 1 < ring; k++) Facing(v, t, first, first + k, first + k + 1, tan);
            }
        }

        private static void Facing(List<Vector3> v, List<int> t, int a, int b, int c, Vector3 normal) {
            if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), normal) >= 0f) t.AddRange(new[] { a, b, c });
            else t.AddRange(new[] { a, c, b });
        }

        // A box between two points along an axis (axis, up, side frame), faces outward.
        private static void Box(Vector3 from, Vector3 to, Vector3 up, float alongUp, float alongSide, List<Vector3> v, List<Vector3> n, List<int> t) {
            var axis = (to - from).normalized;
            var side = Vector3.Cross(up, axis).normalized;
            up = Vector3.Cross(axis, side).normalized;
            var hu = up * (alongUp / 2f);
            var hs = side * (alongSide / 2f);
            void Face(Vector3 normal, Vector3 a, Vector3 b, Vector3 c, Vector3 d) {
                var s = v.Count;
                v.AddRange(new[] { a, b, c, d });
                n.AddRange(new[] { normal, normal, normal, normal });
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0f) t.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
                else t.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
            }
            Vector3 P(Vector3 o, float u, float w) => o + hu * u + hs * w;
            Face(up, P(from, 1, -1), P(from, 1, 1), P(to, 1, 1), P(to, 1, -1));
            Face(-up, P(from, -1, -1), P(to, -1, -1), P(to, -1, 1), P(from, -1, 1));
            Face(side, P(from, -1, 1), P(to, -1, 1), P(to, 1, 1), P(from, 1, 1));
            Face(-side, P(from, -1, -1), P(from, 1, -1), P(to, 1, -1), P(to, -1, -1));
            Face(axis, P(to, -1, -1), P(to, 1, -1), P(to, 1, 1), P(to, -1, 1));
            Face(-axis, P(from, -1, -1), P(from, -1, 1), P(from, 1, 1), P(from, 1, -1));
        }

        // A box with its long edges (along the axis) rounded: a section of a rounded rectangle carried from one point to
        // another (plug bodies read as molded plastic, not blocks).
        private static void RoundBox(Vector3 from, Vector3 to, Vector3 up, float alongUp, float alongSide, float round, List<Vector3> v, List<Vector3> n, List<int> t) {
            var axis = (to - from).normalized;
            var side = Vector3.Cross(up, axis).normalized;
            up = Vector3.Cross(axis, side).normalized;
            var hu = alongUp / 2f;
            var hs = alongSide / 2f;
            round = Mathf.Min(round, Mathf.Min(hu, hs) * 0.9f);
            const int Per = 3;
            var section = new List<(Vector2 p, Vector2 normal)>();
            var corners = new[] { new Vector2(hu - round, hs - round), new Vector2(-hu + round, hs - round), new Vector2(-hu + round, -hs + round), new Vector2(hu - round, -hs + round) };
            for (var c = 0; c < 4; c++)
                for (var k = 0; k <= Per; k++) {
                    var a = (c * 90f + k * 90f / Per) * Mathf.Deg2Rad;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    section.Add((corners[c] + dir * round, dir));
                }
            var m = section.Count;
            var start = v.Count;
            foreach (var o in new[] { from, to })
                foreach (var (p, normal) in section) {
                    v.Add(o + up * p.x + side * p.y);
                    n.Add((up * normal.x + side * normal.y).normalized);
                }
            for (var k = 0; k < m; k++) {
                int a = start + k, b = start + (k + 1) % m, c = a + m, d = b + m;
                Facing(v, t, a, b, d, n[a] + n[b]);
                Facing(v, t, a, d, c, n[a] + n[b]);
            }
            foreach (var (o, normal, ring) in new[] { (from, -axis, 0), (to, axis, 1) }) {
                var first = v.Count;
                for (var k = 0; k < m; k++) {
                    v.Add(v[start + ring * m + k]);
                    n.Add(normal);
                }
                for (var k = 1; k + 1 < m; k++) Facing(v, t, first, first + k, first + k + 1, normal);
            }
        }

        // A plug in its socket: mouth = the socket's mouth, outward = out of the socket, up = the socket's long side.
        private static void PlugMesh(WireKind kind, Vector3 mouth, Vector3 outward, Vector3 up, bool inBrain, List<Vector3> v, List<Vector3> n, List<int>[] subs, bool over = false) {
            var size = Plug(kind, inBrain);
            var side = Vector3.Cross(up, outward).normalized;
            var front = mouth - outward * size.inside;
            var back = mouth + outward * size.Out;
            if (kind == WireKind.Smart) {
                // V2 (polish): a standard clear 4P4C plug (VEX's): the body, a slightly smaller rear where the flat cable
                // goes in (a strain-relief wedge pressed onto it), the latch lever rising from the tip on one face with
                // its catch shoulders, and on the other face four gold contact blades 0.04" apart between plastic ribs;
                // the cable's four colored conductors show through the clear body.
                var length = size.length;
                var w = size.width;
                var h = size.height / 2f;
                var step = front + outward * (length * 0.8f);
                RoundBox(front, step, up, w, size.height, 0.02f, v, n, subs[Body]);
                RoundBox(step, back, up, w * 0.93f, size.height * 0.86f, 0.025f, v, n, subs[Body]);
                // the latch: rooted at the tip, rising toward the cable; the catch shoulders near its root
                var root = front + outward * 0.03f + side * h;
                var tip = front + outward * (length * 0.66f) + side * (h + 0.075f);
                RoundBox(root, tip, up, w * 0.42f, 0.03f, 0.01f, v, n, subs[Body]);
                var shoulder = front + outward * 0.1f + side * (h + 0.012f);
                Box(shoulder - outward * 0.035f, shoulder + outward * 0.035f, up, w * 0.62f, 0.03f, v, n, subs[Body]);
                Box(tip - outward * 0.05f, tip + outward * 0.005f, up, w * 0.46f, 0.045f, v, n, subs[Body]);   // the thumb end
                // the strain-relief wedge on the contact face, pressed onto the cable
                var wedge = back - outward * 0.14f - side * (h * 0.86f);
                Box(wedge - outward * 0.06f, wedge + outward * 0.06f, up, w * 0.7f, 0.035f, v, n, subs[Body]);
                for (var c = 0; c < 4; c++) {
                    var u = (c - 1.5f) * 0.04f;
                    // the gold blade in its slot at the tip (its edge just inside the contact face)
                    Box(front + outward * 0.01f - side * (h - 0.025f) + up * u, front + outward * 0.15f - side * (h - 0.025f) + up * u,
                        up, 0.012f, 0.045f, v, n, subs[Gold]);
                    // the conductors, from the blades back to the cable
                    var color = c == 0 ? Cable : c == 1 ? Red : c == 2 ? Green : Yellow;
                    Box(front + outward * 0.15f + up * u, back - outward * 0.03f + up * u * 1.4f, up, 0.026f, 0.026f, v, n, subs[color]);
                }
                // the ribs between the blades (and outside the end ones)
                for (var r = 0; r < 5; r++) {
                    var u = (r - 2f) * 0.04f;
                    Box(front + outward * 0.005f - side * (h + 0.004f) + up * u, front + outward * 0.17f - side * (h + 0.004f) + up * u,
                        up, 0.014f, 0.012f, v, n, subs[Body]);
                }
            }
            else if (kind == WireKind.Power) {
                // V2 (build 118, from VEX's photos and the brain's and battery's headers as modelled): a black 1x4 receptacle
                // housing. Its four square pegs (one per contact) go into the header's cavities, its front face sits flush
                // on the header's face, and its body stands out square to that face. The latch is a flexible arm along the
                // side the header's ramp is on (`side`: the ramp is 0.19-0.29" from the row's middle, 0.08" proud), joined
                // to the housing at the back (a thumb press there) with a hook at its front end that drops over the ramp.
                // At the back each wire goes into its own cavity.
                var body = subs[over ? Over : Body];
                for (var c = 0; c < 4; c++) {
                    var at = up * ((c - 1.5f) * PowerPitch);
                    RoundBox(front + at, mouth + outward * 0.01f + at, up, 0.165f, 0.165f, 0.025f, v, n, body);
                }
                var h = size.height / 2f;
                RoundBox(mouth, back - outward * 0.05f, up, size.width, size.height, 0.03f, v, n, body);
                RoundBox(back - outward * 0.05f, back, up, size.width - 0.04f, size.height - 0.04f, 0.03f, v, n, body);   // (a small step at the back)
                // the latch: arm, the bridge at the back, the hook over the ramp, the thumb press with grip ribs
                var arm = side * (h + 0.06f);
                RoundBox(mouth + outward * 0.04f + arm, back - outward * 0.1f + arm, up, 0.26f, 0.04f, 0.012f, v, n, body);
                Box(back - outward * 0.22f + side * (h + 0.025f), back - outward * 0.1f + side * (h + 0.025f), up, 0.26f, 0.07f, v, n, body);
                Box(mouth + outward * 0.085f + side * (h + 0.04f), mouth + outward * 0.14f + side * (h + 0.04f), up, 0.26f, 0.1f, v, n, body);
                RoundBox(back - outward * 0.24f + side * (h + 0.1f), back - outward * 0.08f + side * (h + 0.1f), up, 0.3f, 0.06f, 0.02f, v, n, body);
                for (var k = 0; k < 3; k++)
                    Box(back - outward * (0.22f - k * 0.05f) + side * (h + 0.135f), back - outward * (0.2f - k * 0.05f) + side * (h + 0.135f), up, 0.28f, 0.015f, v, n, body);
                // the wires' cavities at the back (dark rings round each wire)
                for (var c = 0; c < 4; c++) {
                    var at = up * ((c - 1.5f) * PowerPitch);
                    RoundBox(back + at - outward * 0.01f, back + at + outward * 0.015f, up, 0.12f, 0.12f, 0.04f, v, n, subs[over ? Over : Cable]);
                }
            }
            else if (inBrain) {
                // VEX's 3-pin housing, all the way into the brain's slot (only the wires come out of it).
                RoundBox(front, mouth - outward * 0.01f, up, size.width, size.height, 0.02f, v, n, subs[Body]);
            }
            // (at a sensor: its own lead, straight out of it; build 116's molded boot read as a zip tie and is gone)
        }

        public static Material[] Materials(WireKind kind) {
            var black = ElasticPartGenerator.MaterialFor("Cable black", new Color(0.04f, 0.04f, 0.045f), 0.35f);
            if (kind == WireKind.Smart) {
                var clear = ClearPlastic();
                var gold = ElasticPartGenerator.MaterialFor("Contacts gold", new Color(0.62f, 0.5f, 0.2f), 0.75f);
                var red = ElasticPartGenerator.MaterialFor("Wire red", new Color(0.36f, 0.04f, 0.035f), 0.35f);
                var green = ElasticPartGenerator.MaterialFor("Wire green", new Color(0.05f, 0.3f, 0.08f), 0.35f);
                var yellow = ElasticPartGenerator.MaterialFor("Wire yellow", new Color(0.42f, 0.36f, 0.04f), 0.35f);
                return new[] { new Material(black), clear, new Material(gold), new Material(red), new Material(green), new Material(yellow) };
            }
            var housing = ElasticPartGenerator.MaterialFor("Housing black", new Color(0.035f, 0.035f, 0.04f), 0.5f);
            if (kind == WireKind.Power) return new[] { new Material(black), new Material(housing), Transparent("Cable too long", new Color(0.95f, 0.08f, 0.06f, 0.38f), 0.3f) };
            // V2: the colors as the real wire shows them in the app's light (about half their value), the housing a
            // little shinier than the wire's matte PVC.
            var red3 = ElasticPartGenerator.MaterialFor("Wire red", new Color(0.36f, 0.04f, 0.035f), 0.35f);
            var white = ElasticPartGenerator.MaterialFor("Wire white", new Color(0.41f, 0.41f, 0.4f), 0.35f);
            return new[] { new Material(black), new Material(housing), new Material(red3), new Material(white) };
        }

        // Clear plastic (URP Lit, alpha blended), as the plugs are. V2 (build 117): less see-through, a little milky, as
        // the real plug's thick clear plastic looks (at 0.4 it was barely there).
        private static Material ClearPlastic() => Transparent("Plug clear", new Color(0.4f, 0.43f, 0.46f, 0.84f), 0.9f);

        private static readonly Dictionary<string, Material> transparents = new();

        private static Material Transparent(string name, Color color, float smoothness) {
            if (!transparents.TryGetValue(name, out var template) || template == null) {
                template = new Material(ElasticPartGenerator.MaterialFor(name, color, smoothness)) { name = name };
                template.SetFloat("_Surface", 1f);
                template.SetFloat("_Blend", 0f);
                template.SetOverrideTag("RenderType", "Transparent");
                template.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                template.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                template.SetFloat("_ZWrite", 0f);
                template.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                template.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                transparents[name] = template;
            }
            return new Material(template);
        }
    }

    // "WIRE-V5" / "WIRE-3W" / "WIRE-PW": made at start-up like the tubing.
    public class WirePartGenerator : PartGenerator {
        public static PartType CreateType() {
            var obj = new GameObject("Wiring");
            obj.SetActive(false);
            Object.DontDestroyOnLoad(obj);
            var type = obj.AddComponent<PartType>();
            type.id = "WIRE";
            type.group = PartType.PartGroup.Motion;
            var generator = obj.AddComponent<WirePartGenerator>();
            generator.param1 = new Parameter { name = "Cable", value = "V5" };
            generator.param2 = new Parameter { name = "" };
            return type;
        }

        public override List<string> GetParam1Options() => new() { "V5", "3W", "PW" };
        public override List<string> GetParam2Options() => new();

        public static string Key(WireKind kind) => kind == WireKind.Smart ? "V5" : kind == WireKind.Power ? "PW" : "3W";

        private static Mesh empty;
        private static Mesh Empty => empty != null ? empty : empty = new Mesh { name = "Cable (routed)" };
        public override Mesh GetMesh() => Empty;

        public override GameObject Generate(Vector3 position, Quaternion rotation) {
            var kind = param1.value == "3W" ? WireKind.ThreeWire : param1.value == "PW" ? WireKind.Power : WireKind.Smart;
            var obj = new GameObject(kind == WireKind.Smart ? "V5 Smart Cable" : kind == WireKind.Power ? "V5 Battery Cable" : "3-Wire Cable");
            obj.SetActive(false);
            obj.transform.SetPositionAndRotation(position, Quaternion.identity);
            obj.AddComponent<MeshFilter>().sharedMesh = Empty;
            obj.AddComponent<MeshRenderer>().sharedMaterials = Wire.Materials(kind);
            var name = obj.AddComponent<Parts_List.PartName>();
            name.name = Wire.TitleOf(kind);
            name.weightInGrams = 1f;
            obj.AddComponent<Wire>().kind = kind;
            obj.SetActive(true);
            SetId(obj);
            return obj;
        }
    }
}
