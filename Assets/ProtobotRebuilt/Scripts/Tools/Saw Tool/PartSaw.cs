using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Parts_List;
using Protobot.Interface;
using Protobot.InputEvents;
using Protobot.Rendering;
using Protobot.StateSystems;
using Protobot.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Tools {
    // V2: the saw. Click a part: a cut plane appears through its middle, across its longest side, with a
    // dimension from a reference point (the part's end at first) to the plane.
    // - V2 (#40): one handle like the Transform tool's, along the part's own axes: drag an arrow to move the cut that
    //   way (1/16" steps with snapping, Shift for free; an arrow lying in the cut turns the cut square to it first, so
    //   any straight cut is one drag), drag its ring to turn the cut about it (5° steps, on the same dial). Across,
    //   Along and Flat (or R) are the three straight cuts through the middle. Esc cancels and goes to Transform.
    // - The dimension runs from its reference point square to the plane (V2), with legs along the part's axes
    //   (each typeable) to the plane's centre. Click its value to type a distance; drag its reference dot onto a
    //   hole, corner, edge or face (or click the dot, then the point) to measure from there instead, and drag the
    //   plane's centre dot onto a point to put the cut there, like dimensioning in a CAD program.
    // - Enter or Cut makes the cut. Channels, angles and plates cut squarely between two holes become two parts
    //   their generator makes (names, weights and saving as any part); shafts cut squarely become two exact
    //   shafts; anything else is cut through its mesh (PartCutting) and keeps both pieces. Undo puts it back.
    public class PartSaw : MonoBehaviour {
        [SerializeField] private MouseCast mouseCast;
        [SerializeField] private FeedbackDisplay feedback;
        [SerializeField] private Material planeMaterial;

        private const float HoleSpacing = 0.5f; // inches between hole centres
        private const float Step = 1f / 16f;
        private const float AngleStep = 5f;

        private enum Mode { Pick, Move, Reference, Target, Chamfer, Bend }

        // V2: bending (a high strength shaft or a standoff): placed like a cut, then the end past the line is
        // pointed where it should go (drag) or the angle and direction typed.
        private float bendAngle, bendToward, bendRadiusScale = 1.5f;
        private bool bendDragging;
        private static readonly float[] BendRadii = { 1f, 1.5f, 3f };
        private static readonly string[] BendRadiusNames = { "Tight", "Normal", "Gentle" };

        // V2: chamfering a gear's teeth (GearChamfer): size and which face, remembered while the app runs.
        private static int chamferSize = 1;
        private static GearChamfer.Side chamferSide = GearChamfer.Side.Near;
        private Vector3 chamferView;   // V2: where the chosen face is looked at from, in the part's space
        // V2: taking teeth off (GearTeeth): the gear measured when the mode opened, and the teeth clicked.
        private static bool teethMode;
        // V2 (build 164): a flex wheel's options (FlexWheelCut): chamfer its rim or take its outer ring off.
        private bool wheelPicked;
        private static bool ringMode = true;
        private float ringRadius;
        private GearChamfer.Face ringFace;
        private GearTeeth.Gear gearTeeth;
        private bool gearMeasured;
        private readonly HashSet<int> pickedTeeth = new();
        private int hoveredTooth = -1;

        private Mode mode = Mode.Pick;
        private GameObject part;
        private Vector3 center, normal, u, v;  // the plane, world space (u, v span it)
        private FeaturePicker.Feature reference;
        private bool referenceIsEnd;
        // V2: the direction the cut is measured along (square to the plane when the reference was set: the part's
        // length for its end). Tilting the plane keeps it, so the dimension still runs along the part to the
        // plane's centre, and the angle shows how far the cut is from square.
        private Vector3 measureAxis;
        /// <summary>V2 (for fun): cut every part the plane goes through, not only the one picked.</summary>
        private static bool cutAll;
        // V2: with All parts on, the plane is drawn over every part it cuts (its own middle and size), and those
        // parts are outlined; worked out again when the plane moves.
        private Vector3 drawCenter;
        private float drawHalfU = 1f, drawHalfV = 1f;
        private List<GameObject> crossed = new();
        private (Vector3 center, Vector3 normal, bool all) crossedFor;
        private GameObject planeObject;
        private Material planeInstance;
        private GameObject hovered;

        // Dragging
        private enum Handle { None, Arrow, Ring }
        private Handle hover, dragging;
        private int hoverAxis, dragAxis;   // V2 (#40): which of the part's axes the arrow or ring belongs to
        private bool dragMoved, dragFlat;  // past a few pixels; the ring is seen edge on (turned by the angle on screen)
        private Vector3 dragStartCenter, dragStartNormal, dragStartU, dragStartV, dragDirection, dragZero;
        private float dragStartT, dragAngle;
        private Vector2 dragStartMouse;
        private Vector3 dragStartPixel;
        private readonly List<Vector2>[] rings = { new(), new(), new() };

        // Typing a distance on the dimension
        private TMP_InputField editField;

        private static PartSaw active;

        [RuntimeInitializeOnLoadMethod]
        private static void RegisterOptions() {
            ToolRail.RegisterOptions("Saw", BuildOptions);
            ToolRail.RegisterBusy("Saw", () => true);  // V2: the saw handles Esc itself (steps back, then Select)
        }

        private static void BuildOptions(RectTransform bar) {
            if (active == null || active.part == null) {
                ToolOptions.Note(bar, "Click a part to place a cut (click a gear for its teeth: chamfer them or take them off)");   // V2 (build 200): the gear options only show once a gear is picked
                Ui.Hint(bar, "Esc", "Transform tool");
                return;
            }
            active.BuildEditOptions(bar);
        }

        private void OnEnable() {
            active = this;
            mode = Mode.Pick;
            ToolOptions.Rebuild();
            startWith = SelectTool.SelectedPart;   // V2: a part already selected goes straight to its cut
        }

        private GameObject startWith;

        private void OnDisable() {
            EndCut();
            SetHover(null);
            if (active == this) active = null;
        }

        // ------------------------------------------------------------------ update

        private void Update() {
            Overlay.Begin();
            var typing = TextInput.IsTyping || TextInput.ShortcutsPaused;
            var keyboard = Keyboard.current;

            if (startWith != null) {
                var target = startWith;
                startWith = null;
                if (target.activeInHierarchy && PartCutting.IsCuttable(target) && !(target.transform.parent != null && target.transform.parent.GetComponent<Pivot>() != null)) {
                    BeginCut(target);
                    return;
                }
            }
            if (part == null || !part.activeInHierarchy) {
                if (part != null) EndCut();
                UpdatePick();
                if (!typing && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                    ToolRail.Select("Transform");
                return;
            }

            if (!typing && keyboard != null) {
                if (keyboard.escapeKey.wasPressedThisFrame && mode == Mode.Bend) {
                    PartBend.Show(part, PartBend.SavedBends(part));
                    feedback.Show("Bend cancelled", FeedbackDisplay.DisplayType.alert);
                    SetMode(Mode.Move);
                    return;
                }
                if (mode == Mode.Bend && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) {
                    ApplyBend();
                    return;
                }
                if (keyboard.escapeKey.wasPressedThisFrame) {
                    if (mode == Mode.Reference || mode == Mode.Target || mode == Mode.Chamfer) {
                        if (mode == Mode.Chamfer) feedback.Show("Back to cutting", FeedbackDisplay.DisplayType.success);
                        SetMode(Mode.Move);
                    }
                    else {
                        EndCut();
                        feedback.Show("Cut cancelled", FeedbackDisplay.DisplayType.alert);
                        ToolRail.Select("Transform");
                        return;
                    }
                }
                else if (mode == Mode.Chamfer && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) {
                    ApplyChamfer();
                    return;
                }
                else if (Keybinds.Pressed("SawTilt") && mode != Mode.Reference && mode != Mode.Target && mode != Mode.Chamfer)
                    SetStraight((StraightIndex() + 1) % 3);   // V2 (#40): was the tilt rings, which are always there now
                else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) {
                    ApplyCut();
                    return;
                }
            }

            if (mode == Mode.Chamfer) {
                KeepOutline();
                if (planeObject != null) planeObject.SetActive(false);
                DrawChamfer();
                return;
            }
            if (mode == Mode.Bend) {
                KeepOutline();
                if (planeObject != null) planeObject.SetActive(false);
                UpdateBend();
                return;
            }
            if (mode == Mode.Reference) UpdateReferencePick();
            else if (mode == Mode.Target) UpdateTargetPick();
            else UpdateHandles();

            KeepOutline();
            UpdatePlaneObject();
            DrawPlaneOutline();
            DrawDimension();
            DrawHandles();
        }

        private void SetMode(Mode newMode) {
            mode = newMode;
            dragging = Handle.None;
            ToolOptions.Rebuild();
        }

        // ------------------------------------------------------------------ choosing a part

        private void UpdatePick() {
            GameObject target = null;
            if (MouseInput.withinScreen && !MouseInput.overUI) {
                target = FeaturePicker.PartUnderMouse(out _);
                if (target != null && !PartCutting.IsCuttable(target))
                    target = null;
            }
            SetHover(target);
            if (!MouseInput.LeftButton.wasPressedThisFrame || MouseInput.overUI || !MouseInput.withinScreen)
                return;
            var clicked = FeaturePicker.PartUnderMouse(out _);
            if (clicked == null)
                return;
            if (!PartCutting.IsCuttable(clicked)) {
                feedback.Show(PartCutting.IsElectronic(clicked) ? "Motors and electronics can't be cut (VEX's rules don't allow modifying them)"
                    : PartCutting.HasMovingPieces(clicked) ? "Parts with moving pieces (claws, hinges, joints, cylinders) can't be cut" : "This part can't be cut", FeedbackDisplay.DisplayType.alert);   // V2
                return;
            }
            if (clicked.transform.parent != null && clicked.transform.parent.GetComponent<Pivot>() != null) {
                feedback.Show("Take the part out of its group before cutting it", FeedbackDisplay.DisplayType.alert);
                return;
            }
            BeginCut(clicked);
        }

        private void SetHover(GameObject target) {
            if (hovered == target) return;
            if (hovered != null && hovered != part) SetOutline(hovered, false);
            hovered = target;
            if (hovered != null) SetOutline(hovered, true);
        }

        private static void SetOutline(GameObject obj, bool on) {
            if (obj == null) return;
            // The part itself, not its hole markers.
            if (obj.TryGetComponent(out MeshRenderer renderer))
                OutlineFeature.SetOutline(renderer, on, Theme.Accent);
        }

        private void KeepOutline() {
            var renderer = part.GetComponent<MeshRenderer>();
            if (renderer != null && (renderer.renderingLayerMask & OutlineFeature.Layer) == 0)
                SetOutline(part, true);
        }

        private void BeginCut(GameObject target) {
            EndCut();
            part = target;
            hovered = null;
            SetOutline(part, true);

            // Across the longest side, through the middle.
            var t = part.transform;
            var mesh = part.GetComponent<MeshFilter>().sharedMesh;
            var axis = PartCutting.LongestAxis(part);
            var localNormal = Vector3.zero;
            localNormal[axis] = 1f;
            normal = t.TransformDirection(localNormal).normalized;
            var localCenter = mesh.bounds.center;
            center = t.TransformPoint(localCenter);
            MakeBasis();

            // Snap into the middle of a gap between holes when there are holes along this axis.
            var snapped = PartCutting.Snap(part, localNormal, localCenter[axis], false);
            center += normal * (snapped - localCenter[axis]) * t.lossyScale[axis];

            Recenter();
            SetEndReference(normal);
            mode = Mode.Move;
            ToolOptions.Rebuild();
            feedback.Show("Drag an arrow or click the dimension to set the cut", FeedbackDisplay.DisplayType.success);
        }

        private void EndCut() {
            ClearCrossed();
            if (part != null) SetOutline(part, false);
            part = null;
            mode = Mode.Pick;
            dragging = Handle.None;
            CloseEditField();
            Dimension.Close();
            if (planeObject != null) planeObject.SetActive(false);
            ToolOptions.Rebuild();
        }

        private void MakeBasis() {
            var t = part.transform;
            // In-plane axes: the part's own axes closest to the plane, so the rings line up with the part.
            var candidates = new[] { t.right, t.up, t.forward };
            var first = candidates.OrderBy(a => Mathf.Abs(Vector3.Dot(a, normal))).First();
            u = Vector3.ProjectOnPlane(first, normal).normalized;
            if (u.sqrMagnitude < 0.5f) u = Vector3.Cross(normal, Vector3.up).normalized;
            v = Vector3.Cross(normal, u).normalized;
        }

        // The low end of the part along an axis (the plane's normal at first), on the line through the plane's centre.
        private void SetEndReference(Vector3 axis) {
            var corners = FeaturePicker.Corners(part);
            var min = float.MaxValue;
            foreach (var c in corners)
                min = Mathf.Min(min, Vector3.Dot(c - center, axis));
            if (corners.Length == 0) min = -1f;
            reference = new FeaturePicker.Feature {
                kind = FeaturePicker.Kind.Face, point = center + axis * min, normal = -axis, part = part
            };
            referenceIsEnd = true;
            measureAxis = axis;
        }

        // ------------------------------------------------------------------ straight cuts (V2, #40)

        private static readonly string[] StraightNames = { "Across", "Along", "Flat" };

        /// <summary>V2: one of the part's own axes, in the world.</summary>
        private Vector3 PartAxis(int i) {
            var t = part.transform;
            return i == 0 ? t.right : i == 1 ? t.up : t.forward;
        }

        // Across goes through the longest side, Along splits the wider of the other two, Flat the thinner one.
        private int StraightAxis(int index) {
            var size = Vector3.Scale(part.GetComponent<MeshFilter>().sharedMesh.bounds.size, part.transform.lossyScale);
            var longest = PartCutting.LongestAxis(part);
            int a = (longest + 1) % 3, b = (longest + 2) % 3;
            if (Mathf.Abs(size[b]) > Mathf.Abs(size[a]) + 0.001f) (a, b) = (b, a);
            return index == 0 ? longest : index == 1 ? a : b;
        }

        /// <summary>V2: which straight cut the plane is square to now (-1: a slanted one).</summary>
        private int StraightIndex() {
            for (var i = 0; i < 3; i++)
                if (Mathf.Abs(Vector3.Dot(PartAxis(StraightAxis(i)), normal)) > 0.99999f) return i;
            return -1;
        }

        /// <summary>V2: a straight cut through the middle of the part (Across: in the middle gap between holes).</summary>
        private void SetStraight(int index) {
            var axis = StraightAxis(index);
            var t = part.transform;
            var middle = part.GetComponent<MeshFilter>().sharedMesh.bounds.center;
            normal = PartAxis(axis);
            center = t.TransformPoint(middle);
            MakeBasis();
            if (index == 0) {
                var local = Vector3.zero;
                local[axis] = 1f;
                center += normal * (PartCutting.Snap(part, local, middle[axis], false) - middle[axis]) * t.lossyScale[axis];
            }
            if (referenceIsEnd) SetEndReference(normal);
            else measureAxis = normal;
            SetMode(Mode.Move);
        }

        // Puts the plane's centre in the middle of the part's cross-section (when the cut starts); later the centre
        // stays where it is, so the dimension (measured to it) doesn't change when the plane is tilted.
        private void Recenter() {
            float minU = float.MaxValue, maxU = float.MinValue, minV = float.MaxValue, maxV = float.MinValue;
            foreach (var c in FeaturePicker.Corners(part)) {
                var d = c - center;
                var du = Vector3.Dot(d, u);
                var dv = Vector3.Dot(d, v);
                minU = Mathf.Min(minU, du); maxU = Mathf.Max(maxU, du);
                minV = Mathf.Min(minV, dv); maxV = Mathf.Max(maxV, dv);
            }
            if (minU <= maxU) center += u * (minU + maxU) / 2f + v * (minV + maxV) / 2f;
        }

        // V2 (#40): how much of a plane through the cut's centre to draw: where it goes through the part's box, with a
        // little room round it (a slanted cut of a long part was drawn as long as the part).
        private void PlaneRect(Vector3 u, Vector3 v, Vector3 normal, out Vector3 middle, out float halfU, out float halfV) {
            float minU = float.MaxValue, maxU = float.MinValue, minV = float.MaxValue, maxV = float.MinValue;
            void Add(Vector3 d) {
                minU = Mathf.Min(minU, Vector3.Dot(d, u)); maxU = Mathf.Max(maxU, Vector3.Dot(d, u));
                minV = Mathf.Min(minV, Vector3.Dot(d, v)); maxV = Mathf.Max(maxV, Vector3.Dot(d, v));
            }
            var bounds = part.GetComponent<MeshFilter>().sharedMesh.bounds;
            var corners = new Vector3[8];
            for (var i = 0; i < 8; i++)
                corners[i] = part.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)));
            // Any two corners: the lines between them stay inside the box, so where they cross the plane is too.
            for (var i = 0; i < corners.Length; i++)
                for (var j = i + 1; j < corners.Length; j++) {
                    float a = Vector3.Dot(corners[i] - center, normal), b = Vector3.Dot(corners[j] - center, normal);
                    if (a * b > 0f || Mathf.Abs(a - b) < 1e-6f) continue;
                    Add(Vector3.Lerp(corners[i], corners[j], a / (a - b)) - center);
                }
            if (minU > maxU) Add(Vector3.zero);   // off the part
            middle = center + u * (minU + maxU) / 2f + v * (minV + maxV) / 2f;
            halfU = (maxU - minU) / 2f + 0.25f;
            halfV = (maxV - minV) / 2f + 0.25f;
        }

        // ------------------------------------------------------------------ the dimension

        /// <summary>V2: distance from the reference point to the cut plane, square to the plane (what you'd
        /// measure with a ruler from the end of the part), in inches.</summary>
        private float Distance => Mathf.Abs(Vector3.Dot(center - reference.point, measureAxis));

        /// <summary>V2: how far the cut is from square, in degrees (0 to 90).</summary>
        private float Tilt {
            get {
                var angle = Vector3.Angle(measureAxis, normal);
                return angle > 90f ? 180f - angle : angle;
            }
        }

        /// <summary>V2: tilts the plane to this angle from square, about the line it's tilted on now.</summary>
        private void SetTilt(float degrees) {
            // V2 (build 130): 90 = a lengthwise cut (a C-channel split into angles); past 90 or below 0 tilts the other
            // way (it stopped at 89: a player couldn't make a lengthwise cut)
            degrees = Mathf.Clamp(degrees, -180f, 180f);
            var baseAxis = Vector3.Dot(normal, measureAxis) < 0f ? -measureAxis : measureAxis;
            var hinge = Vector3.Cross(baseAxis, normal);
            if (hinge.sqrMagnitude < 1e-8f) hinge = u;
            var target = (Quaternion.AngleAxis(degrees, hinge.normalized) * baseAxis).normalized;
            var turn = Quaternion.FromToRotation(normal, target);
            normal = target;
            u = (turn * u).normalized;
            v = (turn * v).normalized;
            feedback.Show("Cut " + degrees.ToString("0.#", CultureInfo.InvariantCulture) + "° from square", FeedbackDisplay.DisplayType.success);
            ToolOptions.Rebuild();
        }

        /// <summary>Slides the plane along its normal until it's <paramref name="value"/> from the reference, on
        /// the side it's on now.</summary>
        private void SetDistance(float value) {
            var along = Vector3.Dot(center - reference.point, measureAxis);
            var side = along < 0f ? -1f : 1f;
            center += measureAxis * (side * value - along);
        }

        /// <summary>V2: a leg of the dimension was typed: move the plane's centre along that axis of the part.</summary>
        private void SetLeg(int axis, float value) {
            var frame = part.transform.rotation;
            var c = Dimension.Components(reference.point, center, frame);
            var side = c[axis] < 0f ? -1f : 1f;
            var direction = frame * (axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward);
            center += direction * (side * value - c[axis]);
            feedback.Show(Dimension.AxisName(axis) + " set to " + Inch.Format(value), FeedbackDisplay.DisplayType.success);
            ToolOptions.Rebuild();
        }

        private void TypeDistance(float inches) {
            SetDistance(Mathf.Abs(inches));
            feedback.Show("Cut " + Inch.Format(Mathf.Abs(inches)) + " from " + ReferenceName, FeedbackDisplay.DisplayType.success);
            ToolOptions.Rebuild();
        }

        private float Snap(float value) {
            var free = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            return PositionTool.snapping && !free ? Mathf.Round(value / Step) * Step : value;
        }

        // The two pieces' lengths along the normal.
        private (float behind, float ahead) Pieces() {
            float min = 0f, max = 0f;
            foreach (var c in FeaturePicker.Corners(part)) {
                var d = Vector3.Dot(c - center, normal);
                min = Mathf.Min(min, d);
                max = Mathf.Max(max, d);
            }
            return (-min, max);
        }

        // Dragging the reference dot onto another point.
        private bool dotPressed, dotDragging;
        private Vector2 dotPressMouse;

        // Dragging the plane's centre dot onto a point: the plane moves there.
        private bool targetPressed, targetDragging;
        private Vector2 targetPressMouse;

        // V2: like a CAD dimension. The main one runs square to the plane, from the reference point (the part's
        // end at first) to the plane; the legs show how far apart the reference and the plane's centre are along
        // the part's own axes, each typeable. Two dots: the reference (drag it onto a hole, corner, edge or face to
        // measure from there) and the plane's centre (drag it onto a point and the plane moves there).
        private void DrawDimension() {
            var d = Distance;
            var color = Theme.Dimension;
            var along = Vector3.Dot(center - reference.point, measureAxis);
            // The dimension runs along the part to the plane's centre (tilted or not); it starts level with the
            // reference, joined to it by a faint extension line.
            var start = center - measureAxis * along;
            if (!Overlay.ToScreen(reference.point, out var a) || !Overlay.ToScreen(start, out var f) || !Overlay.ToScreen(center, out var b))
                return;
            if (Vector2.Distance(a, f) > 3f) Overlay.Line(a, f, new Color(color.r, color.g, color.b, 0.45f), 1f);
            Overlay.Line(f, b, color, 1.8f);
            if (Vector2.Distance(f, b) > 30f) {
                Overlay.Arrowhead(f, b, color);
                Overlay.Arrowhead(b, f, color);
            }
            // The angle from square, beside the plane's centre (click to type one).
            var tilt = Tilt;
            var angleAt = b + new Vector2(0f, -34f);
            if (Vector2.Distance((f + b) / 2f, angleAt) < 44f) angleAt = b + new Vector2(-50f, -20f);   // V2 (#40): not under the distance
            if (tilt > 0.05f && angleField == null && dragging != Handle.Ring) {
                var angleLabel = Overlay.Text(angleAt, tilt.ToString("0.#", CultureInfo.InvariantCulture) + "°", color, OpenAngleField, false);
                Ui.Tip(angleLabel, "Cut angle", null, "How far the cut is from square. Click to type an angle.");
            }
            else if (angleField != null)
                ((RectTransform)angleField.transform).anchoredPosition = angleAt;
            Dimension.Legs("saw", reference.point, center, part.transform.rotation, SetLeg, 0.75f);

            // The reference end: drag the dot onto another point, or click it, then click a point.
            var overDot = Vector2.Distance(Overlay.Mouse, a) < 10f;
            var overTarget = !overDot && Vector2.Distance(Overlay.Mouse, b) < 10f;
            if (overDot && MouseInput.LeftButton.wasPressedThisFrame && dragging == Handle.None) {
                dotPressed = true;
                dotDragging = false;
                dotPressMouse = Overlay.Mouse;
            }
            if (overTarget && MouseInput.LeftButton.wasPressedThisFrame && dragging == Handle.None) {
                targetPressed = true;
                targetDragging = false;
                targetPressMouse = Overlay.Mouse;
            }
            if (dotPressed) {
                if (MouseInput.LeftButton.isPressed) {
                    if (Vector2.Distance(Overlay.Mouse, dotPressMouse) > 5f) dotDragging = true;
                    if (dotDragging) {
                        var target = FeaturePicker.Pick();
                        FeaturePicker.DrawHover(target, Theme.Accent);
                        if (!target.Valid) Overlay.Disc(Overlay.Mouse, 5f, Theme.Accent);
                    }
                }
                else {
                    dotPressed = false;
                    if (!dotDragging)
                        SetMode(Mode.Reference);
                    else {
                        var target = FeaturePicker.Pick();
                        if (target.Valid) SetReference(target);
                        else feedback.Show("Drop the dot on a hole, corner, edge or face to measure from it", FeedbackDisplay.DisplayType.alert);
                    }
                    dotDragging = false;
                }
            }
            if (targetPressed) {
                if (MouseInput.LeftButton.isPressed) {
                    if (Vector2.Distance(Overlay.Mouse, targetPressMouse) > 5f) targetDragging = true;
                    if (targetDragging) {
                        var target = FeaturePicker.Pick();
                        FeaturePicker.DrawHover(target, Theme.Accent);
                        if (!target.Valid) Overlay.Disc(Overlay.Mouse, 5f, Theme.Accent);
                    }
                }
                else {
                    targetPressed = false;
                    if (!targetDragging)
                        SetMode(Mode.Target);
                    else {
                        var target = FeaturePicker.Pick();
                        if (target.Valid) MovePlaneTo(target);
                        else feedback.Show("Drop the dot on a hole, corner, edge or face to put the cut there", FeedbackDisplay.DisplayType.alert);
                    }
                    targetDragging = false;
                }
            }
            if (!dotDragging) {
                Overlay.Disc(a, 6f, Color.black, true);
                Overlay.Disc(a, 5f, mode == Mode.Reference ? Theme.Accent : color, true);
                if (overDot) Overlay.Ring(a, 9f, Color.white, 1.5f);
            }
            FeaturePicker.Draw(reference.kind == FeaturePicker.Kind.Face ? default : reference, color);
            overCenter = overTarget;   // V2 (#40): drawn as the middle of the handle

            if (editField == null) {
                var label = Overlay.Text((f + b) / 2f, Inch.Format(d), color, OpenEditField, true);
                Ui.Tip(label, "Cut distance", null, "From " + ReferenceName + " to the cut, square to it. Click to type a distance. Drag the colored dot to measure from another point; drag the white dot to put the cut on a point.");
            }
            else
                ((RectTransform)editField.transform).anchoredPosition = (f + b) / 2f;
        }

        // V2: the plane's centre goes to a point (the second end of the measurement); the plane keeps its angle.
        private void MovePlaneTo(FeaturePicker.Feature target) {
            center = target.point;
            SetMode(Mode.Move);
            feedback.Show("Cut through the " + target.Describe().ToLowerInvariant() + ": " + Inch.Format(Distance) + " from " + ReferenceName, FeedbackDisplay.DisplayType.success);
            ToolOptions.Rebuild();
        }

        private void UpdateTargetPick() {
            var feature = MouseInput.withinScreen && !MouseInput.overUI ? FeaturePicker.Pick() : default;
            FeaturePicker.DrawHover(feature, Theme.Accent);
            if (!MouseInput.LeftButton.wasPressedThisFrame || MouseInput.overUI)
                return;
            if (!feature.Valid) {
                feedback.Show("Click a hole, corner, edge or face to put the cut there", FeedbackDisplay.DisplayType.alert);
                return;
            }
            MovePlaneTo(feature);
        }

        private void SetReference(FeaturePicker.Feature feature) {
            reference = feature;
            referenceIsEnd = false;
            measureAxis = normal;
            SetMode(Mode.Move);
            feedback.Show("Measuring from the " + feature.Describe().ToLowerInvariant(), FeedbackDisplay.DisplayType.success);
        }

        private string ReferenceName => referenceIsEnd ? "the end of the part" : reference.Describe().ToLowerInvariant();

        private void OpenEditField() {
            if (editField != null) return;
            editField = Ui.Field(Overlay.Instance.transform, "Distance", Inch.Format(Distance, false), CommitEditField,
                Theme.FontBody, TextAlignmentOptions.Center);
            var rect = (RectTransform)editField.transform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(96f, 28f);
            editField.onFocusSelectAll = true;
            editField.Select();
            editField.ActivateInputField();
        }

        private void CommitEditField(string text) {
            if (Inch.TryParse(text, out var inches))
                TypeDistance(inches);
            else if (!string.IsNullOrWhiteSpace(text))
                feedback.Show("Type a distance like 3 1/2 or 3.5", FeedbackDisplay.DisplayType.alert);
            CloseEditField();
        }

        private void CloseEditField() {
            if (editField != null) Destroy(editField.gameObject);
            editField = null;
            if (angleField != null) Destroy(angleField.gameObject);
            angleField = null;
        }

        private TMP_InputField angleField;

        private void OpenAngleField() {
            if (angleField != null) return;
            angleField = Ui.Field(Overlay.Instance.transform, "Angle", Tilt.ToString("0.#", CultureInfo.InvariantCulture), text => {
                if (float.TryParse(text.Replace("°", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var degrees)) SetTilt(degrees);
                else if (!string.IsNullOrWhiteSpace(text)) feedback.Show("Type an angle in degrees, like 45", FeedbackDisplay.DisplayType.alert);
                if (angleField != null) Destroy(angleField.gameObject);
                angleField = null;
            }, Theme.FontBody, TextAlignmentOptions.Center);
            var rect = (RectTransform)angleField.transform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(72f, 28f);
            angleField.onFocusSelectAll = true;
            angleField.Select();
            angleField.ActivateInputField();
        }

        private void UpdateReferencePick() {
            var feature = MouseInput.withinScreen && !MouseInput.overUI ? FeaturePicker.Pick() : default;
            FeaturePicker.DrawHover(feature, Theme.Accent);
            if (!MouseInput.LeftButton.wasPressedThisFrame || MouseInput.overUI)
                return;
            if (!feature.Valid) {
                feedback.Show("Click a hole, corner, edge or face to measure from", FeedbackDisplay.DisplayType.alert);
                return;
            }
            SetReference(feature);
        }

        // ------------------------------------------------------------------ handles

        private float HandleLength {
            get {
                // About 120 interface units (pixels at 1080p) on screen, whatever the zoom.
                var camera = Overlay.ViewCamera;
                var distance = Vector3.Distance(camera.transform.position, center);
                var worldPerPixel = camera.orthographic
                    ? 2f * camera.orthographicSize / Screen.height
                    : 2f * distance * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height;
                return worldPerPixel * 120f * Interface.Interface.Root.lossyScale.y;
            }
        }

        // V2 (#40): the handle, the Transform tool's look: an arrow along each of the part's axes with a small ring
        // round it. The nearest one under the mouse is picked.
        private const float RingAt = 0.74f, RingSize = 0.2f;   // of the arrow's length
        private bool overCenter;

        // A ring about the plane's own normal would turn it into itself.
        private bool RingShown(int axis) => Mathf.Abs(Vector3.Dot(PartAxis(axis), normal)) < 0.9998f;

        // An arrow pointing at the camera can't be followed with the mouse.
        private bool ArrowShown(int axis, out Vector2 from, out Vector2 tip) {
            tip = from = default;
            return Overlay.ToScreen(center, out from) && Overlay.ToScreen(center + PartAxis(axis) * HandleLength, out tip)
                && Vector2.Distance(from, tip) > 26f;
        }

        private void PickHandle(Vector2 mouse) {
            hover = Handle.None;
            if (mode != Mode.Move || overCenter) return;
            var best = 9f;
            for (var i = 0; i < 3; i++) {
                if (ArrowShown(i, out var from, out var tip)) {
                    var d = Overlay.DistanceToSegment(mouse, from + (tip - from).normalized * 12f, tip);
                    if (d < best) (best, hover, hoverAxis) = (d, Handle.Arrow, i);
                }
                if (RingShown(i) && rings[i].Count > 1) {
                    var d = Overlay.DistanceTo(rings[i], mouse);
                    if (d < best) (best, hover, hoverAxis) = (d, Handle.Ring, i);
                }
            }
        }

        private static readonly List<UnityEngine.EventSystems.RaycastResult> under = new();

        // Handles count as interface themselves (Overlay): nothing else of it may lie over the one pressed.
        private static bool OnTop() {
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events == null) return true;
            events.RaycastAll(new UnityEngine.EventSystems.PointerEventData(events) { position = MouseInput.Position }, under);
            return under.Count == 0 || under[0].gameObject == Overlay.Instance.gameObject;
        }

        private void UpdateHandles() {
            var mouse = Overlay.Mouse;
            if (dragging == Handle.None) {
                PickHandle(mouse);
                if (dotPressed || targetPressed) return;
                if (hover != Handle.None && MouseInput.LeftButton.wasPressedThisFrame && OnTop())
                    StartDrag(hover, hoverAxis);
                else if (hover == Handle.None && !overCenter && MouseInput.LeftButton.wasPressedThisFrame && !MouseInput.overUI) {
                    // Another part: cut that one instead.
                    var other = FeaturePicker.PartUnderMouse(out _);
                    if (other != null && other != part && PartCutting.IsCuttable(other))
                        BeginCut(other);
                }
                return;
            }
            if (!MouseInput.LeftButton.isPressed) {
                if (dragging == Handle.Ring) RingDial.Clear();
                dragging = Handle.None;
                ToolOptions.Rebuild();
                return;
            }
            Drag();
        }

        private void StartDrag(Handle handle, int axis) {
            dragging = handle;
            dragAxis = axis;
            dragDirection = PartAxis(axis);
            dragMoved = false;
            dragAngle = 0f;
            dragStartCenter = center;
            dragStartNormal = normal;
            dragStartU = u;
            dragStartV = v;
            dragStartMouse = Overlay.Mouse;
            dragStartPixel = MouseInput.Position;
            dragStartT = AxisParameter(center, dragDirection);
            dragFlat = !OnDial(out dragZero);
        }

        // Where the mouse is on the turn's plane, from the cut's centre (false: it's seen too edge on).
        private bool OnDial(out Vector3 from) {
            var ray = Overlay.ViewCamera.ScreenPointToRay(MouseInput.Position);
            from = Vector3.zero;
            if (Mathf.Abs(Vector3.Dot(ray.direction, dragDirection)) < 0.15f) return false;
            if (!new Plane(dragDirection, dragStartCenter).Raycast(ray, out var distance)) return false;
            from = ray.GetPoint(distance) - dragStartCenter;
            return from.sqrMagnitude > 1e-6f;
        }

        // Where the mouse ray passes closest to the line through origin along axis (as a distance along it).
        private static float AxisParameter(Vector3 origin, Vector3 axis) {
            var ray = Overlay.ViewCamera.ScreenPointToRay(MouseInput.Position);
            var w0 = origin - ray.origin;
            float a = Vector3.Dot(axis, axis), b = Vector3.Dot(axis, ray.direction), c = Vector3.Dot(ray.direction, ray.direction);
            float d = Vector3.Dot(axis, w0), e = Vector3.Dot(ray.direction, w0);
            var denominator = a * c - b * b;
            return Mathf.Abs(denominator) < 1e-6f ? 0f : (b * e - c * d) / denominator;
        }

        private void Drag() {
            if (!dragMoved) {
                // (a click on a handle changes nothing)
                if (Vector2.Distance(Overlay.Mouse, dragStartMouse) < 3f) return;
                dragMoved = true;
                if (dragging == Handle.Arrow) StartMove();
            }
            if (dragging == Handle.Arrow) {
                center = dragStartCenter + dragDirection * (AxisParameter(dragStartCenter, dragDirection) - dragStartT);
                SetDistance(Snap(Distance));
                return;
            }
            // Rings: the angle the mouse has turned round the cut's centre.
            float angle;
            if (!dragFlat && OnDial(out var now)) angle = Vector3.SignedAngle(dragZero, now, dragDirection);
            else if (dragFlat && Overlay.ToScreen(dragStartCenter, out var c))
                angle = -Vector2.SignedAngle(Overlay.Mouse - c, dragStartMouse - c) * Mathf.Sign(Vector3.Dot(Overlay.ViewCamera.transform.forward, dragDirection));
            else return;
            var free = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            dragAngle = PositionTool.snapping && !free ? Mathf.Round(angle / AngleStep) * AngleStep : Mathf.Round(angle);
            var rotation = Quaternion.AngleAxis(dragAngle, dragDirection);
            normal = (rotation * dragStartNormal).normalized;
            u = (rotation * dragStartU).normalized;
            v = (rotation * dragStartV).normalized;
        }

        // An arrow lying in the cut turns the cut square to it, where it is; either way the distance is measured the
        // way the cut moves.
        private void StartMove() {
            if (Mathf.Abs(Vector3.Dot(dragDirection, normal)) < 0.02f) {
                normal = dragDirection;
                MakeBasis();
            }
            if (Mathf.Abs(Vector3.Dot(dragDirection, measureAxis)) > 0.9999f) return;
            if (referenceIsEnd) SetEndReference(dragDirection);
            else measureAxis = dragDirection;
        }

        private void DrawHandles() {
            for (var i = 0; i < 3; i++) rings[i].Clear();
            if (mode == Mode.Chamfer || mode == Mode.Bend || targetDragging || !Overlay.ToScreen(center, out var middle)) return;
            if (dragging == Handle.Ring && dragMoved) {
                RingDial.Draw(dragStartCenter, dragDirection, dragStartPixel, MouseInput.Position, dragAngle, AngleStep,
                    Tilt.ToString("0.#", CultureInfo.InvariantCulture) + "° from square");
                return;
            }
            var ball = mode == Mode.Target ? Theme.Accent : overCenter ? Color.white : new Color(0.78f, 0.78f, 0.78f, 1f);
            if (mode == Mode.Move) {
                // The ones pointing away first, then the middle, then the ones pointing at the camera.
                var view = Overlay.ViewCamera.transform.forward;
                var order = new[] { 0, 1, 2 }.OrderByDescending(i => Vector3.Dot(PartAxis(i), view)).ToArray();
                var drawn = false;
                foreach (var i in order) {
                    if (!drawn && Vector3.Dot(PartAxis(i), view) <= 0f) {
                        Overlay.Disc(middle, 9f, ball, true);
                        drawn = true;
                    }
                    DrawAxis(i);
                }
                if (!drawn) Overlay.Disc(middle, 9f, ball, true);
                // The straight cut an arrow lying in the plane would make.
                if (hover == Handle.Arrow && dragging == Handle.None && Mathf.Abs(Vector3.Dot(PartAxis(hoverAxis), normal)) < 0.02f) {
                    var n = PartAxis(hoverAxis);
                    Vector3 a = normal, b = Vector3.Cross(n, a);
                    PlaneRect(a, b, n, out var at, out var halfA, out var halfB);
                    DrawRect(at, a * halfA, b * halfB, new Color(1f, 0.35f, 0.3f, 0.45f));
                }
            }
            else Overlay.Disc(middle, 9f, ball, true);
            if (overCenter) Overlay.Ring(middle, 12f, Color.white, 1.5f);
        }

        private void DrawAxis(int i) {
            var mine = dragging != Handle.None && dragAxis == i;
            if (dragging != Handle.None && !mine) return;   // while dragging, only what's dragged
            var axis = PartAxis(i);
            var length = HandleLength;
            Color Shade(Handle handle) => dragging == handle && mine || dragging == Handle.None && hover == handle && hoverAxis == i
                ? Color.Lerp(Theme.Axis(i), Color.white, 0.5f) : Theme.Axis(i);
            if (ArrowShown(i, out var from, out var tip)) {
                var color = Shade(Handle.Arrow);
                Overlay.Line(from, tip - (tip - from).normalized * 14f, color, 5f, true, 9f);
                Overlay.Arrowhead(tip, from, color, 22f, 17f);
            }
            if (RingShown(i) && dragging != Handle.Arrow)
                rings[i].AddRange(Overlay.WorldCircle(center + axis * length * RingAt, axis, length * RingSize, Shade(Handle.Ring), 3.5f, true));
        }

        /// <summary>V2 (#40): the keys for what the saw is doing now, for the corner card (ContextKeys).</summary>
        public static IEnumerable<(string keys, string words)> Keys() {
            if (active == null || !active.isActiveAndEnabled) yield break;
            var next = Keybinds.Label("SawTilt");
            switch (active.part == null ? Mode.Pick : active.mode) {
                case Mode.Pick:
                    yield return ("Click", "Choose the part to cut");
                    yield return ("Esc", "Transform tool");
                    break;
                case Mode.Move:
                    yield return ("Drag", "Arrows move it, rings turn it");
                    yield return ("Shift", "Don't snap");
                    if (!string.IsNullOrEmpty(next)) yield return (next, "Next straight cut");
                    yield return ("Enter", "Cut");
                    yield return ("Esc", "Cancel");
                    break;
                case Mode.Reference:
                case Mode.Target:
                    yield return ("Click", "A hole, corner, edge or face");
                    yield return ("Esc", "Back");
                    break;
                default:
                    yield return ("Enter", "Do it");
                    yield return ("Esc", "Back");
                    break;
            }
        }

        // ------------------------------------------------------------------ the plane

        private void UpdatePlaneObject() {
            if (planeObject == null) {
                planeObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
                planeObject.name = "Saw Cut Plane";
                Destroy(planeObject.GetComponent<Collider>());
                planeObject.layer = LayerMask.NameToLayer("Ignore Raycast");
                planeInstance = new Material(planeMaterial);
                TryMakeTransparent(planeInstance, new Color(0.95f, 0.25f, 0.22f, 0.32f));
                planeObject.GetComponent<Renderer>().sharedMaterial = planeInstance;
                planeObject.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            planeObject.SetActive(true);
            UpdateCrossed();
            planeObject.transform.SetPositionAndRotation(drawCenter, Quaternion.LookRotation(normal, v));
            planeObject.transform.localScale = new Vector3(drawHalfU * 2f, drawHalfV * 2f, 0.004f);
        }

        // URP Lit, see-through.
        private static void TryMakeTransparent(Material material, Color color) {
            if (!material.HasProperty("_Surface")) {
                material.color = color;
                return;
            }
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            material.color = color;
        }

        // V2: the parts the plane cuts with All parts on (outlined, and the plane covers them all); else just the
        // picked part's size.
        private void UpdateCrossed() {
            var key = (center, normal, cutAll);
            if (key == crossedFor && crossed.All(c => c != null)) return;
            crossedFor = key;
            foreach (var old in crossed)
                if (old != null && old != part) SetOutline(old, false);
            crossed = cutAll ? Crossed(out _) : new List<GameObject>();
            PlaneRect(u, v, normal, out drawCenter, out drawHalfU, out drawHalfV);
            if (!cutAll) return;
            float minU = float.MaxValue, maxU = float.MinValue, minV = float.MaxValue, maxV = float.MinValue;
            foreach (var obj in crossed)
                if (obj != part) OutlineFeature.SetOutline(obj.GetComponent<MeshRenderer>(), true, CrossedColor);
            // V2: with All parts the plane is drawn across the whole build (every part's extent along it), so it's
            // plain that it reaches everything; the parts it actually goes through are outlined.
            foreach (var obj in PartsManager.FindLoadedObjects()) {
                if (obj == null || obj.IsDeleted() || !obj.activeInHierarchy) continue;
                foreach (var c in FeaturePicker.Corners(obj)) {
                    var d = c - center;
                    minU = Mathf.Min(minU, Vector3.Dot(d, u) - 0.25f);
                    maxU = Mathf.Max(maxU, Vector3.Dot(d, u) + 0.25f);
                    minV = Mathf.Min(minV, Vector3.Dot(d, v) - 0.25f);
                    maxV = Mathf.Max(maxV, Vector3.Dot(d, v) + 0.25f);
                }
            }
            drawCenter = center + u * (minU + maxU) / 2f + v * (minV + maxV) / 2f;
            drawHalfU = (maxU - minU) / 2f;
            drawHalfV = (maxV - minV) / 2f;
        }

        private static readonly Color CrossedColor = new(1f, 0.45f, 0.35f, 1f);

        private void ClearCrossed() {
            foreach (var old in crossed)
                if (old != null && old != part) SetOutline(old, false);
            crossed.Clear();
            crossedFor = default;
        }

        private void DrawPlaneOutline() {
            DrawRect(drawCenter, u * drawHalfU, v * drawHalfV, new Color(1f, 0.35f, 0.3f, 0.9f));
        }

        private static void DrawRect(Vector3 middle, Vector3 a, Vector3 b, Color color) {
            var corners = new[] { middle + a + b, middle - a + b, middle - a - b, middle + a - b };
            for (var i = 0; i < 4; i++)
                Overlay.Line(corners[i], corners[(i + 1) % 4], color, 1.5f);
        }

        // ------------------------------------------------------------------ options bar

        private void BuildEditOptions(RectTransform bar) {
            if (mode == Mode.Chamfer) {
                BuildChamferOptions(bar);
                return;
            }
            if (mode == Mode.Bend) {
                BuildBendOptions(bar);
                return;
            }
            var (behind, ahead) = Pieces();
            var name = NameOf(part);
            ToolOptions.Note(bar, name.Length > 34 ? name.Substring(0, 33) + "…" : name);
            Ui.Divider(bar, true).Size(1f, 22f);
            ToolOptions.Segmented(bar, StraightNames, StraightIndex(), SetStraight);   // V2 (#40)
            ToolOptions.Note(bar, "Distance");
            var field = Ui.Field(bar, "Distance", Inch.Format(Distance, false), text => {
                if (Inch.TryParse(text, out var inches)) TypeDistance(inches);
            }, Theme.FontBody, TextAlignmentOptions.Center);
            field.Size(80f, 30f);
            ToolOptions.Note(bar, "Angle");
            var angle = Ui.Field(bar, "Angle", Tilt.ToString("0.#", CultureInfo.InvariantCulture) + "°", text => {
                if (float.TryParse(text.Replace("°", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var degrees)) SetTilt(degrees);
                else feedback.Show("Type an angle in degrees, like 45", FeedbackDisplay.DisplayType.alert);
            }, Theme.FontBody, TextAlignmentOptions.Center);
            angle.Size(60f, 30f);
            Ui.Tip(angle, "Cut angle", null, "Degrees from square (0 = straight across). Drag a ring on the handle to turn it.");
            var from = Ui.Button(bar, "From", "From: " + (referenceIsEnd ? "part end" : reference.Describe().ToLowerInvariant()), () => SetMode(Mode.Reference), mode == Mode.Reference, 5f, Theme.FontSmall);
            from.Size(-1f, 30f);
            Ui.Tip(from, "Measure from", null, "Click, then click a hole, corner or face on any part to measure the cut from it.");
            var to = Ui.Button(bar, "To", "Cut at a point", () => SetMode(Mode.Target), mode == Mode.Target, 5f, Theme.FontSmall);
            to.Size(-1f, 30f);
            Ui.Tip(to, "Cut at a point", null, "Click, then click a hole, corner, edge or face: the cut moves there (keeping its angle).");
            ToolOptions.Note(bar, "Pieces " + Inch.Format(behind) + " + " + Inch.Format(ahead));
            Ui.Divider(bar, true).Size(1f, 22f);
            // (V2, #40: the keys are on the corner card, ContextKeys)
            ToolOptions.Switch(bar, "All parts", cutAll, on => {
                cutAll = on;
                if (!on) ClearCrossed();
                var count = on ? Crossed(out _).Count : 1;
                feedback.Show(on ? "The plane reaches every part it crosses: " + count + (count == 1 ? " part" : " parts") + " (outlined) will be cut" : "Only the picked part is cut", FeedbackDisplay.DisplayType.success);
            });
            if (FlexWheelCut.IsFlexWheel(part)) {
                var wheel = Ui.Button(bar, "Flex", "Flex wheel", () => {
                    chamferView = part.transform.InverseTransformPoint(Overlay.ViewCamera != null ? Overlay.ViewCamera.transform.position : Vector3.zero);
                    wheelPicked = true;
                    teethMode = false;
                    ringRadius = FlexWheelCut.RingOff(part) ? 0f : FlexWheelCut.CutRadius(part, out ringFace);
                    if (ringRadius <= 0f) ringMode = false;
                    SetMode(Mode.Chamfer);
                    Dimension.Close();
                    CloseEditField();
                }, false, 5f, Theme.FontSmall);
                wheel.Size(-1f, 30f);
                Ui.Tip(wheel, "Flex wheel", null, "Take the outer ring (the tread) off so the spokes stick out, or chamfer the rim at 45°: an \"umbrella\" flex wheel for claws and intakes.");
            }
            if (GearChamfer.IsGear(part)) {
                var chamfer = Ui.Button(bar, "Chamfer", "Gear teeth", () => {
                    wheelPicked = false;
                    // The face toward the camera now stays the chosen one however the view turns.
                    chamferView = part.transform.InverseTransformPoint(Overlay.ViewCamera != null ? Overlay.ViewCamera.transform.position : Vector3.zero);
                    pickedTeeth.Clear();
                    gearMeasured = GearTeeth.Measure(part, out gearTeeth);
                    SetMode(Mode.Chamfer);
                    Dimension.Close();
                    CloseEditField();
                    feedback.Show("Chamfer: pick a size and face; the rings show where the bevel starts and ends", FeedbackDisplay.DisplayType.success);
                }, false, 5f, Theme.FontSmall);
                chamfer.Size(-1f, 30f);
                Ui.Tip(chamfer, "Gear teeth", null, "Chamfer the teeth round one face at 45° (a chamfered 48T fits inside a 2.75\" wheel, and chamfered teeth slide into mesh), or take teeth off (a slip gear).");
            }
            if (false && PartBend.IsBendable(part) && Mathf.Abs(Tilt) < 0.01f) {   // V2: bending is the Bend tool's now
                var bend = Ui.Button(bar, "Bend", "Bend here", () => {
                    bendAngle = 0f;
                    bendToward = 0f;
                    SetMode(Mode.Bend);
                    Dimension.Close();
                    CloseEditField();
                    feedback.Show("Bend: drag to point the end past the line where it should go, or type the angle", FeedbackDisplay.DisplayType.success);
                }, false, 5f, Theme.FontSmall);
                bend.Size(-1f, 30f);
                Ui.Tip(bend, "Bend here", null, "Bend the part at this line instead of cutting it (a smooth bend, like a real one). Set where first, the same way as a cut.");
            }
            var cut = Ui.Button(bar, "Cut", "Cut", ApplyCut, true, 5f);
            cut.Size(64f, 30f);
            Ui.Tip(cut, "Cut", "Enter", "Cut the part in two along the plane.");
        }

        // ------------------------------------------------------------------ bending (V2)

        // Where the bend starts along the straight part (inches from its low end), its length axis and that end.
        private bool BendFrame(out float start, out int axis, out float length) {
            var straight = PartBend.Straight(part);
            var frame = PartBend.Frame(part, straight);
            axis = frame.axis;
            length = frame.length;
            var local = Vector3.Scale(part.transform.InverseTransformPoint(center), part.transform.localScale);
            start = Mathf.Clamp(local[axis] - frame.low, 0f, frame.length);
            return frame.length > 0.1f;
        }

        private float BendRadius => Mathf.Max(0.1f, PartBend.Thickness(part, PartBend.Straight(part)) * bendRadiusScale);

        private PartBend.Bend CurrentBend() {
            BendFrame(out var start, out _, out _);
            return new PartBend.Bend { start = start, angle = bendAngle, toward = bendToward, radius = BendRadius };
        }

        private void PreviewBend() {
            var bends = PartBend.SavedBends(part);
            if (Mathf.Abs(bendAngle) > 0.01f) bends.Add(CurrentBend());
            PartBend.Show(part, bends);
        }

        private void UpdateBend() {
            if (!BendFrame(out var start, out var axis, out var length)) return;
            var t = part.transform;
            var rotation = t.rotation;
            var (along, _, _) = PartBend.Directions(axis, 0f);
            var up = Vector3.zero;
            up[(axis + 1) % 3] = 1f;
            var side = Vector3.Cross(along, up);
            var alongWorld = rotation * along;
            var color = new Color(1f, 0.55f, 0.2f, 0.95f);
            // The bend line: a ring round the part where it starts, and the way the far end now points.
            var thickness = PartBend.Thickness(part, PartBend.Straight(part));
            Overlay.WorldCircle(center, alongWorld, thickness * 1.4f, color, 2.5f);
            var (_, towardLocal, _) = PartBend.Directions(axis, bendToward);
            var pointing = rotation * (Quaternion.AngleAxis(bendAngle, Vector3.Cross(along, towardLocal)) * along);
            Overlay.Line(center, center + pointing * Mathf.Max(1f, (length - start) * 0.6f), color, 2f);
            if (Overlay.ToScreen(center, out var screen))
                Overlay.Text(screen + new Vector2(0f, -44f), bendAngle.ToString("0.#", CultureInfo.InvariantCulture) + "° bend, toward " + bendToward.ToString("0", CultureInfo.InvariantCulture) + "°", Theme.Text);

            // Drag: the end past the line points at the mouse (on a plane facing the camera through the bend).
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (MouseInput.LeftButton.wasPressedThisFrame && !MouseInput.overUI && MouseInput.withinScreen) bendDragging = true;
            if (bendDragging && !mouse.leftButton.isPressed) {
                bendDragging = false;
                ToolOptions.Rebuild();
                feedback.Show(bendAngle.ToString("0.#", CultureInfo.InvariantCulture) + "° bend: Enter (or Bend) to bend it", FeedbackDisplay.DisplayType.success);
            }
            if (!bendDragging) return;
            var camera = Overlay.ViewCamera != null ? Overlay.ViewCamera : Camera.main;
            if (camera == null) return;
            var ray = camera.ScreenPointToRay(MouseInput.Position);
            var plane = new Plane(-camera.transform.forward, center);
            if (!plane.Raycast(ray, out var distance)) return;
            var w = Quaternion.Inverse(rotation) * (ray.GetPoint(distance) - center);
            if (w.magnitude < 0.05f) return;
            var free = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            var angle = Vector3.Angle(along, w);
            angle = free ? Mathf.Round(angle) : Mathf.Round(angle / 5f) * 5f;
            var across = w - along * Vector3.Dot(w, along);
            if (across.magnitude > 0.02f) {
                var toward = Mathf.Atan2(Vector3.Dot(across, side), Vector3.Dot(across, up)) * Mathf.Rad2Deg;
                if (toward < 0f) toward += 360f;
                toward = free ? Mathf.Round(toward) : Mathf.Round(toward / 15f) * 15f % 360f;
                bendToward = toward;
            }
            angle = Mathf.Clamp(angle, 0f, 170f);
            bendAngle = angle;
            PreviewBend();
        }

        private void BuildBendOptions(RectTransform bar) {
            var name = NameOf(part);
            ToolOptions.Note(bar, name.Length > 30 ? name.Substring(0, 29) + "…" : name);
            Ui.Divider(bar, true).Size(1f, 22f);
            BendFrame(out var start, out _, out _);
            ToolOptions.Note(bar, "At " + Inch.Format(start));
            ToolOptions.Note(bar, "Angle");
            var angle = Ui.Field(bar, "Bend Angle", bendAngle.ToString("0.#", CultureInfo.InvariantCulture) + "°", text => {
                if (float.TryParse(text.Replace("°", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var degrees)) {
                    bendAngle = Mathf.Clamp(degrees, -170f, 170f);
                    PreviewBend();
                    ToolOptions.Rebuild();
                }
                else feedback.Show("Type an angle in degrees, like 45", FeedbackDisplay.DisplayType.alert);
            }, Theme.FontBody, TextAlignmentOptions.Center);
            angle.Size(60f, 30f);
            angle.gameObject.AddComponent<WheelStep>().step = d => {
                bendAngle = Mathf.Clamp(bendAngle + d * 5f, 0f, 170f);
                PreviewBend();
                ToolOptions.Rebuild();
            };
            Ui.Tip(angle, "Bend angle", "Wheel", "How far the end past the line turns (5° steps with the wheel).");
            ToolOptions.Note(bar, "Toward");
            var toward = Ui.Field(bar, "Bend Toward", bendToward.ToString("0", CultureInfo.InvariantCulture) + "°", text => {
                if (float.TryParse(text.Replace("°", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var degrees)) {
                    bendToward = ((degrees % 360f) + 360f) % 360f;
                    PreviewBend();
                    ToolOptions.Rebuild();
                }
            }, Theme.FontBody, TextAlignmentOptions.Center);
            toward.Size(56f, 30f);
            toward.gameObject.AddComponent<WheelStep>().step = d => {
                bendToward = ((bendToward + d * 15f) % 360f + 360f) % 360f;
                PreviewBend();
                ToolOptions.Rebuild();
            };
            Ui.Tip(toward, "Bend direction", "Wheel", "Which way round the part it bends, in degrees (15° steps with the wheel).");
            var index = System.Array.IndexOf(BendRadii, bendRadiusScale);
            ToolOptions.Segmented(bar, BendRadiusNames, index < 0 ? 1 : index, i => {
                bendRadiusScale = BendRadii[i];
                PreviewBend();
                feedback.Show(BendRadiusNames[i] + " bend: " + Inch.Format(BendRadius) + " radius", FeedbackDisplay.DisplayType.success);
            });
            Ui.Divider(bar, true).Size(1f, 22f);
            Ui.Hint(bar, "Drag", "point the end", "Shift", "free", "Esc", "back");
            var apply = Ui.Button(bar, "Apply Bend", "Bend", ApplyBend, true, 5f);
            apply.Size(64f, 30f);
            Ui.Tip(apply, "Bend", "Enter", "Bend the part (one undo step; saved with the build).");
        }

        private void ApplyBend() {
            if (part == null || mode != Mode.Bend) return;
            if (Mathf.Abs(bendAngle) < 0.5f) {
                feedback.Show("Drag to bend it first (or type an angle)", FeedbackDisplay.DisplayType.alert);
                return;
            }
            var bend = CurrentBend();
            if (bend.start + bend.radius * Mathf.Abs(bend.angle) * Mathf.Deg2Rad > PartBend.Frame(part, PartBend.Straight(part)).length - 0.05f) {
                feedback.Show("The bend runs off the end of the part: move it back or make it tighter", FeedbackDisplay.DisplayType.alert);
                return;
            }
            PartBend.Show(part, PartBend.SavedBends(part));
            PartBend.Add(part, bend);
            feedback.Show("Bent " + NameOf(part) + " " + bend.angle.ToString("0.#", CultureInfo.InvariantCulture) + "° at " + Inch.Format(bend.start) + " (" + Inch.Format(bend.radius) + " radius)", FeedbackDisplay.DisplayType.success);
            EndCut();
        }

        // ------------------------------------------------------------------ chamfering gear teeth (V2)

        private void BuildChamferOptions(RectTransform bar) {
            var name = NameOf(part);
            ToolOptions.Note(bar, name.Length > 30 ? name.Substring(0, 29) + "…" : name);
            Ui.Divider(bar, true).Size(1f, 22f);
            if (wheelPicked) {
                // V2 (build 164): a flex wheel: take the outer ring off, or chamfer the rim.
                if (ringRadius > 0f)
                    ToolOptions.Segmented(bar, new[] { "Remove outer ring", "Chamfer" }, ringMode ? 0 : 1, i => {
                        ringMode = i == 0;
                        ToolOptions.Rebuild();
                    });
                else ringMode = false;
                if (ringMode) {
                    ToolOptions.Note(bar, "Cut at " + Inch.Format(ringRadius * 2f) + " across: the spokes stay");
                    Ui.Divider(bar, true).Size(1f, 22f);
                    Ui.Hint(bar, "Enter", "cut", "Esc", "back");
                    var back = Ui.Button(bar, "Back", "Back to cut", () => SetMode(Mode.Move), false, 5f, Theme.FontSmall);
                    back.Size(-1f, 30f);
                    var cut = Ui.Button(bar, "Apply", "Remove ring", ApplyChamfer, true, 5f);
                    cut.Size(-1f, 30f);
                    Ui.Tip(cut, "Remove outer ring", "Enter", "Cut the tread ring off along the red circle (one undo step; saved with the build).");
                    return;
                }
                BuildChamferSize(bar);
                return;
            }
            // V2: chamfer the teeth, or take some off.
            ToolOptions.Segmented(bar, new[] { "Chamfer", "Take off teeth" }, teethMode ? 1 : 0, i => {
                teethMode = i == 1;
                feedback.Show(teethMode ? "Click the teeth to take off (again to put one back), then Take off" : "Chamfer: pick a size and face", FeedbackDisplay.DisplayType.success);
                ToolOptions.Rebuild();
            });
            if (teethMode) {
                BuildTeethOptions(bar);
                return;
            }
            BuildChamferSize(bar);
        }

        private void BuildChamferSize(RectTransform bar) {
            ToolOptions.Note(bar, "Chamfer");
            var labels = GearChamfer.Sizes.Select(s => Inch.Format(s)).ToArray();
            var size = Popup.Choice(bar, labels, chamferSize, i => {
                chamferSize = i;
                feedback.Show("Chamfer " + labels[i] + " at 45°", FeedbackDisplay.DisplayType.success);
                ToolOptions.Rebuild();
            }, 80f);
            size.gameObject.AddComponent<WheelStep>().step = d => {
                chamferSize = Mathf.Clamp(chamferSize + d, 0, GearChamfer.Sizes.Length - 1);
                ToolOptions.Rebuild();
            };
            Ui.Tip(size, "Chamfer size", null, "How far the bevel cuts into the rim and the face (45°). The wheel over it steps sizes.");
            // V2: one face (kept as the part turns: orbit round it freely) or both; Switch side flips which.
            ToolOptions.Segmented(bar, new[] { "One face", "Both faces" }, chamferSide == GearChamfer.Side.Both ? 1 : 0, i => {
                chamferSide = i == 1 ? GearChamfer.Side.Both : GearChamfer.Side.Near;
                feedback.Show(i == 1 ? "Both faces" : "One face (the outlined rings)", FeedbackDisplay.DisplayType.success);
                ToolOptions.Rebuild();
            });
            if (chamferSide != GearChamfer.Side.Both) {
                var flip = Ui.Button(bar, "Switch", "Switch side", () => {
                    chamferView = part.transform.InverseTransformPoint(2f * part.transform.TransformPoint(part.GetComponent<MeshFilter>().sharedMesh.bounds.center) - part.transform.TransformPoint(chamferView));
                    feedback.Show("The other face", FeedbackDisplay.DisplayType.success);
                }, false, 5f, Theme.FontSmall);
                flip.Size(-1f, 30f);
                Ui.Tip(flip, "Switch side", null, "Chamfer the other face instead.");
            }
            Ui.Divider(bar, true).Size(1f, 22f);
            Ui.Hint(bar, "Enter", "chamfer", "Esc", "back");
            var back = Ui.Button(bar, "Back", "Back to cut", () => SetMode(Mode.Move), false, 5f, Theme.FontSmall);
            back.Size(-1f, 30f);
            var apply = Ui.Button(bar, "Apply", "Chamfer", ApplyChamfer, true, 5f);
            apply.Size(-1f, 30f);
            Ui.Tip(apply, "Chamfer", "Enter", "Cut the bevel into the rim (one undo step; saved with the build).");
        }

        private void BuildTeethOptions(RectTransform bar) {
            if (!gearMeasured) {
                ToolOptions.Note(bar, "Couldn't find this gear's teeth");
                return;
            }
            ToolOptions.Note(bar, pickedTeeth.Count == 0 ? "Click teeth to pick them" : pickedTeeth.Count + " of " + gearTeeth.teeth + (pickedTeeth.Count == 1 ? " tooth" : " teeth") + " picked");
            if (pickedTeeth.Count > 0) {
                var clear = Ui.Button(bar, "Clear", "Clear", () => {
                    pickedTeeth.Clear();
                    ToolOptions.Rebuild();
                }, false, 5f, Theme.FontSmall);
                clear.Size(-1f, 30f);
            }
            Ui.Divider(bar, true).Size(1f, 22f);
            Ui.Hint(bar, "Click", "a tooth", "Enter", "take off", "Esc", "back");
            var back = Ui.Button(bar, "Back", "Back to cut", () => SetMode(Mode.Move), false, 5f, Theme.FontSmall);
            back.Size(-1f, 30f);
            var apply = Ui.Button(bar, "Apply", "Take off", ApplyChamfer, true, 5f);
            apply.Size(-1f, 30f);
            Ui.Tip(apply, "Take off teeth", "Enter", "Cut the picked teeth down to the bottom of the gaps beside them (the teeth next to them stay whole). One undo step; saved with the build.");
        }

        // The teeth as dots on the face toward the camera: hover one, click to pick it (red).
        // V2: picking teeth to take off: the mouse anywhere on a tooth (or the gap round it, out to the tip) picks it,
        // and the whole tooth lights up (white under the mouse, red when picked).
        private void DrawTeeth() {
            if (!gearMeasured) return;
            var t = part.transform;
            var camera = Overlay.ViewCamera;
            if (camera == null) return;
            var toward = Vector3.Dot(t.TransformDirection(gearTeeth.axis), camera.transform.position - t.TransformPoint(gearTeeth.center)) > 0f ? 1f : -1f;
            var mouse = Overlay.Mouse;
            var face = gearTeeth.center + gearTeeth.axis * (toward * gearTeeth.thickness / 2f);
            hoveredTooth = -1;
            if (!MouseInput.overUI && MouseInput.withinScreen) {
                // Where the mouse is on the gear: on the part itself, else on its near face's plane.
                var ray = camera.ScreenPointToRay(MouseInput.Position);
                Vector3? local = null;
                foreach (var hit in Physics.RaycastAll(ray, Mathf.Infinity, LayerMask.GetMask("Default")).OrderBy(h => h.distance))
                    if (FeaturePicker.PartOf(hit.collider.gameObject) == part) {
                        local = t.InverseTransformPoint(hit.point);
                        break;
                    }
                if (!local.HasValue) {
                    var plane = new Plane(t.TransformDirection(gearTeeth.axis), t.TransformPoint(face));
                    if (plane.Raycast(ray, out var distance)) local = t.InverseTransformPoint(ray.GetPoint(distance));
                }
                if (local.HasValue) {
                    var offset = local.Value - gearTeeth.center;
                    offset -= gearTeeth.axis * Vector3.Dot(offset, gearTeeth.axis);
                    var radius = offset.magnitude;
                    if (radius > gearTeeth.root * 0.8f && radius < gearTeeth.tip * 1.12f) {
                        var polar = Mathf.Atan2(Vector3.Dot(offset, gearTeeth.b), Vector3.Dot(offset, gearTeeth.a));
                        var k = Mathf.RoundToInt((polar - gearTeeth.phase) / (2f * gearTeeth.HalfPitch));
                        hoveredTooth = ((k % gearTeeth.teeth) + gearTeeth.teeth) % gearTeeth.teeth;
                    }
                }
            }
            void Tooth(int k, Color line, Color fill) {
                var center = gearTeeth.AngleOf(k);
                var half = gearTeeth.HalfPitch * 0.92f;
                var outline = new List<Vector2>();
                void Add(float angle, float radius) {
                    if (Overlay.ToScreen(t.TransformPoint(face + gearTeeth.Radial(angle) * radius), out var at)) outline.Add(at);
                }
                for (var i = 0; i <= 6; i++) Add(center - half + 2f * half * i / 6f, gearTeeth.root);
                for (var i = 6; i >= 0; i--) Add(center - half * 0.55f + 2f * half * 0.55f * i / 6f, gearTeeth.tip);
                if (outline.Count < 3) return;
                var middle = Vector2.zero;
                foreach (var p in outline) middle += p;
                middle /= outline.Count;
                var fan = new List<Vector2> { middle };
                fan.AddRange(outline);
                fan.Add(outline[0]);
                Overlay.Fan(fan, fill);
                for (var i = 0; i < outline.Count; i++) Overlay.Line(outline[i], outline[(i + 1) % outline.Count], line, 2f);
            }
            var red = new Color(1f, 0.3f, 0.25f);
            foreach (var k in pickedTeeth) Tooth(k, red, new Color(red.r, red.g, red.b, 0.35f));
            if (hoveredTooth >= 0) Tooth(hoveredTooth, Color.white, new Color(1f, 1f, 1f, pickedTeeth.Contains(hoveredTooth) ? 0.15f : 0.25f));
            Overlay.WorldCircle(t.TransformPoint(face), t.TransformDirection(gearTeeth.axis), gearTeeth.root * t.lossyScale.x, new Color(1f, 0.35f, 0.3f, 0.6f), 1.5f);
            if (hoveredTooth >= 0) {
                Overlay.MouseText(pickedTeeth.Contains(hoveredTooth) ? "Keep this tooth" : "Take off this tooth (down to the red circle)", Color.white);
                if (MouseInput.LeftButton.wasPressedThisFrame) {
                    if (!pickedTeeth.Remove(hoveredTooth)) pickedTeeth.Add(hoveredTooth);
                    Audio.Sounds.Play(Audio.Sounds.Tick);
                    ToolOptions.Rebuild();
                }
            }
        }

        private void DrawChamfer() {
            if (part == null) return;
            if (teethMode && !wheelPicked) {
                DrawTeeth();
                return;
            }
            var t = part.transform;
            if (wheelPicked && ringMode && ringRadius > 0f) {
                // V2 (build 164): where the ring comes off, on both faces of the wheel.
                var red = new Color(1f, 0.35f, 0.3f, 0.95f);
                foreach (var face in GearChamfer.Faces(part))
                    Overlay.WorldCircle(t.TransformPoint(face.center), t.TransformDirection(face.inward), ringRadius * t.lossyScale.x, red, 2f);
                return;
            }
            var size = GearChamfer.Sizes[chamferSize];
            var color = new Color(1f, 0.35f, 0.3f, 0.95f);
            foreach (var face in GearChamfer.Picked(part, chamferSide, part.transform.TransformPoint(chamferView))) {
                var axis = t.TransformDirection(face.inward);
                // Where the bevel starts on the face, and where it meets the tooth tips.
                Overlay.WorldCircle(t.TransformPoint(face.center), axis, (face.radius - size) * t.lossyScale.x, color, 2f);
                Overlay.WorldCircle(t.TransformPoint(face.center + face.inward * size), axis, face.radius * t.lossyScale.x, new Color(color.r, color.g, color.b, 0.55f), 1.5f);
            }
        }

        private void ApplyChamfer() {
            if (part == null || mode != Mode.Chamfer) return;
            if (wheelPicked && ringMode) {
                var (said, worked) = FlexWheelCut.RemoveRing(part);
                feedback.Show(NameOf(part) + ": " + said, worked ? FeedbackDisplay.DisplayType.success : FeedbackDisplay.DisplayType.alert);
                if (worked) EndCut();
                return;
            }
            if (teethMode && !wheelPicked) {
                var (said, worked) = gearMeasured ? GearTeeth.Apply(part, gearTeeth, pickedTeeth) : ("Couldn't find this gear's teeth", false);
                feedback.Show(NameOf(part) + ": " + said, worked ? FeedbackDisplay.DisplayType.success : FeedbackDisplay.DisplayType.alert);
                if (worked) {
                    pickedTeeth.Clear();
                    EndCut();
                }
                return;
            }
            var (message, ok) = GearChamfer.Apply(part, chamferSide, GearChamfer.Sizes[chamferSize], part.transform.TransformPoint(chamferView));
            feedback.Show(NameOf(part) + ": " + message, ok ? FeedbackDisplay.DisplayType.success : FeedbackDisplay.DisplayType.alert);
            if (ok) EndCut();
        }


        private void LateUpdate() {
            // The options bar shows the live distance and pieces while dragging.
            if (part != null && dragging != Handle.None && Time.frameCount % 6 == 0)
                ToolOptions.Rebuild();
        }

        // ------------------------------------------------------------------ cutting

        private struct Cut {
            public Kind kind;
            public GameObject part;
            public string typeId, param1;
            public bool plate;
            public int axis;            // part space axis the cut goes across
            public int count, other;    // Holes: holes along the axis, and across it (plates)
            public int first;           // Holes: holes kept on the negative side
            public float length, at;    // Shaft: total length and where it's cut (from its start), inches
            public Vector3 point, normal; // Mesh: the plane in part space
        }

        private enum Kind { Holes, Shaft, Mesh }

        private void ApplyCut() {
            if (part == null) return;
            CloseEditField();
            var main = part;
            var targets = new List<GameObject> { main };
            var grouped = 0;
            if (cutAll) targets.AddRange(Crossed(out grouped).Where(p => p != main));
            ClearCrossed();
            var before = new List<IElement>();
            var after = new List<IElement>();
            string mainResult = null;
            var done = 0;
            foreach (var target in targets) {
                part = target;
                if (CutOne(out var result, before, after, targets.Count == 1)) {
                    done++;
                    mainResult ??= NameOf(target) + " " + result;
                }
            }
            part = main;
            if (done == 0) {
                if (targets.Count > 1) feedback.Show("The plane doesn't go through any part", FeedbackDisplay.DisplayType.alert);
                return;
            }

            EndCut();
            // Nothing stays selected on a part that's gone (a selected hole's marker would float there).
            foreach (var manager in FindObjectsByType<SelectionSystem.SelectionManager>(FindObjectsSortMode.None))
                manager.ClearCurrent();
            // Undo: the current state learns the pieces didn't exist yet; the new state swaps the parts for them.
            StateSystem.AddElements(before);
            StateSystem.AddState(new State(after));

            FindObjectOfType<PartListOutput>()?.CalculatePartsList();
            var missed = targets.Count - done;
            var note = (missed > 0 ? ", " + missed + " couldn't be cut there (a one-hole piece)" : "") + (grouped > 0 ? ", " + grouped + " in groups left alone (take them out of the group to cut them)" : "");
            feedback.Show((done == 1 ? "Cut " + mainResult : "Cut " + done + " parts along the plane") + note, FeedbackDisplay.DisplayType.success);
        }

        // V2: every cuttable part the (endless) plane goes through, connected to the picked one or not: its mesh has
        // points on both sides (its box isn't enough: a bent part's box can cross where the part doesn't). Parts in
        // a group (a Pivot) are counted apart: they're cut on their own.
        private List<GameObject> Crossed(out int grouped) {
            grouped = 0;
            var list = new List<GameObject>();
            foreach (var obj in PartsManager.FindLoadedObjects()) {
                if (obj == null || obj.IsDeleted() || !PartCutting.IsCuttable(obj)) continue;
                if (!obj.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                var t = obj.transform;
                // Quick test on its box first.
                float min = float.MaxValue, max = float.MinValue;
                foreach (var c in FeaturePicker.Corners(obj)) {
                    var d = Vector3.Dot(c - center, normal);
                    min = Mathf.Min(min, d);
                    max = Mathf.Max(max, d);
                }
                if (!(min < -0.01f && max > 0.01f)) continue;
                // Then its points (in its own space: the plane taken there).
                var localPoint = t.InverseTransformPoint(center);
                var localNormal = t.InverseTransformDirection(normal);
                var vertices = MeshVertices(filter.sharedMesh);
                bool below = false, above = false;
                var step = Mathf.Max(1, vertices.Length / 6000);
                for (var i = 0; i < vertices.Length && !(below && above); i += step) {
                    var d = Vector3.Dot(vertices[i] - localPoint, localNormal);
                    if (d < -0.005f) below = true;
                    else if (d > 0.005f) above = true;
                }
                if (!(below && above)) continue;
                if (obj != part && obj.transform.parent != null && obj.transform.parent.GetComponent<Pivot>() != null) {
                    grouped++;
                    continue;
                }
                list.Add(obj);
            }
            return list;
        }

        private static readonly Dictionary<Mesh, Vector3[]> vertexCache = new();

        private static Vector3[] MeshVertices(Mesh mesh) {
            if (vertexCache.TryGetValue(mesh, out var v)) return v;
            v = mesh.isReadable ? mesh.vertices : new Vector3[0];
            if (vertexCache.Count > 400) vertexCache.Clear();
            vertexCache[mesh] = v;
            return v;
        }

        // Cuts the part in two; the undo elements go into before/after. False (with a message when it's the only
        // part being cut) if it can't be cut here.
        private bool CutOne(out string result, List<IElement> before, List<IElement> after, bool alone) {
            result = null;
            var cut = Plan();
            var target = part;
            if (cut.kind == Kind.Holes && cut.count < 2) {
                if (alone) feedback.Show("A single-hole piece can't be cut any shorter", FeedbackDisplay.DisplayType.alert);
                return false;
            }

            GameObject first, second;
            switch (cut.kind) {
                case Kind.Holes: {
                    var firstCount = cut.first;
                    var secondCount = cut.count - cut.first;
                    first = Make(cut, firstCount, FirstHole(cut.count) + HoleSpacing * (firstCount - 1) / 2f);
                    second = Make(cut, secondCount, FirstHole(cut.count) + HoleSpacing * firstCount + HoleSpacing * (secondCount - 1) / 2f);
                    result = "into " + firstCount + " and " + secondCount + (cut.plate ? " rows" : " holes");
                    break;
                }
                case Kind.Shaft:
                    first = MakeShaft(cut, cut.at, 0f);
                    second = MakeShaft(cut, cut.length - cut.at, cut.at);
                    result = "into " + Inch.Format(cut.at) + " and " + Inch.Format(cut.length - cut.at);
                    break;
                default: {
                    var (behind, ahead) = Pieces();
                    MeshPieces(cut, out first, out second);
                    result = "into " + Inch.Format(behind) + " and " + Inch.Format(ahead);
                    break;
                }
            }

            if (first == null || second == null) {
                if (first != null) Destroy(first);
                if (second != null) Destroy(second);
                if (alone) feedback.Show("The plane doesn't go through the part", FeedbackDisplay.DisplayType.alert);
                return false;
            }

            if (cut.kind != Kind.Mesh) {
                // Same color and place in the hierarchy as the part that was cut, and its drilled holes.
                var color = target.GetComponent<Renderer>().material.color;
                foreach (var piece in new[] { first, second }) {
                    piece.transform.SetParent(target.transform.parent, true);
                    piece.GetComponent<Renderer>().material.color = color;
                    CarryDrilledHoles(target, piece);
                }
            }
            foreach (var piece in new[] { first, second })
                SetOutline(piece, false);

            before.Add(Element(target, true));
            before.Add(Element(first, false));
            before.Add(Element(second, false));
            new ObjectElement(target).ApplyExistence(false);
            after.Add(Element(target, false));
            after.Add(Element(first, true));
            after.Add(Element(second, true));
            return true;
        }

        // Which kind of cut: generated parts cut squarely where their generator can make the pieces.
        private Cut Plan() {
            var t = part.transform;
            var saved = part.GetComponent<SavedObject>();
            var idParts = saved.id.Split('-');
            var type = PartsManager.GetPartType(saved.id);
            var generator = type != null ? type.GetComponent<PartGenerator>() : null;
            var cut = new Cut {
                part = part, typeId = idParts[0], param1 = idParts.Length > 1 ? idParts[1] : "",
                point = t.InverseTransformPoint(center), normal = t.InverseTransformDirection(normal).normalized,
                kind = Kind.Mesh,
            };
            var edited = !string.IsNullOrEmpty(saved.state) && saved.state.Contains("cut:");
            if (edited) return cut;

            int SquareAxis() {
                for (var i = 0; i < 3; i++)
                    if (Mathf.Abs(cut.normal[i]) > 0.99999f) return i;
                return -1;
            }
            var square = SquareAxis();
            if (square < 0) return cut;
            var coordinate = cut.point[square];

            if (generator is AluminumPartGenerator && square == 0 && idParts.Length >= 3 && int.TryParse(idParts[2], out cut.count)) {
                if (OnGap(coordinate, cut.count, out cut.first)) { cut.kind = Kind.Holes; cut.axis = 0; }
            }
            else if (generator is PlatePartGenerator && square <= 1 && idParts.Length >= 3
                     && int.TryParse(idParts[1], out var length) && int.TryParse(idParts[2], out var width)) {
                var count = square == 0 ? length : width;
                if (OnGap(coordinate, count, out cut.first)) {
                    cut.kind = Kind.Holes;
                    cut.plate = true;
                    cut.axis = square;
                    cut.count = count;
                    cut.other = square == 0 ? width : length;
                }
            }
            else if (generator is ShaftPartGenerator && square == 2 && idParts.Length >= 3
                     && float.TryParse(idParts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out cut.length)) {
                var bounds = part.GetComponent<MeshFilter>().sharedMesh.bounds;
                var along = (coordinate - bounds.min.z) / Mathf.Max(bounds.size.z, 1e-5f) * cut.length;
                if (along > 0.01f && along < cut.length - 0.01f) {
                    cut.kind = Kind.Shaft;
                    cut.axis = 2;
                    cut.at = Mathf.Round(along * 1000f) / 1000f;
                }
            }
            return cut;
        }

        // Whether a coordinate is in the middle of a gap between two holes (and which).
        private static bool OnGap(float coordinate, int count, out int first) {
            first = Mathf.RoundToInt((coordinate - FirstHole(count) - HoleSpacing / 2f) / HoleSpacing) + 1;
            var gap = FirstHole(count) + HoleSpacing * (first - 1) + HoleSpacing / 2f;
            return first >= 1 && first <= count - 1 && Mathf.Abs(gap - coordinate) < 0.002f;
        }

        private static float FirstHole(int count) => HoleSpacing * (-count + 1) / 2f;

        // Two copies of the part, each keeping one side of the cut.
        private static void MeshPieces(Cut cut, out GameObject first, out GameObject second) {
            first = Clone(cut.part);
            second = Clone(cut.part);
            var firstOk = PartCutting.Cut(first, cut.point, -cut.normal);
            var secondOk = PartCutting.Cut(second, cut.point, cut.normal);
            if (!firstOk || !secondOk) {
                Destroy(first);
                Destroy(second);
                first = second = null;
                return;
            }
            PartCutting.Record(first.GetComponent<SavedObject>(), cut.point, -cut.normal);
            PartCutting.Record(second.GetComponent<SavedObject>(), cut.point, cut.normal);
            foreach (var piece in new[] { first, second })
                if (piece.TryGetComponent(out PartName partName) && !partName.name.EndsWith("(cut)"))
                    partName.name += " (cut)";
        }

        private static GameObject Clone(GameObject part) {
            var copy = Instantiate(part, part.transform.position, part.transform.rotation, part.transform.parent);
            copy.name = part.name;
            var source = part.GetComponent<Renderer>();
            var renderer = copy.GetComponent<Renderer>();
            renderer.materials = source.sharedMaterials.Select(m => m != null ? new Material(m) : null).ToArray();
            return copy;
        }

        private static void CarryDrilledHoles(GameObject from, GameObject to) {
            var holes = PartDrilling.Holes(to);
            foreach (var drilled in PartDrilling.Holes(from).Where(PartDrilling.IsRound)) {
                var position = drilled.transform.position;
                var match = holes.FirstOrDefault(h => (h.transform.position - position).sqrMagnitude < 0.0001f && !PartDrilling.IsRound(h));
                if (match == null)
                    continue;
                var index = holes.IndexOf(match);
                var diameter = drilled.transform.localScale.x;
                if (PartDrilling.Drill(to, index, diameter))
                    PartDrilling.Record(to.GetComponent<SavedObject>(), index, diameter);
            }
        }

        private static ObjectElement Element(GameObject obj, bool exists) {
            var element = new ObjectElement(obj);
            element.existing = exists;
            return element;
        }

        private static string NameOf(GameObject part) => PartLabels.Short(part);

        private static GameObject Make(Cut cut, int count, float center) {
            string id;
            if (!cut.plate)
                id = cut.typeId + "-" + cut.param1 + "-" + count;
            else if (cut.axis == 0)
                id = cut.typeId + "-" + count + "-" + cut.other;
            else
                id = cut.typeId + "-" + cut.other + "-" + count;

            var local = Vector3.zero;
            local[cut.axis] = center;
            var t = cut.part.transform;
            return PartsManager.GeneratePart(id, t.TransformPoint(local), t.rotation);
        }

        // A shaft <paramref name="length"/> long starting <paramref name="from"/> inches along the cut one.
        private static GameObject MakeShaft(Cut cut, float length, float from) {
            var t = cut.part.transform;
            var bounds = cut.part.GetComponent<MeshFilter>().sharedMesh.bounds;
            // The shaft mesh is one unit long, scaled to its length along z: its start sits at min.z * length.
            var start = t.position + t.forward * (bounds.min.z * cut.length);
            var position = start + t.forward * (from - bounds.min.z * length);
            var id = cut.typeId + "-" + cut.param1 + "-" + length.ToString("0.###", CultureInfo.InvariantCulture);
            return PartsManager.GeneratePart(id, position, t.rotation);
        }
    }
}
