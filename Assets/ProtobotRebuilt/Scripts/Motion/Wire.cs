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
    //   through it); in a socket only the plug's back shows. VEX sells them 200, 300, 600, 900, 1200 and 1500 mm long, or
    //   crimped to any length from cable stock (custom).
    // - 3-wire cable: black, red and white wires bonded side by side; in a brain 3-wire port its housing goes all the
    //   way in (only the wires come out of the slot); at a sensor it's the sensor's own lead (no plug: a small boot).
    // - V5 battery cable (VEX's Power Cable Assortment 276-4817: 180, 300 and 500 mm, nothing longer): four black wires
    //   side by side with a black 4-pin latching housing on each end, the brain's power socket to the battery's.
    // A cable longer than its route (a stock length) has the extra folded into a flat hank and zip tied, as teams do.
    public class Wire : PneumaticTube {
        public WireKind kind;
        public static readonly List<Wire> Wires = new();

        /// <summary>The length chosen (mm): 0 = the shortest VEX length that reaches (auto), -1 = cut to the route
        /// (a custom crimped smart cable; 3-wire cables are always their route). Saved as "wirelen:mm".</summary>
        public int lengthMm;
        private string parsedLength;

        // ------------------------------------------------------------------ sizes

        // A V5 Smart Cable's flat 4-conductor cable, its edges round.
        public const float FlatWidth = 0.16f, FlatThick = 0.06f;
        public const float WireRadius = 0.024f;     // a 3-wire cable's wires
        public const float PowerRadius = 0.045f;    // a battery cable's wires

        /// <summary>A plug: its long side (along the socket's "up"), its short side, its length, how far it goes in.</summary>
        public struct PlugSize {
            public float width, height, length, inside;
            public float Out => length - inside;
        }

        public static PlugSize Plug(WireKind kind, bool inBrain = true) => kind switch {
            // (the brain's smart ports are 0.35" apart on its model: its plugs are drawn a little narrower so neighbours don't meet)
            WireKind.Smart => new PlugSize { width = inBrain ? 0.33f : 0.38f, height = 0.26f, length = 0.6f, inside = 0.44f },
            WireKind.Power => new PlugSize { width = 0.98f, height = 0.3f, length = 0.56f, inside = 0.44f },
            // all the way into a brain port; at a sensor there's no plug (its lead comes out of it)
            _ => new PlugSize { width = 0.31f, height = 0.15f, length = 0.56f, inside = 0.56f },
        };

        /// <summary>A port node's depth so the cable leaves straight out of the plug's back (BuildLine: depth / 2 + Lead).</summary>
        public static float PortDepth(WireKind kind) => 2f * (Plug(kind).Out + 0.06f - Lead);

        /// <summary>VEX's lengths (mm) for a cable of this kind (none for 3-wire: a sensor's lead and extensions).</summary>
        public static int[] Stock(WireKind kind) => kind switch {
            WireKind.Smart => new[] { 200, 300, 600, 900, 1200, 1500 },
            WireKind.Power => new[] { 180, 300, 500 },
            _ => new int[0],
        };

        public const float MmPerInch = 25.4f;

        /// <summary>The cable a route this long (inches, socket to socket) takes: a stock length (mm), -1 cut to it, or
        /// 0 when it's longer than VEX makes (only a custom smart cable reaches further).</summary>
        public static int LengthFor(WireKind kind, float route, int chosen) {
            if (kind == WireKind.ThreeWire || chosen < 0) return -1;
            var need = Needed(kind, route) * MmPerInch;
            if (chosen > 0) return chosen >= need - 1f ? chosen : 0;
            foreach (var mm in Stock(kind))
                if (mm >= need - 1f) return mm;
            return 0;
        }

        /// <summary>The cable a route takes, end to end (inches): the route between the sockets plus the plugs in them.</summary>
        public static float Needed(WireKind kind, float route) => route + 2f * Mathf.Min(0.3f, Plug(kind).inside);

        public static string LengthText(int mm) => mm + " mm (" + Inch.Format(Mathf.Round(mm / MmPerInch * 8f) / 8f) + ")";

        protected override float WeightNow => CableLength * WeightPerInch;
        public override float WeightPerInch => kind == WireKind.Smart ? 0.12f : kind == WireKind.Power ? 0.55f : 0.25f;
        public override string Title => TitleOf(kind);
        public static string TitleOf(WireKind kind) => kind == WireKind.Smart ? "V5 Smart Cable" : kind == WireKind.Power ? "V5 Battery Cable" : "3-wire cable";

        /// <summary>Its stock length now (mm), -1 cut to its route, 0 too long for any.</summary>
        public int CableMm => LengthFor(kind, Length, lengthMm);

        /// <summary>The cable's own length (inches): its stock length, or the route.</summary>
        public float CableLength => CableMm > 0 ? CableMm / MmPerInch : Needed(kind, Length);

        public override string Describe(float length) {
            var mm = LengthFor(kind, length, lengthMm);
            string text;
            if (kind == WireKind.ThreeWire) text = Inch.Format(Mathf.Round(length * 8f) / 8f) + " of 3-wire cable";
            else if (mm > 0) {
                var extra = mm / MmPerInch - Needed(kind, length);
                text = TitleOf(kind) + ", " + LengthText(mm) + (extra > FoldFrom ? " · " + Inch.Format(Mathf.Round(extra * 8f) / 8f) + " folded and zip tied" : "");
            }
            else if (mm < 0) text = "Custom " + TitleOf(kind).Replace("V5 ", "").ToLowerInvariant() + ", crimped to " + Inch.Format(Mathf.Round(Needed(kind, length) * 8f) / 8f);
            else text = kind == WireKind.Power ? "Too long for a battery cable (500 mm at most)" : "Longer than VEX's longest (1500 mm): make it custom";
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

        private void Update() {
            var token = Dynamics.Token(gameObject, "wirelen");
            if (token == parsedLength) return;
            parsedLength = token;
            lengthMm = token != null && int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var mm) ? mm : 0;
            Refresh(true);
        }

        /// <summary>Sets its length choice (0 auto, -1 custom, or mm) and saves it.</summary>
        public void SetLength(int mm) {
            lengthMm = mm;
            parsedLength = mm == 0 ? null : mm.ToString(CultureInfo.InvariantCulture);
            Dynamics.SetToken(gameObject, "wirelen", parsedLength);
            Refresh(true);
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
            // the extra length of a stock cable (its route now: in the simulation parts move)
            var mm = CableMm;
            var extra = mm > 0 ? mm / MmPerInch - Needed(kind, Strands.Length(Line)) : 0f;
            BuildMesh(mesh, Line, kind, origin, start, startOut, startUp, end, endOut, endUp, InBrain(0), InBrain(nodes.Count - 1), extra);
            AppendTies(mesh, origin);   // V2: zip ties
            if (!Sandbox.Running && TryGetComponent(out Parts_List.PartName partName)) {
                partName.name = kind == WireKind.ThreeWire ? "3-Wire Cable" : TitleOf(kind) + (mm > 0 ? " (" + mm + " mm)" : mm < 0 ? " (custom)" : " (too long)");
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

        /// <summary>Extra cable shorter than this isn't folded (it's taken up along the route).</summary>
        public const float FoldFrom = 1.25f;

        // Sub-meshes (Materials gives each its material).
        private const int Cable = 0, Body = 1, Gold = 2, Red = 3, Green = 4, Yellow = 5;   // (a smart cable's; 3-wire: 2 red, 3 white)

        /// <summary>The cable along a line (world points, the mesh relative to origin) with a plug in each socket given
        /// (its mouth, the way out of it, its long side) and `extra` inches folded into a tied hank: the cable itself and
        /// the routing tool's preview.</summary>
        public static void BuildMesh(Mesh mesh, List<Vector3> world, WireKind kind, Vector3 origin, Vector3? start, Vector3 startOut, Vector3 startUp,
                                     Vector3? end, Vector3 endOut, Vector3 endUp, bool startInBrain = false, bool endInBrain = false, float extra = 0f) {
            mesh.Clear();
            if (world.Count < 2) return;
            var subs = new List<int>[kind == WireKind.Smart ? 6 : kind == WireKind.ThreeWire ? 4 : 2];
            for (var i = 0; i < subs.Length; i++) subs[i] = new List<int>();
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var line = world.Select(p => p - origin).ToList();
            // The cable starts at the plug's back (a 3-wire cable at a brain port or a sensor: at the mouth itself).
            float Cut(bool inBrain) => kind == WireKind.ThreeWire ? 0f : Plug(kind).Out - 0.03f;
            if (start != null) line = Trim(line, true, Cut(startInBrain));
            if (end != null) line = Trim(line, false, Cut(endInBrain));
            var up0 = start != null ? startUp : Vector3.zero;
            // the cable's own section along the line, its extra folded in
            var gap = kind == WireKind.Smart ? FlatThick * 1.12f : kind == WireKind.Power ? PowerRadius * 2.2f : WireRadius * 2.2f;
            (Vector3 center, Vector3 along, Vector3 side, Vector3 across, float height)? hank = null;
            if (extra > FoldFrom && kind != WireKind.ThreeWire) line = Fold(line, up0, extra, gap, out hank);
            var sides = Sides(line, up0);
            if (kind == WireKind.Smart) Flat(line, sides, FlatWidth, FlatThick, vertices, normals, subs[Cable]);
            else {
                // Round wires bonded side by side: 3-wire (black, red, white) or the battery cable's four black ones.
                var count = kind == WireKind.Power ? 4 : 3;
                var r = kind == WireKind.Power ? PowerRadius : WireRadius;
                for (var w = 0; w < count; w++) {
                    var shifted = new List<Vector3>();
                    for (var i = 0; i < line.Count; i++) shifted.Add(line[i] + sides[i] * ((w - (count - 1) / 2f) * r * 1.86f));
                    var sub = kind == WireKind.Power || w == 0 ? Cable : w == 1 ? 2 : 3;   // (3-wire: black, red, white)
                    Strands.Tube(shifted, false, r, 10, vertices, normals, subs[sub]);
                }
            }
            if (hank is { } h) {
                // the zip tie round the hank's middle
                var width = kind == WireKind.Smart ? FlatWidth : PowerRadius * 2f * 4f * 0.93f;
                var posts = new List<(Vector3, Vector3, float, bool)>();
                foreach (var (a, b) in new[] { (1f, 1f), (1f, -1f), (-1f, -1f), (-1f, 1f) })
                    posts.Add((h.center + h.side * (a * width / 2f) + h.across * (b * h.height / 2f), Vector3.zero, 0.006f, false));
                var tie = ZipTie.ShapeOf(posts, ZipTieKind.All[0], 0f, h.along, h.center + h.across * h.height);
                if (tie.Valid) {
                    var tieMesh = new Mesh();
                    ZipTie.BuildMesh(tieMesh, tie, ZipTieKind.All[0], Vector3.zero);
                    var at = vertices.Count;
                    vertices.AddRange(tieMesh.vertices);
                    normals.AddRange(tieMesh.normals);
                    subs[Cable].AddRange(tieMesh.triangles.Select(t => t + at));
                    Object.Destroy(tieMesh);
                }
            }
            if (start != null) PlugMesh(kind, start.Value - origin, startOut, startUp, startInBrain, vertices, normals, subs);
            if (end != null) PlugMesh(kind, end.Value - origin, endOut, endUp, endInBrain, vertices, normals, subs);
            mesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = subs.Length;
            for (var i = 0; i < subs.Length; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateBounds();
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

        // ------------------------------------------------------------------ the extra length, folded

        /// <summary>V2 (build 116): `extra` inches of cable folded back and forth into a flat hank on the longest
        /// straight run (folds stacked on the cable's flat side, each about 2" long), the cable leaving the far end of
        /// the hank and dropping back onto its route. hank: its middle, along it, its width and stacking ways, its height.</summary>
        private static List<Vector3> Fold(List<Vector3> line, Vector3 up0, float extra, float gap,
                                          out (Vector3 center, Vector3 along, Vector3 side, Vector3 across, float height)? hank) {
            hank = null;
            var n = line.Count;
            if (n < 2) return line;
            var dist = new float[n];
            for (var i = 1; i < n; i++) dist[i] = dist[i - 1] + Vector3.Distance(line[i - 1], line[i]);
            var total = dist[n - 1];
            // the longest straight run, clear of the plugs
            int bestFrom = 0, bestTo = n - 1;
            var bestRun = -1f;
            var from = 0;
            for (var i = 1; i < n; i++) {
                var straight = i + 1 < n && Vector3.Angle(line[i] - line[i - 1], line[i + 1] - line[i]) < 2f;
                if (straight) continue;
                var run = dist[i] - dist[from];
                if (run > bestRun) {
                    bestRun = run;
                    bestFrom = from;
                    bestTo = i;
                }
                from = i;
            }
            var a0 = Mathf.Min(dist[bestFrom] + 0.4f, total / 2f);
            var a1 = Mathf.Max(dist[bestTo] - 0.4f, total / 2f);
            var room = Mathf.Max(0.6f, a1 - a0);
            var ramp = Mathf.Min(0.35f, room * 0.2f);
            var f = Mathf.Clamp(room - ramp, 0.6f, 2.25f);
            var passes = Mathf.Max(1, Mathf.CeilToInt(extra / (2f * f)));
            if (passes > 10) passes = 10;
            f = Mathf.Max(0.5f, extra / (2f * passes));
            var startAt = Mathf.Clamp((a0 + a1) / 2f - (f + ramp) / 2f, 0.05f, Mathf.Max(0.05f, total - f - ramp - 0.05f));
            Vector3 PointAt(float s, out Vector3 tangent) {
                var k = 1;
                while (k < n - 1 && dist[k] < s) k++;
                var seg = Mathf.Max(1e-6f, dist[k] - dist[k - 1]);
                tangent = (line[k] - line[k - 1]).normalized;
                return Vector3.Lerp(line[k - 1], line[k], Mathf.Clamp01((s - dist[k - 1]) / seg));
            }
            var s0 = PointAt(startAt, out var t);
            var sides = Sides(line, up0);
            var near = 0;
            for (var i = 1; i < n; i++) if (dist[i] <= startAt) near = i;
            var side = Vector3.ProjectOnPlane(sides[near], t).normalized;
            var across = Vector3.Cross(t, side).normalized;
            // stack away from the robot: up when it can, else the way the cable's flat side faces
            if (Vector3.Dot(across, Vector3.up) < -0.2f) across = -across;
            var e0 = s0 + t * f;
            var result = new List<Vector3>();
            for (var i = 0; i < n && dist[i] < startAt; i++) result.Add(line[i]);
            result.Add(s0);
            var r = gap / 2f;
            const int Turn = 5;
            var layer = 0;
            for (var pass = 0; pass <= 2 * passes; pass++) {
                var forward = pass % 2 == 0;
                var a = (forward ? s0 : e0) + across * (layer * gap);
                var b = (forward ? e0 : s0) + across * (layer * gap);
                result.Add(a);
                result.Add(b);
                if (pass == 2 * passes) break;
                // the fold: a tight half turn up to the next layer
                var center = b + across * r;
                var way = forward ? t : -t;
                for (var k = 1; k < Turn; k++) {
                    var phi = -Mathf.PI / 2f + Mathf.PI * k / Turn;
                    result.Add(center + way * (r * Mathf.Cos(phi)) + across * (r * Mathf.Sin(phi)));
                }
                layer++;
            }
            // off the top of the hank and back down onto the route
            var after = startAt + f + ramp;
            var land = PointAt(after, out var landTangent);
            // (an S-curve: leaving the top along the hank, arriving along the route)
            var top = e0 + across * (layer * gap);
            var span = Vector3.Distance(top, land);
            for (var k = 1; k <= 6; k++) {
                var u = k / 6f;
                float h00 = 2 * u * u * u - 3 * u * u + 1, h10 = u * u * u - 2 * u * u + u, h01 = -2 * u * u * u + 3 * u * u, h11 = u * u * u - u * u;
                result.Add(top * h00 + t * (span * h10) + land * h01 + landTangent * (span * h11));
            }
            for (var i = 0; i < n; i++) if (dist[i] > after) result.Add(line[i]);
            for (var i = result.Count - 1; i > 0; i--) if ((result[i] - result[i - 1]).sqrMagnitude < 1e-10f) result.RemoveAt(i);
            hank = (s0 + t * (f / 2f) + across * (layer * gap / 2f), t, side, across, layer * gap + gap);
            return result;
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
        private static void PlugMesh(WireKind kind, Vector3 mouth, Vector3 outward, Vector3 up, bool inBrain, List<Vector3> v, List<Vector3> n, List<int>[] subs) {
            var size = Plug(kind, inBrain);
            var side = Vector3.Cross(up, outward).normalized;
            var front = mouth - outward * size.inside;
            var back = mouth + outward * size.Out;
            if (kind == WireKind.Smart) {
                // The clear 6P4C plug: its body, a narrower step at the back where the cable's jacket is crimped, the
                // latch on one face (a tab from the tip leaning back), four gold contacts in slots at the tip on the
                // other face, and the cable's four colored conductors running through it.
                RoundBox(front, back - outward * 0.07f, up, size.width, size.height, 0.03f, v, n, subs[Body]);
                RoundBox(back - outward * 0.07f, back, up, size.width * 0.82f, size.height * 0.78f, 0.03f, v, n, subs[Body]);
                var latchFrom = front + outward * 0.05f + side * (size.height / 2f);
                var latchTo = back - outward * 0.12f + side * (size.height / 2f + 0.075f);
                RoundBox(latchFrom, latchTo, up, size.width * 0.42f, 0.035f, 0.012f, v, n, subs[Body]);
                Box(latchTo - outward * 0.06f, latchTo + outward * 0.01f, up, size.width * 0.5f, 0.05f, v, n, subs[Body]);
                for (var k = 0; k < 4; k++) {
                    var u = (k - 1.5f) * 0.04f;
                    Box(front + outward * 0.012f - side * (size.height / 2f - 0.035f) + up * u, front + outward * 0.16f - side * (size.height / 2f - 0.035f) + up * u,
                        up, 0.016f, 0.05f, v, n, subs[Gold]);
                    // the conductors, from the contacts back to the cable
                    var color = k == 0 ? Cable : k == 1 ? Red : k == 2 ? Green : Yellow;
                    Box(front + outward * 0.16f + up * u, back - outward * 0.04f + up * u * 1.4f, up, 0.03f, 0.028f, v, n, subs[color]);
                }
            }
            else if (kind == WireKind.Power) {
                // The black 4-pin housing: its body, a raised latch ramp on one face, grip ribs at the back.
                RoundBox(front, back, up, size.width, size.height, 0.04f, v, n, subs[Body]);
                RoundBox(back - outward * 0.22f + side * (size.height / 2f + 0.025f), back - outward * 0.02f + side * (size.height / 2f + 0.025f),
                         up, size.width * 0.3f, 0.05f, 0.015f, v, n, subs[Body]);
                for (var k = -1; k <= 1; k += 2)
                    Box(back - outward * 0.12f - side * (size.height / 2f + 0.012f) + up * (k * size.width * 0.3f), back - outward * 0.02f - side * (size.height / 2f + 0.012f) + up * (k * size.width * 0.3f),
                        up, size.width * 0.22f, 0.025f, v, n, subs[Body]);
            }
            else if (inBrain) {
                // VEX's 3-pin housing, all the way into the brain's slot (only the wires come out of it).
                RoundBox(front, mouth - outward * 0.01f, up, size.width, size.height, 0.02f, v, n, subs[Body]);
            }
            else {
                // A sensor's own lead: it comes out of the sensor through a small molded boot.
                RoundBox(mouth - outward * 0.04f, mouth + outward * 0.1f, up, WireRadius * 2f * 3f * 0.93f + 0.03f, WireRadius * 2f + 0.03f, 0.02f, v, n, subs[Body]);
            }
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
            if (kind == WireKind.Power) return new[] { new Material(black), new Material(housing) };
            // V2: the colors as the real wire shows them in the app's light (about half their value), the housing a
            // little shinier than the wire's matte PVC.
            var red3 = ElasticPartGenerator.MaterialFor("Wire red", new Color(0.36f, 0.04f, 0.035f), 0.35f);
            var white = ElasticPartGenerator.MaterialFor("Wire white", new Color(0.41f, 0.41f, 0.4f), 0.35f);
            return new[] { new Material(black), new Material(housing), new Material(red3), new Material(white) };
        }

        private static Material clearTemplate;

        // Clear polycarbonate-like plastic (URP Lit, alpha blended), as the plugs are.
        private static Material ClearPlastic() {
            if (clearTemplate == null) {
                clearTemplate = new Material(ElasticPartGenerator.MaterialFor("Plug clear", new Color(0.78f, 0.8f, 0.82f, 0.4f), 0.85f)) { name = "Plug clear" };
                clearTemplate.SetFloat("_Surface", 1f);
                clearTemplate.SetFloat("_Blend", 0f);
                clearTemplate.SetOverrideTag("RenderType", "Transparent");
                clearTemplate.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                clearTemplate.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                clearTemplate.SetFloat("_ZWrite", 0f);
                clearTemplate.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                clearTemplate.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            return new Material(clearTemplate);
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
