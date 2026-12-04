using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.VisualBasic;

namespace ProtobotCadBridge {
    /// <summary>Reads an Inventor assembly (VEX-CAD's) through Inventor's own automation (the copy on this computer):
    /// every part (its bodies' triangles, its place), every constraint (mate, flush, insert, angle, tangent: the two
    /// faces/edges/axes it holds) and joint (rigid, rotational, slide, cylindrical, planar, ball), grounded parts and
    /// sub-assemblies (rigid unless flexible). Opened without showing it, never saved.</summary>
    public static class InventorReader {
        private const double Inch = 1 / 2.54;   // Inventor works in centimetres

        public static Pbcad Read(string path, bool useOpen, Action<string> progress) {
            dynamic app = null;
            var started = false;
            try { app = Marshal.GetActiveObject("Inventor.Application"); }
            catch { }
            if (app == null) {
                progress("Starting Inventor (this takes a minute the first time)…");
                var type = Type.GetTypeFromProgID("Inventor.Application") ?? throw new Exception("Inventor isn't installed on this computer");
                try {
                    app = Activator.CreateInstance(type);
                }
                catch (COMException e) {
                    throw new Exception("Inventor wouldn't start (" + e.Message + "). Open Inventor once and sign in to your Autodesk account, then try again");
                }
                app.Visible = false;
                app.SilentOperation = true;
                started = true;
            }
            dynamic doc = null;
            var opened = false;
            try {
                if (useOpen) {
                    doc = app.ActiveDocument;
                    if (doc == null || (int)doc.DocumentType != 12291) throw new Exception("open the robot's assembly in Inventor first (the window in front must be an assembly)");
                }
                else {
                    foreach (dynamic d in app.Documents)
                        if (string.Equals((string)d.FullFileName, path, StringComparison.OrdinalIgnoreCase)) doc = d;
                    if (doc == null) {
                        progress("Opening " + Path.GetFileName(path) + " in Inventor…");
                        doc = app.Documents.Open(path, false);
                        opened = true;
                    }
                    if ((int)doc.DocumentType != 12291) throw new Exception("that file isn't an assembly");
                }
                return ReadAssembly(app, doc, progress);
            }
            finally {
                if (opened && doc != null) {
                    try { doc.Close(true); } catch { }
                }
                if (started) {
                    try { app.Quit(); } catch { }
                }
            }
        }

        private static readonly Dictionary<string, double[]> boxes = new Dictionary<string, double[]>();

        private static Pbcad ReadAssembly(dynamic app, dynamic doc, Action<string> progress) {
            string version = "";
            try { version = " " + (string)app.SoftwareVersion.DisplayVersion; } catch { }
            var result = new Pbcad { Source = "Inventor", File = Path.GetFileName((string)doc.FullFileName), Up = "y" };
            dynamic def = doc.ComponentDefinition;
            var leaves = new List<dynamic>();
            foreach (dynamic occ in def.Occurrences.AllLeafOccurrences) {
                try { if ((bool)occ.Suppressed) continue; } catch { }
                leaves.Add(occ);
            }
            var keys = new Dictionary<string, string>();   // occurrence path -> key
            var meshes = new Dictionary<string, int>();
            boxes.Clear();
            var count = 0;
            foreach (var occ in leaves) {
                count++;
                var name = PathOf(occ);
                progress("Reading parts " + count + " of " + leaves.Count + " · " + (string)occ.Name);
                var key = "p" + count;
                keys[name] = key;
                string file = "";
                try { file = occ.Definition.Document.FullFileName; } catch { }
                var part = new Pbcad.Part { Key = key, Name = name, File = file ?? "" };
                // Its place (a 4x4 in centimetres, 1-based cells).
                dynamic t = occ.Transformation;
                var m = new double[16];
                for (var r = 0; r < 4; r++)
                for (var c = 0; c < 4; c++)
                    m[r * 4 + c] = (double)t.Cell(r + 1, c + 1);
                for (var r = 0; r < 3; r++) m[r * 4 + 3] *= Inch;
                part.M = m;
                if (!meshes.TryGetValue(file ?? "", out var meshIndex) || string.IsNullOrEmpty(file)) {
                    meshIndex = result.Meshes.Count;
                    result.Meshes.Add(Tessellate(occ));
                    if (!string.IsNullOrEmpty(file)) meshes[file] = meshIndex;
                }
                part.Mesh = meshIndex;
                boxes[key] = WorldBox(result.Meshes[meshIndex], m);
                part.Color = ColorOf(occ);
                result.Parts.Add(part);
                try { if ((bool)occ.Grounded) result.Grounded.Add(key); } catch { }
            }
            // Sub-assemblies (rigid unless flexible) and grounded ones.
            Groups(def.Occurrences, keys, result);
            progress("Reading constraints and joints…");
            Constraints(def, keys, result, "");
            return result;
        }

