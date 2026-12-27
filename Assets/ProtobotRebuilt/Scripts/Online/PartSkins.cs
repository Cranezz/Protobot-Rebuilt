using System.Collections.Generic;
using System.Linq;
using Protobot.Motion;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Online {
    /// <summary>
    /// V2 (build 148): skins on parts. A skin (a plain color or a pattern: `Cosmetics.IsSkin`) goes on one or more areas
    /// (materials) of a part; one copy of a skin covers every area of one part it's on, so a part with a skin on its hub and
    /// tire uses one, and a part can wear several different skins. Saved in the part's state ("skins:slot=id=RRGGBB|...",
    /// the area's own color kept to take it off again), so everyone who opens the build sees them; how many of a skin a
    /// build may use is how many the player has (<see cref="Left"/>). Plain colors set the area's color; patterns swap in
    /// the Finish shader (worked out in inches from the part's own shape: VEX's models have no texture layout).
    /// </summary>
    public class PartSkins : MonoBehaviour {
        public const string Key = "skins";
        private static PartSkins instance;
        private long seenVersion = -1;
        private readonly Dictionary<SavedObject, string> applied = new();
        private readonly Dictionary<(Renderer, int), Material> originals = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode) return;
            var go = new GameObject("Part Skins") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PartSkins>();
        }

        public struct Slot {
            public int index;
            public string id;
            public Color original;
        }

        /// <summary>The skins on a part's areas.</summary>
        public static List<Slot> Of(GameObject part) {
            var list = new List<Slot>();
            var token = Dynamics.Token(part, Key);
            if (string.IsNullOrEmpty(token)) return list;
            foreach (var entry in token.Split('|')) {
                var bits = entry.Split('=');
                if (bits.Length < 3 || !int.TryParse(bits[0], out var index)) continue;
                ColorUtility.TryParseHtmlString("#" + bits[2], out var original);
                list.Add(new Slot { index = index, id = bits[1], original = original });
            }
            return list;
        }

        public static string Write(IEnumerable<Slot> slots) {
            var list = slots.OrderBy(s => s.index).Select(s => s.index + "=" + s.id + "=" + ColorUtility.ToHtmlStringRGB(s.original)).ToList();
            return list.Count > 0 ? string.Join("|", list) : null;
        }

        /// <summary>How many parts of the open build wear this skin (one copy each).</summary>
        public static int Used(string id) {
            var n = 0;
            foreach (var saved in Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)) {
                if (!saved.gameObject.activeInHierarchy || saved.gameObject.IsDeleted()) continue;
                if (string.IsNullOrEmpty(saved.state) || !saved.state.Contains(Key + ":")) continue;
                if (Of(saved.gameObject).Any(s => s.id == id)) n++;
            }
            return n;
        }

        /// <summary>Copies of a skin still free in this build.</summary>
        public static int Left(string id) => Cosmetics.CountOf(id) - Used(id);

        /// <summary>Puts a skin on some areas of a part (one undo step). Refused when none are left.</summary>
        public static bool Apply(GameObject part, IEnumerable<int> areas, Cosmetics.Item skin) {
            if (part == null || skin == null || !part.TryGetComponent(out Renderer renderer)) return false;
            var slots = Of(part);
            var wears = slots.Any(s => s.id == skin.id);
            if (!wears && Left(skin.id) <= 0) {
                Interface.Interface.Say("You've used every " + skin.name + " skin you have: open a case for more, or take one off another part", false);
                return false;
            }
            var before = new SkinElement(part);
            var materials = renderer.sharedMaterials;
            foreach (var index in areas) {
                if (index < 0 || index >= materials.Length) continue;
                var had = slots.FindIndex(s => s.index == index);
                var original = had >= 0 ? slots[had].original : materials[index] != null ? materials[index].color : Color.white;
                if (had >= 0) slots.RemoveAt(had);
                slots.Add(new Slot { index = index, id = skin.id, original = original });
            }
            Dynamics.SetToken(part, Key, Write(slots));
            StateSystem.AddElement(before);
            StateSystem.AddState(new SkinElement(part));
            Audio.Sounds.Play(Audio.Sounds.Tick, 0.5f);
            Refresh();
            return true;
        }

        /// <summary>Takes the skins off some areas (they go back to their own colors).</summary>
        public static void Remove(GameObject part, IEnumerable<int> areas) {
            if (part == null) return;
            var slots = Of(part);
            var drop = new HashSet<int>(areas);
            if (!slots.Any(s => drop.Contains(s.index))) return;
            var before = new SkinElement(part);
            slots.RemoveAll(s => drop.Contains(s.index));
            Dynamics.SetToken(part, Key, Write(slots));
            StateSystem.AddElement(before);
            StateSystem.AddState(new SkinElement(part));
            Audio.Sounds.Play(Audio.Sounds.Tick, 0.4f);
            Refresh();
        }

        /// <summary>The area's own material while a skin covers it (null: no skin there, or it was never swapped).</summary>
        public static Material OriginalOf(Renderer renderer, int index) =>
            instance != null && instance.originals.TryGetValue((renderer, index), out var m) ? m : null;

        public static void Refresh() {
            if (instance != null) instance.seenVersion = -1;
        }

        private void LateUpdate() {
            var version = Dynamics.Version;
            if (version == seenVersion) return;
            seenVersion = version;
            foreach (var saved in Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)) {
                var token = Dynamics.Token(saved.gameObject, Key) ?? "";
                applied.TryGetValue(saved, out var was);
                if ((was ?? "") == token) continue;
                Show(saved, was ?? "", token);
                applied[saved] = token;
            }
            foreach (var gone in applied.Keys.Where(k => k == null).ToList()) applied.Remove(gone);
        }

        // Puts the part's areas as its token says: areas that lost their skin get their own look back.
        private void Show(SavedObject saved, string was, string now) {
            if (!saved.TryGetComponent(out Renderer renderer)) return;
            var old = Parse(was);
            var slots = Of(saved.gameObject);
            var materials = renderer.sharedMaterials.ToArray();
            var mesh = saved.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
            var changed = false;
            foreach (var o in old) {
                if (slots.Any(s => s.index == o.index && s.id == o.id) || o.index >= materials.Length) continue;
                if (originals.TryGetValue((renderer, o.index), out var original) && original != null) {
                    materials[o.index] = original;
                    originals.Remove((renderer, o.index));
                }
                else if (materials[o.index] != null) {
                    materials[o.index] = new Material(materials[o.index]);
                    SetColor(materials[o.index], o.original);
                }
                changed = true;
            }
            foreach (var s in slots) {
                if (s.index >= materials.Length) continue;
                var item = Cosmetics.Find(s.id);
                if (item == null) continue;   // a skin from a newer version
                if (!originals.ContainsKey((renderer, s.index))) originals[(renderer, s.index)] = materials[s.index];
                var source = originals[(renderer, s.index)];
                var m = MaterialFor(item, source, mesh, saved.transform.lossyScale);
                if (m == null) continue;
                materials[s.index] = m;
                changed = true;
            }
            if (changed) renderer.sharedMaterials = materials;
        }

        /// <summary>V2 (build 151): the material a skin puts on an area whose own material is `source` (a plain color on a
        /// Lit copy, a pattern through the finish shader sized to the mesh). The part panel renders previews with it.</summary>
        public static Material MaterialFor(Cosmetics.Item item, Material source, Mesh mesh, Vector3 scale) {
            Material m;
            if (Cosmetics.IsPlainColor(item) && source != null && source.shader.name.Contains("Lit")) {
                m = new Material(source) { name = "Skin " + item.id };
                SetColor(m, item.color);
                return m;
            }
            var finish = Cosmetics.FinishFor(item);
            if (finish == null) return null;
            m = new Material(finish) { name = "Skin " + item.id };
            if (mesh != null) {
                var b = mesh.bounds;
                m.SetVector("_BoundsMin", b.min);
                m.SetVector("_BoundsMax", b.max);
                m.SetFloat("_Unit", Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z), 1e-4f));
            }
            return m;
        }

        /// <summary>V2 (build 214): the color areas with a skin on them in a saved part's edits.</summary>
        public static HashSet<int> AreasIn(string states) => new(Parse(Dynamics.TokenIn(states, Key)).Select(s => s.index));

        private static List<Slot> Parse(string token) {
            var list = new List<Slot>();
            if (string.IsNullOrEmpty(token)) return list;
            foreach (var entry in token.Split('|')) {
                var bits = entry.Split('=');
                if (bits.Length < 3 || !int.TryParse(bits[0], out var index)) continue;
                ColorUtility.TryParseHtmlString("#" + bits[2], out var original);
                list.Add(new Slot { index = index, id = bits[1], original = original });
            }
            return list;
        }

        private static void SetColor(Material material, Color color) {
            color.a = material.color.a;
            material.color = color;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        }

        private class SkinElement : IElement {
            private readonly GameObject part;
            private readonly string value;

            public SkinElement(GameObject part) {
                this.part = part;
                value = Dynamics.Token(part, Key);
            }

            public void Load() {
                if (part == null) return;
                Dynamics.SetToken(part, Key, value);
                Refresh();
            }
        }
    }
}
