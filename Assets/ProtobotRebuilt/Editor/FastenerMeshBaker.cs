using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Protobot.EditorTools {
    /// <summary>V2 (build 140, GitHub issue #12): VEX-CAD's thin nylock, nylon and aluminum nuts baked in inches into
    /// Resources/Parts/Fasteners (loaded by Motion/Fasteners at runtime), laid out as the app's nuts are: the hole along
    /// z, one face at z = 0 and the nut toward -z, a nylock's nylon ring at the far (-z) end like the original's nylock.
    /// The models themselves (Assets/Protobot/Parts/Models) are never changed.</summary>
    public static class FastenerMeshBaker {
        private static readonly (string key, string fbx)[] Nuts = {
            ("TNL", "Assets/Protobot/Parts/Models/Structure/Hardware/Nut Thin Nylock.fbx"),
            ("NYN", "Assets/Protobot/Parts/Models/Structure/Hardware/Nut Nylon.fbx"),
            ("ALN", "Assets/Protobot/Parts/Models/Structure/Hardware/Nut Alu.fbx"),
        };
        private const string Folder = "Assets/ProtobotRebuilt/Resources/Parts/Fasteners";

        [MenuItem("Tools/Protobot/Bake Fastener Meshes")]
        public static void Bake() => Debug.Log(Run());

        public static string Run() {
            Directory.CreateDirectory(Folder);
            var report = "";
            foreach (var (key, fbx) in Nuts) {
                var source = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().FirstOrDefault(m => m.name.EndsWith("_LOD0"))
                             ?? AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().FirstOrDefault();
                if (source == null) { report += key + ": no mesh in " + fbx + "\n"; continue; }
                var verts = source.vertices.Select(v => v * 39.3701f).ToArray();
                var normals = source.normals;
                // the thin way (the hole's axis) becomes z
                var size = source.bounds.size;
                var thin = size.x < size.y ? (size.x < size.z ? 0 : 2) : (size.y < size.z ? 1 : 2);
                Vector3 Axes(Vector3 v) => thin == 0 ? new Vector3(v.y, v.z, v.x) : thin == 1 ? new Vector3(v.z, v.x, v.y) : v;   // (even permutations: no mirror)
                verts = verts.Select(Axes).ToArray();
                normals = normals.Select(Axes).ToArray();
                var subs = Enumerable.Range(0, source.subMeshCount).Select(i => source.GetTriangles(i)).ToArray();
                // a nylock's nylon (the smaller sub-mesh) at the -z end: turned half round about x if it's at +z
                if (subs.Length == 2) {
                    // (the nylon ring sits inside the hex: it reaches less far from the axis)
                    var mid = new Vector2(verts.Average(v => v.x), verts.Average(v => v.y));
                    float Reach(int[] t) => t.Max(i => (new Vector2(verts[i].x, verts[i].y) - mid).magnitude);
                    var nylon = Reach(subs[0]) < Reach(subs[1]) ? 0 : 1;
                    var zNylon = subs[nylon].Average(i => verts[i].z);
                    var zSteel = subs[1 - nylon].Average(i => verts[i].z);
                    if (zNylon > zSteel) {
                        verts = verts.Select(v => new Vector3(v.x, -v.y, -v.z)).ToArray();
                        normals = normals.Select(n => new Vector3(n.x, -n.y, -n.z)).ToArray();
                    }
                    if (nylon == 0) subs = new[] { subs[1], subs[0] };   // steel first, nylon second
                }
                var box = new Bounds(verts[0], Vector3.zero);
                foreach (var v in verts) box.Encapsulate(v);
                var shift = new Vector3(-box.center.x, -box.center.y, -box.max.z);
                verts = verts.Select(v => v + shift).ToArray();
                var mesh = new Mesh { name = "Fastener " + key };
                if (verts.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = verts;
                mesh.normals = normals;
                mesh.subMeshCount = subs.Length;
                for (var i = 0; i < subs.Length; i++) mesh.SetTriangles(subs[i], i);
                mesh.RecalculateBounds();
                var path = Folder + "/" + key + ".asset";
                var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (old != null) { EditorUtility.CopySerialized(mesh, old); EditorUtility.SetDirty(old); }
                else AssetDatabase.CreateAsset(mesh, path);
                // volume (in³) for its weight
                var volume = 0f;
                foreach (var t in subs)
                    for (var i = 0; i < t.Length; i += 3) volume += Vector3.Dot(verts[t[i]], Vector3.Cross(verts[t[i + 1]], verts[t[i + 2]])) / 6f;
                report += key + ": " + mesh.bounds.size.ToString("F3") + " in, " + subs.Length + " sub-meshes, volume " + Mathf.Abs(volume).ToString("F4") + " in³\n";
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return report;
        }
    }
}
