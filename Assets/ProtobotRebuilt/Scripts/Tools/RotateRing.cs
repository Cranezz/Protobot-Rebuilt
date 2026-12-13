using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Protobot.StateSystems;

namespace Protobot.Tools {
    public class RotateRing : RotationTool {
        public static bool snapping = false;
        
        [SerializeField] private Camera refCamera = null; //used for dot product angle comparison

        [SerializeField] private VectorLink rotVectorLink;
        
        private Vector3 initRotVector; //the initial Vector to rotate about

        private Vector3 initMouseVector; //the initial Vector between the mouse position and the selection position
        // V2: measured from where the ring was when the drag began (a part turning about a joint carries the ring
        // round with it, which made the angle jump).
        private Vector3 MouseVector => (MouseInput.Position - (dragging ? initScreen : refCamera.WorldToScreenPoint(transform.position))).normalized;
        private Vector3 initScreen;
        private bool dragging;
        private Quaternion initRot; //the intiial rotation of the selection
        private Vector3 initPos, initOffset; // V2: where the part and the gizmo were when the drag started

        private Quaternion finalRotation = Quaternion.identity;
        private Vector2 initMouseScreen;   // V2: where the drag began, for the dial
        private float lastAngle;
        public override Quaternion FinalRotation => finalRotation;

        private static float Increment => TransformGizmo.TurnStep; // V2: set in the tool options (was 5°)

        //Main functions
        // V2 (build 187): the angle turned from where the part was when the ring was first pressed: the mouse's (from
        // where this press began, on top of what earlier presses of the same open box turned), or the number typed.
        private float MouseAngle() {
            float angle = angleBase + Vector2.SignedAngle(MouseVector, initMouseVector);

            // V2: Ctrl turns in big steps (45°, Ctrl+Shift 15°) whether snapping is on or not.
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var ctrl = keyboard != null && (keyboard.ctrlKey.isPressed || keyboard.leftCommandKey.isPressed);
            var step = ctrl ? (keyboard.shiftKey.isPressed ? 15f : 45f) : Increment;
            lastStep = step;
            if (snapping || ctrl)
                angle = Mathf.Round(angle / step) * step; //force values to round at specific increment
            return angle;
        }

        public override void Rotate() {
            if (held) mouseAngle = MouseAngle();
            var typed = Interface.TypeIn.Value;
            float angle = typed.HasValue ? typed.Value : mouseAngle;   // V2 (build 187): a typed angle wins
            lastAngle = angle;  // V2: shown on the dial

            float camDot = Vector3.Dot(refCamera.transform.forward, initRotVector); //finds the dot product between the camera direction vs. the look direction of this rotate ring
            Quaternion newRot = Quaternion.AngleAxis(angle, -initRotVector * Mathf.Sign(camDot)) * initRot;
            
            // V2: turn about the gizmo (a group's middle), not only about the clicked part's own middle.
            var center = initPos + initOffset;
            var newPos = center + newRot * Quaternion.Inverse(initRot) * (initPos - center);
            movementManager.NextKind = Motion.Linkage.MoveKind.Rotate;  // V2: a part on a joint to a grounded one only turns about it
            movementManager.DisplaceTo(new Protobot.Transformations.Displacement(newPos, newRot));

            finalRotation = newRot;
        }

        public override void Initialize() {
            pressFrame = Time.frameCount;  // V2 (build 187)
            held = true;
            if (editing) {
                // V2 (build 187): pressed again while its box is open: the mouse carries on from the angle it's at
                // (the same turn, one undo step), and what was typed is cleared.
                angleBase = lastAngle;
                mouseAngle = lastAngle;
                initMouseVector = MouseVector;
                initMouseScreen = MouseInput.Position;
                Interface.TypeIn.Start();
                typedBefore = "";
                return;
            }
            dragging = false;
            initScreen = refCamera.WorldToScreenPoint(transform.position);
            initMouseScreen = MouseInput.Position;  // V2
            lastAngle = mouseAngle = angleBase = 0f;
            initMouseVector = MouseVector;
            dragging = true;

            initRot = refObj.transform.rotation;
            initPos = refObj.transform.position;
            var canvas = GetComponentInParent<MatchObjectLinkTransform>();
            initOffset = canvas != null && canvas.centerOnGroup ? TransformGizmo.Offset : Vector3.zero;
            initRotVector = rotVectorLink.Vector;
            initCenter = initPos + initOffset;  // V2: the dial lies round the turn's axis
            dialAxis = -initRotVector * Mathf.Sign(Vector3.Dot(refCamera.transform.forward, initRotVector));

            // V2 (build 187): the angle box opens at once (type a number: no Tab), and the parts are kept as they were
            // to draw their contour there.
            editing = true;
            open = this;
            Interface.TypeIn.Start();
            typedBefore = "";
            ghost = Interface.Ghost.Capture(movementManager.GetMovingConnectedObjs());
        }