        private static void Groups(dynamic occurrences, Dictionary<string, string> keys, Pbcad result) {
            foreach (dynamic occ in occurrences) {
                try { if ((bool)occ.Suppressed) continue; } catch { }
                if ((int)occ.DefinitionDocumentType != 12291) continue;   // an assembly
                var inside = keys.Where(kv => kv.Key.StartsWith(PathOf(occ) + "/")).Select(kv => kv.Value).ToList();
                var flexible = false;
                try { flexible = (bool)occ.Flexible; } catch { }
                var grounded = false;
                try { grounded = (bool)occ.Grounded; } catch { }
                if (grounded) result.Grounded.AddRange(inside);
                if (!flexible) {
                    if (inside.Count >= 2) result.Groups.Add(inside);
                }
                else {
                    try { Constraints(occ.Definition, keys, result, PathOf(occ)); }
                    catch (Exception e) { result.Notes.Add("The constraints inside " + (string)occ.Name + " couldn't be read (" + e.Message + ")"); }
                    try { Groups(occ.SubOccurrences, keys, result); } catch { }
                }
            }
        }

        private static string PathOf(dynamic occ) {
            try {
                var names = new List<string>();
                foreach (dynamic o in occ.OccurrencePath) names.Add((string)o.Name);
                return string.Join("/", names);
            }
            catch {
                return (string)occ.Name;
            }
        }

        private static Pbcad.Mesh Tessellate(dynamic occ) {
            var mesh = new Pbcad.Mesh();
            dynamic bodies;
            try { bodies = occ.Definition.SurfaceBodies; }
            catch { return mesh; }
            foreach (dynamic body in bodies) {
                int vertexCount = 0, facetCount = 0;
                double[] coords = new double[0], normals = new double[0];
                int[] indices = new int[0];
                try {
                    body.CalculateFacets(0.005, out vertexCount, out facetCount, out coords, out normals, out indices);
                }
                catch {
                    continue;
                }
                var start = new int[vertexCount];
                for (var i = 0; i < vertexCount; i++) start[i] = mesh.Vertex(coords[i * 3] * Inch, coords[i * 3 + 1] * Inch, coords[i * 3 + 2] * Inch);
                for (var f = 0; f < facetCount; f++)
                    mesh.Triangle(start[indices[f * 3] - 1], start[indices[f * 3 + 1] - 1], start[indices[f * 3 + 2] - 1]);
            }
            return mesh;
        }

        private static double[] WorldBox(Pbcad.Mesh mesh, double[] m) {
            var box = new[] { double.MaxValue, double.MaxValue, double.MaxValue, double.MinValue, double.MinValue, double.MinValue };
            for (var i = 0; i + 2 < mesh.Vertices.Count; i += 3) {
                double x = mesh.Vertices[i], y = mesh.Vertices[i + 1], z = mesh.Vertices[i + 2];
                var w = new[] { m[0] * x + m[1] * y + m[2] * z + m[3], m[4] * x + m[5] * y + m[6] * z + m[7], m[8] * x + m[9] * y + m[10] * z + m[11] };
                for (var k = 0; k < 3; k++) {
                    box[k] = Math.Min(box[k], w[k]);
                    box[k + 3] = Math.Max(box[k + 3], w[k]);
                }
            }
            return box;
        }

        private static double[] ColorOf(dynamic occ) {
            try {
                dynamic asset = occ.Appearance;
                dynamic color = asset["generic_diffuse"].Value;
                return new[] { (double)color.Red / 255.0, (double)color.Green / 255.0, (double)color.Blue / 255.0 };
            }
            catch { return null; }
        }

        // ------------------------------------------------------------------ constraints and joints

        private static void Constraints(dynamic def, Dictionary<string, string> keys, Pbcad result, string prefix) {
            var unreadable = 0;
            foreach (dynamic c in def.Constraints) {
                try {
                    if ((bool)c.Suppressed) continue;
                }
                catch { }
                try {
                    var kind = Information.TypeName(c);
                    string type;
                    switch (kind) {
                        case "MateConstraint": type = "coincident"; break;    // faces together, or axes in line
                        case "FlushConstraint": type = "coincident"; break;
                        case "InsertConstraint": type = "insert"; break;
                        case "AngleConstraint": type = "angle"; break;
                        case "TangentConstraint": type = "tangent"; break;
                        default: type = "unknown"; break;   // transitional, symmetry, motion constraints: no freedom taken
                    }
                    var mate = new Pbcad.Mate { Type = type, Name = (string)c.Name };
                    mate.Entities.Add(Entity(c.EntityOne, c.OccurrenceOne, keys, prefix));
                    mate.Entities.Add(Entity(c.EntityTwo, c.OccurrenceTwo, keys, prefix));
                    // A mate between two axes (cylinders, edges, work axes) is a concentric one.
                    if (type == "coincident" && mate.Entities.All(e => e.Geom == "cylinder" || e.Geom == "line" || e.Geom == "cone")) mate.Type = "concentric";
                    Add(mate, result);
                }
                catch {
                    unreadable++;
                }
            }
            try {
                foreach (dynamic j in def.Joints) {
                    try {
                        try { if ((bool)j.Suppressed) continue; } catch { }
                        dynamic jd = j.Definition;
                        int jointType = jd.JointType;
                        string type;
                        switch (jointType) {
                            case 102401: type = "rigid"; break;
                            case 102402: type = "revolute"; break;
                            case 102403: type = "slider"; break;
                            case 102404: type = "cylindrical"; break;
                            case 102405: type = "planar"; break;
                            case 102406: type = "ball"; break;
                            default: type = "unknown"; break;
                        }
                        var mate = new Pbcad.Mate { Type = type, Name = (string)j.Name };
                        var one = Entity(jd.OriginOne.Geometry, j.OccurrenceOne, keys, prefix);
                        var two = Entity(jd.OriginTwo.Geometry, j.OccurrenceTwo, keys, prefix);
                        mate.Entities.Add(one);
                        mate.Entities.Add(two);
                        if (one.O != null) {
                            mate.O = one.O;
                            mate.D = one.D ?? new double[] { 0, 0, 1 };
                        }
                        Add(mate, result);
                    }
                    catch {
                        unreadable++;
                    }
                }
            }
            catch { }
            if (unreadable > 0) result.Notes.Add(unreadable + " constraints or joints couldn't be read");
        }

