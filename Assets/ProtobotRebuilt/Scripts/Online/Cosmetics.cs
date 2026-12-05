using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode;
using UnityEngine;

namespace Protobot.Online {
    /// <summary>
    /// V2 (Phase C/D of Docs/Arena plan.md): cosmetics and Gears. Cosmetics are attached to the robot but aren't parts (no
    /// colliders, no weight, left out of the build, the sandbox, inspection and prices): a hat floating over it, an aura
    /// round it on the tiles, a trail behind it, light under it (CosmeticRig draws them). Each player has a loadout (one
    /// per kind, PlayerPrefs `V2.Cosmetics.Loadout`) that goes on whatever robot they drive, and everyone in an online match
    /// sees it (`RobotPacket.cosmetics`). Items come only from cases, bought with Gears, which are earned only by playing
    /// (Cloud Code `Locker.js`: the roll is done there; RecordMatch.js / SubmitSkillsRun.js pay the Gears). The ids must
    /// match Locker.js (cs/_lockercheck.cs).
    /// </summary>
    public static class Cosmetics {
        public enum Kind { Hat, Aura, Trail, Glow }
        public enum Rarity { Common, Rare, Epic, Legendary, Mythic }

        public class Item {
            public string id, name;
            public Kind kind;
            public Rarity rarity;
            public Color color = Color.white;
            public bool rainbow;
        }

        public class Case {
            public string id, name, about;
            public int price;
            public Kind[] kinds;   // null: every kind
        }

        public static readonly int[] Odds = { 60, 25, 10, 4, 1 };              // percent, by rarity (as Locker.js)
        public static readonly int[] DuplicateGears = { 15, 30, 60, 120, 250 };

        public static readonly Case[] Cases = {
            new Case { id = "gear", name = "Gear case", price = 100, about = "Any hat, aura, trail or underglow." },
            new Case { id = "hat", name = "Hat case", price = 150, about = "Hats only.", kinds = new[] { Kind.Hat } },
        };

        private static Item I(string id, string name, Kind kind, Rarity rarity, Color color, bool rainbow = false) =>
            new Item { id = id, name = name, kind = kind, rarity = rarity, color = color, rainbow = rainbow };

        private static readonly Color Red = new(1f, 0.22f, 0.2f), Blue = new(0.2f, 0.5f, 1f), Green = new(0.25f, 1f, 0.4f),
            Purple = new(0.7f, 0.3f, 1f), Gold = new(1f, 0.75f, 0.2f), Cyan = new(0.2f, 0.95f, 1f), Orange = new(1f, 0.5f, 0.1f);

        public static readonly Item[] All = {
            I("hat.party.red", "Party hat (red)", Kind.Hat, Rarity.Common, Red),
            I("hat.party.blue", "Party hat (blue)", Kind.Hat, Rarity.Common, Blue),
            I("hat.beanie", "Beanie", Kind.Hat, Rarity.Common, new Color(0.15f, 0.55f, 0.3f)),
            I("hat.tophat", "Top hat", Kind.Hat, Rarity.Rare, new Color(0.08f, 0.08f, 0.09f)),
            I("hat.cone", "Traffic cone", Kind.Hat, Rarity.Rare, Orange),
            I("hat.propeller", "Propeller cap", Kind.Hat, Rarity.Epic, Blue),
            I("hat.wizard", "Wizard hat", Kind.Hat, Rarity.Epic, new Color(0.3f, 0.15f, 0.6f)),
            I("hat.crown", "Crown", Kind.Hat, Rarity.Legendary, Gold),
            I("hat.halo", "Halo", Kind.Hat, Rarity.Legendary, new Color(1f, 0.95f, 0.6f)),
            I("hat.gear", "Golden gear", Kind.Hat, Rarity.Mythic, Gold),

            I("aura.white", "White aura", Kind.Aura, Rarity.Common, Color.white),
            I("aura.red", "Red aura", Kind.Aura, Rarity.Common, Red),
            I("aura.blue", "Blue aura", Kind.Aura, Rarity.Common, Blue),
            I("aura.green", "Green aura", Kind.Aura, Rarity.Rare, Green),
            I("aura.purple", "Purple aura", Kind.Aura, Rarity.Rare, Purple),
            I("aura.gold", "Gold aura", Kind.Aura, Rarity.Epic, Gold),
            I("aura.rainbow", "Rainbow aura", Kind.Aura, Rarity.Legendary, Color.white, true),
            I("aura.twin", "Twin rings", Kind.Aura, Rarity.Mythic, Color.white, true),

            I("trail.white", "White trail", Kind.Trail, Rarity.Common, Color.white),
            I("trail.red", "Red trail", Kind.Trail, Rarity.Common, Red),
            I("trail.blue", "Blue trail", Kind.Trail, Rarity.Common, Blue),
            I("trail.green", "Green trail", Kind.Trail, Rarity.Rare, Green),
            I("trail.gold", "Gold trail", Kind.Trail, Rarity.Epic, Gold),
            I("trail.rainbow", "Rainbow trail", Kind.Trail, Rarity.Legendary, Color.white, true),
            I("trail.comet", "Comet trail", Kind.Trail, Rarity.Mythic, Color.white, true),

            I("glow.cyan", "Cyan underglow", Kind.Glow, Rarity.Common, Cyan),
            I("glow.purple", "Purple underglow", Kind.Glow, Rarity.Rare, Purple),
            I("glow.orange", "Orange underglow", Kind.Glow, Rarity.Rare, Orange),
            I("glow.gold", "Gold underglow", Kind.Glow, Rarity.Epic, Gold),
            I("glow.rainbow", "Rainbow underglow", Kind.Glow, Rarity.Legendary, Color.white, true),
        };

