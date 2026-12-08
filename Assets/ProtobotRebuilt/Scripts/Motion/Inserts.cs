using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 168, a player's idler gear): which insert a wheel's, gear's or sprocket's middle hole has on a shaft.
    // Square (the default): it turns with the shaft. Round (VEX's round-bore inserts, token "insert:round"): it spins
    // freely on the shaft, like an idler gear between two others; GearTrain makes it a rotor of its own turning on that
    // shaft. Right-click the part (or its Actions in the part panel) to change it; one undo step.
    public static class Inserts {
        public static bool IsRound(GameObject part) => Dynamics.Token(part, "insert") == "round";

        /// <summary>A part that can take either insert (a wheel, gear, sprocket or pulley that turns with a shaft).</summary>
        public static bool Takes(GameObject part) => part != null && part.GetComponent<Screw>() == null && GearTrain.TurnsWithShaft(part);

        public static void SetRound(GameObject part, bool round) {
            if (part == null || IsRound(part) == round) return;
            var before = new Linkage.TokenElement(part, "insert");
            Dynamics.SetToken(part, "insert", round ? "round" : null);
            StateSystem.AddElement(before);
            StateSystem.AddState(new Linkage.TokenElement(part, "insert"));
            foreach (var insert in part.GetComponentsInChildren<HoleInsert>(true)) insert.Refresh();
            Interface.Interface.Say(round ? Interface.PartLabels.Short(part) + " has a round insert: it spins freely on its shaft"
                                          : Interface.PartLabels.Short(part) + " has a square insert: it turns with its shaft", true);
            Audio.Sounds.Play(Audio.Sounds.Tick);
        }
    }
}
