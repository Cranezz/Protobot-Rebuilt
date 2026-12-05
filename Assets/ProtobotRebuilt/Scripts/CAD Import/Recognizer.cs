using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import): one part of an imported CAD model: its triangles in the build's frame (inches,
    /// y up), and the names of the assembly it sits in ("Robot/Arm/C-Channel").</summary>
    public class CadBody {
        public string name;
        public string key;               // V2 (mates): the part this body belongs to (a .pbcad's part key; else "b<index>")
        public List<Vector3> vertices = new();
        public List<int> triangles = new();
        public Color? color;
        public ShapeSignature shape;
        public string near;              // V2 (build 138): the parts it came closest to when nothing fit (reports)
        public string Leaf => name.Contains('/') ? name.Substring(name.LastIndexOf('/') + 1) : name;
        public string Parent => name.Contains('/') ? name.Substring(0, name.LastIndexOf('/')) : "";
    }

    /// <summary>V2 (CAD import): what a group of bodies was recognized as: a Protobot part id at a pose, with how
    /// well it fits (mean distance between the two surfaces, inches), or nothing (the bodies become a custom part).</summary>
    public class CadMatch {
        public List<CadBody> bodies = new();
        public string id;                // null: not recognized
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public float fit = float.MaxValue;     // mean surface distance, inches
        public float shapeDifference;
        public string why;               // how it was found, or why not
        public List<(Vector3 point, Vector3 normal)> cuts = new();   // saw cuts to make (build frame; keep the side the normal points to)
        public string Names => string.Join(", ", bodies.Select(b => b.Leaf).Distinct());
    }

    /// <summary>V2 (CAD import): recognizes VEX parts in a CAD model by shape, whatever program or library made
    /// it and whatever the parts are called (Onshape names screws after features: "Chamfer2"). A body is compared
    /// with every Protobot part's `ShapeSignature` (box along its principal axes, gyration, volume; sized families
    /// by length), the closest few are made and fitted onto it (principal axes, the turns those allow, a spin
    /// search for round parts), and the best fit within tolerance wins. Bodies that only make a part together
    /// (Fusion's gear = gear + insert; an omni wheel in 43 pieces) are tried as their assembly, then as a seed
    /// with the bodies inside its box. Names only break ties.</summary>
    public static class Recognizer {
        public const float GoodFit = 0.035f;       // inches: the same model
        public const float LooseFit = 0.06f;       // another CAD library's model of the same part
        private const int Candidates = 6;

        public static List<CadMatch> Recognize(List<CadBody> bodies, Action<string> progress = null) {
            var results = new List<CadMatch>();
            var steps = Steps(bodies, results, progress);
            while (steps.MoveNext()) { }
            return results;
        }

        /// <summary>Recognize a part at a time: each step is one try (parts are made to measure them, so this runs
        /// on the main thread; the import window steps it between frames).</summary>
        public static System.Collections.IEnumerator Steps(List<CadBody> bodies, List<CadMatch> results, Action<string> progress = null) {
            Times.Clear();
            known.Clear();   // V2 (build 139): one import's copies only (a part that failed in an earlier import was skipped in the next)
            var w = System.Diagnostics.Stopwatch.StartNew();
            foreach (var b in bodies) b.shape ??= ShapeSignature.Of(b.vertices, b.triangles);
            Times["bodies"] = w.ElapsedMilliseconds;
            var done = 0;
            void Tell(string what) => progress?.Invoke(done + " of " + bodies.Count + " pieces · " + what);
            var left = new List<CadBody>(bodies);

            // 1. Assemblies whose bodies together make one part (a sub-assembly of 2-60 bodies, no sub-assemblies).
            foreach (var group in bodies.GroupBy(b => b.Parent).Where(g => g.Key.Length > 0 && g.Count() >= 2 && g.Count() <= 60).ToList()) {
                var members = group.ToList();
                if (members.Any(m => !left.Contains(m))) continue;
                // A product placed several times shows up as one parent name with every copy's bodies: split by
                // copies (bodies of the same leaf name) when the counts say so.
                foreach (var copy in SplitCopies(members)) {
                    Tell(Short(group.Key));
                    var match = Best(copy, group.Key);
                    if (match != null) {
                        results.Add(match);
                        foreach (var b in copy) left.Remove(b);
                        done += copy.Count;
                    }
                    yield return null;
                }
            }

            // 2. Each remaining body on its own.
            var unmatched = new List<CadBody>();
            foreach (var body in left.OrderByDescending(b => b.shape.volume).ToList()) {
                Tell(Short(body.Leaf));
                var match = Best(new List<CadBody> { body }, body.name);
                if (match != null) {
                    results.Add(match);
                    done++;
                }
                else {
                    unmatched.Add(body);
                    body.near = LastNear;
                }
                yield return null;
            }

            // 3. A body with the smaller bodies inside its box (a wheel's hub and rollers exported apart).
            // V2 (build 138): then, if that isn't a part, with the small pieces step 2 took for parts of their own
            // (an omni wheel's rollers came in as spacers) and, for VEX's own multi-body models (bodies named by the
            // product's number, 276-4840-001...: a motor's case, cap, cartridge and screws), every touching body of
            // that product.
            var single = results.Where(r => r.id != null && r.bodies.Count == 1).ToDictionary(r => r.bodies[0]);
            foreach (var seed in unmatched.OrderByDescending(b => b.shape.volume).ToList()) {
                if (!unmatched.Contains(seed)) continue;
                var box = Bounds(seed);
                box.Expand(Mathf.Max(box.size.x, box.size.y, box.size.z) * 0.12f);
                var inside = unmatched.Where(b => b != seed && b.shape.volume < seed.shape.volume && Contains(box, Bounds(b))).ToList();
                List<CadBody> group = null;
                CadMatch match = null;
                if (inside.Count > 0 && Product(seed) == null) {   // VEX's own numbered pieces: by number first (Together)
                    group = new List<CadBody> { seed };
                    group.AddRange(inside);
                    Tell(Short(seed.Leaf));
                    match = Best(group, seed.name);
                    yield return null;
                }
                if (match == null) {
                    foreach (var wider in Together(seed, box, unmatched, single.Keys).ToList()) {
                        if (Debugging) Debug.Log("[CadImport] together " + seed.Leaf + ": " + wider.Count + " bodies (" + string.Join(", ", wider.Skip(1).Select(b => b.Leaf).Take(30)) + ")");
                        if (wider.Count < 2 || (group != null && wider.Count == group.Count)) continue;
                        group = wider;
                        Tell(Short(seed.Leaf));
                        match = Best(group, seed.name);
                        yield return null;
                        if (match != null) break;
                    }
                }
                if (match != null) {
                    results.Add(match);
                    foreach (var b in group) {
                        unmatched.Remove(b);
                        if (single.TryGetValue(b, out var alone)) {
                            results.Remove(alone);
                            single.Remove(b);
                        }
                    }
                }
            }

            // V2 (build 138): small pieces hidden in a part made of several bodies (an omni wheel's roller pins) are
            // that part's: inside its box, touching one of its bodies, under 2% of its volume.
            foreach (var match in results.Where(r => r.id != null && r.bodies.Count > 2).ToList()) {
                var whole = Bounds(match.bodies[0]);
                foreach (var b in match.bodies) whole.Encapsulate(Bounds(b));
                var volume = match.bodies.Sum(b => b.shape.volume);
                var boxes = match.bodies.Select(b => { var x = Bounds(b); x.Expand(0.04f); return x; }).ToList();
                foreach (var body in unmatched.ToList()) {
                    if (body.shape.volume > volume * 0.02f || !Contains(whole, Bounds(body))) continue;
                    var own = Bounds(body);
                    if (!boxes.Any(x => x.Intersects(own))) continue;
                    match.bodies.Add(body);
                    unmatched.Remove(body);
                }
            }

            foreach (var body in unmatched)
                results.Add(new CadMatch { bodies = { body }, why = "no VEX part has this shape" });
        }

        // V2 (build 138): VEX's part numbers (276-4840-001 = piece 001 of product 276-4840).
        private static readonly System.Text.RegularExpressions.Regex PartNumber = new(@"^(\d{3}-\d{4})-(\d{3})");
        public static string Product(CadBody b) {
            var m = PartNumber.Match(b.Leaf);
            return m.Success ? m.Groups[1].Value : null;
        }
        private static string Piece(CadBody b) {
            var m = PartNumber.Match(b.Leaf);
            return m.Success ? m.Value : null;
        }

        /// <summary>V2 (build 138): the seed with the smaller bodies that may be the rest of its part: those inside its
        /// (grown) box, unmatched or taken for small parts of their own, and the bodies of the same VEX product joined to
        /// it by touching (when several copies touch, each body goes to the nearest copy's seed piece).</summary>
        private static IEnumerable<List<CadBody>> Together(CadBody seed, Bounds box, List<CadBody> unmatched, IEnumerable<CadBody> taken) {
            var pool = unmatched.Concat(taken).Where(b => b != seed && b.shape.volume < seed.shape.volume).ToList();
            var group = new List<CadBody> { seed };
            group.AddRange(pool.Where(b => Contains(box, Bounds(b))));
            var product = Product(seed);
            if (group.Count > 80) group = new List<CadBody> { seed };   // a big custom piece round many parts
            if (product == null) {
                yield return group;
                yield break;
            }
            var same = pool.Where(b => Product(b) == product).ToList();
            var boxes = same.ToDictionary(b => b, b => { var x = Bounds(b); x.Expand(0.06f); return x; });
            var seedBox = Bounds(seed);
            seedBox.Expand(0.06f);
            var joined = new List<CadBody> { seed };
            var frontier = new Queue<CadBody>();
            frontier.Enqueue(seed);
            var reached = new HashSet<CadBody> { seed };
            while (frontier.Count > 0) {
                var at = frontier.Dequeue();
                var atBox = at == seed ? seedBox : boxes[at];
                foreach (var b in same) {
                    if (reached.Contains(b) || !boxes[b].Intersects(atBox)) continue;
                    reached.Add(b);
                    joined.Add(b);
                    frontier.Enqueue(b);
                }
            }
            // Copies touching each other (motors side by side): the other copies of the seed's piece split them.
            var piece = Piece(seed);
            var others = unmatched.Where(b => b != seed && Piece(b) == piece && reached.Contains(b)).ToList();
            foreach (var o in others) joined.Remove(o);
            if (others.Count > 0)
                joined = joined.Where(b => b == seed || others.All(o => (Bounds(b).center - seedBox.center).sqrMagnitude <= (Bounds(b).center - Bounds(o).center).sqrMagnitude)).ToList();
            // The product's own bodies first, then with what else lies in the seed's box.
            yield return joined;
            foreach (var b in joined) if (!group.Contains(b)) group.Add(b);
            yield return group;
        }

        private static string Short(string name) {
            name ??= "";
            var slash = name.LastIndexOf('/');
            return slash >= 0 ? name.Substring(slash + 1) : name;
        }

        private static IEnumerable<List<CadBody>> SplitCopies(List<CadBody> members) {
            var byLeaf = members.GroupBy(b => b.Leaf).ToList();
            var copies = byLeaf.Select(g => g.Count()).Distinct().ToList();
            if (copies.Count != 1 || copies[0] == 1) {
                yield return members;
                yield break;
            }
            // n copies: give each copy one body of each leaf name, nearest to that copy's first body.
            var n = copies[0];
            var seeds = byLeaf[0].ToList();
            var groups = seeds.Select(s => new List<CadBody> { s }).ToList();
            foreach (var leaf in byLeaf.Skip(1)) {
                var free = leaf.ToList();
                foreach (var g in groups) {
                    var c = g[0].shape.centroid;
                    var near = free.OrderBy(b => (b.shape.centroid - c).sqrMagnitude).First();
                    g.Add(near);
                    free.Remove(near);
                }
            }
            foreach (var g in groups) yield return g;
        }

        public static Bounds Bounds(CadBody b) {
            var box = new Bounds(b.vertices[b.triangles[0]], Vector3.zero);
            foreach (var i in b.triangles) box.Encapsulate(b.vertices[i]);
            return box;
        }

        private static bool Contains(Bounds outer, Bounds inner) => outer.Contains(inner.min) && outer.Contains(inner.max);

        // ------------------------------------------------------------------ one group

        // Groups already recognized, by shape: copies of a part are fitted with the part the first one was.
        private static readonly Dictionary<string, (string id, bool cut, bool hinted, string near)> known = new();

        private static string ShapeKey(ShapeSignature s, int vertices) =>
            vertices + "|" + Mathf.Round(s.volume * 2000f) + "|" + Mathf.Round(s.extents.x * 200f) + "|" + Mathf.Round(s.extents.y * 200f) + "|" + Mathf.Round(s.extents.z * 200f);

        /// <summary>The best Protobot part for these bodies taken together, fitted onto them (null: none fits
        /// within `LooseFit`, or within `HintedFit` for a part its name points to).</summary>
        public static CadMatch Best(List<CadBody> group, string name) {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var b in group) {
                var start = vertices.Count;
                vertices.AddRange(b.vertices);
                foreach (var t in b.triangles) triangles.Add(start + t);
            }
            var shapeWatch = System.Diagnostics.Stopwatch.StartNew();
            var shape = group.Count == 1 ? group[0].shape : ShapeSignature.Of(vertices, triangles);
            Times["shape"] = Times.GetValueOrDefault("shape") + shapeWatch.ElapsedMilliseconds;
            var key = ShapeKey(shape, vertices.Count);
            List<(string id, float difference, bool hinted, bool cut)> shortlist;
            var fromKnown = false;
            if (known.TryGetValue(key, out var knownId)) {
                if (knownId.id == null) { LastNear = knownId.near; return null; }
                // The part the first copy was (with the name hint it had: a copy fits the same way).
                shortlist = new List<(string, float, bool, bool)> { (knownId.id, 0f, knownId.hinted, knownId.cut) };
                fromKnown = true;
            }
            else {
                shapeWatch.Restart();
                shortlist = Shortlist(shape, name);
                Times["shortlist"] = Times.GetValueOrDefault("shortlist") + shapeWatch.ElapsedMilliseconds;
            }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var sampleCount = PartSignatures.SampleCount(shape.area);
            var normals = new Vector3[sampleCount];
            var samples = PartSignatures.Sample(vertices, triangles, 0, triangles.Count / 3, sampleCount, 12345, normals);
            Times["sample"] = Times.GetValueOrDefault("sample") + watch.ElapsedMilliseconds;
            CadMatch best = null;
            Quaternion? bodyFaces = null;
            var bodyFacesDone = false;
            var tried = new List<(string id, bool hinted, bool cut, float live, PartSignatures.Model model, Quaternion r, Vector3 p, float score)>();
            foreach (var (id, difference, hinted, cut) in shortlist) {
                watch.Restart();
                var model = PartSignatures.Live(id);
                Times["live"] = Times.GetValueOrDefault("live") + watch.ElapsedMilliseconds;
                if (model?.shape == null) continue;
                var live = ShapeSignature.Difference(shape, model.shape, 0.5f);
                if (live > (hinted || cut ? 0.3f : 0.12f)) continue;
                watch.Restart();
                if (cut) {
                    // The body is the model with an end cut off: try it flush with either end.
                    var (r0, p0, s0) = Coarse(shape, samples, model);
                    var d = (model.shape.extents[0] - shape.extents[0]) * 0.5f;
                    var axis = r0 * model.shape.axis0;
                    foreach (var sign in new[] { -1f, 1f }) {
                        var p = p0 + axis * (sign * d);
                        var score = Score(Every(samples, 80), model.Grid, r0, p);
                        tried.Add((id, hinted, true, live, model, r0, p, score));
                    }
                }
                else {
                    // A part the name points to may be modelled differently (solid where ours is hollow): its flat
                    // faces give another start.
                    if (hinted && !bodyFacesDone) { bodyFaces = FaceFrame(vertices, triangles); bodyFacesDone = true; }
                    var (r, p, score) = Coarse(shape, samples, model, hinted ? bodyFaces : null);
                    tried.Add((id, hinted, false, live, model, r, p, score));
                }
                Times["coarse"] = Times.GetValueOrDefault("coarse") + watch.ElapsedMilliseconds;
            }
            // Refine the best coarse fits (and a part the name points to).
            var bestCoarse = tried.Count > 0 ? tried.Min(t => t.score) : 0f;
            foreach (var t in tried.OrderBy(t => t.score).Where((t, i) => t.hinted || i < 2 || t.score < bestCoarse * 1.25f)) {
                watch.Restart();
                var refined = Refine(shape, samples, t.model, t.r, t.p);
                if (t.hinted && bodyFaces.HasValue && t.model.Faces.HasValue) {
                    // Two different models of a boxy part (a motor): the turn that keeps their flat faces square to
                    // each other, nearest to the fit's (the fit alone tips a few degrees toward the differences).
                    var square = CubeTurns.Select(c => bodyFaces.Value * c * Quaternion.Inverse(t.model.Faces.Value))
                                          .OrderBy(q => Quaternion.Angle(q, refined.rotation)).First();
                    if (Quaternion.Angle(square, refined.rotation) < 20f) {
                        var squared = Refine(shape, samples, t.model, square, refined.position, false);
                        if (squared.fit < refined.fit * 1.25f) refined = squared;
                    }
                }
                Times["fit"] = Times.GetValueOrDefault("fit") + watch.ElapsedMilliseconds;
                var fit = refined.fit;
                List<(Vector3, Vector3)> cuts = null;
                float oddBody = 0f, oddModel = 0f, farModel = 0f;
                if (t.model.normals != null) {
                    if (t.cut) {
                        // Only the body's side needs to fit: then the faces the model hasn't are the cuts.
                        cuts = Cuts(samples, normals, t.model, refined.rotation, refined.position);
                        if (cuts == null) fit = float.MaxValue;
                    }
                    var stride = Mathf.Max(1, samples.Length / 2500);
                    oddBody = (float)OddPoints(samples, normals, t.model, refined.rotation, refined.position, stride).Count / Mathf.Max(1, samples.Length / stride);
                    oddModel = ModelOdd(samples, normals, t.model, refined.rotation, refined.position, cuts);
                    // The body may have more than the model (another library models the collar's set screw), but
                    // the model mustn't have surface the body lacks: that's a cut or a different length.
                    farModel = ModelFar(samples, t.model, refined.rotation, refined.position, cuts);
                    if (!t.hinted && cuts == null && farModel > FarLimit) fit = float.MaxValue;
                    if (cuts != null) {
                        if (farModel > FarLimit) fit = float.MaxValue;
                        else fit = Math.Max(refined.forward, RemainingReverse(samples, t.model, refined.rotation, refined.position, cuts));
                    }
                }
                if (Debugging) Debug.Log("[CadImport] " + name + " -> " + t.id + (t.hinted ? " (name)" : "") + (t.cut ? " (cut, " + (cuts?.Count ?? 0) + " cuts)" : "") + ": fit " + fit.ToString("0.0000") + " (" + refined.forward.ToString("0.0000") + " / " + refined.reverse.ToString("0.0000") + "), odd " + oddBody.ToString("0.0000") + " / " + oddModel.ToString("0.0000") + ", far " + farModel.ToString("0.0000") + ", shape " + t.live.ToString("0.000"));
                var total = fit + NamePenalty(name, t.id) + (Listed(t.id) ? 0f : 0.01f) + (t.cut ? 0.002f : 0f);
                // Ranking only: an uncut part whose surface the body partly lacks (a shallow angled cut) loses to
                // the cut one that explains it.
                if (cuts == null && !t.hinted) total += Mathf.Max(0f, oddModel - OddLimit) * 2f;
                if (fit > (t.hinted ? HintedFit : LooseFit)) continue;
                if (best == null || total < best.fit) {
                    best = new CadMatch { id = t.id, rotation = refined.rotation, position = refined.position, fit = total, shapeDifference = t.live, why = t.hinted ? "name and shape" : t.cut ? "shape, cut to length" : "shape" };
                    if (cuts != null) best.cuts = cuts;
                }
            }
            if (best == null && fromKnown) {
                // This copy doesn't fit the way the first did: look at it afresh.
                known.Remove(key);
                return Best(group, name);
            }
            LastNear = string.Join(", ", tried.OrderBy(t => t.score).Take(3).Select(t => t.id + " (coarse " + t.score.ToString("0.000") + ", shape " + t.live.ToString("0.000") + ")"));
            if (!fromKnown) known[key] = (best?.id, best != null && best.cuts.Count > 0, best != null && best.why == "name and shape", LastNear);
            if (best != null) best.bodies.AddRange(group);
            return best;
        }

        public const float HintedFit = 0.16f;
        public const float OddLimit = 0.004f;   // share of points with nothing facing the same way near
        public const float FarLimit = 0.003f;   // share of the model's points over FarDistance from the body
        public const float FarDistance = 0.12f;

        /// <summary>Share of the model's points (those the cuts keep) farther than FarDistance from the body: surface
        /// the body hasn't got (a cut, another length). Another library's model differs only by small details.</summary>
        private static float ModelFar(Vector3[] samples, PartSignatures.Model model, Quaternion rot, Vector3 pos, List<(Vector3 point, Vector3 normal)> cuts) {
            var back = new PointGrid(samples, FarDistance);   // its 3x3x3 cells reach at least FarDistance
            var far = 0;
            var n = 0;
            var stride = Mathf.Max(1, model.samples.Length / 4000);
            for (var k = 0; k < model.samples.Length; k += stride) {
                var world = rot * model.samples[k] + pos;
                if (cuts != null && cuts.Any(c => Vector3.Dot(world - c.point, c.normal) < 0.01f)) continue;
                n++;
                if (back.Nearest(world) > FarDistance) far++;
            }
            return n == 0 ? 1f : (float)far / n;
        }

        public static bool Debugging;
        public static string LastNear = "";
        public static readonly Dictionary<string, long> Times = new();

        private static Dictionary<string, bool> listed;
        private static bool Listed(string id) {
            listed ??= PartSignatures.All.GroupBy(e => e.id).ToDictionary(g => g.Key, g => g.First().listed);
            if (listed.TryGetValue(id, out var l)) return l;
            return true;   // a sized part at a size that wasn't baked
        }

        /// <summary>Forgets what earlier imports recognized (after a new bake).</summary>
        public static void Forget() {
            known.Clear();
            listed = null;
        }

        // Ids a body's name points to (CAD libraries model some parts differently: Fusion's V5 Motor is a simpler,
        // smaller model): tried with a looser fit.
        private static readonly (string pattern, string id)[] Hints = {
            (@"5\.5\s*w|exp\w* motor", "MOTR-5.5W"),
            (@"(v5|smart)\s*motor|11\s*w motor|^motor|^276-4840", "MOTR-11W"),   // V2 (build 138): VEX's own number
            (@"brain", "BRAN"),
            (@"battery(?! clip)", "BTRY"),
            (@"radio", "RDIO"),
        };

        /// <summary>The parts whose baked shape is closest (sized families at the size the length says).</summary>
        public static List<(string id, float difference, bool hinted, bool cut)> Shortlist(ShapeSignature shape, string name) {
            var all = PartSignatures.All;
            var scored = new List<(string, float, bool)>();
            foreach (var e in all.Where(e => !e.sized)) {
                var d = ShapeSignature.Difference(shape, e.shape, 0.5f);
                if (d < 0.2f) scored.Add((e.id, d, false));
            }
            foreach (var family in all.Where(e => e.sized).GroupBy(e => PartSignatures.Family(e.id))) {
                scored.AddRange(SizeFor(family.ToList(), shape));
            }
            var list = scored.OrderBy(s => s.Item2 + NamePenalty(name, s.Item1) * 2f + (Listed(s.Item1) ? 0f : 0.02f)).Take(Candidates)
                             .Select(s => (s.Item1, s.Item2, false, s.Item3)).ToList();
            var lower = (name ?? "").ToLowerInvariant();
            var leaf = lower.Contains('/') ? lower.Substring(lower.LastIndexOf('/') + 1) : lower;
            foreach (var (pattern, id) in Hints) {
                if (!System.Text.RegularExpressions.Regex.IsMatch(leaf, pattern)) continue;
                list.RemoveAll(x => x.Item1 == id);
                list.Insert(0, (id, 0f, true, false));
                break;
            }
            return list;
        }

        // A family sized by a number (holes, inches): fit length = a * size + b over its baked sizes, check the
        // cross-section, and give the id at the body's size.
        private static IEnumerable<(string, float, bool)> SizeFor(List<PartSignatures.Entry> family, ShapeSignature shape) {
            var points = family.Select(e => (size: Num(e.p2), e.shape)).Where(p => !float.IsNaN(p.size)).OrderBy(p => p.size).ToList();
            if (points.Count < 2) yield break;
            var a = points[^1];
            var b = points[points.Count / 2 == points.Count - 1 ? 0 : points.Count / 2];
            if (Mathf.Approximately(a.size, b.size)) b = points[0];
            if (Mathf.Approximately(a.size, b.size)) yield break;
            var slope = (a.shape.extents[0] - b.shape.extents[0]) / (a.size - b.size);
            if (slope <= 1e-4f) yield break;
            var offset = a.shape.extents[0] - slope * a.size;
            var size = (shape.extents[0] - offset) / slope;
            if (size < 0.5f || size > a.size * 1.6f) yield break;
            // Cross-section and volume per length must agree.
            float Rel(float x, float y) => Mathf.Abs(x - y) / Mathf.Max(0.05f, Mathf.Max(x, y));
            var cross = Rel(shape.extents[1], a.shape.extents[1]) + Rel(shape.extents[2], a.shape.extents[2]);
            var perLength = Rel(shape.volume / shape.extents[0], a.shape.volume / a.shape.extents[0]);
            var difference = (2f * cross + perLength) / 5f;
            if (difference > 0.15f) yield break;
            var whole = points.All(p => Mathf.Approximately(p.size, Mathf.Round(p.size)));
            var step = whole && family[0].type != "SHFT" ? 1f : 0.125f;   // holes, or 1/8" lengths (the saw makes exact shafts)
            var exact = Mathf.Round(size / step) * step;
            var first = family[0];
            string Id(float n) => first.type + "-" + first.p1 + "-" + n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            // A length between sizes: the next size up, cut to length (the saw's cut).
            // An angled cut ends near a size too: then that size and the next, cut, are tried as well (an uncut
            // part that leaves a flat patch of the body unexplained is refused in Best, so these can win).
            var off = Mathf.Abs(size - exact) * slope;
            var up = Mathf.Ceil(size / step - 0.02f) * step;
            if (off > 0.03f) yield return (Id(up), difference, true);
            else {
                yield return (Id(exact), difference + 0.004f, true);
                yield return (Id(exact + step), difference + 0.006f, true);
            }
            if (off < 0.12f) yield return (Id(exact), difference + off, false);
        }

        private static float Num(string s) =>
            float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : float.NaN;

        // Names only nudge: a body called "...Screw..." prefers screws when two fit equally.
        private static float NamePenalty(string name, string id) {
            if (string.IsNullOrEmpty(name)) return 0f;
            var n = name.ToLowerInvariant();
            var kind = id.Split('-')[0];
            bool Says(params string[] words) => words.Any(w => n.Contains(w));
            var penalty = 0f;
            if (Says("screw", "bolt", "chamfer") && kind == "NUT") penalty += 0.004f;
            if (Says("nut", "nylock", "keps") && kind == "SCRW") penalty += 0.004f;
            if (Says("high strength", " hs ", "hs-", "hs ") && id.Contains("Normal")) penalty += 0.003f;
            if (Says("low strength", "ls-", " ls ") && id.Contains("High Strength")) penalty += 0.003f;
            return penalty;
        }

        // ------------------------------------------------------------------ fitting a model onto a body

        /// <summary>The turn and position that lay the model on the body: their principal axes lined up (every
        /// proper sign/order the box allows), spun round a round part's axis, then nudged by nearest points.</summary>
        public static (Quaternion rotation, Vector3 position, float fit) Fit(ShapeSignature body, Vector3[] bodySamples, PartSignatures.Model model) {
            var (r, p, _) = Coarse(body, bodySamples, model);
            var refined = Refine(body, bodySamples, model, r, p);
            return (refined.rotation, refined.position, refined.fit);
        }

        /// <summary>The model's axes on the body's (every proper sign/order its box allows, spun round a round
        /// part's axis): the best of those, scored on a few points.</summary>
        public static (Quaternion rotation, Vector3 position, float score) Coarse(ShapeSignature body, Vector3[] bodySamples, PartSignatures.Model model, Quaternion? bodyFaces = null) {
            var grid = model.Grid ??= new PointGrid(model.samples, Cell(model.shape.area, model.samples.Length));
            var bodyAxes = body.AxesRotation;
            var bestFit = float.MaxValue;
            var best = (Quaternion.identity, Vector3.zero);
            var coarse = Every(bodySamples, 80);
            // Boxy parts: their biggest flat faces line up too (weight axes tip when one model is hollow: VEX's
            // motor here has its insides removed, a CAD library's is solid).
            if (bodyFaces.HasValue && model.Faces.HasValue) {
                foreach (var cube in CubeTurns) {
                    var r = bodyFaces.Value * cube * Quaternion.Inverse(model.Faces.Value);
                    var p = Place(body, model.shape, r);
                    var fit = Score(coarse, grid, r, p, bestFit);
                    if (fit < bestFit) { bestFit = fit; best = (r, p); }
                }
            }
            foreach (var axes in AxisChoices(model.shape)) {
                var turn = bodyAxes * Quaternion.Inverse(axes);   // model frame -> body frame
                var spins = RoundAxis(body, model.shape, out var axisIndex) ? 40 : 1;
                for (var s = 0; s < spins; s++) {
                    var spin = spins == 1 ? Quaternion.identity : Quaternion.AngleAxis(360f * s / spins, AxisOf(model.shape, axisIndex));
                    var r = turn * spin;
                    var p = Place(body, model.shape, r);
                    var fit = Score(coarse, grid, r, p, bestFit);
                    if (fit < bestFit) { bestFit = fit; best = (r, p); }
                }
            }
            return (best.Item1, best.Item2, bestFit);
        }

        // The 24 turns of a cube onto itself.
        private static readonly Quaternion[] CubeTurns = MakeCubeTurns();
        private static Quaternion[] MakeCubeTurns() {
            var dirs = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            var list = new List<Quaternion>();
            foreach (var x in dirs)
            foreach (var y in dirs)
                if (Mathf.Abs(Vector3.Dot(x, y)) < 0.5f) list.Add(Quaternion.LookRotation(Vector3.Cross(x, y), y));
            return list.ToArray();
        }

        /// <summary>The frame of a part's biggest flat faces (area-weighted face directions, either way round):
        /// x = the direction with most flat area, y = the most square to it. Null when there aren't two.</summary>
        public static Quaternion? FaceFrame(IList<Vector3> vertices, IList<int> triangles) {
            var dirs = new List<(Vector3 n, float area)>();
            for (var t = 0; t + 2 < triangles.Count; t += 3) {
                var a = vertices[triangles[t]];
                var c = Vector3.Cross(vertices[triangles[t + 1]] - a, vertices[triangles[t + 2]] - a);
                var area = c.magnitude;
                if (area < 1e-6f) continue;
                var n = c / area;
                var k = dirs.FindIndex(d => Mathf.Abs(Vector3.Dot(d.n, n)) > 0.996f);
                if (k < 0) {
                    if (dirs.Count < 400) dirs.Add((n, area));
                }
                else dirs[k] = (dirs[k].n, dirs[k].area + area);
            }
            if (dirs.Count < 2) return null;
            var total = dirs.Sum(d => d.area);
            var first = dirs.OrderByDescending(d => d.area).First();
            var square = dirs.Where(d => Mathf.Abs(Vector3.Dot(d.n, first.n)) < 0.05f).OrderByDescending(d => d.area).FirstOrDefault();
            if (square.area < total * 0.05f || first.area < total * 0.1f) return null;
            var y = Vector3.ProjectOnPlane(square.n, first.n).normalized;
            return Quaternion.LookRotation(Vector3.Cross(first.n, y), y);
        }

        /// <summary>Small turns about each axis and nearest-point shifts from a coarse pose, then the fit both ways
        /// (the model's surface must lie on the body's too: a part inside a bigger one fits one way).</summary>
        public static (Quaternion rotation, Vector3 position, float fit, float forward, float reverse) Refine(ShapeSignature body, Vector3[] bodySamples, PartSignatures.Model model, Quaternion rot, Vector3 pos, bool turns = true) {
            var grid = model.Grid ??= new PointGrid(model.samples, Cell(model.shape.area, model.samples.Length));
            var bestFit = float.MaxValue;
            var step = 4.5f;
            for (var round = 0; round < 6; round++) {
                var some = Every(bodySamples, round < 4 ? 250 : 700);
                bestFit = Score(some, grid, rot, pos);
                for (var k = 0; k < (turns ? 3 : 0); k++) {
                    var axis = k == 0 ? body.axis0 : k == 1 ? body.axis1 : body.axis2;
                    foreach (var sign in new[] { -1f, 1f }) {
                        var r = Quaternion.AngleAxis(sign * step, axis) * rot;
                        var p = pos + (Place(body, model.shape, r) - Place(body, model.shape, rot));
                        var fit = Score(some, grid, r, p, bestFit);
                        if (fit < bestFit) { bestFit = fit; rot = r; pos = p; }
                    }
                }
                var shifted = pos + MeanOffset(some, grid, rot, pos);
                var shiftedFit = Score(some, grid, rot, shifted, bestFit);
                if (shiftedFit < bestFit) { pos = shifted; bestFit = shiftedFit; }
                step *= 0.5f;
            }
            bestFit = Score(Every(bodySamples, 700), grid, rot, pos);
            var back = new PointGrid(bodySamples, Cell(body.area, bodySamples.Length));
            var reverse = 0f;
            var modelSome = Every(model.samples, 700);
            foreach (var m in modelSome) reverse += back.Nearest(rot * m + pos);
            reverse /= modelSome.Length;
            return (rot, pos, (bestFit + reverse) * 0.5f, bestFit, reverse);
        }

        // ------------------------------------------------------------------ cuts

        /// <summary>Faces of the body the model hasn't there (its points' normals differ from the model's nearest,
        /// or they're off its surface), grouped into planes: the cuts that make the model into the body, each as a
        /// point and the normal pointing into what's kept. Null when they don't form a few planes.</summary>
        private static List<(Vector3, Vector3)> Cuts(Vector3[] samples, Vector3[] normals, PartSignatures.Model model, Quaternion rot, Vector3 pos) {
            var inverse = Quaternion.Inverse(rot);
            var odd = OddPoints(samples, normals, model, rot, pos);
            var planes = new List<(Vector3, Vector3)>();
            var left = new HashSet<int>(odd);
            var floor = Mathf.Max(6, samples.Length / 400);
            while (left.Count >= floor && planes.Count < 6) {
                // The biggest group of odd points on one plane (seeded from a few of them).
                var bestGroup = new List<int>();
                var bestNormal = Vector3.zero;
                var tries = 0;
                foreach (var seed in left) {
                    if (++tries > 40) break;
                    var n = normals[seed];
                    var group = left.Where(j => Vector3.Dot(normals[j], n) > 0.97f && Mathf.Abs(Vector3.Dot(samples[j] - samples[seed], n)) < 0.02f).ToList();
                    if (group.Count > bestGroup.Count) { bestGroup = group; bestNormal = n; }
                }
                if (bestGroup.Count < floor) break;
                var point = Vector3.zero;
                var normal = Vector3.zero;
                foreach (var j in bestGroup) { point += samples[j]; normal += normals[j]; }
                point /= bestGroup.Count;
                normal.Normalize();
                planes.Add((point, -normal));   // keep what's behind the cut face
                foreach (var j in bestGroup) left.Remove(j);
            }
            // Most odd points must be on the cut faces (the rest: noise, different detail).
            if (planes.Count == 0 || left.Count > Mathf.Max(floor * 3, odd.Count / 3)) return null;
            return planes;
        }

        /// <summary>The body's points (indices) with no point of the model facing the same way within OddDistance.</summary>
        private static List<int> OddPoints(Vector3[] samples, Vector3[] normals, PartSignatures.Model model, Quaternion rot, Vector3 pos, int step = 1) {
            var inverse = Quaternion.Inverse(rot);
            var odd = new List<int>();
            for (var i = 0; i < samples.Length; i += step)
                if (!model.Grid.HasCompatible(inverse * (samples[i] - pos), inverse * normals[i], model.normals, OddDistance)) odd.Add(i);
            return odd;
        }

        public const float OddDistance = 0.08f;   // samples are ~0.04" apart at random: 0.04 left gaps

        /// <summary>Share of the model's points (after the cuts) with no point of the body facing the same way near.</summary>
        private static float ModelOdd(Vector3[] samples, Vector3[] normals, PartSignatures.Model model, Quaternion rot, Vector3 pos, List<(Vector3 point, Vector3 normal)> cuts) {
            var back = new PointGrid(samples, 0.08f);
            var odd = 0;
            var n = 0;
            var stride = Mathf.Max(1, model.samples.Length / 2500);
            for (var k = 0; k < model.samples.Length; k += stride) {
                var world = rot * model.samples[k] + pos;
                if (cuts != null && cuts.Any(c => Vector3.Dot(world - c.point, c.normal) < 0.01f)) continue;   // cut off, or on the cut
                n++;
                if (!back.HasCompatible(world, rot * model.normals[k], normals, OddDistance)) odd++;
            }
            return n == 0 ? 1f : (float)odd / n;
        }

        // The model's surface left after the cuts, measured against the body.
        private static float RemainingReverse(Vector3[] samples, PartSignatures.Model model, Quaternion rot, Vector3 pos, List<(Vector3 point, Vector3 normal)> cuts) {
            var back = new PointGrid(samples, 0.08f);
            var total = 0f;
            var n = 0;
            foreach (var m in Every(model.samples, 1500)) {
                var world = rot * m + pos;
                if (cuts.Any(c => Vector3.Dot(world - c.point, c.normal) < -0.01f)) continue;
                total += back.Nearest(world);
                n++;
            }
            return n == 0 ? float.MaxValue : total / n;
        }

        private static Vector3[] Every(Vector3[] points, int count) =>
            points.Length <= count ? points : points.Where((_, i) => i % (points.Length / count) == 0).ToArray();

        // A grid cell about twice the samples' spacing.
        private static float Cell(float area, int samples) => Mathf.Clamp(2f * Mathf.Sqrt(area / Mathf.Max(1, samples)), 0.03f, 0.3f);

        private static Vector3 AxisOf(ShapeSignature s, int k) => k == 0 ? s.axis0 : k == 1 ? s.axis1 : s.axis2;

        // The model's axes in every order/sign its box can't tell apart, as rotations (x = first axis ...).
        private static IEnumerable<Quaternion> AxisChoices(ShapeSignature m) {
            var a = new[] { m.axis0, m.axis1, m.axis2 };
            var orders = new List<int[]> { new[] { 0, 1, 2 } };
            bool Same(int i, int j) => Mathf.Abs(m.extents[i] - m.extents[j]) < 0.04f * Mathf.Max(m.extents[i], 0.1f);
            if (Same(0, 1)) orders.Add(new[] { 1, 0, 2 });
            if (Same(1, 2)) orders.Add(new[] { 0, 2, 1 });
            if (Same(0, 1) && Same(1, 2)) {
                orders.Add(new[] { 1, 2, 0 }); orders.Add(new[] { 2, 0, 1 }); orders.Add(new[] { 2, 1, 0 });
            }
            foreach (var o in orders)
            foreach (var sx in new[] { 1f, -1f })
            foreach (var sy in new[] { 1f, -1f }) {
                var x = a[o[0]] * sx;
                var y = a[o[1]] * sy;
                var z = Vector3.Cross(x, y);
                yield return Quaternion.LookRotation(z, y);
            }
        }

        // A round part (wheel, gear, spacer, shaft): two equal gyrations; its third axis is the one to spin about.
        private static bool RoundAxis(ShapeSignature body, ShapeSignature model, out int axis) {
            axis = 0;
            bool Equal(float x, float y) => Mathf.Abs(x - y) < 0.03f * Mathf.Max(x, 0.02f);
            if (Equal(model.gyration[1], model.gyration[2])) { axis = 0; return true; }
            if (Equal(model.gyration[0], model.gyration[1])) { axis = 2; return true; }
            if (Equal(model.gyration[0], model.gyration[2])) { axis = 1; return true; }
            return false;
        }

        // The position putting the model's centroid on the body's.
        private static Vector3 Place(ShapeSignature body, ShapeSignature model, Quaternion r) => body.centroid - r * model.centroid;

        private static float Score(Vector3[] bodySamples, PointGrid grid, Quaternion r, Vector3 p, float stopAbove = float.MaxValue) {
            var inverse = Quaternion.Inverse(r);
            var total = 0f;
            var limit = stopAbove * bodySamples.Length;
            foreach (var b in bodySamples) {
                total += grid.Nearest(inverse * (b - p));
                if (total > limit) return float.MaxValue;   // already worse than the best so far
            }
            return total / bodySamples.Length;
        }

        private static Vector3 MeanOffset(Vector3[] bodySamples, PointGrid grid, Quaternion r, Vector3 p) {
            var inverse = Quaternion.Inverse(r);
            var sum = Vector3.zero;
            var n = 0;
            foreach (var b in bodySamples) {
                var local = inverse * (b - p);
                var near = grid.NearestPoint(local, out var d);
                if (d > 0.2f) continue;
                sum += r * (local - near);
                n++;
            }
            return n > 0 ? sum / n : Vector3.zero;
        }

        /// <summary>Nearest-point lookups on a fixed point set (a hash grid).</summary>
        public class PointGrid {
            private readonly Dictionary<Vector3Int, List<Vector3>> cells = new();
            private readonly float size;
            private readonly Vector3[] source;
            public PointGrid(IEnumerable<Vector3> points, float cell) {
                size = cell;
                source = points as Vector3[] ?? points.ToArray();
                foreach (var p in source) {
                    var key = Key(p);
                    if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<Vector3>();
                    list.Add(p);
                }
            }
            private Vector3Int Key(Vector3 p) => new(Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.y / size), Mathf.FloorToInt(p.z / size));
            private Dictionary<Vector3Int, List<int>> indices;

            /// <summary>The index (in the points given) of the nearest point, -1 if none near.</summary>
            public int NearestIndex(Vector3 p, out float distance) {
                if (indices == null) {
                    indices = new Dictionary<Vector3Int, List<int>>();
                    for (var i = 0; i < source.Length; i++) {
                        var k = Key(source[i]);
                        if (!indices.TryGetValue(k, out var list)) indices[k] = list = new List<int>();
                        list.Add(i);
                    }
                }
                var key = Key(p);
                var best = float.MaxValue;
                var index = -1;
                for (var x = -1; x <= 1; x++)
                for (var y = -1; y <= 1; y++)
                for (var z = -1; z <= 1; z++) {
                    if (!indices.TryGetValue(key + new Vector3Int(x, y, z), out var list)) continue;
                    foreach (var i in list) {
                        var d = (source[i] - p).sqrMagnitude;
                        if (d < best) { best = d; index = i; }
                    }
                }
                distance = index < 0 ? float.MaxValue : Mathf.Sqrt(best);
                return index;
            }

            /// <summary>Whether a point facing about the same way (normals of the grid's points given) lies within
            /// `radius` of p. Thin walls: the nearest point may be the wall's other face.</summary>
            public bool HasCompatible(Vector3 p, Vector3 n, Vector3[] normals, float radius) {
                NearestIndex(p, out _);   // makes the index
                var key = Key(p);
                var reach = Mathf.CeilToInt(radius / size);
                var r2 = radius * radius;
                for (var x = -reach; x <= reach; x++)
                for (var y = -reach; y <= reach; y++)
                for (var z = -reach; z <= reach; z++) {
                    if (!indices.TryGetValue(key + new Vector3Int(x, y, z), out var list)) continue;
                    foreach (var i in list)
                        if ((source[i] - p).sqrMagnitude <= r2 && (Vector3.Dot(normals[i], n) > 0.5f || normals[i] == Vector3.zero || n == Vector3.zero)) return true;
                }
                return false;
            }

            public float Nearest(Vector3 p) {
                NearestPoint(p, out var d);
                return d;
            }
            public Vector3 NearestPoint(Vector3 p, out float distance) {
                var key = Key(p);
                var best = float.MaxValue;
                var point = p;
                for (var r = 1; r <= 3; r++) {
                    for (var x = -r; x <= r; x++)
                    for (var y = -r; y <= r; y++)
                    for (var z = -r; z <= r; z++) {
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Max(Mathf.Abs(y), Mathf.Abs(z))) != r && r > 1) continue;
                        if (!cells.TryGetValue(key + new Vector3Int(x, y, z), out var list)) continue;
                        foreach (var q in list) {
                            var d = (q - p).sqrMagnitude;
                            if (d < best) { best = d; point = q; }
                        }
                    }
                    if (best < (r * size) * (r * size)) break;
                }
                distance = best == float.MaxValue ? 3 * size + 0.5f : Mathf.Sqrt(best);
                return point;
            }
        }
    }
}
