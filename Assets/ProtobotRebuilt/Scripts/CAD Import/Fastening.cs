using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Protobot.Builds;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import, `Docs/CAD import concept.md`): mates worked out from the parts themselves. CAD files
    /// (STEP, glTF, 3MF, OBJ) carry no mates and teams often leave screws out of their CAD, so after the parts are placed:
    /// holes that line up and touch (coaxial, faces within 0.03") make a hole line; a line a shaft or screw already
    /// goes through is left alone (a shaft through a bearing, a gear on a shaft, a screw the file has). Every two
    /// parts sharing lines get the fewest screws that hold them as they would for real: two screws on lines that
    /// aren't in line with each other hold a pair still; one shared line is a pivot (a joint screw: it turns, as a
    /// concentric mate) only with a bearing on it, else one screw holds it (a tower held by one screw at its foot was
    /// drawn rigid). A bearing's line may reach across a gap to the next part (the pivot's spacers left out).
    /// Mechanisms: what's locked on a shaft (gears, collars, and pieces bolted to them) moves; where two moving pieces
    /// of structure cross at an angle along a shaft's axis it's a four-bar's corner: one joint screw on the bar's middle
    /// line, however many holes line up there; a moving bar joined to nothing that holds it pivots where its end lines up
    /// with the frame. A line through several parts (a stacked joint) holds them all with one screw. Screws and nuts
    /// are placed by QuickPlace's C (shortest screw that reaches, a keps nut or the threaded hole).</summary>
    public static partial class Fastening {
        public class Result {
            public readonly List<GameObject> made = new();   // screws and nuts
            public int screws, pivots, failed;
            // V2 (build 139): the parts each screw joins (pivot: a joint screw), so the motor setup sees what moves together
            public readonly List<(GameObject a, GameObject b, bool pivot)> links = new();
        }

        private const float Lateral = 0.04f;       // holes this far off each other's axis still line up
        private const float Touching = 0.03f;      // faces this close touch
        private const float MinSize = 0.15f;       // an 8-32 screw's hole (smaller: not a screw hole)
        private const float MaxSize = 0.27f;       // bigger: a shaft's or bearing's hole

        private const float MaxGap = 1.25f;        // a bearing's pivot may reach a part this far off (spacers left out)

        private class Hole {
            public HoleCollider collider;
            public GameObject part;
            public Vector3 center, axis;
            public float half;
            public bool threaded, bearing, rotor;
        }

        private class Line {
            public readonly List<Hole> holes = new();
            public Vector3 center, axis;
            public bool gap;              // spans a gap (a bearing's pivot)
            public List<GameObject> Parts => holes.Select(h => h.part).Distinct().ToList();
            // A pivot needs a bearing on the line: two parts held by one plain screw are drawn that way for a rigid joint
            // far more often than for a turning one (a tower held by one screw at its foot would fold).
            public bool CanTurn => holes.Any(h => h.bearing);
        }

        /// <summary>Screws for the parts just placed (they must be in the physics scene: holes are found by rays).
        /// `loose`: parts placed from a rough match (another library's model, matched by name) that are first
        /// settled onto the holes they sit against.</summary>
        public static Result Run(List<GameObject> parts, ICollection<GameObject> loose = null) {
            var result = new Result();
            if (loose != null)
                foreach (var part in loose) {
                    AimSocket(part, parts);
                    SettleOnHoles(part, parts);
                }
            Physics.SyncTransforms();
            var lines = Lines(parts);
            var axles = parts.Select(p => p.GetComponent<ConnectingPart>()).Where(c => c != null).ToList();
            if (Recognizer.Debugging)
                foreach (var line in lines.Where(l => l.gap))
                    Debug.Log("[CadImport] gap line at " + line.center.ToString("F2") + ": " + string.Join(", ", line.Parts.Select(p => p.GetComponent<SavedObject>()?.id))
                              + (axles.Any(a => Through(a, line)) ? " (an axle goes through)" : ""));
            lines.RemoveAll(line => axles.Any(a => Through(a, line)));

            // Every two parts that share lines, with the lines.
            var pairs = new Dictionary<(GameObject, GameObject), List<Line>>();
            foreach (var line in lines) {
                var on = line.Parts;
                for (var i = 0; i < on.Count; i++)
                for (var j = i + 1; j < on.Count; j++) {
                    var key = on[i].GetInstanceID() < on[j].GetInstanceID() ? (on[i], on[j]) : (on[j], on[i]);
                    if (!pairs.TryGetValue(key, out var list)) pairs[key] = list = new List<Line>();
                    list.Add(line);
                }
            }

            // Fewest lines: pairs with most choice last (lines picked for others often serve them too).
            var chosen = new HashSet<Line>();
            var pivots = new HashSet<Line>();
            // A mechanism's corners first: one joint screw each, at the end of the longer piece.
            var mechanism = TurningPairs(parts, axles, pairs);
            var turning = mechanism.turning;
            foreach (var line in FreeEnds(mechanism, pairs)) {
                lines.Add(line);
                chosen.Add(line);
                pivots.Add(line);
                var on = line.Parts;
                var key = on[0].GetInstanceID() < on[1].GetInstanceID() ? (on[0], on[1]) : (on[1], on[0]);
                pairs[key] = new List<Line> { line };
                turning.Add(key);
                if (Recognizer.Debugging) Debug.Log("[CadImport] pivot (free end) at " + line.center.ToString("F2") + ": " + string.Join(", ", on.Select(Id)));
            }
            foreach (var key in turning) {
                if (pairs[key].Any(chosen.Contains)) continue;   // (a free end's)
                var shared = pairs[key];
                var (longer, middle, along) = new[] { key.Item1, key.Item2 }.Select(Spread).OrderByDescending(x => x.length).First();
                // On the bar's middle line (where its shaft end is), then the one nearest its end.
                var end = shared.OrderBy(l => Mathf.Round(Off(l.center, middle, along) * 10f))
                                .ThenByDescending(l => Mathf.Abs(Vector3.Dot(l.center - middle, along))).First();
                chosen.Add(end);
                pivots.Add(end);
                if (Recognizer.Debugging) Debug.Log("[CadImport] pivot (crossing) at " + end.center.ToString("F2") + ": " + Id(key.Item1) + " / " + Id(key.Item2));
            }
            foreach (var (key, shared) in pairs.OrderBy(kv => kv.Value.Count)) {
                if (turning.Contains(key)) continue;
                var have = shared.Where(chosen.Contains).ToList();
                if (Holds(have)) continue;
                var spread = shared.Where(l => !have.Any(h => InLine(h, l))).ToList();
                if (have.Count == 0) {
                    // The two lines farthest apart (or the only one: a pivot).
                    var best = (a: shared[0], b: (Line)null, d: -1f);
                    foreach (var a in shared)
                    foreach (var b in shared)
                        if (a != b && !InLine(a, b) && (a.center - b.center).sqrMagnitude > best.d)
                            best = (a, b, (a.center - b.center).sqrMagnitude);
                    chosen.Add(best.a);
                    if (best.b != null) chosen.Add(best.b);
                    else if (best.a.CanTurn) pivots.Add(best.a);
                }
                else if (spread.Count > 0) {
                    chosen.Add(spread.OrderByDescending(l => have.Min(h => (h.center - l.center).sqrMagnitude)).First());
                    foreach (var h in have) pivots.Remove(h);
                }
            }
            // A pivot line that another pair's second screw made part of a held pair is still a pivot only if
            // its own pair has no other chosen line.
            foreach (var line in pivots.ToList()) {
                if (turning.Any(key => pairs[key].Contains(line))) continue;
                var held = pairs.Where(kv => kv.Value.Contains(line)).All(kv => Holds(kv.Value.Where(chosen.Contains).ToList()));
                if (held) pivots.Remove(line);
            }
            if (Recognizer.Debugging)
                foreach (var line in pivots) Debug.Log("[CadImport] pivot at " + line.center.ToString("F2") + ": " + string.Join(", ", line.Parts.Select(Id)));

            foreach (var line in chosen) {
                var before = result.made.Count;
                if (!Fasten(line, result.made, pivots.Contains(line))) {
                    if (Recognizer.Debugging) Debug.Log("[CadImport] couldn't screw " + (line.gap ? "across the gap " : "") + "at " + line.center.ToString("F2") + ": " + string.Join(", ", line.Parts.Select(Id)));
                    result.failed++;
                    continue;
                }
                result.screws++;
                var joined = line.Parts.Where(x => x != null).Distinct().ToList();
                for (var i = 1; i < joined.Count; i++) result.links.Add((joined[0], joined[i], pivots.Contains(line)));
                if (pivots.Contains(line)) {
                    var screw = result.made.Skip(before).FirstOrDefault(p => p.GetComponent<Screw>() != null);
                    if (screw != null) {
                        Motion.Dynamics.SetToken(screw, "joint", "1");
                        result.pivots++;
                    }
                }
            }
            return result;
        }

        /// <summary>V2 (build 139): the pivots the guessing would screw (a mechanism's four-bar corners and free bar ends),
        /// for joining as modelled: the two parts, the point and the line they turn about (world). Without them a DR4B
        /// joined as modelled had its lower arms swing while the rest of its linkage stayed put.</summary>
        public static List<(GameObject a, GameObject b, Vector3 point, Vector3 axis)> GuessPivots(List<GameObject> parts) {
            var found = new List<(GameObject, GameObject, Vector3, Vector3)>();
            Physics.SyncTransforms();
            var lines = Lines(parts);
            var axles = parts.Select(p => p.GetComponent<ConnectingPart>()).Where(c => c != null).ToList();
            lines.RemoveAll(line => axles.Any(a => Through(a, line)));
            var pairs = new Dictionary<(GameObject, GameObject), List<Line>>();
            foreach (var line in lines) {
                var on = line.Parts;
                for (var i = 0; i < on.Count; i++)
                for (var j = i + 1; j < on.Count; j++) {
                    var key = on[i].GetInstanceID() < on[j].GetInstanceID() ? (on[i], on[j]) : (on[j], on[i]);
                    if (!pairs.TryGetValue(key, out var list)) pairs[key] = list = new List<Line>();
                    list.Add(line);
                }
            }
            var mechanism = TurningPairs(parts, axles, pairs);
            var done = new HashSet<(GameObject, GameObject)>();
            foreach (var line in FreeEnds(mechanism, pairs)) {
                var on = line.Parts;
                if (on.Count < 2) continue;
                var key = on[0].GetInstanceID() < on[1].GetInstanceID() ? (on[0], on[1]) : (on[1], on[0]);
                if (done.Add(key)) found.Add((on[0], on[1], line.center, line.axis));
            }
            foreach (var key in mechanism.turning) {
                if (done.Contains(key) || !pairs.TryGetValue(key, out var shared) || shared.Count == 0) continue;
                var (_, middle, along) = new[] { key.Item1, key.Item2 }.Select(Spread).OrderByDescending(x => x.length).First();
                var end = shared.OrderBy(l => Mathf.Round(Off(l.center, middle, along) * 10f))
                                .ThenByDescending(l => Mathf.Abs(Vector3.Dot(l.center - middle, along))).First();
                done.Add(key);
                found.Add((key.Item1, key.Item2, end.center, end.axis));
            }
            return found;
        }

        // ------------------------------------------------------------------ mechanisms

        private static string Id(GameObject part) => part.GetComponent<SavedObject>()?.id ?? part.name;

        /// <summary>Pairs that must turn on each other for the file's mechanism to move. Parts locked on a shaft (gears,
        /// wheels, sprockets, collars) and everything joined to them without going through the parts the shafts turn in
        /// are moving; where two moving pieces of structure cross at an angle and their holes line up along a shaft's
        /// axis, the crossing is a four-bar's corner (a DR4B's bars and middle link): channels crossing square line up
        /// several holes at once, which would otherwise be screwed solid and jam the gears.</summary>
        private class Mechanism {
            public readonly HashSet<(GameObject, GameObject)> turning = new();
            public readonly HashSet<GameObject> locked = new(), frame = new(), moving = new();
            public readonly List<Vector3> axes = new();
        }

        private static Mechanism TurningPairs(List<GameObject> parts, List<ConnectingPart> axles, Dictionary<(GameObject, GameObject), List<Line>> pairs) {
            var m = new Mechanism();
            var found = m.turning;
            var locked = m.locked;
            var frame = m.frame;
            var axes = m.axes;
            var onShaft = new Dictionary<GameObject, List<int>>();
            var lockedOn = new List<HashSet<GameObject>>();
            foreach (var axle in axles) {
                if (PartStandards.RoleOf(Id(axle.gameObject)) != PartStandards.Role.Shaft) continue;
                var mine = new HashSet<GameObject>();
                foreach (var part in parts) {
                    if (part == null || part == axle.gameObject || part.GetComponent<ConnectingPart>() != null) continue;
                    var on = part.GetComponentsInChildren<HoleCollider>().Where(h => Along(axle, h.transform.position, h.transform.forward, 0.06f, 0.05f)).ToList();
                    if (on.Count == 0) continue;
                    if (!onShaft.TryGetValue(part, out var list)) onShaft[part] = list = new List<int>();
                    list.Add(lockedOn.Count);
                    if (PartStandards.RoleOf(Id(part)) == PartStandards.Role.Rotor || on.Any(h => h.holeType == HoleCollider.HoleType.Clamp)) mine.Add(part);
                    else frame.Add(part);
                }
                lockedOn.Add(mine);
                locked.UnionWith(mine);
                if (mine.Count > 0) axes.Add(axle.transform.forward);
            }
            if (axes.Count == 0) return m;
            frame.ExceptWith(locked);
            // An arm bolted to its gears turns with them, though the shaft goes through it: parts held to each other
            // (two lines not in line) make a piece; a piece of the frame held to what's locked (two lines not in line
            // between them, through any of its parts) is locked too.
            var piece = new Dictionary<GameObject, GameObject>();
            GameObject Root(GameObject p) {
                while (piece.TryGetValue(p, out var up) && up != p) p = up;
                return p;
            }
            foreach (var ((a, b), shared) in pairs)
                if (Holds(shared) && !locked.Contains(a) && !locked.Contains(b)) piece[Root(a)] = Root(b);
            for (var changed = true; changed;) {
                changed = false;
                foreach (var group in frame.GroupBy(Root).ToList()) {
                    var members = new HashSet<GameObject>(group);
                    var shared = pairs.Where(kv => members.Contains(kv.Key.Item1) && locked.Contains(kv.Key.Item2) || members.Contains(kv.Key.Item2) && locked.Contains(kv.Key.Item1))
                                      .SelectMany(kv => kv.Value).Distinct().ToList();
                    // (On the same shaft as a gear and screwed to it once: the shaft is the second line.)
                    bool OnItsShaft() => members.Any(p => onShaft.TryGetValue(p, out var ks) && ks.Any(k =>
                        pairs.Any(kv => (kv.Key.Item1 == p && lockedOn[k].Contains(kv.Key.Item2)) || (kv.Key.Item2 == p && lockedOn[k].Contains(kv.Key.Item1)))));
                    if (!Holds(shared) && !OnItsShaft()) continue;
                    frame.ExceptWith(members);
                    locked.UnionWith(members);
                    changed = true;
                }
            }
            var neighbours = new Dictionary<GameObject, List<GameObject>>();
            foreach (var (a, b) in pairs.Keys) {
                if (!neighbours.TryGetValue(a, out var la)) neighbours[a] = la = new List<GameObject>();
                if (!neighbours.TryGetValue(b, out var lb)) neighbours[b] = lb = new List<GameObject>();
                la.Add(b);
                lb.Add(a);
            }
            if (Recognizer.Debugging) Debug.Log("[CadImport] mechanism: " + locked.Count + " parts turn with " + axes.Count + " shafts, " + frame.Count + " they turn in: " + string.Join(", ", frame.Select(Id)));
            var moving = m.moving;
            moving.UnionWith(locked);
            var queue = new Queue<GameObject>(locked);
            while (queue.Count > 0)
                if (neighbours.TryGetValue(queue.Dequeue(), out var next))
                    foreach (var n in next)
                        if (!frame.Contains(n) && moving.Add(n)) queue.Enqueue(n);
            bool Structure(GameObject p) => PartStandards.RoleOf(Id(p)) == PartStandards.Role.Structure;
            foreach (var (key, shared) in pairs) {
                var (a, b) = key;
                if (!moving.Contains(a) || !moving.Contains(b) || !Structure(a) || !Structure(b)) continue;
                if (!shared.All(l => axes.Any(x => Mathf.Abs(Vector3.Dot(x, l.axis)) > 0.98f))) continue;
                var sa = Spread(a);
                var sb = Spread(b);
                if (sa.length < 1f || sb.length < 1f || Mathf.Abs(Vector3.Dot(sa.along, sb.along)) > Mathf.Cos(20f * Mathf.Deg2Rad)) continue;
                found.Add(key);
            }
            if (Recognizer.Debugging) Debug.Log("[CadImport] mechanism: " + moving.Count + " moving parts: " + string.Join(", ", moving.Select(Id)));
            return m;
        }

        /// <summary>A moving bar joined to nothing that holds it up (a four-bar's lower bar whose pivot screw the file
        /// left out) pivots where one of its end holes lines up with the frame across a gap, along a shaft's axis.</summary>
        private static List<Line> FreeEnds(Mechanism m, Dictionary<(GameObject, GameObject), List<Line>> pairs) {
            var result = new List<Line>();
            if (m.axes.Count == 0) return result;
            var frameHoles = m.frame.Where(p => PartStandards.RoleOf(Id(p)) == PartStandards.Role.Structure)
                                    .SelectMany(p => HolesOf(p)).ToList();
            foreach (var part in m.moving) {
                if (m.locked.Contains(part) || PartStandards.RoleOf(Id(part)) != PartStandards.Role.Structure) continue;
                if (pairs.Keys.Any(k => (k.Item1 == part && m.frame.Contains(k.Item2)) || (k.Item2 == part && m.frame.Contains(k.Item1)))) continue;
                var (_, middle, along) = Spread(part);
                Hole bestOwn = null, bestFrame = null;
                var bestScore = float.MaxValue;
                foreach (var own in HolesOf(part)) {
                    if (!m.axes.Any(x => Mathf.Abs(Vector3.Dot(x, own.axis)) > 0.98f)) continue;
                    var outward = Mathf.Abs(Vector3.Dot(own.center - middle, along));
                    foreach (var other in frameHoles) {
                        if (Mathf.Abs(Vector3.Dot(other.axis, own.axis)) < 0.995f) continue;
                        var offset = other.center - own.center;
                        if (Vector3.ProjectOnPlane(offset, own.axis).magnitude > Lateral) continue;
                        var gap = Mathf.Abs(Vector3.Dot(offset, own.axis)) - own.half - other.half;
                        if (gap > MaxGap) continue;
                        var score = Mathf.Round(Off(own.center, middle, along) * 10f) * 100f + gap - outward;   // on its middle line, at its end, nearest
                        if (score < bestScore) { bestScore = score; bestOwn = own; bestFrame = other; }
                    }
                }
                if (bestOwn == null) continue;
                var line = new Line { gap = true, axis = bestOwn.axis, center = (bestOwn.center + bestFrame.center) * 0.5f };
                if (Vector3.Dot(bestFrame.axis, line.axis) < 0) bestFrame.axis = -bestFrame.axis;
                line.holes.Add(bestOwn);
                line.holes.Add(bestFrame);
                result.Add(line);
            }
            return result;
        }

        private static IEnumerable<Hole> HolesOf(GameObject part) {
            foreach (var c in part.GetComponentsInChildren<HoleCollider>()) {
                if (c.holeType == HoleCollider.HoleType.Clamp) continue;
                var t = c.transform;
                var size = Mathf.Min(Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.y));
                if (size < MinSize || size > MaxSize) continue;
                yield return new Hole { collider = c, part = part, center = t.position, axis = t.forward, half = Mathf.Abs(t.lossyScale.z) * 0.5f,
                                        threaded = c.holeType == HoleCollider.HoleType.Threaded };
            }
        }

        // A part's long way, from its holes: their middle, the axis they spread along most, and their length along it.
        private static (float length, Vector3 middle, Vector3 along) Spread(GameObject part) {
            var points = part.GetComponentsInChildren<HoleCollider>().Select(h => h.transform.position).ToList();
            if (points.Count < 2) return (0f, part.transform.position, part.transform.forward);
            var middle = points.Aggregate(Vector3.zero, (sum, p) => sum + p) / points.Count;
            var far = points.OrderByDescending(p => (p - middle).sqrMagnitude).First();
            var along = (far - middle).normalized;
            for (var k = 0; k < 20; k++) {   // power iteration on the spread
                var next = Vector3.zero;
                foreach (var p in points) next += (p - middle) * Vector3.Dot(p - middle, along);
                if (next.sqrMagnitude < 1e-12f) break;
                along = next.normalized;
            }
            var lo = points.Min(p => Vector3.Dot(p - middle, along));
            var hi = points.Max(p => Vector3.Dot(p - middle, along));
            return (hi - lo, middle + along * ((lo + hi) * 0.5f), along);
        }

        // How far a point is from a part's middle line.
        private static float Off(Vector3 point, Vector3 middle, Vector3 along) => Vector3.ProjectOnPlane(point - middle, along).magnitude;

        // ------------------------------------------------------------------ settling a rough part on its holes

        /// <summary>A part placed from a rough fit (a motor modelled differently): its screw holes near other parts'
        /// holes (axes within 12°, 0.3" apart, faces within 0.4") are lined up with them: axes together, centres on
        /// centres, faces touching. Needs two such holes (one fixes no turn). True when it moved.</summary>
        public static bool SettleOnHoles(GameObject part, List<GameObject> others) {
            if (part == null) return false;
            Physics.SyncTransforms();
            var mine = part.GetComponentsInChildren<HoleCollider>().Where(h => h.holeType != HoleCollider.HoleType.Clamp).ToList();
            var theirs = others.Where(o => o != null && o != part && o.GetComponent<ConnectingPart>() == null)
                               .SelectMany(o => o.GetComponentsInChildren<HoleCollider>()).ToList();
            var pairs = new List<(Transform own, Transform other)>();
            foreach (var h in mine) {
                var size = Mathf.Min(Mathf.Abs(h.transform.lossyScale.x), Mathf.Abs(h.transform.lossyScale.y));
                if (size < MinSize || size > MaxSize) continue;
                Transform best = null;
                var bestD = 0.3f;
                foreach (var o in theirs) {
                    var a = h.transform.forward;
                    if (Mathf.Abs(Vector3.Dot(a, o.transform.forward)) < Mathf.Cos(12f * Mathf.Deg2Rad)) continue;
                    var offset = o.transform.position - h.transform.position;
                    var lateral = Vector3.ProjectOnPlane(offset, a).magnitude;
                    var along = Mathf.Abs(Vector3.Dot(offset, a)) - (h.transform.lossyScale.z + o.transform.lossyScale.z) * 0.5f;
                    if (along > 0.4f || lateral >= bestD) continue;
                    bestD = lateral;
                    best = o.transform;
                }
                if (best != null) pairs.Add((h.transform, best));
            }
            // Two holes on different lines at least.
            if (pairs.Count < 2 || pairs.All(p => Vector3.ProjectOnPlane(p.own.position - pairs[0].own.position, pairs[0].own.forward).magnitude < 0.1f))
                return false;
            var root = part.transform;
            // 1. Axes together.
            var own = pairs[0].own.forward;
            var target = pairs.Aggregate(Vector3.zero, (sum, p) => sum + p.other.forward * Mathf.Sign(Vector3.Dot(p.other.forward, own))).normalized;
            var pivot = pairs.Aggregate(Vector3.zero, (sum, p) => sum + p.own.position) / pairs.Count;
            Turn(root, Quaternion.FromToRotation(own, target), pivot);
            Physics.SyncTransforms();
            // 2. Turned about that axis so the holes' spread matches.
            var far = pairs.OrderByDescending(p => (p.own.position - pairs[0].own.position).sqrMagnitude).First();
            var u = Vector3.ProjectOnPlane(far.own.position - pairs[0].own.position, target);
            var v = Vector3.ProjectOnPlane(far.other.position - pairs[0].other.position, target);
            if (u.sqrMagnitude > 1e-4f && v.sqrMagnitude > 1e-4f) {
                pivot = pairs.Aggregate(Vector3.zero, (sum, p) => sum + p.own.position) / pairs.Count;
                Turn(root, Quaternion.AngleAxis(Vector3.SignedAngle(u, v, target), target), pivot);
                Physics.SyncTransforms();
            }
            // 3. Centres on centres, faces touching (the nearest face of each pair).
            var lateralShift = Vector3.zero;
            var alongShift = 0f;
            foreach (var (h, o) in pairs) {
                var offset = o.position - h.position;
                lateralShift += Vector3.ProjectOnPlane(offset, target);
                var along = Vector3.Dot(offset, target);
                var reach = (Mathf.Abs(h.lossyScale.z) + Mathf.Abs(o.lossyScale.z)) * 0.5f;
                alongShift += along - Mathf.Sign(along) * reach;
            }
            root.position += lateralShift / pairs.Count + target * (alongShift / pairs.Count);
            Physics.SyncTransforms();
            return true;
        }

        /// <summary>A motor's shaft is off its middle and its box looks the same turned end over end, so a rough
        /// fit can put its socket in the wrong corner: of the turns that keep its box where it is (half turns about
        /// its own axes), take one that puts the socket on a shaft from the file.</summary>
        public static bool AimSocket(GameObject part, List<GameObject> others) {
            var socket = part.GetComponentsInChildren<HoleCollider>().FirstOrDefault(h => Mathf.Min(Mathf.Abs(h.transform.lossyScale.x), Mathf.Abs(h.transform.lossyScale.y)) > 0.3f);
            // (By id: a part just made gets its MotorDrive later.)
            var id = part.GetComponent<SavedObject>()?.id ?? "";
            if (socket == null || !(id.StartsWith("MOTR") || part.GetComponent<Motion.MotorDrive>() != null)) return false;
            var axles = others.Where(o => o != null && o != part).Select(o => o.GetComponent<ConnectingPart>()).Where(c => c != null).ToList();
            if (Recognizer.Debugging) Debug.Log("[CadImport] aim " + id + ": socket at " + socket.transform.position.ToString("F2") + ", " + axles.Count + " axles");
            if (axles.Count == 0) return false;
            bool OnAxle(Vector3 point, Vector3 axis) => axles.Any(a => Along(a, point, axis, 0.3f, 0.6f));   // (still a few degrees off: settled after)
            var root = part.transform;
            if (OnAxle(socket.transform.position, socket.transform.forward)) return OntoAxle(root, socket.transform, axles);
            // The box's middle (the turns keep it in place).
            var renderers = part.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0) return false;
            var box = renderers[0].bounds;
            foreach (var r in renderers) box.Encapsulate(r.bounds);
            var middle = box.center;
            foreach (var axis in new[] { root.right, root.up, root.forward }) {
                var turn = Quaternion.AngleAxis(180f, axis);
                var point = middle + turn * (socket.transform.position - middle);
                if (Recognizer.Debugging) Debug.Log("[CadImport] aim: turn about " + axis.ToString("F2") + " puts it at " + point.ToString("F2") + " (middle " + middle.ToString("F2") + ")");
                if (!OnAxle(point, turn * socket.transform.forward)) continue;
                Turn(root, turn, middle);
                Physics.SyncTransforms();
                OntoAxle(root, socket.transform, axles);
                return true;
            }
            return false;
        }

        /// <summary>V2 (build 139): a motor whose socket a fit left a little off its shaft (Fusion's coarser meshes: 3°
        /// tilted, 0.12" off, so the shaft didn't count as in it and the motor drove nothing) is turned and slid so the
        /// socket's axis is the shaft's line. True when it moved.</summary>
        private static bool OntoAxle(Transform root, Transform socket, List<ConnectingPart> axles) {
            var axle = axles.FirstOrDefault(a => Along(a, socket.position, socket.forward, 0.3f, 0.6f));
            if (axle == null) return false;
            var line = axle.transform.forward;
            var own = Vector3.Dot(socket.forward, line) < 0f ? -socket.forward : socket.forward;
            var pivot = socket.position;
            Turn(root, Quaternion.FromToRotation(own, line), pivot);
            root.position += Vector3.ProjectOnPlane(axle.transform.position - socket.position, line);
            Physics.SyncTransforms();
            CadLog.Line("motor socket put on " + (axle.GetComponent<SavedObject>()?.id ?? "a shaft") + "'s line");
            return true;
        }

        private static void Turn(Transform t, Quaternion turn, Vector3 pivot) {
            t.position = pivot + turn * (t.position - pivot);
            t.rotation = turn * t.rotation;
        }

        // Two lines not on one axis hold a pair still.
        private static bool Holds(List<Line> lines) {
            for (var i = 0; i < lines.Count; i++)
            for (var j = i + 1; j < lines.Count; j++)
                if (!InLine(lines[i], lines[j])) return true;
            return false;
        }

        private static bool InLine(Line a, Line b) =>
            Mathf.Abs(Vector3.Dot(a.axis, b.axis)) > 0.995f && Vector3.ProjectOnPlane(b.center - a.center, a.axis).magnitude < Lateral * 2f;

        // The screw from the end whose hole isn't threaded (the head goes there), else the other end. A line across a
        // gap: through everything up to the far end's part.
        private static bool Fasten(Line line, List<GameObject> made, bool pivot) {
            var ordered = line.holes.OrderBy(h => Vector3.Dot(h.center, line.axis)).ToList();
            var first = ordered[0];
            var last = ordered[^1];
            var tries = new List<(Vector3 face, Vector3 into, HoleCollider hole, GameObject until)>();
            if (!first.threaded) tries.Add((first.center - line.axis * first.half, line.axis, first.collider, last.part));
            if (!last.threaded) tries.Add((last.center + line.axis * last.half, -line.axis, last.collider, first.part));
            foreach (var (face, into, hole, until) in tries)
                if (Tools.QuickPlace.FastenAt(face, into, line.gap, hole, made, line.gap ? until : null)) return true;
            return false;
        }

        // Screw holes of the parts, joined into lines of coaxial holes whose faces touch.
        private static List<Line> Lines(List<GameObject> parts) {
            var holes = new List<Hole>();
            foreach (var part in parts) {
                if (part == null || part.GetComponent<ConnectingPart>() != null) continue;   // screws, shafts
                var role = PartStandards.RoleOf(part.GetComponent<SavedObject>()?.id ?? "");
                foreach (var c in part.GetComponentsInChildren<HoleCollider>()) {
                    if (c.holeType == HoleCollider.HoleType.Clamp) continue;
                    var t = c.transform;
                    var s = t.lossyScale;
                    var size = Mathf.Min(Mathf.Abs(s.x), Mathf.Abs(s.y));
                    if (size < MinSize || size > MaxSize) continue;
                    holes.Add(new Hole {
                        collider = c, part = part, center = t.position, axis = t.forward, half = Mathf.Abs(s.z) * 0.5f,
                        threaded = c.holeType == HoleCollider.HoleType.Threaded,
                        bearing = role == PartStandards.Role.AxleHolder,
                        rotor = role == PartStandards.Role.Rotor,
                    });
                }
            }
            // Pairs from a grid of hole centres (two holes in line and touching are within ~1" of each other).
            var parent = Enumerable.Range(0, holes.Count).ToArray();
            int Find(int i) => parent[i] == i ? i : parent[i] = Find(parent[i]);
            var grid = new Dictionary<Vector3Int, List<int>>();
            Vector3Int Cell(Vector3 p) => new(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), Mathf.FloorToInt(p.z));
            for (var i = 0; i < holes.Count; i++) {
                var c = Cell(holes[i].center);
                if (!grid.TryGetValue(c, out var list)) grid[c] = list = new List<int>();
                list.Add(i);
            }
            for (var i = 0; i < holes.Count; i++) {
                var a = holes[i];
                var c = Cell(a.center);
                for (var x = -1; x <= 1; x++)
                for (var y = -1; y <= 1; y++)
                for (var z = -1; z <= 1; z++) {
                    if (!grid.TryGetValue(c + new Vector3Int(x, y, z), out var list)) continue;
                    foreach (var j in list) {
                        if (j <= i) continue;
                        var b = holes[j];
                        if (a.part == b.part || Mathf.Abs(Vector3.Dot(a.axis, b.axis)) < 0.995f) continue;
                        var offset = b.center - a.center;
                        if (Vector3.ProjectOnPlane(offset, a.axis).magnitude > Lateral) continue;
                        var gap = Mathf.Abs(Vector3.Dot(offset, a.axis)) - a.half - b.half;
                        if (gap > Touching) continue;
                        parent[Find(i)] = Find(j);
                    }
                }
            }
            // A bearing's stack reaches across a gap to the next part's hole in line (the pivot's spacers left out); not
            // to or from a gear, wheel or sprocket (it turns on its shaft: its screw holes only line up with the bearing's
            // by chance).
            var stacks = Enumerable.Range(0, holes.Count).GroupBy(Find).Select(g => g.ToList()).ToList();
            var gapped = new HashSet<int>();
            foreach (var stack in stacks) {
                if (!stack.Any(i => holes[i].bearing) || stack.Any(i => holes[i].rotor)) continue;
                var axis = holes[stack[0]].axis;
                var lo = stack.Min(i => Vector3.Dot(holes[i].center, axis) - holes[i].half);
                var hi = stack.Max(i => Vector3.Dot(holes[i].center, axis) + holes[i].half);
                var mid = holes[stack[0]].center;
                foreach (var side in new[] { -1, 1 }) {
                    var best = -1;
                    var bestGap = MaxGap;
                    for (var j = 0; j < holes.Count; j++) {
                        var h = holes[j];
                        if (h.rotor || Find(j) == Find(stack[0]) || Mathf.Abs(Vector3.Dot(h.axis, axis)) < 0.995f) continue;
                        if (Vector3.ProjectOnPlane(h.center - mid, axis).magnitude > Lateral) continue;
                        var along = Vector3.Dot(h.center, axis);
                        var gap = side > 0 ? along - h.half - hi : lo - (along + h.half);
                        if (gap <= Touching || gap > bestGap) continue;
                        best = j;
                        bestGap = gap;
                    }
                    if (best < 0 || stack.Any(i => holes[i].part == holes[best].part)) continue;
                    parent[Find(best)] = Find(stack[0]);
                    gapped.Add(Find(stack[0]));
                }
            }
            var lines = new Dictionary<int, Line>();
            for (var i = 0; i < holes.Count; i++) {
                var root = Find(i);
                if (!lines.TryGetValue(root, out var line)) lines[root] = line = new Line();
                line.holes.Add(holes[i]);
            }
            foreach (var root in gapped) if (lines.TryGetValue(Find(root), out var line)) line.gap = true;
            var found = lines.Values.Where(l => l.Parts.Count >= 2).ToList();
            foreach (var line in found) {
                line.axis = line.holes[0].axis;
                foreach (var h in line.holes) if (Vector3.Dot(h.axis, line.axis) < 0) h.axis = -h.axis;
                line.center = line.holes.Aggregate(Vector3.zero, (sum, h) => sum + h.center) / line.holes.Count;
            }
            return found;
        }

        // A shaft or screw (the file's own) already through the line.
        private static bool Through(ConnectingPart axle, Line line) => Along(axle, line.center, line.axis, 0.08f, 0.05f);

        // Whether a point lies on an axle's line (within `lateral`) and within its drawn length (+ `beyond`).
        /// <summary>V2 (build 139): whether one of the part's holes is on the shaft (its line, within its length).</summary>
        public static bool OnShaft(ConnectingPart axle, GameObject part) {
            if (axle == null || part == null || axle.gameObject == part) return false;
            foreach (var hole in part.GetComponentsInChildren<HoleCollider>())
                if (Along(axle, hole.transform.position, hole.transform.forward, 0.3f, 0.3f)) return true;
            return false;
        }

        private static bool Along(ConnectingPart axle, Vector3 point, Vector3 axis, float lateral, float beyond) {
            var t = axle.transform;
            if (Mathf.Abs(Vector3.Dot(t.forward, axis)) < 0.98f) return false;
            if (Vector3.ProjectOnPlane(point - t.position, t.forward).magnitude > lateral) return false;
            var renderers = axle.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return false;
            var box = renderers[0].bounds;
            foreach (var r in renderers) box.Encapsulate(r.bounds);
            var along = Vector3.Dot(point - box.center, t.forward);
            var reach = Vector3.Dot(box.extents, new Vector3(Mathf.Abs(t.forward.x), Mathf.Abs(t.forward.y), Mathf.Abs(t.forward.z)));
            return Mathf.Abs(along) <= reach + beyond;
        }
    }
}
