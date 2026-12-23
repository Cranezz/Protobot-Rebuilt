using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Motion {
    /// <summary>V2 (build 195, issue #35: a player's lift whose "gears just fly off of the axle and the whole lift just
    /// explodes" in Simulate): what a motor turns must be held by the robot. In the build a gear turns on its line whether
    /// anything holds that line or not, so a lift can look right and work there, and fall apart in the simulation as the
    /// real one would. Finds motors held only by the shaft in them, gears whose axle nothing holds, motors of different
    /// cartridges on one lift, and wheels whose motors have no side. Shown when Simulate starts and in the mechanism check.</summary>
    public static class HeldCheck {
        private const float OnLine = 0.1f;

        public static List<DriveCheck.Problem> Problems() {
            var found = new List<DriveCheck.Problem>();
            var motors = MotorDrive.Live().Where(m => m != null && m.isActiveAndEnabled).ToList();
            if (motors.Count == 0) return found;
            var rotors = GearTrain.Current();
            var mechanism = Linkage.Analyze(PartsManager.FindLoadedObjects().Where(p => p != null && p.activeInHierarchy && !p.IsDeleted()));
            if (mechanism.bodies.Count == 0) return found;
            var frame = mechanism.bodies.OrderByDescending(b => b.objects.Count).First();
            var pinsOf = mechanism.bodies.ToDictionary(b => b, _ => new List<Linkage.Pin>());
            foreach (var pin in mechanism.pins) {
                pinsOf[pin.a].Add(pin);
                pinsOf[pin.b].Add(pin);
            }
            static bool Along(Linkage.Pin pin, Rotor r) =>
                Mathf.Abs(Vector3.Dot(pin.axis.normalized, r.axis.normalized)) > 0.99f && Vector3.ProjectOnPlane(pin.point - r.start, r.axis).magnitude < OnLine;

            var seen = new HashSet<Rotor>();
            List<(BandPost a, Rotor ra, BandPost b, Rotor rb)> tied = null;
            foreach (var motor in motors) {
                var system = GearTrain.SystemOf(motor, rotors);
                if (system == null) continue;
                var own = system.rotors.FirstOrDefault(r => r.motors.Contains(motor));
                if (own != null && mechanism.bodyOf.TryGetValue(motor.gameObject, out var body) && body != frame && !body.grounded
                    && body.objects.All(o => o == motor.gameObject || Interface.AssemblyOrder.IsFastener(o)) && pinsOf[body].All(p => Along(p, own))) {
                    var p = new DriveCheck.Problem { text = motor.Label + " isn't fastened to the robot (only its shaft holds it), so it spins itself instead of turning anything: put its screws through what it's mounted on" };
                    p.motors.Add(motor);
                    p.parts.Add(motor.gameObject);
                    found.Add(p);
                }
                if (!system.rotors.All(seen.Add)) continue;   // (each system once)

                // Gears on a line nothing holds: from the gear along the pins on its own line, no part is reached that
                // something else holds.
                var loose = new List<Rotor>();
                foreach (var rotor in system.rotors) {
                    if (rotor.fixedToFrame || rotor.motors.Count > 0 || rotor.gears.Count == 0 || rotor.shaft == null || !mechanism.bodyOf.TryGetValue(rotor.shaft, out var start) || start == frame || start.grounded) continue;
                    var turning = new HashSet<Linkage.Body>(system.rotors.Where(r => r.shaft != null && mechanism.bodyOf.ContainsKey(r.shaft)).Select(r => mechanism.bodyOf[r.shaft]));
                    var reached = new HashSet<Linkage.Body> { start };
                    var next = new Queue<Linkage.Body>(reached);
                    var held = false;
                    while (next.Count > 0 && !held)
                        foreach (var pin in pinsOf[next.Dequeue()].Where(p => Along(p, rotor))) {
                            var other = pin.a != null && reached.Contains(pin.a) ? pin.b : pin.a;
                            if (other == null || !reached.Add(other)) continue;
                            if (other == frame || other.grounded || (!turning.Contains(other) && (other.objects.Count > 12 || pinsOf[other].Any(p => !Along(p, rotor))))) {
                                held = true;
                                break;
                            }
                            next.Enqueue(other);
                        }
                    if (!held) loose.Add(rotor);
                }
                // V2 (build 201, issue #38): a tight zip tie holding the axle in mesh with a gear whose axle is held (the
                // lift's standoff tied to the pinion's shaft) holds it too: Simulate makes the tie its bearing.
                if (loose.Count > 0) {
                    tied ??= ZipTie.MeshPairs(rotors);
                    static bool TieOn(BandPost post, Rotor r) =>
                        Mathf.Abs(Vector3.Dot(post.Axis, r.axis.normalized)) > 0.99f && Vector3.ProjectOnPlane(post.Center - r.start, r.axis).magnitude < OnLine;
                    loose.RemoveAll(r => tied.Any(t => (TieOn(t.a, r) && !loose.Contains(t.rb)) || (TieOn(t.b, r) && !loose.Contains(t.ra))));
                }
                if (loose.Count > 0) {
                    var gears = loose.SelectMany(r => r.gears).Where(g => g.part != null).ToList();
                    var sizes = gears.Select(g => g.teeth + "T").Distinct().ToList();
                    var many = gears.Count > 1;
                    var p = new DriveCheck.Problem {
                        text = "Nothing holds the axle of the " + string.Join("/", sizes) + (many ? " gears " : " gear ") + motor.Label + " turns, so " + (many ? "they fall" : "it falls")
                               + " off: run that axle through a hole or bearing on the robot",
                    };
                    p.motors.AddRange(system.Motors.Where(m => m != null));
                    p.parts.AddRange(gears.Select(g => g.part));
                    found.Add(p);
                }

                var members = system.Motors.Where(m => m != null && motors.Contains(m)).ToList();
                var sided = members.Any(m => Controls.Side(m.gameObject) is "L" or "R");
                var rpms = members.Select(m => m.Rpm).Distinct().ToList();
                if (!sided && rpms.Count > 1 && !system.jammed) {
                    // (each motor's free speed at the first shaft: 200 rpm geared 1:3 beside 600 rpm is a match)
                    var speeds = members.Where(m => Mathf.Abs(system.MotorRatio(m)) > 1e-5f).Select(m => m.Rpm / Mathf.Abs(system.MotorRatio(m))).ToList();
                    if (speeds.Count > 1 && speeds.Max() > speeds.Min() * 1.1f) {
                        var p = new DriveCheck.Problem { text = "The motors " + string.Join(" and ", members.Select(m => m.Label + " (" + m.Rpm + " rpm)")) + " turn the same thing at different speeds: give them the same cartridge" };
                        p.motors.AddRange(members);
                        found.Add(p);
                    }
                }
            }

            // Wheels on the floor whose motors have no side: W/A/S/D doesn't drive them, their own keys do.
            if (!motors.Any(m => Controls.Side(m.gameObject) is "L" or "R")) {
                var wheels = motors.Where(m => {
                    var system = GearTrain.SystemOf(m, rotors);
                    return system != null && system.rotors.SelectMany(r => r.parts).Count(p => p != null && Sandbox.IsDriveWheel(p)) > 0;
                }).ToList();
                if (wheels.Count >= 2 && wheels.Any(m => motors.Except(wheels).Any(o => Controls.ForwardKey(o.gameObject) == Controls.ForwardKey(m.gameObject)))) {
                    var p = new DriveCheck.Problem { text = "The drive motors have no side, so W/A/S/D doesn't drive and " + Controls.ForwardKey(wheels[0].gameObject) + " runs them with the other motors: set them to Left and Right in Devices" };
                    p.motors.AddRange(wheels);
                    found.Add(p);
                }
            }
            return found;
        }
    }
}
