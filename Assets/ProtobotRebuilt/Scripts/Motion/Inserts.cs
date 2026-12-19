using System.Collections.Generic;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 168, a player's idler gear): which insert a wheel's, gear's or sprocket's middle hole has.
    // Square: it turns with the shaft. Round (token "insert:round"): it spins freely on the shaft, like an idler gear
    // between two others; GearTrain makes it a rotor of its own turning on that shaft.
    // V2 (build 192, the owner's ask): the insert is plastic or metal too (token "insertmat:plastic|metal"; none = by the
    // part: plastic gears, wheels and sprockets get VEX's plastic inserts, metal ones the metal inserts). Four kinds,
    // chosen in the part panel's Insert dropdown or the right-click menu; one undo step.
    public static class Inserts {
        public enum Kind { PlasticSquare, PlasticRound, MetalSquare, MetalRound }

        public static readonly string[] Names = { "Plastic square", "Plastic round", "Metal square", "Metal round" };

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
            IsMetal(part) ? (IsRound(part) ? Kind.MetalRound : Kind.MetalSquare) : (IsRound(part) ? Kind.PlasticRound : Kind.PlasticSquare);

        /// <summary>A part that can take either insert (a wheel, gear, sprocket or pulley that turns with a shaft).</summary>
        public static bool Takes(GameObject part) => part != null && part.GetComponent<Screw>() == null && GearTrain.TurnsWithShaft(part);

        public static void SetRound(GameObject part, bool round) =>
            Set(part, IsMetal(part) ? (round ? Kind.MetalRound : Kind.MetalSquare) : (round ? Kind.PlasticRound : Kind.PlasticSquare));

        public static void Set(GameObject part, Kind kind) {
            if (part == null || KindOf(part) == kind) return;
            var round = kind == Kind.PlasticRound || kind == Kind.MetalRound;
            var metal = kind == Kind.MetalSquare || kind == Kind.MetalRound;
            StateSystem.AddElements(new List<IElement> { new Linkage.TokenElement(part, "insert"), new Linkage.TokenElement(part, "insertmat") });
            Dynamics.SetToken(part, "insert", round ? "round" : null);
            // Stored only when it differs from the part's own (so a plastic gear stays "plastic by default").
            Dynamics.SetToken(part, "insertmat", metal == MetalPart(part) ? null : metal ? "metal" : "plastic");
            StateSystem.AddState(new State(new List<IElement> { new Linkage.TokenElement(part, "insert"), new Linkage.TokenElement(part, "insertmat") }));
            Refresh(part);
            Audio.Sounds.Play(Audio.Sounds.Tick);
        }

        public static void Refresh(GameObject part) {
            if (part == null) return;
            foreach (var insert in part.GetComponentsInChildren<HoleInsert>(true)) insert.Refresh();
        }
    }
}
