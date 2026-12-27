using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 215): an open chain round a motor's sprocket with both its ends on one stage (a chain lift). It was two runs,
    // each held by two walls (Sandbox.Strings.cs): one at the sprocket's rim, one at the stage, each moved on by half of what
    // the run was out. Nothing made the two pull alike: a stage driven onto its bottom stop was pushed into it harder every
    // step (2400 lbf from a 25 lbf motor) until the lift flew apart, and rubber bands lifting with 5 lbf crept a stage up
    // against motors stalled at 39 lbf, for good.
    // Here the sprocket's shaft drives the stage by one joint, as a zip-tied stage's does (Sandbox.ChainTies.cs): at the point
    // where the shaft's surface moves with the chain, along the way the chain pulls, no harder than its motors can. The walls
    // stay slack. Loose chain is felt: neither run pulls while both have slack.
    public partial class Sandbox {
        private class ChainRun {
            public SimString a, b;   // the runs either side of the sprocket
            public Rigidbody body, rotor;
            public ConfigurableJoint joint;
            public float cap, spring;   // the most it pulls (N in sim units), and its push per inch behind
            public float damper, force;   // force: what it pulled in the last step (+: run a, -: run b)
            public float behind, perTurn;   // as the last step was set up: how far behind the stage was, and its inches per radian
            public Vector3 alongInFrame, axisInRotor;
            public bool pulling;
            public Quaternion? was;   // the shaft against its frame at the last step (RunTurned)
        }

        private readonly List<ChainRun> chainRuns = new();
        internal static bool ChainRunsOff;   // tests: the walls, as before
        internal static float ChainRunMargin = 1.5f;   // the cap: this many times what the motors pull the chain at stall

        /// <summary>(tests) How many open chains drive their stage by a joint in the last run.</summary>
        public static int ChainRunCount => instance != null ? instance.chainRuns.Count : 0;

        private void CoupleRuns() {
            chainRuns.Clear();
            if (ChainRunsOff) return;
            foreach (var a in strings.Where(s => s.sub && s.partner != null).ToList()) {
                var b = a.partner;
                if (chainRuns.Any(r => r.a == b || r.b == b)) continue;
                if (a.moving.Count != 1 || b.moving.Count != 1 || a.spoolBody == null || a.spoolBody != b.spoolBody || a.frame != b.frame || a.frame == null) continue;
                if (a.moving[0].joint == null || b.moving[0].joint == null || !a.moving[0].joint.TryGetComponent(out Rigidbody body)
                    || b.moving[0].joint.gameObject != body.gameObject || body == a.spoolBody) continue;
                var cap = ChainRunMargin * DrumPull(a);
                if (cap <= 0f) continue;
                var joint = a.spoolBody.gameObject.AddComponent<ConfigurableJoint>();
                joint.connectedBody = body;
                joint.autoConfigureConnectedAnchor = false;
                joint.enableCollision = true;
                joint.enablePreprocessing = false;
                joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Free;
                joint.angularXMotion = joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Free;
                joint.projectionMode = JointProjectionMode.None;
                foreach (var rb in new[] { a.spoolBody, body }) {
                    rb.solverIterations = Mathf.Max(rb.solverIterations, GearIterations);
                    rb.solverVelocityIterations = Mathf.Max(rb.solverVelocityIterations, GearVelocityIterations);
                }
                foreach (var st in new[] { a, b }) {   // their walls let go
                    foreach (var m in st.moving) m.joint.linearLimit = new SoftJointLimit { limit = 1000f };
                    if (st.spoolJoint != null) st.spoolJoint.linearLimit = new SoftJointLimit { limit = 1000f };
                }
                chainRuns.Add(new ChainRun { a = a, b = b, body = body, rotor = a.spoolBody, joint = joint, cap = cap, spring = cap / 0.02f });   // (the whole pull at 0.02" behind)
            }
        }

        // The speed a train's motors show (the panel, get_position). Pushing a chain's stage against its stop, the solver leaves the
        // shaft a speed it doesn't turn by: 13 rpm backwards while it stood still, 2 turns off after 9 s. Its real turn since the
        // last step then. (From the vector part: ToAngleAxis goes through acos, too coarse for one step's turn.)
        private float RunTurned(Train train, float speed, float dt) {
            foreach (var run in chainRuns) {
                if (run.joint == null) continue;
                foreach (var (rb, frame, axisLocal, _, k) in train.rotors) {
                    if (rb == null || rb != run.rotor || Mathf.Abs(k) < 1e-6f) continue;
                    var now = (frame != null ? Quaternion.Inverse(frame.rotation) : Quaternion.identity) * rb.rotation;
                    var was = run.was;
                    run.was = now;
                    if (was == null) return speed;
                    var q = Quaternion.Inverse(was.Value) * now;
                    var half = q.x * axisLocal.x + q.y * axisLocal.y + q.z * axisLocal.z;
                    return 2f * Mathf.Asin(Mathf.Clamp(q.w < 0f ? -half : half, -1f, 1f)) / (dt * k);
                }
            }
            return speed;
        }

        private ChainRun RunOf(SimString st) {
            foreach (var run in chainRuns) if (run.a == st || run.b == st) return run;
            return null;
        }

        // A coupled run's pull now (N in sim units): the tight side's; the other side reads nothing.
        private static float RunPull(ChainRun run, SimString st) => Mathf.Max(0f, st == run.a ? run.force : -run.force);

        // What each joint pulled in the last step, from its spring and damper as the step left them (a joint's currentForce
        // leaves its drives out). Before anything moves its anchors.
        private void RunForces() {
            foreach (var run in chainRuns) {
                run.force = 0f;
                if (run.joint == null || !run.pulling || run.body == null || run.rotor == null) continue;
                // (from the speeds along the chain, not the anchors: they stand up to a lift's height from the axle, and the
                // shaft's turn in one step swings them 0.015" along, 45 lbf of stretch that isn't there)
                var along = run.a.frame.transform.TransformDirection(run.alongInFrame);
                var at = run.a.moving[0].joint != null ? run.a.moving[0].joint.transform.TransformPoint(run.a.moving[0].anchorLocal) : run.body.worldCenterOfMass;
                var axle = run.a.world.Count > run.a.spool ? run.a.world[run.a.spool].center : run.rotor.worldCenterOfMass;
                var chain = Vector3.Dot(run.rotor.angularVelocity, run.rotor.transform.TransformDirection(run.axisInRotor)) * run.perTurn + Vector3.Dot(run.rotor.GetPointVelocity(axle), along);
                var apart = chain - Vector3.Dot(run.body.GetPointVelocity(at), along);
                run.force = Mathf.Clamp(run.spring * (run.behind + apart * Time.fixedDeltaTime) + run.damper * apart, -run.cap, run.cap);
            }
        }

        // Each step, from a run's own geometry (StringStop): leaves / toward = its span at the sprocket, grad = how the stage
        // lengthens it. Either run gives the same joint: the first one sets it.
        private void MoveRun(ChainRun run, SimString st, Vector3 leaves, Vector3 toward, Vector3 grad) {
            if (st != run.a || run.joint == null || run.body == null || run.rotor == null || grad.sqrMagnitude < 0.04f || (leaves - toward).sqrMagnitude < 1e-8f) return;
            var along = -grad.normalized;   // the way winding this run on moves the stage
            var axis = st.world[st.spool].axis.normalized;
            var center = st.world[st.spool].center;
            var winds = Vector3.Dot(Vector3.Cross(axis, leaves - center), leaves - toward) > 0f ? 1f : -1f;
            var perTurn = winds * st.spoolRadius / grad.magnitude;   // inches the stage goes along per radian of the shaft about its axis
            var tied = run.a.moving[0].joint.transform.TransformPoint(run.a.moving[0].anchorLocal);
            var across = Vector3.Cross(along, axis);
            if (across.sqrMagnitude < 0.25f) return;   // (a chain turned out of its sprocket's plane: the last place stays)
            across.Normalize();
            var point = tied + across * (perTurn - Vector3.Dot(tied - center, across));
            // how far the stage is behind the chain: the tight run's stretch
            float sa = run.a.slack, sb = run.b.slack;
            var behind = sa < sb ? Mathf.Max(0f, -sa) : -Mathf.Max(0f, -sb);
            behind = Mathf.Clamp(behind, -0.5f, 0.5f);
            run.pulling = Mathf.Min(sa, sb) < 0.01f;
            run.behind = behind;
            run.perTurn = perTurn;
            run.alongInFrame = run.a.frame.transform.InverseTransformDirection(along);
            run.axisInRotor = run.rotor.transform.InverseTransformDirection(axis);
            run.joint.axis = run.rotor.transform.InverseTransformDirection(along);
            run.joint.secondaryAxis = run.rotor.transform.InverseTransformDirection(Perpendicular(along));
            run.joint.anchor = run.rotor.transform.InverseTransformPoint(point);
            run.joint.connectedAnchor = run.body.transform.InverseTransformPoint(point - along * behind);
            run.damper = 2f * Mathf.Sqrt(run.spring * Mathf.Min(run.rotor.mass, run.body.mass));
            run.joint.xDrive = new JointDrive { positionSpring = run.spring, positionDamper = run.damper, maximumForce = run.pulling ? run.cap : 0f };
            run.joint.targetPosition = Vector3.zero;
        }
    }
}
