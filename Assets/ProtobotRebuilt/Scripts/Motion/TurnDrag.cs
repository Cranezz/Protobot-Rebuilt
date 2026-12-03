using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Interface;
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

        private enum Kind { Rotor, Hinge, Claw }

        private class Target {
            public Kind kind;
            public GameObject part;
            public Rotor rotor;
            public HingePart hinge;
            public ClawMotion claw;
            public int side;            // the claw's side grabbed
            public Vector3 axis, center;
            public float low, high;     // the axle's drawn stretch (along axis from center)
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

        private void Update() {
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
            }
            if (refusal != null) {
                Interface.Interface.Say("Can't turn " + PartLabels.Short(t.part) + ": " + refusal, false);
                Audio.Sounds.Play(Audio.Sounds.Error);
                return;
            }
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
                var got = Turn(t, delta);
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
                }
            }
            run = null;
            dragging = false;
            pressed = null;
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
