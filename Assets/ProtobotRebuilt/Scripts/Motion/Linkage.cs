using System.Collections.Generic;
using System.Linq;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Motion {
    // V2: joints and grounded parts in the build, like SolidWorks' mates. A screw fastens what it goes through
    // (as before) unless it's made a joint (right-click): then the parts on it turn about it. The screw stays with
    // the part it's threaded into (its nut). Parts screwed together tight are one body; bodies on a joint are
    // linked by a pin (the screw's axis). Moving one body drags the others along: each turns about its pin as
    // little as it can (the way of least resistance). A grounded part (right-click > Ground) doesn't move at all;
    // a body pinned to it can't be moved, only turned about its joint (a move becomes the turn that gets closest).
    // Grounding and joints are kept in the parts' saved state ("ground:1", "joint:1"); the sandbox ignores grounding.
    public static class Linkage {
        public static bool IsJoint(GameObject screw) => screw != null && screw.GetComponent<Screw>() != null && Dynamics.Token(screw, "joint") == "1";
        public static bool IsGrounded(GameObject part) => part != null && Dynamics.Token(part, "ground") == "1";

        /// <summary>The parts a screw is threaded into (nuts, threaded holes).</summary>
        public static List<GameObject> Threaded(GameObject screw) {
            if (screw == null || !screw.TryGetComponent(out Screw s) || s.holeDetector == null) return new List<GameObject>();
            return s.holeDetector.holes.Where(h => h != null && s.holeDetector.IsTargetHole(h) && h.holeData != null && h.holeData.part != null)
                    .Select(h => h.holeData.part).Distinct().ToList();
        }

        /// <summary>A joint screw held only by a nut stays with the part under its head (the screw and nut alone
        /// would be a loose pin between the parts); null when it's threaded into a part (it stays with that).</summary>
        public static GameObject HeadPart(GameObject screw) {
            if (screw == null || !screw.TryGetComponent(out Screw s) || s.holeDetector == null) return null;
            var threaded = Threaded(screw);
            if (threaded.Any(t => !(t.TryGetComponent(out SavedObject saved) && saved.id != null && saved.id.StartsWith("NUT")))) return null;
            foreach (var hole in s.holeDetector.GetOrderedHoles())
                if (hole != null && hole.holeData != null && hole.holeData.part != null && !threaded.Contains(hole.holeData.part))
                    return hole.holeData.part;
            return null;
        }

        /// <summary>V2: a part and the piece of it that turns on a pin (a hinge's top leaf, a universal joint's far
        /// yoke): linked in GroupManager so the whole thing moves together, but a joint for everything that turns.</summary>
        public static bool IsPivotLink(GameObject part, GameObject piece) =>
            (part.TryGetComponent(out HingePart hinge) && hinge.Leaf != null && hinge.Leaf.gameObject == piece)
            || (part.TryGetComponent(out UniversalJoint uj) && uj.Yoke != null && uj.Yoke.gameObject == piece);

        /// <summary>Whether fastening goes from <paramref name="a"/> to its neighbour <paramref name="b"/> (not across a joint).</summary>
        public static bool Fastens(GameObject a, GameObject b) {
            // A chain doesn't fasten its sprockets together: it turns them.
            if (a.GetComponent<ChainLoop>() != null || b.GetComponent<ChainLoop>() != null) return false;
            if (SpinsOn(a, b) || SpinsOn(b, a)) return false;
            if (IsPivotLink(a, b) || IsPivotLink(b, a)) return false;   // V2: a hinge's leaf, a universal joint's far yoke
            if (CadImport.CadHold.IsKept(a, b)) return false;   // V2 (CAD import): an added axle moves with its parts, doesn't fasten them
            if (CadImport.CadHold.IsPinned(a, b)) return false;   // V2 (build 139): a pivot without a screw is a joint (a DR4B's four-bar corners)
            if (IsJoint(a)) return Threaded(a).Contains(b) || HeadPart(a) == b;
            if (IsJoint(b)) return Threaded(b).Contains(a) || HeadPart(b) == a;
            return true;
        }

        // V2: a screw through a wheel's, gear's or sprocket's middle hole is its axle: the round insert (bearing
        // insert) there lets it spin, as teams build screw joints. The screw stays tight with everything else it goes
        // through (channels, nuts, spacers); what's screwed to the wheel through its other holes (a gear) turns with
        // it. No joint setting is needed. Worked out per pair, kept until the build changes.
        private static readonly Dictionary<(int, int), bool> spins = new();
        private static long spinsVersion = -1;

        /// <summary>Whether <paramref name="part"/> spins on <paramref name="screw"/> (the screw goes through its
        /// middle hole, along its axle).</summary>
        public static bool SpinsOn(GameObject screw, GameObject part) {
            if (screw == null || part == null || screw.GetComponent<Screw>() == null || part.GetComponent<Screw>() != null) return false;
            if (spinsVersion != Dynamics.Version) {
                spins.Clear();
                spinsVersion = Dynamics.Version;
            }
            var key = (screw.GetInstanceID(), part.GetInstanceID());
            if (spins.TryGetValue(key, out var known)) return known;
            var result = false;
            if (GearTrain.TurnsWithShaft(part) && part.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null) {
                var middle = part.transform.TransformPoint(filter.sharedMesh.bounds.center);
                HoleCollider axle = null;
                var best = float.MaxValue;
                foreach (var hole in part.GetComponentsInChildren<HoleCollider>(true)) {
                    if (hole.transform.parent != part.transform) continue;
                    var d = (hole.transform.position - middle).sqrMagnitude;
                    if (d < best) {
                        best = d;
                        axle = hole;
                    }
                }
                if (axle != null) {
                    var t = screw.transform;
                    var parallel = Mathf.Abs(Vector3.Dot(axle.transform.forward, t.forward)) > 0.98f;
                    var off = Vector3.ProjectOnPlane(axle.transform.position - t.position, t.forward).magnitude;
                    result = parallel && off < 0.06f;
                }
            }
            spins[key] = result;
            return result;
        }

        // ------------------------------------------------------------------ changing them (one undo step each)

        public static void SetJoint(GameObject screw, bool on) {
            if (screw == null || IsJoint(screw) == on) return;
            var before = new TokenElement(screw, "joint");
            Dynamics.SetToken(screw, "joint", on ? "1" : null);
            StateSystem.AddElement(before);
            StateSystem.AddState(new TokenElement(screw, "joint"));
            var parts = GroupManager.Neighbours(screw).Count(n => n.GetComponent<SavedObject>() != null);
            Interface.Interface.Say(on ? "The screw is a joint: the parts on it turn about it" + (parts < 2 ? " (once it goes through two parts into a nut)" : "")
                                       : "The screw is tight again: it fastens what it goes through", true);
            Audio.Sounds.Play(Audio.Sounds.Tick);
        }

        public static void SetGrounded(GameObject part, bool on) {
            if (part == null || IsGrounded(part) == on) return;
            var before = new TokenElement(part, "ground");
            Dynamics.SetToken(part, "ground", on ? "1" : null);
            StateSystem.AddElement(before);
            StateSystem.AddState(new TokenElement(part, "ground"));
            Interface.Interface.Say(on ? Interface.PartLabels.Short(part) + " is grounded: it stays put (what's on a joint to it can only turn)"
                                       : Interface.PartLabels.Short(part) + " isn't grounded any more", true);
            Audio.Sounds.Play(Audio.Sounds.Tick);
            RefreshGrounded();
        }

        /// <summary>The faint red outline on every grounded part.</summary>
        public static void RefreshGrounded() {
            var grounded = Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None).Where(s => !s.gameObject.IsDeleted() && IsGrounded(s.gameObject)).Select(s => s.gameObject).ToList();
            if (grounded.Count == 0) Highlights.Clear("grounded");
            else Highlights.Set("grounded", grounded, Highlights.Grounded);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init() {
            StateSystem.OnChangeState += () => {
                if (!Sandbox.Running) RefreshGrounded();
            };
        }

        /// <summary>A saved-state token, for undo (joint, ground).</summary>
        internal class TokenElement : IElement {   // V2 (build 168): Inserts uses it too
            private readonly GameObject part;
            private readonly string key, value;

            public TokenElement(GameObject part, string key) {
                this.part = part;
                this.key = key;
                value = Dynamics.Token(part, key);
            }

            public void Load() {
                if (part == null) return;
                Dynamics.SetToken(part, key, value);
                RefreshGrounded();
            }
        }

        // ------------------------------------------------------------------ bodies and pins

        public class Body {
            public readonly List<GameObject> objects = new();
            public bool grounded;
            public Vector3 center;                                        // at the start
            public Quaternion turn = Quaternion.identity;                 // from the start
            public Vector3 shift;
            public readonly Dictionary<Transform, (Vector3 position, Quaternion rotation)> start = new();

            public Vector3 Map(Vector3 startPoint) => turn * startPoint + shift;

            public void Set(Quaternion newTurn, Vector3 newShift, bool apply = true) {
                turn = newTurn;
                shift = newShift;
                if (!apply) return;
                foreach (var pair in start)
                    if (pair.Key != null) pair.Key.SetPositionAndRotation(turn * pair.Value.position + shift, turn * pair.Value.rotation);
            }

            /// <summary>Turns the body about a line (in the world, now).</summary>
            public void TurnAbout(Vector3 point, Vector3 axis, float degrees, bool apply = true) {
                var q = Quaternion.AngleAxis(degrees, axis);
                Set(q * turn, q * (shift - point) + point, apply);
            }
        }

        public class Pin {
            public Body a, b;
            public Vector3 point, axis;   // at the start
            public Body Other(Body body) => body == a ? b : a;
        }

        public class Mechanism {
            public readonly List<Body> bodies = new();
            public readonly List<Pin> pins = new();
            public readonly Dictionary<GameObject, Body> bodyOf = new();
            public bool HasLinks => pins.Count > 0 || bodies.Any(b => b.grounded);
        }

        /// <summary>V2 (#47): what holds a chain's sprocket in place: the parts its axle turns in, or the sprocket itself
        /// when it's on no axle that turns.</summary>
        public static IEnumerable<GameObject> ChainHolders(GameObject sprocket, List<Rotor> rotors) {
            var rotor = rotors?.FirstOrDefault(r => r.parts.Contains(sprocket));
            return rotor == null || rotor.fixedToFrame ? new[] { sprocket } : rotor.bearings.Select(b => b.part).Where(p => p != null).Distinct();
        }

        /// <summary>The bodies (tight together) and pins (joints) among some objects.</summary>
        public static Mechanism Analyze(IEnumerable<GameObject> objects) {
            // Parts and what connects them (a cylinder's rod thread isn't a part of its own); a selected hole's face moves with its part.
            var set = new HashSet<GameObject>(objects.Where(o => o != null && (o.GetComponent<SavedObject>() != null || o.GetComponent<ConnectingPart>() != null)));
            var parent = set.ToDictionary(o => o, o => o);
            GameObject Find(GameObject o) {
                while (parent[o] != o) o = parent[o] = parent[parent[o]];
                return o;
            }
            void Union(GameObject x, GameObject y) {
                if (!parent.ContainsKey(x) || !parent.ContainsKey(y)) return;
                x = Find(x);
                y = Find(y);
                if (x != y) parent[x] = y;
            }
            var pinned = new List<(GameObject screw, GameObject part, Vector3 point, Vector3 axis)>();
            var chains = new List<GameObject>();
            // V2 (build 161): a shaft is an axle: what's locked on it turns with it, the parts it turns in (bearings)
            // pivot on it. It was a ConnectingPart like a screw: held nothing without two collars, or fused everything
            // on it into one body (a player's lift had its upper bars on a shaft through the carriage: not attached).
            var shafts = new HashSet<GameObject>();
            if (!ShaftPinsOff) foreach (var rotor in GearTrain.Current()) {
                if (rotor.shaft == null || rotor.shaft.GetComponent<Shaft>() == null) continue;
                // A shaft held by fewer than two collars isn't in a moved part's group: what's locked on it stands for it.
                var axle = set.Contains(rotor.shaft) ? rotor.shaft : rotor.parts.FirstOrDefault(set.Contains);
                if (axle == null) continue;
                if (axle == rotor.shaft) shafts.Add(rotor.shaft);
                foreach (var part in rotor.parts) if (set.Contains(part)) Union(axle, part);
                foreach (var (part, point) in rotor.bearings) {
                    if (!set.Contains(part) || rotor.parts.Contains(part)) continue;
                    if (rotor.fixedToFrame) Union(axle, part);
                    else pinned.Add((axle, part, rotor.start + rotor.axis * Vector3.Dot(point - rotor.start, rotor.axis), rotor.axis));
                }
            }
            foreach (var obj in set) {
                if (obj.GetComponent<ConnectingPart>() == null || shafts.Contains(obj)) continue;
                // V2: a chain doesn't hold its sprockets together (one on a swinging arm, a tensioner's idler, turn
                // apart from the rest): it goes with one of them (below).
                if (obj.GetComponent<ChainLoop>() != null) {
                    chains.Add(obj);
                    continue;
                }
                var joint = IsJoint(obj);
                var threaded = joint ? Threaded(obj) : null;
                var head = joint ? HeadPart(obj) : null;
                if (head != null) threaded.Add(head);
                foreach (var next in GroupManager.Neighbours(obj)) {
                    if (!set.Contains(next)) continue;
                    if ((joint && !threaded.Contains(next)) || SpinsOn(obj, next)) pinned.Add((obj, next, obj.transform.position, obj.transform.forward));
                    else Union(obj, next);
                }
            }
            // V2: what a cylinder's rod thread holds (a nut, a collar, a bracket) is fastened to the cylinder: the thread
            // itself isn't in the list (it stands for its cylinder), so this was missed and the parts on the rod were
            // left behind when the cylinder moved (outlined with it, but not moved).
            // V2: a hinge's top leaf (a child of the hinge, not a part): what's screwed to it is on the hinge.
            foreach (var obj in set.ToList())
                if (obj.TryGetComponent(out HingePart hingePart) && hingePart.Leaf != null) {
                    foreach (var next in GroupManager.Neighbours(hingePart.Leaf.gameObject))
                        if (set.Contains(next) && next != obj) Union(obj, next);
                }
                else if (obj.TryGetComponent(out UniversalJoint uj) && uj.Yoke != null) {
                    foreach (var next in GroupManager.Neighbours(uj.Yoke.gameObject))
                        if (set.Contains(next) && next != obj) Union(obj, next);
                }
            // V2 (CAD import): parts held together as modelled (no screw) are one body.
            foreach (var (x, y) in CadImport.CadHold.HeldPairs())
                if (set.Contains(x) && set.Contains(y)) Union(x, y);
            // V2 (CAD import): pivots the mates made where no screw could go.
            foreach (var (x, y, point, axis) in CadImport.CadHold.Pins())
                if (set.Contains(x) && set.Contains(y)) pinned.Add((x, y, point, axis));
            // V2: a slide truck is held by the slide member it's in.
            foreach (var obj in set.ToList())
                if (obj.TryGetComponent(out SlideTruck truck) && truck.Member != null && set.Contains(truck.Member)) Union(obj, truck.Member);
            foreach (var obj in set.ToList())
                if (obj.TryGetComponent(out PneumaticCylinder cylinder) && cylinder.Thread != null) {
                    foreach (var next in GroupManager.Neighbours(cylinder.Thread.gameObject))
                        if (set.Contains(next) && next != obj) Union(obj, next);
                }
            // A child of something moved (a cylinder's rod thread) goes with it.
            foreach (var obj in set)
                for (var t = obj.transform.parent; t != null; t = t.parent)
                    if (set.Contains(t.gameObject)) {
                        Union(obj, t.gameObject);
                        break;
                    }

            // V2: a chain is carried by the body most of its sprockets turn in (the frame, a lift's stage, an arm); of two
            // alike, a grounded one. V2 (#47): what they turn in, not the sprockets themselves: with one sprocket at each
            // end it went with the driven one and turned round with it.
            foreach (var chain in chains) {
                var on = GroupManager.Neighbours(chain).Where(set.Contains).ToList();
                var votes = on.SelectMany(s => ChainHolders(s, ShaftPinsOff ? null : GearTrain.Current()).Where(set.Contains).Select(Find).Distinct()).ToList();
                if (votes.Count == 0) votes = on.Select(Find).ToList();
                var best = votes.GroupBy(v => v).OrderByDescending(g => g.Count())
                    .ThenByDescending(g => set.Any(o => Find(o) == g.Key && IsGrounded(o)) ? 1 : 0).FirstOrDefault();
                if (best != null) Union(chain, best.Key);
            }

            // Two pins between the same bodies that aren't on one line hold them tight.
            for (var changed = true; changed;) {
                changed = false;
                var byPair = new Dictionary<(GameObject, GameObject), (Vector3 point, Vector3 axis)>();
                foreach (var (screw, part, point, axis) in pinned) {
                    GameObject x = Find(screw), y = Find(part);
                    if (x == y) continue;
                    var key = x.GetInstanceID() < y.GetInstanceID() ? (x, y) : (y, x);
                    if (byPair.TryGetValue(key, out var have)) {
                        var collinear = Mathf.Abs(Vector3.Dot(have.axis, axis)) > 0.995f && Vector3.ProjectOnPlane(point - have.point, have.axis).magnitude < 0.05f;
                        if (!collinear) {
                            Union(x, y);
                            changed = true;
                            break;
                        }
                    }
                    else byPair[key] = (point, axis);
                }
            }

            var mechanism = new Mechanism();
            var roots = new Dictionary<GameObject, Body>();
            foreach (var obj in set) {
                var root = Find(obj);
                if (!roots.TryGetValue(root, out var body)) {
                    body = new Body();
                    roots[root] = body;
                    mechanism.bodies.Add(body);
                }
                body.objects.Add(obj);
                mechanism.bodyOf[obj] = body;
                if (IsGrounded(obj)) body.grounded = true;
            }
            foreach (var body in mechanism.bodies) {
                var sum = Vector3.zero;
                var count = 0;
                foreach (var obj in body.objects) {
                    if (obj.TryGetComponent(out Renderer r)) {
                        sum += r.bounds.center;
                        count++;
                    }
                    // Only the topmost of the body's objects is moved (children move with it).
                    var p = obj.transform.parent;
                    var nested = false;
                    for (; p != null; p = p.parent)
                        if (body.objects.Contains(p.gameObject)) { nested = true; break; }
                    if (!nested) body.start[obj.transform] = (obj.transform.position, obj.transform.rotation);
                }
                body.center = count > 0 ? sum / count : body.objects[0].transform.position;
            }
            var seen = new HashSet<(Body, Body)>();
            foreach (var (screw, part, point, axis) in pinned) {
                Body a = mechanism.bodyOf[screw], b = mechanism.bodyOf[part];
                if (a == b || seen.Contains((a, b)) || seen.Contains((b, a))) continue;
                seen.Add((a, b));
                mechanism.pins.Add(new Pin { a = a, b = b, point = point, axis = axis });
            }
            return mechanism;
        }

        // ------------------------------------------------------------------ following

        /// <summary>Moves <paramref name="body"/> so it stays on <paramref name="pin"/> where <paramref name="leader"/>
        /// has taken it, turning about the pin as little as it can.</summary>
        public static void Trail(Body body, Pin pin, Body leader) {
            var target = leader.Map(pin.point);
            var targetAxis = leader.turn * pin.axis;
            var axisNow = body.turn * pin.axis;
            var before = body.Map(body.center);
            var turn = Quaternion.FromToRotation(axisNow, targetAxis) * body.turn;
            var shift = target - turn * pin.point;
            var after = turn * body.center + shift;
            var u = Vector3.ProjectOnPlane(after - target, targetAxis);
            var v = Vector3.ProjectOnPlane(before - target, targetAxis);
            if (u.sqrMagnitude > 1e-6f && v.sqrMagnitude > 1e-6f) {
                var twist = Quaternion.AngleAxis(Vector3.SignedAngle(u, v, targetAxis), targetAxis);
                turn = twist * turn;
                shift = target - turn * pin.point;
            }
            body.Set(turn, shift);
        }

        /// <summary>Brings every body linked to the moved ones along (grounded and <paramref name="still"/> ones stay).</summary>
        public static void Follow(Mechanism mechanism, IEnumerable<Body> moved, ICollection<Body> still = null) {
            var done = new HashSet<Body>(moved);
            var queue = new Queue<Body>(done);
            while (queue.Count > 0) {
                var leader = queue.Dequeue();
                foreach (var pin in mechanism.pins) {
                    if (pin.a != leader && pin.b != leader) continue;
                    var body = pin.Other(leader);
                    if (done.Contains(body) || body.grounded || (still != null && still.Contains(body))) continue;
                    Trail(body, pin, leader);
                    done.Add(body);
                    queue.Enqueue(body);
                }
            }
            // V2 (build 161): the trail above is a tree: a closed loop (any four-bar) was left open at the last joint
            // it reached (a player's double four-bar tore 6" off its tower when one bar was turned). Close the loops.
            var fixedBodies = new HashSet<Body>(moved);
            if (still != null) fixedBodies.UnionWith(still);
            if (!RelaxOff) Relax(mechanism, fixedBodies);
        }

        /// <summary>Tests: the old ways (shafts as plain connecting parts; loops left open).</summary>
        public static bool ShaftPinsOff, RelaxOff;

        /// <summary>The last loop closing: Gauss-Newton steps taken and the widest gap left (inches; tests).</summary>
        public static (int passes, float gap) LastRelax;
        public static string RelaxInfo = "";
        /// <summary>V2 (build 163): the joint screws the last Relax trailed instead of solving (their pins may sit up to
        /// 0.05" off one line, so they're not exact by design).</summary>
        public static readonly HashSet<Body> LastConnectors = new();

        /// <summary>Moves the free bodies as little as it can (heavy ones less) so every pin's point and axis agree on
        /// both its bodies: damped Gauss-Newton, minimum-norm steps (as SketchSolver), each pin two points (the pin
        /// point and one an inch along its axis). A mechanism that can't close (locked) ends at its nearest fit.</summary>
        public static void Relax(Mechanism mechanism, ICollection<Body> fixedBodies, float tolerance = 0.002f) {
            LastRelax = (0, 0f);
            bool Free(Body b) => !b.grounded && !fixedBodies.Contains(b);
            // A free connector (a joint screw: a body whose pins all sit on one line) isn't solved for: its parts get
            // pins of their own to each other, and it trails the first of them afterwards (half the work on a lift).
            var connectors = new List<(Body body, Pin pin, Body to)>();
            LastConnectors.Clear();
            var allPins = new List<Pin>(mechanism.pins);
            foreach (var body in mechanism.bodies) {
                if (!Free(body)) continue;
                var own = allPins.Where(p => p.a == body || p.b == body).ToList();
                if (own.Count < 2) continue;
                var first = own[0];
                if (own.Any(p => Mathf.Abs(Vector3.Dot(p.axis, first.axis)) < 0.995f || Vector3.ProjectOnPlane(p.point - first.point, first.axis).magnitude > 0.05f)) continue;
                var others = own.Select(p => p.Other(body)).Distinct().ToList();
                if (others.Contains(body)) continue;
                foreach (var p in own) allPins.Remove(p);
                for (var i = 1; i < others.Count; i++) allPins.Add(new Pin { a = others[0], b = others[i], point = first.point, axis = first.axis });
                connectors.Add((body, first, others[0]));
                LastConnectors.Add(body);
            }
            var pins = allPins.Where(p => Free(p.a) || Free(p.b)).ToList();
            if (pins.Count == 0) { TrailConnectors(); return; }
            // Variables: per free body a move v and a turn w (radians) about its middle now.
            // (in order outward from the fixed bodies, so the solve's matrix fills in little)
            var index = new Dictionary<Body, int>();
            var bodies = new List<Body>();
            var near = new Dictionary<Body, List<Body>>();
            foreach (var pin in pins) {
                if (!near.TryGetValue(pin.a, out var la)) near[pin.a] = la = new List<Body>();
                if (!near.TryGetValue(pin.b, out var lb)) near[pin.b] = lb = new List<Body>();
                la.Add(pin.b);
                lb.Add(pin.a);
            }
            var queue = new Queue<Body>();
            void Visit(Body b) { if (Free(b) && !index.ContainsKey(b)) { index[b] = bodies.Count; bodies.Add(b); queue.Enqueue(b); } }
            foreach (var pin in pins) {
                if (!Free(pin.a)) Visit(pin.b);
                if (!Free(pin.b)) Visit(pin.a);
            }
            foreach (var pin in pins) {
                Visit(pin.a);
                while (queue.Count > 0) foreach (var next in near[queue.Dequeue()]) Visit(next);
            }
            // Weights: mass ~ parts in the body, turning ~ mass x (its pins' spread from its middle)^2.
            var moveScale = new double[bodies.Count];
            var turnScale = new double[bodies.Count];
            for (var i = 0; i < bodies.Count; i++) {
                var b = bodies[i];
                double sum = 0; var n = 0;
                foreach (var pin in mechanism.pins) if (pin.a == b || pin.b == b) { sum += (pin.point - b.center).sqrMagnitude; n++; }
                double m = Mathf.Max(1f, b.objects.Count), k2 = System.Math.Max(1.0, n > 0 ? sum / n : 1.0);
                moveScale[i] = 1.0 / System.Math.Sqrt(m);
                turnScale[i] = 1.0 / System.Math.Sqrt(m * k2);
            }
            var rows = pins.Count * 6;
            var e = new double[rows];
            // Each row: up to two bodies' 6 columns (scaled), sign folded in.
            var rowBody = new int[rows, 2];
            var rowJ = new double[rows, 2, 6];
            var rowsOf = new List<int>[bodies.Count];
            for (var i = 0; i < bodies.Count; i++) rowsOf[i] = new List<int>();
            for (var r = 0; r < rows; r++) { rowBody[r, 0] = rowBody[r, 1] = -1; }
            for (var q = 0; q < pins.Count; q++)
                for (var j = 0; j < 6; j++) {
                    var r = q * 6 + j;
                    if (Free(pins[q].a)) rowsOf[index[pins[q].a]].Add(r);
                    if (Free(pins[q].b)) rowsOf[index[pins[q].b]].Add(r);
                }

            float Residuals() {
                var worst = 0f;
                for (var q = 0; q < pins.Count; q++) {
                    var pin = pins[q];
                    for (var k = 0; k < 2; k++) {
                        var point = k == 0 ? pin.point : pin.point + pin.axis;
                        var pa = pin.a.Map(point);
                        var pb = pin.b.Map(point);
                        if (k == 1) {
                            // A screw can face either way: compare with the axis point on its nearer side.
                            var other = pin.b.Map(pin.point - pin.axis);
                            if ((other - pa).sqrMagnitude < (pb - pa).sqrMagnitude) pb = other;
                        }
                        var d = pb - pa;
                        worst = Mathf.Max(worst, d.magnitude);
                        var r = q * 6 + k * 3;
                        e[r] = d.x; e[r + 1] = d.y; e[r + 2] = d.z;
                        for (var side = 0; side < 2; side++) {
                            var body = side == 0 ? pin.a : pin.b;
                            var at = side == 0 ? pa : pb;
                            var sign = side == 0 ? -1.0 : 1.0;
                            for (var c = 0; c < 3; c++) rowBody[r + c, side] = Free(body) ? index[body] : -1;
                            if (!Free(body)) continue;
                            var bi = index[body];
                            var arm = at - body.Map(body.center);
                            for (var c = 0; c < 3; c++) {
                                // d(point)/d(move) = identity; d(point)/d(turn about axis j) = e_j x arm.
                                for (var j = 0; j < 3; j++) rowJ[r + c, side, j] = c == j ? sign * moveScale[bi] : 0.0;
                                for (var j = 0; j < 3; j++) {
                                    var ej = j == 0 ? Vector3.right : j == 1 ? Vector3.up : Vector3.forward;
                                    var col = Vector3.Cross(ej, arm);
                                    rowJ[r + c, side, 3 + j] = sign * col[c] * turnScale[bi];
                                }
                            }
                        }
                    }
                }
                return worst;
            }

            var clock = System.Diagnostics.Stopwatch.StartNew();
            double fillMs = 0, solveMs = 0;
            var worstNow = Residuals();
            var step = 0;
            var nv = bodies.Count * 6;
            var H = new double[nv * nv];
            var g = new double[nv];
            var x = new double[nv];
            var damping = 1e-3;
            for (; step < 40 && worstNow > tolerance; step++) {
                // Levenberg-Marquardt in the weighted variables: (J^T J + mu I) x = -J^T e (mu keeps the free ways still).
                System.Array.Clear(H, 0, H.Length);
                System.Array.Clear(g, 0, g.Length);
                for (var r = 0; r < rows; r++)
                    for (var s1 = 0; s1 < 2; s1++) {
                        var b1 = rowBody[r, s1];
                        if (b1 < 0) continue;
                        for (var j = 0; j < 6; j++) {
                            var v = rowJ[r, s1, j];
                            if (v == 0) continue;
                            g[b1 * 6 + j] += v * e[r];
                            var rowStart = (b1 * 6 + j) * nv;
                            for (var s2 = 0; s2 < 2; s2++) {
                                var b2 = rowBody[r, s2];
                                if (b2 < 0) continue;
                                for (var k = 0; k < 6; k++) H[rowStart + b2 * 6 + k] += v * rowJ[r, s2, k];
                            }
                        }
                    }
                fillMs += clock.Elapsed.TotalMilliseconds; clock.Restart();
                var before = bodies.Select(b => (b.turn, b.shift)).ToArray();
                var after = float.MaxValue;
                for (var tries = 0; tries < 8; tries++) {
                    var L = (double[])H.Clone();
                    for (var i = 0; i < nv; i++) { L[i * nv + i] += damping; x[i] = -g[i]; }
                    var solvedNow = SolveSymmetric(L, x, nv);
                    solveMs += clock.Elapsed.TotalMilliseconds; clock.Restart();
                    if (!solvedNow) { damping *= 10; continue; }
                    for (var bi = 0; bi < bodies.Count; bi++) {
                        var b = bodies[bi];
                        b.Set(before[bi].turn, before[bi].shift, false);
                        var middle = b.Map(b.center);
                        var move = new Vector3((float)x[bi * 6], (float)x[bi * 6 + 1], (float)x[bi * 6 + 2]) * (float)moveScale[bi];
                        var turnVector = new Vector3((float)x[bi * 6 + 3], (float)x[bi * 6 + 4], (float)x[bi * 6 + 5]) * (float)turnScale[bi];
                        var angle = turnVector.magnitude;
                        var turn = angle > 1e-9f ? Quaternion.Normalize(Quaternion.AngleAxis(angle * Mathf.Rad2Deg, turnVector / angle) * b.turn) : b.turn;   // V2 (build 163): kept unit length
                        b.Set(turn, middle + move - turn * b.center, false);
                    }
                    after = Residuals();
                    if (after < worstNow) { damping = System.Math.Max(1e-9, damping * 0.3); break; }
                    damping *= 4;
                }
                if (after >= worstNow) {
                    for (var bi = 0; bi < bodies.Count; bi++) bodies[bi].Set(before[bi].turn, before[bi].shift, false);
                    Residuals();
                    break;
                }
                worstNow = after;
            }
            LastRelax = (step, worstNow);
            RelaxInfo = "rows " + rows + " bodies " + bodies.Count + " connectors " + connectors.Count + " fill " + fillMs.ToString("F0") + " solve " + solveMs.ToString("F0") + " other " + clock.Elapsed.TotalMilliseconds.ToString("F0");
            foreach (var b in bodies) b.Set(b.turn, b.shift);
            TrailConnectors();

            void TrailConnectors() {
                for (var i = connectors.Count - 1; i >= 0; i--) Trail(connectors[i].body, connectors[i].pin, connectors[i].to);
            }
        }

        /// <summary>Solves A x = b (A symmetric positive definite, n x n row by row, its lower half read and
        /// overwritten): Cholesky, right-looking, skipping zeros (a linkage's matrix is mostly empty). x is left in b.</summary>
        private static bool SolveSymmetric(double[] L, double[] b, int n) {
            var nonZero = new int[n];
            for (var k = 0; k < n; k++) {
                var d = L[k * n + k];
                if (d <= 1e-14) return false;
                d = System.Math.Sqrt(d);
                L[k * n + k] = d;
                var count = 0;
                for (var i = k + 1; i < n; i++) {
                    var v = L[i * n + k];
                    if (v == 0) continue;
                    L[i * n + k] = v / d;
                    nonZero[count++] = i;
                }
                for (var a = 0; a < count; a++) {
                    var i = nonZero[a];
                    var lik = L[i * n + k];
                    var row = i * n;
                    for (var c = 0; c <= a; c++) {
                        var j = nonZero[c];
                        L[row + j] -= lik * L[j * n + k];
                    }
                }
            }
            for (var i = 0; i < n; i++) {
                var s = b[i];
                var row = i * n;
                for (var k = 0; k < i; k++) { var v = L[row + k]; if (v != 0) s -= v * b[k]; }
                b[i] = s / L[row + i];
            }
            for (var i = n - 1; i >= 0; i--) {
                var s = b[i];
                for (var k = i + 1; k < n; k++) { var v = L[k * n + i]; if (v != 0) s -= v * b[k]; }
                b[i] = s / L[i * n + i];
            }
            return true;
        }

        // ------------------------------------------------------------------ moving with the Move and Transform tools

        public enum MoveKind { Any, Translate, Rotate }

        /// <summary>A move of one body of a mechanism (made when a move starts; MovementManager asks it what's allowed).</summary>
        public class Plan {
            public Mechanism mechanism;
            public Body moving;
            public string refusal;
            public bool constrained;
            private Transform mover;
            private Vector3 moverStartPosition;
            private Quaternion moverStartRotation;
            private List<(Body body, Pin pin)> chain;   // from the moving body to a grounded one
            private readonly HashSet<Body> solved = new();
            private bool saidOnlyTurns;

            /// <summary>The joint it turns about when it's on one to a grounded part (where the gizmo goes).</summary>
            public Vector3? FirstPin => constrained && chain.Count > 0 ? chain[0].pin.point : null;

            public List<GameObject> PivotObjects(List<GameObject> all) =>
                all.Where(o => o != null && (!mechanism.bodyOf.TryGetValue(o, out var b) || b == moving)).ToList();

            public Plan(Transform mover, Mechanism mechanism, Body moving) {
                this.mover = mover;
                this.mechanism = mechanism;
                this.moving = moving;
                moverStartPosition = mover.position;
                moverStartRotation = mover.rotation;
                chain = PathToGround();
                constrained = chain != null;
            }

            private List<(Body, Pin)> PathToGround() {
                var from = new Dictionary<Body, (Body, Pin)>();
                var queue = new Queue<Body>();
                queue.Enqueue(moving);
                from[moving] = (null, null);
                while (queue.Count > 0) {
                    var body = queue.Dequeue();
                    if (body.grounded && body != moving) {
                        var path = new List<(Body, Pin)>();
                        for (var b = body; from[b].Item1 != null; b = from[b].Item1) path.Insert(0, (from[b].Item1, from[b].Item2));
                        return path;
                    }
                    foreach (var pin in mechanism.pins) {
                        if (pin.a != body && pin.b != body) continue;
                        var next = pin.Other(body);
                        if (from.ContainsKey(next)) continue;
                        from[next] = (body, pin);
                        queue.Enqueue(next);
                    }
                }
                return null;
            }

            /// <summary>Where the moving object may go instead of where it was asked to (or null: nowhere).</summary>
            public Transformations.Displacement Constrain(Transformations.Displacement wanted, MoveKind kind) {
                if (!constrained) return wanted;
                var position = wanted.translation.Position;
                var rotation = wanted.rotation.Orientation;
                // The chain's bodies (moving one first) turn about their pins to get the moving one there.
                solved.Clear();
                foreach (var (body, _) in chain) solved.Add(body);
                if (kind == MoveKind.Rotate) {
                    var delta = rotation * Quaternion.Inverse(moverStartRotation);
                    delta.ToAngleAxis(out var angle, out var axis);
                    if (angle > 180f) angle -= 360f;
                    var pin = chain[0].pin;
                    var pinAxis = chain[0].pin.Other(chain[0].body).turn * pin.axis;
                    if (Mathf.Abs(angle) > 0.01f && Mathf.Abs(Vector3.Dot(axis.normalized, pinAxis)) < 0.98f) {
                        if (!saidOnlyTurns) Interface.Interface.Say("It's on a joint to a grounded part: it only turns about the joint", false);
                        saidOnlyTurns = true;
                        return new Transformations.Displacement(mover.position, mover.rotation);
                    }
                    var signed = angle * Mathf.Sign(Vector3.Dot(axis, pinAxis));
                    var holder = pin.Other(moving);
                    var start = holder.Map(pin.point);
                    moving.Set(Quaternion.identity, Vector3.zero, false);
                    moving.TurnAbout(start, pinAxis, signed, false);
                }
                else {
                    // A move: the turn about the joints that gets the part's point (the mover) closest to where it was dragged.
                    var goal = position;
                    for (var iteration = 0; iteration < 12; iteration++)
                        for (var j = 0; j < chain.Count; j++) {
                            var (_, pin) = chain[j];
                            var holder = j + 1 < chain.Count ? chain[j + 1].body : pin.Other(chain[j].body);
                            var point = holder.Map(pin.point);
                            var axis = holder.turn * pin.axis;
                            var x = moving.Map(moverStartPosition);
                            var u = Vector3.ProjectOnPlane(x - point, axis);
                            var v = Vector3.ProjectOnPlane(goal - point, axis);
                            if (u.sqrMagnitude < 1e-6f || v.sqrMagnitude < 1e-6f) continue;
                            var angle = Vector3.SignedAngle(u, v, axis);
                            if (Mathf.Abs(angle) < 0.01f) continue;
                            // The moving body is carried by the pivot: only its numbers change here.
                            for (var k = 0; k <= j; k++) chain[k].body.TurnAbout(point, axis, angle, chain[k].body != moving);
                        }
                }
                // The mover goes where the moving body went (the pivot puts it there); the rest of the chain is set.
                var moverPosition = moving.Map(moverStartPosition);
                var moverRotation = moving.turn * moverStartRotation;
                return new Transformations.Displacement(moverPosition, moverRotation);
            }

            /// <summary>After the moving body moved (the pivot): the others follow.</summary>
            public void Follow() {
                if (mover == null) return;
                // The moving body's move from the start, read off the mover.
                var turn = mover.rotation * Quaternion.Inverse(moverStartRotation);
                var shift = mover.position - turn * moverStartPosition;
                moving.turn = turn;
                moving.shift = shift;
                foreach (var body in solved)
                    if (body != moving) body.Set(body.turn, body.shift);
                var moved = new List<Body> { moving };
                moved.AddRange(solved);
                Linkage.Follow(mechanism, moved);
            }
        }

        /// <summary>The joint a part turns about when it's on one to a grounded part, or null.</summary>
        public static Vector3? GroundPin(GameObject part) {
            if (part == null || part.GetComponent<SavedObject>() == null) return null;
            var group = part.GetConnectedObjects(true);
            if (group == null || group.Count == 0) return null;
            var mechanism = Analyze(group);
            if (!mechanism.HasLinks || !mechanism.bodyOf.TryGetValue(part, out var body) || body.grounded) return null;
            return new Plan(part.transform, mechanism, body).FirstPin;
        }

        /// <summary>A plan for moving <paramref name="mover"/> (and what it carries), or null when nothing in it is
        /// on a joint or grounded (it moves as before).</summary>
        public static Plan MakePlan(GameObject mover, List<GameObject> group) {
            if (mover == null || group == null || group.Count == 0) return null;
            var mechanism = Analyze(group);
            if (!mechanism.HasLinks) return null;
            // A selected hole moves the part it's on; several selected parts move together (grounded ones refuse).
            var anchor = mover;
            if (mover.TryGetComponent(out HoleFace face) && face.hole != null && face.hole.part != null) anchor = face.hole.part;
            if (!mechanism.bodyOf.TryGetValue(anchor, out var moving)) {
                if (mover.TryGetComponent(out Pivot pivot)) {
                    var grounded = pivot.objects.FirstOrDefault(o => mechanism.bodyOf.TryGetValue(o, out var b) && b.grounded);
                    if (grounded != null)
                        return new Plan(mover.transform, mechanism, mechanism.bodyOf[grounded]) { refusal = Interface.PartLabels.Short(grounded) + " is grounded: right-click it and Unground it to move it" };
                }
                return null;
            }
            var plan = new Plan(mover.transform, mechanism, moving);
            if (moving.grounded) {
                var part = moving.objects.FirstOrDefault(IsGrounded);
                plan.refusal = (part != null ? Interface.PartLabels.Short(part) : "It") + " is grounded: right-click it and Unground it to move it";
            }
            return plan;
        }
    }
}
