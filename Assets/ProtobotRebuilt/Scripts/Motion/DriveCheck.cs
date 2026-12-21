using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Motion {
    /// <summary>V2 (build 140, a player's six-motor drive whose sides were uneven though each motor turned the wheels):
    /// mistakes in how a drive's motors are set up that make one side weaker or slower. In the simulation the motors of a
    /// gear train add up their pushes, so a motor reversed against the others on its side, or one with no side (its
    /// gearbox brakes the wheels while the others drive), or one running at another speed or cartridge, holds the side
    /// back; each motor still turns the wheels when run on its own. Shown when Simulate starts and in the mechanism check.</summary>
    public static class DriveCheck {
        public class Problem {
            public string text;                         // one sentence: what's wrong and how to fix it
            public readonly List<MotorDrive> motors = new();
            public readonly List<GameObject> parts = new();   // V2 (build 195): the parts it's about (HeldCheck)
        }

        public static List<Problem> Problems() {
            var found = new List<Problem>();
            var motors = MotorDrive.Live().Where(m => m != null && m.isActiveAndEnabled).ToList();
            if (!motors.Any(m => Controls.Side(m.gameObject) is "L" or "R")) return found;
            var rotors = GearTrain.Current();
            var seen = new HashSet<MotorDrive>();
            var sideCounts = new Dictionary<string, List<MotorDrive>> { ["L"] = new(), ["R"] = new() };
            foreach (var motor in motors) {
                if (seen.Contains(motor)) continue;
                var system = GearTrain.SystemOf(motor, rotors);
                var members = system != null ? system.Motors.Where(m => m != null && motors.Contains(m)).ToList() : new List<MotorDrive> { motor };
                foreach (var m in members) seen.Add(m);
                var sided = members.Where(m => Controls.Side(m.gameObject) is "L" or "R").ToList();
                if (sided.Count == 0) continue;
                foreach (var m in sided) sideCounts[Controls.Side(m.gameObject)].Add(m);
                var sides = sided.Select(m => Controls.Side(m.gameObject)).Distinct().ToList();
                if (sides.Count > 1) {
                    var p = new Problem { text = Names(sided) + " are geared to the same wheels but set to both Left and Right, so they fight when it turns: give them all one side in Devices" };
                    p.motors.AddRange(sided);
                    found.Add(p);
                    continue;
                }
                var side = sides[0] == "L" ? "left" : "right";
                var Side = sides[0] == "L" ? "Left" : "Right";
                // a motor in the train with no side: not driven with the others, its gearbox brakes them
                foreach (var m in members.Except(sided)) {
                    if (RobotCode.RobotProgram.Owns(m)) continue;
                    var p = new Problem { text = m.Label + " is geared to the " + side + " wheels but isn't set to " + Side + ", so it brakes them while the others drive: set it to " + Side + " in Devices" };
                    p.motors.Add(m);
                    found.Add(p);
                }
                if (system == null || sided.Count < 2) continue;
                // which way each pushes the train when driven forward (its own forward through the gearing, then Reversed)
                int Way(MotorDrive m) => (system.MotorRatio(m) >= 0f ? 1 : -1) * (Controls.Reversed(m.gameObject) ? -1 : 1);
                var ways = sided.Where(m => Mathf.Abs(system.MotorRatio(m)) > 1e-5f).ToList();
                var plus = ways.Count(m => Way(m) > 0);
                var minus = ways.Count - plus;
                if (plus > 0 && minus > 0) {
                    var odd = ways.Where(m => Way(m) == (plus >= minus ? -1 : 1)).ToList();
                    var p = new Problem { text = Names(odd) + (odd.Count == 1 ? " pushes" : " push") + " the " + side + " wheels the other way from the other " + side + " motors, so they fight: switch " + (odd.Count == 1 ? "its" : "their") + " Reversed in Devices" };
                    p.motors.AddRange(odd);
                    found.Add(p);
                }
                var speeds = sided.Select(m => Mathf.Round(Controls.Speed(m.gameObject) * 100f)).Distinct().ToList();
                if (speeds.Count > 1) {
                    var p = new Problem { text = "The " + side + " motors run at different speeds (" + string.Join(", ", sided.Select(m => m.Label + " " + Mathf.Round(Controls.Speed(m.gameObject) * 100f) + "%")) + "): the slower ones hold the others back. Set them the same in Devices" };
                    p.motors.AddRange(sided);
                    found.Add(p);
                }
                var rpms = sided.Select(m => m.Rpm).Distinct().ToList();
                if (rpms.Count > 1) {
                    var p = new Problem { text = "The " + side + " motors have different cartridges (" + string.Join(", ", sided.Select(m => m.Label + " " + m.Rpm + " rpm")) + "): the slower ones hold the others back. Give them the same cartridge in Devices" };
                    p.motors.AddRange(sided);
                    found.Add(p);
                }
            }
            // the two sides against each other
            var l = sideCounts["L"];
            var r = sideCounts["R"];
            if (l.Count > 0 && r.Count > 0) {
                if (l.Count != r.Count) {
                    var p = new Problem { text = "The left side has " + l.Count + (l.Count == 1 ? " motor" : " motors") + " and the right " + r.Count + ", so the robot pulls toward the weaker side: set the same number to each side in Devices" };
                    p.motors.AddRange(l.Count < r.Count ? l : r);
                    found.Add(p);
                }
                else if (l.Select(m => m.Rpm).Distinct().Count() == 1 && r.Select(m => m.Rpm).Distinct().Count() == 1 && l[0].Rpm != r[0].Rpm) {
                    var p = new Problem { text = "The left motors are " + l[0].Rpm + " rpm and the right " + r[0].Rpm + " rpm, so the sides drive at different speeds: give them the same cartridge in Devices" };
                    p.motors.AddRange(l.Concat(r));
                    found.Add(p);
                }
            }
            return found;
        }

        private static string Names(List<MotorDrive> motors) {
            var names = motors.Select(m => m.Label).ToList();
            return names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[names.Count - 1];
        }
    }
}
