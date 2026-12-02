using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 128): shafts whose turns are tied some other way than one gear train's fixed ratios: a slip gear and the
    // gear it drives (tied only while their teeth are in mesh), a differential's case and its two sides (the case turns
    // at their average). Each is a velocity constraint, sum of j_i x (shaft i's turn speed in its frame) = 0, solved
    // after the trains turn, before the physics step: one impulse along the constraint, each shaft's frame taking the
    // opposite (the gear teeth push on what holds the shafts).
    public partial class Sandbox {
        private class Coupling {
            public string kind;   // "slip", "differential"
            public readonly List<(Rigidbody rb, Rigidbody frame, Vector3 axisLocal, Vector3 pointLocal, float j)> terms = new();
            public System.Func<bool> engaged;
            public bool inMesh = true;
            public float error, lambda;   // the last step's (tests)
            public string debug = "";
            public float[] peek;   // (tests) each shaft's turn speed before the trains turned this step
        }

        // (tests) each coupled shaft's speed before the trains turn
        private void PeekCouplings() {
            foreach (var c in couplings) {
                c.peek = new float[c.terms.Count];
                for (var i = 0; i < c.terms.Count; i++) {
                    var (rb, frame, axisLocal, _, _) = c.terms[i];
                    if (rb != null) c.peek[i] = Vector3.Dot(rb.angularVelocity - (frame != null ? frame.angularVelocity : Vector3.zero), rb.transform.TransformDirection(axisLocal).normalized);
                }
            }
        }

        private readonly List<Coupling> couplings = new();
        // the train each coupled shaft turns in, and its place in it (a shaft in a train is moved with the whole train:
        // kicked alone, the train's next step shared the kick out and the slip gear's wheel was flung on re-meshing)
        private readonly Dictionary<Rigidbody, (Train train, int index)> trainOf = new();
        private readonly HashSet<Rigidbody> caseBodies = new();   // differential cases (no shaft's frame)
        // V2 (build 128): gear pairs a cylinder can shift in and out of mesh (a PTO): what moves with a cylinder's rod or
        // body, and the pairs whose frames it moves apart
        private readonly HashSet<Rigidbody> shiftBodies = new();
        private readonly List<(Gear a, Gear b)> shifts = new();

        private void FindShifts(List<Rotor> rotors, List<PneumaticCylinder> cylinders) {
            shiftBodies.Clear();
            shifts.Clear();
            GearTrain.NotJoined = null;
            foreach (var cylinder in cylinders) {
                if (cylinder == null) continue;
                if (bodyOf.TryGetValue(cylinder.gameObject, out var barrel) && barrel.rb != null) shiftBodies.Add(barrel.rb);
                if (cylinder.Rod != null && bodyOf.TryGetValue(cylinder.Rod.gameObject, out var rod) && rod.rb != null) shiftBodies.Add(rod.rb);
            }
            if (shiftBodies.Count == 0) return;
            var gears = rotors.SelectMany(r => r.gears).Where(g => g.part != null && !g.sprocket).ToList();
            var notJoined = new HashSet<(GameObject, GameObject)>();
            for (var i = 0; i < gears.Count; i++)
                for (var k = i + 1; k < gears.Count; k++) {
                    var (a, b) = (gears[i], gears[k]);
                    if (a.rotor == b.rotor || Mathf.Abs(Vector3.Dot(a.rotor.axis, b.rotor.axis)) < 0.995f) continue;
                    if (!bodyOf.TryGetValue(a.rotor.shaft, out var ba) || !bodyOf.TryGetValue(b.rotor.shaft, out var bb) || ba.rb == null || bb.rb == null || ba.rb == bb.rb) continue;
                    var fa = FrameOf(ba.rb);
                    var fb = FrameOf(bb.rb);
                    if (fa == fb) continue;
                    if (!new[] { fa, fb, ba.rb, bb.rb }.Any(x => x != null && shiftBodies.Contains(x))) continue;
                    // near enough to come into mesh within a cylinder's stroke
                    var d = b.center - a.center;
                    var axial = Vector3.Dot(d, a.rotor.axis);
                    var radial = Vector3.ProjectOnPlane(d, a.rotor.axis).magnitude;
                    if (Mathf.Abs(axial) > 3f || Mathf.Abs(radial - (a.PitchRadius + b.PitchRadius)) > 3f) continue;
                    shifts.Add((a, b));
                    notJoined.Add((a.part, b.part));
                }
            if (notJoined.Count > 0) GearTrain.NotJoined = notJoined;
        }

        /// <summary>The couplings (tests): kind, in mesh now, how many shafts.</summary>
        public static string CouplingsText() =>
            instance == null ? "" : string.Join(" | ", instance.couplings.Select(c => "coupling " + c.kind + " in mesh " + c.inMesh + " shafts " + c.terms.Count + " error " + c.error.ToString("F3") + c.debug + " impulse " + c.lambda.ToString("F3") + " frames " + string.Join(",", c.terms.Select(t => t.frame != null ? t.frame.name + ":" + t.frame.mass.ToString("F2") : "none")) + " bodies " + string.Join(",", c.terms.Select(t => t.rb.mass.ToString("F3")))));

        // Before MakeTrains: which bodies are differential cases (a shaft turning in one isn't framed by it).
        private void FindCases(List<Rotor> rotors) {
            caseBodies.Clear();
            foreach (var rotor in rotors)
                if (Differentials.CaseOf(rotor) != null && bodyOf.TryGetValue(rotor.shaft, out var body) && body.rb != null) caseBodies.Add(body.rb);
        }

        // A body's frame (what it turns in), never a differential's case; a case's frame is its sides' frame.
        private Rigidbody FrameOf(Rigidbody body, Rotor rotor = null) {
            var d = rotor != null ? Differentials.CaseOf(rotor) : null;
            if (d != null) {
                foreach (var side in new[] { d.sideA, d.sideB })
                    if (side != null && bodyOf.TryGetValue(side.shaft, out var sb) && sb.rb != null && sb.rb != body) {
                        var f = FrameOf(sb.rb);
                        if (f != null) return f;
                    }
                return null;
            }
            foreach (var joint in body.GetComponents<ConfigurableJoint>())
                if (joint.angularXMotion == ConfigurableJointMotion.Free && joint.connectedBody != null && !caseBodies.Contains(joint.connectedBody)) return joint.connectedBody;
            foreach (var other in bodies)
                if (!caseBodies.Contains(other.rb))
                    foreach (var joint in other.rb.GetComponents<ConfigurableJoint>())
                        if (joint.connectedBody == body && joint.angularXMotion == ConfigurableJointMotion.Free) return other.rb;
            return null;
        }

        private bool Term(Coupling c, Rotor rotor, float j) {
            if (rotor == null || rotor.shaft == null || !bodyOf.TryGetValue(rotor.shaft, out var body) || body.rb == null) return false;
            var rb = body.rb;
            if (c.terms.Any(t => t.rb == rb)) return false;   // (both on one body: nothing to tie)
            c.terms.Add((rb, FrameOf(rb, rotor), rb.transform.InverseTransformDirection(rotor.axis), rb.transform.InverseTransformPoint(rotor.start), j));
            return true;
        }

        private void MakeCouplings(IEnumerable<(Gear mine, Gear other, float ratio)> slips, IEnumerable<Differential> differentials) {
            couplings.Clear();
            trainOf.Clear();
            foreach (var train in trains)
                for (var i = 0; i < train.rotors.Count; i++)
                    if (train.rotors[i].rb != null && Mathf.Abs(train.rotors[i].k) > 1e-6f) trainOf[train.rotors[i].rb] = (train, i);
            var done = new HashSet<(GameObject, GameObject)>();
            foreach (var (mine, other, ratio) in slips) {
                if (mine.part == null || other.part == null || done.Contains((other.part, mine.part)) || !done.Add((mine.part, other.part))) continue;
                var c = new Coupling { kind = "slip" };
                if (!Term(c, mine.rotor, -ratio) || !Term(c, other.rotor, 1f)) continue;
                // in mesh where the simulation has them (each gear's middle and turn)
                var (a, b) = (mine, other);
                var aMid = SlipGears.Middle(a);
                var bMid = SlipGears.Middle(b);
                c.engaged = () => SlipGears.InMesh(a.part, SimPoint(a.part, aMid), SimRotation(a.part), b.part, SimPoint(b.part, bMid), SimRotation(b.part));
                couplings.Add(c);
            }
            // V2 (build 128): shifting gears (a PTO): tied while they're where they mesh
            foreach (var (a, b) in shifts) {
                var c = new Coupling { kind = "shift" };
                var ratio = -(float)a.teeth / b.teeth * Mathf.Sign(Vector3.Dot(a.rotor.axis, b.rotor.axis));
                if (!Term(c, a.rotor, -ratio) || !Term(c, b.rotor, 1f)) continue;
                var aMid = SlipGears.Middle(a);
                var bMid = SlipGears.Middle(b);
                var reach = a.PitchRadius + b.PitchRadius;
                var (ga, gb) = (a, b);
                c.engaged = () => {
                    var pa = SimPoint(ga.part, aMid);
                    var pb = SimPoint(gb.part, bMid);
                    var axis = SimDirection(ga.part, ga.rotor.axis).normalized;
                    var d = pb - pa;
                    var axial = Vector3.Dot(d, axis);
                    return Mathf.Abs(axial) < 0.2f && Mathf.Abs(Vector3.ProjectOnPlane(d, axis).magnitude - reach) < 0.1f
                           && SlipGears.InMesh(ga.part, pa, SimRotation(ga.part), gb.part, pb, SimRotation(gb.part));
                };
                // their teeth pass through each other (a hull is a solid disc): no collisions between the two shafts
                IgnoreBetween(c.terms[0].rb, c.terms[1].rb);
                couplings.Add(c);
            }
            foreach (var d in differentials.Distinct()) {
                if (d.Locked || d.sideA == null || d.sideB == null) continue;
                var c = new Coupling { kind = "differential" };
                if (!Term(c, d.caseRotor, 2f * d.Sign(d.caseRotor)) || !Term(c, d.sideA, -d.Sign(d.sideA)) || !Term(c, d.sideB, -d.Sign(d.sideB))) continue;
                // the side shafts run inside the case's hull (it isn't hinged on them: no joint to keep them apart)
                for (var i = 1; i < c.terms.Count; i++) IgnoreBetween(c.terms[0].rb, c.terms[i].rb);
                couplings.Add(c);
            }
        }

        private static void IgnoreBetween(Rigidbody a, Rigidbody b) {
            if (a == null || b == null) return;
            foreach (var ca in a.GetComponentsInChildren<Collider>())
                foreach (var cb in b.GetComponentsInChildren<Collider>())
                    Physics.IgnoreCollision(ca, cb);
        }

        // A build part's turn in the simulation (world).
        private static Quaternion SimRotation(GameObject part) {
            var t = part.transform;
            return Quaternion.LookRotation(SimDirection(part, t.forward), SimDirection(part, t.up)) * Quaternion.Inverse(Quaternion.LookRotation(t.forward, t.up)) * t.rotation;
        }

        private void Couple() {
            foreach (var c in couplings) {
                c.inMesh = c.engaged == null || c.engaged();
                if (!c.inMesh) continue;
                float error = 0f, denominator = 0f;
                var n = new Vector3[c.terms.Count];
                var inertia = new float[c.terms.Count];
                for (var i = 0; i < c.terms.Count; i++) {
                    var (rb, frame, axisLocal, pointLocal, j) = c.terms[i];
                    if (rb == null) { denominator = 0f; break; }
                    n[i] = rb.transform.TransformDirection(axisLocal).normalized;
                    inertia[i] = Inertia(rb, n[i], rb.transform.TransformPoint(pointLocal));
                    if (trainOf.TryGetValue(rb, out var place)) {   // the whole train, seen at this shaft
                        var ki = place.train.rotors[place.index].k;
                        var sum = 0f;
                        foreach (var (rbj, _, axisj, pointj, kj) in place.train.rotors)
                            if (rbj != null) sum += kj * kj * Inertia(rbj, rbj.transform.TransformDirection(axisj).normalized, rbj.transform.TransformPoint(pointj));
                        inertia[i] = Mathf.Max(inertia[i], sum / (ki * ki));
                    }
                    error += j * Vector3.Dot(rb.angularVelocity - (frame != null ? frame.angularVelocity : Vector3.zero), n[i]);
                    if (i == 0) c.debug = "";
                    if (DebugStrings) c.debug += " [w " + Vector3.Dot(rb.angularVelocity - (frame != null ? frame.angularVelocity : Vector3.zero), n[i]).ToString("F2") + " I " + inertia[i].ToString("F4") + " j " + j.ToString("F1") + (trainOf.ContainsKey(rb) ? " train" : "") + (c.peek != null && i < c.peek.Length ? " before " + c.peek[i].ToString("F2") : "") + "]";
                    denominator += j * j / inertia[i];
                }
                if (denominator <= 1e-9f) continue;
                var lambda = -error / denominator;
                c.error = error;
                c.lambda = lambda;
                for (var i = 0; i < c.terms.Count; i++) {
                    var (rb, frame, _, pointLocal, j) = c.terms[i];
                    var change = j * lambda / inertia[i];
                    if (trainOf.TryGetValue(rb, out var place)) {
                        var ki = place.train.rotors[place.index].k;
                        foreach (var (rbj, framej, axisj, pointj, kj) in place.train.rotors) {
                            if (rbj == null) continue;
                            var nj = rbj.transform.TransformDirection(axisj).normalized;
                            var pj = rbj.transform.TransformPoint(pointj);
                            var cj = change * kj / ki;
                            Spin(rbj, nj, cj, pj);
                            if (framej != null) framej.AddTorque(-nj * (cj * Inertia(rbj, nj, pj)), ForceMode.Impulse);
                            rbj.WakeUp();
                        }
                        continue;
                    }
                    Spin(rb, n[i], change, rb.transform.TransformPoint(pointLocal));
                    if (frame != null) frame.AddTorque(-n[i] * (j * lambda), ForceMode.Impulse);
                    rb.WakeUp();
                    if (DebugStrings) c.debug += " [after " + Vector3.Dot(rb.angularVelocity - (frame != null ? frame.angularVelocity : Vector3.zero), n[i]).ToString("F2") + "]";
                }
            }
        }
    }
}
