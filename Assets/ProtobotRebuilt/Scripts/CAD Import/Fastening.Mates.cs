using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Builds;
using UnityEngine;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import with mates, `Docs/CAD import concept.md` section 3): what the CAD file's mates say,
    /// turned into Protobot's connections. Nothing is guessed: every screw, joint screw, axle and hold comes from a mate
    /// (or, for parts with no mates, from how they were modelled).
    /// - Rigid (fastened, lock, rigid joint, or mates that leave no freedom): screws through the holes the two parts
    ///   share, the fewest that hold them (two lines not in line, the ones the mates name first); no shared holes: held
    ///   as modelled (`CadHold`).
    /// - Revolute / cylindrical (hinge, revolute joint, concentric + coincident...): on its line, an axle when a gear,
    ///   wheel, sprocket or motor is on it or its holes are axle holes (square, or a bearing's), else a joint screw
    ///   through the two parts' holes there (across a gap: spacers left out). An axle the file already has: nothing.
    /// - Slider: C-channels sliding in each other are Protobot's interlocks; anything else is held (said in the window).
    /// - Parts with no mates between them that touch: held as modelled, unless they sit on one axle (gears, spacers,
    ///   bearings along a shaft turn on it). Grounded parts that touch are rigid to each other.
    /// Parts that turn on an axle (shafts, and gears/wheels on them) are never screwed or held to the frame: what's on
    /// the axle is worked out by the axle itself, so a drive still drives.</summary>
    public static partial class Fastening {
        public class MateResult {
            public readonly List<GameObject> made = new();     // screws, nuts, axles
            public int screws, pivots, axles, held, slides, failed, rigidPairs, turnPairs;
            public readonly List<string> notes = new();
        }

        private const float OnLine = 0.06f;       // a hole this far off a mate's line is on it
        private const float RunGap = 1f;          // holes on a pivot's line further apart than this are separate pivots

        /// <summary>Connections for the parts just placed, from the file's mates. `partOf`: part key -> placed part;
        /// `touching`: keys of parts whose surfaces touch in the file; `grounded`: keys the CAD program fixed in place.</summary>
        public static MateResult FromMates(Dictionary<string, GameObject> partOf, List<MateSolver.Pair> pairs, HashSet<(string, string)> touching, ICollection<string> grounded, List<List<string>> groups = null) {
            var result = new MateResult();
            // Rigid sub-assemblies: their parts' mates don't matter, they move as one.
            var groupOf = new Dictionary<string, int>();
            if (groups != null)
                for (var g = 0; g < groups.Count; g++)
                    foreach (var key in groups[g]) groupOf[key] = g;
            bool SameGroup(string a, string b) => a != null && b != null && groupOf.TryGetValue(a, out var ga) && groupOf.TryGetValue(b, out var gb) && ga == gb;
            pairs = pairs.Select(p => SameGroup(p.a, p.b) && p.kind != MateSolver.Kind.Rigid ? p.AsRigid() : p).ToList();
            var parts = partOf.Values.Where(p => p != null).Distinct().ToList();
            Physics.SyncTransforms();
            var axles = parts.Select(p => p.GetComponent<ConnectingPart>()).Where(c => c != null).ToList();
            var lines = Lines(parts);
            lines.RemoveAll(line => axles.Any(a => Through(a, line)));

            GameObject PartOf(string key) => key != null && partOf.TryGetValue(key, out var p) ? p : null;

            // Which parts the mates join at all (an unmated touch between two of them is the mates' business).
            var group = parts.ToDictionary(p => p, p => p);
            GameObject Find(GameObject p) {
                while (group[p] != p) p = group[p] = group[group[p]];
                return p;
            }
            foreach (var pair in pairs) {
                var a = PartOf(pair.a);
                var b = PartOf(pair.b);
                if (a != null && b != null && a != b) group[Find(a)] = Find(b);
            }
            if (pairs.Any(p => p.unknown)) result.notes.Add(pairs.Count(p => p.unknown) + " pairs have a mate Protobot can't read: worked out from the rest");

            // 1. Lines things turn on: an axle or a joint screw each.
            var turnLines = new List<(Vector3 point, Vector3 axis, List<GameObject> parts)>();
            foreach (var pair in pairs.Where(p => p.kind is MateSolver.Kind.Revolute or MateSolver.Kind.Cylindrical)) {
                var a = PartOf(pair.a);
                var b = PartOf(pair.b);
                if (a == null || b == null || a == b) continue;
                result.turnPairs++;
                var existing = turnLines.FindIndex(t => Mathf.Abs(Vector3.Dot(t.axis, pair.axis)) > 0.998f && Vector3.ProjectOnPlane(pair.point - t.point, t.axis).magnitude < OnLine);
                if (existing >= 0) {
                    foreach (var p in new[] { a, b }) if (!turnLines[existing].parts.Contains(p)) turnLines[existing].parts.Add(p);
                }
                else turnLines.Add((pair.point, pair.axis, new List<GameObject> { a, b }));
            }
            var axleParts = new HashSet<GameObject>();   // on an axle (theirs or added)
            var lockedParts = new HashSet<GameObject>();  // locked on one (gears, wheels, collars, lock bars): they turn with it
            void OnAxle(ConnectingPart axle) {
                if (axle.GetComponent<Shaft>() == null && axle.GetComponent<Screw>() == null) return;
                foreach (var part in parts) {
                    if (part == axle.gameObject || part.GetComponent<ConnectingPart>() != null) continue;
                    var on = part.GetComponentsInChildren<HoleCollider>().Where(h => Along(axle, h.transform.position, h.transform.forward, OnLine, 0.05f)).ToList();
                    if (on.Count == 0) continue;
                    axleParts.Add(part);
                    // Locked on it: a gear/wheel, a collar, or a square hole the shaft's own size (a normal shaft spins in
                    // structure's 0.182" square holes; a high strength shaft locks in a 1/4" one).
                    var width = Id(axle.gameObject).Contains("High Strength") ? 0.25f : 0.125f;
                    if (axle.GetComponent<Shaft>() != null && (IsTurning(part) || on.Any(h => (IsSquare(h) && Mathf.Abs(Size(h) - width) < 0.04f) || h.holeType == HoleCollider.HoleType.Clamp))) lockedParts.Add(part);
                }
            }
            foreach (var axle in axles) OnAxle(axle);
            var chosen = new HashSet<Line>();
            var joints = new HashSet<Line>();
            foreach (var (point, axis, on) in turnLines) {
                if (Recognizer.Debugging) Debug.Log("[CadImport] turn line at " + point.ToString("F2") + " along " + axis.ToString("F2") + ": " + string.Join(", ", on.Select(Short)));
                if (axles.Any(x => Along(x, ClosestOn(point, axis, on), axis, 0.08f, 0.1f))) {
                    if (Recognizer.Debugging) Debug.Log("[CadImport]   on its own axle");
                    continue;   // their own axle: it does the rest
                }
                // Every hole on the line in the imported parts.
                var holes = new List<(HoleCollider c, GameObject part, float t)>();
                foreach (var part in parts) {
                    if (part.GetComponent<ConnectingPart>() != null) continue;
                    foreach (var c in part.GetComponentsInChildren<HoleCollider>()) {
                        var ht = c.transform;
                        if (Mathf.Abs(Vector3.Dot(ht.forward, axis)) < 0.995f) continue;
                        if (Vector3.ProjectOnPlane(ht.position - point, axis).magnitude > OnLine) continue;
                        holes.Add((c, part, Vector3.Dot(ht.position - point, axis)));
                    }
                }
                var mine = holes.Where(h => on.Contains(h.part)).ToList();
                if (mine.Select(h => h.part).Distinct().Count() < 2) {
                    // No holes on its line for a screw or an axle (printed or custom parts, a pin the file draws): the
                    // parts pivot about it as the mates say, without a screw.
                    foreach (var pair in pairs) {
                        if (pair.kind is not (MateSolver.Kind.Revolute or MateSolver.Kind.Cylindrical)) continue;
                        var a = PartOf(pair.a);
                        var b = PartOf(pair.b);
                        if (a == null || b == null || a == b || !on.Contains(a) || !on.Contains(b)) continue;
                        if (Mathf.Abs(Vector3.Dot(pair.axis, axis)) < 0.998f || Vector3.ProjectOnPlane(pair.point - point, axis).magnitude > OnLine) continue;
                        CadHold.Pin(a, b, pair.point, pair.axis);
                        result.pivots++;
                    }
                    continue;
                }
                var wantsAxle = on.Any(p => IsTurning(p)) || mine.Any(h => ShaftSquare(h.c) || Size(h.c) > MaxSize)
                                || holes.Any(h => h.part.GetComponent<Motion.MotorDrive>() != null || Id(h.part).StartsWith("MOTR"));
                if (Recognizer.Debugging) Debug.Log("[CadImport]   holes " + holes.Count + " (theirs " + mine.Count + "), wants axle " + wantsAxle);
                if (wantsAxle) {
                    var shaft = AddAxle(point, axis, holes, on, result);
                    if (shaft != null) {
                        var added = shaft.GetComponent<ConnectingPart>();
                        if (added != null) {
                            axles.Add(added);
                            OnAxle(added);
                        }
                        continue;
                    }
                }
                // A joint screw through the two (or more) parts' screw holes on the line.
                var screwHoles = mine.Where(h => !ShaftSquare(h.c) && Size(h.c) >= MinSize && Size(h.c) <= MaxSize).OrderBy(h => h.t).ToList();
                if (screwHoles.Select(h => h.part).Distinct().Count() < 2) {
                    result.failed++;
                    result.notes.Add("A pivot between " + Short(on[0]) + " and " + Short(on[^1]) + " has no screw holes lined up: held instead");
                    for (var i = 1; i < on.Count; i++) Hold(on[0], on[i], result);
                    continue;
                }
                // One joint screw per run of holes (a line can hold a pivot on each side of the robot, 9" apart).
                var runs = new List<List<(HoleCollider c, GameObject part, float t)>>();
                foreach (var h in screwHoles) {
                    if (runs.Count == 0 || h.t - runs[^1][^1].t > RunGap) runs.Add(new List<(HoleCollider c, GameObject part, float t)>());
                    runs[^1].Add(h);
                }
                foreach (var run in runs) {
                    if (run.Select(h => h.part).Distinct().Count() < 2) continue;
                    var line = new Line { axis = axis, gap = true };
                    foreach (var h in run) {
                        var s = h.c.transform.lossyScale;
                        line.holes.Add(new Hole {
                            collider = h.c, part = h.part, center = h.c.transform.position, axis = axis, half = Mathf.Abs(s.z) * 0.5f,
                            threaded = h.c.holeType == HoleCollider.HoleType.Threaded,
                        });
                    }
                    line.center = line.holes.Aggregate(Vector3.zero, (sum, h) => sum + h.center) / line.holes.Count;
                    var before = result.made.Count;
                    var runParts = run.Select(h => h.part).Distinct().ToList();
                    if (!Fasten(line, result.made, true)) {
                        result.failed++;
                        result.notes.Add("Couldn't fit a joint screw between " + Short(runParts[0]) + " and " + Short(runParts[^1]) + ": held instead");
                        for (var i = 1; i < runParts.Count; i++) Hold(runParts[0], runParts[i], result);
                        continue;
                    }
                    result.screws++;
                    var screw = result.made.Skip(before).FirstOrDefault(p => p.GetComponent<Screw>() != null);
                    if (screw != null) {
                        Motion.Dynamics.SetToken(screw, "joint", "1");
                        result.pivots++;
                    }
                    joints.Add(line);
                }
            }
            // Lines an added axle now goes through aren't screw lines.
            Physics.SyncTransforms();
            lines.RemoveAll(line => axles.Any(a => Through(a, line)));

            // 2. Rigid pairs: the mates' own, grounded parts that touch.
            var rigid = new List<(GameObject a, GameObject b, MateSolver.Pair pair)>();
            foreach (var pair in pairs) {
                var a = PartOf(pair.a);
                var b = PartOf(pair.b);
                if (a == null || b == null || a == b) continue;
                if (pair.kind == MateSolver.Kind.Rigid) rigid.Add((a, b, pair));
                else if (pair.kind == MateSolver.Kind.Slider) {
                    result.slides++;
                    if (IsChannel(a) && IsChannel(b)) continue;   // interlocked C-channels slide in the simulation
                    if (a.GetComponent<Motion.SlideTruck>() != null || b.GetComponent<Motion.SlideTruck>() != null) continue;
                    result.notes.Add("A slide between " + Short(a) + " and " + Short(b) + " isn't one Protobot simulates (use slide trucks or interlocked C-channels): held for now");
                    Hold(a, b, result);
                }
            }
            var groundedParts = new HashSet<GameObject>(grounded.Select(PartOf).Where(p => p != null));
            var mated = new HashSet<(GameObject, GameObject)>(pairs.Select(p => Ordered(PartOf(p.a), PartOf(p.b))).Where(k => k.Item1 != null && k.Item2 != null));
            var unmated = new List<(GameObject a, GameObject b)>();
            foreach (var (ka, kb) in touching) {
                var a = PartOf(ka);
                var b = PartOf(kb);
                if (a == null || b == null || a == b || mated.Contains(Ordered(a, b))) continue;
                if ((groundedParts.Contains(a) && groundedParts.Contains(b)) || SameGroup(ka, kb)) rigid.Add((a, b, null));
                else if (Find(a) != Find(b)) unmated.Add((a, b));
            }
            // What turns on an axle isn't fastened to the frame (a gear "fixed" in CAD on a shaft through bearings).
            bool Turns(GameObject p) => p.GetComponent<ConnectingPart>() != null || lockedParts.Contains(p);
            var pairLines = new Dictionary<(GameObject, GameObject), List<Line>>();
            foreach (var line in lines) {
                var on = line.Parts;
                for (var i = 0; i < on.Count; i++)
                for (var j = i + 1; j < on.Count; j++) {
                    var key = Ordered(on[i], on[j]);
                    if (!pairLines.TryGetValue(key, out var list)) pairLines[key] = list = new List<Line>();
                    list.Add(line);
                }
            }
            foreach (var (a, b, pair) in rigid.OrderBy(r => pairLines.TryGetValue(Ordered(r.a, r.b), out var l) ? l.Count : 0)) {
                if (a.GetComponent<ConnectingPart>() != null || b.GetComponent<ConnectingPart>() != null) continue;   // shafts, screws: theirs
                // One turns on an axle and the other doesn't (an arm bolted to its gear; or a gear "fixed" in CAD beside
                // the frame): only screws through holes they share, never a hold (that would stop the axle).
                var acrossAxle = Turns(a) != Turns(b);
                result.rigidPairs++;
                pairLines.TryGetValue(Ordered(a, b), out var shared);
                shared = shared ?? new List<Line>();
                if (shared.Count == 0) {
                    if (!acrossAxle) Hold(a, b, result);
                    continue;
                }
                var have = shared.Where(chosen.Contains).ToList();
                if (Holds(have)) continue;
                // The lines the mates name first (a concentric mate on a hole is that screw), then the farthest apart.
                var named = pair == null ? new List<Line>() : shared.Where(l => pair.mates.Any(m => m.entities.Any(e => e.IsAxis && Mathf.Abs(Vector3.Dot(e.dir, l.axis)) > 0.99f && Vector3.ProjectOnPlane(e.origin - l.center, l.axis).magnitude < OnLine))).ToList();
                var pick = new List<Line>(have);
                foreach (var l in named.Concat(shared.OrderByDescending(l => pick.Count == 0 ? 0f : pick.Min(h => (h.center - l.center).sqrMagnitude)))) {
                    if (Holds(pick)) break;
                    if (pick.Any(h => InLine(h, l))) continue;
                    if (pick.Count == 0 && named.Count == 0) {
                        // The two farthest apart.
                        var best = (x: shared[0], y: (Line)null, d: -1f);
                        foreach (var x in shared)
                        foreach (var y in shared)
                            if (x != y && !InLine(x, y) && (x.center - y.center).sqrMagnitude > best.d) best = (x, y, (x.center - y.center).sqrMagnitude);
                        pick.Add(best.x);
                        if (best.y != null) pick.Add(best.y);
                        break;
                    }
                    pick.Add(l);
                }
                foreach (var l in pick) chosen.Add(l);
            }
            // 3. Parts with no mates between them that touch: held as modelled. Not a part the mates let move (a hinge's
            // leaf touching the pin it turns on: that touch is how it was drawn, the mates say it turns).
            var moving = new HashSet<GameObject>();
            foreach (var pair in pairs)
                if (pair.kind != MateSolver.Kind.Rigid)
                    foreach (var key in new[] { pair.a, pair.b }) {
                        var p = PartOf(key);
                        if (p != null) moving.Add(p);
                    }
            // V2 (build 138): with no mates at all, a touch between what turns with a shaft (an arm bolted to its gear) and
            // the frame it turns in (the tower at the arm's pivot) isn't a hold: it jammed every arm and claw of a file
            // with no mates. Worked out as the guessing does (`TurningPairs`), with the screws in the file counted.
            // Per shaft: what's locked on it, then what's joined to that through the file's own screws (or, with no screws
            // in the file, its lines of holes) without going through what the shaft turns in. An arm lowered onto the
            // chassis, or its claw (the claw shaft turns in it, but it moves with the arm), touches the frame as drawn.
            var mechanisms = new List<HashSet<GameObject>>();
            if (pairs.Count == 0) {
                var shafts = axles.Where(a => a.GetComponent<Shaft>() != null).ToList();
                var screws = axles.Where(a => a.GetComponent<Shaft>() == null).ToList();
                var joinedBy = new List<List<GameObject>>();
                if (screws.Count > 0)
                    foreach (var screw in screws)
                        joinedBy.Add(parts.Where(p => p.GetComponent<ConnectingPart>() == null && p.GetComponentsInChildren<HoleCollider>()
                                                       .Any(h => Along(screw, h.transform.position, h.transform.forward, OnLine, 0.05f))).ToList());
                else {
                    var all = Lines(parts);
                    all.RemoveAll(line => shafts.Any(a => Through(a, line)));
                    joinedBy.AddRange(all.Select(l => l.Parts));
                }
                var neighbours = new Dictionary<GameObject, HashSet<GameObject>>();
                foreach (var on in joinedBy) {
                    foreach (var p in on) {
                        if (!neighbours.TryGetValue(p, out var set)) neighbours[p] = set = new HashSet<GameObject>();
                        set.UnionWith(on.Where(o => o != p));
                    }
                }
                foreach (var shaft in shafts) {
                    var on = parts.Where(p => p != shaft.gameObject && p.GetComponent<ConnectingPart>() == null
                                              && p.GetComponentsInChildren<HoleCollider>().Any(h => Along(shaft, h.transform.position, h.transform.forward, OnLine, 0.05f))).ToList();
                    var locked = on.Where(lockedParts.Contains).ToList();
                    if (locked.Count == 0) continue;
                    var frame = new HashSet<GameObject>(on.Except(locked));
                    // What the shaft goes through that's screwed to what turns with it (an arm bolted to its gear, the other
                    // arm bolted to the first through the claw) turns too.
                    var set = new HashSet<GameObject>(locked);
                    var queue = new Queue<GameObject>(locked);
                    while (queue.Count > 0) {
                        while (queue.Count > 0)
                            if (neighbours.TryGetValue(queue.Dequeue(), out var next))
                                foreach (var n in next)
                                    if (!frame.Contains(n) && set.Add(n)) queue.Enqueue(n);
                        foreach (var p in frame.ToList())
                            if (neighbours.TryGetValue(p, out var n) && n.Any(set.Contains)) {
                                frame.Remove(p);
                                if (set.Add(p)) queue.Enqueue(p);
                            }
                    }
                    mechanisms.Add(set);
                    if (set.Count > locked.Count) CadLog.Line("as modelled: " + set.Count + " parts turn with the shaft through " + string.Join(", ", locked.Select(Short)));
                    // V2 (build 139): what turns with the shaft is held to it (an arm to the gear it's bolted to; the file has
                    // no screws), each part to the one it lines up with. It was only worked out: the arm stayed where it
                    // was (a DR4B from Fusion didn't lift) and the drive setup saw no arm. Turning parts of other shafts in
                    // the set aren't held (that would lock two shafts together).
                    // The four-bar's pivots (`pivotPairs`, from the guessing) aren't held: they're pinned after.
                    foreach (var p in set.ToList()) {
                        if (locked.Contains(p) || IsTurning(p) || p.GetComponent<ConnectingPart>() != null || p.GetComponent<Motion.MotorDrive>() != null) continue;
                        if (!neighbours.TryGetValue(p, out var near)) continue;
                        foreach (var n in near) {
                            if (n == p || !set.Contains(n) || n.GetComponent<ConnectingPart>() != null || (IsTurning(n) && !locked.Contains(n))) continue;
                            if (pivotPairs != null && (pivotPairs.Contains((p, n)) || pivotPairs.Contains((n, p)))) continue;
                            Hold(p, n, result);
                        }
                    }
                    if (Recognizer.Debugging) Debug.Log("[CadImport]   turning set: " + string.Join(", ", set.Select(p => Id(p) + p.transform.position.ToString("F1"))) + " | frame: " + string.Join(", ", frame.Select(p => Id(p) + p.transform.position.ToString("F1"))));
                }
            }
            foreach (var (a, b) in unmated) {
                if (Turns(a) || Turns(b) || moving.Contains(a) || moving.Contains(b)) continue;
                if (mechanisms.Any(m => m.Contains(a) != m.Contains(b))) continue;
                Hold(a, b, result);
            }
            // The screws.
            foreach (var line in chosen.Where(l => !joints.Contains(l))) {
                if (!Fasten(line, result.made, false)) {
                    result.failed++;
                    // Can't screw it: held instead (it's rigid in the file).
                    var on = line.Parts;
                    for (var i = 1; i < on.Count; i++) Hold(on[0], on[i], result);
                    continue;
                }
                result.screws++;
            }
            if (result.failed > 0 && Recognizer.Debugging) Debug.Log("[CadImport] mates: " + result.failed + " couldn't be made: " + string.Join("; ", result.notes));
            return result;
        }

        /// <summary>Parts that touch and have nothing between them in the file (no mates at all): held as modelled.
        /// Parts along one axle (shafts, gears, spacers, bearings on it) are left to the axle.</summary>
        /// <param name="pivots">V2 (build 139): pairs that turn on each other (a mechanism's pivots): what turns with a shaft
        /// is held to what it lines up with, but not across these.</param>
        public static MateResult AsModelled(Dictionary<string, GameObject> partOf, HashSet<(string, string)> touching,
                                            IEnumerable<(GameObject a, GameObject b)> pivots = null) {
            pivotPairs = pivots == null ? null : new HashSet<(GameObject, GameObject)>(pivots);
            try {
                return FromMates(partOf, new List<MateSolver.Pair>(), touching, new List<string>());
            }
            finally {
                pivotPairs = null;
            }
        }

        private static HashSet<(GameObject, GameObject)> pivotPairs;

        private static void Hold(GameObject a, GameObject b, MateResult result) {
            if (a == null || b == null || a == b || CadHold.IsHeld(a, b)) return;
            CadHold.Hold(a, b, true);
            result.held++;
        }

        private static (GameObject, GameObject) Ordered(GameObject a, GameObject b) =>
            a == null || b == null ? (a, b) : a.GetInstanceID() < b.GetInstanceID() ? (a, b) : (b, a);

        private static Vector3 ClosestOn(Vector3 point, Vector3 axis, List<GameObject> on) {
            var middle = on.Aggregate(Vector3.zero, (s, p) => s + p.transform.position) / on.Count;
            return point + axis * Vector3.Dot(middle - point, axis);
        }

        private static float Size(HoleCollider c) {
            var s = c.transform.lossyScale;
            return Mathf.Min(Mathf.Abs(s.x), Mathf.Abs(s.y));
        }

        /// <summary>A square hole a shaft goes in (an HS shaft's 1/4" one), not structure's 0.182" screw holes.</summary>
        private static bool ShaftSquare(HoleCollider c) => IsSquare(c) && Size(c) >= 0.22f;

        private static bool IsSquare(HoleCollider c) => c.holeData != null && HoleShapes.instance != null && c.holeData.shape == HoleShapes.instance.GetShapeMesh("square");

        // Gears, wheels, sprockets, pulleys: they turn on an axle.
        private static bool IsTurning(GameObject part) => PartStandards.RoleOf(Id(part), part) == PartStandards.Role.Rotor;

        private static bool IsChannel(GameObject part) {
            var id = Id(part);
            return id.StartsWith("CCHL") || id.StartsWith("UCHL") || id.StartsWith("CHNL");
        }

        private static string Short(GameObject part) => Interface.PartLabels.Short(part);

        // Locked on an axle: a square hole or a clamp (collar) on its line. Such parts turn with it.
        private static bool LockedOn(GameObject part, Vector3 point, Vector3 axis) =>
            part.GetComponentsInChildren<HoleCollider>().Any(h => Mathf.Abs(Vector3.Dot(h.transform.forward, axis)) > 0.995f && Vector3.ProjectOnPlane(h.transform.position - point, axis).magnitude < OnLine
                                                                   && (IsSquare(h) || h.holeType == HoleCollider.HoleType.Clamp));

        /// <summary>V2 (build 138): shafts a file without mates leaves out (teams rarely draw them): through the middle of
        /// every gear, wheel, sprocket or pulley, and every motor's drive socket, that has no axle in it, along the run of
        /// holes on that line (`AddAxle`). Without them nothing turns: a drive can't drive. Run before screws are guessed
        /// (a line with an axle isn't a screw line).</summary>
        public static MateResult MissingAxles(List<GameObject> parts, MateResult result = null) {
            result ??= new MateResult();
            parts = parts.Where(p => p != null).Distinct().ToList();
            Physics.SyncTransforms();
            var axles = parts.Select(p => p.GetComponent<ConnectingPart>()).Where(c => c != null).ToList();
            foreach (var part in parts) {
                if (part.GetComponent<ConnectingPart>() != null) continue;
                var id = Id(part);
                var motor = id.StartsWith("MOTR") || part.GetComponent<Motion.MotorDrive>() != null;
                if (!motor && !IsTurning(part)) continue;
                HoleCollider middle;
                if (motor) middle = part.GetComponentsInChildren<HoleCollider>().FirstOrDefault(h => Mathf.Min(Mathf.Abs(h.transform.lossyScale.x), Mathf.Abs(h.transform.lossyScale.y)) > 0.3f);
                else {
                    // The hole nearest the part's middle (a wheel's or gear's hub).
                    var renderer = part.GetComponentInChildren<Renderer>();
                    var center = renderer != null ? renderer.bounds.center : part.transform.position;
                    middle = part.GetComponentsInChildren<HoleCollider>()
                                 .OrderBy(h => Vector3.ProjectOnPlane(h.transform.position - center, h.transform.forward).magnitude).FirstOrDefault();
                    if (middle != null && Vector3.ProjectOnPlane(middle.transform.position - center, middle.transform.forward).magnitude > 0.2f) middle = null;
                }
                if (middle == null) continue;
                var point = middle.transform.position;
                var axis = middle.transform.forward.normalized;
                if (axles.Any(a => Along(a, point, axis, 0.08f, 0.1f))) continue;   // already on one (its own, or one added just now)
                var holes = new List<(HoleCollider c, GameObject part, float t)>();
                foreach (var other in parts) {
                    if (other.GetComponent<ConnectingPart>() != null) continue;
                    foreach (var c in other.GetComponentsInChildren<HoleCollider>()) {
                        var ht = c.transform;
                        if (Mathf.Abs(Vector3.Dot(ht.forward, axis)) < 0.995f) continue;
                        if (Vector3.ProjectOnPlane(ht.position - point, axis).magnitude > OnLine) continue;
                        holes.Add((c, other, Vector3.Dot(ht.position - point, axis)));
                    }
                }
                // A motor's socket with nothing turning in line: no axle (it may drive a chain or nothing yet).
                var near = holes.Where(h => Mathf.Abs(h.t) < 2.5f).Select(h => h.part).Distinct().ToList();
                if (motor && !near.Any(p => p != part && IsTurning(p))) continue;
                var on = new List<GameObject> { part };
                // An axle added earlier on this line that doesn't reach (a motor turned onto it after): one longer axle.
                var short_ = axles.FirstOrDefault(a => result.made.Contains(a.gameObject) && Mathf.Abs(Vector3.Dot(a.transform.forward, axis)) > 0.995f
                                                       && Vector3.ProjectOnPlane(a.transform.position - point, axis).magnitude < 0.08f);
                if (short_ != null) {
                    var keptWith = holes.Select(h => h.part).Distinct().Where(p => CadHold.IsKept(short_.gameObject, p)).ToList();
                    on.AddRange(keptWith);
                    CadLog.Line("lengthening the shaft through " + string.Join(", ", on.Select(Short)));
                    axles.Remove(short_);
                    result.made.Remove(short_.gameObject);
                    result.axles--;
                    foreach (var p in keptWith) CadHold.Release(short_.gameObject, p);
                    Object.DestroyImmediate(short_.gameObject);
                    Physics.SyncTransforms();
                }
                var shaft = AddAxle(point, axis, holes, on, result);
                if (shaft == null) continue;
                Physics.SyncTransforms();
                var added = shaft.GetComponent<ConnectingPart>();
                if (added != null) axles.Add(added);
                CadLog.Line("added a shaft (" + Id(shaft) + ") through " + Short(part) + " at " + CadLog.F(point) + " along " + CadLog.F(axis)
                            + ": " + string.Join(", ", holes.Select(h => h.part).Distinct().Select(Short)));
            }
            return result;
        }

        /// <summary>An axle along the line through the run of holes the turning parts are in (gaps up to 2"), 1/8" past
        /// each end, high strength when a 1/4" square hole is on it; kept with every part it goes through.</summary>
        private static GameObject AddAxle(Vector3 point, Vector3 axis, List<(HoleCollider c, GameObject part, float t)> holes, List<GameObject> on, MateResult result) {
            var sorted = holes.OrderBy(h => h.t).ToList();
            var mine = sorted.Where(h => on.Contains(h.part)).ToList();
            if (mine.Count == 0) return null;
            float Lo((HoleCollider c, GameObject part, float t) h) => h.t - Mathf.Abs(h.c.transform.lossyScale.z) * 0.5f;
            float Hi((HoleCollider c, GameObject part, float t) h) => h.t + Mathf.Abs(h.c.transform.lossyScale.z) * 0.5f;
            var lo = mine.Min(Lo);
            var hi = mine.Max(Hi);
            // Grow over neighbours within 2" (the rest of the stack: bearings, spacers, the motor).
            var grew = true;
            while (grew) {
                grew = false;
                foreach (var h in sorted) {
                    if (Lo(h) >= lo && Hi(h) <= hi) continue;
                    if (Hi(h) < lo - 2f || Lo(h) > hi + 2f) continue;
                    lo = Mathf.Min(lo, Lo(h));
                    hi = Mathf.Max(hi, Hi(h));
                    grew = true;
                }
            }
            var inSpan = sorted.Where(h => Lo(h) >= lo - 0.01f && Hi(h) <= hi + 0.01f).ToList();
            var hs = inSpan.Any(h => IsSquare(h.c) && Size(h.c) > 0.2f);
            var length = Mathf.Ceil((hi - lo + 0.25f) * 8f) / 8f;
            var max = hs ? 24f : 12f;
            if (length > max) {
                result.notes.Add("An axle " + (Core.Units.Fraction(length) ?? length.ToString("0.##", CultureInfo.InvariantCulture)) + "\" long is longer than VEX makes (" + max + "\"): cut to " + max + "\"");
                length = max;
            }
            // Turned so a square hole on it fits (its faces along the hole's).
            var square = inSpan.FirstOrDefault(h => IsSquare(h.c));
            var up = square.c != null ? square.c.transform.up : Vector3.ProjectOnPlane(Vector3.up, axis).sqrMagnitude > 0.01f ? Vector3.ProjectOnPlane(Vector3.up, axis) : Vector3.ProjectOnPlane(Vector3.forward, axis);
            // Turning parts a fit left a little off the line (a 12T gear 0.05" off and 1.3° tilted) go onto it, so the
            // shaft really runs through their hub.
            foreach (var h in inSpan.GroupBy(h => h.part).Select(g => g.First())) {
                if (!IsTurning(h.part) || h.part.GetComponent<Motion.MotorDrive>() != null) continue;
                var ht = h.c.transform;
                var holeAxis = Vector3.Dot(ht.forward, axis) < 0 ? -ht.forward : ht.forward;
                var turn = Quaternion.FromToRotation(holeAxis, axis);
                var pivot = ht.position;
                var t = h.part.transform;
                t.SetPositionAndRotation(pivot + turn * (t.position - pivot), turn * t.rotation);
                t.position += Vector3.ProjectOnPlane(point - pivot, axis);
            }
            Physics.SyncTransforms();
            // Shafts are made centred on their origin.
            var middle = point + axis * ((lo + hi) * 0.5f);
            var id = "SHFT-" + (hs ? "High Strength" : "Normal") + "-" + length.ToString("0.###", CultureInfo.InvariantCulture);
            var shaft = PartsManager.GeneratePart(id, middle, Quaternion.LookRotation(axis, up));
            if (shaft == null) return null;
            result.made.Add(shaft);
            result.axles++;
            foreach (var p in inSpan.Select(h => h.part).Distinct()) CadHold.Hold(shaft, p, false);
            return shaft;
        }
    
        /// <summary>V2 (build 140, a player's Inventor DR4B: "the motors are slightly tilted, and the HS shaft collars are
        /// too"): parts a shape fit left a few degrees off. Turning parts whose hole lies on a shaft's line (a collar
        /// matched with its set screw in the body came in 6.5° tipped) get their axis exactly on the line, centred on
        /// it; a motor is turned about its shaft onto the axes of the structure it's mounted against (3° off). Only small
        /// errors (12° for the axis, 5° about it): anything bigger is how it was modelled. How many parts moved.</summary>
        public static int SquareUp(List<GameObject> parts) {
            Physics.SyncTransforms();
            var moved = 0;
            var shafts = new List<(Vector3 point, Vector3 axis, float half)>();
            foreach (var p in parts) {
                if (p == null || !Id(p).StartsWith("SHFT")) continue;
                var r = p.GetComponentInChildren<Renderer>();
                if (r == null) continue;
                var axis = p.transform.forward;
                var size = r.bounds.size;
                var half = 0.5f * Mathf.Abs(size.x * axis.x) + 0.5f * Mathf.Abs(size.y * axis.y) + 0.5f * Mathf.Abs(size.z * axis.z);
                shafts.Add((r.bounds.center, axis, half));
            }
            float Size(HoleCollider h) => Mathf.Min(Mathf.Abs(h.transform.lossyScale.x), Mathf.Abs(h.transform.lossyScale.y));
            bool OnShaft(Transform hole, float reach, out (Vector3 point, Vector3 axis, float half) line) {
                foreach (var l in shafts) {
                    var c = hole.position - l.point;
                    if (Mathf.Abs(Vector3.Dot(hole.forward, l.axis)) < Mathf.Cos(20f * Mathf.Deg2Rad)) continue;
                    if (Vector3.ProjectOnPlane(c, l.axis).magnitude > reach || Mathf.Abs(Vector3.Dot(c, l.axis)) > l.half + 0.25f) continue;
                    line = l;
                    return true;
                }
                line = default;
                return false;
            }
            bool SquareShaftAt(Transform hole, out GameObject shaft) {
                shaft = null;
                foreach (var p in parts) {
                    if (p == null || !Id(p).StartsWith("SHFT-High Strength")) continue;
                    var c = hole.position - p.transform.position;
                    var axis = p.transform.forward;
                    if (Mathf.Abs(Vector3.Dot(hole.forward, axis)) < 0.999f || Vector3.ProjectOnPlane(c, axis).magnitude > 0.02f) continue;
                    // the shaft that's really through it (two shafts can share a line end to end, turned differently)
                    var r = p.GetComponentInChildren<Renderer>();
                    if (r == null) continue;
                    var size = r.bounds.size;
                    var half = 0.5f * (Mathf.Abs(size.x * axis.x) + Mathf.Abs(size.y * axis.y) + Mathf.Abs(size.z * axis.z));
                    if (Mathf.Abs(Vector3.Dot(hole.position - r.bounds.center, axis)) > half + 0.1f) continue;
                    shaft = p;
                    return true;
                }
                return false;
            }
            void OntoLine(Transform root, Transform hole, (Vector3 point, Vector3 axis, float half) line) {
                var own = Vector3.Dot(hole.forward, line.axis) < 0f ? -hole.forward : hole.forward;
                Turn(root, Quaternion.FromToRotation(own, line.axis), hole.position);
                root.position += Vector3.ProjectOnPlane(line.point - hole.position, line.axis);
            }
            foreach (var part in parts) {
                if (part == null || part.GetComponent<ConnectingPart>() != null) continue;
                var id = Id(part);
                var motor = id.StartsWith("MOTR") || part.GetComponent<Motion.MotorDrive>() != null;
                if (!motor && !IsTurning(part) && PartStandards.RoleOf(id, part) != PartStandards.Role.AxleHolder) continue;   // (collars, bearings: AxleHolder)
                var holes = part.GetComponentsInChildren<HoleCollider>();
                var before = (part.transform.position, part.transform.rotation);
                Transform onLine = null;
                foreach (var h in holes.OrderByDescending(Size)) {
                    var size = Size(h);
                    if (motor ? size <= 0.3f : size < 0.1f || size > 0.5f) continue;
                    if (!OnShaft(h.transform, motor ? 0.3f : 0.15f, out var line)) continue;
                    OntoLine(part.transform, h.transform, line);
                    onLine = h.transform;
                    break;
                }
                if (!motor && onLine != null && Size(onLine.GetComponent<HoleCollider>()) < 0.285f && SquareShaftAt(onLine, out var shaftPart)) {
                    // a square bore on a square (HS) shaft: turn it about the shaft so its corners meet the shaft's (a round
                    // collar's outline says nothing about its turn, so the fit could leave its bore 10-20° off the shaft)
                    var axis = onLine.forward;
                    var shaftCorner = CornerAngle(shaftPart, onLine.position, axis, 0.1f, 0.2f, outermost: true);
                    var boreCorner = CornerAngle(part, onLine.position, axis, 0.11f, 0.2f, outermost: false);
                    if (!float.IsNaN(shaftCorner) && !float.IsNaN(boreCorner)) {
                        var turn = Mathf.Repeat(shaftCorner - boreCorner + 45f, 90f) - 45f;
                        if (Mathf.Abs(turn) > 0.3f) Turn(part.transform, Quaternion.AngleAxis(turn, axis), onLine.position);
                        if (Recognizer.Debugging) CadLog.Line("bore " + id + " at " + part.transform.position.ToString("F2") + ": shaft " + shaftCorner.ToString("F1") + ", bore " + boreCorner.ToString("F1") + ", turned " + turn.ToString("F1") + ", now " + CornerAngle(part, onLine.position, axis, 0.11f, 0.2f, outermost: false).ToString("F1"));
                    }
                }
                if (motor && onLine != null) {
                    // about the shaft: onto the axes of the biggest structure part it's against
                    Physics.SyncTransforms();
                    var box = Box(part);
                    box.Expand(0.3f);
                    GameObject against = null;
                    var biggest = 0f;
                    foreach (var o in parts) {
                        if (o == null || o == part || o.GetComponent<ConnectingPart>() != null || IsTurning(o) || Id(o).StartsWith("MOTR")) continue;
                        var b = Box(o);
                        if (!b.Intersects(box)) continue;
                        var volume = b.size.x * b.size.y * b.size.z;
                        if (volume > biggest) { biggest = volume; against = o.gameObject; }
                    }
                    if (against != null) {
                        var axis = onLine.forward;
                        var best = 180f;
                        foreach (var u in new[] { part.transform.right, part.transform.up, part.transform.forward }) {
                            var pu = Vector3.ProjectOnPlane(u, axis);
                            if (pu.sqrMagnitude < 0.5f) continue;
                            foreach (var w in new[] { against.transform.right, against.transform.up, against.transform.forward }) {
                                foreach (var sign in new[] { 1f, -1f }) {
                                    var pw = Vector3.ProjectOnPlane(w * sign, axis);
                                    if (pw.sqrMagnitude < 0.5f) continue;
                                    var angle = Vector3.SignedAngle(pu, pw, axis);
                                    if (Mathf.Abs(angle) < Mathf.Abs(best)) best = angle;
                                }
                            }
                        }
                        if (Mathf.Abs(best) > 0.05f && Mathf.Abs(best) <= 5f) Turn(part.transform, Quaternion.AngleAxis(best, axis), onLine.position);
                    }
                }
                if ((part.transform.position - before.position).sqrMagnitude > 1e-8f || Quaternion.Angle(part.transform.rotation, before.rotation) > 0.01f) {
                    moved++;
                    if (Recognizer.Debugging) Debug.Log("[CadImport] squared " + id + ": moved " + (part.transform.position - before.position).magnitude.ToString("F3") + "\", turned " + Quaternion.Angle(part.transform.rotation, before.rotation).ToString("F2") + "°");
                }
            }
            Physics.SyncTransforms();
            if (moved > 0) CadLog.Line("squared " + moved + " parts onto their shafts / mounts");
            return moved;
        }

        // V2: the turn about an axle of a square's corners in a part's mesh (degrees, mod 90, about axis from a reference
        // square to it), from its vertices between rMin and rMax of the line: the outermost ones (a shaft's corners) or,
        // weighted toward the farthest, the bore's; NaN when there are too few.
        private static float CornerAngle(GameObject part, Vector3 point, Vector3 axis, float rMin, float rMax, bool outermost) {
            var reference = Vector3.ProjectOnPlane(Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right, axis).normalized;
            var side = Vector3.Cross(axis, reference);
            var found = new List<(float r, float a)>();
            foreach (var mf in part.GetComponentsInChildren<MeshFilter>()) {
                var mesh = mf.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var m = mf.transform.localToWorldMatrix;
                foreach (var v in mesh.vertices) {
                    var d = Vector3.ProjectOnPlane(m.MultiplyPoint3x4(v) - point, axis);
                    var r = d.magnitude;
                    if (r < rMin || r > rMax) continue;
                    found.Add((r, Mathf.Atan2(Vector3.Dot(d, side), Vector3.Dot(d, reference))));
                }
            }
            if (found.Count < 8) return float.NaN;
            var most = 0f;
            foreach (var f in found) most = Mathf.Max(most, f.r);
            double x = 0, y = 0;
            foreach (var f in found) {
                var w = outermost ? (f.r > most - 0.01f ? 1f : 0f) : Mathf.Max(0f, f.r - (rMin + 0.015f));
                x += w * System.Math.Cos(4 * f.a); y += w * System.Math.Sin(4 * f.a);
            }
            if (x * x + y * y < 1e-9) return float.NaN;
            return (float)(System.Math.Atan2(y, x) / 4 * Mathf.Rad2Deg);
        }

        private static Bounds Box(GameObject part) {
            var renderers = part.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(part.transform.position, Vector3.zero);
            var box = renderers[0].bounds;
            foreach (var r in renderers) box.Encapsulate(r.bounds);
            return box;
        }
    }
}
