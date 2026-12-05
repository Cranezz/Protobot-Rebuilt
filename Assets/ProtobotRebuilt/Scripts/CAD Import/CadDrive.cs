using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using Protobot.Motion;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import, build 138): an imported robot ready to drive. A CAD file says nothing about controls,
    /// so after an import: motors whose gear train turns wheels at the bottom of the robot are the drive (Left/Right by
    /// which side their wheels are on, reversed where needed so every side drives the robot forward), every other motor
    /// gets its own pair of keys (motors in one train turn it the same way; arms and lifts hold). Only when none of the
    /// robot's motors was set up already. A window then says what was set and offers to try it.</summary>
    public static class CadDrive {
        public class Plan {
            public Vector3 front;
            public string frontEnd;   // what's at the front ("the end its arm reaches toward"), or null
            public readonly List<(MotorDrive motor, string side, bool rev)> drive = new();
            public readonly List<(MotorDrive motor, Key forward, Key reverse, bool rev, bool hold, string what)> mechanisms = new();
            public readonly List<string> notes = new();
        }

        // Key pairs for mechanisms, in the order teams reach for them (the drive keys and E/Q stay free).
        private static readonly (Key f, Key r)[] Pairs = {
            (Key.U, Key.J), (Key.I, Key.K), (Key.O, Key.L), (Key.Y, Key.H), (Key.T, Key.G), (Key.R, Key.F), (Key.P, Key.Semicolon),
        };

        /// <summary>After an import: waits for the parts to settle (their holes and shafts found), sets the motors up
        /// and shows what was done along with `notes` (the import's own "check these").</summary>
        public static void After(List<GameObject> parts, List<string> notes) {
            var host = Interface.Interface.Instance;
            if (host == null) return;
            host.StartCoroutine(Run(parts, notes));
        }

        private static IEnumerator Run(List<GameObject> parts, List<string> notes) {
            var until = Time.realtimeSinceStartup + 1.2f;
            while (Time.realtimeSinceStartup < until) yield return null;
            Plan plan = null;
            try {
                plan = Make(parts.Where(p => p != null).ToList());
                if (plan != null) Apply(plan);
            }
            catch (System.Exception e) {
                CadLog.Error("drive setup", e);
                plan = null;
            }
            Show(plan, notes ?? new List<string>(), parts);
        }

        /// <summary>The drive and keys for these parts' motors (null: no motors, or they're set up already).</summary>
        public static Plan Make(List<GameObject> parts) {
            var motors = parts.Select(p => p.GetComponent<MotorDrive>()).Where(m => m != null).ToList();
            CadLog.Line("drive setup: " + motors.Count + " motors");
            BuildHeld();
            if (motors.Count == 0) return null;
            if (motors.Any(m => Controls.Side(m.gameObject) != "" || Dynamics.Token(m.gameObject, "fkey") != null || Dynamics.Token(m.gameObject, "rkey") != null)) {
                CadLog.Line("drive setup: motors already set up, left alone");
                return null;
            }
            var rotors = GearTrain.Rotors();
            var plan = new Plan();
            var floor = float.MaxValue;
            foreach (var p in parts)
                foreach (var r in p.GetComponentsInChildren<Renderer>())
                    if (r.enabled && r is MeshRenderer) floor = Mathf.Min(floor, r.bounds.min.y);

            // Each motor's train and the wheels it turns that touch the floor.
            var systems = new Dictionary<MotorDrive, DriveSystem>();
            var ground = new Dictionary<MotorDrive, List<(Rotor rotor, GameObject wheel, Vector3 center)>>();
            foreach (var m in motors) {
                var system = GearTrain.SystemOf(m, rotors);
                systems[m] = system;
                var wheels = new List<(Rotor, GameObject, Vector3)>();
                if (system != null && !system.jammed) {
                    foreach (var rotor in system.rotors) {
                        if (Mathf.Abs(rotor.axis.normalized.y) > 0.35f) continue;   // a wheel lying flat doesn't drive
                        foreach (var part in rotor.parts) {
                            if (!IsDriveWheel(part)) continue;
                            var box = Box(part);
                            if (box.min.y - floor > 0.6f) continue;   // up in the robot (a roller)
                            wheels.Add((rotor, part, box.center));
                        }
                    }
                }
                ground[m] = wheels;
                CadLog.Line("motor " + Label(m) + ": " + (system == null ? "on no shaft" : system.jammed ? "train jammed (" + system.jamReason + ")" : system.rotors.Count + " shafts, " + wheels.Count + " floor wheels"));
            }

            // The drive: motors with floor wheels. Front square to the wheels' axles (snapped to the build's axes).
            var driveMotors = motors.Where(m => ground[m].Count > 0).ToList();
            var allWheels = driveMotors.SelectMany(m => ground[m]).GroupBy(w => w.wheel).Select(g => g.First()).ToList();
            if (driveMotors.Count >= 2 && allWheels.Count >= 2) {
                var axle = Vector3.zero;
                var refAxis = Flat(allWheels[0].rotor.axis);
                foreach (var w in allWheels) {
                    var a = Flat(w.rotor.axis);
                    axle += Vector3.Dot(a, refAxis) < 0f ? -a : a;
                }
                axle = axle.normalized;
                var front = Vector3.Cross(axle, Vector3.up).normalized;
                front = Snap(front);
                if (Vector3.Dot(front, Vector3.forward) < -0.5f || Vector3.Dot(front, Vector3.right) < -0.5f) front = -front;
                var middle = allWheels.Aggregate(Vector3.zero, (s, w) => s + w.center) / allWheels.Count;
                // The front is the end the other mechanisms (an arm and its claw, an intake) reach toward; with none,
                // the file's +Z / +X.
                var reach = 0f;
                foreach (var m in motors.Where(m => ground[m].Count == 0 && systems[m] != null && !systems[m].jammed).Distinct())
                    foreach (var rotor in systems[m].rotors)
                        foreach (var part in Moving(rotor, systems[m])) {
                            if (part == null || part.GetComponent<MotorDrive>() != null || part.GetComponent<ConnectingPart>() != null) continue;
                            var box = Box(part);
                            reach += Vector3.Dot(box.center - middle, front) * Mathf.Max(0.001f, box.size.x * box.size.y * box.size.z);
                        }
                if (reach < 0f) front = -front;
                if (reach != 0f) {
                    var kinds = motors.Where(m => ground[m].Count == 0 && systems[m] != null && !systems[m].jammed)
                                      .Select(m => systems[m].rotors.Any(r => r.parts.Any(IsAnyWheel)) ? "intake" : Swing(systems[m]).rotor != null ? "arm" : "claw")
                                      .Distinct().OrderBy(k => k == "arm" ? 0 : k == "intake" ? 1 : 2).ToList();
                    plan.frontEnd = "the end its " + string.Join(" and ", kinds) + (kinds.Count == 1 ? " reaches" : " reach") + " toward";
                    CadLog.Line("front: " + plan.frontEnd + " (" + FrontName(front) + ")");
                }
                plan.front = front;
                var right = Vector3.Cross(Vector3.up, front);
                foreach (var m in driveMotors) {
                    var wheels = ground[m];
                    var across = wheels.Select(w => Vector3.Dot(w.center - middle, right)).ToList();
                    if (across.Any(a => a > 0.5f) && across.Any(a => a < -0.5f)) {
                        plan.notes.Add(Label(m) + " turns wheels on both sides: left without a side");
                        continue;
                    }
                    var side = across.Average() >= 0f ? "R" : "L";
                    var rev = !DrivesForward(systems[m], m, wheels[0].rotor, front);
                    plan.drive.Add((m, side, rev));
                }
                if (!plan.drive.Any(d => d.side == "L") || !plan.drive.Any(d => d.side == "R")) {
                    plan.notes.Add("Couldn't find drive motors on both sides: set them in Robot > Devices");
                    plan.drive.Clear();
                }
            }
            else if (driveMotors.Count > 0) plan.notes.Add("Only one side's wheels are driven: set the drive in Robot > Devices");

            // Mechanisms: every other motor, a key pair per train.
            var driven = new HashSet<MotorDrive>(plan.drive.Select(d => d.motor));
            var pair = 0;
            var others = motors.Where(m => !driven.Contains(m)).ToList();
            var done = new HashSet<MotorDrive>();
            // Arms and lifts first (they take U/J), then intakes, then the rest (a claw).
            int Rank(MotorDrive m) {
                var sys = systems[m];
                if (sys == null) return 3;
                if (sys.rotors.Any(r => r.parts.Any(IsAnyWheel))) return 1;
                return Swing(sys).rotor != null ? 0 : 2;
            }
            // V2 (build 139): what each motor's train moves, held parts included (both sides of a lift held to one carriage)
            var movedBy = others.ToDictionary(o => o, o => systems[o] == null ? new HashSet<GameObject>()
                                                           : new HashSet<GameObject>(systems[o].rotors.SelectMany(r => Moving(r, systems[o])).Where(p => p.GetComponent<ConnectingPart>() == null)));
            foreach (var m in others.OrderBy(Rank).ThenBy(m => m.transform.position.y)) {
                if (done.Contains(m)) continue;
                var system = systems[m];
                // Motors in one train, and motors whose trains move the same parts (the two sides of one lift), share keys.
                var together = others.Where(o => !done.Contains(o) && (o == m || (system != null && system.RotorOf(o) != null)
                                                                       || (movedBy[m].Count > 0 && movedBy[m].Overlaps(movedBy[o])))).ToList();
                if (!together.Contains(m)) together.Add(m);
                if (together.Any(o => system == null || system.RotorOf(o) == null))
                    CadLog.Line("motors " + string.Join(", ", together.Select(Label)) + " move the same parts: one key pair");
                var keys = pair < Pairs.Length ? Pairs[pair] : (Key.None, Key.None);
                pair++;
                var first = system?.MotorRatio(m) ?? 1f;
                var hasWheels = system != null && system.rotors.Any(r => r.parts.Any(IsAnyWheel));
                var hold = system != null && !hasWheels;   // an arm or lift: hold it where it stops
                var what = system == null ? "motor" : hasWheels ? "intake / roller" : Swing(system).rotor != null ? "arm / lift" : "claw / other";
                // An arm: its first key lifts it (the loaded shaft's weight goes up).
                var flip = hold && Lowers(system, m);
                foreach (var o in together) {
                    done.Add(o);
                    var rev = system != null && system.RotorOf(o) != null
                        ? (Mathf.Sign(system.MotorRatio(o)) != Mathf.Sign(first)) ^ flip
                        : hold && systems[o] != null && Lowers(systems[o], o);   // another train moving the same parts: its own way up
                    plan.mechanisms.Add((o, keys.Item1, keys.Item2, rev, hold, what));
                }
            }
            foreach (var d in plan.drive) CadLog.Line("drive motor " + Label(d.motor) + ": side " + d.side + (d.rev ? ", reversed" : ""));
            foreach (var x in plan.mechanisms) CadLog.Line("mechanism motor " + Label(x.motor) + ": " + x.forward + "/" + x.reverse + (x.rev ? ", reversed" : "") + (x.hold ? ", hold" : "") + " (" + x.what + ")");
            foreach (var n in plan.notes) CadLog.Line("drive note: " + n);
            return plan;
        }

        /// <summary>Whether the motor's forward turns this floor wheel so the robot rolls toward `front`.</summary>
        public static bool DrivesForward(DriveSystem system, MotorDrive motor, Rotor wheel, Vector3 front) {
            var motorRatio = system.MotorRatio(motor);
            if (Mathf.Abs(motorRatio) < 1e-6f || !system.ratio.TryGetValue(wheel, out var wheelRatio)) return true;
            // A motor turning forward (about its own forward axis) turns the wheel by wheelRatio / motorRatio about the
            // wheel's axis; a wheel spinning at w rolls its middle along w x up.
            var spin = wheel.axis.normalized * (wheelRatio / motorRatio);
            return Vector3.Dot(Vector3.Cross(spin, Vector3.up), front) * Sense > 0f;
        }

        /// <summary>Whether the motor's forward turns its train's arm down: the shaft carrying the most, farthest out from
        /// its axle, and which way its middle moves.</summary>
        private static bool Lowers(DriveSystem system, MotorDrive motor) {
            var motorRatio = system.MotorRatio(motor);
            if (Mathf.Abs(motorRatio) < 1e-6f) return false;
            var (best, bestArm) = Swing(system);
            if (best == null || !system.ratio.TryGetValue(best, out var ratio)) return false;
            var spin = best.axis.normalized * (ratio / motorRatio) * Sense;
            var down = Vector3.Cross(spin, bestArm).y < 0f;
            // V2 (build 140): a lift whose motor rides on a moving stage (an imported DR4B with its motor on the middle
            // stage): the shaft's bar carries the base standing on the floor, so the bar swinging up about its bearings
            // brings the stage down (U lowered that lift). What stands on the floor stays put: the stage moves instead.
            var carries = CarriesGround(best, system);
            CadLog.Line("first key of " + motor.name + " at " + motor.transform.position.ToString("F2") + ": shaft at " + best.start.ToString("F2") + " axis " + best.axis.normalized.ToString("F2") + ", ratio " + ratio.ToString("F3") + " / motor " + motorRatio.ToString("F3") + ", arm " + bestArm.ToString("F2") + ", down " + down + ", carries the floor " + carries + ", motor fwd " + motor.transform.forward.ToString("F2") + " up " + motor.transform.up.ToString("F2"));
            return carries ? !down : down;
        }

        // V2 (build 140): whether what the shaft moves (not what it turns in) is all the robot stands on: it reaches the
        // lowest parts and nothing else does (an arm whose claw rests on the floor beside the wheels doesn't count).
        private static bool CarriesGround(Rotor rotor, DriveSystem system) {
            var all = new List<GameObject>();
            var lowest = float.MaxValue;
            foreach (var o in Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None))
                if (o != null && o.gameObject.activeInHierarchy && !o.gameObject.IsDeleted() && o.GetComponent<ConnectingPart>() == null) {
                    all.Add(o.gameObject);
                    lowest = Mathf.Min(lowest, Box(o.gameObject).min.y);
                }
            if (lowest == float.MaxValue) return false;
            bool OnFloor(GameObject p) => p != null && Box(p).min.y < lowest + 0.25f;
            var moving = new HashSet<GameObject>(Moving(rotor, system));
            return moving.Any(OnFloor) && !all.Any(p => !moving.Contains(p) && OnFloor(p));
        }

        /// <summary>The shaft in the train that swings the most up and down (what it carries, farthest out from a level
        /// axle) and its arm (from the axle to that middle); none when nothing swings (a claw on an upright shaft).</summary>
        private static (Rotor rotor, Vector3 arm) Swing(DriveSystem system) {
            Rotor best = null;
            var most = 0f;
            var bestArm = Vector3.zero;
            foreach (var rotor in system.rotors) {
                if (Mathf.Abs(rotor.axis.normalized.y) > 0.7f) continue;   // turning about an upright axle lifts nothing
                var sum = Vector3.zero;
                var weight = 0f;
                foreach (var part in Moving(rotor, system)) {
                    if (part == null || part.GetComponent<MotorDrive>() != null) continue;
                    var box = Box(part);
                    var w = Mathf.Max(0.001f, box.size.x * box.size.y * box.size.z);
                    sum += box.center * w;
                    weight += w;
                }
                if (weight <= 0f) continue;
                var middle = sum / weight;
                var axis = rotor.axis.normalized;
                var arm = middle - (rotor.start + Vector3.Dot(middle - rotor.start, axis) * axis);
                var moment = arm.magnitude * weight;
                if (arm.magnitude > 0.75f && moment > most) {
                    most = moment;
                    best = rotor;
                    bestArm = arm;
                }
            }
            return (best, bestArm);
        }

        // V2 (build 139): parts held together as modelled (CadHold: a CAD import with no screws joins an arm to its gear
        // that way), for what a train really moves; GearTrain follows screws only.
        private static Dictionary<GameObject, List<GameObject>> heldGraph = new();

        private static void BuildHeld() {
            heldGraph = new Dictionary<GameObject, List<GameObject>>();
            void Add(GameObject a, GameObject b) {
                if (!heldGraph.TryGetValue(a, out var list)) heldGraph[a] = list = new List<GameObject>();
                list.Add(b);
            }
            foreach (var (a, b) in CadHold.HeldPairs()) {
                Add(a, b);
                Add(b, a);
            }
            // V2 (build 139): pivots without screws (a four-bar's corners as modelled) join moving parts too, but never the frame
            pinGraph = new Dictionary<GameObject, List<GameObject>>();
            void Pin(GameObject a, GameObject b) {
                if (!pinGraph.TryGetValue(a, out var la)) pinGraph[a] = la = new List<GameObject>();
                if (!pinGraph.TryGetValue(b, out var lb)) pinGraph[b] = lb = new List<GameObject>();
                la.Add(b);
                lb.Add(a);
            }
            foreach (var (a, b, _, _) in CadHold.Pins()) Pin(a, b);
            foreach (var (a, b, pivot) in GuessedLinks) {
                if (a == null || b == null) continue;
                if (pivot) Pin(a, b);
                else {
                    Add(a, b);
                    Add(b, a);
                }
            }
        }

        private static Dictionary<GameObject, List<GameObject>> pinGraph = new();

        /// <summary>V2 (build 139): what the guessed screws join (pivot = a joint screw), set by the import: its screws
        /// connect their holes only some frames later, after the motor setup has looked.</summary>
        public static readonly List<(GameObject a, GameObject b, bool pivot)> GuessedLinks = new();

        /// <summary>What turns with a shaft: its parts and what's held to them as modelled, never the parts its train's
        /// shafts turn in (the frame) or a motor.</summary>
        private static List<GameObject> Moving(Rotor rotor, DriveSystem system) {
            var stop = new HashSet<GameObject>(system.rotors.SelectMany(r => r.bearings.Select(b => b.part)).Where(p => p != null));
            var seen = new HashSet<GameObject>(rotor.parts.Where(p => p != null));
            // V2 (build 139): the frame is the bearing parts and what's held to them (never entered, so two arms on one
            // tower stay apart); moving parts are reached through holds and pins (a four-bar joins both sides of a lift)
            var turning = new HashSet<GameObject>(system.rotors.SelectMany(r => r.parts).Where(p => p != null));
            var frameQueue = new Queue<GameObject>(stop);
            while (frameQueue.Count > 0) {
                var at = frameQueue.Dequeue();
                if (!heldGraph.TryGetValue(at, out var next)) continue;
                foreach (var n in next)
                    if (n != null && !turning.Contains(n) && stop.Add(n)) frameQueue.Enqueue(n);
            }
            var queue = new Queue<GameObject>(seen);
            while (queue.Count > 0) {
                var at = queue.Dequeue();
                for (var g = 0; g < 2; g++) {
                    if (!(g == 0 ? heldGraph : pinGraph).TryGetValue(at, out var next)) continue;
                    foreach (var n in next) {
                        if (n == null || stop.Contains(n) || n.GetComponent<MotorDrive>() != null || !seen.Add(n)) continue;
                        queue.Enqueue(n);
                    }
                }
            }
            return seen.ToList();
        }

        // Which way a motor's positive command turns it about its forward axis (+1 right-handed); checked on the
        // 6-motor drive sample (`cs/_caddrive.cs`).
        public static float Sense = 1f;

        public static void Apply(Plan plan) {
            foreach (var d in plan.drive) {
                Controls.SetSide(d.motor.gameObject, d.side);
                Controls.SetReversed(d.motor.gameObject, d.rev);
            }
            foreach (var x in plan.mechanisms) {
                if (x.forward != Key.None) {
                    Controls.SetForwardKey(x.motor.gameObject, x.forward);
                    Controls.SetReverseKey(x.motor.gameObject, x.reverse);
                }
                Controls.SetReversed(x.motor.gameObject, x.rev);
                if (x.hold) Controls.SetHold(x.motor.gameObject, true);
            }
        }

        /// <summary>Swaps the robot's front and back: the sides change over and every drive motor turns the other way.</summary>
        public static void SwapFront(Plan plan) {
            for (var i = 0; i < plan.drive.Count; i++) {
                var d = plan.drive[i];
                plan.drive[i] = (d.motor, d.side == "L" ? "R" : "L", !d.rev);
            }
            plan.front = -plan.front;
            Apply(plan);
            CadLog.Line("drive: front swapped");
        }

        private static void Show(Plan plan, List<string> notes, List<GameObject> parts) {
            var lines = new List<string>(notes);
            if (plan != null) lines.AddRange(plan.notes);
            var drives = plan != null && plan.drive.Count > 0;
            var keyed = plan != null && plan.mechanisms.Count > 0;
            if (!drives && !keyed && lines.Count == 0) return;
            var dialog = Dialog.Open(drives ? "Ready to drive" : keyed ? "Motors set up" : "Check these after importing", new Vector2(600f, drives ? 460f : 400f));
            var column = Ui.Rect("Column", dialog.Body);
            column.Fill();
            Ui.Column(column, 8f, new RectOffset(4, 4, 4, 4));
            TextMeshProUGUI sideText = null;
            if (drives) {
                var left = plan.drive.Count(d => d.side == "L");
                var right = plan.drive.Count(d => d.side == "R");
                sideText = Para(column, "", Theme.Text);
                void Refresh() => sideText.text = "Drive: " + left + " motors on the left, " + right + " on the right; its front (the way it drives forward) is "
                                                  + (plan.frontEnd ?? "toward " + FrontName(plan.front)) + ".\n" + Controls.DriveHelp(Controls.Drive) + ".";
                Refresh();
            }
            if (keyed) {
                var text = new System.Text.StringBuilder("Other motors:");
                foreach (var g in plan.mechanisms.GroupBy(x => (x.forward, x.reverse, x.what)))
                    text.Append("\n• " + g.Count() + " " + (g.Count() == 1 ? "motor" : "motors") + " (" + g.Key.what + "): "
                                + (g.Key.forward == Key.None ? "no keys left, set them in Robot > Devices" : Controls.KeyName(g.Key.forward) + " / " + Controls.KeyName(g.Key.reverse)));
                Para(column, text.ToString(), Theme.Text);
            }
            Para(column, "Change any of it in Robot > Devices (keys, sides, reversed).", Theme.TextDim);
            if (lines.Count > 0) Para(column, "Check these:\n" + string.Join("\n", lines.Distinct().Select(l => "• " + l)), Theme.Warning);
            if (drives) {
                var swap = Ui.Button(dialog.Footer, "Swap", "Swap front and back", () => {
                    SwapFront(plan);
                    if (sideText != null)
                        sideText.text = "Drive: front and back swapped: it now drives forward " + (plan.frontEnd != null ? "away from " + plan.frontEnd : "toward " + FrontName(plan.front)) + ".\n" + Controls.DriveHelp(Controls.Drive) + ".";
                });
                Ui.Tip(swap, "Use this if the robot drives backward when you push forward");
                Ui.Button(dialog.Footer, "Drive", "Drive it now", () => {
                    dialog.Close();
                    CadLog.Line("drive: Drive it now");
                    Workspace.Switch(Workspace.Kind.Simulate);
                });
            }
            Ui.Button(dialog.Footer, "OK", "OK", dialog.Close, true);
        }

        private static TextMeshProUGUI Para(RectTransform parent, string text, Color color) {
            var t = Ui.Text(parent, "Text", text, Theme.FontBody, color);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.alignment = TextAlignmentOptions.TopLeft;
            return t;
        }

        private static string FrontName(Vector3 f) =>
            f.z > 0.5f ? "+Z" : f.z < -0.5f ? "-Z" : f.x > 0.5f ? "+X" : f.x < -0.5f ? "-X" : "the side shown";

        private static string Label(MotorDrive m) => Interface.PartLabels.Short(m.gameObject) + " at " + CadLog.F(m.transform.position);

        private static Vector3 Flat(Vector3 v) {
            v.y = 0f;
            return v.sqrMagnitude < 1e-8f ? Vector3.right : v.normalized;
        }

        private static Vector3 Snap(Vector3 v) {
            v.y = 0f;
            v.Normalize();
            if (Mathf.Abs(v.x) > 0.985f) return new Vector3(Mathf.Sign(v.x), 0f, 0f);
            if (Mathf.Abs(v.z) > 0.985f) return new Vector3(0f, 0f, Mathf.Sign(v.z));
            return v;
        }

        private static Bounds Box(GameObject part) {
            var renderers = part.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0) return new Bounds(part.transform.position, Vector3.zero);
            var box = renderers[0].bounds;
            foreach (var r in renderers) box.Encapsulate(r.bounds);
            return box;
        }

        private static string IdOf(GameObject part) => (part.GetComponent<SavedObject>()?.id ?? "").ToUpperInvariant();

        // Wheels that drive a robot (flex wheels are intakes).
        private static bool IsDriveWheel(GameObject part) {
            var id = IdOf(part);
            if (id.StartsWith("FWHL-") || id.Contains("FLEX")) return false;
            return IsAnyWheel(part);
        }

        private static bool IsAnyWheel(GameObject part) {
            var id = IdOf(part);
            return id.StartsWith("OMNI-") || id.StartsWith("TWHL-") || id.StartsWith("FWHL-") || id.StartsWith("MECN")
                   || (id.StartsWith("VX") && (id.Contains("WHEEL") || id.Contains("OMNI") || id.Contains("TIRE") || id.Contains("MECANUM")));
        }
    }
}
