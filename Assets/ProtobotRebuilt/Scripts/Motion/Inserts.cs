using System.Collections.Generic;
using System.Linq;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 168, a player's idler gear): which insert a wheel's, gear's or sprocket's middle hole has.
    // Square: it turns with the shaft. Round (token "insert:round"): it spins freely on the shaft, like an idler gear
    // between two others; GearTrain makes it a rotor of its own turning on that shaft.
    // V2 (build 192, the owner's ask): the insert is plastic or metal too (token "insertmat:plastic|metal"; none = by the
    // part: plastic gears, wheels and sprockets get VEX's plastic inserts, metal ones the metal inserts). Four kinds,
    // chosen in the part panel's Insert dropdown or the right-click menu; one undo step.
    // V2 (#49, #51): it can be taken out (token "insertnone:1": only the look, the part turns as it did with the one it had),
    // and a plastic one has a color of its own (token "insertcolor:RRGGBB"; none = the green it always was).
    public static class Inserts {
        public enum Kind { PlasticSquare, PlasticRound, MetalSquare, MetalRound, None }

        public static readonly string[] Names = { "Plastic square", "Plastic round", "Metal square", "Metal round", "None" };

        private static readonly string[] Keys = { "insert", "insertmat", "insertnone", "insertcolor" };

        public static bool IsNone(GameObject part) => Dynamics.Token(part, "insertnone") == "1";

        public static bool IsRound(GameObject part) => Dynamics.Token(part, "insert") == "round";

        /// <summary>Whether the part's insert is metal: chosen, else by what the part is made of.</summary>
        public static bool IsMetal(GameObject part) {
            var chosen = Dynamics.Token(part, "insertmat");
            if (chosen == "metal") return true;
            if (chosen == "plastic") return false;
            return MetalPart(part);
        }

        // VEX's high strength gears, wheels, sprockets and pulleys are plastic; a part named steel/aluminum/metal isn't.
        private static bool MetalPart(GameObject part) {
            if (part == null) return false;
            var name = part.name.ToLowerInvariant();
            if (part.TryGetComponent(out SavedObject saved) && saved.id != null) name += " " + saved.id.ToLowerInvariant();
            return name.Contains("steel") || name.Contains("aluminum") || name.Contains("metal");
        }

        public static Kind KindOf(GameObject part) =>
            IsNone(part) ? Kind.None : IsMetal(part) ? (IsRound(part) ? Kind.MetalRound : Kind.MetalSquare) : (IsRound(part) ? Kind.PlasticRound : Kind.PlasticSquare);

        /// <summary>A part that can take either insert (a wheel, gear, sprocket or pulley that turns with a shaft).</summary>
        public static bool Takes(GameObject part) => part != null && part.GetComponent<Screw>() == null && GearTrain.TurnsWithShaft(part);

        /// <summary>V2 (#49): whether its insert can be seen (a 1/8" gear only turns with its shaft or spins on it).</summary>
        public static bool Shows(GameObject part) => part != null && part.GetComponentInChildren<HoleInsert>(true) != null;

        /// <summary>V2 (#49): whether its insert is offered: not on a piece cut off without the middle hole.</summary>
        public static bool Offered(GameObject part) => Takes(part) && (Shows(part) || Dynamics.Token(part, "cut") == null);

        public static void SetRound(GameObject part, bool round) =>
            Set(part, IsMetal(part) ? (round ? Kind.MetalRound : Kind.MetalSquare) : (round ? Kind.PlasticRound : Kind.PlasticSquare));

        public static void Set(GameObject part, Kind kind) {
            Set(new[] { part }, kind);
        }

        /// <summary>V2 (#49): the same insert in several parts, one undo step.</summary>
        public static void Set(IEnumerable<GameObject> parts, Kind kind) {
            var changing = parts.Where(p => p != null && KindOf(p) != kind).ToList();
            if (changing.Count == 0) return;
            var round = kind == Kind.PlasticRound || kind == Kind.MetalRound;
            var metal = kind == Kind.MetalSquare || kind == Kind.MetalRound;
            StateSystem.AddElements(Tokens(changing));
            foreach (var part in changing) {
                Dynamics.SetToken(part, "insertnone", kind == Kind.None ? "1" : null);
                if (kind == Kind.None) continue;   // the rest stays: how it turns, and the color for when one goes back in
                Dynamics.SetToken(part, "insert", round ? "round" : null);
                // Stored only when it differs from the part's own (so a plastic gear stays "plastic by default").
                Dynamics.SetToken(part, "insertmat", metal == MetalPart(part) ? null : metal ? "metal" : "plastic");
            }
            StateSystem.AddState(new State(Tokens(changing)));
            foreach (var part in changing) Refresh(part);
            Audio.Sounds.Play(Audio.Sounds.Tick);
        }

        /// <summary>V2 (#51): parts' insert settings as they are now (for undo).</summary>
        public static List<IElement> Tokens(IEnumerable<GameObject> parts) =>
            parts.SelectMany(p => Keys.Select(k => (IElement)new Linkage.TokenElement(p, k))).ToList();

        // ------------------------------------------------------------------ V2 (#51): a plastic insert's color

        /// <summary>The colors offered; the first (green) is the insert's own material, stored as nothing.</summary>
        public static readonly (string name, string hex)[] Colors = {
            ("Green", null), ("Black", "1A1A1A"), ("White", "F2F2F2"), ("Gray", "8A8F95"), ("Red", "C8102E"), ("Blue", "1F4FBF"),
        };

        public static readonly Color Green = new(0.147f, 0.467f, 0.238f);   // "Green Plastic"

        public static bool IsPlastic(GameObject part) => KindOf(part) is Kind.PlasticSquare or Kind.PlasticRound;

        /// <summary>The insert's color as RRGGBB, or null for the green it comes in.</summary>
        public static string ColorOf(GameObject part) => Dynamics.Token(part, "insertcolor");

        /// <summary>Shows a color without an undo step (the color picker is being dragged).</summary>
        public static void ShowColor(IEnumerable<GameObject> parts, string hex) {
            foreach (var part in parts) {
                if (part == null) continue;
                Dynamics.SetToken(part, "insertcolor", hex);
                Refresh(part);
            }
        }

        public static void SetColor(IEnumerable<GameObject> parts, string hex) {
            var changing = parts.Where(p => p != null && ColorOf(p) != hex).ToList();
            if (changing.Count == 0) return;
            StateSystem.AddElements(Tokens(changing));
            ShowColor(changing, hex);
            StateSystem.AddState(new State(Tokens(changing)));
            Audio.Sounds.Play(Audio.Sounds.Tick);
        }

        private static readonly Dictionary<string, Material> colored = new();

        /// <summary>The insert's own material in the part's chosen color (one per color, shared).</summary>
        public static Material InColor(Material own, GameObject part) {
            var hex = ColorOf(part);
            if (own == null || hex == null || !ColorUtility.TryParseHtmlString("#" + hex, out var color)) return own;
            if (colored.TryGetValue(hex, out var made) && made != null) return made;
            made = new Material(own) { name = "Insert " + hex, color = color };
            if (made.HasProperty("_BaseColor")) made.SetColor("_BaseColor", color);
            // (the green one's shine stays: with it the scene's light shows a color just as its swatch, duller is far too bright)
            return colored[hex] = made;
        }

        public static void Refresh(GameObject part) {
            if (part == null) return;
            foreach (var insert in part.GetComponentsInChildren<HoleInsert>(true)) insert.Refresh();
        }
    }
}
