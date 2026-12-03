using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Motion {
    /// <summary>V2 (build 128): VEX's differential (advanced gear kit): a cage whose top is a 36T spur gear (the case),
    /// with a bevel side gear on the axle at the top and at the bottom and a spider bevel between them. The case turns at
    /// the average of its two sides: driven by its ring, both sides turn with it while they're loaded alike (one held,
    /// the other turns twice as far); a side driven while the case is held turns the other side backward. Teams use it to
    /// share two motors between two jobs, or one motor between two wheels or rollers. One shaft through both side gears
    /// locks it (the case turns with that shaft).</summary>
    public class Differential {
        public GameObject part;
        public Vector3 center, axis;          // world: its middle and the axle (toward the ring gear)
        public Rotor caseRotor;
        public Rotor sideA, sideB;            // the shafts in the side gears (A: the ring's end), null when none
        public bool Locked => sideA != null && sideA == sideB;

        /// <summary>Each rotor's turn about its own axis, as + or - about the differential's axle.</summary>
        public float Sign(Rotor rotor) => rotor == null ? 0f : Mathf.Sign(Vector3.Dot(rotor.axis, axis));
    }

    public static class Differentials {
        public const int RingTeeth = 36;   // the case's spur ring (1.58" across its teeth: 36T at 24 pitch)

        public static bool Is(GameObject part) {
            if (part == null || !part.TryGetComponent(out SavedObject saved) || saved.id == null) return false;
            var id = saved.id.ToUpperInvariant();
            return (id.StartsWith("VXADVANCEDGEARS-") || id.StartsWith("MCMS-")) && id.Contains("DIFFERENTIAL");
        }

        private struct Shape {
            public Vector3 center;   // model space: the middle of its bounds
            public float ring;       // along the axle (model y) from the middle: the ring gear's teeth
            public float half;       // half its height
        }

        private static readonly Dictionary<Mesh, Shape> shapes = new();

        private static Shape Measure(GameObject part) {
            var mesh = part.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null) return new Shape { half = 0.9f, ring = 0.75f };
            if (shapes.TryGetValue(mesh, out var shape)) return shape;
            var b = mesh.bounds;
            float sum = 0f, count = 0f, most = 0f;
            var vertices = mesh.vertices;
            foreach (var v in vertices) most = Mathf.Max(most, new Vector2(v.x - b.center.x, v.z - b.center.z).magnitude);
            foreach (var v in vertices)
                if (new Vector2(v.x - b.center.x, v.z - b.center.z).magnitude > most - 0.015f) {   // (the teeth's tips: its base is nearly as wide)
                    sum += v.y - b.center.y;
                    count++;
                }
            shape = new Shape { center = b.center, ring = count > 0 ? sum / count : b.extents.y - 0.15f, half = b.extents.y };
            shapes[mesh] = shape;
            return shape;
        }

        /// <summary>The differentials in the build as rotors of their own (their case: GearTrain.Rotors adds them), the
        /// shafts in their side gears found from the other rotors.</summary>
        public static List<Differential> Find(List<Rotor> rotors) {
            var list = new List<Differential>();
            foreach (var saved in Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)) {
                var part = saved.gameObject;
                if (!Is(part) || part.IsDeleted() || !part.activeInHierarchy) continue;
                var shape = Measure(part);
                var t = part.transform;
                var axis = t.TransformDirection(Vector3.up).normalized;
                var center = t.TransformPoint(shape.center);
                var d = new Differential { part = part, center = center, axis = axis };
                // the sides: a shaft on the axle reaching the side gear (the top one under the ring, the bottom one
                // above the base)
                var top = shape.ring - 0.3f;
                var bottom = -shape.half + 0.35f;
                foreach (var rotor in rotors) {
                    if (rotor.shaft == part || Mathf.Abs(Vector3.Dot(rotor.axis, axis)) < 0.98f) continue;
                    if (Vector3.ProjectOnPlane(rotor.start - center, axis).magnitude > 0.06f) continue;
                    float a = Vector3.Dot(rotor.start + rotor.axis * rotor.low - center, axis), b = Vector3.Dot(rotor.start + rotor.axis * rotor.high - center, axis);
                    var low = Mathf.Min(a, b);
                    var high = Mathf.Max(a, b);
                    if (low <= top && high >= top) d.sideA = rotor;
                    if (low <= bottom && high >= bottom) d.sideB = rotor;
                }
                // the case turns on its sides' line (its model's middle can be a few hundredths off it: hinges anchored
                // there bound the shafts and the free side couldn't turn)
                var line = d.sideA ?? d.sideB;
                if (line != null) {
                    center = line.start + line.axis * Vector3.Dot(center - line.start, line.axis);
                    d.center = center;
                }
                d.caseRotor = new Rotor { shaft = part, start = center - axis * shape.half, axis = axis, low = 0f, high = 2f * shape.half, width = 0.125f };
                d.caseRotor.parts.Add(part);
                // each side's shaft turns in the case (the model has no hole at its base: a shaft there didn't count it,
                // and the simulator put the case on the other shaft)
                foreach (var (side, at) in new[] { (d.sideA, top), (d.sideB, bottom) })
                    if (side != null && !side.bearings.Any(x => x.part == part)) side.bearings.Add((part, center + axis * at));
                // its ring: a spur gear on the case
                d.caseRotor.gears.Add(new Gear { part = part, rotor = d.caseRotor, teeth = RingTeeth, center = center + axis * shape.ring });
                d.caseRotor.differentials.Add(d);
                if (d.sideA != null) d.sideA.differentials.Add(d);
                if (d.sideB != null && d.sideB != d.sideA) d.sideB.differentials.Add(d);
                list.Add(d);
            }
            return list;
        }

        /// <summary>The differential a rotor is the case of, or null.</summary>
        public static Differential CaseOf(Rotor rotor) => rotor?.differentials.FirstOrDefault(d => d.caseRotor == rotor);

        // A system that could hold still: it has motors (stopped ones hold), can't turn, or has a grounded part.
        // V2: a motor holds its system when a motor drives the run; turned by hand, motors in the build turn along.
        private static bool Held(DriveSystem system, bool byHand) =>
            system == null || (!byHand && system.Motors.Any()) || system.jammed || system.backdriven
            || system.rotors.SelectMany(r => r.parts).Any(p => p != null && Linkage.IsGrounded(p));

        /// <summary>MotorRunner: the systems a run turns through differentials, each with its turn per turn of the rotor
        /// of this system that's in the differential.</summary>
        /// <returns>why it can't turn (a side turned with the case and the other side both held), else null</returns>
        public static string Couple(MotorRunner.Run run, DriveSystem system, List<Rotor> all, HashSet<Rotor> seen,
                                    System.Func<DriveSystem, HashSet<Rotor>, MotorRunner.Run> begin) {
            var byHand = run.starter == null;
            foreach (var d in system.differentials) {
                if (d.Locked) continue;   // (one shaft through both sides: the case turns with it, in the system)
                var rotors = new[] { d.caseRotor, d.sideA, d.sideB };
                var mine = rotors.FirstOrDefault(r => r != null && system.rotors.Contains(r));
                if (mine == null) continue;
                var others = rotors.Where(r => r != null && r != mine && !system.rotors.Contains(r)).ToList();
                var systems = others.ToDictionary(r => r, r => GearTrain.SystemOf(r, all));
                // in turns about the differential's axle: case = (A + B) / 2
                float k(Rotor r, float u) => u * d.Sign(r) * d.Sign(mine);   // r's own turn per own turn of `mine`
                var turns = new Dictionary<Rotor, float>();
                if (mine == d.caseRotor) {
                    var heldA = d.sideA == null || !systems.ContainsKey(d.sideA) || Held(systems[d.sideA], byHand);
                    var heldB = d.sideB == null || !systems.ContainsKey(d.sideB) || Held(systems[d.sideB], byHand);
                    if (heldA && heldB) return "both of the differential's sides are held";
                    if (!heldA) turns[d.sideA] = heldB ? 2f : 1f;
                    if (!heldB) turns[d.sideB] = heldA ? 2f : 1f;
                }
                else {
                    var other = mine == d.sideA ? d.sideB : d.sideA;
                    var caseHeld = !systems.ContainsKey(d.caseRotor) || Held(systems[d.caseRotor], byHand);
                    var otherHeld = other == null || !systems.ContainsKey(other) || Held(systems[other], byHand);
                    if (caseHeld && otherHeld) return "the differential's case and other side are both held";
                    if (otherHeld) turns[d.caseRotor] = 0.5f;
                    else turns[other] = -1f;   // (the case held, or both free: the case stays, the other side turns back)
                }
                foreach (var (rotor, u) in turns) {
                    if (rotor == null || seen.Contains(rotor)) continue;
                    var sub = begin(systems[rotor], seen);
                    if (sub != null) run.coupled.Add((sub, mine, k(rotor, u), null));
                }
            }
            return null;
        }
    }
}