        public static Item Find(string id) => string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(i => i.id == id);
        public static IEnumerable<Item> Of(Kind kind) => All.Where(i => i.kind == kind);
        public static IEnumerable<Item> In(Case box) => All.Where(i => box.kinds == null || box.kinds.Contains(i.kind));

        public static string KindName(Kind k) => k switch { Kind.Hat => "Hat", Kind.Aura => "Aura", Kind.Trail => "Trail", _ => "Underglow" };
        public static string KindNames(Kind k) => k switch { Kind.Hat => "Hats", Kind.Aura => "Auras", Kind.Trail => "Trails", _ => "Underglows" };

        public static Color RarityColor(Rarity r) => r switch {
            Rarity.Common => new Color(0.62f, 0.66f, 0.72f),
            Rarity.Rare => new Color(0.25f, 0.55f, 1f),
            Rarity.Epic => new Color(0.68f, 0.35f, 1f),
            Rarity.Legendary => new Color(1f, 0.68f, 0.15f),
            _ => new Color(1f, 0.3f, 0.45f),
        };

        // ------------------------------------------------------------------ what the player has

        private const string OwnedKey = "V2.Cosmetics.Owned", LoadoutKey = "V2.Cosmetics.Loadout", GearsKey = "V2.Cosmetics.Gears";

        /// <summary>Items the player owns (last known from the server; kept for when it can't be reached).</summary>
        public static HashSet<string> Owned { get; private set; } = new(PlayerPrefs.GetString(OwnedKey, "").Split(',').Where(s => s.Length > 0));
        public static int Gears { get; private set; } = PlayerPrefs.GetInt(GearsKey, 0);
        public static bool Loaded { get; private set; }
        public static event Action Changed;

        /// <summary>What the player wears: one item id per kind (owned items only).</summary>
        public static string Loadout {
            get => string.Join(",", PlayerPrefs.GetString(LoadoutKey, "").Split(',').Where(id => Owned.Contains(id) && Find(id) != null));
            private set => PlayerPrefs.SetString(LoadoutKey, value);
        }

        public static Item Equipped(Kind kind) => Parse(Loadout).FirstOrDefault(i => i.kind == kind);

        /// <summary>Puts an item on (taking off the one of its kind), or takes it off when it's on.</summary>
        public static void Toggle(Item item) {
            if (item == null || !Owned.Contains(item.id)) return;
            var list = Parse(Loadout).ToList();
            var on = list.Any(i => i.id == item.id);
            list.RemoveAll(i => i.kind == item.kind);
            if (!on) list.Add(item);
            Loadout = string.Join(",", list.Select(i => i.id));
            PlayerPrefs.Save();
            Builds.ActionLog.Write("online", "loadout " + Loadout);
            Changed?.Invoke();
        }

