using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Protobot.Builds {
    // V2 (build 94): robot inspection, as at an event: the robot rules of the V5RC game (Override 2026-27, manual v2.1,
    // Section 4) checked against the build. Each row is a pass, a problem (with the parts it's about, lit up when the
    // row is clicked) or something to check by hand (what the build can't show). The rows for a game are in one method
    // (Override) so a new season or a manual update changes only that. Worked out again when the build changes
    // (Dynamics.Version) and asked for (the Inspect tab, the top bar's chip).
    public static class Inspection {
        public enum State { Pass, Problem, Hand }

        public class Row {
            public string rule, name, text;
            public State state;
            public List<GameObject> parts = new();
        }

        public static string Game => "V5RC Override 2026-27";

        private static List<Row> rows = new();
        private static readonly List<Row> none = new();
        private static long checkedVersion = long.MinValue;
        private static int checkedFrame = -1;

        /// <summary>The rows, worked out again when the build has changed.</summary>
        public static List<Row> Rows {
            get {
                if (!RuleSet.Checks) return none;   // V2 (build 168): free build, nothing checked
                var version = Motion.Dynamics.Version;
                // (Not while simulating or in a game: the build is put away then.)
                var away = Motion.Sandbox.Running || global::Protobot.Game.SkillsGame.Active;
                if (!away && version != checkedVersion && checkedFrame != Time.frameCount) {
                    checkedVersion = version;
                    checkedFrame = Time.frameCount;
                    try {
                        rows = Override(RobotParts());
                    }
                    catch (System.Exception e) {
                        Debug.LogWarning("[Inspection] " + e);
                    }
                }
                return rows;
            }
        }

        public static int Problems => Rows.Count(r => r.state == State.Problem);

        /// <summary>The robot's parts: every part in the build that isn't deleted or a game element.</summary>
        private static List<GameObject> RobotParts() =>
            Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)
                .Where(s => s.gameObject.activeInHierarchy && !s.gameObject.IsDeleted() && !Game_IsElement(s.id))
                .Select(s => s.gameObject).ToList();

        private static bool Game_IsElement(string id) => global::Protobot.Game.SkillsGame.IsGameElement(id);

        private static string Id(GameObject part) => part.GetComponent<SavedObject>().id;

        private static Row Add(List<Row> list, string rule, string name, State state, string text, IEnumerable<GameObject> parts = null) {
            var row = new Row { rule = rule, name = name, state = state, text = text };
            if (parts != null) row.parts.AddRange(parts);
            list.Add(row);
            return row;
        }

        private static string Inches(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);

        // ------------------------------------------------------------------ V5RC Override 2026-27

        private static List<Row> Override(List<GameObject> parts) {
            var list = new List<Row>();
            if (parts.Count == 0) {
                Add(list, "", "Nothing built yet", State.Hand, "Build a robot and it's checked here as you go.");
                return list;
            }

            // R3: starts inside 18" x 18" x 18".
            var box = Interface.RobotPicture.BoundsOf(parts);
            if (box != null) {
                var s = box.Value.size;
                var over = parts.Where(p => {
                    var b = Interface.RobotPicture.BoundsOf(new[] { p });
                    if (b == null) return false;
                    var min = box.Value.min;
                    return b.Value.max.x - min.x > 18.005f || b.Value.max.y - min.y > 18.005f || b.Value.max.z - min.z > 18.005f;
                });
                var fits = s.x <= 18.005f && s.y <= 18.005f && s.z <= 18.005f;
                Add(list, "R3", "Size", fits ? State.Pass : State.Problem,
                    Inches(s.x) + " × " + Inches(s.z) + " × " + Inches(s.y) + " in" + (fits ? ", inside 18 in" : ": over 18 in (the robot must start inside 18 × 18 × 18 in)"),
                    fits ? null : over);
            }

            // R6 / R12 / R13: one Brain, one Battery, a Radio (VEXnet).
            var brains = parts.Where(p => global::Protobot.Game.SkillsGame.IsBrain(p.GetComponent<SavedObject>())).ToList();
            var batteries = parts.Where(p => Id(p).StartsWith("BTRY") || Id(p).StartsWith("BATT")).ToList();   // V2 (build 116): the battery is BTRY (no battery was ever found)
            var radios = parts.Where(p => Id(p).StartsWith("RDIO")).ToList();
            var electronics = new List<string>();
            if (brains.Count != 1) electronics.Add(brains.Count == 0 ? "no V5 Brain" : brains.Count + " V5 Brains (one is allowed)");
            if (batteries.Count != 1) electronics.Add(batteries.Count == 0 ? "no V5 Battery" : batteries.Count + " batteries (one is allowed)");
            if (radios.Count == 0) electronics.Add("no V5 Radio (VEXnet)");
            Add(list, "R6 R12 R13", "Brain, battery and radio", electronics.Count == 0 ? State.Pass : State.Problem,
                electronics.Count == 0 ? "1 V5 Brain, 1 V5 Battery, a V5 Radio" : Capital(string.Join(", ", electronics)),
                brains.Count > 1 ? brains : batteries.Count > 1 ? batteries : null);

            // R10 / R11: 88 W of motors, 55 W of them on the drive.
            var motors = parts.Where(p => Id(p).StartsWith("MOTR")).ToList();
            float Watts(GameObject m) => Id(m).Contains("5.5") ? 5.5f : 11f;
            var watts = motors.Sum(Watts);
            Add(list, "R10", "Motors", watts <= 88.01f ? State.Pass : State.Problem,
                Count(motors.Count(m => Watts(m) > 6f), "11 W motor") + (motors.Any(m => Watts(m) < 6f) ? " and " + Count(motors.Count(m => Watts(m) < 6f), "5.5 W motor") : "")
                + " = " + Watt(watts) + " of 88 W", watts <= 88.01f ? null : motors);
            var drive = motors.Where(m => Motion.Controls.Side(m) != "").ToList();
            var driveWatts = drive.Sum(Watts);
            if (motors.Count > 0 && drive.Count == 0)
                Add(list, "R11", "Drive motors", State.Hand, "No motors are set as Left or Right drive (Devices): the mobile base may use 55 W at most.");
            else if (motors.Count > 0)
                Add(list, "R11", "Drive motors", driveWatts <= 55.01f ? State.Pass : State.Problem,
                    Count(drive.Count, "drive motor") + " = " + Watt(driveWatts) + (driveWatts <= 55.01f ? " of 55 W" : ": the mobile base may use 55 W at most"),
                    driveWatts <= 55.01f ? null : drive);

            // R4: exactly two license plates, on two opposite sides (not the top or bottom).
            var plates = parts.Where(p => Id(p).Contains("License Plate")).ToList();
            var opposite = false;
            if (plates.Count == 2 && box != null) {
                var sides = new List<(int axis, int sign)>();
                foreach (var plate in plates) {
                    var b = Interface.RobotPicture.BoundsOf(new[] { plate });
                    if (b == null) continue;
                    var e = b.Value.extents;
                    var axis = e.x <= e.y && e.x <= e.z ? 0 : e.y <= e.z ? 1 : 2;
                    sides.Add((axis, (int)Mathf.Sign(b.Value.center[axis] - box.Value.center[axis])));
                }
                opposite = sides.Any(a => a.axis != 1 && sides.Any(b => b.axis == a.axis && b.sign == -a.sign));
            }
            Add(list, "R4", "License plates", opposite ? State.Pass : State.Problem,
                opposite ? "2 license plates, on opposite sides"
                : plates.Count == 0 ? "None yet: two plates in your Alliance's color with the team number, on opposite sides of the robot"
                : plates.Count > 2 ? plates.Count + " plates: exactly two are allowed"
                : plates.Count == 1 ? "Only one: two are needed, on opposite sides"
                : "They must be on two opposite sides of the robot (not the top)", opposite ? null : plates);

            // R24: plastic (SheetUsage: 12 pieces, each within 4" x 8").
            var layout = Polycarb.SheetUsage.Plan();
            var problem = Polycarb.SheetUsage.Problem(layout);
            Add(list, "R24", "Plastic", layout.Legal ? State.Pass : State.Problem,
                layout.Legal ? (layout.pieces.Count == 0 ? "No plastic pieces" : layout.pieces.Count + " of " + Polycarb.SheetUsage.MaxPieces + " pieces, each within 4 × 8 in") : problem,
                layout.Legal ? null : layout.pieces.Where(p => p.tooBig || p.sheet < 0 || layout.OverCount).Select(p => p.obj));

            // R25 / R26: two air tanks at 100 psi; a pressure gauge.
            var tanks = parts.Where(Motion.AirSupply.IsTank).ToList();
            var cylinders = parts.Where(p => Id(p).StartsWith("PNMT")).ToList();
            if (tanks.Count > 0 || cylinders.Count > 0) {
                var high = tanks.Where(t => float.TryParse(Motion.Dynamics.Token(t, "psi") ?? "100", NumberStyles.Float, CultureInfo.InvariantCulture, out var psi) && psi > 100.01f).ToList();
                var ok = tanks.Count <= 2 && high.Count == 0;
                Add(list, "R25", "Pneumatics", ok ? State.Pass : State.Problem,
                    (tanks.Count > 2 ? tanks.Count + " air tanks (two are allowed)" : high.Count > 0 ? "A tank is filled over 100 psi" : Count(tanks.Count, "air tank") + " at 100 psi or less")
                    + ", " + Count(cylinders.Count, "cylinder"), ok ? null : tanks.Count > 2 ? tanks : high);
                Add(list, "R26", "Pressure gauge", State.Hand, "Robots with pneumatics need the VEX Pressure Gauge (276-8748), readable without moving parts (the parts list has none: check yours).");
            }

            // R22: screws 2.5", standoffs 6", spacers 2.5" at most.
            var longOnes = parts.Where(p => {
                var id = Id(p);
                var length = Length(id);
                return length != null && (id.StartsWith("SNDF") ? length > 6.01f : (id.StartsWith("SCRW") || id.StartsWith("SPCR")) && length > 2.51f);
            }).ToList();
            Add(list, "R22", "Screws, standoffs, spacers", longOnes.Count == 0 ? State.Pass : State.Problem,
                longOnes.Count == 0 ? "Screws and spacers 2.5 in or shorter, standoffs 6 in or shorter" : Count(longOnes.Count, "part") + " longer than allowed (cut it or use a shorter one)",
                longOnes);

            // R18 / R16: VEX parts only (an imported model isn't one; 3D-printed parts aren't allowed).
            var imported = parts.Where(p => Id(p).StartsWith("CUST-")).ToList();
            Add(list, "R18", "VEX parts only", imported.Count == 0 ? State.Pass : State.Problem,
                imported.Count == 0 ? "Every part is a VEX part (or plastic cut from sheet)" : Count(imported.Count, "imported part") + ": only VEX parts are allowed (3D-printed parts aren't)",
                imported);

            // R19: rubber bands and string.
            var bands = parts.Where(p => p.GetComponent<Motion.ElasticBand>() != null).ToList();
            var strings = parts.Where(p => Id(p).StartsWith("STRG")).ToList();
            if (bands.Count > 0 || strings.Count > 0)
                Add(list, "R19", "Rubber bands and string", State.Pass,
                    Count(bands.Count, "rubber band loop") + ", " + Count(strings.Count, "string") + " (the sizes in the app are allowed)");

            // Parts a CAD import held together where it couldn't put a screw (the file had no holes lined up there).
            var held = CadImport.CadHold.HeldPairs().Where(h => h.a != null && h.b != null).ToList();
            var pins = CadImport.CadHold.Pins().Where(h => h.a != null && h.b != null).ToList();
            if (held.Count > 0 || pins.Count > 0) {
                var joined = held.SelectMany(h => new[] { h.a, h.b }).Concat(pins.SelectMany(h => new[] { h.a, h.b })).Distinct();
                Add(list, "", "Held from CAD", State.Hand,
                    (held.Count > 0 ? Count(held.Count, "pair") + " of parts held together" : "") + (held.Count > 0 && pins.Count > 0 ? " and " : "")
                    + (pins.Count > 0 ? Count(pins.Count, "pivot") + " with no screw" : "")
                    + " as the CAD file has them (no holes lined up for a screw there). Click to see them; fasten them for real when you can.",
                    joined);
            }

            // What the build can't show.
            Add(list, "R7", "Power button", State.Hand, "The Brain's power button and screen can be reached without lifting or moving the robot.");
            Add(list, "R8", "VEXos", State.Hand, "The Brain, controller and radio run the current VEXos.");
            Add(list, "R23", "Decorations", State.Hand, "Decorations don't work as a part of the robot and don't look like field elements.");
            Add(list, "R27", "Modified parts", State.Hand, "Parts are only cut, bent or drilled as allowed (no welding, no changes to motors or electronics).");
            return list;
        }

        private static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private static string Count(int n, string what) => n + " " + what + (n == 1 ? "" : "s");

        private static string Watt(float w) => w.ToString("0.#", CultureInfo.InvariantCulture) + " W";

        // A length in inches from a part id's last field ("SCRW-1/2in", "SNDF-2.00in", "SPCR-Nylon-1/8in"), or null.
        private static float? Length(string id) {
            var field = id.Split('-').Last().Trim();
            if (!field.EndsWith("in")) return null;
            field = field.Substring(0, field.Length - 2).Trim();
            if (field.Contains('/')) {
                var parts = field.Split('/');
                if (parts.Length == 2 && float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var a)
                    && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var b) && b > 0f) return a / b;
                return null;
            }
            return float.TryParse(field, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
        }
    }
}
