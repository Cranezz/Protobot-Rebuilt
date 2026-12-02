using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 128): mecanum wheels. Like an omni wheel, a mecanum wheel is free along its rollers and grips across
    // them, but its rollers sit at 45° to the axle: the grip is along the roller's axis where it touches the floor, so a
    // wheel turning forward pushes forward and to one side. Four of them in an X (left wheels mirror the right ones) make
    // the side forces cancel when every wheel turns forward and add up when the front and back wheels turn opposite
    // ways: the robot strafes. In the simulator they go through Omnis() with the grip and free directions turned 45°
    // (`Wheel.mecanum`: which way the rollers lean, from the model). The left stick's left/right (split arcade, tank: both
    // sticks' left/right; arcade: the right stick) strafes a robot that has them: each drive motor gets + or - of it by
    // the way its wheel's rollers push (`strafe`), as teams program them (FL = y + x + r, BL = y - x + r...).
    public partial class Sandbox {
        // How mecanum rollers resist rolling (of the load): larger rollers than an omni's (a smaller share than its 0.25).
        internal static float MecanumRollerResistance = 0.15f;

        private static readonly Dictionary<Mesh, float> rollerLean = new();

        public static bool IsMecanum(GameObject part) {
            if (part == null || !part.TryGetComponent(out SavedObject saved) || string.IsNullOrEmpty(saved.id)) return false;
            var id = saved.id.ToUpperInvariant();
            return id.StartsWith("MECN") || id.Contains("MECANUM");
        }

        /// <summary>Which way a mecanum wheel's rollers lean (+1 / -1), in its model's space about `axle`: going round the
        /// wheel (+ about the axle) a roller runs toward +axle (+1) or -axle (-1). 0: not found.</summary>
        public static float RollerLean(Mesh mesh, Vector3 axle) {
            if (mesh == null || !mesh.isReadable) return 0f;
            if (rollerLean.TryGetValue(mesh, out var known)) return known;
            var a = axle.normalized;
            var vertices = mesh.vertices;
            var center = mesh.bounds.center;
            var most = 0f;
            foreach (var v in vertices) most = Mathf.Max(most, Vector3.ProjectOnPlane(v - center, a).sqrMagnitude);
            most = Mathf.Sqrt(most);
            // the rollers' outsides: points near the rim (a few thousand, evenly picked)
            var outer = new List<Vector3>();
            foreach (var v in vertices)
                if (Vector3.ProjectOnPlane(v - center, a).magnitude > most * 0.86f) outer.Add(v);
            var step = Mathf.Max(1, outer.Count / 2500);
            var pick = new List<Vector3>();
            for (var i = 0; i < outer.Count; i += step) pick.Add(outer[i]);
            // neighbours on one roller lie along it: round the wheel (s) and along the axle (z) move together, one way
            // or the other. Points on the side plates' rings move round only (no z) and count for nothing.
            var near = most * 0.18f;
            var sum = 0.0;
            for (var i = 0; i < pick.Count; i++) {
                var radial = Vector3.ProjectOnPlane(pick[i] - center, a).normalized;
                var round = Vector3.Cross(a, radial);
                for (var j = i + 1; j < pick.Count; j++) {
                    var d = pick[j] - pick[i];
                    if (d.sqrMagnitude > near * near) continue;
                    sum += Vector3.Dot(d, round) * Vector3.Dot(d, a);
                }
            }
            var lean = sum > 1e-9 ? 1f : sum < -1e-9 ? -1f : 0f;
            rollerLean[mesh] = lean;
            return lean;
        }

        // A mecanum wheel's grip and free directions where it touches (normal: into the wheel).
        private static void MecanumDirections(Wheel wheel, Vector3 normal, out Vector3 grip, out Vector3 free) {
            var a = wheel.shape.TransformDirection(wheel.axleShape).normalized;
            var round = -Vector3.Cross(a, normal).normalized;   // the way the rim goes round (+ about the axle) at the bottom
            grip = Vector3.ProjectOnPlane(round + wheel.mecanum * a, normal).normalized;
            free = Vector3.ProjectOnPlane(round - wheel.mecanum * a, normal).normalized;
        }

        // Each drive motor's share of a strafe (+1 / -1; 0: its wheels aren't mecanum).
        private readonly Dictionary<MotorDrive, float> strafe = new();

        /// <summary>The drive motors' strafe signs (tests).</summary>
        public static IEnumerable<(MotorDrive motor, float sign)> StrafeSigns() =>
            instance == null ? Enumerable.Empty<(MotorDrive, float)>() : instance.strafe.Select(kv => (kv.Key, kv.Value));

        private void MakeStrafe(List<Rotor> rotors) {
            strafe.Clear();
            var drive = new List<(MotorDrive motor, string side, List<GameObject> wheels)>();
            foreach (var rotor in rotors)
                foreach (var motor in rotor.motors) {
                    if (motor == null) continue;
                    var side = Controls.Side(motor.gameObject);
                    if (side != "L" && side != "R") continue;
                    var system = GearTrain.SystemOf(rotor, rotors);
                    var wheels = system.rotors.SelectMany(r => r.parts).Where(IsMecanum).Distinct().ToList();
                    if (wheels.Count > 0 && drive.All(d => d.motor != motor)) drive.Add((motor, side, wheels));
                }
            if (drive.Count == 0 || !drive.Any(d => d.side == "L") || !drive.Any(d => d.side == "R")) return;
            Vector3 Middle(string side) {
                var list = drive.Where(d => d.side == side).SelectMany(d => d.wheels).Distinct().ToList();
                return list.Aggregate(Vector3.zero, (s, w) => s + Center(w)) / list.Count;
            }
            var up = Vector3.up;
            var right = Vector3.ProjectOnPlane(Middle("R") - Middle("L"), up).normalized;
            var forward = Vector3.Cross(right, up);
            foreach (var (motor, _, wheels) in drive) {
                var sum = 0f;
                foreach (var wheel in wheels) {
                    if (!wheel.TryGetComponent(out MeshFilter filter)) continue;
                    var axleLocal = WheelAxis(wheel);
                    var lean = RollerLean(filter.sharedMesh, axleLocal);
                    if (lean == 0f) continue;
                    var a = wheel.transform.TransformDirection(axleLocal).normalized;
                    var round = -Vector3.Cross(a, up).normalized;
                    var grip = Vector3.ProjectOnPlane(round + lean * a, up).normalized;
                    if (Vector3.Dot(grip, forward) < 0f) grip = -grip;   // as it pushes driving forward
                    sum += Vector3.Dot(grip, right);
                }
                if (Mathf.Abs(sum) > 0.1f) strafe[motor] = Mathf.Sign(sum);
            }
        }

        private static Vector3 Center(GameObject part) => part.TryGetComponent(out Renderer r) ? r.bounds.center : part.transform.position;

        /// <summary>The strafe stick (-1 left .. 1 right) for the drive mode.</summary>
        public static float StrafeInput() {
            var (l, r) = Sticks();
            return Controls.Drive switch {
                Controls.DriveMode.Tank => Mathf.Clamp(l.x + r.x, -1f, 1f),
                Controls.DriveMode.Arcade => r.x,
                _ => l.x,
            };
        }

        /// <summary>Whether the simulated robot strafes (mecanum drive motors).</summary>
        public static bool Strafes => instance != null && instance.strafe.Count > 0;
    }
}
