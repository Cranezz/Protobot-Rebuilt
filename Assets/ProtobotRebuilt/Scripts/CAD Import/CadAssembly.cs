using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import with mates, `Docs/CAD import concept.md` section 3): one mate or joint between two parts,
    /// in the build's frame once read. `type` is what the CAD program called it, normalized:
    /// constraints (SolidWorks mates, Inventor constraints): coincident, concentric, parallel, perpendicular, tangent,
    /// distance, angle, lock, width, symmetric, insert (Inventor: concentric + faces together), and couplings that take
    /// no freedom away (gear, rackpinion, screw, cam, path, coupler, universal, slot, unknown);
    /// joints (Fusion joints, Inventor joints, Onshape mates, SolidWorks hinge/slider mates): rigid, revolute, slider,
    /// cylindrical, pinslot, planar, ball, with an origin and axis.</summary>
    public class CadMate {
        public string type = "";
        public string name = "";
        public string a, b;                    // part keys
        public Vector3 origin, axis = Vector3.up, axis2 = Vector3.right;
        public bool hasFrame;                  // origin/axis given (joints)
        public bool lockRotation;              // a concentric mate with its rotation locked (SolidWorks)
        public readonly List<CadEntity> entities = new();

        public override string ToString() => type + " " + a + " / " + b + (name.Length > 0 ? " (" + name + ")" : "");
    }

    /// <summary>V2: what a mate holds on one part: a point, a line or axis (line, cylinder, circle, cone), or a plane,
    /// in the build's frame.</summary>
    public class CadEntity {
        public string part;
        public string geom = "unknown";        // point, line, plane, cylinder, circle, cone, sphere, unknown
        public Vector3 origin, dir;
        public float radius;                   // inches (a hole's or a shaft's)
        public bool IsAxis => geom is "line" or "cylinder" or "circle" or "cone";
        public bool IsPlane => geom == "plane";
        public bool IsPoint => geom is "point" or "sphere";
    }

    /// <summary>V2: a model file with mates (.pbcad), written by Protobot's CAD readers (SolidWorks and Inventor through
    /// `Tools/CadBridge`, Fusion through its script `ProtobotExport.py`, Onshape through `OnshapeImport`). A zip of
    /// assembly.json (the parts: key, name, source file, mesh, pose; mates; grounded parts; the up axis; inches) and
    /// mesh.bin (each mesh's vertices as float32 x, y, z in its part's own frame, inches, then its triangles as int32),
    /// in the CAD program's right-handed frame.</summary>
    public static class CadAssembly {
        public const string Extension = "pbcad";
        public const int Version = 1;

        [Serializable] public class FileData {
            public string format = "protobot-cad";
            public int version = Version;
            public string source = "", file = "", up = "y";
            public List<PartData> parts = new();
            public List<MeshData> meshes = new();
            public List<MateData> mates = new();
            public List<string> grounded = new();
            public List<string> notes = new();     // what the reader couldn't read (shown in the import window)
            public List<GroupData> groups = new(); // rigid sub-assemblies: their parts move as one
        }

        [Serializable] public class GroupData {
            public List<string> keys = new();
        }

        [Serializable] public class PartData {
            public string key = "", name = "", file = "";
            public int mesh = -1;
            public float[] m = new float[16];      // world = m * local, row-major 4x4 (column vectors), inches
            public float[] color = new float[0];   // r, g, b (0-1), or none
        }

        [Serializable] public class MeshData {
            public int vertices, triangles;        // counts (triangles in indices / 3)
        }

        [Serializable] public class MateData {
            public string type = "", name = "", a = "", b = "";
            public bool suppressed, lockRotation;
            public float[] o = new float[0], d = new float[0], d2 = new float[0];   // joint origin and axes
            public List<EntityData> e = new();
        }

        [Serializable] public class EntityData {
            public string part = "", geom = "unknown";
            public float[] o = new float[0], d = new float[0];
            public float r;
        }

        /// <summary>A .pbcad's parts as bodies (one per part, named by its path in the assembly, `key` = its part key)
        /// and its mates, in the CAD file's own frame (right-handed, inches): the importer turns them onto the build's
        /// axes as it does any file.</summary>
        public class Contents {
            public FileData data;
            public readonly List<(string key, string name, List<Vector3> vertices, List<int> triangles, Color? color)> parts = new();
            public readonly List<CadMate> mates = new();
            public CadImporter.Up up = CadImporter.Up.Y;
        }

        public static Contents Read(string path) {
            using var stream = File.OpenRead(path);
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            var jsonEntry = zip.GetEntry("assembly.json") ?? throw new Exception("it has no assembly.json in it");
            string json;
            using (var reader = new StreamReader(jsonEntry.Open())) json = reader.ReadToEnd();
            var data = JsonUtility.FromJson<FileData>(json) ?? throw new Exception("its assembly.json can't be read");
            if (data.format != "protobot-cad") throw new Exception("it isn't a Protobot CAD export");
            if (data.version > Version) throw new Exception("it was made by a newer Protobot: update Protobot to open it");
            var binEntry = zip.GetEntry("mesh.bin") ?? throw new Exception("it has no mesh.bin in it");
            byte[] bin;
            using (var s = binEntry.Open())
            using (var copy = new MemoryStream()) {
                s.CopyTo(copy);
                bin = copy.ToArray();
            }
            var contents = new Contents { data = data, up = (data.up ?? "y").ToLowerInvariant() == "z" ? CadImporter.Up.Z : CadImporter.Up.Y };
            // Meshes (shared by copies of one part file).
            var meshes = new List<(Vector3[] v, int[] t)>();
            var offset = 0;
            foreach (var m in data.meshes) {
                var v = new Vector3[m.vertices];
                for (var i = 0; i < m.vertices; i++) {
                    v[i] = new Vector3(BitConverter.ToSingle(bin, offset), BitConverter.ToSingle(bin, offset + 4), BitConverter.ToSingle(bin, offset + 8));
                    offset += 12;
                }
                var t = new int[m.triangles * 3];
                for (var i = 0; i < t.Length; i++) {
                    t[i] = BitConverter.ToInt32(bin, offset);
                    offset += 4;
                }
                meshes.Add((v, t));
            }
            foreach (var p in data.parts) {
                if (p.mesh < 0 || p.mesh >= meshes.Count || p.m == null || p.m.Length != 16) continue;
                var (v, t) = meshes[p.mesh];
                if (t.Length < 3) continue;
                var matrix = Matrix(p.m);
                var vertices = v.Select(x => matrix.MultiplyPoint3x4(x)).ToList();
                // A mirrored copy (a CAD mirror component) turns its triangles round.
                var triangles = t.ToList();
                if (matrix.determinant < 0)
                    for (var i = 0; i < triangles.Count; i += 3) (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
                Color? color = p.color != null && p.color.Length >= 3 ? new Color(p.color[0], p.color[1], p.color[2]) : null;
                contents.parts.Add((p.key, string.IsNullOrEmpty(p.name) ? p.key : p.name, vertices, triangles, color));
            }
            foreach (var m in data.mates) {
                if (m.suppressed || string.IsNullOrEmpty(m.a) || string.IsNullOrEmpty(m.b) || m.a == m.b) continue;
                var mate = new CadMate { type = (m.type ?? "").ToLowerInvariant(), name = m.name ?? "", a = m.a, b = m.b, lockRotation = m.lockRotation };
                if (m.o != null && m.o.Length == 3 && m.d != null && m.d.Length == 3) {
                    mate.hasFrame = true;
                    mate.origin = V(m.o);
                    mate.axis = V(m.d).normalized;
                    mate.axis2 = m.d2 != null && m.d2.Length == 3 ? V(m.d2).normalized : Vector3.Cross(mate.axis, Mathf.Abs(mate.axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                }
                foreach (var e in m.e ?? new List<EntityData>())
                    mate.entities.Add(new CadEntity {
                        part = e.part, geom = (e.geom ?? "unknown").ToLowerInvariant(),
                        origin = e.o != null && e.o.Length == 3 ? V(e.o) : Vector3.zero,
                        dir = e.d != null && e.d.Length == 3 ? V(e.d).normalized : Vector3.zero,
                        radius = e.r,
                    });
                contents.mates.Add(mate);
            }
            return contents;
        }

        private static Vector3 V(float[] a) => new(a[0], a[1], a[2]);

        private static Matrix4x4 Matrix(float[] m) {
            var matrix = new Matrix4x4();
            for (var r = 0; r < 4; r++)
            for (var c = 0; c < 4; c++)
                matrix[r, c] = m[r * 4 + c];
            return matrix;
        }

        /// <summary>The mate's points and directions through a map (the importer's axes, scale and grounding shift).</summary>
        public static void Transform(CadMate mate, Func<Vector3, Vector3> point, Func<Vector3, Vector3> direction) {
            if (mate.hasFrame) {
                mate.origin = point(mate.origin);
                mate.axis = direction(mate.axis).normalized;
                mate.axis2 = direction(mate.axis2).normalized;
            }
            foreach (var e in mate.entities) {
                e.origin = point(e.origin);
                if (e.dir != Vector3.zero) e.dir = direction(e.dir).normalized;
            }
        }

        /// <summary>Writes a .pbcad (used by Protobot's own readers inside the app: Onshape, and tests).</summary>
        public static void Write(string path, FileData data, List<(Vector3[] vertices, int[] triangles)> meshes) {
            data.meshes = meshes.Select(m => new MeshData { vertices = m.vertices.Length, triangles = m.triangles.Length / 3 }).ToList();
            using var stream = File.Create(path);
            using var zip = new ZipArchive(stream, ZipArchiveMode.Create);
            using (var writer = new StreamWriter(zip.CreateEntry("assembly.json").Open())) writer.Write(JsonUtility.ToJson(data));
            using var bin = new BinaryWriter(zip.CreateEntry("mesh.bin").Open());
            foreach (var (vertices, triangles) in meshes) {
                foreach (var v in vertices) {
                    bin.Write(v.x);
                    bin.Write(v.y);
                    bin.Write(v.z);
                }
                foreach (var t in triangles) bin.Write(t);
            }
        }
    }
}
