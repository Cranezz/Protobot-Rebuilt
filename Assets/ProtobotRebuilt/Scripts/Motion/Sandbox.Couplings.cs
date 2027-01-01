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
            // V2 (build 140): "mesh": two shafts of one train that the motors drive through their hinges (an arm, a
            // lift): only these two take the impulse (not their whole train), and how far each has turned in its frame
            // since the start (degrees), so a drift is pulled back too.
            public bool own;
            public float[] turned;
            public Quaternion[] lastRel;
        }

        // V2 (build 140): the drives of a train without wheels (`Train.byJoint`: arms, lifts, winches) push each shaft
        // through its own hinge, and Turn only set the shafts back to their ratio's speed before each step: within the
        // step a lightly loaded shaft ran ahead of a held one and the difference added up, so meshed gears slipped (an
        // imported DR4B's two 36T gears on each side: one turned 65 degrees while the gear it meshes with turned 35;
        // the upper bar swung through the base). The gears are joints the physics solves now (`GearLink`): two shafts on
        // parallel axles are locked along one line at the point between them where their surfaces move at the ratio's
        // speeds (for a mesh, the pitch point), moved there before every step. Shafts at an angle (bevels, worms) or on
        // one line get the impulse coupling ("mesh") below instead.
        internal static bool MeshOff;   // (tests) the old way
        private class GearLink {
            public ConfigurableJoint joint;
            public Rigidbody a, b;
            public Vector3 axisA, pointA, axisB, pointB;   // each shaft's line in its own body
            public float ratio;                            // b's turn speed per a's, each about its own axis
            // how far each has turned in its frame since the start (radians): what the gears have slipped is put back
            // into the lock each step (moved afresh, the little the solver left each step added up: ~55 degrees a
            // second against a held shaft)
            public Rigidbody frameA, frameB;
            public Quaternion lastA, lastB;
            public float turnedA, turnedB;
        }
        private readonly List<GearLink> gearLinks = new();

        // (tests) the gear joints: bodies, ratio, where the lock is now
        public static string GearLinksText() =>
            instance == null ? "" : string.Join(" | ", instance.gearLinks.Select(g => "gear link " + (g.a != null ? g.a.mass.ToString("F3") : "-") + "/" + (g.b != null ? g.b.mass.ToString("F3") : "-") + " ratio " + g.ratio.ToString("F3") + (g.joint != null ? " at " + g.a.transform.TransformPoint(g.joint.anchor).ToString("F2") + " force " + g.joint.currentForce.magnitude.ToString("F1") + " turned " + (g.turnedA * Mathf.Rad2Deg).ToString("F1") + "/" + (g.turnedB * Mathf.Rad2Deg).ToString("F1") + " apart " + (g.a.transform.TransformPoint(g.joint.anchor) - g.b.transform.TransformPoint(g.joint.connectedAnchor)).magnitude.ToString("F3") : " none")));

        // The point between the two shafts where their surfaces move at the ratio's speeds, and the line it's locked
        // along (false: shafts not parallel, on one line, or a ratio of +1 that no point gives).
        private static bool GearPoint(GearLink g, out Vector3 point, out Vector3 along, out Vector3 across) => GearPoint(g, out point, out along, out across, out _);

        // slip: the arc (inches, along `along`) by which a's surface at the point has got ahead of b's
        private static bool GearPoint(GearLink g, out Vector3 point, out Vector3 along, out Vector3 across, out float slip) {
            point = along = across = Vector3.zero;
            slip = 0f;
            var cA = g.a.transform.TransformPoint(g.pointA);
            var nA = g.a.transform.TransformDirection(g.axisA).normalized;
            var cB = g.b.transform.TransformPoint(g.pointB);
            var nB = g.b.transform.TransformDirection(g.axisB).normalized;
            var parallel = Vector3.Dot(nA, nB);
            if (Mathf.Abs(parallel) < 0.995f) return false;
            var rho = g.ratio * Mathf.Sign(parallel);   // b's speed about a's axis per a's
            var d = cB - cA;
            var flat = Vector3.ProjectOnPlane(d, nA);
            var distance = flat.magnitude;
            if (distance < 0.1f || Mathf.Abs(rho - 1f) < 0.05f) return false;
            // w_a (s) = w_b (s - D) along the line across: s = rho D / (rho - 1)
            var s = rho * distance / (rho - 1f);
            if (Mathf.Abs(s) > 10f * distance) return false;
            across = flat / distance;
            point = cA + across * s + nA * (0.5f * Vector3.Dot(d, nA));
            along = Vector3.Cross(nA, across);
            slip = g.turnedA * s - g.turnedB * Mathf.Sign(parallel) * (s - distance);
            return true;
        }

        private bool MakeGearLink(Rigidbody a, Rigidbody frameA, Vector3 axisA, Vector3 pointA, float kA, Rigidbody b, Rigidbody frameB, Vector3 axisB, Vector3 pointB, float kB) {
            var g = new GearLink { a = a, b = b, axisA = axisA, pointA = pointA, axisB = axisB, pointB = pointB, ratio = kB / kA, frameA = frameA, frameB = frameB };
            g.lastA = RelTo(a, frameA);
            g.lastB = RelTo(b, frameB);
            if (!GearPoint(g, out var point, out var along, out var across)) return false;
            var joint = a.gameObject.AddComponent<ConfigurableJoint>();
            joint.connectedBody = b;
            joint.autoConfigureConnectedAnchor = false;
            joint.enableCollision = true;   // (what collides stays as it was)
            joint.axis = a.transform.InverseTransformDirection(along);
            joint.secondaryAxis = a.transform.InverseTransformDirection(across);
            joint.anchor = a.transform.InverseTransformPoint(point);
            joint.connectedAnchor = b.transform.InverseTransformPoint(point);
            joint.xMotion = ConfigurableJointMotion.Locked;
            joint.yMotion = ConfigurableJointMotion.Free;
            joint.zMotion = ConfigurableJointMotion.Free;
            joint.angularXMotion = ConfigurableJointMotion.Free;
            joint.angularYMotion = ConfigurableJointMotion.Free;
            joint.angularZMotion = ConfigurableJointMotion.Free;
            joint.projectionMode = JointProjectionMode.None;
            g.joint = joint;
            gearLinks.Add(g);
            // (a stalled train pushes its load through a chain of these and its hinges, with a long lever: a DR4B's upper
            // bar resting on the base 14" from its axle, the lock 0.75" from it; at 40/12 iterations the gear on a held
            // shaft still slipped 20-40 degrees while the motor pushed, at 255/40 it holds to 0.2 degrees)
            foreach (var rb in new[] { a, b }) {
                rb.solverIterations = Mathf.Max(rb.solverIterations, GearIterations);
                rb.solverVelocityIterations = Mathf.Max(rb.solverVelocityIterations, GearVelocityIterations);
            }
            return true;
        }

        // V2 (build 219): two parallel shafts in one frame that turn alike (a chain round two equal sprockets): no point between
        // them moves alike (GearPoint), so they had the impulse coupling only, and at a stall the lift's top shaft ran on at 12
        // rad/s while the bottom one stood (its stages stopped 1.5" up on the way down, a string on that shaft wound on by
        // itself). A joint that locks their turn to each other and nothing else holds them.
        internal static bool TurnLockOff;   // tests
        private static bool MakeTurnLock(Rigidbody a, Rigidbody frameA, Vector3 axisA, float kA, Rigidbody b, Rigidbody frameB, Vector3 axisB, float kB) {
            if (TurnLockOff || frameA != frameB) return false;
            var nA = a.transform.TransformDirection(axisA).normalized;
            var parallel = Vector3.Dot(nA, b.transform.TransformDirection(axisB).normalized);
            if (Mathf.Abs(parallel) < 0.999f || Mathf.Abs(kB / kA * Mathf.Sign(parallel) - 1f) > 1e-3f) return false;
            var joint = a.gameObject.AddComponent<ConfigurableJoint>();
            joint.connectedBody = b;
            joint.autoConfigureConnectedAnchor = false;
            joint.enableCollision = true;   // (what collides stays as it was)
            joint.anchor = Vector3.zero;
            joint.connectedAnchor = b.transform.InverseTransformPoint(a.transform.position);
            joint.axis = a.transform.InverseTransformDirection(nA);
            joint.secondaryAxis = a.transform.InverseTransformDirection(Perpendicular(nA));
            joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Free;
            joint.angularXMotion = ConfigurableJointMotion.Locked;
            joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Free;
            joint.projectionMode = JointProjectionMode.None;
            foreach (var rb in new[] { a, b }) {
                rb.solverIterations = Mathf.Max(rb.solverIterations, GearIterations);
                rb.solverVelocityIterations = Mathf.Max(rb.solverVelocityIterations, GearVelocityIterations);
            }
            return true;
        }

        // Before each step: each gear joint's lock moved to where the two shafts' surfaces meet at the ratio now.
        private void MoveGearLinks() {
            foreach (var g in gearLinks) {
                if (g.joint == null || g.a == null || g.b == null) continue;
                g.turnedA += Turned(g.a, g.frameA, g.axisA, ref g.lastA);
                g.turnedB += Turned(g.b, g.frameB, g.axisB, ref g.lastB);
                if (!GearPoint(g, out var point, out var along, out var across, out var slip)) continue;
                g.joint.axis = g.a.transform.InverseTransformDirection(along);
                g.joint.secondaryAxis = g.a.transform.InverseTransformDirection(across);
                g.joint.anchor = g.a.transform.InverseTransformPoint(point);
                // (b's end of the lock behind by the slip: the solver takes it back out)
                g.joint.connectedAnchor = g.b.transform.InverseTransformPoint(point - along * Mathf.Clamp(slip * SlipGain, -0.5f, 0.5f));
            }
        }
        private const float MeshPull = 0.2f;   // share of a drift pulled back each step
        // the gear joints' bodies' solver iterations (tests set them; PhysX uses an island's largest, so it's the whole
        // robot's: the V5 Clawbot's step 0.25 -> 0.39 ms)
        internal static int GearIterations = 255, GearVelocityIterations = 40;
        internal static float SlipGain = 1f;   // (tests) the slip shown to the solver, times this (3 made a lift sink: the lock fought itself)

        // V2 (#66): the turn about the axis from the quaternion's vector part (swing-twist), not ToAngleAxis: its angle
        // comes from acos(w), and a step's turn under ~0.05 degrees left w at exactly 1 in floats, so it read 0. A lift
        // moving slowly wasn't counted at all and a faster one was counted short, by a different amount on each gear:
        // the gear joints pulled the gears to those wrong counts, and a four-bar's two stages geared on its middle bar
        // drifted out of step (16 degrees in 1.5 s with the motor braking, -94 after one trip up).
        internal static bool TwistOld;   // tests: the old way
        private static float TwistAbout(Quaternion delta, Vector3 axis) {
            if (TwistOld) {
                delta.ToAngleAxis(out var angle, out var about);
                if (float.IsNaN(about.x) || float.IsInfinity(about.x)) return 0f;
                if (angle > 180f) angle -= 360f;
                return angle * Vector3.Dot(about.normalized, axis.normalized);
            }
            var n = axis.normalized;
            if (delta.w < 0f) delta = new Quaternion(-delta.x, -delta.y, -delta.z, -delta.w);   // (the short way round)
            return 2f * Mathf.Atan2(delta.x * n.x + delta.y * n.y + delta.z * n.z, delta.w) * Mathf.Rad2Deg;
        }

        // radians a body turned about its axis in its frame since `last` (then `last` = now)
        private static float Turned(Rigidbody rb, Rigidbody frame, Vector3 axisLocal, ref Quaternion last) {
            var rel = RelTo(rb, frame);
            var axisInFrame = frame != null ? Quaternion.Inverse(frame.rotation) * rb.transform.TransformDirection(axisLocal) : rb.transform.TransformDirection(axisLocal);
            var turned = TwistAbout(rel * Quaternion.Inverse(last), axisInFrame) * Mathf.Deg2Rad;
            last = rel;
            return turned;
        }

        private static Quaternion RelTo(Rigidbody rb, Rigidbody frame) => frame != null ? Quaternion.Inverse(frame.rotation) * rb.rotation : rb.rotation;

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
            instance == null ? "" : string.Join(" | ", instance.couplings.Select(c => "coupling " + c.kind + " in mesh " + c.inMesh + " shafts " + c.terms.Count + " error " + c.error.ToString("F3") + c.debug + " impulse " + c.lambda.ToString("F3") + " frames " + string.Join(",", c.terms.Select(t => t.frame != null ? t.frame.name + ":" + t.frame.mass.ToString("F2") : "none")) + " bodies " + string.Join(",", c.terms.Select(t => t.rb.mass.ToString("F3"))) + (c.own ? " k " + string.Join(",", c.terms.Select(t => t.j.ToString("F2"))) + " turned " + string.Join(",", c.turned.Select(x => x.ToString("F1"))) : "")));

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
            foreach (var g in gearLinks) if (g.joint != null) Destroy(g.joint);
            gearLinks.Clear();
            if (!MeshOff)
                foreach (var train in trains) {
                    if (!train.byJoint || train.rotors.Count < 2) continue;
                    var first = train.rotors[0];
                    if (first.rb == null || Mathf.Abs(first.k) < 1e-6f) continue;
                    var seen = new HashSet<Rigidbody> { first.rb };
                    var linked = new List<(Rigidbody rb, Rigidbody frame, Vector3 axisLocal, Vector3 pointLocal, float k)>();
                    foreach (var other in train.rotors.Skip(1)) {
                        if (other.rb == null || Mathf.Abs(other.k) < 1e-6f || !seen.Add(other.rb)) continue;
                        // V2 (build 219): two shafts that turn alike (a lift's two sides, each geared to one pinion) are locked to
                        // each other too: at a stall, through the pinion alone, they stood 4 degrees apart
                        foreach (var twin in linked)
                            if (MakeTurnLock(twin.rb, twin.frame, twin.axisLocal, twin.k, other.rb, other.frame, other.axisLocal, other.k)) break;
                        linked.Add(other);
                        if (MakeTurnLock(first.rb, first.frame, first.axisLocal, first.k, other.rb, other.frame, other.axisLocal, other.k)) continue;
                        if (MakeGearLink(first.rb, first.frame, first.axisLocal, first.pointLocal, first.k, other.rb, other.frame, other.axisLocal, other.pointLocal, other.k)) continue;
                        // k0 w_i - k_i w_0 = 0
                        var c = new Coupling { kind = "mesh", own = true, turned = new float[2] };
                        c.terms.Add((first.rb, first.frame, first.axisLocal, first.pointLocal, -other.k));
                        c.terms.Add((other.rb, other.frame, other.axisLocal, other.pointLocal, first.k));
                        c.lastRel = new[] { RelTo(first.rb, first.frame), RelTo(other.rb, other.frame) };
                        couplings.Add(c);
                    }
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
            MoveGearLinks();   // V2 (build 140)
            // V2 (build 140): how far each meshed shaft has turned since the last step
            foreach (var c in couplings) {
                if (!c.own) continue;
                for (var i = 0; i < c.terms.Count; i++) {
                    var (rb, frame, axisLocal, _, _) = c.terms[i];
                    if (rb == null) continue;
                    var rel = RelTo(rb, frame);
                    var axisInFrame = frame != null ? Quaternion.Inverse(frame.rotation) * rb.transform.TransformDirection(axisLocal) : rb.transform.TransformDirection(axisLocal);
                    c.turned[i] += TwistAbout(rel * Quaternion.Inverse(c.lastRel[i]), axisInFrame);
                    c.lastRel[i] = rel;
                }
            }
            // (the meshes of one train share shafts: a few passes)
            for (var pass = 0; pass < 3; pass++)
            foreach (var c in couplings) {
                if (pass > 0 && !c.own) continue;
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
                    if (!c.own && trainOf.TryGetValue(rb, out var place)) {   // the whole train, seen at this shaft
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
                // V2 (build 140): a mesh's drift (degrees of the pair's turns out of ratio) pulled back
                if (c.own) {   // (every pass: the target speed is the same)
                    var drift = 0f;
                    for (var i = 0; i < c.terms.Count; i++) drift += c.terms[i].j * c.turned[i];
                    error += MeshPull * drift * Mathf.Deg2Rad / Time.fixedDeltaTime;
                }
                var lambda = -error / denominator;
                c.error = error;
                c.lambda = lambda;
                for (var i = 0; i < c.terms.Count; i++) {
                    var (rb, frame, _, pointLocal, j) = c.terms[i];
                    var change = j * lambda / inertia[i];
                    if (!c.own && trainOf.TryGetValue(rb, out var place)) {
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