        private Vector3 initCenter, dialAxis;
        private float lastStep = 5f;

        //Input Events
        public override void OnDrag() {
            if (MouseInput.LeftButton.isPressed)
                Rotate();
        }

        public override void OnEndDrag() {
            held = false;  // V2 (build 187): the box stays open
        }

        public override void OnPointerUp() {
            held = false;
        }

        // V2 (build 187, the user: a box as soon as the ring is clicked; letting go stops the turning but the box stays
        // until a click away or Enter): pressing a ring opens an angle box (Interface.TypeIn: no text box, typed
        // characters are read) by the mouse. While held the mouse turns the part; after letting go the part stays and
        // a number typed turns it that far from where it was (the dial shows the turn from the start and the part's
        // contour stays there). Enter or a click anywhere else keeps it; Esc clears what was typed, then puts it back.
        // The move stays one continuous move (ClickDragTool.KeepsMove) until then: one undo step.
        private static RotateRing open;
        private bool editing, held;
        private float angleBase, mouseAngle;
        private int pressFrame = -1;
        private Vector2 boxMouse;
        private Interface.Overlay.Label box;
        private List<Interface.Ghost.Piece> ghost;
        private string typedBefore = "";

        /// <summary>The ring whose angle box is open (null: none).</summary>
        public static RotateRing Open => open;

        protected override bool KeepsMove => editing;

        /// <summary>Closes another ring's open box first (a press on any move handle).</summary>
        public static void CloseOpen(ClickDragTool pressed) {
            if (open != null && open != pressed) open.Commit();
        }

        /// <summary>Keeps the turn as it is and closes the box (one undo step).</summary>
        public void Commit() {
            if (!editing) return;
            editing = false;
            held = false;
            dragging = false;
            if (open == this) open = null;
            ghost = null;
            box = null;
            Interface.TypeIn.Stop();
            movementManager.FinishNow();
        }

        private void Cancel() {
            Interface.TypeIn.Start();   // nothing typed
            mouseAngle = 0f;
            held = false;
            Rotate();
            Commit();
        }

        private void Typing() {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            Interface.TypeIn.Read();
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) {
                if (Interface.TypeIn.Text.Length > 0) {
                    Interface.TypeIn.Start();   // back to the mouse's angle
                    typedBefore = "";
                    Rotate();
                }
                else if (!held) Cancel();
                return;
            }
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) {
                Rotate();
                Commit();
                return;
            }
            if (Interface.TypeIn.Text != typedBefore) {
                typedBefore = Interface.TypeIn.Text;
                Rotate();
            }
        }

        private static string Number(float value) {
            var shown = Mathf.Round(value * 100f) / 100f;
            return (shown > 0f ? "+" : "") + shown.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        private string BoxLabel() {
            var caret = Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f ? "<color=#4DA3FF>|</color>" : "<color=#00000000>|</color>";
            var typed = Interface.TypeIn.Text;
            var value = typed.Length > 0 ? typed + caret + "°" : "<color=#8C96A3>" + Number(lastAngle) + "°</color>" + caret;
            var hint = typed.Length > 0 ? "Enter: keep it · Esc: clear"
                : held ? "Type an angle, or let go"
                : "Type an angle · Enter or click away: done · Esc: put it back";
            return "<color=#8C96A3>Angle</color>  " + value + "\n<size=72%><color=#8C96A3>" + hint + "</color></size>";
        }

        // V2: the dial (one tick per snap step, the turn so far from the start) and the angle box, while the box is open.
        private void Update() {
            if (!editing) return;
            if (refObj == null) { Commit(); return; }
            if (held && !MouseInput.LeftButton.isPressed) held = false;   // let go off the ring (no pointer-up)
            if (held) boxMouse = MouseInput.Position;
            Typing();
            if (!editing) return;
            box = Interface.RingDial.Draw(initCenter, dialAxis, initMouseScreen, held ? MouseInput.Position : boxMouse, lastAngle,
                snapping || lastStep > Increment ? lastStep : 5f, BoxLabel(), true);
        }

        private void LateUpdate() {
            if (!editing) return;
            // a click anywhere else (not on this ring or its box) keeps the turn; another handle closes it itself
            if (!held && MouseInput.LeftButton.wasPressedThisFrame && pressFrame != Time.frameCount
                && !Interface.RingDial.IsOn(box, MouseInput.Position)) {
                Commit();
                return;
            }
            if (Mathf.Abs(lastAngle) > 0.05f) Interface.Ghost.Draw(ghost);
        }

        private void OnDisable() {
            if (editing) Commit();   // deselected, another tool, the gizmo hidden
        }
    }
}