using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace ProtobotCadBridge {
    /// <summary>A .pbcad being made: parts (each a mesh and a pose, inches, the CAD program's right-handed frame), mates
    /// and joints, grounded parts and rigid groups (sub-assemblies that move as one), notes. Protobot reads it with
    /// `CadAssembly.Read` (Assets/ProtobotRebuilt/Scripts/CAD Import/CadAssembly.cs): keep the two in step.</summary>
    public class Pbcad {
        public string Source = "", File = "", Up = "y";
        public readonly List<Part> Parts = new List<Part>();
        public readonly List<Mesh> Meshes = new List<Mesh>();
        public readonly List<Mate> Mates = new List<Mate>();
        public readonly List<string> Grounded = new List<string>();
        public readonly List<List<string>> Groups = new List<List<string>>();
        public readonly List<string> Notes = new List<string>();

        public class Part {
            public string Key, Name, File;
            public int Mesh = -1;
            public double[] M = new double[16];   // row-major 4x4, world = M * local (column vectors), inches
            public double[] Color;
        }

        public class Mesh {
            public readonly List<float> Vertices = new List<float>();   // x, y, z (inches, the part's frame)
            public readonly List<int> Triangles = new List<int>();
            private readonly Dictionary<(int, int, int), int> index = new Dictionary<(int, int, int), int>();

            /// <summary>A vertex (shared with one at the same place, to 1e-5").</summary>
            public int Vertex(double x, double y, double z) {
                var key = ((int)Math.Round(x * 1e5), (int)Math.Round(y * 1e5), (int)Math.Round(z * 1e5));
                if (index.TryGetValue(key, out var i)) return i;
                i = Vertices.Count / 3;
                Vertices.Add((float)x);
                Vertices.Add((float)y);
                Vertices.Add((float)z);
                index[key] = i;
                return i;
            }

            public void Triangle(int a, int b, int c) {
                if (a == b || b == c || a == c) return;
                Triangles.Add(a);
                Triangles.Add(b);
                Triangles.Add(c);
            }
        }

        public class Mate {
            public string Type = "", Name = "", A, B;
            public bool LockRotation;
            public double[] O, D, D2;           // joints: origin, axis, second axis (inches / unit)
            public readonly List<Entity> Entities = new List<Entity>();
        }

        public class Entity {
            public string Part, Geom = "unknown";
            public double[] O, D;
            public double R;
        }

        public void Write(string path) {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var temp = path + ".part";
            using (var stream = System.IO.File.Create(temp))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create)) {
                using (var writer = new StreamWriter(zip.CreateEntry("assembly.json").Open(), new UTF8Encoding(false))) writer.Write(Json());
                using (var bin = new BinaryWriter(zip.CreateEntry("mesh.bin", CompressionLevel.Fastest).Open())) {
                    foreach (var mesh in Meshes) {
                        foreach (var v in mesh.Vertices) bin.Write(v);
                        foreach (var t in mesh.Triangles) bin.Write(t);
                    }
                }
            }
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            System.IO.File.Move(temp, path);
        }

        // ------------------------------------------------------------------ JSON (Unity's JsonUtility reads it)

        private string Json() {
            var j = new StringBuilder();
            j.Append("{\"format\":\"protobot-cad\",\"version\":1");
            j.Append(",\"source\":").Append(S(Source)).Append(",\"file\":").Append(S(File)).Append(",\"up\":").Append(S(Up));
            j.Append(",\"parts\":[");
            j.Append(string.Join(",", Parts.Select(p => "{\"key\":" + S(p.Key) + ",\"name\":" + S(p.Name) + ",\"file\":" + S(p.File) + ",\"mesh\":" + p.Mesh
                                                        + ",\"m\":" + A(p.M) + ",\"color\":" + A(p.Color ?? new double[0]) + "}")));
            j.Append("],\"meshes\":[");
            j.Append(string.Join(",", Meshes.Select(m => "{\"vertices\":" + m.Vertices.Count / 3 + ",\"triangles\":" + m.Triangles.Count / 3 + "}")));
            j.Append("],\"mates\":[");
            j.Append(string.Join(",", Mates.Select(m =>
                "{\"type\":" + S(m.Type) + ",\"name\":" + S(m.Name) + ",\"a\":" + S(m.A) + ",\"b\":" + S(m.B) + ",\"suppressed\":false,\"lockRotation\":" + (m.LockRotation ? "true" : "false")
                + ",\"o\":" + A(m.O) + ",\"d\":" + A(m.D) + ",\"d2\":" + A(m.D2)
                + ",\"e\":[" + string.Join(",", m.Entities.Select(e => "{\"part\":" + S(e.Part) + ",\"geom\":" + S(e.Geom) + ",\"o\":" + A(e.O) + ",\"d\":" + A(e.D) + ",\"r\":" + N(e.R) + "}")) + "]}")));
            j.Append("],\"grounded\":[").Append(string.Join(",", Grounded.Select(S)));
            j.Append("],\"groups\":[").Append(string.Join(",", Groups.Select(g => "{\"keys\":[" + string.Join(",", g.Select(S)) + "]}")));
            j.Append("],\"notes\":[").Append(string.Join(",", Notes.Select(S)));
            j.Append("]}");
            return j.ToString();
        }

        private static string N(double x) => double.IsNaN(x) || double.IsInfinity(x) ? "0" : x.ToString("R", CultureInfo.InvariantCulture);
        private static string A(double[] a) => a == null ? "[]" : "[" + string.Join(",", a.Select(N)) + "]";

        private static string S(string s) {
            if (s == null) return "\"\"";
            var b = new StringBuilder("\"");
            foreach (var c in s) {
                switch (c) {
                    case '"': b.Append("\\\""); break;
                    case '\\': b.Append("\\\\"); break;
                    case '\n': b.Append("\\n"); break;
                    case '\r': b.Append("\\r"); break;
                    case '\t': b.Append("\\t"); break;
                    default:
                        if (c < 0x20) b.Append("\\u").Append(((int)c).ToString("x4"));
                        else b.Append(c);
                        break;
                }
            }
            return b.Append('"').ToString();
        }
    }
}
