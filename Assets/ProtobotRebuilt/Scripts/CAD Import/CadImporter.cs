using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Protobot.Custom;
using Protobot.InputEvents;
using Protobot.Interface;
using Protobot.StateSystems;
using SFB;
using TMPro;
using UnityEngine;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import, `Docs/CAD import concept.md`): File > Import robot from CAD…: reads a model file
    /// that keeps its parts apart (glTF/GLB, 3MF, OBJ; STEP not yet), recognizes every VEX part in it (`Recognizer`), shows
    /// what it found and adds the parts to the build as Protobot parts (one undo step), the rest as custom parts
    /// made from the file's own shapes (cut or changed parts keep their shape that way).</summary>
    public static class CadImporter {
        public enum Up { Z, Y, X }

        /// <summary>V2 (build 139): not ready for players yet (the owner's call): joining by the file's mates and guessing
        /// screws from lined-up holes. Off, every import is held as modelled and the window says both are coming soon.
        /// Tests switch them on.</summary>
        public static bool MatesReady = false, GuessReady = false;
        public static bool HasUnusedMates(Extras extras) => !MatesReady && extras != null && extras.fromAssembly && extras.mates.Count > 0;

        public static readonly string[] Extensions = { "glb", "gltf", "obj", "3mf", CadAssembly.Extension };

        /// <summary>V2 (mates): what a file with mates adds to its bodies: the mates and grounded parts (build frame),
        /// what the reader couldn't read, which program made it.</summary>
        public class Extras {
            public readonly List<CadMate> mates = new();
            public readonly List<string> grounded = new();
            public readonly List<string> notes = new();
            public readonly List<List<string>> groups = new();   // rigid sub-assemblies (part keys)
            public bool fromAssembly;      // a .pbcad (mates known, even if there are none)
            /// <summary>Joined by its mates (an assembly with none, like a STEP brought into SOLIDWORKS with every part
            /// fixed, is joined like a plain file).</summary>
            public bool HasMates => MatesReady && fromAssembly && mates.Count > 0;
            public string source = "";
            public Up up = Up.Y;
        }

        /// <summary>The file's parts in the build's frame (inches, y up; CAD files are right-handed, so one axis
        /// is flipped), sitting on the grid round the origin.</summary>
        public static List<CadBody> Read(string path, Up up, out string error) => Read(path, up, out error, out _);

        public static List<CadBody> Read(string path, Up up, out string error, out Extras extras) {
            error = null;
            extras = new Extras { up = up };
            if (Path.GetExtension(path).TrimStart('.').ToLowerInvariant() == CadAssembly.Extension) return ReadAssembly(path, out error, extras);
            var file = ModelImport.Read(path);
            if (file.error != null) {
                error = file.error;
                return null;
            }
            if (file.bodies.Count == 0) {
                error = "That file has no separate parts in it: export the whole robot as one file that keeps its bodies apart (glTF, 3MF, or OBJ with one group per body)";
                return null;
            }
            var scale = ModelImport.InchesPer(file.unit);
            CadLog.Line("read " + Path.GetExtension(path).ToLowerInvariant() + ": " + file.bodies.Count + " bodies, " + file.triangles.Count / 3 + " triangles, unit " + file.unit + ", up " + up);   // V2 (build 138)
            var axes = Axes(up);
            Vector3 Convert(Vector3 v) => axes.MultiplyVector(v) * scale;
            var bodies = new List<CadBody>();
            foreach (var b in file.bodies) {
                var body = new CadBody { name = b.name, color = b.color, key = "b" + bodies.Count };
                var map = new Dictionary<int, int>();
                for (var t = b.start * 3; t < (b.start + b.count) * 3; t++) {
                    var i = file.triangles[t];
                    if (!map.TryGetValue(i, out var j)) {
                        map[i] = j = body.vertices.Count;
                        body.vertices.Add(Convert(file.vertices[i]));
                    }
                    body.triangles.Add(j);
                }
                if (body.triangles.Count < 3) continue;
                Outward(body);
                bodies.Add(body);
            }
            // V2 (build 138): some exports put a part's copies all in one place (instances without their placement):
            // two bodies with the same mesh in the same place are one.
            var seen = new HashSet<string>();
            var twice = 0;
            bodies.RemoveAll(b => {
                var box = Recognizer.Bounds(b);
                var key = b.triangles.Count + "|" + Vector3Int.RoundToInt(box.center * 1000f) + "|" + Vector3Int.RoundToInt(box.size * 1000f);
                if (seen.Add(key)) return false;
                twice++;
                return true;
            });
            if (twice > 0) {
                CadLog.Warn(twice + " bodies were in the file twice in the same place: kept once");
                extras.notes.Add(twice + " pieces were in the file more than once in the same place (kept once): if your robot has parts missing, export it again");
            }
            Ground(bodies, null);
            return bodies;
        }

        // V2 (mates): a .pbcad (parts with their own meshes and poses, mates, grounded parts).
        private static List<CadBody> ReadAssembly(string path, out string error, Extras extras) {
            error = null;
            CadAssembly.Contents contents;
            try {
                contents = CadAssembly.Read(path);
            }
            catch (System.Exception e) {
                error = "That file can't be read: " + e.Message;
                return null;
            }
            extras.fromAssembly = true;
            extras.source = contents.data.source ?? "";
            CadLog.Line("read .pbcad from " + extras.source + ": " + (contents.data.parts?.Count ?? 0) + " parts, " + (contents.data.mates?.Count ?? 0) + " mates");   // V2 (build 138)
            extras.notes.AddRange(contents.data.notes ?? new List<string>());
            extras.up = contents.up;
            var axes = Axes(contents.up);
            Vector3 Point(Vector3 v) => axes.MultiplyVector(v);
            var bodies = new List<CadBody>();
            foreach (var (key, name, vertices, triangles, color) in contents.parts) {
                var body = new CadBody { name = name, key = key, color = color };
                body.vertices.AddRange(vertices.Select(Point));
                body.triangles.AddRange(triangles);
                Outward(body);
                bodies.Add(body);
            }
            if (bodies.Count == 0) {
                error = "That file has no parts in it";
                return null;
            }
            foreach (var mate in contents.mates) {
                CadAssembly.Transform(mate, Point, Point);
                extras.mates.Add(mate);
            }
            extras.grounded.AddRange(contents.data.grounded ?? new List<string>());
            foreach (var group in contents.data.groups ?? new List<CadAssembly.GroupData>())
                if (group.keys != null && group.keys.Count > 1) extras.groups.Add(group.keys);
            Ground(bodies, null, extras.mates);
            return bodies;
        }

        // Faces outward as Unity's meshes are (positive volume).
        private static void Outward(CadBody body) {
            {
                // Faces outward as Unity's meshes are (positive volume): the axis swap mirrors the winding, and
                // the recognizer compares which way faces point.
                double signed = 0;
                for (var t = 0; t < body.triangles.Count; t += 3) {
                    var a = body.vertices[body.triangles[t]];
                    signed += Vector3.Dot(a, Vector3.Cross(body.vertices[body.triangles[t + 1]] - a, body.vertices[body.triangles[t + 2]] - a));
                }
                if (signed < 0)
                    for (var t = 0; t < body.triangles.Count; t += 3)
                        (body.triangles[t + 1], body.triangles[t + 2]) = (body.triangles[t + 2], body.triangles[t + 1]);
            }
        }

        /// <summary>The up axis a format usually has (glTF and OBJ: y; 3MF, STL: z).</summary>
        public static Up GuessUp(string path) {
            var extension = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
            return extension is "3mf" or "stl" ? Up.Z : Up.Y;
        }

        /// <summary>V2 (build 139): the up axis the robot's own parts say, or `current` when they don't say clearly. Files
        /// don't always know (a robot modelled Z up in Fusion, saved from Inventor, says Y and lay on its side). Drive wheels
        /// all stand on the floor at one height, square to it; without them, shafts run sideways (most of a robot's shaft
        /// length running up and down means the axis is wrong; then the axis its structure runs along least).</summary>
        public static Up PartsUp(List<CadMatch> matches, Up current, out string why) {
            why = null;
            var known = matches.Where(m => m.id != null && m.bodies.Count > 0).ToList();
            if (known.Count < 4) return current;
            var axes = Axes(current);
            Vector3 Unity(Up u) => axes.MultiplyVector(u == Up.Z ? Vector3.forward : u == Up.Y ? Vector3.up : Vector3.right).normalized;
            var all = new[] { Up.Z, Up.Y, Up.X };
            var lowest = all.ToDictionary(u => u, u => known.SelectMany(m => m.bodies).SelectMany(b => b.vertices).Min(v => Vector3.Dot(v, Unity(u))));

            // Drive wheels: at least three square to the axis with their bottoms at the robot's lowest point, level together.
            var wheels = known.Where(m => IsWheelId(m.id)).Select(Principal).ToList();
            var standing = all.ToDictionary(u => u, u => {
                var c = Unity(u);
                var bottoms = wheels.Where(w => Mathf.Abs(Vector3.Dot(w.thin, c)) < 0.2f).Select(w => w.points.Min(v => Vector3.Dot(v, c)))
                                    .Where(y => y - lowest[u] < 0.5f).ToList();
                return bottoms.Count >= 3 && bottoms.Max() - bottoms.Min() < 0.3f ? bottoms.Count : 0;
            });
            var best = all.OrderByDescending(u => standing[u]).First();
            if (standing[best] >= 3 && all.Count(u => standing[u] == standing[best]) == 1) {
                if (best != current) why = standing[best] + " wheels stand level on the floor with " + best + " up";
                return best;
            }
            if (standing[current] > 0) return current;

            // Shafts and long structure: length along each axis.
            var longParts = known.Select(Principal).Where(p => p.length > 3f * p.width && p.length > 1.5f).ToList();
            var shafts = known.Where(m => m.id.StartsWith("SHFT") || m.id.Contains("Shaft")).Select(Principal).ToList();
            var shaftLength = shafts.Sum(s => s.length);
            if (shaftLength < 3f) return current;
            float AlongShafts(Up u) => shafts.Sum(s => s.length * Mathf.Abs(Vector3.Dot(s.axis, Unity(u)))) / shaftLength;
            if (AlongShafts(current) < 0.6f) return current;
            float Structure(Up u) => longParts.Sum(p => p.length * Mathf.Abs(Vector3.Dot(p.axis, Unity(u))));
            var other = all.Where(u => u != current && AlongShafts(u) < 0.4f).OrderBy(Structure).FirstOrDefault();
            if (other == current || AlongShafts(other) >= 0.4f) return current;
            why = "its shafts ran up and down with " + current + " up";
            return other;
        }

        private static bool IsWheelId(string id) =>
            id.StartsWith("OMNI-") || id.StartsWith("TWHL-") || id.StartsWith("MECN")
            || (id.StartsWith("VX") && (id.Contains("WHEEL") || id.Contains("OMNI") || id.Contains("TIRE") || id.Contains("MECANUM")) && !id.Contains("FLEX"));

        // A match's points (every body), its long axis and length, its thinnest axis, its width across the long axis.
        private static (List<Vector3> points, Vector3 axis, float length, Vector3 thin, float width) Principal(CadMatch m) {
            var points = m.bodies.SelectMany(b => b.vertices).ToList();
            var mean = Vector3.zero;
            foreach (var p in points) mean += p;
            mean /= Mathf.Max(1, points.Count);
            float xx = 0, xy = 0, xz = 0, yy = 0, yz = 0, zz = 0;
            foreach (var p in points) {
                var d = p - mean;
                xx += d.x * d.x; xy += d.x * d.y; xz += d.x * d.z; yy += d.y * d.y; yz += d.y * d.z; zz += d.z * d.z;
            }
            Vector3 Times(Vector3 v) => new(xx * v.x + xy * v.y + xz * v.z, xy * v.x + yy * v.y + yz * v.z, xz * v.x + yz * v.y + zz * v.z);
            Vector3 Power(System.Func<Vector3, Vector3> f) {
                var v = new Vector3(0.577f, 0.581f, 0.574f);
                for (var i = 0; i < 60; i++) {
                    var next = f(v);
                    if (next.sqrMagnitude < 1e-12f) break;
                    v = next.normalized;
                }
                return v;
            }
            var axis = Power(Times);
            var top = Vector3.Dot(axis, Times(axis));
            var thin = Power(v => top * v - Times(v));   // the smallest spread: a wheel's axle
            float Range(Vector3 dir) {
                float lo = float.MaxValue, hi = float.MinValue;
                foreach (var p in points) {
                    var t = Vector3.Dot(p, dir);
                    lo = Mathf.Min(lo, t);
                    hi = Mathf.Max(hi, t);
                }
                return hi - lo;
            }
            var side = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var width = Mathf.Max(Range(side), Range(Vector3.Cross(axis, side)));
            return (points, axis, Range(axis), thin, width);
        }

        // The file's axes onto the build's (y up). Each mirrors (CAD is right-handed, Unity left-handed).
        private static Matrix4x4 Axes(Up up) {
            var m = Matrix4x4.zero;
            m[3, 3] = 1f;
            switch (up) {
                case Up.Z: m[0, 0] = 1f; m[1, 2] = 1f; m[2, 1] = 1f; break;    // (x, z, y)
                case Up.Y: m[0, 0] = 1f; m[1, 1] = 1f; m[2, 2] = -1f; break;   // (x, y, -z)
                default: m[0, 1] = 1f; m[1, 0] = 1f; m[2, 2] = 1f; break;      // (y, x, z)
            }
            return m;
        }

        /// <summary>The bodies and what was found on them, read with another up axis (a turn of the whole robot:
        /// nothing needs recognizing again), then put back on the grid.</summary>
        public static void Reorient(List<CadBody> bodies, List<CadMatch> matches, Up from, Up to, List<CadMate> mates = null) {
            if (from == to) return;
            var turn = Axes(to) * Axes(from).transpose;   // a proper turn: two mirrors
            var rotation = turn.rotation;
            foreach (var b in bodies)
                for (var i = 0; i < b.vertices.Count; i++) b.vertices[i] = turn.MultiplyVector(b.vertices[i]);
            foreach (var m in matches) {
                m.position = turn.MultiplyVector(m.position);
                m.rotation = rotation * m.rotation;
                for (var k = 0; k < m.cuts.Count; k++) m.cuts[k] = (turn.MultiplyVector(m.cuts[k].point), turn.MultiplyVector(m.cuts[k].normal));
            }
            if (mates != null) foreach (var mate in mates) CadAssembly.Transform(mate, v => turn.MultiplyVector(v), v => turn.MultiplyVector(v));
            Ground(bodies, matches, mates);
        }

        // On the grid: the lowest point at y = 0, the middle over the origin.
        private static void Ground(List<CadBody> bodies, List<CadMatch> matches, List<CadMate> mates = null) {
            var box = Recognizer.Bounds(bodies[0]);
            foreach (var b in bodies) box.Encapsulate(Recognizer.Bounds(b));
            var shift = new Vector3(-box.center.x, -box.min.y, -box.center.z);
            foreach (var b in bodies)
                for (var i = 0; i < b.vertices.Count; i++) b.vertices[i] += shift;
            if (mates != null) foreach (var mate in mates) CadAssembly.Transform(mate, v => v + shift, v => v);
            if (matches == null) return;
            foreach (var m in matches) {
                m.position += shift;
                for (var k = 0; k < m.cuts.Count; k++) m.cuts[k] = (m.cuts[k].point + shift, m.cuts[k].normal);
            }
        }

        // ------------------------------------------------------------------ adding to the build

        public class Placed {
            public List<GameObject> parts = new();
            public int recognized, custom, screws, pivots, axles, held, slides;
            public readonly List<string> notes = new();
        }

        /// <summary>How parts are joined when the file has no mates: held where they touch (nothing made up), or
        /// screws guessed from the holes that line up (`Fastening.Run`).</summary>
        public enum Joining { AsModelled, Guess, None }

        /// <summary>Makes the parts (recognized ones as Protobot parts, the rest as custom parts) in one undo step.
        /// A file with mates (`extras.fromAssembly`) is joined by its mates; any other by `joining`.</summary>
        public static Placed Place(List<CadMatch> matches, string source, bool addScrews = true) =>
            Place(matches, source, addScrews ? Joining.Guess : Joining.None, null);

        public static Placed Place(List<CadMatch> matches, string source, Joining joining, Extras extras) {
            var placed = new Placed();
            CadDrive.GuessedLinks.Clear();   // V2 (build 139): this import's screws only
            var customs = new Dictionary<string, (CustomPartData data, ShapeSignature shape, PartSignatures.Model model)>();
            var loose = new List<GameObject>();
            var partOf = new Dictionary<string, GameObject>();
            var clock = System.Diagnostics.Stopwatch.StartNew();   // V2 (build 140): each stage's time in the import's log
            void Mark(string what) { CadLog.Line("add: " + what + " " + clock.ElapsedMilliseconds + " ms"); clock.Restart(); }
            foreach (var match in matches) {
                GameObject part = null;
                if (match.id != null) {
                    part = PartsManager.GeneratePart(match.id, match.position, match.rotation);
                    if (part != null) {
                        placed.recognized++;
                        ApplyCuts(part, match.cuts);
                        if (match.fit > Recognizer.GoodFit) loose.Add(part);
                    }
                }
                if (part == null) {
                    part = MakeCustom(match, source, customs);
                    if (part != null) placed.custom++;
                }
                if (part != null) {
                    placed.parts.Add(part);
                    foreach (var b in match.bodies) partOf[b.key ?? b.name] = part;
                }
            }
            Mark("made the parts");
            if (placed.parts.Count > 1 && (extras == null || !extras.HasMates) && joining != Joining.None) {
                // V2 (build 138): shafts the file leaves out, so wheels, gears and motors turn
                var axled = Fastening.MissingAxles(placed.parts);
                foreach (var part in loose) Fastening.AimSocket(part, placed.parts.Concat(axled.made).ToList());
                Fastening.MissingAxles(placed.parts.Concat(axled.made).ToList(), axled);
                placed.parts.AddRange(axled.made.Where(m => m != null));
                placed.axles += axled.axles;
            }
            Mark("axles");
            // V2 (build 140): collars, gears and motors a fit left a few degrees off, squared onto their shafts and mounts
            if (placed.parts.Count > 1) {
                foreach (var part in loose) Fastening.AimSocket(part, placed.parts);
                Fastening.SquareUp(placed.parts);
            }
            Mark("squared");
            if (placed.parts.Count > 1) {
                if (extras != null && extras.HasMates) {
                    foreach (var part in loose) Fastening.AimSocket(part, placed.parts);
                    var touching = CadContacts.Touching(matches.SelectMany(m => m.bodies).ToList(), b => b.key ?? b.name);
                    var pairs = MateSolver.Pairs(extras.mates);
                    // A part mated rigidly to the assembly itself (a SolidWorks "fixed" by mates) is grounded.
                    var grounded = new HashSet<string>(extras.grounded);
                    foreach (var pair in pairs)
                        if (pair.kind == MateSolver.Kind.Rigid && (pair.a == "ground" || pair.b == "ground")) grounded.Add(pair.a == "ground" ? pair.b : pair.a);
                    if (Recognizer.Debugging) foreach (var pair in pairs) Debug.Log("[CadImport] mates " + pair + " (" + pair.mates.Count + " mates)");
                    var joined = Fastening.FromMates(partOf, pairs, touching, grounded, extras.groups);
                    Take(placed, joined);
                }
                else if (joining == Joining.Guess) {
                    var fastened = Fastening.Run(placed.parts, loose);
                    CadDrive.GuessedLinks.AddRange(fastened.links);
                    placed.parts.AddRange(fastened.made);
                    placed.screws += fastened.screws;
                    placed.pivots += fastened.pivots;
                }
                else if (joining == Joining.AsModelled) {
                    foreach (var part in loose) Fastening.AimSocket(part, placed.parts);
                    Mark("sockets");
                    var touching = CadContacts.Touching(matches.SelectMany(m => m.bodies).ToList(), b => b.key ?? b.name);
                    Mark("touching pairs");
                    // V2 (build 139): a mechanism's pivots where the guessing would put joint screws (a DR4B's four-bar
                    // corners), as pins: held as modelled its lower arms swung and the rest of the lift stayed put.
                    var pivots = Fastening.GuessPivots(placed.parts);
                    Mark("pivots");
                    Take(placed, Fastening.AsModelled(partOf, touching, pivots.Select(x => (x.a, x.b))));
                    Mark("held as modelled");
                    foreach (var (a, b, point, axis) in pivots) {
                        CadHold.Release(a, b);
                        CadHold.Pin(a, b, point, axis);
                        placed.pivots++;
                        CadLog.Line("as modelled: pivot between " + Interface.PartLabels.Short(a) + " and " + Interface.PartLabels.Short(b) + " at " + point.ToString("F2"));
                    }
                    // V2 (build 139): parts not touching the rest (a file without its spacers and standoffs) are held by nothing
                    // and fall when simulated: say which, and what to do
                    // (groups joined by touches and pivots; everything outside the biggest one is held to nothing)
                    var links = new Dictionary<GameObject, List<GameObject>>();
                    void Link(GameObject a, GameObject b) {
                        if (a == null || b == null || a == b) return;
                        if (!links.TryGetValue(a, out var la)) links[a] = la = new List<GameObject>();
                        if (!links.TryGetValue(b, out var lb)) links[b] = lb = new List<GameObject>();
                        la.Add(b);
                        lb.Add(a);
                    }
                    foreach (var (ka, kb) in touching)
                        if (partOf.TryGetValue(ka, out var pa) && partOf.TryGetValue(kb, out var pb)) Link(pa, pb);
                    foreach (var (a, b, _, _) in pivots) Link(a, b);
                    // shafts the import added (the file left them out) join what they go through
                    var fileParts = new HashSet<GameObject>(partOf.Values.Where(x => x != null));
                    foreach (var added in placed.parts.Where(x => x != null && !fileParts.Contains(x)).Select(x => x.GetComponent<ConnectingPart>()).Where(c => c != null))
                        foreach (var through in fileParts)
                            if (Fastening.OnShaft(added, through)) Link(added.gameObject, through);
                    var groups = new List<List<GameObject>>();
                    Mark("shaft links");
                    var grouped = new HashSet<GameObject>();
                    foreach (var start in partOf.Values.Where(p => p != null).Distinct()) {
                        if (!grouped.Add(start)) continue;
                        var group = new List<GameObject> { start };
                        for (var i = 0; i < group.Count; i++)
                            if (links.TryGetValue(group[i], out var next))
                                foreach (var n in next)
                                    if (grouped.Add(n)) group.Add(n);
                        groups.Add(group);
                    }
                    var alone = groups.OrderByDescending(g => g.Count).Skip(1).SelectMany(g => g).ToList();
                    if (alone.Count > 0) {
                        var names = alone.GroupBy(Interface.PartLabels.Short).Select(g => g.Count() > 1 ? g.Key + " ×" + g.Count() : g.Key);
                        placed.notes.Add(alone.Count + (alone.Count == 1 ? " part doesn't touch" : " parts don't touch") + " the rest of the robot in the file (" + string.Join(", ", names.Take(4))
                                         + (names.Count() > 4 ? "…" : "") + ") and will fall when simulated: add what holds " + (alone.Count == 1 ? "it" : "them")
                                         + " (spacers, standoffs)" + (GuessReady ? ", or import again with Joints: guess screws" : ""));
                        CadLog.Line("as modelled: " + alone.Count + " parts not touching the rest: " + string.Join(", ", alone.Select(p => Interface.PartLabels.Short(p) + p.transform.position.ToString("F1"))));
                    }
                }
            }
            if (placed.parts.Count > 0) {
                foreach (var p in placed.parts) StateSystem.AddElement(new ObjectElement(p) { existing = false });
                StateSystem.AddState(new State(placed.parts.Select(p => (IElement)new ObjectElement(p)).ToList()));
            }
            Mark("undo step");
            return placed;
        }

        private static void Take(Placed placed, Fastening.MateResult joined) {
            placed.parts.AddRange(joined.made);
            placed.screws += joined.screws;
            placed.pivots += joined.pivots;
            placed.axles += joined.axles;
            placed.held += joined.held;
            placed.slides += joined.slides;
            placed.notes.AddRange(joined.notes);
        }

        /// <summary>The saw's cuts (build frame) made on the part and kept in its state, as the saw does.</summary>
        public static void ApplyCuts(GameObject part, List<(Vector3 point, Vector3 normal)> cuts) {
            if (cuts == null || cuts.Count == 0) return;
            var saved = part.GetComponent<SavedObject>();
            foreach (var (point, normal) in cuts) {
                var t = part.transform;
                var local = t.InverseTransformPoint(point);
                var localNormal = Vector3.Scale(t.InverseTransformDirection(normal), t.lossyScale).normalized;
                if (Tools.PartCutting.Cut(part, local, localNormal) && saved != null) Tools.PartCutting.Record(saved, local, localNormal);
            }
        }

        // A custom part from the bodies' own triangles, in their principal frame; copies of one shape share it.
        private static GameObject MakeCustom(CadMatch match, string source, Dictionary<string, (CustomPartData data, ShapeSignature shape, PartSignatures.Model model)> made) {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var b in match.bodies) {
                var start = vertices.Count;
                vertices.AddRange(b.vertices);
                foreach (var t in b.triangles) triangles.Add(start + t);
            }
            if (triangles.Count < 3) return null;
            var shape = ShapeSignature.Of(vertices, triangles);
            var name = Clean(match.bodies[0].Leaf);
            var key = name + "|" + vertices.Count + "|" + Mathf.Round(shape.volume * 1000f);
            if (made.TryGetValue(key, out var existing) && ShapeSignature.Difference(existing.shape, shape) < 0.01f) {
                var samples = PartSignatures.Sample(vertices, triangles, 0, triangles.Count / 3, 400, 7);
                var (rotation, position, _) = Recognizer.Fit(shape, samples, existing.model);
                return PartsManager.GeneratePart(existing.data.Id, position, rotation);
            }
            // Its own frame: centred on its centroid, turned to its principal axes.
            var frame = shape.AxesRotation;
            var inverse = Quaternion.Inverse(frame);
            var local = vertices.Select(v => inverse * (v - shape.centroid)).ToList();
            var data = new CustomPartData {
                key = CustomParts.NewKey(), kind = CustomParts.Imported, name = name, source = source,
                material = "Aluminum", holes = ImportDialog.ScanHoles(local, triangles).ToArray(),
                weightGrams = CustomParts.Weight(local, triangles, "Aluminum"), created = System.DateTime.Now.Ticks,
                origin = "cad",   // V2 (build 159): not listed in the parts list's Custom section
            };
            CustomParts.SetMesh(data, local, triangles);
            CustomParts.Add(data);
            var model = new PartSignatures.Model { id = data.Id, vertices = local, triangles = triangles };
            model.shape = ShapeSignature.Of(local, triangles);
            model.samples = PartSignatures.Sample(local, triangles, 0, triangles.Count / 3, 1500, 3);
            made[key] = (data, shape, model);
            return PartsManager.GeneratePart(data.Id, shape.centroid, frame);
        }

        public static string Clean(string name) {
            name = System.Text.RegularExpressions.Regex.Replace(name ?? "Part", @"\s*(\(\d+\)|v\d+|:\d+)\s*$", "").Trim();
            return name.Length == 0 ? "Part" : name;
        }

        // ------------------------------------------------------------------ the window

        /// <summary>V2 (mates): where the robot is (SOLIDWORKS, Inventor, Fusion, a file): `CadSources`.</summary>
        public static void Choose() => CadSources.Open();

        public static void ChooseFile() {
            var filters = new[] { new ExtensionFilter("CAD models", Extensions.Concat(new[] { "step", "stp" }).ToArray()), new ExtensionFilter("All files", "*") };
            var paths = StandaloneFileBrowser.OpenFilePanel("Import a robot from CAD", "", filters, false);
            TextInput.AfterFileWindow();
            if (paths == null || paths.Length == 0 || string.IsNullOrEmpty(paths[0])) return;
            Open(paths[0]);
        }

        public static void Open(string path) {
            var extension = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
            if (extension == "step" || extension == "stp") {
                Interface.Interface.Say("STEP files can't be opened yet: export the robot as glTF (.glb) from your CAD program for now", false);
                return;
            }
            if (!Application.isPlaying) return;   // (a script in the editor: a window there would land in the scene)
            if (extension is "sldasm" or "iam") {   // read through the CAD program itself
                CadSources.ReadAssembly(path);
                return;
            }
            if (Object.FindAnyObjectByType<Runner>() != null) {
                Interface.Interface.Say("A robot is already being imported: finish or close that one first", false);
                return;
            }
            var host = new GameObject("CAD Import").AddComponent<Runner>();
            host.StartCoroutine(host.Run(path));
        }

        private class Runner : MonoBehaviour {
            public IEnumerator Run(string path) {
                CadLog.Begin("import " + Path.GetFileName(path));
                var dialog = Dialog.Open("Import robot from CAD", new Vector2(700f, 640f));
                var status = Ui.Text(dialog.Body, "Status", "Reading " + Path.GetFileName(path) + "…", Theme.FontBody, Theme.Text);
                status.rectTransform.Fill(0, 0, 0, 0);
                status.alignment = TextAlignmentOptions.TopLeft;
                status.textWrappingMode = TextWrappingModes.Normal;   // V2: long lines (the mates) wrap
                status.overflowMode = TextOverflowModes.Overflow;
                yield return null;
                var up = GuessUp(path);
                List<CadBody> bodies;
                string error;
                Extras extras = null;
                try {
                    bodies = Read(path, up, out error, out extras);
                    if (extras != null) up = extras.up;
                }
                catch (System.Exception e) {
                    CadLog.Error("reading " + Path.GetFileName(path), e);
                    bodies = null;
                    error = "Couldn't read that file: " + e.Message;
                }
                if (bodies == null) {
                    CadLog.Warn("couldn't read: " + error);
                    status.text = error;
                    Destroy(gameObject);
                    yield break;
                }
                var matches = new List<CadMatch>();
                var progress = "";
                var done = false;
                var enumerator = RecognizeSlowly(bodies, matches, p => progress = p, () => done = true);
                while (!done) {
                    if (dialog == null) {
                        Destroy(gameObject);
                        yield break;
                    }
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    while (!done && watch.ElapsedMilliseconds < 30 && enumerator.MoveNext()) { }
                    status.text = "Recognizing parts…\n" + progress;
                    yield return null;
                }
                if (dialog == null) {
                    Destroy(gameObject);
                    yield break;
                }
                // V2 (build 139): the robot's own parts say which way is up when the file's axis is clearly wrong
                var partsUp = PartsUp(matches, up, out var upWhy);
                if (partsUp != up) {
                    CadLog.Line("up axis " + partsUp + " (the file said " + up + ", but " + upWhy + ")");
                    Reorient(bodies, matches, up, partsUp, extras?.mates);
                    up = partsUp;
                    if (extras != null) extras.up = up;
                }
                // V2 (build 138): the beta notice, the summary and the custom pieces' cards (pictures, ticks, Report)
                Destroy(status.gameObject);
                var view = CadCustomList.Build(dialog, Summary(matches, bodies.Count, false) + MatesSummary(extras), matches, path, extras);   // V2 (build 139): the whole path, so a report can include the file
                status = view.summary;
                CadLog.Line("recognized: " + matches.Count(m => m.id != null) + " VEX parts, " + matches.Count(m => m.id == null) + " custom");
                foreach (var m in matches) CadLog.Line((m.id ?? "custom") + " <- " + m.Names + (m.id != null ? " (fit " + CadLog.F(m.fit) + ", " + m.why + ")" : " (" + (m.bodies[0].near ?? "nothing close") + ")"));
                // CAD programs disagree on which axis is up: a robot on its side is turned here.
                TMP_Text upLabel = null;
                var upButton = Ui.Button(dialog.Footer, "Up", "Up axis: " + up, () => {
                    var next = (Up)(((int)up + 1) % 3);
                    Reorient(bodies, matches, up, next, extras?.mates);
                    up = next;
                    if (extras != null) extras.up = up;   // V2 (build 139): the report says the axis used
                    CadLog.Line("up axis " + up);
                    CadCustomList.Refresh(view);
                    if (upLabel != null) upLabel.text = "Up axis: " + up;
                });
                upLabel = upButton.GetComponentInChildren<TMP_Text>();
                // A file without mates: parts held where they touch (nothing made up), or screws guessed from holes.
                var joining = GuessReady ? (Joining)Mathf.Clamp(PlayerPrefs.GetInt(JoiningPref, 0), 0, 1) : Joining.AsModelled;
                if (GuessReady && (extras == null || !extras.HasMates)) {
                    TMP_Text joinLabel = null;
                    var joinButton = Ui.Button(dialog.Footer, "Joining", JoiningText(joining), () => {
                        joining = joining == Joining.AsModelled ? Joining.Guess : Joining.AsModelled;
                        PlayerPrefs.SetInt(JoiningPref, (int)joining);
                        if (joinLabel != null) joinLabel.text = JoiningText(joining);
                    });
                    joinLabel = joinButton.GetComponentInChildren<TMP_Text>();
                    Ui.Tip(joinButton, "This file has no mates. Held as modelled: parts that touch stay together with no screws added, nothing moves except on axles. Guess screws: screws and pivots worked out from the holes that line up (may be wrong)");
                }
                Ui.Button(dialog.Footer, "Cancel", "Cancel", dialog.Close);
                // V2 (build 140): Add says it's working before it starts (it took the app for seconds with no sign of life:
                // a player called it a crash), can't be pressed twice (a second click added the robot again) and a failure
                // is said and logged (the import's log goes in a Report) instead of leaving the window doing nothing.
                UnityEngine.UI.Button addButton = null;
                addButton = Ui.Button(dialog.Footer, "Add", "Add to the build", () => {
                    if (adding) return;
                    dialog.StartCoroutine(AddSoon(dialog, status, addButton, matches, path, joining, extras));
                }, true);
                Destroy(gameObject);
            }
        }

        private static bool adding;

        private static IEnumerator AddSoon(Dialog dialog, TMP_Text status, UnityEngine.UI.Button addButton, List<CadMatch> matches, string path, Joining joining, Extras extras) {
            adding = true;
            if (addButton != null) addButton.interactable = false;
            var count = matches.Count;
            if (status != null) status.text = "Adding " + count + (count == 1 ? " part" : " parts") + " to the build…";
            yield return null;   // (the window draws it before the work starts)
            yield return null;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Placed placed;
            try {
                CadLog.Line("adding: joining " + (extras != null && extras.HasMates ? "by mates" : joining.ToString()) + (HasUnusedMates(extras) ? " (" + extras.mates.Count + " mates in the file not used: coming soon)" : ""));
                placed = Place(matches, Path.GetFileName(path), joining, extras);
            }
            catch (System.Exception e) {
                adding = false;
                CadLog.Warn("adding failed after " + watch.ElapsedMilliseconds + " ms: " + e);
                if (status != null) status.text = "Couldn't add the robot: " + e.Message + "\nPress Report on a part (or Report selected) to send this to the developer.";
                if (addButton != null) addButton.interactable = true;
                Interface.Interface.Say("Couldn't add the robot to the build: " + e.Message, false);
                yield break;
            }
            adding = false;
            CadLog.Line("added " + placed.parts.Count + " parts (" + placed.recognized + " VEX, " + placed.custom + " custom) in " + watch.ElapsedMilliseconds + " ms, screws " + placed.screws + ", pivots " + placed.pivots
                        + ", axles " + placed.axles + ", held " + placed.held + ", slides " + placed.slides + (placed.notes.Count > 0 ? "; notes: " + string.Join(" | ", placed.notes) : ""));
            if (dialog != null) dialog.Close();
            var parts = new List<string> { placed.recognized + " VEX parts", placed.custom + " custom" };
            if (placed.screws > 0) parts.Add(placed.screws + " screws" + (placed.pivots > 0 ? " (" + placed.pivots + " turn)" : ""));
            if (placed.axles > 0) parts.Add(placed.axles + " axles");
            if (placed.held > 0) parts.Add(placed.held + " joints held as modelled");
            Interface.Interface.Announce("Imported " + (placed.recognized + placed.custom) + " parts: " + string.Join(", ", parts));
            // V2 (build 138): motors set up to drive (sides, keys) and one window with that and the notes.
            CadDrive.After(placed.parts, (extras?.notes ?? new List<string>()).Concat(placed.notes).Distinct().ToList());
        }

        // The recognizer a try at a time (the window keeps drawing; ~30 ms of work a frame).
        private static IEnumerator RecognizeSlowly(List<CadBody> bodies, List<CadMatch> matches, System.Action<string> progress, System.Action done) {
            var count = 0;
            foreach (var b in bodies) {
                b.shape ??= ShapeSignature.Of(b.vertices, b.triangles);
                if (++count % 8 == 0) {
                    progress("measuring " + count + " of " + bodies.Count + " pieces");
                    yield return null;
                }
            }
            var steps = Recognizer.Steps(bodies, matches, progress);
            while (steps.MoveNext()) yield return null;
            done();
        }

        private const string JoiningPref = "V2.CadImport.Joining";
        private static string JoiningText(Joining joining) => joining == Joining.Guess ? "Joints: guess screws" : "Joints: held as modelled";

        /// <summary>What the file's mates say, before adding (a file with mates).</summary>
        public static string MatesSummary(Extras extras) {
            if (HasUnusedMates(extras))
                return "\nParts are held where they touch in the file (" + (extras.mates.Count == 1 ? "its mate isn't" : "its " + extras.mates.Count + " mates aren't") + " used yet: coming soon).";
            if (extras == null || !extras.HasMates)
                return "\n" + (extras != null && extras.fromAssembly ? "This assembly has no mates" : "This file has no mates") + ": parts are held where they touch" + (GuessReady ? " (or screws guessed, below)." : ".");
            var text = new System.Text.StringBuilder("\nFrom " + (string.IsNullOrEmpty(extras.source) ? "the CAD file" : extras.source) + ": ");
            var pairs = MateSolver.Pairs(extras.mates);
            text.Append(extras.mates.Count + " mates between " + pairs.Count + " pairs of parts: ");
            text.Append(pairs.Count(p => p.kind == MateSolver.Kind.Rigid) + " fixed, ");
            text.Append(pairs.Count(p => p.kind is MateSolver.Kind.Revolute or MateSolver.Kind.Cylindrical) + " turn, ");
            text.Append(pairs.Count(p => p.kind == MateSolver.Kind.Slider) + " slide");
            var free = pairs.Count(p => p.kind == MateSolver.Kind.Free);
            if (free > 0) text.Append(", " + free + " not fully mated");
            text.Append(".");
            if (extras.grounded.Count > 0) text.Append(" " + extras.grounded.Count + " grounded.");
            foreach (var note in extras.notes) text.Append("\n• " + note);
            return text.ToString();
        }

        // Things the import couldn't do as the file says (a pivot with no holes on it...): listed so they can be fixed.
        private static void ShowNotes(Placed placed, Extras extras) {
            var dialog = Dialog.Open("Check these after importing", new Vector2(560f, 380f));
            var lines = (extras?.notes ?? new List<string>()).Concat(placed.notes).Distinct().ToList();
            var text = Ui.Text(dialog.Body, "Notes", string.Join("\n", lines.Select(l => "• " + l)), Theme.FontBody, Theme.Text);
            text.rectTransform.Fill(0, 0, 0, 0);
            text.alignment = TextAlignmentOptions.TopLeft;
            Ui.Button(dialog.Footer, "OK", "OK", dialog.Close, true);
        }

        public static string Summary(List<CadMatch> matches, int bodies, bool listCustom = true) {
            var found = matches.Where(m => m.id != null).GroupBy(m => m.id).OrderByDescending(g => g.Count()).ToList();
            var custom = matches.Where(m => m.id == null).GroupBy(m => Clean(m.bodies[0].Leaf)).ToList();
            var text = new System.Text.StringBuilder();
            text.AppendLine(bodies + " pieces in the file: " + found.Sum(g => g.Count()) + " VEX parts recognized, " + custom.Sum(g => g.Count()) + " kept as custom parts.\n");
            foreach (var g in found) text.AppendLine(g.Count() + " × " + PartSignatures.NameOf(g.Key));
            if (custom.Count > 0 && listCustom) {   // V2 (build 138): the window shows them as cards
                text.AppendLine("\nCustom parts (their own shape):");
                foreach (var g in custom) text.AppendLine(g.Count() + " × " + g.Key);
            }
            return text.ToString();
        }
    }
}
