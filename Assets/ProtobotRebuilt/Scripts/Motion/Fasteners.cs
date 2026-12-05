using System.Collections.Generic;
using System.Linq;
using Parts_List;
using Protobot.Custom;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 140, GitHub issue #12: "more screw and nut types"): fasteners teams buy besides VEX's own, part type
    // "FSTN" made at start-up like RoboSource's spacers. #8-32 flat head screws (82° countersunk head, 0.322" across,
    // hex socket; length = overall, as flat heads are sold) and nylon pan head screws (white, 0.31" head) are made in
    // code: no CAD library has them. The thin nylock, nylon and aluminum nuts are VEX-CAD's own models (baked into
    // Resources/Parts/Fasteners by Tools > Protobot > Bake Fastener Meshes). Keys have no '-' (ids split on it).
    public class Fasteners : PartGenerator {
        public enum Shape { FlatHead, NylonScrew, Nut }

        public class Kind {
            public string key, name, family;   // family: the parts list's kind ("Flat head", "Nylon", "Nuts")
            public Shape shape;
            public float length;               // screws: overall (flat head) or under the head (pan head), inches
            public float density;              // g/cm³
            public string material;            // "steel", "nylon", "aluminum"
        }

        public const float Shank = 0.164f;                       // #8 major diameter
        public const float FlatHeadDiameter = 0.322f;
        public static readonly float FlatHeadHeight = (FlatHeadDiameter - Shank) / 2f / Mathf.Tan(41f * Mathf.Deg2Rad);   // 0.091"
        public const float PanHeadDiameter = 0.31f, PanHeadHeight = 0.105f;

        private static Kind Flat(string key, float length, string label) => new() { key = key, name = label + " flat head screw", family = "Flat head", shape = Shape.FlatHead, length = length, density = 7.9f, material = "steel" };
        private static Kind Nylon(string key, float length, string label) => new() { key = key, name = label + " nylon screw", family = "Nylon", shape = Shape.NylonScrew, length = length, density = 1.15f, material = "nylon" };

        public static readonly Kind[] All = {
            Flat("FH25", 0.25f, "1/4\""), Flat("FH38", 0.375f, "3/8\""), Flat("FH50", 0.5f, "1/2\""), Flat("FH62", 0.625f, "5/8\""),
            Flat("FH75", 0.75f, "3/4\""), Flat("FH100", 1f, "1\""), Flat("FH125", 1.25f, "1 1/4\""), Flat("FH150", 1.5f, "1 1/2\""), Flat("FH200", 2f, "2\""),
            Nylon("NY25", 0.25f, "1/4\""), Nylon("NY38", 0.375f, "3/8\""), Nylon("NY50", 0.5f, "1/2\""), Nylon("NY75", 0.75f, "3/4\""), Nylon("NY100", 1f, "1\""),
            new() { key = "TNL", name = "Thin nylock nut", family = "Nuts", shape = Shape.Nut, density = 7.9f, material = "steel" },
            new() { key = "NYN", name = "Nylon nut", family = "Nuts", shape = Shape.Nut, density = 1.15f, material = "nylon" },
            new() { key = "ALN", name = "Aluminum nut", family = "Nuts", shape = Shape.Nut, density = 2.7f, material = "aluminum" },
        };

        public static Kind Of(string key) => All.FirstOrDefault(k => k.key == key) ?? All[2];

        public static PartType CreateType() {
            var obj = new GameObject("Fasteners");
            obj.SetActive(false);
            Object.DontDestroyOnLoad(obj);
            var type = obj.AddComponent<PartType>();
            type.id = "FSTN";
            type.group = PartType.PartGroup.Structure;
            var generator = obj.AddComponent<Fasteners>();
            generator.param1 = new Parameter { name = "Kind", value = "FH50" };
            generator.param2 = new Parameter { name = "" };
            return type;
        }

        public override List<string> GetParam1Options() => All.Select(k => k.key).ToList();
        public override List<string> GetParam2Options() => new();
        public override Mesh GetMesh() => MeshOf(Of(param1.value));

        /// <summary>The thread under the head (what goes through parts), for a screw.</summary>
        public static float Thread(Kind k) => k.shape == Shape.FlatHead ? k.length - FlatHeadHeight : k.length;

        // ------------------------------------------------------------------ meshes

        private static readonly Dictionary<string, Mesh> meshes = new();

        public static Mesh MeshOf(Kind k) {
            if (meshes.TryGetValue(k.key, out var known) && known != null) return known;
            Mesh mesh;
            if (k.shape == Shape.Nut) {
                var baked = Resources.Load<Mesh>("Parts/Fasteners/" + k.key);
                mesh = baked != null ? baked : NutStandIn();
            }
            else mesh = ScrewMesh(k);
            return meshes[k.key] = mesh;
        }

        // A screw as the app's screws are: the head above z = 0, the thread down to z = -thread, the axis along z.
        private static Mesh ScrewMesh(Kind k) {
            var b = new Builder();
            var r = Shank / 2f;
            var thread = Thread(k);
            var tip = Mathf.Min(0.02f, thread * 0.2f);
            // the shank and its chamfered tip (a lathe, bottom up)
            b.Lathe(new[] { new Vector2(0f, -thread), new Vector2(r - tip, -thread), new Vector2(r, -thread + tip), new Vector2(r, 0f) });
            if (k.shape == Shape.FlatHead) {
                var R = FlatHeadDiameter / 2f;
                var h = FlatHeadHeight;
                b.Lathe(new[] { new Vector2(r, 0f), new Vector2(R, h - 0.012f), new Vector2(R, h) });
                // the top with a 3/32" hex socket 0.06" deep
                b.TopWithHex(h, R, 0.09375f / 2f / Mathf.Cos(30f * Mathf.Deg2Rad), 0.06f);
            }
            else {
                var R = PanHeadDiameter / 2f;
                var h = PanHeadHeight;
                // the underside, the side and a low dome
                b.Lathe(new[] { new Vector2(r, 0f), new Vector2(R, 0f), new Vector2(R, h * 0.62f), new Vector2(R * 0.93f, h * 0.84f), new Vector2(R * 0.78f, h * 0.96f), new Vector2(R * 0.55f, h), new Vector2(0f, h) });
            }
            var mesh = b.Make("Fastener " + k.key);
            return mesh;
        }

        // (only if the baked nut is missing: a plain hex)
        private static Mesh NutStandIn() {
            var b = new Builder();
            b.Lathe(new[] { new Vector2(0.082f, -0.13f), new Vector2(0.18f, -0.13f), new Vector2(0.18f, 0f), new Vector2(0.082f, 0f), new Vector2(0.082f, -0.13f) }, 6);
            return b.Make("Fastener nut");
        }

        private class Builder {
            private readonly List<Vector3> verts = new();
            private readonly List<int> tris = new();
            private const int Sides = 36;

            // A surface of revolution through profile points (radius, z), each band its own vertices (sharp edges).
            public void Lathe(Vector2[] profile, int sides = Sides) {
                for (var p = 0; p + 1 < profile.Length; p++) {
                    var a = profile[p];
                    var c = profile[p + 1];
                    if ((a - c).sqrMagnitude < 1e-10f) continue;
                    var start = verts.Count;
                    for (var s = 0; s <= sides; s++) {
                        var t = s * Mathf.PI * 2f / sides;
                        var d = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f);
                        verts.Add(d * a.x + Vector3.forward * a.y);
                        verts.Add(d * c.x + Vector3.forward * c.y);
                    }
                    for (var s = 0; s < sides; s++) {
                        var i = start + s * 2;
                        tris.AddRange(new[] { i, i + 1, i + 3, i, i + 3, i + 2 });
                    }
                }
            }

            // A flat top at height z out to radius R, with a hex socket (corner radius hr, depth). Wound as the lathe's
            // bands are (Make turns the whole mesh round if that's inside out).
            public void TopWithHex(float z, float R, float hr, float depth) {
                var top = Vector3.forward * z;
                var hex = Enumerable.Range(0, 6).Select(i => new Vector3(Mathf.Cos(i * Mathf.PI / 3f), Mathf.Sin(i * Mathf.PI / 3f), 0f) * hr).ToArray();
                // the ring between the hex and the rim: per hex side, the rim's arc over it fanned to its two corners
                for (var i = 0; i < 6; i++) {
                    var h0 = verts.Count;
                    verts.Add(hex[i] + top);
                    verts.Add(hex[(i + 1) % 6] + top);
                    var arc = verts.Count;
                    const int Per = 6;
                    for (var s = 0; s <= Per; s++) {
                        var t = (i + s / (float)Per) * Mathf.PI / 3f;
                        verts.Add(new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f) * R + top);
                    }
                    for (var s = 0; s < Per; s++) {
                        var corner = s < Per / 2 ? h0 : h0 + 1;
                        tris.AddRange(new[] { corner, arc + s + 1, arc + s });
                    }
                    tris.AddRange(new[] { h0, h0 + 1, arc + Per / 2 });
                    // the socket's wall below that side
                    var w = verts.Count;
                    verts.Add(hex[i] + top);
                    verts.Add(hex[(i + 1) % 6] + top);
                    verts.Add(hex[i] + top - Vector3.forward * depth);
                    verts.Add(hex[(i + 1) % 6] + top - Vector3.forward * depth);
                    tris.AddRange(new[] { w, w + 3, w + 1, w, w + 2, w + 3 });
                }
                // the socket's bottom
                var c = verts.Count;
                verts.Add(top - Vector3.forward * depth);
                foreach (var h in hex) verts.Add(h + top - Vector3.forward * depth);
                for (var i = 0; i < 6; i++) tris.AddRange(new[] { c, c + 1 + (i + 1) % 6, c + 1 + i });
            }

            public Mesh Make(string name) {
                // wound to face out as Unity draws (the same sign of volume as RoboSource's rings, which are right)
                var mesh = new Mesh { name = name };
                mesh.SetVertices(verts);
                if (Mathf.Sign(Volume(verts, tris)) != OutwardSign) {
                    for (var i = 0; i < tris.Count; i += 3) (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
                }
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static float Volume(IList<Vector3> v, IList<int> t) {
            var volume = 0f;
            for (var i = 0; i < t.Count; i += 3) volume += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]])) / 6f;
            return volume;
        }

        private static float outwardSign;
        private static float OutwardSign {
            get {
                if (outwardSign == 0f) {
                    var ring = RoboSourceSpacers.MeshOf(RoboSourceSpacers.All[3]);
                    outwardSign = Mathf.Sign(Volume(ring.vertices, ring.triangles));
                }
                return outwardSign;
            }
        }

        /// <summary>Cubic inches of a mesh (closed).</summary>
        public static float CubicInches(Mesh mesh) {
            var v = mesh.vertices;
            var total = 0f;
            for (var s = 0; s < mesh.subMeshCount; s++) total += Volume(v, mesh.GetTriangles(s));
            return Mathf.Abs(total);
        }

        // ------------------------------------------------------------------ materials

        private static readonly Dictionary<string, Material> materials = new();

        private static Material[] MaterialsOf(Kind k, Mesh mesh) {
            var main = MaterialFor(k.material);
            if (mesh.subMeshCount == 2) return new[] { main, MaterialFor("nylon") };   // a nylock's ring
            return new[] { main };
        }

        private static Material MaterialFor(string name) {
            if (materials.TryGetValue(name, out var known) && known != null) return known;
            Material m = null;
            if (name == "steel") {
                // the original screws' own steel
                var screw = PartsManager.GetPartType("SCRW");
                var renderer = screw != null ? screw.GetComponentInChildren<MeshRenderer>(true) : null;
                if (renderer != null) m = renderer.sharedMaterial;
            }
            if (m == null) {
                var source = Interface.Interface.Instance != null ? Interface.Interface.Instance.plasticMaterial : null;
                m = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.name = "Fastener " + name;
                var color = name == "nylon" ? new Color(0.42f, 0.42f, 0.41f) : name == "aluminum" ? new Color(0.36f, 0.37f, 0.38f) : new Color(0.32f, 0.33f, 0.34f);
                m.color = color;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", name == "nylon" ? 0.25f : 0.5f);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", name == "nylon" ? 0f : 0.6f);
            }
            return materials[name] = m;
        }

        // ------------------------------------------------------------------ parts

        // Placing snaps by a template (its holes and model): one hidden copy per kind.
        private static readonly Dictionary<string, PartData> templates = new();

        public override bool TryGetPartData(out PartData partData) {
            var k = Of(param1.value);
            if (!templates.TryGetValue(k.key, out partData) || partData == null) {
                var obj = Generate(new Vector3(0f, -1000f, 0f), Quaternion.identity);
                obj.SetActive(false);
                obj.name = "Fastener template " + k.key;
                obj.hideFlags = HideFlags.HideInHierarchy;
                Object.DontDestroyOnLoad(obj);
                partData = obj.GetComponent<PartData>() ?? obj.AddComponent<PartData>();
                partData.param1Value = k.key;
                templates[k.key] = partData;
            }
            return true;
        }

        public override GameObject Generate(Vector3 position, Quaternion rotation) {
            var k = Of(param1.value);
            var obj = new GameObject(k.name) { tag = k.shape == Shape.Nut ? "Object" : "Screw" };
            obj.transform.SetPositionAndRotation(position, rotation);
            var mesh = MeshOf(k);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterials = MaterialsOf(k, mesh);
            obj.AddComponent<MeshCollider>().sharedMesh = mesh;
            var partName = obj.AddComponent<PartName>();
            partName.name = k.name;
            partName.weightInGrams = CubicInches(mesh) * 16.387f * k.density;
            if (k.shape == Shape.Nut) {
                var thick = mesh.bounds.size.z;
                CustomParts.AddHoles(obj, new[] { new CustomHole { center = new Vector3(0f, 0f, -thick / 2f), axis = Vector3.forward, size = 0.135f, depth = thick, threaded = true } });
            }
            else {
                // (its thread length before the Screw makes its hole detector from it, as a pneumatic fitting's)
                Screw.Lengths[mesh] = Thread(k);
                obj.AddComponent<PartData>().param1Value = k.key;
                obj.AddComponent<Screw>();
            }
            SetId(obj);
            return obj;
        }
    }
}