        /// <summary>A loadout's items (unknown ids left out: a newer version's).</summary>
        public static IEnumerable<Item> Parse(string loadout) =>
            (loadout ?? "").Split(',').Select(s => Find(s.Trim())).Where(i => i != null).GroupBy(i => i.kind).Select(g => g.First());

        private static void Store(JObject result) {
            if (result == null) return;
            if (result.TryGetValue("gears", out var g)) Gears = g.Value<int>();
            if (result.TryGetValue("owned", out var o) && o is JArray list) Owned = new HashSet<string>(list.Select(x => x.ToString()));
            PlayerPrefs.SetString(OwnedKey, string.Join(",", Owned));
            PlayerPrefs.SetInt(GearsKey, Gears);
            Loaded = true;
            Changed?.Invoke();
        }

        /// <summary>The player's Gears and items from the server (null: it couldn't be reached).</summary>
        public static async Task<string> Refresh() {
            if (!await OnlineServices.Start()) return OnlineServices.Problem ?? "Not connected";
            try {
                var json = await CloudCodeService.Instance.CallEndpointAsync("Locker", new Dictionary<string, object> { { "action", "get" } });
                Store(JsonConvert.DeserializeObject<JObject>(json));
                return null;
            }
            catch (Exception e) {
                Debug.LogWarning("[Online] locker: " + e.Message);
                return "The locker couldn't be reached";
            }
        }

        public class Opened {
            public Item item;
            public bool duplicate;
            public int refund;
            public string problem;
        }

        /// <summary>Opens a case (the server takes its price and rolls the item).</summary>
        public static async Task<Opened> Open(Case box) {
            if (!await OnlineServices.Start()) return new Opened { problem = OnlineServices.Problem ?? "Not connected" };
            try {
                var json = await CloudCodeService.Instance.CallEndpointAsync("Locker", new Dictionary<string, object> { { "action", "open" }, { "box", box.id } });
                var result = JsonConvert.DeserializeObject<JObject>(json);
                if (result == null) return new Opened { problem = "No answer from the server" };
                if (result.TryGetValue("error", out var error)) {
                    Store(result);
                    return new Opened { problem = error.ToString() };
                }
                Store(result);
                var item = Find(result.Value<string>("item"));
                Builds.ActionLog.Write("online", "case " + box.id + ": " + result.Value<string>("item") + (result.Value<bool>("duplicate") ? " (duplicate)" : ""));
                return new Opened { item = item, duplicate = result.Value<bool>("duplicate"), refund = result.Value<int>("refund"),
                                    problem = item == null ? "That item needs a newer version of Protobot" : null };
            }
            catch (Exception e) {
                Debug.LogWarning("[Online] case: " + e.Message);
                return new Opened { problem = "The case couldn't be opened: " + e.Message };
            }
        }

        /// <summary>Gears a match or skills run just paid (from RecordMatch / SubmitSkillsRun's answer).</summary>
        public static int Earned(JObject gears, bool announce) {
            if (gears == null) return 0;
            var earned = gears.Value<int>("earned");
            Gears = gears.Value<int>("gears");
            PlayerPrefs.SetInt(GearsKey, Gears);
            Changed?.Invoke();
            if (announce && earned > 0) Interface.Interface.Announce("+" + earned + " Gears (" + Gears + " in your Locker)");
            return earned;
        }

        // ------------------------------------------------------------------ models

        private static readonly Dictionary<string, Mesh> meshes = new();
        private static Material glow;
        private static readonly Dictionary<string, Material> materials = new();

        /// <summary>The additive glow material for an item (Resources/Cosmetics/Glow, Protobot/Glow).</summary>
        public static Material GlowFor(Item item, float pulse = 0f, int mode = 0, float intensity = 1.2f) {
            var key = item.id + "|" + pulse + "|" + mode + "|" + intensity;
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            if (glow == null) glow = Resources.Load<Material>("Cosmetics/Glow");
            if (glow == null) {
                var shader = Shader.Find("Protobot/Glow");
                if (shader == null) return null;
                glow = new Material(shader);
            }
            m = new Material(glow) { name = "Glow " + item.id };
            m.SetColor("_Color", item.color);
            m.SetFloat("_Rainbow", item.rainbow ? 1f : 0f);
            m.SetFloat("_Pulse", pulse);
            m.SetFloat("_Mode", mode);
            m.SetFloat("_Intensity", intensity);
            materials[key] = m;
            return m;
        }