        private static void Add(Pbcad.Mate mate, Pbcad result) {
            var parts = mate.Entities.Select(e => e.Part).Where(x => x != null).Distinct().ToList();
            if (parts.Count == 2) {
                mate.A = parts[0];
                mate.B = parts[1];
                result.Mates.Add(mate);
            }
            else if (parts.Count == 1) {
                mate.A = parts[0];
                mate.B = "ground";
                foreach (var e in mate.Entities) if (e.Part == null) e.Part = "ground";
                result.Mates.Add(mate);
            }
        }

        // What a constraint holds on one part: its geometry (assembly frame, cm -> inches) and the leaf part it's on.
        private static Pbcad.Entity Entity(dynamic entity, dynamic occurrence, Dictionary<string, string> keys, string prefix) {
            var e = new Pbcad.Entity();
            dynamic g = null;
            try { g = entity.Geometry; } catch { g = entity; }
            Fill(e, g);
            string path = null;
            try { path = occurrence == null ? null : PathOf(occurrence); } catch { }
            if (path != null && prefix.Length > 0 && !path.StartsWith(prefix + "/")) path = prefix + "/" + path;
            if (path != null && keys.TryGetValue(path, out var key)) e.Part = key;
            else if (path != null && e.O != null) e.Part = NearestIn(path, e.O, keys);
            return e;
        }

        private static void Fill(Pbcad.Entity e, dynamic g) {
            if (g == null) return;
            string kind = Information.TypeName(g);
            try {
                switch (kind) {
                    case "Plane":
                        e.Geom = "plane";
                        e.O = P(g.RootPoint);
                        e.D = V(g.Normal);
                        break;
                    case "Cylinder":
                        e.Geom = "cylinder";
                        e.O = P(g.BasePoint);
                        e.D = V(g.AxisVector);
                        e.R = (double)g.Radius * Inch;
                        break;
                    case "Cone":
                        e.Geom = "cone";
                        e.O = P(g.BasePoint);
                        e.D = V(g.AxisVector);
                        break;
                    case "Circle":
                    case "Arc3d":
                        e.Geom = "circle";
                        e.O = P(g.Center);
                        e.D = V(g.Normal);
                        e.R = (double)g.Radius * Inch;
                        break;
                    case "Line":
                    case "LineSegment":
                        e.Geom = "line";
                        e.O = P(kind == "Line" ? g.RootPoint : g.StartPoint);
                        e.D = V(g.Direction);
                        break;
                    case "Point":
                        e.Geom = "point";
                        e.O = P(g);
                        break;
                    case "Sphere":
                        e.Geom = "sphere";
                        e.O = P(g.CenterPoint);
                        break;
                }
            }
            catch { e.Geom = "unknown"; }
        }

        private static double[] P(dynamic p) => new[] { (double)p.X * Inch, (double)p.Y * Inch, (double)p.Z * Inch };
        private static double[] V(dynamic v) => new[] { (double)v.X, (double)v.Y, (double)v.Z };

        private static string NearestIn(string assembly, double[] point, Dictionary<string, string> keys) {
            string best = null;
            var bestD = double.MaxValue;
            foreach (var kv in keys) {
                if (kv.Key != assembly && !kv.Key.StartsWith(assembly + "/")) continue;
                if (!boxes.TryGetValue(kv.Value, out var b)) continue;
                double d = 0;
                for (var k = 0; k < 3; k++) {
                    var o = Math.Max(0, Math.Max(b[k] - point[k], point[k] - b[k + 3]));
                    d += o * o;
                }
                if (d < bestD) { bestD = d; best = kv.Value; }
            }
            return bestD < 0.05 * 0.05 ? best : null;
        }
    }
}
