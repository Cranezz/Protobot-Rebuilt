using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Interface;
using Protobot.StateSystems;
using Protobot.Tools;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (the user's ask: turn gear and sprocket systems, axles, the claw, hinges and the differential in the builder,
    // without Simulate, and not with a ring like the hinge's): grab a part that turns and drag it, as SolidWorks,
    // Onshape and Fusion 360 let a part be dragged within what holds it. With the Transform tool, the mouse over a part
    // that can turn shows its axle (a faint line) and a turn cursor; press on it and drag: it turns about its axle,
    // following the mouse round (or along, seen edge-on), and so does everything geared, chained or screwed to it
    // (MotorRunner: racks and nuts slide, followers ride their cams, a ratchet holds one way, a differential shares its
    // turn). A hinge's top leaf (or what's screwed to it) swings about the pin between its stops; a claw's finger opens
    // and closes the claw. Snaps to the Transform tool's turn step (Shift: free). A click without dragging still selects.
    // Letting go is one undo step. Replaces the hinge's and the hand crank's rings.
    public class TurnDrag : MonoBehaviour {
        private static TurnDrag instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || instance != null) return;
            instance = new GameObject("Turn Drag") { hideFlags = HideFlags.HideInHierarchy }.AddComponent<TurnDrag>();
            DontDestroyOnLoad(instance.gameObject);
        }

        /// <summary>A part is being turned (or pressed on, about to be).</summary>
        public static bool Busy => instance != null && (instance.dragging || instance.pressed != null);

        private enum Kind { Rotor, Hinge, Claw, Joint }

        private class Target {
            public Kind kind;
            public GameObject part;
            public Rotor rotor;
            public HingePart hinge;
            public ClawMotion claw;
            public int side;            // the claw's side grabbed
            public Vector3 axis, center;
            public float low, high;     // the axle's drawn stretch (along axis from center)
            public float ring;          // V2 (build 163): the pivot ring's radius round a selected part
            // V2 (build 163): a part on a joint screw: its body turns about the pin, the linkage follows
            public Linkage.Mechanism mech;
            public Linkage.Body body, other, frame;
            public Linkage.Pin pin;
            public List<Linkage.Body> joined;   // the bodies pins join to it (stray parts elsewhere stay put)
        }

        private Target pressed;
        private Vector2 pressMouse;
        private Vector3 grab;
        private bool dragging;
        private float raw, applied, lastSign = 1f;
        private Vector3 lastVector;
        private Vector2 lastMouse;
        private MotorRunner.Run run;
        private bool blockedSaid;

        private static bool Allowed =>
            ToolRail.Current == "Transform" && !Placement.IsPlacing && !Sandbox.Running && !InputEvents.TextInput.ShortcutsPaused
            && !InputEvents.TextInput.IsTyping && !HistoryView.IsOpen && !Game.SkillsGame.Active && Interface.Interface.Root != null;

        private float heldUntil;   // V2 (build 219): the screws that hold a refused part stay outlined until then

        private void Update() {
            if (heldUntil > 0f && Time.unscaledTime > heldUntil) {
                heldUntil = 0f;
                Highlights.Clear("turn refused");
            }
            if (!Allowed) {
                Stop();
                return;
            }
            var camera = Overlay.ViewCamera;
            if (camera == null || MouseInput.CurrentMouse == null) return;
            if (dragging) {
                Overlay.Begin();
                Drag(camera);
                return;
            }
            if (pressed != null) {
                if (!MouseInput.LeftButton.isPressed) { pressed = null; return; }   // a click: selecting did its part
                if ((Overlay.Mouse - pressMouse).magnitude > 4f) StartDrag(camera);
                return;
            }
            // V2 (build 163, the user's ask): a selected part that pivots (on a shaft, a hinge, a joint screw) gets a ring
            // round its pivot; drag the ring to turn it, without Simulate.
            if (!MouseInput.RightButton.isPressed && !MouseInput.MiddleButton.isPressed && PivotRing(camera)) return;
            if (MouseInput.overUI || MouseInput.RightButton.isPressed || MouseInput.MiddleButton.isPressed) return;
            var target = Under(camera, out var hit);
            if (target == null) return;
            Overlay.Begin();
            DrawAxle(target, Theme.Accent * new Color(1f, 1f, 1f, 0.45f), 1.5f);
            DrawCursor();
            if (MouseInput.LeftButton.wasPressedThisFrame) {
                pressed = target;
                pressMouse = Overlay.Mouse;
                grab = hit;
            }
        }

        // ------------------------------------------------------------------ what's under the mouse

        private static readonly Dictionary<GameObject, Rotor> rotorOf = new();
        private static readonly Dictionary<GameObject, HingePart> hingeOf = new();
        private static long mapVersion = -1;

        private static void Refresh() {
            if (mapVersion == Dynamics.Version) return;
            mapVersion = Dynamics.Version;
            rotorOf.Clear();
            hingeOf.Clear();
            foreach (var rotor in GearTrain.Current())
                foreach (var part in rotor.parts)
                    if (part != null && !rotorOf.ContainsKey(part)) rotorOf[part] = rotor;
            foreach (var hinge in FindObjectsByType<HingePart>(FindObjectsSortMode.None)) {
                if (!hinge.enabled || hinge.Leaf == null || hinge.gameObject.IsDeleted()) continue;
                foreach (var rider in hinge.Riders(out var frame))
                    if (!frame && !hingeOf.ContainsKey(rider)) hingeOf[rider] = hinge;
            }
        }

        private static Target Under(Camera camera, out Vector3 point) {
            point = Vector3.zero;
            var ray = camera.ScreenPointToRay(MouseInput.Position);
            if (!Physics.Raycast(ray, out var hit, 5000f, LayerMask.GetMask("Default", "Parts"), QueryTriggerInteraction.Ignore)) return null;
            point = hit.point;
            var piece = hit.collider.transform;
            var part = SelectAs.Resolve(hit.collider.gameObject);
            var saved = part != null ? part.GetComponentInParent<SavedObject>() : null;
            if (saved == null || saved.gameObject.IsDeleted()) return null;
            part = saved.gameObject;
            Refresh();
            // A hinge's top leaf, or what's screwed to it.
            var hinge = part.GetComponent<HingePart>();
            if (hinge == null || hinge.Leaf == null || !piece.IsChildOf(hinge.Leaf)) hingeOf.TryGetValue(part, out hinge);
            if (hinge != null && hinge.enabled && hinge.Leaf != null && (piece.IsChildOf(hinge.Leaf) || part != hinge.gameObject))
                return new Target { kind = Kind.Hinge, part = part, hinge = hinge, axis = hinge.PinAxis, center = hinge.PinPoint, low = -1.3f, high = 1.3f };
            // A claw's finger (or its sector or link).
            if (part.TryGetComponent(out ClawMotion claw) && claw.enabled) {
                var side = claw.SideOf(piece);
                if (side >= 0) {
                    var s = claw.Sides[side];
                    return new Target { kind = Kind.Claw, part = part, claw = claw, side = side, axis = claw.transform.up, center = claw.transform.TransformPoint(s.p1), low = -0.6f, high = 0.6f };
                }
            }
            // A part on a shaft (or a shaft): its whole drive system. A universal joint's far yoke is on the far shaft.
            var key = part;
            var joint = part.GetComponent<UniversalJoint>();
            if (joint != null && joint.Yoke != null && piece.IsChildOf(joint.Yoke)) key = joint.Yoke.gameObject;
            if (rotorOf.TryGetValue(key, out var rotor) || (key != part && rotorOf.TryGetValue(part, out rotor))) {
                var along = Vector3.Dot(hit.point - rotor.start, rotor.axis);
                return new Target { kind = Kind.Rotor, part = part, rotor = rotor, axis = rotor.axis.normalized, center = rotor.start + rotor.axis * along,
                    low = rotor.low - along, high = rotor.high - along };
            }
            return null;
        }

        // ------------------------------------------------------------------ turning

        private void StartDrag(Camera camera) {
            var t = pressed;
            pressed = null;
            if (t.part == null) return;
            string refusal = null;
            switch (t.kind) {
                case Kind.Rotor:
                    var system = GearTrain.SystemOf(t.rotor, GearTrain.Current());
                    run = system != null ? MotorRunner.Begin(system, null, out refusal) : null;
                    if (system == null) refusal = "it isn't on a shaft that turns";
                    break;
                case Kind.Hinge:
                    if (!t.hinge.BeginManual()) return;   // (it says why)
                    break;
                case Kind.Claw:
                    t.claw.BeginManual();
                    break;
                case Kind.Joint:
                    BeginJoint(t);
                    break;
            }
            if (refusal != null) {
                Interface.Interface.Say("Can't turn " + PartLabels.Short(t.part) + ": " + refusal, false);
                if (t.kind == Kind.Rotor && GearTrain.SystemOf(t.rotor, GearTrain.Current())?.jamParts is { } held) {   // V2 (build 219)
                    Highlights.Set("turn refused", held.Where(p => p != null && p.GetComponent<Screw>() != null), Highlights.Unpaired, true);
                    heldUntil = Time.unscaledTime + 8f;
                }
                Audio.Sounds.Play(Audio.Sounds.Error);
                return;
            }
            floorLoad = FloorStop.Holds ? new FloorStop.Load(PartsManager.FindLoadedObjects(), Vector3.zero, Quaternion.identity) : null;
            pressed = t;   // (kept as the target while dragging)
            dragging = true;
            raw = applied = 0f;
            blockedSaid = false;
            lastVector = Vector3.ProjectOnPlane(grab - t.center, t.axis);
            lastMouse = pressMouse;
        }

        private void Drag(Camera camera) {
            var t = pressed;
            if (t == null || t.part == null || t.part.IsDeleted()) { Stop(); return; }
            // The interface takes the mouse while turning (no box select, no click on the part when letting go).
            Overlay.Disc(Overlay.Mouse, 4000f, new Color(0f, 0f, 0f, 0f), true, 4);
            var mouse = Overlay.Mouse;
            var ray = camera.ScreenPointToRay(MouseInput.Position);
            var facing = Mathf.Abs(Vector3.Dot(ray.direction.normalized, t.axis));
            var radius = lastVector.magnitude;
            if (facing > 0.2f && radius > 0.05f) {
                // Round: where the mouse meets the plane square to the axle through the grabbed point.
                var plane = new Plane(t.axis, grab);
                if (plane.Raycast(ray, out var enter)) {
                    var v = Vector3.ProjectOnPlane(ray.GetPoint(enter) - t.center, t.axis);
                    if (v.magnitude > 0.02f) {
                        raw += Vector3.SignedAngle(lastVector, v, t.axis);
                        lastVector = v.normalized * Mathf.Max(radius, 0.05f);
                    }
                }
            }
            else {
                // Seen edge-on (or grabbed on the axle): along the way the grabbed point moves on screen.
                var r = Mathf.Max(radius, 0.3f);
                var outward = radius > 0.05f ? lastVector.normalized : Vector3.Cross(t.axis, camera.transform.forward).normalized;
                var tangent = Vector3.Cross(t.axis, outward).normalized;
                var at = t.center + outward * r;
                if (Overlay.ToScreen(at, out var s0) && Overlay.ToScreen(at + tangent * r, out var s1)) {
                    var screen = s1 - s0;   // the screen move of one radian
                    if (screen.sqrMagnitude > 1f) raw += Vector2.Dot(mouse - lastMouse, screen) / screen.sqrMagnitude * Mathf.Rad2Deg;
                }
            }
            lastMouse = mouse;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var free = keyboard != null && keyboard.shiftKey.isPressed;
            var step = TransformGizmo.TurnStep;
            var wanted = free ? raw : Mathf.Round(raw / step) * step;
            var delta = wanted - applied;
            var stalled = false;
            if (Mathf.Abs(delta) > 1e-4f) {
                var got = TurnAboveFloor(t, delta);
                applied += got;
                stalled = Mathf.Abs(got) < Mathf.Abs(delta) * 0.5f;
                if (Mathf.Abs(delta) > 1e-3f) lastSign = Mathf.Sign(delta);
            }
            // What it shows: the axle, the turn so far as an arc, and the number.
            DrawAxle(t, Theme.AccentHover, 2f);
            var arcRadius = Mathf.Max(lastVector.magnitude, 0.3f);
            var startDir = Quaternion.AngleAxis(-applied, t.axis) * (lastVector.sqrMagnitude > 1e-6f ? lastVector.normalized : Vector3.Cross(t.axis, Vector3.up).normalized);
            DrawArc(t, startDir, arcRadius, applied);
            string text;
            if (stalled && t.kind == Kind.Rotor && run != null && run.system.blocked != 0 && Mathf.Sign(delta / RatioOf(t)) == run.system.blocked)
                text = "The ratchet holds it this way";
            else if (stalled && t.kind == Kind.Joint) text = "It can't go further";
            else if (stalled) text = t.kind == Kind.Hinge ? "The leaves touch" : t.kind == Kind.Claw ? "As far as it goes" : "It's at the end of its travel";
            else text = t.kind switch {
                Kind.Hinge => t.hinge.Angle.ToString("0", CultureInfo.InvariantCulture) + "° between the leaves",
                Kind.Claw => Core.Units.Inches(t.claw.GapAt(t.claw.Opening) * Core.Units.MetersPerInch) + " open",
                _ => Mathf.Abs(applied) >= 360f ? (applied / 360f).ToString("0.00", CultureInfo.InvariantCulture) + " turns" : applied.ToString("0", CultureInfo.InvariantCulture) + "°",
            };
            Overlay.MouseText(text + (free ? "" : "  (Shift: free)"), stalled ? Theme.Warning : Theme.Accent, null, true);
            if (!MouseInput.LeftButton.isPressed) Stop();
        }

        private float RatioOf(Target t) => run != null && run.system.ratio.TryGetValue(t.rotor, out var k) ? k : 1f;

        // V2 (build 204, #43): with View > Keep parts above the floor, it stops where something would go under the floor.
        private FloorStop.Load floorLoad;

        private float TurnAboveFloor(Target t, float degrees) {
            if (floorLoad == null) return Turn(t, degrees);
            var floor = Mathf.Min(FloorStop.Height, floorLoad.LowNow()) - 1e-3f;
            var got = Turn(t, degrees);
            if (floorLoad.LowNow() >= floor) return got;
            got += Turn(t, -got);
            for (var part = degrees / 2f; Mathf.Abs(part) > 0.05f; part /= 2f) {
                var more = Turn(t, part);
                if (floorLoad.LowNow() >= floor) got += more;
                else got += more + Turn(t, -more);
            }
            return got;
        }

        // Turns the target by `degrees` about its axle; how far it went.
        private float Turn(Target t, float degrees) {
            switch (t.kind) {
                case Kind.Rotor: {
                    if (run == null) return 0f;
                    var k = RatioOf(t);
                    if (Mathf.Abs(k) < 1e-6f) return 0f;
                    var got = MotorRunner.Apply(run, degrees / k) * k;
                    if (Mathf.Abs(got) < Mathf.Abs(degrees) * 0.5f && run.system.blocked != 0 && !blockedSaid) blockedSaid = true;
                    return got;
                }
                case Kind.Hinge: {
                    var before = t.hinge.Angle;
                    t.hinge.ManualTo(before + degrees * t.hinge.Fold);
                    return (t.hinge.Angle - before) * t.hinge.Fold;
                }
                case Kind.Joint:
                    return TurnJoint(t, degrees);
                case Kind.Claw: {
                    var s = t.claw.Sides[t.side];
                    var before = t.claw.Opening;
                    // The sector turns sigma x opening about the part's up: a drag about the finger's pin
                    var up = Vector3.Dot(t.axis, t.claw.transform.up) >= 0f ? 1f : -1f;
                    t.claw.SetInstant(before + degrees * up / s.sigma);
                    return (t.claw.Opening - before) * s.sigma * up;
                }
            }
            return 0f;
        }

        private void Stop() {
            if (dragging && pressed != null) {
                switch (pressed.kind) {
                    case Kind.Rotor: if (run != null) MotorRunner.End(run); break;
                    case Kind.Hinge: if (pressed.hinge != null) pressed.hinge.EndManual(); break;
                    case Kind.Claw: if (pressed.claw != null) pressed.claw.EndManual(); break;
                    case Kind.Joint: EndJoint(); break;
                }
            }
            run = null;
            dragging = false;
            pressed = null;
        }

        // ------------------------------------------------------------------ the pivot ring (build 163)

        private static GameObject ringPart;
        private static long ringVersion = -1;
        private static Target ringTarget;

        // The selected part's pivot ring: drawn, and pressing it starts a turn. True while the mouse is on it.
        private bool PivotRing(Camera camera) {
            var part = Tools.SelectTool.SelectedPart;
            if (part == null || part.IsDeleted()) return false;
            if (part != ringPart || ringVersion != Dynamics.Version) {
                ringPart = part;
                ringVersion = Dynamics.Version;
                ringTarget = PivotOf(part);
            }
            var t = ringTarget;
            if (t == null) return false;
            // The ring: square to the axle through the pivot, passing round the part.
            var basis = Vector3.Cross(t.axis, Mathf.Abs(t.axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var basis2 = Vector3.Cross(t.axis, basis);
            var points = new List<Vector2>();
            var worldPoints = new List<Vector3>();
            for (var i = 0; i <= 64; i++) {
                var a = i * Mathf.PI * 2f / 64f;
                var w = t.center + (basis * Mathf.Cos(a) + basis2 * Mathf.Sin(a)) * t.ring;
                if (!Overlay.ToScreen(w, out var sp)) return false;
                points.Add(sp);
                worldPoints.Add(w);
            }
            var mouse = Overlay.Mouse;
            var best = -1;
            var bestDistance = 10f;
            for (var i = 0; i < 64; i++) {
                var d = Overlay.DistanceToSegment(mouse, points[i], points[i + 1]);
                if (d < bestDistance) { bestDistance = d; best = i; }
            }
            var hovered = best >= 0 && !MouseInput.LeftButton.isPressed;
            Overlay.Begin();
            var color = hovered ? Theme.AccentHover : Theme.Accent * new Color(1f, 1f, 1f, 0.8f);
            for (var i = 0; i < 64; i++) {
                Overlay.Line(points[i], points[i + 1], new Color(0f, 0f, 0f, 0.35f), hovered ? 6f : 5f);
                Overlay.Line(points[i], points[i + 1], color, hovered ? 3.5f : 2.5f, true, 9f);
            }
            if (Overlay.ToScreen(t.center, out var middle)) Overlay.Disc(middle, 3.5f, color);
            DrawAxle(t, color * new Color(1f, 1f, 1f, 0.6f), 1.5f);
            if (best < 0) return false;
            DrawCursor();
            if (MouseInput.LeftButton.wasPressedThisFrame) {
                pressed = t;
                pressMouse = mouse;
                grab = worldPoints[best];
            }
            return true;
        }

        // What a selected part turns about: its shaft, its hinge's pin, or the joint screw it hangs on.
        private static Target PivotOf(GameObject part) {
            Refresh();
            if (hingeOf.TryGetValue(part, out var hinge) || (part.TryGetComponent(out hinge) && hinge.Leaf != null)) {
                if (hinge != null && hinge.enabled && hinge.Leaf != null)
                    return new Target { kind = Kind.Hinge, part = part, hinge = hinge, axis = hinge.PinAxis, center = hinge.PinPoint, low = -1.3f, high = 1.3f, ring = RingRadius(part, hinge.PinPoint, hinge.PinAxis) };
            }
            if (rotorOf.TryGetValue(part, out var rotor)) {
                var middle = BoxOf(part).center;
                var along = Vector3.Dot(middle - rotor.start, rotor.axis);
                var center = rotor.start + rotor.axis * along;
                return new Target { kind = Kind.Rotor, part = part, rotor = rotor, axis = rotor.axis.normalized, center = center,
                    low = rotor.low - along, high = rotor.high - along, ring = RingRadius(part, center, rotor.axis) };
            }
            return JointOf(part);
        }

        private static Target JointOf(GameObject part) {
            if (Linkage.IsGrounded(part)) return null;
            var parts = PartsManager.FindLoadedObjects().Where(p => p != null && p.activeInHierarchy && !p.IsDeleted()).ToList();
            var mech = Linkage.Analyze(parts);
            var body = mech.bodies.FirstOrDefault(b => b.objects.Contains(part));
            if (body == null || body.grounded) return null;
            var own = mech.pins.Where(p => p.a == body || p.b == body).ToList();
            if (own.Count == 0) return null;
            var joined = new HashSet<Linkage.Body> { body };
            var reach = new Queue<Linkage.Body>(joined);
            while (reach.Count > 0) {
                var b = reach.Dequeue();
                foreach (var p in mech.pins)
                    if ((p.a == b || p.b == b) && joined.Add(p.Other(b))) reach.Enqueue(p.Other(b));
            }
            var frame = joined.FirstOrDefault(b => b.grounded) ?? joined.OrderByDescending(b => b.objects.Count).First();
            if (frame == body) return null;
            // The pin toward the frame (fewest joints away from it).
            var hops = new Dictionary<Linkage.Body, int> { [frame] = 0 };
            var queue = new Queue<Linkage.Body>();
            queue.Enqueue(frame);
            while (queue.Count > 0) {
                var b = queue.Dequeue();
                foreach (var p in mech.pins) {
                    if (p.a != b && p.b != b) continue;
                    var o = p.Other(b);
                    if (hops.ContainsKey(o)) continue;
                    hops[o] = hops[b] + 1;
                    queue.Enqueue(o);
                }
            }
            var pin = own.OrderBy(p => hops.TryGetValue(p.Other(body), out var h) ? h : 999).First();
            var axis = pin.axis.normalized;
            return new Target { kind = Kind.Joint, part = part, mech = mech, body = body, other = pin.Other(body), frame = frame, pin = pin, joined = joined.ToList(),
                axis = axis, center = pin.point, low = -1f, high = 1f, ring = RingRadius(part, pin.point, axis) };
        }

        private static float RingRadius(GameObject part, Vector3 center, Vector3 axis) {
            var box = BoxOf(part);
            var out1 = Vector3.ProjectOnPlane(box.center - center, axis).magnitude;
            var size = Vector3.ProjectOnPlane(box.extents, axis).magnitude;
            return Mathf.Clamp(Mathf.Max(out1, size * 0.7f), 0.75f, 9f);
        }

        private static Bounds BoxOf(GameObject part) {
            var box = new Bounds(part.transform.position, Vector3.zero);
            var first = true;
            foreach (var r in part.GetComponentsInChildren<MeshRenderer>()) {
                if (first) { box = r.bounds; first = false; }
                else box.Encapsulate(r.bounds);
            }
            return box;
        }

        // ------------------------------------------------------------------ turning a part on a joint screw

        private float jointTurned;
        private Quaternion jointFrameTurn = Quaternion.identity;
        private Vector3 jointFrameShift;
        private List<IElement> jointBefore;
        private List<GameObject> jointParts;

        private void BeginJoint(Target t) {
            // Fresh: the build may have changed since it was selected
            var fresh = JointOf(t.part);
            if (fresh != null) {
                t.mech = fresh.mech; t.body = fresh.body; t.other = fresh.other; t.frame = fresh.frame; t.pin = fresh.pin; t.joined = fresh.joined;
                t.axis = fresh.axis; t.center = fresh.center;
            }
            jointTurned = 0f;
            jointFrameTurn = Quaternion.identity;
            jointFrameShift = Vector3.zero;
            jointParts = t.joined.Where(b => b != t.frame).SelectMany(b => b.objects).Where(o => o != null).Distinct().ToList();
            jointBefore = jointParts.Select(o => (IElement)new ObjectElement(o)).ToList();
        }

        /// <summary>The widest gap a closed linkage may be left with after a step (inches).</summary>
        private const float JointGap = 0.03f;

        // Turns the joint's body about its pin (the body it's pinned to held, the rest following with its loops
        // closed), then puts the whole linkage back so the robot's frame stays where it is. How far it went.
        private float TurnJoint(Target t, float degrees) {
            if (t.mech == null) return 0f;
            var saved = t.joined.Select(b => (b, b.turn, b.shift)).ToList();
            var (lastTurn, lastShift) = (jointFrameTurn, jointFrameShift);
            // back into the frame of the body it's pinned to
            foreach (var b in t.joined) b.Set(Quaternion.Normalize(lastTurn * b.turn), lastTurn * b.shift + lastShift, false);
            var total = jointTurned + degrees;
            var q = Quaternion.AngleAxis(total, t.pin.axis);
            t.other.Set(t.other.turn, t.other.shift, false);
            t.body.Set(Quaternion.Normalize(t.other.turn * q), t.other.Map(t.pin.point) - t.other.turn * q * t.pin.point);
            var still = new HashSet<Linkage.Body>(t.mech.bodies.Where(b => b.grounded || !t.joined.Contains(b))) { t.other };
            Linkage.Follow(t.mech, new[] { t.body }, still);
            var rebase = !still.Contains(t.frame);
            if (rebase) {
                jointFrameTurn = Quaternion.Normalize(t.frame.turn);
                jointFrameShift = t.frame.shift;
            }
            var back = Quaternion.Inverse(jointFrameTurn);
            foreach (var b in t.joined) b.Set(Quaternion.Normalize(back * b.turn), back * (b.shift - jointFrameShift));
            var widest = 0f;
            foreach (var p in t.mech.pins) {
                if (Linkage.LastConnectors.Contains(p.a) || Linkage.LastConnectors.Contains(p.b)) continue;
                widest = Mathf.Max(widest, (p.a.Map(p.point) - p.b.Map(p.point)).magnitude);
            }
            if (widest > JointGap) {
                foreach (var (b, turn, shift) in saved) b.Set(turn, shift);
                (jointFrameTurn, jointFrameShift) = (lastTurn, lastShift);
                return 0f;
            }
            jointTurned = total;
            return degrees;
        }

        private void EndJoint() {
            if (jointBefore == null) return;
            if (Mathf.Abs(jointTurned) > 1e-3f) {
                StateSystem.AddElements(jointBefore);
                StateSystem.AddState(new State(jointParts.Where(o => o != null).Select(o => (IElement)new ObjectElement(o)).ToList()));
            }
            jointBefore = null;
            jointParts = null;
        }

        // ------------------------------------------------------------------ drawing

        private static void DrawAxle(Target t, Color color, float width) {
            var a = t.center + t.axis * (t.low - 0.25f);
            var b = t.center + t.axis * (t.high + 0.25f);
            if (!Overlay.ToScreen(a, out var sa) || !Overlay.ToScreen(b, out var sb)) return;
            // dashed
            var length = (sb - sa).magnitude;
            if (length < 1f) return;
            var dir = (sb - sa) / length;
            for (var d = 0f; d < length; d += 12f) Overlay.Line(sa + dir * d, sa + dir * Mathf.Min(d + 7f, length), color, width);
        }

        private static void DrawArc(Target t, Vector3 from, float radius, float degrees) {
            var steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(degrees) / 6f), 2, 120);
            var shown = Mathf.Clamp(degrees, -359f, 359f);
            Vector2? last = null;
            for (var i = 0; i <= steps; i++) {
                var p = t.center + Quaternion.AngleAxis(shown * i / steps, t.axis) * from * radius;
                if (!Overlay.ToScreen(p, out var s)) return;
                if (last.HasValue) Overlay.Line(last.Value, s, Theme.AccentHover, 2.5f);
                last = s;
            }
            if (Overlay.ToScreen(t.center + from * radius, out var start)) Overlay.Disc(start, 3f, Theme.AccentHover);
        }

        // A small turn cursor beside the mouse: an arc with an arrowhead at each end.
        private static void DrawCursor() {
            var c = Overlay.Mouse + new Vector2(20f, -20f);
            const float r = 9f;
            Vector2 P(float deg) => c + new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * r;
            var shadow = new Color(0f, 0f, 0f, 0.55f);
            for (var pass = 0; pass < 2; pass++) {
                var color = pass == 0 ? shadow : Color.white;
                var width = pass == 0 ? 4f : 2f;
                for (var a = 20f; a < 250f; a += 15f) Overlay.Line(P(a), P(Mathf.Min(a + 15f, 250f)), color, width);
                Overlay.Arrowhead(P(14f), P(30f), color, pass == 0 ? 9f : 7f, pass == 0 ? 9f : 7f);
                Overlay.Arrowhead(P(256f), P(240f), color, pass == 0 ? 9f : 7f, pass == 0 ? 9f : 7f);
            }
        }
    }
}
