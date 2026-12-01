using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (V5 Claw): the claw in the simulation. Each finger is a body of its own (Sandbox's nodes), held to the claw's body
    // by a joint whose drives pull it to where the four-bar puts it at the target opening (ClawMotion.PoseAt), with the
    // pull capped: closing on a game piece, the finger stops against it and squeezes it with up to that force (the motor
    // pushing through the 12T and the sectors). The target opening follows the claw motor (its command, at its cartridge's
    // speed through 12:35) and stays where it's left, as a V5 motor holding. The sectors, links and 12T are drawn where
    // the fingers really are (the opening whose finger pose is nearest).
    public partial class Sandbox {
        public const float ClawSqueeze = 15f;   // N per finger at most (VEX's claw holds a pin firmly; a guess)

        private class SimClaw {
            public ClawMotion claw;
            public Rigidbody body;
            public MotorDrive motor;
            public float perMotorDegree;
            public float target;
            public Matrix4x4 partToBody;   // the claw part's space -> its body's (as the run began)
            public readonly List<(Rigidbody rb, ConfigurableJoint joint, Transform finger, Matrix4x4 restInverse, Matrix4x4 bodyStart, Quaternion startRelative)> fingers = new();
            public readonly List<(Transform piece, Transform copy)> drawn = new();
            public readonly List<(float t, Vector3 a, Vector3 b)> table = new();   // the fingers' body origins (claw-body space) by opening
            public float shown = float.NaN;
        }

        private readonly List<SimClaw> claws = new();

        /// <summary>The claws the last run made (tests): the part, its target and shown opening.</summary>
        public static IEnumerable<(ClawMotion claw, float target, float shown)> SimClaws() =>
            instance == null ? Enumerable.Empty<(ClawMotion, float, float)>() : instance.claws.Select(c => (c.claw, c.target, c.shown));

        private void MakeClaws(List<ClawMotion> clawParts) {
            claws.Clear();
            foreach (var claw in clawParts) {
                if (claw == null || !bodyOf.TryGetValue(claw.gameObject, out var clawBody) || clawBody.rb == null) continue;
                var fingers = claw.Fingers.ToList();
                if (fingers.Count != 2 || fingers.Any(f => !bodyOf.TryGetValue(f.gameObject, out var fb) || fb.rb == null || fb.rb == clawBody.rb)) continue;
                var sim = new SimClaw {
                    claw = claw, body = clawBody.rb, target = claw.Opening, motor = claw.Driver(),
                    partToBody = clawBody.startInverse * claw.transform.localToWorldMatrix,
                };
                sim.perMotorDegree = claw.OpeningPerMotorDegree(sim.motor);
                // what a finger's body is at each opening (its pose in the part now, and its body's start pose)
                var restPoses = new Dictionary<Transform, (Vector3 position, Quaternion rotation)>();
                claw.PoseAt(claw.Opening, restPoses);
                foreach (var finger in fingers) {
                    var rb = bodyOf[finger.gameObject].rb;
                    // It touches with its pad: one hull round the whole finger slanted inward toward the tip and squeezed a
                    // pin out forward.
                    foreach (var old in rb.GetComponentsInChildren<Collider>()) DestroyImmediate(old);
                    var side = claw.Sides.First(d => d.finger == finger);
                    var (padCenter, padSize) = ClawMotion.PadBox(side, claw.ZSign);
                    var padObject = new GameObject("Pad") { layer = Layer };
                    padObject.transform.SetParent(rb.transform, false);
                    padObject.transform.SetPositionAndRotation(finger.position, finger.rotation);
                    var pad = padObject.AddComponent<BoxCollider>();
                    pad.center = padCenter;
                    pad.size = padSize;
                    pad.contactOffset = 0.02f;
                    pad.sharedMaterial = Material(1f);   // rubber
                    rb.ResetInertiaTensor();
                    var rest = restPoses[finger];
                    var restInverse = Matrix4x4.TRS(rest.position, rest.rotation, Vector3.one).inverse;
                    var bodyStart = Matrix4x4.TRS(rb.position, rb.rotation, Vector3.one);
                    var relative = FingerBodyAt(sim, restInverse, bodyStart, finger, claw.Opening, restPoses);
                    var joint = rb.gameObject.AddComponent<ConfigurableJoint>();
                    joint.connectedBody = sim.body;
                    joint.autoConfigureConnectedAnchor = false;
                    joint.anchor = Vector3.zero;
                    joint.connectedAnchor = relative.GetColumn(3);
                    joint.axis = Vector3.right;
                    joint.secondaryAxis = Vector3.up;
                    joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Free;
                    joint.angularXMotion = joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Free;
                    var force = ClawSqueeze * 39.37f;   // N -> kg in/s²
                    var drive = new JointDrive { positionSpring = force / 0.04f, positionDamper = 2f * Mathf.Sqrt(force / 0.04f * rb.mass), maximumForce = force };
                    joint.xDrive = joint.yDrive = joint.zDrive = drive;
                    joint.rotationDriveMode = RotationDriveMode.Slerp;
                    joint.slerpDrive = new JointDrive { positionSpring = force * 40f, positionDamper = force * 0.4f, maximumForce = force * 2f };
                    joint.enableCollision = false;
                    rb.solverIterations = 30;
                    sim.fingers.Add((rb, joint, finger, restInverse, bodyStart, relative.rotation));
                    // nothing of the claw's own collides with its fingers (the pads meet when it's shut)
                    foreach (var a in rb.GetComponentsInChildren<Collider>())
                        foreach (var b in sim.body.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(a, b, true);
                }
                foreach (var a in sim.fingers[0].rb.GetComponentsInChildren<Collider>())
                    foreach (var b in sim.fingers[1].rb.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(a, b, true);
                // the sectors', links' and 12T's copies, drawn from the opening the fingers are at
                foreach (var piece in claw.Pieces.Where(p => !claw.IsFinger(p))) {
                    var renderer = piece.GetComponent<Renderer>();
                    var copy = sourceOf.FirstOrDefault(kv => kv.Value == renderer).Key;
                    if (copy != null) sim.drawn.Add((piece, copy.transform));
                }
                var poses = new Dictionary<Transform, (Vector3 position, Quaternion rotation)>();
                for (var t = claw.Closed; t <= ClawMotion.MostOpen + 0.01f; t += 0.5f) {
                    poses.Clear();
                    if (!claw.PoseAt(t, poses)) continue;
                    var a = FingerBodyAt(sim, sim.fingers[0].restInverse, sim.fingers[0].bodyStart, fingers[0], t, poses).GetColumn(3);
                    var b = FingerBodyAt(sim, sim.fingers[1].restInverse, sim.fingers[1].bodyStart, fingers[1], t, poses).GetColumn(3);
                    sim.table.Add((t, a, b));
                }
                claws.Add(sim);
            }
        }

        // A finger body's pose in its claw body's space at an opening: the finger moved from where it was as the run began
        // (rest) to its pose at t, in the part, carried into the claw body's space.
        private static Matrix4x4 FingerBodyAt(SimClaw sim, Matrix4x4 restInverse, Matrix4x4 bodyStart, Transform finger, float t, Dictionary<Transform, (Vector3 position, Quaternion rotation)> poses) {
            var pose = poses[finger];
            var partToWorldStart = sim.claw.transform.localToWorldMatrix;
            return sim.partToBody * Matrix4x4.TRS(pose.position, pose.rotation, Vector3.one) * restInverse * partToWorldStart.inverse * bodyStart;
        }

        private readonly Dictionary<Transform, (Vector3 position, Quaternion rotation)> clawPoses = new();

        private void RunClaws(float dt) {
            foreach (var sim in claws) {
                if (sim.body == null) continue;
                var motor = sim.motor;
                if (motor != null) {
                    // (its command: keys, the Devices panel, robot code; Level is the build's and can be left over)
                    sim.target = Mathf.Clamp(sim.target + motor.Command * motor.Rpm * 6f * dt * sim.perMotorDegree, sim.claw.Closed, ClawMotion.MostOpen);
                }
                clawPoses.Clear();
                if (!sim.claw.PoseAt(sim.target, clawPoses)) continue;
                foreach (var (rb, joint, finger, restInverse, bodyStart, startRelative) in sim.fingers) {
                    var want = FingerBodyAt(sim, restInverse, bodyStart, finger, sim.target, clawPoses);
                    joint.connectedAnchor = want.GetColumn(3);
                    joint.targetRotation = JointTarget(want.rotation, startRelative);
                    rb.WakeUp();
                }
                // what the sectors, links and 12T show: the opening whose finger places are nearest the fingers' now
                var inverse = sim.body.transform.worldToLocalMatrix;
                var a = inverse.MultiplyPoint3x4(sim.fingers[0].rb.position);
                var b = inverse.MultiplyPoint3x4(sim.fingers[1].rb.position);
                var best = sim.target;
                var bestDistance = float.MaxValue;
                foreach (var (t, ta, tb) in sim.table) {
                    var d = (ta - a).sqrMagnitude + (tb - b).sqrMagnitude;
                    if (d < bestDistance) { bestDistance = d; best = t; }
                }
                sim.shown = best;
                clawPoses.Clear();
                if (!sim.claw.PoseAt(best, clawPoses)) continue;
                foreach (var (piece, copy) in sim.drawn) {
                    if (copy == null || !clawPoses.TryGetValue(piece, out var pose)) continue;
                    var m = sim.partToBody * Matrix4x4.TRS(pose.position, pose.rotation, Vector3.one);
                    copy.localPosition = m.GetColumn(3);
                    copy.localRotation = m.rotation;
                }
            }
        }

        // A ConfigurableJoint's target rotation for a body pose relative to its connected body (its joint frame is the
        // body's: axis x, secondary y), from the relative pose it had when the joint was made.
        private static Quaternion JointTarget(Quaternion wantRelative, Quaternion startRelative) => Quaternion.Inverse(wantRelative) * startRelative;
    }
}
