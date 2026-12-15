using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Tools {
    /// <summary>
    /// V2 (build 184, a player's ask: "a floor", "two parts touching tangentially"): puts a face of one part flat against a
    /// face of another part, or on the floor, like SolidWorks' coincident face mate. Build 186 (the user: like SolidWorks,
    /// in the Move tool): in the Move tool the flat face under the mouse is highlighted (FacePatch); clicking it starts
    /// this with that face, then the face (of another part, or the floor) it should lie on is clicked. The part (with what it's fastened
    /// to, or the parts picked with Shift+click) turns the least it can so the faces meet face to face, then slides square to
    /// them until they touch; it keeps its place along the face. Shift on the second click also puts the first point on the
    /// second. One undo step.
    /// Build 187 (the user: no extra lines, like SolidWorks' mate): only the faces are highlighted (the picked one in
    /// blue, the one under the mouse in green) and a faint contour shows where the part would go; the second click
    /// mates it there at once and a small bar by the mouse offers Keep (✓, Enter, or a click anywhere else), Flip (the
    /// faces aligned instead of facing each other) and Cancel (✗, Esc). Onto a part the spot clicked on the first face
    /// lands on the spot clicked on the second (Shift: only square to it, keeping its place); onto the floor the other way.
    /// </summary>
    public class FlushTool : MonoBehaviour {
        public static FlushTool Instance { get; private set; }

        private GameObject part;
        private List<GameObject> moving;
        private bool blocked;
        private bool hasFirst;
        private Vector3 firstLocal, firstNormalLocal;   // in the part's space (it doesn't move until the end)
        private FacePatch firstPatch;

        /// <summary>V2 (build 186): starts with the part's face already picked (the Move tool's click on it).</summary>
        public static void Begin(GameObject part, Vector3 point, Vector3 normal, FacePatch patch) {
            Begin(part);
            if (Instance == null) return;
            Instance.hasFirst = true;
            Instance.firstLocal = part.transform.InverseTransformPoint(point);
            Instance.firstNormalLocal = part.transform.InverseTransformDirection(normal);
            Instance.firstPatch = patch;
        }

        public static void Begin(GameObject part) {
            if (part == null) return;
            if (Instance != null) Instance.End();
            Instance = new GameObject("Flush Tool").AddComponent<FlushTool>();
            Instance.part = part;
            // the Shift+click picks when this part is one of them (Picked is null otherwise), else what it's fastened to
            Instance.moving = MultiSelect.Picked(part)
                ?? part.GetMovingGroup(true, true).Where(o => o != null && o.GetComponent<SavedObject>() != null).Distinct().ToList();   // V2 (build 189): with shafts
            if (!Instance.moving.Contains(part)) Instance.moving.Add(part);
            Motion.ToolBlock.Push();
            Instance.blocked = true;
        }

        public void End() {
            if (bar != null) Destroy(bar.gameObject);
            if (blocked) Motion.ToolBlock.Pop();
            blocked = false;
            if (Instance == this) Instance = null;
            Destroy(gameObject);
        }

        private void OnDestroy() {
            if (mated) Restore();   // closed mid-mate (a build opened, Play stopped): nothing changes
            if (bar != null) Destroy(bar.gameObject);
            if (blocked) Motion.ToolBlock.Pop();
            if (Instance == this) Instance = null;
        }

        private struct Face {
            public bool ok;
            public bool floor;
            public GameObject part;
            public Vector3 point, normal;
            public FacePatch patch;   // the flat face it's on (null: a hole's face, the floor, a curved face)
        }

        /// <summary>The face under the mouse: a part's (its triangle, or a hole's face), else the floor (the grid's plane).</summary>
        private static Face Under(bool allowFloor) {
            var camera = Overlay.ViewCamera;
            if (camera == null || !MouseInput.withinScreen || MouseInput.overUI) return default;
            var ray = camera.ScreenPointToRay(MouseInput.Position);
            var hitPart = FeaturePicker.PartUnderMouse(out var hit);
            if (hitPart != null) {
                var normal = hit.normal;
                if (hit.collider.TryGetComponent(out HoleCollider hole)) {
                    normal = hole.transform.forward;
                    if (Vector3.Dot(normal, ray.direction) > 0f) normal = -normal;   // the side facing the camera
                }
                var patch = hole == null ? FacePatch.At(hit) : null;
                return new Face { ok = true, part = hitPart, point = hit.point, normal = normal.normalized, patch = patch };
            }
            if (allowFloor && new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var along) && along > 0f)
                return new Face { ok = true, floor = true, point = ray.GetPoint(along), normal = Vector3.up };
            return default;
        }

        /// <summary>The turn and move putting a face (point a, outward normal na) flush on face (b, nb): the faces end up
        /// touching, facing each other. With exact, point a also lands on point b.</summary>
        public static (Quaternion turn, Vector3 pivot, Vector3 move) Plan(Vector3 a, Vector3 na, Vector3 b, Vector3 nb, bool exact, bool aligned = false) {
            var turn = Quaternion.FromToRotation(na, aligned ? nb : -nb);   // V2 (build 187): aligned = facing the same way
            var turnedA = a;   // turned about a itself
            var move = exact ? b - turnedA : nb * Vector3.Dot(b - turnedA, nb);
            return (turn, a, move);
        }

        // V2 (build 187): the mate, once the second face is clicked: the parts are there already (not yet an undo step).
        private bool mated, aligned;
        private Face target;
        private Vector3 mateA, mateNa;
        private bool mateExact;
        private List<IElement> before;
        private List<(Transform t, Vector3 position, Quaternion rotation)> poses;
        private RectTransform bar;
        private List<Ghost.Piece> ghost;
        private int matedFrame;

        private void Update() {
            if (part == null || part.IsDeleted()) { Cancel(); return; }
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            Overlay.Begin();
            if (mated) { Mated(keyboard); return; }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame || MouseInput.RightButton.wasPressedThisFrame) {
                End();
                return;
            }
            var exact = keyboard != null && keyboard.shiftKey.isPressed;
            if (!hasFirst) {
                var face = Under(false);
                var onPart = face.ok && face.part != null && moving.Contains(face.part);
                if (onPart) DrawFace(face, Theme.Accent);
                if (MouseInput.LeftButton.wasPressedThisFrame && !MouseInput.overUI) {
                    if (!onPart) {
                        Interface.Interface.Say("Click a face of the " + PartLabels.Short(part), false);
                        return;
                    }
                    hasFirst = true;
                    firstLocal = part.transform.InverseTransformPoint(face.point);
                    firstNormalLocal = part.transform.InverseTransformDirection(face.normal);
                    firstPatch = face.patch;
                }
                return;
            }

            ghost ??= Ghost.Capture(moving);
            var a = part.transform.TransformPoint(firstLocal);
            var na = part.transform.TransformDirection(firstNormalLocal).normalized;
            DrawFace(new Face { point = a, normal = na, patch = firstPatch }, Theme.Accent);
            var over = Under(true);
            if (!over.ok || over.part != null && moving.Contains(over.part)) return;
            DrawFace(over, Theme.Success);
            // V2 (build 187): onto another part the clicked spot lands on the spot clicked there (kept along the face, it
            // could end up beside the part, in its plane); onto the floor it only drops. Shift does the other.
            exact = over.floor ? exact : !exact;
            var plan = Plan(a, na, over.point, over.normal, exact, false);
            Ghost.Draw(ghost, Matrix(plan));
            if (MouseInput.LeftButton.wasPressedThisFrame && !MouseInput.overUI) {
                target = over;
                mateA = a;
                mateNa = na;
                mateExact = exact;
                Mate();
            }
        }

        private static Matrix4x4 Matrix((Quaternion turn, Vector3 pivot, Vector3 move) plan) =>
            Matrix4x4.Translate(plan.pivot + plan.move) * Matrix4x4.Rotate(plan.turn) * Matrix4x4.Translate(-plan.pivot);

        private void Mate() {
            var parts = moving.Where(o => o != null && !o.IsDeleted()).ToList();
            if (parts.Any(Motion.Linkage.IsGrounded)) {
                Interface.Interface.Say("Part of it is grounded (fixed in place): unground it to move it", false);
                End();
                return;
            }
            before = parts.Select(o => (IElement)new ObjectElement(o)).ToList();
            poses = parts.Select(o => (o.transform, o.transform.position, o.transform.rotation)).ToList();
            mated = true;
            aligned = false;
            matedFrame = Time.frameCount;
            Move(Plan(mateA, mateNa, target.point, target.normal, mateExact, aligned));
            MakeBar();
        }

        private void Restore() {
            if (poses == null) return;
            foreach (var (t, position, rotation) in poses)
                if (t != null) t.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();
        }

        private void Move((Quaternion turn, Vector3 pivot, Vector3 move) plan) {
            Restore();
            foreach (var (t, _, _) in poses) {
                if (t == null) continue;
                t.SetPositionAndRotation(plan.pivot + plan.turn * (t.position - plan.pivot) + plan.move, plan.turn * t.rotation);
            }
            Physics.SyncTransforms();
            TransformGizmo.MarkDirty();
        }

        private void Flip() {
            if (!mated) return;
            aligned = !aligned;
            Move(Plan(mateA, mateNa, target.point, target.normal, mateExact, aligned));
        }

        private void Keep() {
            if (!mated) return;
            mated = false;
            StateSystem.AddElements(before);
            StateSystem.AddState(new State(poses.Where(p => p.t != null).Select(p => (IElement)new ObjectElement(p.t.gameObject)).ToList()));
            TransformGizmo.MarkDirty();
            End();
        }

        private void Cancel() {
            if (mated) {
                mated = false;
                Restore();
                TransformGizmo.MarkDirty();
            }
            End();
        }

        private void Mated(UnityEngine.InputSystem.Keyboard keyboard) {
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { Cancel(); return; }
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) { Keep(); return; }
            // a click anywhere else in the view keeps it (the bar's own buttons are interface)
            if (Time.frameCount != matedFrame && MouseInput.LeftButton.wasPressedThisFrame && !MouseInput.overUI) { Keep(); return; }
            var a = part.transform.TransformPoint(firstLocal);
            var na = part.transform.TransformDirection(firstNormalLocal).normalized;
            DrawFace(new Face { point = a, normal = na, patch = firstPatch }, Theme.Accent);
            if (!target.floor) DrawFace(target, Theme.Success);
        }

        /// <summary>The bar by the mouse: Keep, Flip, Cancel.</summary>
        private void MakeBar() {
            if (Interface.Interface.Root == null) return;
            var panel = Ui.Panel(Interface.Interface.Root, "Mate Bar", Theme.Panel, 10f);
            bar = panel.rectTransform;
            bar.SetAsLastSibling();
            var at = Layout.FromScreen(MouseInput.Position) + new Vector2(18f, -18f);
            var size = new Vector2(3 * 32f + 2 * 4f + 10f, 42f);
            var screen = Interface.Interface.Root.rect.size;
            at.x = Mathf.Min(at.x, screen.x - size.x - 4f);
            at.y = Mathf.Max(at.y, size.y + 4f);
            bar.Place(Vector2.zero, new Vector2(0f, 1f), at, size);
            var row = Ui.Rect("Row", bar).Fill(5, 5, 5, 5);
            Ui.Row(row, 4f, null, TextAnchor.MiddleCenter);
            var keep = Ui.IconButton(row, "Keep", Theme.Icon("check"), Keep, 32f, 18f, Theme.Accent);
            keep.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>().color = Theme.OnAccent;
            Ui.Tip(keep, "Keep it", "Enter");
            Ui.Tip(Ui.IconButton(row, "Flip", Theme.Icon("flip-horizontal-2"), Flip, 32f, 18f), "Flip: faces facing each other / the same way");
            Ui.Tip(Ui.IconButton(row, "Cancel", Theme.Icon("x"), Cancel, 32f, 18f), "Cancel", "Esc");
            foreach (Transform child in row)
                child.gameObject.GetOrAdd<UnityEngine.UI.LayoutElement>().preferredWidth = 32f;
        }

        private static void DrawFace(Face face, Color color) {
            if (face.patch != null) { face.patch.Draw(color); return; }
            if (face.floor) return;
            if (Overlay.ToScreen(face.point, out var at)) Overlay.Ring(at, 7f, color, 2f);   // a hole's face, a curved face
        }

        /// <summary>Moves the parts as planned, as one undo step.</summary>
        public void Apply((Quaternion turn, Vector3 pivot, Vector3 move) plan) {
            var parts = moving.Where(o => o != null && !o.IsDeleted()).ToList();
            if (parts.Any(Motion.Linkage.IsGrounded)) {
                Interface.Interface.Say("Part of it is grounded (fixed in place): unground it to move it", false);
                return;
            }
            var before = parts.Select(o => (IElement)new ObjectElement(o)).ToList();
            foreach (var o in parts) {
                var t = o.transform;
                t.SetPositionAndRotation(plan.pivot + plan.turn * (t.position - plan.pivot) + plan.move, plan.turn * t.rotation);
            }
            Physics.SyncTransforms();
            StateSystem.AddElements(before);
            StateSystem.AddState(new State(parts.Select(o => (IElement)new ObjectElement(o)).ToList()));
            TransformGizmo.MarkDirty();
        }
    }
}
