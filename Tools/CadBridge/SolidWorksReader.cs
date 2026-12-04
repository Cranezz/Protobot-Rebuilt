using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace ProtobotCadBridge {
    /// <summary>Reads a SolidWorks assembly through SolidWorks' own automation (the copy on this computer): every part
    /// (its bodies' display triangles, its place), every mate (type and the two faces/edges/axes it holds, in the
    /// assembly's frame), grounded (fixed) parts and sub-assemblies (rigid unless set flexible: their parts move as
    /// one). The file is opened read-only and never saved.</summary>
    public static class SolidWorksReader {
        private const double Inch = 39.37007874015748;   // SolidWorks works in metres
        private static bool Debug => Environment.GetEnvironmentVariable("PROTOBOT_CAD_DEBUG") == "1";

        public static Pbcad Read(string path, bool useOpen, Action<string> progress) {
            object sw = null;
            var started = false;
            try { sw = Marshal.GetActiveObject("SldWorks.Application"); }
            catch { }
            if (sw == null) {
                progress("Starting SolidWorks (this takes a minute the first time)…");
                var type = Type.GetTypeFromProgID("SldWorks.Application") ?? throw new Exception("SolidWorks isn't installed on this computer");
                sw = Activator.CreateInstance(type);
                Com.Set(sw, "Visible", false);
                started = true;
            }
            object doc = null;
            var opened = false;
            try {
                if (useOpen) {
                    doc = Com.Get(sw, "ActiveDoc");
                    if (doc == null || Convert.ToInt32(Com.Call(doc, "GetType")) != 2) throw new Exception("open the robot's assembly in SolidWorks first (the window in front must be an assembly)");
                }
                else {
                    doc = Com.Call(sw, "GetOpenDocumentByName", path);
                    if (doc == null) {
                        progress("Opening " + Path.GetFileName(path) + " in SolidWorks…");
                        // swDocASSEMBLY = 2; swOpenDocOptions_Silent = 1 | _ReadOnly = 2
                        var args = new object[] { path, 2, 3, "", 0, 0 };
                        doc = Com.CallRef(sw, "OpenDoc6", args, 4, 5);
                        if (doc == null) throw new Exception("SolidWorks couldn't open it (error " + args[4] + ")");
                        opened = true;
                    }
                }
                try { Com.Call(doc, "ResolveAllLightWeightComponents", false); } catch { }
                return ReadAssembly(sw, doc, progress);
            }
            finally {
                if (opened && doc != null) {
                    try { Com.Call(sw, "CloseDoc", Com.Call(doc, "GetTitle")); } catch { }
                }
                if (started) {
                    try { Com.Call(sw, "ExitApp"); } catch { }
                }
            }
        }

        private static Pbcad ReadAssembly(object sw, object doc, Action<string> progress) {
            var result = new Pbcad { Source = "SOLIDWORKS", File = Path.GetFileName(Com.Call(doc, "GetPathName") as string ?? Com.Call(doc, "GetTitle") as string ?? ""), Up = "y" };
            object[] all = Com.Call(doc, "GetComponents", false) as object[] ?? new object[0];
            var keys = new Dictionary<string, string>();        // component name -> key
            boxes.Clear();
            var meshes = new Dictionary<string, int>();         // file + configuration -> mesh
            var count = 0;
            var leaves = new List<object>();
            foreach (var c in all) {
                if (c == null) continue;
                try {
                    if (Com.Bool(c, "IsSuppressed") || Com.Bool(c, "IsEnvelope")) continue;
                }
                catch { }
                object[] children = Com.Call(c, "GetChildren") as object[];
                if (children != null && children.Length > 0) continue;   // a sub-assembly: its parts are listed too
                leaves.Add(c);
            }
            foreach (var c in leaves) {
                count++;
                var name = Com.Str(c, "Name2");
                progress("Reading parts " + count + " of " + leaves.Count + " · " + Leaf(name));
                var key = "p" + count;
                keys[name] = key;
                var part = new Pbcad.Part { Key = key, Name = name, File = Com.Call(c, "GetPathName") as string ?? "" };
                // Its place: SolidWorks' transform is p' = p R + t (row vectors), metres.
                var transform = Com.Get(c, "Transform2");
                double[] t = transform == null ? null : Com.Get(transform, "ArrayData") as double[];
                double[] m = Identity();
                if (t != null && t.Length >= 13) {
                    var s = t[12] == 0 ? 1 : t[12];
                    m = new[] {
                        t[0] * s, t[3] * s, t[6] * s, t[9] * Inch,
                        t[1] * s, t[4] * s, t[7] * s, t[10] * Inch,
                        t[2] * s, t[5] * s, t[8] * s, t[11] * Inch,
                        0, 0, 0, 1,
                    };
                }
                part.M = m;
                string config = "";
                try { config = Com.Str(c, "ReferencedConfiguration"); } catch { }
                var meshKey = part.File + "|" + config;
                if (!meshes.TryGetValue(meshKey, out var meshIndex) || string.IsNullOrEmpty(part.File)) {
                    var mesh = Tessellate(c, m);
                    meshIndex = result.Meshes.Count;
                    result.Meshes.Add(mesh);
                    if (!string.IsNullOrEmpty(part.File)) meshes[meshKey] = meshIndex;
                }
                part.Mesh = meshIndex;
                boxes[key] = WorldBox(result.Meshes[meshIndex], m);
                part.Color = ColorOf(c);
                result.Parts.Add(part);
                try {
                    if (Com.Bool(c, "IsFixed")) result.Grounded.Add(key);
                }
                catch { }
            }
            progress("Reading mates…");
            ReadMates(doc, keys, result);
            // Sub-assemblies: their own mates are read (rigid or flexible: teams leave them rigid and still mean the
            // wheels to turn). One with no mates inside (a STEP brought in as a block, a bought part) moves as one.
            foreach (var c in all) {
                if (c == null) continue;
                object[] children = Com.Call(c, "GetChildren") as object[];
                if (children == null || children.Length == 0) continue;
                try { if (Com.Bool(c, "IsSuppressed")) continue; } catch { }
                var before = result.Mates.Count;
                try {
                    ReadMatesIn(c, keys, result);
                }
                catch (Exception e) {
                    result.Notes.Add("The mates inside " + Leaf(Com.Str(c, "Name2")) + " couldn't be read (" + e.Message + "): it's held as one piece");
                }
                if (result.Mates.Count > before) continue;
                var inside = new List<string>();
                Collect(c, keys, inside);
                if (inside.Count >= 2) result.Groups.Add(inside);
            }
            return result;
        }

        // Each part's box where it is (inches): a mate on a sub-assembly is put on the part of it under the mate's point.
        private static readonly Dictionary<string, double[]> boxes = new Dictionary<string, double[]>();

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

        private static string NearestIn(string assembly, double[] point, Dictionary<string, string> keys) {
            string best = null;
            var bestD = double.MaxValue;
            foreach (var kv in keys) {
                if (!kv.Key.StartsWith(assembly + "/") || !boxes.TryGetValue(kv.Value, out var b)) continue;
                double d = 0;
                for (var k = 0; k < 3; k++) {
                    var out_ = Math.Max(0, Math.Max(b[k] - point[k], point[k] - b[k + 3]));
                    d += out_ * out_;
                }
                if (d < bestD) { bestD = d; best = kv.Value; }
            }
            return bestD < 0.05 * 0.05 ? best : null;
        }

        private static void Collect(object c, Dictionary<string, string> keys, List<string> into) {
            object[] children = Com.Call(c, "GetChildren") as object[];
            if (children == null || children.Length == 0) {
                if (keys.TryGetValue(Com.Str(c, "Name2"), out var key)) into.Add(key);
                return;
            }
            foreach (var child in children) if (child != null) Collect(child, keys, into);
        }

        private static string Leaf(string name) => name.Contains("/") ? name.Substring(name.LastIndexOf('/') + 1) : name;

        private static double[] Identity() => new double[] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };

        // The component's bodies as triangles in the part's own frame (inches): copies of one part share a mesh.
        private static Pbcad.Mesh Tessellate(object c, double[] m) {
            // The whole part at once (one call: crossing to SolidWorks per face took ~5 minutes for a 75-part robot),
            // in the part's own frame; per face from the component's bodies if that isn't there.
            try {
                var model = Com.Call(c, "GetModelDoc2");
                if (model != null && Convert.ToInt32(Com.Call(model, "GetType")) == 1) {
                    float[] all = Com.Call(model, "GetTessTriangles", true) as float[];
                    if (all != null && all.Length >= 9) {
                        var whole = new Pbcad.Mesh();
                        for (var i = 0; i + 8 < all.Length; i += 9)
                            whole.Triangle(whole.Vertex(all[i] * Inch, all[i + 1] * Inch, all[i + 2] * Inch),
                                           whole.Vertex(all[i + 3] * Inch, all[i + 4] * Inch, all[i + 5] * Inch),
                                           whole.Vertex(all[i + 6] * Inch, all[i + 7] * Inch, all[i + 8] * Inch));
                        return whole;
                    }
                }
            }
            catch { }
            // (A component's bodies come in its part's own frame, as PartDoc's triangles do.)
            var mesh = new Pbcad.Mesh();
            var inverse = Identity();
            var args = new object[] { 0, null };   // swSolidBody
            object[] bodies = Com.CallRef(c, "GetBodies3", args, 1) as object[];
            if (bodies == null) return mesh;
            foreach (var body in bodies) {
                if (body == null) continue;
                object[] faces = Com.Call(body, "GetFaces") as object[];
                if (faces == null) continue;
                foreach (var face in faces) {
                    float[] tris = Com.Call(face, "GetTessTriangles", true) as float[];
                    if (tris == null) continue;
                    for (var i = 0; i + 8 < tris.Length; i += 9) {
                        var a = Local(inverse, tris[i], tris[i + 1], tris[i + 2], mesh);
                        var b = Local(inverse, tris[i + 3], tris[i + 4], tris[i + 5], mesh);
                        var d = Local(inverse, tris[i + 6], tris[i + 7], tris[i + 8], mesh);
                        mesh.Triangle(a, b, d);
                    }
                }
            }
            return mesh;
        }

        private static int Local(double[] inverse, double x, double y, double z, Pbcad.Mesh mesh) {
            x *= Inch; y *= Inch; z *= Inch;
            return mesh.Vertex(inverse[0] * x + inverse[1] * y + inverse[2] * z + inverse[3],
                               inverse[4] * x + inverse[5] * y + inverse[6] * z + inverse[7],
                               inverse[8] * x + inverse[9] * y + inverse[10] * z + inverse[11]);
        }

        // Inverse of a rigid (rotation + translation) 4x4.
        private static double[] Invert(double[] m) {
            // R^T and -R^T t
            var r = new[] { m[0], m[4], m[8], m[1], m[5], m[9], m[2], m[6], m[10] };
            var tx = -(r[0] * m[3] + r[1] * m[7] + r[2] * m[11]);
            var ty = -(r[3] * m[3] + r[4] * m[7] + r[5] * m[11]);
            var tz = -(r[6] * m[3] + r[7] * m[7] + r[8] * m[11]);
            return new[] { r[0], r[1], r[2], tx, r[3], r[4], r[5], ty, r[6], r[7], r[8], tz, 0, 0, 0, 1 };
        }

        private static double[] ColorOf(object c) {
            try {
                double[] props = Com.Get(c, "MaterialPropertyValues") as double[];
                if (props == null || props.Length < 3) {
                    var model = Com.Call(c, "GetModelDoc2");
                    props = model == null ? null : Com.Get(model, "MaterialPropertyValues") as double[];
                }
                if (props != null && props.Length >= 3) return new[] { props[0], props[1], props[2] };
            }
            catch { }
            return null;
        }

        // ------------------------------------------------------------------ mates

        // swMateType_e
        private static readonly Dictionary<int, string> MateTypes = new Dictionary<int, string> {
            [0] = "coincident", [1] = "concentric", [2] = "perpendicular", [3] = "parallel", [4] = "tangent", [5] = "distance",
            [6] = "angle", [7] = "unknown", [8] = "symmetric", [9] = "cam", [10] = "gear", [11] = "width", [12] = "lock",
            [13] = "rackpinion", [14] = "unknown", [15] = "path", [16] = "lock", [17] = "screw", [18] = "coupler",
            [19] = "universal", [20] = "coordinate", [21] = "slot", [22] = "hinge", [23] = "slider", [24] = "profilecenter",
            [25] = "magnetic",
        };

        // A mate feature's type name without "Mate": SolidWorks' names for them.
        private static string ByName(string name) {
            switch (name.ToLowerInvariant()) {
                case "coincident": return "coincident";
                case "concentric": return "concentric";
                case "perpendicular": return "perpendicular";
                case "parallel": return "parallel";
                case "tangent": return "tangent";
                case "distance": case "distancedim": return "distance";
                case "angle": case "angledim": case "planarangledim": return "angle";
                case "symmetric": return "symmetric";
                case "camfollower": return "cam";
                case "gear": return "gear";
                case "width": return "width";
                case "lock": case "inplace": case "locktosketch": return "lock";
                case "rackpinion": return "rackpinion";
                case "path": return "path";
                case "screw": return "screw";
                case "linearcoupler": return "coupler";
                case "universaljoint": return "universal";
                case "coordinate": return "lock";
                case "slot": return "slot";
                case "hinge": return "hinge";
                case "slider": return "slider";
                case "profilecenter": return "profilecenter";
                case "magnetic": return "magnetic";
                default: return null;
            }
        }

        // swMateEntity2ReferenceType_e, as IMateEntity2.ReferenceType gives it (ReferenceType2 doesn't follow it: a plane
        // came back 2 or 4, a cylinder 1 or 2, on SOLIDWORKS 2025's samples).
        private static int SafeInt(object o, string name) {
            try { return Com.Int(o, name); } catch { return -99; }
        }

        private static string Geom(int type) {
            switch (type) {
                case 0: return "point";
                case 1: return "line";
                case 2: return "circle";
                case 3: return "plane";
                case 4: return "cylinder";
                case 5: return "sphere";
                case 7: return "cone";
                default: return "unknown";
            }
        }

        private static void ReadMates(object doc, Dictionary<string, string> keys, Pbcad result) {
            var feature = Com.Call(doc, "FirstFeature");
            while (feature != null) {
                if (Debug) Console.WriteLine("DEBUG feature " + Com.Call(feature, "GetTypeName2") + " " + Com.Str(feature, "Name"));
                if (Com.Call(feature, "GetTypeName2") as string == "MateGroup") ReadGroup(feature, keys, result);
                feature = Com.Call(feature, "GetNextFeature");
            }
        }

        private static void ReadMatesIn(object component, Dictionary<string, string> keys, Pbcad result) {
            var feature = Com.Call(component, "FirstFeature");
            while (feature != null) {
                if (Com.Call(feature, "GetTypeName2") as string == "MateGroup") ReadGroup(feature, keys, result);
                feature = Com.Call(feature, "GetNextFeature");
            }
        }

        private static void ReadGroup(object group, Dictionary<string, string> keys, Pbcad result) {
            var sub = Com.Call(group, "GetFirstSubFeature");
            var unreadable = 0;
            while (sub != null) {
                try {
                    var suppressed = false;
                    try { suppressed = Com.Bool(sub, "IsSuppressed"); } catch { }
                    var mate = suppressed ? null : Com.Call(sub, "GetSpecificFeature2");
                    if (Debug) Console.WriteLine("DEBUG  mate " + Com.Str(sub, "Name") + " " + Com.Call(sub, "GetTypeName2") + " suppressed " + suppressed + " specific " + (mate == null ? "null" : "ok"));
                    var typeName = Com.Call(sub, "GetTypeName2") as string ?? "";
                    // An in-place mate fixes a part made in the assembly's context where it is.
                    if (mate != null && typeName == "MateInPlace") {
                        var component = Com.Get(mate, "Component");
                        var name = component == null ? null : Com.Str(component, "Name2");
                        if (name != null && keys.TryGetValue(name, out var fixedKey) && !result.Grounded.Contains(fixedKey)) result.Grounded.Add(fixedKey);
                        sub = Com.Call(sub, "GetNextSubFeature");
                        continue;
                    }
                    if (mate != null && typeName.StartsWith("Mate")) {
                        var m = new Pbcad.Mate { Name = Com.Str(sub, "Name") };
                        // By its feature type ("MateConcentric"), else by swMateType_e.
                        m.Type = ByName(typeName.Substring(4));
                        if (m.Type == null) {
                            var type = Com.Int(mate, "Type");
                            m.Type = MateTypes.TryGetValue(type, out var t) ? t : "unknown";
                        }
                        // Concentric with its rotation locked (2014+).
                        try { if (m.Type == "concentric") m.LockRotation = Convert.ToBoolean(Com.Get(Com.Call(sub, "GetDefinition"), "LockRotation")); } catch { }
                        var n = Convert.ToInt32(Com.Call(mate, "GetMateEntityCount"));
                        for (var i = 0; i < n; i++) {
                            var entity = Com.Call(mate, "MateEntity", i);
                            if (entity == null) continue;
                            var component = Com.Get(entity, "ReferenceComponent");
                            var name = component == null ? null : Com.Str(component, "Name2");
                            var key = name != null && keys.TryGetValue(name, out var k) ? k : null;
                            double[] p = Com.Get(entity, "EntityParams") as double[];
                            var e = new Pbcad.Entity { Part = key, Geom = Geom(SafeInt(entity, "ReferenceType")) };
                            if (p != null && p.Length >= 6) {
                                e.O = new[] { p[0] * Inch, p[1] * Inch, p[2] * Inch };
                                e.D = new[] { p[3], p[4], p[5] };
                                e.R = p.Length >= 7 ? p[6] * Inch : 0;
                            }
                            // A mate on a sub-assembly's face names the sub-assembly: the part of it there.
                            if (key == null && name != null && e.O != null) e.Part = key = NearestIn(name, e.O, keys);
                            if (Debug) Console.Error.WriteLine("DEBUG " + m.Name + " entity " + i + " type " + Com.Int(entity, "ReferenceType2") + " / " + SafeInt(entity, "ReferenceType") + " params " + (p == null ? "-" : string.Join(",", p.Select(x => x.ToString("0.####")))));
                            m.Entities.Add(e);
                        }
                        // The two parts it joins (a mate to the assembly's own planes joins a part to the ground).
                        var parts = m.Entities.Select(e => e.Part).Where(x => x != null).Distinct().ToList();
                        if (parts.Count == 2) {
                            m.A = parts[0];
                            m.B = parts[1];
                            result.Mates.Add(m);
                        }
                        else if (parts.Count == 1 && m.Entities.Count >= 2) {
                            m.A = parts[0];
                            m.B = "ground";
                            foreach (var e in m.Entities) if (e.Part == null) e.Part = "ground";
                            result.Mates.Add(m);
                        }
                    }
                }
                catch (Exception e) {
                    if (Debug) Console.WriteLine("DEBUG  failed: " + e);
                    unreadable++;
                }
                sub = Com.Call(sub, "GetNextSubFeature");
            }
            if (unreadable > 0) result.Notes.Add(unreadable + " mates couldn't be read");
        }

        private static bool HasMember(object o, string name) {
            try {
                Com.Get(o, name);
                return true;
            }
            catch { return false; }
        }
    }
}
