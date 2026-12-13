using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Tools {
    // V2: the Bend tool (key 7): bends high strength shafts, standoffs, plates, plastic pieces and the rubber link (in its
    // rubber), smooth (PartBend: one undo step, saved with the build).
    // V2 (build 175, the owner: "confusing and messy, make it like a professional CAD program"): laid out like a CAD
    // bend feature (SolidWorks' Sketched Bend, Onshape's and Fusion's bends):
    //  - Hover a part: its bend line follows the mouse with the distance from end A; hovering a bend already made says
    //    "Edit bend N". Click: a new bend there (or that bend, to change it).
    //  - A property panel on the left with OK / Cancel: the bend line's position (from end A or end B), the angle (with
    //    45/90/135/180), the direction (shafts and standoffs; plates flip), the inside radius, which end keeps still
    //    (Auto, End A, End B), the part's bends (Edit / Delete), Aim at a point, Straighten.
    //  - In the view: the bend line across the part, a dimension from the measured end to it (drag the arrow on the line
    //    to slide it, click the value to type), the angle as an arc from straight with one handle (drag it; click the
    //    value to type), shafts' direction ring, the ends tagged A and B with "fixed" on the one that keeps still, and the
    //    side that moves drawn orange with the parts fastened to it moving with the preview.
    //  - Enter = OK, Esc = Cancel (a drag first), 1/16" and 5° steps (Shift free).
    public class BendTool : MonoBehaviour {
        private static BendTool active;

        private GameObject part;
        private int editing = -1;          // the saved bend being changed (its index in SavedBends), or -1 for a new one
        private float center;              // the bend line (the middle of the bend), inches from end A
        private float angle, toward;
        private static float radiusScale = 1.5f;   // the inside radius, in part thicknesses
        private const float MinRadiusScale = 0.5f;
        private const float AngleLimit = 180f, LinkAngleLimit = 120f;
        private static bool measureFromB;
        private static int keep;           // which end keeps still: 0 auto, 1 end A, 2 end B

        private enum Handle { None, Position, Angle, Direction }
        private Handle hovered, dragging;
        private float dragFrom, dragSwept, lastMouseAngle;
        private Vector2 dragPress;
        private Vector3 dragCenter, dragAxis;

        private PartBend.Plan plan;
        private bool aiming;
        private const string HighlightOwner = "Bend";

        private static readonly Color LineColor = new(0.35f, 0.72f, 1f);
        private static readonly Color AngleColor = new(0.32f, 0.62f, 1f);
        private static readonly Color DirectionColor = new(0.35f, 0.85f, 0.45f);
        private static readonly Color MovingColor = new(1f, 0.55f, 0.15f);
        private static readonly Color FixedColor = new(0.62f, 0.66f, 0.72f);

        [RuntimeInitializeOnLoadMethod]
        private static void Register() {
            ToolRail.RegisterOptions("Bend", BuildOptions);
            ToolRail.RegisterBusy("Bend", () => active != null && active.part != null);
        }

        private void OnEnable() {
            active = this;
            part = null;
            aiming = false;
            hovered = dragging = Handle.None;
            var selected = SelectTool.SelectedPart;
            Motion.ToolBlock.Push();   // clicks bend, they don't select (the selection tint hid the moving side)
            if (PartBend.IsBendable(selected)) Begin(selected, null);
        }

        private void OnDisable() {
            Cancel(false);
            if (active == this) active = null;
            RingDial.Clear();
            HidePanel();
            Motion.ToolBlock.Pop();
        }

        // ------------------------------------------------------------------ the part and the bend being set

        private bool Link => PartBend.IsLink(part);
        private Mesh Straight => PartBend.Straight(part);
        private float Length => PartBend.Frame(part, Straight).length;
        private float Thickness => PartBend.Thickness(part, Straight);
        private bool Plate => PartBend.IsPlate(part);
        private float HalfWidth => Plate ? PartBend.Width(part, Straight) / 2f : Thickness / 2f;
        private float Radius => Mathf.Max(0.02f, Thickness * radiusScale);
        private float MaxRadius => Mathf.Max(Thickness * 8f, 6f);
        private float Limit => Link ? LinkAngleLimit : AngleLimit;
        private int Axis => PartBend.Frame(part, Straight).axis;

        private static float Arc(PartBend.Bend bend) => bend.radius * Mathf.Abs(bend.angle) * Mathf.Deg2Rad;
        private float ArcNow => Radius * Mathf.Abs(angle) * Mathf.Deg2Rad;
        private float Start => center - ArcNow / 2f;

        private PartBend.Bend Make(float a, float t) {
            if (Link) return PartBend.LinkBend(part, a, t);
            var radius = Radius;
            return new PartBend.Bend { start = center - radius * Mathf.Abs(a) * Mathf.Deg2Rad / 2f, angle = a, toward = t, radius = radius };
        }

        private PartBend.Bend Current => Make(angle, toward);

        /// <summary>The part's bends without the one being changed.</summary>
        private List<PartBend.Bend> Others() {
            var saved = PartBend.SavedBends(part);
            if (editing >= 0 && editing < saved.Count) saved.RemoveAt(editing);
            return saved;
        }

        /// <summary>The bends as previewed: the others and this one.</summary>
        private List<PartBend.Bend> Shown() {
            var bends = Others();
            if (Mathf.Abs(angle) > 0.01f) bends.Add(Current);
            return bends;
        }

        private float SnapCenter(float s, bool free) {
            if (!free) s = Mathf.Round(s * 16f) / 16f;
            return Mathf.Clamp(s, 0.05f, Mathf.Max(0.05f, Length - 0.05f));
        }

        private static bool Shift => Keyboard.current != null && Keyboard.current.shiftKey.isPressed;

        private void Begin(GameObject target, Vector3? at) {
            part = target;
            editing = -1;
            angle = 0f;
            toward = Plate ? PartBend.PlateToward(part) : 0f;   // a plate bends about its thin side
            aiming = false;
            var saved = PartBend.SavedBends(part);
            if (Link) center = PartBend.LinkRubber(part).start + PartBend.LinkRubber(part).length / 2f;
            else {
                var s = at.HasValue ? PartBend.Along(part, at.Value, saved) : Length / 2f;
                var hit = BendAt(saved, s);
                if (hit >= 0) {
                    EditBend(hit);
                    return;
                }
                center = SnapCenter(s, Shift);
            }
            plan = null;
            Preview();
            Changed();
        }

        // The saved bend whose curve is at s (with a little room round thin ones), or -1.
        private static int BendAt(List<PartBend.Bend> saved, float s) {
            // A tight bend is a sliver (0.07" on a plate): within 3/16" of it counts, nearest wins.
            var best = -1;
            var bestGap = 0.19f;
            for (var i = 0; i < saved.Count; i++) {
                var b = saved[i];
                var gap = s < b.start ? b.start - s : Mathf.Max(0f, s - (b.start + Arc(b)));
                if (gap <= bestGap) { best = i; bestGap = gap; }
            }
            return best;
        }

        private void EditBend(int index) {
            var saved = PartBend.SavedBends(part);
            if (index < 0 || index >= saved.Count) return;
            PartBend.Restore(plan);
            plan = null;
            var b = saved[index];
            editing = index;
            angle = b.angle;
            toward = b.toward;
            if (!Link) radiusScale = Mathf.Max(0.05f, b.radius / Mathf.Max(1e-4f, Thickness));
            center = b.start + Arc(b) / 2f;
            Preview();
            Changed();
        }

        private void Cancel(bool sound) {
            if (part != null && !part.IsDeleted()) {
                PartBend.Restore(plan);
                PartBend.Show(part, PartBend.SavedBends(part));
            }
            plan = null;
            previewWanted = false;
            Motion.Highlights.Clear(HighlightOwner);
            highlighted = null;
            var had = part != null;
            part = null;
            editing = -1;
            aiming = false;
            dragging = Handle.None;
            CloseField();
            if (sound && had) Audio.Sounds.Play(Audio.Sounds.Tick);
            Changed();
        }

        // The preview: the part bent as set, and the side that moves (with what's fastened to it) moved to match. Made
        // once at the end of the frame (a drag asks several times a frame), without cooking the collider.
        private bool previewWanted;
        private PartBend.Plan highlighted;

        private void Preview() => previewWanted = true;

        private void LateUpdate() {
            if (!previewWanted) return;
            previewWanted = false;
            PreviewNow();
        }

        private void PreviewNow() {
            if (part == null) return;
            var saved = PartBend.SavedBends(part);
            var bends = Shown();
            var cut = Link ? center : Mathf.Max(0f, Start);
            if (plan == null || plan.part != part || Mathf.Abs(plan.cut - cut) > 1e-4f || planKeep != keep) {
                PartBend.Restore(plan);
                plan = PartBend.MakePlan(part, cut, keep);
                planKeep = keep;
            }
            PartBend.Pause(plan);
            PartBend.Pose(plan, saved, bends);
            PartBend.Show(part, bends, true);
            if (highlighted != plan) {
                highlighted = plan;
                Motion.Highlights.Set(HighlightOwner, plan.movers, MovingColor, true);
            }
        }

        private int planKeep = -1;

        /// <summary>A reason the bend can't be made as set, or null.</summary>
        private string Problem() {
            if (part == null) return "Click a part to bend";
            if (Link) return null;
            var bend = Current;
            if (Mathf.Abs(angle) < 0.01f) return null;
            if (bend.start < 0.02f) return "The bend runs off end A: move it along or make it tighter";
            if (bend.start + Arc(bend) > Length - 0.02f) return "The bend runs off end B: move it along or make it tighter";
            if (Others().Any(b => bend.start < b.start + Arc(b) + 0.02f && b.start < bend.start + Arc(bend) + 0.02f))
                return "It runs into another bend: move it along the part";
            return null;
        }

        private void Ok() {
            if (part == null) return;
            if (Mathf.Abs(angle) < 0.5f && editing < 0) {
                Interface.Interface.Say("Set an angle first (drag the blue handle or type it)", false);
                return;
            }
            var problem = Problem();
            if (problem != null) {
                Interface.Interface.Say(problem, false);
                return;
            }
            var after = Others();
            if (Mathf.Abs(angle) >= 0.5f) after.Add(Current);   // an edited bend set to 0° is taken out
            var cut = Link ? center : Mathf.Max(0f, Start);
            PartBend.Restore(plan);
            plan = null;
            PartBend.Show(part, PartBend.SavedBends(part));
            PartBend.ChangeBends(part, after, cut, keep);
            Audio.Sounds.Play(Audio.Sounds.Clack);
            Cancel(false);
            SelectionSystem.HoverSelector.Changes++;
        }

        private void DeleteBend(int index) {
            if (part == null) return;
            var saved = PartBend.SavedBends(part);
            if (index < 0 || index >= saved.Count) return;
            var cut = saved[index].start;
            PartBend.Restore(plan);
            plan = null;
            PartBend.Show(part, saved);
            saved.RemoveAt(index);
            PartBend.ChangeBends(part, saved, cut, keep);
            Audio.Sounds.Play(Audio.Sounds.Clack);
            if (editing == index) {   // the bend being edited is gone: nothing left to edit
                Cancel(false);
                return;
            }
            if (editing > index) editing--;
            Preview();
            Changed();
        }

        private void Straighten() {
            if (part == null) return;
            var saved = PartBend.SavedBends(part);
            if (saved.Count == 0) {
                Interface.Interface.Say("It's straight already", false);
                return;
            }
            PartBend.Restore(plan);
            plan = null;
            PartBend.Show(part, saved);
            editing = -1;
            angle = 0f;
            PartBend.ChangeBends(part, new List<PartBend.Bend>(), saved.Min(b => b.start), keep);
            Audio.Sounds.Play(Audio.Sounds.Clack);
            Preview();
            Changed();
        }

        // ------------------------------------------------------------------ setting values (panel, typing, tests)

        private void SetPosition(float fromEnd) {
            var s = measureFromB ? Length - fromEnd : fromEnd;
            center = SnapCenter(s, true);
            Preview();
            Changed();
        }

        private void SetAngle(float degrees) {
            angle = Mathf.Clamp(degrees, -Limit, Limit);
            Preview();
            Changed();
        }

        private void SetRadius(float inches) {
            radiusScale = Mathf.Clamp(inches, Thickness * MinRadiusScale, MaxRadius) / Mathf.Max(1e-4f, Thickness);
            Preview();
            Changed();
        }

        private void SetToward(float degrees) {
            toward = Mathf.Repeat(degrees, 360f);
            Preview();
            Changed();
        }

        private void Flip() {
            if (Plate) angle = -angle;
            else toward = Mathf.Repeat(toward + 180f, 360f);
            Preview();
            Changed();
        }

        private void SetKeep(int which) {
            keep = which;
            Preview();
            Changed();
        }

        private float PositionShown => measureFromB ? Length - center : center;

        // ------------------------------------------------------------------ aiming at a point

        // The bend (angle and which way) that points the moving end straight at the target: a coarse search over
        // every way and angle, then finer round the best. Returns how far the end's line passes from the target.
        private float AimAt(Vector3 target) {
            var original = radiusScale;
            var bestScale = radiusScale;
            float bestMiss = float.MaxValue, bestAngle = angle, bestToward = toward;
            var scales = Link ? new[] { radiusScale } : new[] { radiusScale, 1.5f, 1f, 0.75f, MinRadiusScale }.Where(x => x <= radiusScale + 1e-4f).Distinct().ToArray();
            foreach (var scale in scales) {
                radiusScale = scale;
                var miss = AimWith(target);
                if (miss < bestMiss - 0.005f) {
                    bestMiss = miss;
                    bestScale = scale;
                    bestAngle = angle;
                    bestToward = toward;
                }
                if (bestMiss < 0.02f) break;
            }
            radiusScale = bestMiss < 1e5f ? bestScale : original;
            angle = bestAngle;
            toward = bestToward;
            return bestMiss;
        }

        private float AimWith(Vector3 target) {
            var others = Others();
            var saved = PartBend.SavedBends(part);
            float Miss(float a, float t) {
                var bend = Make(a, t);
                if (!Link && (bend.start < 0.02f || bend.start + Arc(bend) > Length - 0.02f)) return 1e6f;
                var bends = new List<PartBend.Bend>(others) { bend };
                var (point, direction) = PartBend.EndRay(plan, saved, bends);
                var to = target - point;
                var ahead = Vector3.Dot(to, direction);
                if (ahead < 0.05f) return 1e6f;
                return Vector3.Cross(to, direction.normalized).magnitude + a * 1e-5f;   // the smaller angle on a tie
            }
            float bestA = 0f, bestT = toward, best = float.MaxValue;
            var ways = Plate ? new[] { toward } : Enumerable.Range(0, 72).Select(i => i * 5f).ToArray();
            foreach (var t in ways)
                for (var a = Plate ? -Limit : 1f; a <= Limit; a += 1f) {
                    if (Mathf.Abs(a) < 0.5f) continue;
                    var m = Miss(a, t);
                    if (m < best) {
                        best = m;
                        bestA = a;
                        bestT = t;
                    }
                }
            for (var pass = 0; pass < 2; pass++) {
                var tStep = Plate ? 0f : pass == 0 ? 0.5f : 0.05f;
                var aStep = pass == 0 ? 0.1f : 0.01f;
                var (a0, t0) = (bestA, bestT);
                for (var ti = -10; ti <= 10; ti++) {
                    if (Plate && ti != 0) continue;
                    var t = t0 + tStep * ti;
                    for (var a = Mathf.Max(-Limit, a0 - aStep * 10f); a <= Mathf.Min(Limit, a0 + aStep * 10f); a += aStep) {
                        if (Mathf.Abs(a) < 0.5f) continue;
                        var m = Miss(a, t);
                        if (m < best) {
                            best = m;
                            bestA = a;
                            bestT = Mathf.Repeat(t, 360f);
                        }
                    }
                }
            }
            if (best >= 1e5f) return best;
            angle = bestA;
            toward = bestT;
            return best;
        }

        private void UpdateAiming() {
            Overlay.Begin();
            if (MouseInput.overUI || !MouseInput.withinScreen) return;
            var feature = FeaturePicker.Pick();
            FeaturePicker.DrawHover(feature, Theme.Accent);
            var saved = PartBend.SavedBends(part);
            var (end, _) = plan != null ? PartBend.EndRay(plan, saved, Shown()) : (Vector3.zero, Vector3.zero);
            if (feature.Valid && plan != null) Overlay.Line(end, feature.point, new Color(MovingColor.r, MovingColor.g, MovingColor.b, 0.7f), 1.5f);
            Overlay.MouseText(feature.Valid ? "Point the moving end at this " + feature.Describe().ToLowerInvariant() : "Click the point the moving end should point at (Esc: back)", Color.white);
            if (!MouseInput.LeftButton.wasPressedThisFrame || !feature.Valid) return;
            aiming = false;
            var miss = AimAt(feature.point);
            if (miss >= 1e5f) {
                Interface.Interface.Say("The moving end can't turn to face that point (it's behind it): pick a point ahead of the bend", false);
                Changed();
                return;
            }
            Preview();
            Audio.Sounds.Play(Audio.Sounds.Tick);
            if (miss > 0.05f)
                Interface.Interface.Say("It can only get within " + Inch.Format(miss) + " of pointing at it from here: move the bend or change the radius", false);
            Changed();
        }

        // ------------------------------------------------------------------ every frame

        private void Update() {
            if (Motion.Sandbox.Running) {
                HidePanel();
                return;
            }
            var keyboard = Keyboard.current;
            if (part != null && part.IsDeleted()) {
                part = null;
                plan = null;
                editing = -1;
                Motion.Highlights.Clear(HighlightOwner);
                Changed();
            }
            UpdatePanel();
            UpdateOptions();
            if (part == null) {
                Pick();
                return;
            }
            var typing = InputEvents.TextInput.IsTyping;
            if (keyboard != null && !typing) {
                if (keyboard.escapeKey.wasPressedThisFrame) {
                    if (field != null) CloseField();
                    else if (aiming) {
                        aiming = false;
                        Changed();
                    }
                    else if (dragging != Handle.None) {
                        if (dragging == Handle.Angle) angle = dragFrom;
                        else if (dragging == Handle.Direction) toward = dragFrom;
                        else center = dragFrom;
                        dragging = Handle.None;
                        RingDial.Clear();
                        Preview();
                        Changed();
                    }
                    else Cancel(true);
                    return;
                }
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) {
                    Ok();
                    return;
                }
            }
            if (aiming) {
                UpdateAiming();
                return;
            }
            DrawAndDrag();
        }

        // Before a part is chosen: the bend line where the mouse is along a bendable part, or the bend it's over.
        private void Pick() {
            var camera = Overlay.ViewCamera;
            if (camera == null || MouseInput.overUI || !MouseInput.withinScreen) return;
            // V2 (build 185): a part's holes count as the part (the mouse over a plate's hole picked nothing)
            if (!Physics.Raycast(camera.ScreenPointToRay(MouseInput.Position), out var hit, Mathf.Infinity, LayerMask.GetMask("Default", "HoleCollisions"))) {
                if (MouseInput.LeftButton.wasPressedThisFrame) Interface.Interface.Say("Click an HS shaft, a standoff, a plate, a plastic piece or a rubber link", false);
                return;
            }
            var target = FeaturePicker.PartOf(hit.collider.gameObject);
            if (!PartBend.IsBendable(target)) {
                if (MouseInput.LeftButton.wasPressedThisFrame)
                    Interface.Interface.Say("Only high strength shafts, standoffs, plates, plastic pieces and the rubber link bend", false);
                return;
            }
            var previous = part;
            var previousToward = toward;
            part = target;   // for the helpers
            toward = Plate ? PartBend.PlateToward(part) : 0f;
            var saved = PartBend.SavedBends(part);
            var s = PartBend.Along(part, hit.point, saved);
            var over = Link ? -1 : BendAt(saved, s);
            Overlay.Begin();
            if (over >= 0) {
                var b = saved[over];
                DrawZone(saved, b.start, b.start + Arc(b), Theme.Accent);
                Overlay.MouseText("Edit bend " + (over + 1) + " (" + Degrees(Mathf.Abs(b.angle)) + ")", Color.white);
            }
            else {
                var c = Link ? PartBend.LinkRubber(part).start + PartBend.LinkRubber(part).length / 2f : SnapCenter(s, Shift);
                DrawBendLine(saved, c, LineColor, 2f);
                Overlay.MouseText(Link ? "Bend the rubber link" : "New bend: " + Inch.Format(measureFromB ? Length - c : c) + " from end " + (measureFromB ? "B" : "A"), Color.white);
            }
            part = previous;
            toward = previousToward;
            if (MouseInput.LeftButton.wasPressedThisFrame) Begin(target, hit.point);
        }

        private static string Degrees(float d) => d.ToString("0.#", CultureInfo.InvariantCulture) + "°";

        // ---- drawing helpers (the part's current frame and bends: the preview's)

        private Vector3 PointAt(IList<PartBend.Bend> bends, float s) => PartBend.ToWorld(part, PartBend.CenterAt(part, s, bends).point);

        // The bend line across the part (a plate's width), or a ring round a shaft.
        private void DrawBendLine(IList<PartBend.Bend> bends, float s, Color color, float width) {
            var (local, turn) = PartBend.CenterAt(part, s, bends);
            var at = PartBend.ToWorld(part, local);
            var (alongLocal, _, aboutLocal) = PartBend.DirectionsOn(part, toward);
            var along = part.transform.rotation * (turn * alongLocal);
            var about = part.transform.rotation * (turn * aboutLocal);
            if (Plate) {
                var w = HalfWidth + 0.12f;
                Overlay.Line(at - about * w, at + about * w, color, width);
            }
            else Overlay.WorldCircle(at, along, HalfWidth + 0.03f, color, width);
        }

        // A stretch of the part (a bend's curve) drawn along its middle line.
        private void DrawZone(IList<PartBend.Bend> bends, float from, float to, Color color) {
            Vector2? last = null;
            for (var i = 0; i <= 12; i++) {
                if (!Overlay.ToScreen(PointAt(bends, Mathf.Lerp(from, to, i / 12f)), out var p)) continue;
                if (last.HasValue) Overlay.Line(last.Value, p, color, 6f);
                last = p;
            }
            DrawBendLine(bends, from, color, 2f);
            DrawBendLine(bends, to, color, 2f);
        }

        private void DrawAndDrag() {
            var camera = Overlay.ViewCamera;
            if (camera == null) return;
            var bends = Shown();
            Overlay.Begin();
            var mouse = Overlay.Mouse;
            var perPixel = MirrorTool.PerPixel(camera, PointAt(bends, center));

            // The bend: its curve (if bent), its line, and the position dimension from the measured end.
            var arc = Link ? 0f : ArcNow;
            if (arc > 1e-3f) DrawZone(bends, Start, Start + arc, new Color(LineColor.r, LineColor.g, LineColor.b, 0.55f));
            DrawBendLine(bends, center, Lit(Handle.Position, LineColor), Lit(Handle.Position) ? 3f : 2f);
            List<Vector2> positionHandle = null;
            if (!Link) positionHandle = DrawPosition(bends, perPixel);

            // The angle: an arc from straight to where the end now points, with its handle, at the bend's start.
            var startS = Link ? center : Mathf.Max(0f, Start);
            var before = Others();
            var (local, turn) = PartBend.CenterAt(part, startS, bends);
            var pivot = PartBend.ToWorld(part, local);
            var (alongLocal, towardLocal, aboutLocal) = PartBend.DirectionsOn(part, toward);
            var along = part.transform.rotation * (turn * alongLocal);
            var towardWorld = part.transform.rotation * (turn * towardLocal);
            var about = part.transform.rotation * (turn * aboutLocal);
            var arcRadius = Mathf.Max(HalfWidth * 2.2f, 70f * perPixel);
            var arcPoints = new List<Vector2>();
            var fan = new List<Vector2>();
            if (Overlay.ToScreen(pivot, out var pivotAt)) fan.Add(pivotAt);
            var steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(angle) / 4f));
            for (var i = 0; i <= steps; i++) {
                var dir = Quaternion.AngleAxis(angle * i / steps, about) * along;
                if (Overlay.ToScreen(pivot + dir * arcRadius, out var p)) {
                    arcPoints.Add(p);
                    fan.Add(p);
                }
            }
            if (fan.Count > 2 && Mathf.Abs(angle) > 0.5f) Overlay.Fan(fan, new Color(AngleColor.r, AngleColor.g, AngleColor.b, 0.16f));
            // The straight line it started from (dashed) and the arc.
            var straightEnd = pivot + along * arcRadius;
            if (Overlay.ToScreen(straightEnd, out var straightAt) && fan.Count > 0) Dashed(fan[0], straightAt, new Color(1f, 1f, 1f, 0.45f));
            for (var i = 1; i < arcPoints.Count; i++) Overlay.Line(arcPoints[i - 1], arcPoints[i], Lit(Handle.Angle, AngleColor), Lit(Handle.Angle) ? 3f : 2f);
            var handleWorld = pivot + Quaternion.AngleAxis(angle, about) * along * arcRadius;
            var handleAt = Vector2.zero;
            var handleShown = Overlay.ToScreen(handleWorld, out handleAt);
            if (handleShown) {
                if (fan.Count > 0) Overlay.Line(fan[0], handleAt, new Color(AngleColor.r, AngleColor.g, AngleColor.b, 0.8f), 1.5f);
                Overlay.Disc(handleAt, Lit(Handle.Angle) ? 9f : 7f, Lit(Handle.Angle, AngleColor));
                Overlay.Ring(handleAt, Lit(Handle.Angle) ? 9f : 7f, Color.white, 1.5f);
            }
            // The ends, A and B: which keeps still and which moves (kept clear of the angle handle).
            DrawEnds(bends, handleShown ? handleAt : (Vector2?)null);

            // The angle's value by the arc's middle: click to type.
            var midDir = Quaternion.AngleAxis(angle / 2f, about) * along;
            if (Overlay.ToScreen(pivot + midDir * arcRadius * 1.3f, out var labelAt))
                Overlay.Text(labelAt, Degrees(Mathf.Abs(angle)), AngleColor, () => OpenField(labelAt, Degrees(Mathf.Abs(angle)).TrimEnd('°'), true, SetAngleTyped), false);

            // Shafts and standoffs: which way round the part it bends (a ring round it, a dot where it goes).
            List<Vector2> directionLine = null;
            if (!Plate && !Link) {
                var ringRadius = Mathf.Max(HalfWidth * 1.8f, 40f * perPixel);
                directionLine = Overlay.WorldCircle(pivot, along, ringRadius, new Color(DirectionColor.r, DirectionColor.g, DirectionColor.b, Lit(Handle.Direction) ? 1f : 0.55f), Lit(Handle.Direction) ? 3f : 1.5f, true);
                if (Overlay.ToScreen(pivot + towardWorld * ringRadius, out var towardAt)) Overlay.Disc(towardAt, 5.5f, DirectionColor);
            }

            if (dragging == Handle.None) {
                hovered = Handle.None;
                if (!(MouseInput.LeftButton.isPressed && !MouseInput.LeftButton.wasPressedThisFrame) && !MouseInput.overUI) {
                    var best = 10f;
                    if (handleShown && Vector2.Distance(mouse, handleAt) < 14f) {
                        best = 0f;
                        hovered = Handle.Angle;
                    }
                    void Try(List<Vector2> line, Handle h, float within) {
                        if (line == null || line.Count < 2) return;
                        var d = Overlay.DistanceTo(line, mouse);
                        if (d < within && d < best) {
                            best = d;
                            hovered = h;
                        }
                    }
                    Try(positionHandle, Handle.Position, 12f);
                    Try(arcPoints, Handle.Angle, 8f);
                    Try(directionLine, Handle.Direction, 8f);
                }
                if (hovered != Handle.None) {
                    var tip = hovered == Handle.Angle ? "Drag: bend angle (5° steps, Shift free)"
                        : hovered == Handle.Direction ? "Drag: which way it bends (15° steps, Shift free)"
                        : "Drag: move the bend line (1/16\" steps, Shift free)";
                    Overlay.MouseText(tip, Color.white);
                    if (MouseInput.LeftButton.wasPressedThisFrame) {
                        var axis = hovered == Handle.Angle ? about : along;
                        StartDrag(hovered, hovered == Handle.Position ? PointAt(bends, center) : pivot, axis);
                    }
                }
                else if (MouseInput.LeftButton.wasPressedThisFrame && !MouseInput.overUI && MouseInput.withinScreen && field == null) {
                    // A click on one of this part's other bends edits it; another bendable part: start there when
                    // nothing has been changed yet.
                    if (Physics.Raycast(camera.ScreenPointToRay(MouseInput.Position), out var hit, Mathf.Infinity, LayerMask.GetMask("Default", "HoleCollisions"))) {
                        var target = FeaturePicker.PartOf(hit.collider.gameObject);
                        var untouched = Mathf.Abs(angle) < 0.01f && editing < 0;
                        if (target == part && !Link) {
                            var saved = PartBend.SavedBends(part);
                            var at = BendAt(saved, PartBend.Along(part, hit.point, saved));
                            if (at >= 0 && at != editing && untouched) EditBend(at);
                        }
                        else if (target != part && PartBend.IsBendable(target)) {
                            if (untouched) {
                                Cancel(false);
                                Begin(target, hit.point);
                            }
                            else Interface.Interface.Say("Press OK or Cancel on this bend first", false);
                        }
                    }
                }
                return;
            }

            // Dragging a handle.
            if (!MouseInput.LeftButton.isPressed) {
                dragging = Handle.None;
                RingDial.Clear();
                Changed();
                return;
            }
            if (dragging == Handle.Position) {
                var moved = MirrorTool.AlongLine(camera, dragCenter, dragAxis);
                var s = SnapCenter(dragFrom + moved, Shift);
                if (Mathf.Abs(s - center) > 1e-4f) {
                    center = s;
                    Preview();
                    Changed();
                }
                return;
            }
            var now = MouseAngle(camera, dragCenter, dragAxis);
            dragSwept += Mathf.DeltaAngle(lastMouseAngle, now);
            lastMouseAngle = now;
            var step = dragging == Handle.Angle ? 5f : 15f;
            var raw = dragFrom + dragSwept;
            var value = Shift ? Mathf.Round(raw * 2f) / 2f : Mathf.Round(raw / step) * step;
            if (dragging == Handle.Angle) {
                // A plate bends either way; a shaft's other way is its direction.
                value = Mathf.Clamp(value, Plate || Link ? -Limit : 0f, Limit);
                if (Mathf.Abs(value - angle) > 1e-3f) {
                    angle = value;
                    Preview();
                    Changed();
                }
            }
            else {
                value = Mathf.Repeat(value, 360f);
                if (Mathf.Abs(Mathf.DeltaAngle(value, toward)) > 1e-3f) {
                    toward = value;
                    Preview();
                    Changed();
                }
            }
            // (The angle's own arc and value show the drag; the direction ring gets the snap ticks.)
            if (dragging == Handle.Direction) RingDial.Draw(dragCenter, dragAxis, dragPress, MouseInput.Position, value - dragFrom, Shift ? 1f : step);
        }

        // End A and end B, where they are now: the one that keeps still says so, the one that moves is orange.
        private void DrawEnds(IList<PartBend.Bend> bends, Vector2? avoid) {
            var length = Length;
            bool aMoves = plan != null && !plan.tied && plan.partMoves, bMoves = plan != null && !plan.tied && !plan.partMoves;
            void End(float s, float inward, string name, bool moves) {
                if (!Overlay.ToScreen(PointAt(bends, s), out var at) || !Overlay.ToScreen(PointAt(bends, s + inward * Mathf.Min(0.5f, length / 4f)), out var into)) return;
                var outward = (at - into).sqrMagnitude > 1e-4f ? (at - into).normalized : Vector2.up;
                var tag = at + outward * 30f;
                if (avoid.HasValue && Vector2.Distance(tag, avoid.Value) < 40f) tag = at + outward * 30f + (tag - avoid.Value).normalized * 40f;
                if (avoid.HasValue && Vector2.Distance(tag, avoid.Value) < 40f) tag = avoid.Value + (tag - avoid.Value).normalized * 44f + outward * 10f;
                var fixedEnd = plan != null && !plan.tied && !moves;
                var text = name + (moves ? "  moves" : fixedEnd ? "  fixed" : "");
                Overlay.Text(tag, text, moves ? MovingColor : FixedColor, null, moves);
                if (fixedEnd) Overlay.Square(at, 5f, FixedColor);
            }
            End(0f, 1f, "A", aMoves);
            End(length, -1f, "B", bMoves);
            // The side that moves: a line along it.
            if (plan == null || plan.tied) return;
            var from = plan.partMoves ? 0f : Mathf.Min(length, Start + ArcNow);
            var to = plan.partMoves ? Mathf.Max(0f, Start) : length;
            Vector2? last = null;
            for (var i = 0; i <= 16; i++) {
                if (!Overlay.ToScreen(PointAt(bends, Mathf.Lerp(from, to, i / 16f)), out var p)) continue;
                if (last.HasValue) Overlay.Line(last.Value, p, new Color(MovingColor.r, MovingColor.g, MovingColor.b, 0.6f), 3f);
                last = p;
            }
        }

        // The dimension from the measured end to the bend line, beside the part, with its value (click to type) and an
        // arrow on the bend line to drag. Returns the drag handle's outline.
        private List<Vector2> DrawPosition(IList<PartBend.Bend> bends, float perPixel) {
            var from = measureFromB ? Length : 0f;
            var points = new List<Vector2>();
            for (var i = 0; i <= 16; i++)
                if (Overlay.ToScreen(PointAt(bends, Mathf.Lerp(from, center, i / 16f)), out var p)) points.Add(p);
            if (points.Count < 2) return null;
            var chord = points[points.Count - 1] - points[0];
            if (chord.sqrMagnitude < 1f) chord = Vector2.right;
            var normal = new Vector2(-chord.y, chord.x).normalized;
            if (normal.y < 0f) normal = -normal;   // above the part on screen
            var offset = HalfWidth / Mathf.Max(1e-5f, perPixel) + 26f;
            var color = Theme.Dimension;
            var line = points.Select(p => p + normal * offset).ToList();
            for (var i = 1; i < line.Count; i++) Overlay.Line(line[i - 1], line[i], color, 1.5f);
            // Extension lines from the part to the dimension.
            Overlay.Line(points[0] + normal * 6f, line[0] + normal * 6f, new Color(color.r, color.g, color.b, 0.7f), 1f);
            Overlay.Line(points[points.Count - 1] + normal * 6f, line[line.Count - 1] + normal * 6f, new Color(color.r, color.g, color.b, 0.7f), 1f);
            if ((line[line.Count - 1] - line[0]).magnitude > 30f) {
                Overlay.Arrowhead(line[0], line[1], color, 10f, 7f);
                Overlay.Arrowhead(line[line.Count - 1], line[line.Count - 2], color, 10f, 7f);
            }
            var mid = line[line.Count / 2] + normal * 14f;
            var value = Inch.Format(PositionShown);
            Overlay.Text(mid, value, color, () => OpenField(mid, Inch.Format(PositionShown, false), false, SetPositionTyped), false);
            // The drag arrow: on the bend line, pointing along the part both ways.
            var at = points[points.Count - 1];
            var dir = chord.normalized;
            var lit = Lit(Handle.Position);
            var c = lit ? Color.Lerp(LineColor, Color.white, 0.35f) : LineColor;
            var handle = new List<Vector2> { at - dir * 22f, at + dir * 22f };
            Overlay.Line(handle[0], handle[1], c, lit ? 3f : 2f);
            Overlay.Arrowhead(handle[0], at, c, 10f, 9f);
            Overlay.Arrowhead(handle[1], at, c, 10f, 9f);
            Overlay.Disc(at, lit ? 6f : 4.5f, c);
            return handle;
        }

        private static void Dashed(Vector2 a, Vector2 b, Color color) {
            var length = (b - a).magnitude;
            var n = Mathf.Max(1, Mathf.FloorToInt(length / 10f));
            for (var i = 0; i < n; i += 2) Overlay.Line(Vector2.Lerp(a, b, (float)i / n), Vector2.Lerp(a, b, Mathf.Min(1f, (i + 1f) / n)), color, 1.5f);
        }

        private bool Lit(Handle h) => hovered == h || dragging == h;
        private Color Lit(Handle h, Color color) => Lit(h) ? Color.Lerp(color, Color.white, 0.35f) : color;

        private void StartDrag(Handle h, Vector3 at, Vector3 axis) {
            CloseField();
            dragging = h;
            dragCenter = at;
            dragAxis = axis.normalized;
            dragPress = MouseInput.Position;
            dragSwept = 0f;
            dragFrom = h == Handle.Angle ? angle : h == Handle.Direction ? toward : center;
            if (h == Handle.Position) {
                // Along the part at the bend line.
                var (_, turn) = PartBend.CenterAt(part, center, Shown());
                var alongLocal = PartBend.DirectionsOn(part, toward).along;
                dragAxis = (part.transform.rotation * (turn * alongLocal)).normalized;
            }
            else lastMouseAngle = MouseAngle(Overlay.ViewCamera, at, dragAxis);
        }

        // The mouse's angle round an axis through a point: on the plane across the axis, or (seen edge-on) on screen.
        private static float MouseAngle(Camera camera, Vector3 center, Vector3 axis) {
            var ray = camera.ScreenPointToRay(MouseInput.Position);
            var plane = new Plane(axis, center);
            var u = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var v = Vector3.Cross(axis, u);
            if (Mathf.Abs(Vector3.Dot(ray.direction, axis)) > 0.12f && plane.Raycast(ray, out var distance)) {
                var p = ray.GetPoint(distance) - center;
                return Mathf.Atan2(Vector3.Dot(p, v), Vector3.Dot(p, u)) * Mathf.Rad2Deg;
            }
            var c = camera.WorldToScreenPoint(center);
            var m = (Vector2)MouseInput.Position - (Vector2)c;
            var screenAngle = Mathf.Atan2(m.y, m.x) * Mathf.Rad2Deg;
            return Vector3.Dot(axis, camera.transform.forward) > 0f ? screenAngle : -screenAngle;
        }

        // ------------------------------------------------------------------ typing a value in the view

        private TMP_InputField field;

        private void OpenField(Vector2 at, string text, bool degrees, Action<string> commit) {
            CloseField();
            if (Overlay.Instance == null) return;
            field = Ui.Field(Overlay.Instance.transform, "Bend Value", text, value => {
                var opened = field;
                commit(value);
                if (field == opened) CloseField();
            }, Theme.FontBody, TextAlignmentOptions.Center);
            var rect = (RectTransform)field.transform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(degrees ? 70f : 96f, 28f);
            rect.anchoredPosition = at;
            field.onFocusSelectAll = true;
            field.Select();
            field.ActivateInputField();
        }

        private void CloseField() {
            if (field != null) Destroy(field.gameObject);
            field = null;
        }

        // V2 (build 183): a plate's bend line turned to any angle (before its first bend): the edit starts again on it.
        private void SetLine(float degrees) {
            if (part == null || !PartBend.SetLineAngle(part, degrees)) return;
            var keepAngle = angle;
            PartBend.Restore(plan);
            plan = null;
            Begin(part, null);
            angle = keepAngle;
            Preview();
            Changed();
        }

        private void SetAngleTyped(string text) {
            if (TryDegrees(text, out var d)) SetAngle(Plate && angle < 0f ? -Mathf.Abs(d) : d);
            else if (!string.IsNullOrWhiteSpace(text)) Interface.Interface.Say("Type an angle in degrees, like 90", false);
        }

        private void SetPositionTyped(string text) {
            if (Inch.TryParse(text, out var inches)) SetPosition(Mathf.Abs(inches));
            else if (!string.IsNullOrWhiteSpace(text)) Interface.Interface.Say("Type a distance from the end, like 1 1/4", false);
        }

        private static bool TryDegrees(string text, out float degrees) =>
            float.TryParse((text ?? "").Replace("°", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out degrees);

        // ------------------------------------------------------------------ the property panel (left, like a CAD feature)

        private static RectTransform panel;
        private static CanvasGroup panelGroup;
        private bool panelDirty = true;
        private const float PanelWidth = 300f;

        private void Changed() => panelDirty = true;

        // The options bar shows hints for the state (no part / a bend / aiming): rebuilt when that changes.
        private int optionsShown = -1;

        private void UpdateOptions() {
            var state = part == null ? 0 : aiming ? 2 : 1;
            if (state == optionsShown) return;
            optionsShown = state;
            ToolOptions.Rebuild();
        }

        private static void HidePanel() {
            if (panel != null) panel.gameObject.SetActive(false);
        }

        private void UpdatePanel() {
            if (Interface.Interface.Root == null) return;
            if (part == null) {
                HidePanel();
                return;
            }
            if (panel == null) {
                var image = Ui.Image(Interface.Interface.Root, "Bend Panel", new Color(0.07f, 0.075f, 0.1f, 0.97f), 12f, true);
                panel = image.rectTransform;
                var shadow = image.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
                shadow.effectDistance = new Vector2(0f, -5f);
                var edge = image.gameObject.AddComponent<Outline>();
                edge.effectColor = new Color(1f, 1f, 1f, 0.06f);
                edge.effectDistance = new Vector2(1f, -1f);
                panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
                panel.pivot = new Vector2(0f, 1f);
                panel.sizeDelta = new Vector2(PanelWidth, 200f);
                var column = Ui.Column(panel, 8f, new RectOffset(12, 12, 12, 12));
                column.childForceExpandWidth = true;
                var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
                fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                panelGroup = image.gameObject.AddComponent<CanvasGroup>();
                panelDirty = true;
            }
            panel.gameObject.SetActive(true);
            var options = ToolOptions.Panel;
            var top = Layout.TopBarBottom + 14f + (options != null ? options.rect.height + 10f : 0f);
            panel.anchoredPosition = new Vector2(Protobot.Interface.ToolRail.Right + 12f, -top);
            var tooltip = Interface.Interface.Root.Find("Tooltip");
            if (tooltip != null && panel.GetSiblingIndex() != tooltip.GetSiblingIndex() - 1) panel.SetSiblingIndex(Mathf.Max(0, tooltip.GetSiblingIndex() - 1));
            // While a handle is dragged the panel's values aren't rebuilt (the view shows them); after, they are.
            if (panelDirty && dragging == Handle.None && !InputEvents.TextInput.IsTyping) {
                panelDirty = false;
                FillPanel();
            }
        }

        private void FillPanel() {
            for (var i = panel.childCount - 1; i >= 0; i--) {
                var child = panel.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            // Title with OK / Cancel.
            var head = Ui.Rect("Head", panel);
            Ui.Row(head, 6f);
            head.Size(-1, 34f);
            var title = Ui.Text(head, "Title", editing >= 0 ? "Edit bend " + (editing + 1) : "Bend", Theme.FontTitle, Theme.Text, Theme.Bold);
            title.Size(-1, 34f, 1f);
            var ok = Ui.Button(head, "OK", "OK", Ok, true, 6f);
            ok.Size(56f, 30f);
            Ui.Tip(ok, "OK", "Enter", "Makes the bend (one undo step; saved with the build).");
            var cancel = Ui.Button(head, "Cancel", "Cancel", () => Cancel(true), false, 6f);
            cancel.Size(72f, 30f);
            Ui.Tip(cancel, "Cancel", "Esc", "Leaves the part as it was.");
            var name = PartLabels.Short(part);
            var sub = Ui.Text(panel, "Part", name + " · " + Inch.Format(Length) + " long", Theme.FontSmall, Theme.TextDim);
            sub.Size(-1, 20f);

            if (!Link) {
                Section("Bend line");
                var row = FieldRow("Position", Inch.Format(PositionShown), SetPositionTyped, d => SetPosition(Mathf.Max(0f, PositionShown + d / 16f)),
                    "Where the bend's middle is, measured from the chosen end (1/16\" with the wheel). Drag the arrow on the bend line, or click the yellow dimension.");
                var from = Ui.Rect("From", panel);
                Ui.Row(from, 6f);
                from.Size(-1, 32f);
                Ui.Text(from, "Label", "From", Theme.FontSmall, Theme.TextDim).Size(86f, 32f);
                var seg = Ui.Rect("Seg", from);
                seg.Size(-1, 32f, 1f);
                Ui.Row(seg, 0f);
                ToolOptions.Segmented(seg, new[] { "End A", "End B" }, measureFromB ? 1 : 0, i => {
                    measureFromB = i == 1;
                    Changed();
                });
                _ = row;
                if (Plate && PartBend.SavedBends(part).Count == 0) {
                    // V2 (build 183, the user: plastic only bent two ways): the line at any angle across the face:
                    // 0° across, 90° lengthwise (typed, 15° with the wheel, or the presets).
                    var line = PartBend.LineAngle(part);
                    FieldRow("Line angle", Degrees(line), t => {
                        if (TryDegrees(t, out var d)) SetLine(d);
                    }, d => SetLine(line + d * 15f), "Which way the bend line runs across the piece: 0° across its length, 90° lengthwise, anything between (15° with the wheel).");
                    var linePresets = Ui.Rect("Line presets", panel);
                    Ui.Row(linePresets, 4f);
                    linePresets.Size(-1, 28f);
                    Ui.Rect("Pad", linePresets).Size(86f, 28f);
                    foreach (var (label, value) in new[] { ("Across", 0f), ("45°", 45f), ("Along", 90f), ("-45°", -45f) }) {
                        var v = value;
                        var on = Mathf.Abs(Mathf.DeltaAngle(line, v)) < 0.01f || (v == 90f && Mathf.Abs(Mathf.DeltaAngle(line, -90f)) < 0.01f);
                        Ui.Button(linePresets, label, label, () => SetLine(v), on, 5f, Theme.FontSmall).Size(-1, 26f, 1f);
                    }
                }
            }

            Section("Bend");
            FieldRow("Angle", Degrees(Mathf.Abs(angle)), SetAngleTyped, d => SetAngle(Mathf.Sign(angle == 0f ? 1f : angle) * Mathf.Clamp(Mathf.Abs(angle) + d * 5f, 0f, Limit)),
                "How far the moving end turns, up to " + Degrees(Limit) + " (5° with the wheel). Drag the blue handle, or click the angle in the view.");
            var presets = Ui.Rect("Presets", panel);
            Ui.Row(presets, 4f);
            presets.Size(-1, 28f);
            Ui.Rect("Pad", presets).Size(86f, 28f);
            foreach (var p in new[] { 45f, 90f, 135f, 180f }) {
                if (p > Limit) continue;
                var value = p;
                var on = Mathf.Abs(Mathf.Abs(angle) - p) < 0.01f;
                var b = Ui.Button(presets, Degrees(p), Degrees(p), () => SetAngle((angle < 0f ? -1f : 1f) * value), on, 5f, Theme.FontSmall);
                b.Size(-1, 26f, 1f);
            }
            if (!Link) {
                if (!Plate)
                    FieldRow("Direction", toward.ToString("0", CultureInfo.InvariantCulture) + "°", t => {
                        if (TryDegrees(t, out var d)) SetToward(d);
                    }, d => SetToward(toward + d * 15f), "Which way round the part it bends (15° with the wheel). Drag the green ring.");
                var flipRow = Ui.Rect("Flip", panel);
                Ui.Row(flipRow, 6f);
                flipRow.Size(-1, 30f);
                Ui.Rect("Pad", flipRow).Size(86f, 30f);
                var flip = Ui.Button(flipRow, "Flip", "Flip direction", Flip, false, 5f, Theme.FontSmall);
                flip.Size(-1, 28f, 1f);
                Ui.Tip(flip, "Flip direction", null, "Bends it the other way.");

                Section("Radius");
                FieldRow("Inside", Inch.Format(Radius), t => {
                    if (Inch.TryParse(t, out var r)) SetRadius(Mathf.Abs(r));
                    else Interface.Interface.Say("Type a radius like 1/8 or 0.25", false);
                }, d => SetRadius(Radius * (d > 0 ? 1.25f : 0.8f)),
                    "The inside radius of the bend (the wheel steps it). As tight as half the part's thickness, or a long gentle curve.");
                var tight = Ui.Rect("Radius presets", panel);
                Ui.Row(tight, 4f);
                tight.Size(-1, 28f);
                Ui.Rect("Pad", tight).Size(86f, 28f);
                foreach (var (label, scale) in new[] { ("Tight", MinRadiusScale), ("1x", 1f), ("2x", 2f), ("4x", 4f) }) {
                    var s = scale;
                    var on = Mathf.Abs(radiusScale - scale) < 0.01f;
                    var b = Ui.Button(tight, label, label, () => SetRadius(Thickness * s), on, 5f, Theme.FontSmall);
                    b.Size(-1, 26f, 1f);
                    Ui.Tip(b, label == "Tight" ? "Tightest" : label + " the thickness", null, Inch.Format(Thickness * s) + " inside radius.");
                }

                Section("Keeps still");
                var keepRow = Ui.Rect("Keep", panel);
                Ui.Row(keepRow, 0f);
                keepRow.Size(-1, 32f);
                ToolOptions.Segmented(keepRow, new[] { "Auto", "End A", "End B" }, keep, SetKeep);
                var moves = plan == null ? "" : plan.tied ? "Both ends are held: only the part bends" + plan.note
                    : (plan.partMoves ? "End A" : "End B") + " moves" + (plan.movers.Count > 0 ? ", with " + plan.movers.Count + (plan.movers.Count == 1 ? " part" : " parts") + " fastened to it" : "");
                if (moves.Length > 0) {
                    var note = Ui.Text(panel, "Moves", moves, Theme.FontSmall, plan.tied ? Theme.Warning : MovingColor);
                    note.textWrappingMode = TextWrappingModes.Normal;
                    note.Size(-1, 36f);
                }
            }

            var problem = Problem();
            if (problem != null && Mathf.Abs(angle) > 0.01f) {
                var warn = Ui.Text(panel, "Problem", problem, Theme.FontSmall, Theme.Danger);
                warn.textWrappingMode = TextWrappingModes.Normal;
                warn.Size(-1, 36f);
            }

            // The part's bends, like a CAD program's feature list.
            var saved = PartBend.SavedBends(part);
            if (saved.Count > 0) {
                Section("Bends on this part");
                for (var i = 0; i < saved.Count; i++) {
                    var index = i;
                    var b = saved[i];
                    var line = Ui.Image(panel, "Bend " + (i + 1), i == editing ? Theme.AccentSoft : new Color(1f, 1f, 1f, 0.04f), 6f);
                    var r = line.rectTransform;
                    Ui.Row(r, 4f, new RectOffset(8, 4, 2, 2));
                    r.Size(-1, 32f);
                    var at = measureFromB ? Length - (b.start + Arc(b) / 2f) : b.start + Arc(b) / 2f;
                    Ui.Text(r, "Text", (i + 1) + ".  " + Degrees(Mathf.Abs(b.angle)) + " at " + Inch.Format(at), Theme.FontSmall, Theme.Text).Size(-1, 28f, 1f);
                    if (i != editing) {
                        var edit = Ui.Button(r, "Edit", "Edit", () => {
                            if (Mathf.Abs(angle) > 0.01f && editing < 0) {
                                Interface.Interface.Say("Press OK or Cancel on this bend first", false);
                                return;
                            }
                            EditBend(index);
                        }, false, 5f, Theme.FontSmall);
                        edit.Size(46f, 26f);
                    }
                    var delete = Ui.Button(r, "Delete", "Delete", () => DeleteBend(index), false, 5f, Theme.FontSmall);
                    delete.Size(58f, 26f);
                    Ui.Tip(delete, "Delete this bend", null, "Straightens this bend only (one undo step).");
                }
            }

            Ui.Divider(panel);
            var tools = Ui.Rect("Tools", panel);
            Ui.Row(tools, 6f);
            tools.Size(-1, 32f);
            var aim = Ui.Button(tools, "Aim", aiming ? "Click a point…" : "Aim at a point", () => {
                aiming = !aiming;
                Changed();
            }, aiming, 5f, Theme.FontSmall);
            aim.Size(-1, 30f, 1f);
            Ui.Tip(aim, "Aim at a point", null, "Then click a point (a screw's tip, a hole, a corner): the bend turns so the moving end points straight at it.");
            if (saved.Count > 0) {
                var straighten = Ui.Button(tools, "Straighten", "Straighten all", Straighten, false, 5f, Theme.FontSmall);
                straighten.Size(-1, 30f, 1f);
                Ui.Tip(straighten, "Straighten all", null, "Takes every bend out of this part (one undo step).");
            }
        }

        private void Section(string title) {
            var t = Ui.Text(panel, title, title.ToUpperInvariant(), 12f, Theme.TextFaint, Theme.Bold);
            t.characterSpacing = 4f;
            t.Size(-1, 22f);
        }

        private RectTransform FieldRow(string label, string value, Action<string> onEnd, Action<int> wheel, string tip) {
            var row = Ui.Rect(label, panel);
            Ui.Row(row, 6f);
            row.Size(-1, 32f);
            Ui.Text(row, "Label", label, Theme.FontSmall, Theme.TextDim).Size(86f, 32f);
            var input = Ui.Field(row, label + " Field", value, onEnd, Theme.FontBody, TextAlignmentOptions.MidlineLeft);
            input.Size(-1, 30f, 1f);
            input.onFocusSelectAll = true;
            input.gameObject.AddComponent<WheelStep>().step = wheel;
            Ui.Tip(input, label, "Wheel", tip);
            return row;
        }

        // ------------------------------------------------------------------ the options bar (the tool's hints)

        private static void BuildOptions(RectTransform bar) {
            var tool = active;
            if (tool == null || tool.part == null) {
                ToolOptions.Note(bar, "Click an HS shaft, a standoff, a plate, a plastic piece or a rubber link where it should bend, or click a bend to change it");
                Ui.Hint(bar, "Shift", "free placing");
                return;
            }
            ToolOptions.Note(bar, tool.aiming ? "Click the point the moving end should point at" : "Drag the handles or set the values in the panel");
            Ui.Hint(bar, "Enter", "OK");
            Ui.Hint(bar, "Esc", "cancel");
        }
    }
}
