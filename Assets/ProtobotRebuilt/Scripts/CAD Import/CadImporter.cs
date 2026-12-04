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
            public bool HasMates => fromAssembly && mates.Count > 0;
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
            var customs = new Dictionary<string, (CustomPartData data, ShapeSignature shape, PartSignatures.Model model)>();
            var loose = new List<GameObject>();
            var partOf = new Dictionary<string, GameObject>();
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
            if (placed.parts.Count > 1 && (extras == null || !extras.HasMates) && joining != Joining.None) {
                // V2 (build 138): shafts the file leaves out, so wheels, gears and motors turn
                var axled = Fastening.MissingAxles(placed.parts);
                foreach (var part in loose) Fastening.AimSocket(part, placed.parts.Concat(axled.made).ToList());
                Fastening.MissingAxles(placed.parts.Concat(axled.made).ToList(), axled);
                placed.parts.AddRange(axled.made.Where(m => m != null));
                placed.axles += axled.axles;
            }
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
                    placed.parts.AddRange(fastened.made);
                    placed.screws += fastened.screws;
                    placed.pivots += fastened.pivots;
                }
                else if (joining == Joining.AsModelled) {
                    foreach (var part in loose) Fastening.AimSocket(part, placed.parts);
                    var touching = CadContacts.Touching(matches.SelectMany(m => m.bodies).ToList(), b => b.key ?? b.name);
                    Take(placed, Fastening.AsModelled(partOf, touching));
                }
            }
            if (placed.parts.Count > 0) {
                foreach (var p in placed.parts) StateSystem.AddElement(new ObjectElement(p) { existing = false });
                StateSystem.AddState(new State(placed.parts.Select(p => (IElement)new ObjectElement(p)).ToList()));
            }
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
                // V2 (build 138): the beta notice, the summary and the custom pieces' cards (pictures, ticks, Report)
                Destroy(status.gameObject);
                var view = CadCustomList.Build(dialog, Summary(matches, bodies.Count, false) + MatesSummary(extras), matches, Path.GetFileName(path), extras);
                status = view.summary;
                CadLog.Line("recognized: " + matches.Count(m => m.id != null) + " VEX parts, " + matches.Count(m => m.id == null) + " custom");
                foreach (var m in matches) CadLog.Line((m.id ?? "custom") + " <- " + m.Names + (m.id != null ? " (fit " + CadLog.F(m.fit) + ", " + m.why + ")" : " (" + (m.bodies[0].near ?? "nothing close") + ")"));
                // CAD programs disagree on which axis is up: a robot on its side is turned here.
                TMP_Text upLabel = null;
                var upButton = Ui.Button(dialog.Footer, "Up", "Up axis: " + up, () => {
                    var next = (Up)(((int)up + 1) % 3);
                    Reorient(bodies, matches, up, next, extras?.mates);
                    up = next;
                    CadLog.Line("up axis " + up);
                    CadCustomList.Refresh(view);
                    if (upLabel != null) upLabel.text = "Up axis: " + up;
                });
                upLabel = upButton.GetComponentInChildren<TMP_Text>();
                // A file without mates: parts held where they touch (nothing made up), or screws guessed from holes.
                var joining = (Joining)Mathf.Clamp(PlayerPrefs.GetInt(JoiningPref, 0), 0, 1);
                if (extras == null || !extras.HasMates) {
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
                Ui.Button(dialog.Footer, "Add", "Add to the build", () => {
                    CadLog.Line("adding: joining " + (extras != null && extras.HasMates ? "by mates" : joining.ToString()));
                    var placed = Place(matches, Path.GetFileName(path), joining, extras);
                    CadLog.Line("added " + placed.parts.Count + " parts (" + placed.recognized + " VEX, " + placed.custom + " custom), screws " + placed.screws + ", pivots " + placed.pivots
                                + ", axles " + placed.axles + ", held " + placed.held + ", slides " + placed.slides + (placed.notes.Count > 0 ? "; notes: " + string.Join(" | ", placed.notes) : ""));
                    dialog.Close();
                    var parts = new List<string> { placed.recognized + " VEX parts", placed.custom + " custom" };
                    if (placed.screws > 0) parts.Add(placed.screws + " screws" + (placed.pivots > 0 ? " (" + placed.pivots + " turn)" : ""));
                    if (placed.axles > 0) parts.Add(placed.axles + " axles");
                    if (placed.held > 0) parts.Add(placed.held + " joints held as modelled");
                    Interface.Interface.Announce("Imported " + (placed.recognized + placed.custom) + " parts: " + string.Join(", ", parts));
                    // V2 (build 138): motors set up to drive (sides, keys) and one window with that and the notes.
                    CadDrive.After(placed.parts, (extras?.notes ?? new List<string>()).Concat(placed.notes).Distinct().ToList());
                }, true);
                Destroy(gameObject);
            }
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
            if (extras == null || !extras.HasMates)
                return "\n" + (extras != null && extras.fromAssembly ? "This assembly has no mates" : "This file has no mates") + ": parts are held where they touch (or screws guessed, below).";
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
