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

        public static readonly string[] Extensions = { "glb", "gltf", "obj", "3mf" };

        /// <summary>The file's parts in the build's frame (inches, y up; CAD files are right-handed, so one axis
        /// is flipped), sitting on the grid round the origin.</summary>
        public static List<CadBody> Read(string path, Up up, out string error) {
            error = null;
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
            var axes = Axes(up);
            Vector3 Convert(Vector3 v) => axes.MultiplyVector(v) * scale;
            var bodies = new List<CadBody>();
            foreach (var b in file.bodies) {
                var body = new CadBody { name = b.name, color = b.color };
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
                bodies.Add(body);
            }
            Ground(bodies, null);
            return bodies;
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
        public static void Reorient(List<CadBody> bodies, List<CadMatch> matches, Up from, Up to) {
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
            Ground(bodies, matches);
        }

        // On the grid: the lowest point at y = 0, the middle over the origin.
        private static void Ground(List<CadBody> bodies, List<CadMatch> matches) {
            var box = Recognizer.Bounds(bodies[0]);
            foreach (var b in bodies) box.Encapsulate(Recognizer.Bounds(b));
            var shift = new Vector3(-box.center.x, -box.min.y, -box.center.z);
            foreach (var b in bodies)
                for (var i = 0; i < b.vertices.Count; i++) b.vertices[i] += shift;
            if (matches == null) return;
            foreach (var m in matches) {
                m.position += shift;
                for (var k = 0; k < m.cuts.Count; k++) m.cuts[k] = (m.cuts[k].point + shift, m.cuts[k].normal);
            }
        }

        // ------------------------------------------------------------------ adding to the build

        public class Placed {
            public List<GameObject> parts = new();
            public int recognized, custom, screws, pivots;
        }

        /// <summary>Makes the parts (recognized ones as Protobot parts, the rest as custom parts) in one undo step.</summary>
        public static Placed Place(List<CadMatch> matches, string source, bool addScrews = true) {
            var placed = new Placed();
            var customs = new Dictionary<string, (CustomPartData data, ShapeSignature shape, PartSignatures.Model model)>();
            var loose = new List<GameObject>();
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
                if (part != null) placed.parts.Add(part);
            }
            if (addScrews && placed.parts.Count > 1) {
                var fastened = Fastening.Run(placed.parts, loose);
                placed.parts.AddRange(fastened.made);
                placed.screws = fastened.screws;
                placed.pivots = fastened.pivots;
            }
            if (placed.parts.Count > 0) {
                foreach (var p in placed.parts) StateSystem.AddElement(new ObjectElement(p) { existing = false });
                StateSystem.AddState(new State(placed.parts.Select(p => (IElement)new ObjectElement(p)).ToList()));
            }
            return placed;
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

        private static string Clean(string name) {
            name = System.Text.RegularExpressions.Regex.Replace(name ?? "Part", @"\s*(\(\d+\)|v\d+|:\d+)\s*$", "").Trim();
            return name.Length == 0 ? "Part" : name;
        }

        // ------------------------------------------------------------------ the window

        public static void Choose() {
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
            if (Object.FindAnyObjectByType<Runner>() != null) {
                Interface.Interface.Say("A robot is already being imported: finish or close that one first", false);
                return;
            }
            var host = new GameObject("CAD Import").AddComponent<Runner>();
            host.StartCoroutine(host.Run(path));
        }

        private class Runner : MonoBehaviour {
            public IEnumerator Run(string path) {
                var dialog = Dialog.Open("Import robot from CAD", new Vector2(640f, 520f));
                var status = Ui.Text(dialog.Body, "Status", "Reading " + Path.GetFileName(path) + "…", Theme.FontBody, Theme.Text);
                status.rectTransform.Fill(0, 0, 0, 0);
                status.alignment = TextAlignmentOptions.TopLeft;
                yield return null;
                var up = GuessUp(path);
                List<CadBody> bodies;
                string error;
                try {
                    bodies = Read(path, up, out error);
                }
                catch (System.Exception e) {
                    Debug.LogException(e);
                    bodies = null;
                    error = "Couldn't read that file: " + e.Message;
                }
                if (bodies == null) {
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
                status.text = Summary(matches, bodies.Count);
                // CAD programs disagree on which axis is up: a robot on its side is turned here.
                TMP_Text upLabel = null;
                var upButton = Ui.Button(dialog.Footer, "Up", "Up axis: " + up, () => {
                    var next = (Up)(((int)up + 1) % 3);
                    Reorient(bodies, matches, up, next);
                    up = next;
                    if (upLabel != null) upLabel.text = "Up axis: " + up;
                });
                upLabel = upButton.GetComponentInChildren<TMP_Text>();
                // Screws where holes line up (CAD files carry no mates; teams often leave screws out).
                var addScrews = PlayerPrefs.GetInt(ScrewsPref, 1) == 1;
                TMP_Text screwsLabel = null;
                var screwsButton = Ui.Button(dialog.Footer, "Screws", ScrewsText(addScrews), () => {
                    addScrews = !addScrews;
                    PlayerPrefs.SetInt(ScrewsPref, addScrews ? 1 : 0);
                    if (screwsLabel != null) screwsLabel.text = ScrewsText(addScrews);
                });
                screwsLabel = screwsButton.GetComponentInChildren<TMP_Text>();
                Ui.Tip(screwsButton, "Screws where holes line up: the fewest that hold (two per joint; one that turns where parts share one hole)");
                Ui.Button(dialog.Footer, "Cancel", "Cancel", dialog.Close);
                Ui.Button(dialog.Footer, "Add", "Add to the build", () => {
                    var placed = Place(matches, Path.GetFileName(path), addScrews);
                    dialog.Close();
                    var screws = placed.screws == 0 ? "" : ", " + placed.screws + " screws" + (placed.pivots > 0 ? " (" + placed.pivots + " turn as pivots)" : "");
                    Interface.Interface.Announce("Imported " + (placed.recognized + placed.custom) + " parts: " + placed.recognized + " VEX parts, " + placed.custom + " custom" + screws);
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

        private const string ScrewsPref = "V2.CadImport.Screws";
        private static string ScrewsText(bool on) => on ? "Add screws: on" : "Add screws: off";

        public static string Summary(List<CadMatch> matches, int bodies) {
            var found = matches.Where(m => m.id != null).GroupBy(m => m.id).OrderByDescending(g => g.Count()).ToList();
            var custom = matches.Where(m => m.id == null).GroupBy(m => Clean(m.bodies[0].Leaf)).ToList();
            var text = new System.Text.StringBuilder();
            text.AppendLine(bodies + " pieces in the file: " + found.Sum(g => g.Count()) + " VEX parts recognized, " + custom.Sum(g => g.Count()) + " kept as custom parts.\n");
            foreach (var g in found) text.AppendLine(g.Count() + " × " + PartSignatures.NameOf(g.Key));
            if (custom.Count > 0) {
                text.AppendLine("\nCustom parts (their own shape):");
                foreach (var g in custom) text.AppendLine(g.Count() + " × " + g.Key);
            }
            return text.ToString();
        }
    }
}
