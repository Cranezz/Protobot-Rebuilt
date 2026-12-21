using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Devices;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 106, phase F of Docs/Team features plan.md, the rough version): what each motor-driven mechanism can do,
    // worked out from the gear train the app already finds (GearTrain), the parts' weights (PartName grams) and the motors
    // (stall torque, free speed). Nothing moves: it's all from the build as it stands.
    //   - Drivetrain (motors with a Left/Right side and wheels): top speed, pushing force (the motors' or the tires' grip,
    //     whichever is less), how fast it speeds up, time to top speed, and the tipping margins (Balance).
    //   - Arm (a turning shaft carrying weight): the most the weight pulls round any of its shafts as they turn (the
    //     worst angle), against what the motors give through the gearing; the margin, time for a quarter turn, and a
    //     suggested extra reduction when it's too much (teams keep a held load under about half the motors' stall).
    //   - Lift (a string or open chain the system winds or drives by a sprocket, slide stages): the most the motors can
    //     pull on it and how fast it moves, against the difference between what the stages weigh and what the rubber
    //     bands on them pull (they work against each other), shared by every string or chain that holds the stages. The
    //     rigging can change it (a cascade pulls about twice as hard): Simulate shows the real pull on each string.
    // Units shown: inches, lb, lbf, in·lb (VEX lists N·m for motors: shown too).
    public static class MechanismCheck {
        public const float G = 9.81f, InchM = 0.0254f, LbfN = 4.448f, NmToInLb = 8.851f;
        /// <summary>A held load past this share of the motors' stall is "working hard" (they heat up and slow).</summary>
        public const float Comfortable = 0.5f;
        /// <summary>Grip of the wheels on foam tiles (rough: traction tires ~1, omni ~0.8).</summary>
        public const float Grip = 0.9f;

        public enum Kind { Drivetrain, Arm, Lift, Free }
        public enum Verdict { Good, Tight, Fails, Unknown }

        public class Line {
            public string label, value, tip;
            public Line(string label, string value, string tip = null) { this.label = label; this.value = value; this.tip = tip; }
        }

        public class Result {
            public Kind kind;
            public string title;
            public Verdict verdict = Verdict.Unknown;
            public string summary;                       // one sentence: the answer
            public readonly List<Line> lines = new();
            public readonly List<MotorDrive> motors = new();
            public readonly List<GameObject> parts = new();   // what it moves (lit when the card is clicked)
            // numbers for tests
            public float loadShare = float.NaN;          // worst held load / what the motors give
            public float topSpeed = float.NaN;           // in/s (drive), rpm (arm output), in/s (lift string)
        }

        // ------------------------------------------------------------------ every mechanism in the build

        public static List<Result> All() {
            var results = new List<Result>();
            var motors = MotorDrive.Live();
            if (motors.Count == 0) return results;
            var rotors = GearTrain.Current();
            var drive = motors.Where(m => Controls.Side(m.gameObject) is "L" or "R").ToList();
            var done = new HashSet<MotorDrive>();
            if (drive.Count > 0) {
                var r = Drive(drive, rotors);
                if (r != null) {
                    results.Add(r);
                    foreach (var m in drive) done.Add(m);
                }
            }
            foreach (var motor in motors) {
                if (done.Contains(motor)) continue;
                var system = GearTrain.SystemOf(motor, rotors);
                var together = system != null ? system.Motors.Where(m => m != null).ToList() : new List<MotorDrive> { motor };
                foreach (var m in together) done.Add(m);
                results.Add(Mechanism(motor, system));
            }
            return results;
        }

        /// <summary>The check for the mechanism this motor drives (its drivetrain when it's a drive motor).</summary>
        public static Result For(MotorDrive motor) {
            var all = All();
            return all.FirstOrDefault(r => r.motors.Contains(motor));
        }

        // ------------------------------------------------------------------ drivetrain

        private static Result Drive(List<MotorDrive> motors, List<Rotor> rotors) {
            var result = new Result { kind = Kind.Drivetrain, title = "Drivetrain" };
            result.motors.AddRange(motors);
            var devices = V5Brain.Devices.OfType<MotorDevice>().Where(d => d.motor != null).ToList();
            var left = devices.Where(d => motors.Contains(d.motor) && Controls.Side(d.part) == "L").ToList();
            var right = devices.Where(d => motors.Contains(d.motor) && Controls.Side(d.part) == "R").ToList();
            if (left.Count == 0 || right.Count == 0) {
                result.summary = "Set which drive motors are on the left and right (Robot > Devices) to check the drivetrain.";
                return result;
            }
            var (diameter, track, ratio, measured) = RobotCode.DeviceConfig.Drive(left, right);
            if (!measured) {
                result.summary = "Couldn't find the wheels these motors turn: check their gears or chains reach the wheels.";
                return result;
            }
            var balance = Balance.Measure();
            var mass = balance != null ? balance.grams / 1000f : 0f;             // kg
            var rpm = (float)motors.Average(m => m.Rpm);
            var stall = motors.Sum(m => m.StallTorque);                          // N·m at the motors
            var radius = diameter / 2f * InchM;                                  // m
            var top = Mathf.PI * diameter * rpm / ratio / 60f;                   // in/s
            var push = stall * ratio / radius;                                   // N at the tires (all motors stalled)
            var grip = mass * G * Grip;                                          // N before the wheels slip
            var force = Mathf.Min(push, grip);
            var accel = mass > 0f ? force / (mass * G) : float.NaN;              // g, from a stop
            // time to 90% of top speed on the motors' straight torque-speed line: tau = m v / F_stall
            var timeTo90 = mass > 0f ? 2.3f * mass * (top * InchM) / push : float.NaN;
            result.topSpeed = top;
            result.lines.Add(new Line("Wheels", Inch(diameter) + " · " + motors.Count + " motors · " + Cartridges(motors), "Measured from the build: the wheels the drive motors turn, and their cartridges."));
            result.lines.Add(new Line("Gearing", F(ratio, 2) + " motor turns per wheel turn", "Motor turns per wheel turn (above 1 is geared down: slower and stronger)."));
            result.lines.Add(new Line("Top speed", F(top, 0) + " in/s (" + F(top / 12f, 1) + " ft/s)", "Wheel size × motor speed ÷ gearing, with no load. Real robots reach about 85-90% of it."));
            result.lines.Add(new Line("Pushing force", F(force / LbfN, 1) + " lbf" + (push > grip ? " (the tires slip first: the motors could push " + F(push / LbfN, 0) + ")" : ""),
                "The most it pushes from a stop: the motors at stall through the gearing, or the tires' grip on the tiles (about " + F(Grip, 1) + " × its weight), whichever is less."));
            if (mass > 0f) {
                result.lines.Add(new Line("Weight", F(mass * 2.2046f, 1) + " lb", "All the parts' weights."));
                result.lines.Add(new Line("Speeds up at", F(accel, 2) + " g · ~" + F(timeTo90, 1) + " s to 90% of top speed", "From a stop at full power: the pushing force over its mass. The motors' force falls as they speed up."));
            }
            var verdict = Verdict.Good;
            var summary = "Top speed " + F(top, 0) + " in/s, pushes " + F(force / LbfN, 0) + " lbf.";
            if (balance != null && !float.IsNaN(balance.speedUp) && !float.IsNaN(accel)) {
                result.lines.Add(new Line("Wheels lift at", F(balance.speedUp, 2) + " g speeding up · " + F(balance.brake, 2) + " g braking",
                    "How hard it can speed up or stop before wheels start to lift, from its center of gravity and the wheels it stands on (View > Advanced view shows them)."));
                if (accel > balance.brake) {
                    verdict = Verdict.Tight;
                    summary += " A hard stop (up to " + F(accel, 2) + " g) lifts its back wheels (from " + F(balance.brake, 2) + " g): move heavy parts lower or further back, or ease its stops.";
                }
                else if (accel > balance.speedUp) {
                    verdict = Verdict.Tight;
                    summary += " Starting at full power (up to " + F(accel, 2) + " g) lifts its front wheels (from " + F(balance.speedUp, 2) + " g): move heavy parts lower or further forward, or ease its starts.";
                }
            }
            // V2 (build 140): set-up mistakes that make one side weaker (DriveCheck)
            var problems = DriveCheck.Problems();
            foreach (var problem in problems) result.lines.Add(new Line("Problem", problem.text, "Found in how the drive motors are set up (Robot > Devices). The simulation adds up the motors' pushes, so this makes one side weaker or slower."));
            if (problems.Count > 0) {
                verdict = Verdict.Fails;
                summary = problems[0].text + ". " + summary;
            }
            if (top < 25f) summary += " Slow for a match drive (most teams' drives do 50-80 in/s).";
            else if (top > 110f) summary += " Very fast: hard to control and weak when pushed.";
            result.verdict = verdict;
            result.summary = summary;
            foreach (var system in motors.Select(m => GearTrain.SystemOf(m, rotors)).Where(s => s != null).Distinct())
                result.parts.AddRange(system.rotors.SelectMany(r => r.parts).Where(p => p != null));
            return result;
        }

        // ------------------------------------------------------------------ arms and lifts

        private static Result Mechanism(MotorDrive motor, DriveSystem system) {
            var name = Controls.GivenName(motor.gameObject);
            var result = new Result { kind = Kind.Free, title = string.IsNullOrEmpty(name) ? "Motor " + motor.Number : name };
            if (system == null) {
                result.motors.Add(motor);
                result.summary = "This motor doesn't turn a shaft yet: put a shaft (or a screw axle) in it.";
                return result;
            }
            var motors = system.Motors.Where(m => m != null).ToList();
            result.motors.AddRange(motors);
            if (string.IsNullOrEmpty(name)) result.title = motors.Count == 1 ? "Motor " + motor.Number : "Motors " + string.Join(", ", motors.Select(m => m.Number).OrderBy(n => n));
            if (system.jammed) {
                result.verdict = Verdict.Fails;
                result.summary = "It can't turn: " + system.jamReason + ".";
                return result;
            }
            // What the motors give at the system's first rotor (N·m), and its free speed (rpm).
            var give = motors.Sum(m => m.StallTorque * Mathf.Abs(system.MotorRatio(m)));
            var firstRpm = motors.Select(m => Mathf.Abs(system.MotorRatio(m)) > 1e-5f ? m.Rpm / Mathf.Abs(system.MotorRatio(m)) : 0f).DefaultIfEmpty(0f).Min();

            // The weight on each turning shaft (what's on it and carried by it).
            var loads = system.rotors.Select(r => (rotor: r, load: RotorLoad(r))).ToList();
            var worst = WorstLoad(system, loads);                                // N·m at the first rotor
            var winches = Winches(system);
            var output = loads.OrderByDescending(l => l.load.grams * l.load.lever).First().rotor;
            var outRatio = Mathf.Abs(system.ratio[output]);
            var outRpm = firstRpm * outRatio;
            var outGive = outRatio > 1e-5f ? give / outRatio : 0f;
            var outLoad = outRatio > 1e-5f ? worst / outRatio : 0f;
            var mainLoad = loads.First(l => l.rotor == output).load;
            result.parts.AddRange(system.rotors.SelectMany(r => r.parts).Where(p => p != null));

            result.lines.Add(new Line("Motors", motors.Count + " × " + Cartridges(motors) + " · " + F(motors.Sum(m => m.StallTorque), 2) + " N·m stall",
                "The motors driving this mechanism and their stall torque (11W: 2.1 N·m red, 1.05 green, 0.35 blue; 5.5W: 0.5)."));
            var motorTurns = Mathf.Abs(system.MotorRatio(motors[0])) / Mathf.Max(outRatio, 1e-5f);
            result.lines.Add(new Line("Gearing", F(motorTurns, 2) + " motor turns per turn of the output shaft", "From the motor to the shaft carrying the most weight (or the last one, when nothing's heavy)."));
            result.lines.Add(new Line("Output", F(outRpm, 0) + " rpm free · " + F(outGive * NmToInLb, 1) + " in·lb (" + F(outGive, 2) + " N·m) at stall",
                "What the motors give at that shaft: their speed and torque through the gearing."));

            var hasArm = worst > 0.01f;
            if (hasArm) {
                result.kind = Kind.Arm;
                var share = give > 0f ? worst / give : float.PositiveInfinity;
                result.loadShare = share;
                result.topSpeed = outRpm;
                result.lines.Add(new Line("What it carries", F(mainLoad.grams / 453.6f, 2) + " lb, its middle " + Inch(mainLoad.lever) + " from the shaft",
                    "The parts that turn with that shaft (and what hangs from them), and how far their center of gravity is from the shaft's line."));
                result.lines.Add(new Line("Worst-angle load", F(outLoad * NmToInLb, 1) + " in·lb · " + Pct(share) + " of stall",
                    "The most the weight pulls round the shaft, at the angle where it pulls hardest (sideways from the shaft)."));
                // A quarter turn of the output at the worst load: speed falls in a straight line from free to stall.
                var t90 = outRpm > 0f && share < 1f ? 0.25f * 60f / (outRpm * (1f - share)) : float.PositiveInfinity;
                if (!float.IsInfinity(t90)) result.lines.Add(new Line("A quarter turn", "~" + F(t90, 2) + " s at the worst load", "Time to turn 90° while lifting the worst load the whole way (it's quicker where it pulls less)."));
                if (share >= 1f) {
                    result.verdict = Verdict.Fails;
                    result.summary = "Can't hold it: at its worst angle the weight needs " + Pct(share) + " of what the motors give. " + Suggest(share, motors);
                }
                else if (share > Comfortable) {
                    result.verdict = Verdict.Tight;
                    result.summary = "Holds it, but with only " + Pct(1f - share) + " to spare: the motors will heat up and slow down holding it. " + Suggest(share, motors);
                }
                else {
                    result.verdict = Verdict.Good;
                    result.summary = "Holds it with " + Pct(1f - share) + " to spare at its worst angle.";
                }
            }
            if (winches.Count > 0) {
                if (!hasArm) result.kind = Kind.Lift;
                var stages = Stages();
                var stageLb = stages.Sum(Grams) / 453.6f;
                var bandPull = Bands(stages);
                var holders = Mathf.Max(1, HeldBy(stages));
                foreach (var (label, perRadian) in winches) {
                    if (perRadian < 1e-5f) continue;
                    var pull = give / (perRadian * InchM) / LbfN;                       // lbf on the string at stall
                    var speed = firstRpm / 60f * 2f * Mathf.PI * perRadian;            // in/s with no load
                    result.lines.Add(new Line(label, "pulls up to " + F(pull, 1) + " lbf · " + F(speed, 1) + " in/s free",
                        "The most the motors pull on it (at stall) and how fast it winds with no load."));
                    if (float.IsNaN(result.topSpeed)) result.topSpeed = speed;
                }
                // The stages' weight and the bands' pull work against each other: what's left over is what the strings
                // and chains holding the stages pull (shared among them; a cascade's rigging can double it).
                var net = Mathf.Abs(stageLb - bandPull);
                var need = stages.Count > 0 ? net / holders : 0f;
                if (stages.Count > 0) {
                    result.lines.Add(new Line("Slide stages", F(stageLb, 2) + " lb on the slides" + (bandPull > 0.05f ? " · rubber bands pull " + F(bandPull, 1) + " lbf" : ""),
                        "What rides on the slide trucks, and the pull of the rubber bands on them (both sides of the robot)."));
                    result.lines.Add(new Line("Each string's share", "about " + F(need, 1) + " lbf (" + (bandPull > stageLb ? "bands minus weight" : "weight" + (bandPull > 0.05f ? " minus bands" : "")) + ", over " + holders + (holders == 1 ? " string or chain)" : " strings or chains)"),
                        "The stages' weight and the bands' pull work against each other; what's left is shared by the strings and chains that hold the stages. A cascade's rigging can pull about twice that: Simulate shows each string's real pull."));
                }
                if (!hasArm) {
                    var best = winches.Max(w => w.perRadian > 1e-5f ? give / (w.perRadian * InchM) / LbfN : 0f);
                    result.loadShare = best > 0f && need > 0f ? need / best : float.NaN;
                    result.verdict = need <= 0.05f ? Verdict.Unknown : need > best ? Verdict.Fails : need > best * Comfortable ? Verdict.Tight : Verdict.Good;
                    var what = winches.Count == 1 ? (winches[0].label.StartsWith("Chain") ? "its chain" : "its string") : "each string";
                    result.summary = need <= 0.05f
                        ? "Pulls up to " + F(best, 1) + " lbf on " + what + " at " + F(result.topSpeed, 1) + " in/s."
                        : "Pulls up to " + F(best, 1) + " lbf on " + what + " against about " + F(need, 1) + " lbf (" + Pct(need / best) + ")"
                          + (result.verdict == Verdict.Fails ? ": not enough. " + Suggest(need / best, motors)
                             : result.verdict == Verdict.Tight ? ": it works, but hard. " + Suggest(need / best, motors)
                             : need * 2f <= best * Comfortable ? ": plenty, even if the rigging doubles it." : ": enough.");
                }
            }
            if (!hasArm && winches.Count == 0) {
                result.kind = Kind.Free;
                result.verdict = Verdict.Good;
                result.topSpeed = outRpm;
                result.summary = "Nothing heavy to lift here (an intake, a roller or a flat turntable): it spins at " + F(outRpm, 0) + " rpm.";
            }
            // V2 (build 195): an axle or motor nothing holds, unlike cartridges... (HeldCheck)
            var problems = HeldCheck.Problems().Where(p => p.motors.Any(motors.Contains)).ToList();
            foreach (var problem in problems) result.lines.Add(new Line("Problem", problem.text, "Found in how it's built or set up: it works like this in the simulation too."));
            if (problems.Count > 0) {
                result.verdict = Verdict.Fails;
                result.summary = problems[0].text + "." + (result.kind == Kind.Free ? "" : " " + result.summary);
            }
            return result;
        }

        private struct Load {
            public float grams;          // what turns with the rotor
            public Vector3 offset;       // from the rotor's line to their center of gravity, square to the axis
            public float lever => offset.magnitude;
        }

        private static Load RotorLoad(Rotor rotor) {
            var grams = 0f;
            var moment = Vector3.zero;
            foreach (var part in rotor.parts) {
                if (part == null || part.GetComponent<MotorDrive>() != null) continue;
                var g = Grams(part);
                var box = Bounds(part);
                if (g <= 0f || box == null) continue;
                grams += g;
                moment += g * box.Value.center;
            }
            if (grams <= 0f) return new Load();
            var center = moment / grams;
            var axis = rotor.axis.normalized;
            var d = center - rotor.start;
            return new Load { grams = grams, offset = d - axis * Vector3.Dot(d, axis) };
        }

        // The most the weight pulls round the first rotor as the system turns through a full turn of its slowest shaft.
        private static float WorstLoad(DriveSystem system, List<(Rotor rotor, Load load)> loads) {
            var active = loads.Where(l => l.load.grams > 0f && l.load.lever > 0.05f).ToList();
            if (active.Count == 0) return 0f;
            var slowest = system.rotors.Select(r => Mathf.Abs(system.ratio[r])).Where(k => k > 1e-5f).DefaultIfEmpty(1f).Min();
            var span = 360f / slowest;                                           // degrees of the first rotor
            var steps = 180;
            var worst = 0f;
            for (var i = 0; i < steps; i++) {
                var phi = span * i / steps;
                var total = 0f;
                foreach (var (rotor, load) in active) {
                    var k = system.ratio[rotor];
                    var axis = rotor.axis.normalized;
                    var r = Quaternion.AngleAxis(phi * k, axis) * load.offset * InchM;
                    var weight = new Vector3(0f, -load.grams / 1000f * G, 0f);
                    total += Vector3.Dot(axis, Vector3.Cross(r, weight)) * k;    // torque about its axis, reflected to the first rotor
                }
                worst = Mathf.Max(worst, Mathf.Abs(total));
            }
            return worst;
        }

        // Strings and open chains the system pulls: a label and inches per radian of the first rotor.
        private static List<(string label, float perRadian)> Winches(DriveSystem system) {
            var list = new List<(string, float)>();
            foreach (var line in StringLine.All) {
                if (line == null || line.nodes.Count < 2 || line.gameObject.IsDeleted()) continue;
                foreach (var end in new[] { 0, line.nodes.Count - 1 }) {
                    var node = line.nodes[end];
                    if (!node.spool || !node.Round || node.post.part == null) continue;
                    var rotor = system.rotors.FirstOrDefault(r => r.parts.Contains(node.post.part));
                    if (rotor == null) continue;
                    var perDegree = Mathf.Abs(MotorRunner.WindPerDegree(line, rotor, end, system.ratio[rotor], out _));
                    list.Add(((line.kind?.shortName ?? "String") + " on " + Interface.PartLabels.Short(node.post.part), perDegree * Mathf.Rad2Deg));
                    goto next;
                }
                // an open chain driven by a sprocket along it (the motor's teeth pull it both ways)
                if (line.kind != null && line.kind.IsChain)
                    for (var i = 1; i < line.nodes.Count - 1; i++) {
                        var node = line.nodes[i];
                        if (node.post.part == null || !node.Round || ChainFamily.ForSprocket(node.post.part) == null) continue;
                        var rotor = system.rotors.FirstOrDefault(r => r.parts.Contains(node.post.part));
                        if (rotor == null) continue;
                        list.Add(("Chain on " + Interface.PartLabels.Short(node.post.part), Mathf.Abs(node.post.radius * system.ratio[rotor])));
                        break;
                    }
                next: ;
            }
            // (a chain loop round sprockets only passes the turn on: GearTrain counts it in the gearing)
            return list;
        }

        // What rides on slide trucks (every linked truck's moving side).
        private static List<GameObject> Stages() {
            var moving = new HashSet<GameObject>();
            foreach (var truck in Object.FindObjectsByType<SlideTruck>(FindObjectsSortMode.None)) {
                if (truck == null || truck.Member == null || truck.gameObject.IsDeleted()) continue;
                var parts = TruckSlider.Moving(truck, truck.Member, out _);
                if (parts != null) foreach (var p in parts) if (p != null) moving.Add(p);
            }
            return moving.ToList();
        }

        // The strings and open chains with a post on the stages that a motor winds (an end on a drum) or drives (a chain
        // round a motor-driven sprocket): the ones sharing the stages' load. (A cascade's second string or chain, tied
        // to the frame, only passes it on.)
        private static int HeldBy(List<GameObject> stages) {
            if (stages.Count == 0) return 0;
            var set = new HashSet<GameObject>(stages);
            var rotors = GearTrain.Current();
            var driven = new HashSet<GameObject>(MotorDrive.Live().Select(m => GearTrain.SystemOf(m, rotors)).Where(sys => sys != null)
                .SelectMany(sys => sys.rotors).SelectMany(r => r.parts).Where(p => p != null));
            return StringLine.All.Count(line => line != null && !line.gameObject.IsDeleted() && line.nodes.Count >= 2
                && line.nodes.Any(n => n.post.part != null && set.Contains(n.post.part))
                && line.nodes.Any(n => n.post.part != null && driven.Contains(n.post.part) && (n.spool || (line.kind != null && line.kind.IsChain))));
        }

        // The rubber bands with a post on what moves on the slides: their pull along the band (lbf).
        private static float Bands(List<GameObject> stages) {
            if (stages.Count == 0) return 0f;
            var set = new HashSet<GameObject>(stages);
            var pull = 0f;
            foreach (var band in ElasticBand.All) {
                if (band == null || band.gameObject.IsDeleted() || band.Shape == null || !band.Shape.Valid) continue;
                if (!band.posts.Any(p => p.part != null && set.Contains(p.part))) continue;
                var span = band.SpanPull(band.Shape.length);
                pull += band.posts.Count == 2 ? 2f * span : span;
            }
            return pull;
        }

        // ------------------------------------------------------------------ pieces

        private static string Suggest(float share, List<MotorDrive> motors) {
            var factor = share / Comfortable;                                    // more torque needed to be comfortable
            var words = "Gear it down about " + F(factor, 1) + "× more";
            if (factor <= 1.7f) words += " (a 36-tooth driving a 60-tooth gives 1.67×)";
            else if (factor <= 3f) words += " (a 12-tooth driving a 36-tooth gives 3×)";
            else if (factor <= 5f) words += " (a 12-tooth driving a 60-tooth gives 5×)";
            else words += " (two stages, like 12:36 then 12:60 = 15×)";
            var green = motors.Any(m => m.HasCartridge && m.Rpm >= 200);
            if (green) words += ", or use the red 100 rpm cartridge (" + (motors.Any(m => m.Rpm == 600) ? "6× from blue" : "2× from green") + ")";
            if (motors.Count == 1) words += ", or add a second motor";
            return words + ".";
        }

        private static float Grams(GameObject part) {
            var grams = part.TryGetComponent(out Parts_List.PartName name) ? name.weightInGrams : 0f;
            if (grams > 0f) return grams;
            var box = Bounds(part);
            if (box == null) return 0f;
            var s = box.Value.size;
            return Mathf.Clamp(s.x * s.y * s.z * 16.387f * 0.4f, 1f, 2000f);
        }

        private static Bounds? Bounds(GameObject part) {
            Bounds? box = null;
            foreach (var r in part.GetComponentsInChildren<MeshRenderer>()) {
                if (box == null) box = r.bounds;
                else {
                    var b = box.Value;
                    b.Encapsulate(r.bounds);
                    box = b;
                }
            }
            return box;
        }

        private static string Cartridges(List<MotorDrive> motors) =>
            string.Join(", ", motors.GroupBy(m => m.HasCartridge ? m.Rpm + " rpm" : "5.5W").Select(g => (g.Count() > 1 ? g.Count() + " × " : "") + g.Key));

        private static string F(float v, int digits) => float.IsNaN(v) || float.IsInfinity(v) ? "–" : v.ToString("N" + digits, CultureInfo.InvariantCulture);
        private static string Pct(float v) => float.IsNaN(v) || float.IsInfinity(v) ? "–" : Mathf.RoundToInt(v * 100f) + "%";
        private static string Inch(float v) => Interface.Inch.Format(Mathf.Round(v * 8f) / 8f);
    }
}