        /// <summary>A plain lit material for hats.</summary>
        public static Material Lit(Color color, float metallic = 0f, float smooth = 0.35f, float glow = 0f) {
            var key = "lit|" + ColorUtility.ToHtmlStringRGB(color) + "|" + metallic + "|" + smooth + "|" + glow;
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Hat" };
            m.SetColor("_BaseColor", color);
            m.color = color;
            m.SetFloat("_Metallic", Mathf.Min(metallic, 0.35f));   // (the app has no reflections to show: full metal draws black)
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Cull", 0f);   // both sides (crowns and blades are open shapes)
            if (glow > 0f) {   // lights itself (the halo)
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * glow);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            materials[key] = m;
            return m;
        }

        /// <summary>A hat's model (bottom middle at the origin, up +y, about 4" across), with its parts named for
        /// what moves ("Spin": propeller blades and the gear turn).</summary>
        public static GameObject MakeHat(Item item) {
            var root = new GameObject("Hat " + item.id);
            void Part(Mesh mesh, Material mat, Vector3 at, string name = "Part") {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = at;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            var c = item.color;
            switch (item.id) {
                case "hat.party.red":
                case "hat.party.blue":
                    Part(Cached("cone", () => Lathe(new[] { (1.6f, 0f), (0f, 4.2f) }, 32)), Lit(c), Vector3.zero);
                    Part(Cached("pompom", () => Sphere(0.45f)), Lit(Color.white), new Vector3(0f, 4.25f, 0f));
                    Part(Cached("partyband", () => Torus(1.35f, 0.12f)), Lit(new Color(1f, 0.9f, 0.3f)), new Vector3(0f, 0.6f, 0f));
                    break;
                case "hat.beanie":
                    Part(Cached("dome", () => Lathe(Dome(2f, 2f), 32)), Lit(c, 0f, 0.1f), Vector3.zero);
                    Part(Cached("beaniecuff", () => Lathe(new[] { (2.1f, 0f), (2.1f, 0.7f), (0f, 0.7f) }, 32)), Lit(c * 0.8f, 0f, 0.1f), Vector3.zero);
                    Part(Cached("pompom", () => Sphere(0.45f)), Lit(Color.white, 0f, 0.05f), new Vector3(0f, 2.1f, 0f));
                    break;
                case "hat.tophat":
                    Part(Cached("tophat", () => Lathe(new[] { (2.6f, 0f), (2.6f, 0.15f), (1.5f, 0.15f), (1.6f, 3.6f), (0f, 3.6f) }, 40)), Lit(c, 0f, 0.6f), Vector3.zero);
                    Part(Cached("topband", () => Lathe(new[] { (1.53f, 0.2f), (1.55f, 0.75f) }, 40)), Lit(new Color(0.7f, 0.1f, 0.1f)), Vector3.zero);
                    break;
                case "hat.cone":
                    Part(Cached("trafficcone", () => Lathe(new[] { (1.9f, 0f), (1.9f, 0.25f), (1.2f, 0.25f), (0.25f, 4.6f), (0f, 4.6f) }, 32)), Lit(c, 0f, 0.5f), Vector3.zero);
                    Part(Cached("conestripe", () => Lathe(new[] { (0.83f, 1.8f), (0.6f, 2.7f) }, 32)), Lit(Color.white, 0f, 0.5f), Vector3.zero);
                    break;
                case "hat.propeller":
                    Part(Cached("dome", () => Lathe(Dome(2f, 2f), 32)), Lit(c), Vector3.zero);
                    Part(Cached("stalk", () => Lathe(new[] { (0.12f, 0f), (0.12f, 0.6f), (0f, 0.6f) }, 12)), Lit(Color.gray, 0.8f, 0.6f), new Vector3(0f, 1.95f, 0f));
                    Part(Cached("blades", () => Blades(2.4f, 0.45f, 0.06f)), Lit(new Color(1f, 0.25f, 0.2f)), new Vector3(0f, 2.55f, 0f), "Spin");
                    break;
                case "hat.wizard":
                    Part(Cached("wizard", () => Lathe(new[] { (2.8f, 0f), (2.8f, 0.12f), (1.5f, 0.12f), (0.9f, 2.5f), (0.35f, 4.4f), (0f, 5.6f) }, 32)), Lit(c, 0f, 0.2f), Vector3.zero);
                    Part(Cached("wizardband", () => Torus(1.42f, 0.14f)), Lit(Gold, 0.9f, 0.7f), new Vector3(0f, 0.4f, 0f));
                    break;
                case "hat.crown":
                    Part(Cached("crown", () => Crown(1.8f, 1.2f, 7)), Lit(c, 1f, 0.75f), Vector3.zero);
                    Part(Cached("gem", () => Sphere(0.28f)), Lit(new Color(0.85f, 0.1f, 0.2f), 0f, 0.9f), new Vector3(0f, 0.6f, -1.8f));
                    break;
                case "hat.halo":
                    Part(Cached("halo", () => Torus(1.8f, 0.2f)), Lit(c, 0.2f, 0.5f, 0.8f), new Vector3(0f, 1.2f, 0f));
                    break;
                case "hat.gear":
                    Part(Cached("gear", () => GearMesh(2.2f, 1.75f, 12, 0.6f, 0.6f)), Lit(c, 1f, 0.8f), new Vector3(0f, 2.6f, 0f), "Spin");
                    break;
                default:
                    Part(Cached("cone", () => Lathe(new[] { (1.6f, 0f), (0f, 4.2f) }, 32)), Lit(c), Vector3.zero);
                    break;
            }
            return root;
        }

        private static Mesh Cached(string key, Func<Mesh> make) {
            if (meshes.TryGetValue(key, out var m) && m != null) return m;
            m = make();
            m.name = "Cosmetic " + key;
            meshes[key] = m;
            return m;
        }

        private static (float r, float y)[] Dome(float r, float h) {
            var points = new List<(float, float)>();
            for (var i = 0; i <= 10; i++) {
                var a = i / 10f * Mathf.PI / 2f;
                points.Add((Mathf.Cos(a) * r, Mathf.Sin(a) * h));
            }
            return points.ToArray();
        }

        /// <summary>A shape turned round +y from a profile of (radius, height) points (outer surface, bottom to top;
        /// a first point at radius > 0 and height 0 gets a bottom).</summary>
        public static Mesh Lathe((float r, float y)[] profile, int sides) {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (var i = 0; i < profile.Length - 1; i++) {
                var (r0, y0) = profile[i];
                var (r1, y1) = profile[i + 1];
                for (var s = 0; s < sides; s++) {
                    float a0 = s * Mathf.PI * 2f / sides, a1 = (s + 1) * Mathf.PI * 2f / sides;
                    var b = v.Count;
                    v.Add(new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0));
                    v.Add(new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0));
                    v.Add(new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1));
                    v.Add(new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1));
                    t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                }
            }
            if (profile[0].r > 0f) {   // the bottom
                var center = v.Count;
                v.Add(new Vector3(0f, profile[0].y, 0f));
                for (var s = 0; s < sides; s++) {
                    float a0 = s * Mathf.PI * 2f / sides, a1 = (s + 1) * Mathf.PI * 2f / sides;
                    var b = v.Count;
                    v.Add(new Vector3(Mathf.Cos(a0) * profile[0].r, profile[0].y, Mathf.Sin(a0) * profile[0].r));
                    v.Add(new Vector3(Mathf.Cos(a1) * profile[0].r, profile[0].y, Mathf.Sin(a1) * profile[0].r));
                    t.AddRange(new[] { center, b, b + 1 });
                }
            }
            return Finish(v, t);
        }

        public static Mesh Sphere(float r) {
            var profile = new List<(float, float)>();
            for (var i = 0; i <= 12; i++) {
                var a = -Mathf.PI / 2f + i / 12f * Mathf.PI;
                profile.Add((Mathf.Cos(a) * r, Mathf.Sin(a) * r));
            }
            profile[0] = (0f, -r);
            return Lathe(profile.ToArray(), 20);
        }

        public static Mesh Torus(float radius, float tube, int sides = 48, int around = 12) {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (var i = 0; i <= sides; i++)
                for (var j = 0; j <= around; j++) {
                    float a = i * Mathf.PI * 2f / sides, b = j * Mathf.PI * 2f / around;
                    var r = radius + Mathf.Cos(b) * tube;
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(b) * tube, Mathf.Sin(a) * r));
                }
            for (var i = 0; i < sides; i++)
                for (var j = 0; j < around; j++) {
                    int p = i * (around + 1) + j, q = (i + 1) * (around + 1) + j;
                    t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 });
                }
            return Finish(v, t);
        }

        private static Mesh Crown(float r, float h, int points) {
            var v = new List<Vector3>();
            var t = new List<int>();
            var n = points * 2;
            for (var i = 0; i <= n; i++) {
                var a = i * Mathf.PI * 2f / n;
                var top = i % 2 == 0 ? h * 1.6f : h;
                v.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                v.Add(new Vector3(Mathf.Cos(a) * r, top, Mathf.Sin(a) * r));
            }
            for (var i = 0; i < n; i++) {
                int b = i * 2;
                t.AddRange(new[] { b, b + 1, b + 2, b + 2, b + 1, b + 3 });   // outside
                t.AddRange(new[] { b, b + 2, b + 1, b + 2, b + 3, b + 1 });   // inside
            }
            return Finish(v, t);
        }

        private static Mesh Blades(float length, float width, float thick) {
            var v = new List<Vector3>();
            var t = new List<int>();
            void Box(Vector3 c, Vector3 s) {
                var b = v.Count;
                for (var k = 0; k < 8; k++) v.Add(c + Vector3.Scale(s / 2f, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                int[] f = { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 };
                foreach (var i in f) t.Add(b + i);
            }
            Box(new Vector3(length / 4f, 0f, 0f), new Vector3(length / 2f, thick, width));
            Box(new Vector3(-length / 4f, 0f, 0f), new Vector3(length / 2f, thick, width));
            return Finish(v, t);
        }

        /// <summary>A gear standing up (its axle along z), teeth tips at `outer`, roots at `inner`.</summary>
        private static Mesh GearMesh(float outer, float inner, int teeth, float thick, float hole) {
            var outline = new List<Vector2>();
            for (var i = 0; i < teeth; i++) {
                var a = i * Mathf.PI * 2f / teeth;
                var w = Mathf.PI / teeth;
                outline.Add(new Vector2(Mathf.Cos(a - w * 0.5f), Mathf.Sin(a - w * 0.5f)) * inner);
                outline.Add(new Vector2(Mathf.Cos(a - w * 0.3f), Mathf.Sin(a - w * 0.3f)) * outer);
                outline.Add(new Vector2(Mathf.Cos(a + w * 0.3f), Mathf.Sin(a + w * 0.3f)) * outer);
                outline.Add(new Vector2(Mathf.Cos(a + w * 0.5f), Mathf.Sin(a + w * 0.5f)) * inner);
            }
            var v = new List<Vector3>();
            var t = new List<int>();
            var n = outline.Count;
            // faces: a ring between the outline and the hole (one hole point per outline point)
            foreach (var z in new[] { -thick / 2f, thick / 2f }) {
                var b = v.Count;
                for (var i = 0; i < n; i++) {
                    var a = Mathf.Atan2(outline[i].y, outline[i].x);
                    v.Add(new Vector3(outline[i].x, outline[i].y, z));
                    v.Add(new Vector3(Mathf.Cos(a) * hole, Mathf.Sin(a) * hole, z));
                }
                for (var i = 0; i < n; i++) {
                    int p = b + i * 2, q = b + (i + 1) % n * 2;
                    if (z > 0) t.AddRange(new[] { p, q, p + 1, q, q + 1, p + 1 });
                    else t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 });
                }
            }
            // the rim and the hole's wall
            var s = v.Count;
            for (var i = 0; i < n; i++) {
                var a = Mathf.Atan2(outline[i].y, outline[i].x);
                v.Add(new Vector3(outline[i].x, outline[i].y, -thick / 2f));
                v.Add(new Vector3(outline[i].x, outline[i].y, thick / 2f));
                v.Add(new Vector3(Mathf.Cos(a) * hole, Mathf.Sin(a) * hole, -thick / 2f));
                v.Add(new Vector3(Mathf.Cos(a) * hole, Mathf.Sin(a) * hole, thick / 2f));
            }
            for (var i = 0; i < n; i++) {
                int p = s + i * 4, q = s + (i + 1) % n * 4;
                t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 });
                t.AddRange(new[] { p + 2, q + 2, p + 3, q + 2, q + 3, p + 3 });
            }
            return Finish(v, t);
        }

        private static Mesh Finish(List<Vector3> v, List<int> t) {
            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
