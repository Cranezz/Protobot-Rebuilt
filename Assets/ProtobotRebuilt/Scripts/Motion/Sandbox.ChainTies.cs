using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 188, issue #27): a part zip-tied to a chain rides the chain. Teams lift a stage or carriage this way: a
    // chain loop runs up the tower round a driven sprocket and an idler, and a zip tie (or a screw through a link) holds
    // the stage to one link, so running the chain carries the stage up and down. Chains aren't bodies in the sandbox
    // (their links are drawn riding on their frame), so the tie had nothing to hold: the stage fell off and the tie,
    // stretched from the falling stage to where the link had been, was too long to draw.
    //
    // Here a tied body is coupled to the chain's sprocket shaft as a rack is to its gear: a joint between the shaft and
    // the body, locked along the chain's straight run, at the point where the shaft's surface moves as fast as the chain
    // (its inches of chain per radian from the axle), moved there afresh each step with what has slipped put back (as the
    // gears' joints, GearLink). The physics solves it with everything else: the motor lifts the stage, a stage on its
    // hard stop stalls the motor, its weight pulls a coasting chain back down. A second joint keeps the tied point on the
    // chain's line (a zip tie's play, 0.1"), free along it. The chain's links are run from where the stage is, so they
    // and the tie stay together.
    public partial class Sandbox {
        private class ChainTie {
            public SimChain sim;
            public Rigidbody body, rotor, frame;
            public ConfigurableJoint coupling, line;
            public Vector3 alongInFrame;   // the chain's run there, in the frame's space (the way the phase grows)
            public Vector3 axisLocal, centerLocal;   // the sprocket shaft's line, in its body
            public Vector3 tiedLocal;      // the tied point, in the tied body
            public Vector3 tiedStartInFrame;
            public Quaternion lastTurn;
            public float turned;           // radians the shaft has turned in its frame since the start
            public float s, z;             // where on the loop (inches along it, at the build's phase) and off the chain's plane
            public float ipr;              // inches the chain runs (the way its phase grows) per radian the shaft turns about its axis
            public float cap = -1f;        // V2 (build 189): the most the chain pushes it (N in sim units; 0 = locked, -1 = not worked out yet)
        }

        private readonly List<ChainTie> chainTies = new();

        /// <summary>The chain ties the last run made (tests): the chain, the tied part and its inches of chain per radian.</summary>
        public static readonly List<(GameObject chain, GameObject part, float k)> ChainTies = new();

        private const float ChainTiePlay = 0.1f;
        internal static bool ChainTieCapOff;   // tests (build 189): the coupling locked with no cap, as before
        internal static bool ChainSlipKept;    // tests (build 201): every inch of slip kept, as before
        internal static float ChainTieMargin = 1.5f;   // the cap: this many times what the motors push the chain at stall

        // V2 (build 189): a chain tie pushes its stage no harder than the motors turning its chain can: locked, a stage
        // held by a tight rope or a hard stop had the stage, the rope's springy wall and the light sprocket shaft in a
        // stiff loop of unlimited force, which shook a player's chain + rope cascade apart (bodies at 80-300 in/s, the
        // robot walking over the floor, its ropes "breaking"). As a drive capped at that force it stalls like a motor.
        private void CapChainTie(ChainTie tie) {
            tie.cap = 0f;
            if (ChainTieCapOff || tie.coupling == null || tie.ipr <= 1e-5f) return;
            foreach (var train in trains) {
                var at = train.rotors.FindIndex(r => r.rb == tie.rotor);
                if (at < 0) continue;
                var most = 0f;
                foreach (var (motor, k) in train.motors) if (motor != null) most += Mathf.Abs(k) * motor.StallTorque * NewtonMeter;
                var kr = Mathf.Abs(train.rotors[at].k);
                if (most <= 0f || kr <= 1e-6f) return;
                tie.cap = ChainTieMargin * most / kr / tie.ipr;
                var light = Mathf.Min(tie.rotor.mass, tie.body.mass);
                var spring = tie.cap / 0.02f;   // (the whole push at 0.02" behind)
                tie.coupling.xMotion = ConfigurableJointMotion.Free;
                tie.coupling.xDrive = new JointDrive { positionSpring = spring, positionDamper = 2f * Mathf.Sqrt(spring * light), maximumForce = tie.cap };
                tie.coupling.targetPosition = Vector3.zero;
                return;
            }
        }

        /// <summary>V2 (build 189): each chain tie's push cap in lbf (0: locked; tests).</summary>
        public static string ChainTieCaps() =>
            instance == null ? "" : string.Join(", ", instance.chainTies.Select(t => (t.cap / (4.448f * Newton)).ToString("F1")));

        /// <summary>(tests) each chain tie now: its body, how far it has moved along the chain, the shaft's turn as chain,
        /// the joints' forces.</summary>
        public static string ChainTiesText() => instance == null ? "" : string.Join("\n", instance.chainTies.Select(t => {
            var moved = t.body != null && t.frame != null ? Vector3.Dot(t.frame.transform.InverseTransformPoint(t.body.transform.TransformPoint(t.tiedLocal)) - t.tiedStartInFrame, t.alongInFrame.normalized) : 0f;
            return "tie body " + (t.body != null ? t.body.mass.ToString("F3") : "-") + " moved " + moved.ToString("F2") + " chain " + (t.turned * t.ipr).ToString("F2")
                + " coupling " + (t.coupling != null ? t.coupling.currentForce.ToString("F0") + " axis " + t.rotor.transform.TransformDirection(t.coupling.axis).ToString("F2") + " at " + t.rotor.transform.TransformPoint(t.coupling.anchor).ToString("F2") + " sep " + (t.rotor.transform.TransformPoint(t.coupling.anchor) - t.body.transform.TransformPoint(t.coupling.connectedAnchor)).ToString("F3") : "none") + " line " + (t.line != null ? t.line.currentForce.magnitude.ToString("F1") : "-")
                + " phase " + t.sim.phase.ToString("F2") + " ipr " + t.ipr.ToString("F3") + "/" + t.sim.inchesPerRadian.ToString("F3");
        }));

        // The distance along a chain's loop (inches, its own path) nearest a point in the chain's space.
        private static float NearestAlong(ChainPath path, Vector2 p) {
            if (path == null || !path.Valid || path.length <= 0f) return 0f;
            var best = 0f;
            var bestD = float.MaxValue;
            const int Samples = 720;
            for (var i = 0; i < Samples; i++) {
                var s = path.length * i / Samples;
                var d = (path.At(s) - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = s; }
            }
            var step = path.length / Samples;
            for (var k = 0; k < 4; k++) {
                step /= 4f;
                for (var j = -4; j <= 4; j++) {
                    var s = best + j * step;
                    var d = (path.At(s) - p).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = s; }
                }
            }
            return best;
        }

        // The straight run of the chain nearest a point (chain space): its way, as the phase grows. (A tie near a sprocket
        // is carried along the run it goes onto: a lift's stage slides along the run, not round the sprocket.)
        private static Vector2 RunNear(ChainPath path, Vector2 p, float s) {
            var best = float.MaxValue;
            var way = Vector2.zero;
            if (path.spanFrom != null)
                for (var i = 0; i < path.spanFrom.Length && i < path.spanTo.Length; i++) {
                    var a = path.spanFrom[i];
                    var b = path.spanTo[i];
                    var ab = b - a;
                    if (ab.sqrMagnitude < 0.25f) continue;
                    var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    var d = (a + ab * t - p).sqrMagnitude;
                    if (d < best) { best = d; way = ab.normalized; }
                }
            var here = path.At(s + 0.05f) - path.At(s - 0.05f);
            if (way == Vector2.zero) return here.normalized;
            return Vector2.Dot(way, here) < 0f ? -way : way;   // (as the loop runs)
        }

        // Which way the chain runs (its phase growing) when the shaft turns about `axis`: read where the chain wraps the
        // shaft's sprocket (the loop's point nearest the axle), from the turn of that point about the axle against the
        // loop's way there. Times the chain's inches per radian.
        private static float RunPerRadian(ChainLoop chain, ChainPath path, Vector3 axle, Vector3 axis, float perRadian) {
            axis = axis.normalized;
            var bestS = 0f;
            var best = float.MaxValue;
            for (var i = 0; i < 360; i++) {
                var s = path.length * i / 360f;
                var at = path.At(s);
                var w = chain.transform.TransformPoint(new Vector3(at.x, at.y, 0f));
                var d = Vector3.ProjectOnPlane(w - axle, axis).magnitude;
                if (d < best) { best = d; bestS = s; }
            }
            var p = path.At(bestS);
            var world = chain.transform.TransformPoint(new Vector3(p.x, p.y, 0f));
            var r = Vector3.ProjectOnPlane(world - axle, axis);
            var t2 = path.At(bestS + 0.05f) - path.At(bestS - 0.05f);
            var t = chain.transform.TransformDirection(new Vector3(t2.x, t2.y, 0f));
            var sign = Vector3.Dot(Vector3.Cross(axis, r), t) >= 0f ? 1f : -1f;
            return sign * perRadian;
        }

        // The zip ties on a chain: (the post on the chain, the post on the other part) for each.
        private static IEnumerable<(BandPost onChain, BandPost other)> TiesOn(ChainLoop chain) {
            foreach (var tie in ZipTie.All) {
                if (tie == null || !tie.gameObject.activeInHierarchy || tie.gameObject.IsDeleted()) continue;
                foreach (var (a, b, _, _) in tie.Pairs()) {
                    if (a.part == chain.gameObject && b.part != null && b.part != chain.gameObject) yield return (a, b);
                    else if (b.part == chain.gameObject && a.part != null && a.part != chain.gameObject) yield return (b, a);
                }
            }
        }

        /// <summary>Joins what's zip-tied to a chain (made by MakeChain) to the chain's sprocket shaft.</summary>
        private List<(Rigidbody rb, Rigidbody frame, Vector3 alongLocal, float ipr)> TieToChain(ChainLoop chain, Vector3 axleWorld) {
            var riders = new List<(Rigidbody rb, Rigidbody frame, Vector3 alongLocal, float ipr)>();
            var sim = chains.FirstOrDefault(c => c.chain == chain);
            var path = chain != null ? chain.Path : null;
            if (sim == null || sim.frame == null || path == null || !path.Valid) return riders;
            foreach (var (onChain, other) in TiesOn(chain)) {
                if (!bodyOf.TryGetValue(other.part, out var tied) || tied.rb == null || tied.rb.isKinematic) continue;
                if (tied.rb == sim.frame || tied.rb == sim.rotor) continue;   // tied to what the chain runs on: nothing to carry
                if (chainTies.Any(t => t.sim == sim && t.body == tied.rb)) continue;
                var point = onChain.Center;
                var local = chain.transform.InverseTransformPoint(point);
                var s = NearestAlong(path, new Vector2(local.x, local.y));
                var run = RunNear(path, new Vector2(local.x, local.y), s);
                if (run == Vector2.zero) continue;
                var along = chain.transform.TransformDirection(new Vector3(run.x, run.y, 0f)).normalized;
                var tie = new ChainTie {
                    sim = sim, body = tied.rb, rotor = sim.rotor, frame = sim.frame, s = s, z = local.z,
                    alongInFrame = sim.frame.transform.InverseTransformDirection(along),
                    tiedLocal = tied.rb.transform.InverseTransformPoint(point),
                    tiedStartInFrame = sim.frame.transform.InverseTransformPoint(point),
                };
                // It rides on the chain round past its sprockets: their shapes (hulls, fuller than the teeth) don't
                // catch it (a stage tied beside the bottom sprocket stuck on it after 0.6")
                foreach (var (sprocket, _) in chain.Sprockets())
                    if (sprocket != null && bodyOf.TryGetValue(sprocket, out var sprocketBody) && sprocketBody.rb != tied.rb)
                        IgnoreBetween(sprocketBody.rb, tied.rb);
                // On its line: free along the run, 0.1" of play across it.
                var line = tied.rb.gameObject.AddComponent<ConfigurableJoint>();
                line.connectedBody = sim.frame;
                line.autoConfigureConnectedAnchor = false;
                line.anchor = tie.tiedLocal;
                line.connectedAnchor = tie.tiedStartInFrame;
                line.axis = tied.rb.transform.InverseTransformDirection(along);
                line.secondaryAxis = tied.rb.transform.InverseTransformDirection(Perpendicular(along));
                line.xMotion = ConfigurableJointMotion.Free;
                line.yMotion = line.zMotion = ConfigurableJointMotion.Limited;
                line.angularXMotion = line.angularYMotion = line.angularZMotion = ConfigurableJointMotion.Free;
                line.linearLimit = new SoftJointLimit { limit = ChainTiePlay, contactDistance = 0.05f };
                line.enableCollision = true;
                line.enablePreprocessing = false;
                tie.line = line;
                // Coupled to the chain's sprocket shaft (a chain that can't run (jammed) just holds it).
                // (one coupling per tied body: a stage tied to the chains on both sides is driven by one of them; two
                // locks to two shafts that the solver can't keep exactly in step held the stage still)
                var coupled = chainTies.Any(t => t.body == tied.rb && t.coupling != null);
                if (coupled) line.xMotion = ConfigurableJointMotion.Free;
                else if (sim.rotor != null && Mathf.Abs(sim.inchesPerRadian) > 1e-5f) {
                    tie.axisLocal = sim.axisLocal;
                    tie.ipr = RunPerRadian(chain, path, axleWorld, sim.rotor.transform.TransformDirection(sim.axisLocal), Mathf.Abs(sim.inchesPerRadian));
                    tie.centerLocal = sim.rotor.transform.InverseTransformPoint(axleWorld);
                    tie.lastTurn = RelTo(sim.rotor, sim.frame);
                    var coupling = sim.rotor.gameObject.AddComponent<ConfigurableJoint>();
                    coupling.connectedBody = tied.rb;
                    coupling.autoConfigureConnectedAnchor = false;
                    coupling.enableCollision = true;
                    coupling.xMotion = ConfigurableJointMotion.Locked;
                    coupling.yMotion = coupling.zMotion = ConfigurableJointMotion.Free;
                    coupling.angularXMotion = coupling.angularYMotion = coupling.angularZMotion = ConfigurableJointMotion.Free;
                    coupling.projectionMode = JointProjectionMode.None;
                    tie.coupling = coupling;
                    riders.Add((tied.rb, sim.frame, tie.alongInFrame, tie.ipr));
                    foreach (var rb in new[] { sim.rotor, tied.rb }) {
                        rb.solverIterations = Mathf.Max(rb.solverIterations, GearIterations);
                        rb.solverVelocityIterations = Mathf.Max(rb.solverVelocityIterations, GearVelocityIterations);
                    }
                }
                else {
                    // held where it is along the run too
                    line.xMotion = ConfigurableJointMotion.Limited;
                }
                chainTies.Add(tie);
                ChainTies.Add((chain.gameObject, other.part, sim.inchesPerRadian));
            }
            MoveChainTies();
            return riders;
        }

        // Each step: each coupling moved to where the shaft's surface runs with the chain, the slip put back; the chain's
        // links run from where the tied body is.
        private void MoveChainTies() {
            foreach (var tie in chainTies) {
                if (tie.body == null || tie.frame == null) continue;
                var along = tie.frame.transform.TransformDirection(tie.alongInFrame).normalized;
                var tiedNow = tie.body.transform.TransformPoint(tie.tiedLocal);
                var moved = Vector3.Dot(tie.frame.transform.InverseTransformPoint(tiedNow) - tie.tiedStartInFrame, tie.alongInFrame.normalized);
                if (tie.coupling != null && tie.rotor != null) {
                    tie.turned += Turned(tie.rotor, tie.frame, tie.axisLocal, ref tie.lastTurn);
                    var ipr = tie.ipr;
                    var axis = tie.rotor.transform.TransformDirection(tie.axisLocal).normalized;
                    var center = tie.rotor.transform.TransformPoint(tie.centerLocal);
                    // on the line through the tied point where the shaft's turn moves at the chain's speed along the run
                    // (every point at ipr from the axle, square to the run, moves so): the push goes in where the
                    // tie is (from the axle's point it twisted the stage and wedged it in its slide)
                    var across = Vector3.Cross(along, axis);
                    var point = tiedNow + across * (ipr - Vector3.Dot(tiedNow - center, across));
                    // V2 (build 201, #39): chain run past the stage (slipping at a hard stop) beyond the 0.5" counted is
                    // forgotten: kept, a lift held up against its top for 10 s owed 256" of chain, and the way down did
                    // nothing until the motor had run all of it back
                    var behind = tie.turned * ipr - moved;
                    var kept = Mathf.Clamp(behind, -0.5f, 0.5f);
                    if (behind != kept && Mathf.Abs(ipr) > 1e-6f && !ChainSlipKept) tie.turned -= (behind - kept) / ipr;
                    var slip = kept * SlipGain;   // how far the body is behind
                    tie.coupling.axis = tie.rotor.transform.InverseTransformDirection(along);
                    tie.coupling.secondaryAxis = tie.rotor.transform.InverseTransformDirection(Perpendicular(along));
                    tie.coupling.anchor = tie.rotor.transform.InverseTransformPoint(point);
                    tie.coupling.connectedAnchor = tie.body.transform.InverseTransformPoint(point - along * slip);
                }
                // the links follow the tied body (a chain whose shaft isn't simulated, or that slips, still meets its tie)
                if (tie.sim.chain != null && tie == chainTies.First(t => t.sim == tie.sim))
                    tie.sim.phase = tie.sim.chain.phase + moved;
            }
        }

        private readonly Dictionary<(ChainLoop, Vector3), float> chainPointCache = new();

        /// <summary>V2 (build 188): where a point of a chain (as built) is now in the simulation: carried along the loop as
        /// the chain runs, on the frame its sprockets turn in. False when the chain isn't simulated.</summary>
        public static bool ChainPoint(GameObject chainPart, Vector3 built, out Vector3 now) {
            now = built;
            if (instance == null || chainPart == null) return false;
            var sim = instance.chains.FirstOrDefault(c => c.chain != null && c.chain.gameObject == chainPart);
            if (sim == null || sim.holder == null) return false;
            var path = sim.chain.Path;
            if (path == null || !path.Valid) return false;
            var local = sim.chain.transform.InverseTransformPoint(built);
            if (!instance.chainPointCache.TryGetValue((sim.chain, built), out var s)) {
                s = NearestAlong(path, new Vector2(local.x, local.y));
                instance.chainPointCache[(sim.chain, built)] = s;
            }
            var at = path.At(s + sim.phase - sim.chain.phase);
            now = sim.holder.TransformPoint(new Vector3(at.x, at.y, local.z));
            return true;
        }
    }
}
