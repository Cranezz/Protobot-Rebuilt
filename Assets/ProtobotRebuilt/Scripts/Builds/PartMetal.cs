using System.Collections.Generic;
using System.Linq;
using Protobot.Motion;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Builds {
    // V2 (build 219, GitHub #52 and a player who wanted aluminum hardware): what a placed metal part is made of: aluminum
    // or steel, changed in the part panel (several parts at once too) without placing it again. It changes the weight (so
    // the balance, the simulation and the parts list), the look, and the name in the parts list.
    // Kept as "metal:aluminum" or "metal:steel" in the part's saved state, only when it isn't what the part comes in.
    public static class PartMetal {
        public static readonly string[] Names = { "Aluminum", "Steel" };
        private const string Token = "metal";
        private const float Aluminum = 2.70f, Steel = 7.85f;   // g/cm³
        private const float Darker = 0.7f;                      // steel's gray next to aluminum's

        private static readonly string[] Structure = {
            "ANGL", "CCHL", "UCHL", "RAIL", "RAILS", "PLTE", "BSPT", "GSET", "VXANGLESTOCK", "VXCCHANNELSTOCK", "VXCHASSISRAILS",
            "VXPLATESTOCK", "VXSEGMENTEDANGLE", "VXSLOTTEDANGLE", "VXGUSSETSVEX",
        };
        private static readonly string[] Hardware = { "SCRW", "NUT", "CLMP", "SNDF", "VXSTANDOFFVEX" };

        /// <summary>A part that comes in metal and can be had in the other one.</summary>
        public static bool Offered(GameObject part) {
            if (part == null || !part.TryGetComponent(out SavedObject saved) || string.IsNullOrEmpty(saved.id)) return false;
            var type = saved.id.Split('-')[0];
            return Structure.Contains(type) || Hardware.Contains(type) || saved.id.StartsWith("WSHR-Steel");
        }

        /// <summary>What it comes in: steel for hardware and parts named so.</summary>
        private static bool OwnSteel(GameObject part) {
            var id = part.GetComponent<SavedObject>().id;
            if (id.Contains("Aluminum")) return false;
            var type = id.Split('-')[0];
            return id.Contains("Steel") || type == "SCRW" || type == "NUT" || type == "CLMP" || type == "WSHR";
        }

        /// <summary>0 aluminum, 1 steel.</summary>
        public static int Of(GameObject part) => Dynamics.Token(part, Token) switch {
            "aluminum" => 0, "steel" => 1, _ => OwnSteel(part) ? 1 : 0,
        };

        public static void Set(IEnumerable<GameObject> parts, int metal) {
            var changing = parts.Where(p => Offered(p) && Of(p) != metal).ToList();
            if (changing.Count == 0) return;
            StateSystem.AddElements(changing.Select(p => (IElement)new Element(p)).ToList());
            foreach (var part in changing) {
                Dynamics.SetToken(part, Token, (metal == 1) == OwnSteel(part) ? null : metal == 1 ? "steel" : "aluminum");
                Tint(part, metal == 1);
                Refresh(part);
            }
            StateSystem.AddState(new State(changing.Select(p => (IElement)new Element(p)).ToList()));
            Object.FindAnyObjectByType<PartListOutput>()?.CalculatePartsList();
            Audio.Sounds.Play(Audio.Sounds.Tick);
        }

        // Bare metal gets lighter or darker; a painted part or one with a skin keeps its color.
        private static void Tint(GameObject part, bool steel) {
            if (!part.TryGetComponent(out Renderer renderer) || Online.PartSkins.Of(part).Count > 0) return;
            var type = PartsManager.GetPartType(part.GetComponent<SavedObject>().id);
            if (type == null) return;
            var bare = type.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null && m.HasProperty("_BaseColor")).Select(m => m.color).ToList();
            var own = OwnSteel(part);
            foreach (var material in renderer.materials) {
                if (material == null) continue;
                foreach (var color in bare) {
                    var other = own ? Bright(color, 1f / Darker) : Bright(color, Darker);
                    if (!Near(material.color, color) && !Near(material.color, other)) continue;
                    var now = steel == own ? color : other;
                    now.a = material.color.a;
                    material.color = now;
                    break;
                }
            }
        }

        private static Color Bright(Color c, float by) => new(Mathf.Min(1f, c.r * by), Mathf.Min(1f, c.g * by), Mathf.Min(1f, c.b * by), c.a);
        private static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.03f;

        /// <summary>The part's weight and name as its metal says (also after a build opens, a paste, an undo).</summary>
        public static void Refresh(GameObject part) {
            if (part == null || !part.TryGetComponent(out Parts_List.PartName name)) return;
            var shown = part.GetComponent<Shown>();
            var other = Offered(part) ? Dynamics.Token(part, Token) : null;
            if ((shown != null ? shown.metal : null) == other) return;
            if (shown == null) shown = part.AddComponent<Shown>();
            if (shown.metal != null) {   // back to what it comes in
                name.weightInGrams /= shown.by;
                name.name = name.name.Replace(shown.Suffix, "");
            }
            shown.metal = other;
            shown.by = other == "steel" ? Steel / Aluminum : Aluminum / Steel;
            if (other == null) return;
            name.weightInGrams *= shown.by;
            name.name += shown.Suffix;
        }

        /// <summary>What a part's weight and name are changed for now.</summary>
        private class Shown : MonoBehaviour {
            public string metal;
            public float by = 1f;
            public string Suffix => " (" + metal + ")";
        }

        // Undo: the metal and the colors.
        private class Element : IElement {
            private readonly GameObject part;
            private readonly string metal;
            private readonly Color[] colors;

            public Element(GameObject part) {
                this.part = part;
                metal = Dynamics.Token(part, Token);
                colors = part.TryGetComponent(out Renderer r) ? r.sharedMaterials.Select(m => m != null && m.HasProperty("_BaseColor") ? m.color : Color.white).ToArray() : new Color[0];
            }

            public void Load() {
                if (part == null) return;
                Dynamics.SetToken(part, Token, metal);
                if (part.TryGetComponent(out Renderer r)) {
                    var materials = r.materials;
                    for (var i = 0; i < materials.Length && i < colors.Length; i++)
                        if (materials[i] != null) materials[i].color = colors[i];
                }
                Refresh(part);
            }
        }
    }
}
