using System.Collections.Generic;
using Protobot.Interface;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Tools {
    // V2 (build 163, a player: "is there any way to change the length of a C-channel after you placed it?"): a placed
    // C-channel, angle, U-channel or rail (the original's generated metal, "TYPE-size-holes") can be made longer or
    // shorter by hole count (1 to 35, VEX's full stick) by dragging the arrow on either end (`LengthHandles`). The part
    // is swapped for one of the new length with the other end kept where it is, its color kept. One undo step. Cut, bent or drilled parts keep their own shape: the saw and drill change those.
    public static class PartLength {
        public const int MaxHoles = 35;
        private const float HoleSpacing = 0.5f;

        /// <summary>Whether a part's length can be changed here (and its id's pieces).</summary>
        public static bool CanChange(GameObject part, out string typeId, out string size, out int holes) {
            typeId = size = null;
            holes = 0;
            if (part == null || !part.TryGetComponent(out SavedObject saved) || string.IsNullOrEmpty(saved.id)) return false;
            if (!string.IsNullOrEmpty(saved.state)) return false;
            var type = PartsManager.GetPartType(saved.id);
            if (type == null || !(type.GetComponent<PartGenerator>() is AluminumPartGenerator)) return false;
            var idParts = saved.id.Split('-');
            if (idParts.Length < 3 || !int.TryParse(idParts[2], out holes)) return false;
            typeId = idParts[0];
            size = idParts[1];
            return true;
        }

        private static float FirstHole(int count) => HoleSpacing * (-count + 1) / 2f;

        /// <summary>Swaps the part for one <paramref name="holes"/> long, the low end (local -x, first hole) kept when
        /// <paramref name="keepLow"/>, else the high end. Returns the new part (null if nothing changed).</summary>
        public static GameObject Change(GameObject part, int holes, bool keepLow) {
            if (!CanChange(part, out var typeId, out var size, out var count)) return null;
            holes = Mathf.Clamp(holes, 1, MaxHoles);
            if (holes == count) return null;
            // middle of the new part, in the old part's frame (hole centres along x, 1/2" apart, centred on the origin)
            var center = keepLow ? FirstHole(count) + HoleSpacing * (holes - 1) / 2f : -FirstHole(count) - HoleSpacing * (holes - 1) / 2f;
            var t = part.transform;
            var made = PartsManager.GeneratePart(typeId + "-" + size + "-" + holes, t.TransformPoint(new Vector3(center, 0f, 0f)), t.rotation);
            if (made == null) return null;
            made.transform.SetParent(t.parent, true);
            if (part.TryGetComponent(out Renderer was) && made.TryGetComponent(out Renderer now)) now.material.color = was.material.color;
            var before = new List<IElement> { Element(part, true), Element(made, false) };
            new ObjectElement(part).ApplyExistence(false);
            var after = new List<IElement> { Element(part, false), Element(made, true) };
            StateSystem.AddElements(before);
            StateSystem.AddState(new State(after));
            return made;
        }

        private static ObjectElement Element(GameObject obj, bool exists) => new(obj) { existing = exists };

        /// <summary>Right-click > Change length: selects the part in the Transform tool so its end arrows show.</summary>
        public static void Edit(GameObject part, Vector3 clicked) {
            if (!CanChange(part, out _, out _, out _)) {
                Interface.Interface.Say("Only an uncut C-channel, angle or rail can change length here (the saw shortens the rest)", false);
                return;
            }
            Select(part);
        }

        public static void Select(GameObject part) {
            if (ToolRail.Current != "Transform") ToolRail.Select("Transform");
            var manager = GameObject.Find("Primary Selection Manager");
            if (manager != null && manager.TryGetComponent(out SelectionSystem.SelectionManager selection))
                selection.SetCurrent(new SelectionSystem.ObjectSelection { gameObject = part });
        }

        /// <summary>The part's box in its own frame (holes along x).</summary>
        public static Bounds LocalBox(GameObject part) {
            var t = part.transform;
            var box = new Bounds();
            var first = true;
            foreach (var filter in part.GetComponentsInChildren<MeshFilter>()) {
                if (filter.sharedMesh == null || filter.gameObject.layer == 11) continue;
                var b = filter.sharedMesh.bounds;
                for (var i = 0; i < 8; i++) {
                    var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var local = t.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (first) box = new Bounds(local, Vector3.zero);
                    else box.Encapsulate(local);
                    first = false;
                }
            }
            return box;
        }
    }

    // V2 (build 163): a selected uncut C-channel, angle, U-channel or rail (Transform tool) shows an arrow out of each
    // end, like the saw's. Drag one along the part: it snaps a hole (1/2") at a time, a ghost outline shows the new
    // length (the cut-off part red when shortening) with the hole count by the mouse; letting go swaps the part for
    // that length, the other end staying where it is (one undo step). Esc or a right-click while dragging cancels.
    public class LengthHandles : MonoBehaviour {
        private static LengthHandles instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (instance != null) return;
            instance = new GameObject("Length Handles").AddComponent<LengthHandles>();
        }

        /// <summary>The mouse is on an end arrow, or one is being dragged.</summary>
        public static bool Busy => instance != null && (instance.dragging != null || instance.hovered);

        private GameObject dragging;
        private int dragSide;   // +1 the high (+x) end moves, -1 the low end
        private int count, holes;
        private Vector3 lineStart, lineDirection;
        private bool hovered;

        private void Update() {
            hovered = false;
            var part = dragging;
            if (part == null && ToolRail.Current == "Transform" && !Placement.IsPlacing && !Motion.Sandbox.Running && !Game.SkillsGame.Active)
                part = SelectTool.SelectedPart;
            if (part == null || part.IsDeleted() || Motion.Sandbox.Running || !PartLength.CanChange(part, out _, out _, out var have)) {
                dragging = null;
                return;
            }
            var camera = Overlay.ViewCamera;
            if (camera == null) return;
            var t = part.transform;
            var box = PartLength.LocalBox(part);
            var axis = t.right;
            Overlay.Begin();
            var mouse = Overlay.Mouse;

            if (dragging != null) {
                var keyboard = UnityEngine.InputSystem.Keyboard.current;
                if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || MouseInput.RightButton.wasPressedThisFrame) {
                    dragging = null;
                    return;
                }
                var along = MirrorTool.AlongLine(camera, lineStart, lineDirection);
                holes = Mathf.Clamp(count + Mathf.RoundToInt(along / 0.5f), 1, PartLength.MaxHoles);
                DrawGhost(t, box, holes - count, dragSide, camera);
                var end = t.TransformPoint(new Vector3(dragSide > 0 ? box.max.x : box.min.x, box.center.y, box.center.z)) + lineDirection * ((holes - count) * 0.5f);
                Arrow(end, lineDirection, camera, true, mouse);
                var change = holes - count;
                Overlay.MouseText(holes + " holes (" + Inch.Format(holes * 0.5f) + ")" + (change == 0 ? "" : change > 0 ? "  +" + change : "  " + change)
                                  + (holes == PartLength.MaxHoles ? "  full length" : ""), Theme.Accent, null, true);
                if (!MouseInput.LeftButton.isPressed) {
                    var keep = dragSide > 0;   // dragging the high end keeps the low one
                    var was = dragging;
                    dragging = null;
                    if (holes != count) {
                        var made = PartLength.Change(was, holes, keep);
                        if (made != null) PartLength.Select(made);
                    }
                }
                return;
            }

            foreach (var side in new[] { 1, -1 }) {
                var direction = axis * side;
                // An arrow pointing straight at the viewer can't be dragged.
                if (Mathf.Abs(Vector3.Dot(direction, camera.transform.forward)) > 0.97f) continue;
                var end = t.TransformPoint(new Vector3(side > 0 ? box.max.x : box.min.x, box.center.y, box.center.z));
                var over = Arrow(end, direction, camera, false, mouse);
                if (!over || hovered) continue;
                hovered = true;
                Arrow(end, direction, camera, true, mouse);
                Overlay.MouseText("Drag to make it longer or shorter (a hole at a time)", Color.white);
                if (MouseInput.LeftButton.wasPressedThisFrame) {
                    dragging = part;
                    dragSide = side;
                    count = holes = have;
                    lineStart = end;
                    lineDirection = direction;
                }
            }
        }

        // A gizmo-style arrow out of an end; returns whether the mouse is on it.
        private static bool Arrow(Vector3 end, Vector3 direction, Camera camera, bool lit, Vector2 mouse) {
            var perPixel = MirrorTool.PerPixel(camera, end);
            var handle = end + direction * (40f * perPixel);
            if (!Overlay.ToScreen(end, out var endAt) || !Overlay.ToScreen(handle, out var at)) return false;
            var screenDir = (at - endAt).sqrMagnitude > 1f ? (at - endAt).normalized : Vector2.right;
            var color = lit ? Theme.AccentHover : Theme.Accent;
            Overlay.Line(endAt + screenDir * 6f, at, color, lit ? 3.5f : 3f, true, 9f);
            Overlay.Arrowhead(at + screenDir * 14f, at, color, 14f, 12f);
            Overlay.Disc(endAt, lit ? 5.5f : 4.5f, color, true);
            return Overlay.DistanceToSegment(mouse, endAt, at + screenDir * 14f) < 9f;
        }

        // The new length as an outline: the part's box moved out (or in) at the dragged end, a tick per hole on the face
        // toward the camera; when shortening, the piece that goes is outlined red.
        private static void DrawGhost(Transform t, Bounds box, int change, int side, Camera camera) {
            var min = box.min;
            var max = box.max;
            var moved = change * 0.5f;
            if (side > 0) max.x += moved;
            else min.x -= moved;
            if (max.x <= min.x) return;
            var accent = Theme.Accent;
            Box(t, min, max, accent, 2f);
            if (change < 0) {
                var goneMin = box.min;
                var goneMax = box.max;
                if (side > 0) goneMin.x = max.x;
                else goneMax.x = min.x;
                Box(t, goneMin, goneMax, new Color(1f, 0.35f, 0.3f, 0.9f), 1.5f);
            }
            // ticks across the face that looks most at the camera
            var view = t.InverseTransformDirection(-camera.transform.forward);
            var onY = Mathf.Abs(view.y) >= Mathf.Abs(view.z);
            var face = onY ? (view.y > 0 ? max.y : min.y) : (view.z > 0 ? max.z : min.z);
            var holeCount = Mathf.RoundToInt((max.x - min.x) / 0.5f);
            var tick = new Color(1f, 1f, 1f, 0.6f);
            for (var i = 0; i < holeCount && holeCount <= 70; i++) {
                var x = min.x + 0.25f + i * 0.5f;
                var a = onY ? new Vector3(x, face, Mathf.Lerp(min.z, max.z, 0.3f)) : new Vector3(x, Mathf.Lerp(min.y, max.y, 0.3f), face);
                var b = onY ? new Vector3(x, face, Mathf.Lerp(min.z, max.z, 0.7f)) : new Vector3(x, Mathf.Lerp(min.y, max.y, 0.7f), face);
                Overlay.Line(t.TransformPoint(a), t.TransformPoint(b), tick, 1.5f);
            }
        }

        private static void Box(Transform t, Vector3 min, Vector3 max, Color color, float width) {
            Vector3 P(int i) => t.TransformPoint(new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z));
            foreach (var (a, b) in new[] { (0, 1), (2, 3), (4, 5), (6, 7), (0, 2), (1, 3), (4, 6), (5, 7), (0, 4), (1, 5), (2, 6), (3, 7) })
                Overlay.Line(P(a), P(b), color, width);
        }
    }
}
