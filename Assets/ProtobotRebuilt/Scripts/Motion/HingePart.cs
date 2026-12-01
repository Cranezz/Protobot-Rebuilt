using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Interface;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Motion {
    // V2: a VEX hinge as one part (2 to 5 holes). The part is VEX's bottom leaf; the top leaf and the pin come from
    // VEX's own models (they're modelled apart, not assembled): the pin on the knuckles' line, the top leaf on the
    // same stretch of it, turned about the pin. Its angle between the leaves (0° folded shut, 180° open flat, up to
    // 270°) is set from its right-click menu, and whatever is screwed to the top leaf turns with it (one undo step).
    // Saved as "hinge:<degrees>". In the simulation the leaves turn freely about the pin within those limits.
    public class HingePart : MonoBehaviour {
        public const float MinAngle = 0f, MaxAngle = 270f, Flat = 180f;

        private Transform pivot, leaf;
        private float angle = Flat;
        private Vector3 pinPoint;   // part space, on the knuckles' line
        private float fold = 1f;     // V2 (polish): the way the angle turns the leaf (closing toward the plates' flat faces)
        private Coroutine easing;

        public static bool IsHinge(string id) => id != null && id.StartsWith("VXHINGES-") && id.EndsWith("(bottom)");

        public Transform Leaf => leaf;
        public float Angle => angle;
        public Vector3 PinPoint => transform.TransformPoint(pinPoint);
        public Vector3 PinAxis => transform.TransformDirection(Vector3.up).normalized;

        // V2 (polish): where the pin and the top leaf go (part space). VEX models both leaves in the same place with
        // their plates on the same side of the knuckle, so turning the top one 180° about the pin left it a step below
        // the bottom one ("built backwards"). A real hinge's top leaf is turned over: here it's flipped end over end
        // about the pin's middle (the leaf is symmetric, so its knuckles still fall between the bottom's), which lays it
        // flat beside the bottom leaf in the same plane; the angle then swings it about the pin, closing toward the
        // plates' flat faces.
        private struct Geometry {
            public Vector3 pinPoint, leafOffset, pinOffset;
            public float fold;
        }

        private static readonly Quaternion Flip = Quaternion.AngleAxis(180f, Vector3.forward);

        // A leaf's knuckle line (x, z): its hole along y (the pin's); null if it has none.
        private static Vector2? KnuckleOf(Transform leafRoot) {
            var hole = leafRoot.GetComponentsInChildren<HoleCollider>(true)
                .Where(h => h.GetComponentsInParent<Transform>(true).All(t => t.name != "Hinge Pivot"))
                .FirstOrDefault(h => Mathf.Abs(leafRoot.InverseTransformDirection(h.transform.forward).normalized.y) > 0.9f);
            if (hole == null) return null;
            var local = leafRoot.InverseTransformPoint(hole.transform.position);
            return new Vector2(local.x, local.z);
        }

        // The plate's depth (z) where its face holes are (they go through it along z).
        private static float? PlateOf(Transform leafRoot) {
            var holes = leafRoot.GetComponentsInChildren<HoleCollider>(true)
                .Where(h => h.GetComponentsInParent<Transform>(true).All(t => t.name != "Hinge Pivot"))
                .Where(h => Mathf.Abs(leafRoot.InverseTransformDirection(h.transform.forward).normalized.z) > 0.9f).ToList();
            return holes.Count == 0 ? null : holes.Average(h => leafRoot.InverseTransformPoint(h.transform.position).z);
        }

        private static Geometry Measure(Transform bottomRoot, Mesh bottomMesh, Transform topRoot, Mesh topMesh, Mesh pinMesh) {
            var k = KnuckleOf(bottomRoot) ?? KnuckleOf(topRoot) ?? new Vector2(bottomMesh.bounds.min.x + 0.125f, bottomMesh.bounds.center.z);
            var g = new Geometry { pinPoint = new Vector3(k.x, bottomMesh.bounds.center.y, k.y) };
            // The top leaf where it's modelled (on the bottom one), relative to the pivot; the pivot then flips it.
            g.leafOffset = new Vector3(0f, bottomMesh.bounds.center.y - topMesh.bounds.center.y, 0f) - g.pinPoint;
            g.pinOffset = new Vector3(g.pinPoint.x - pinMesh.bounds.center.x, bottomMesh.bounds.center.y - pinMesh.bounds.center.y, g.pinPoint.z - pinMesh.bounds.center.z);
            // Which way the angle turns it: closed, the top leaf lies under the bottom one on the knuckle's side (the
            // plates sit on the other side of the pin); swinging toward that side it never passes through the bottom leaf.
            var plate = PlateOf(bottomRoot) ?? PlateOf(topRoot) ?? bottomMesh.bounds.center.z;
            var side = Mathf.Sign(plate - k.y);
            if (side == 0f) side = 1f;
            var away = Mathf.Sign(bottomMesh.bounds.center.x - k.x);   // the bottom leaf runs this way (x) from the pin
            // Flat, the top leaf runs the other way (-away); Ry(t) takes (-away, 0, 0) to (-away cos t, 0, away sin t).
            // At 90° between the leaves t = fold * -90: its z is -away * fold, wanted on the knuckle's side (-side).
            g.fold = away * side >= 0f ? 1f : -1f;
            return g;
        }

        // The family's three models for a hinge part id (bottom leaf, top leaf, pin).
        private static (PartData bottom, PartData top, PartData pin) Templates(string id) {
            if (!IsHinge(id)) return default;
            var name = id.Substring("VXHINGES-".Length);
            var size = name.Substring(0, name.IndexOf(' '));
            var type = PartsManager.GetPartType("VXHINGES");
            if (type == null) return default;
            var templates = type.GetComponentsInChildren<PartData>(true);
            return (templates.FirstOrDefault(p => p.gameObject.name == name),
                    templates.FirstOrDefault(p => p.gameObject.name == size + " Hole Hinge (top)"),
                    templates.FirstOrDefault(p => p.gameObject.name == size + " Hole Hinge Pin"));
        }

        /// <summary>V2 (polish): the whole hinge (both leaves and the pin, laid flat) as plain meshes on `layer`, for its
        /// picture in the parts list (the bottom leaf alone didn't look like a hinge). Null if it isn't one.</summary>
        public static GameObject Model(string id, int layer) {
            var (bottom, top, pin) = Templates(id);
            if (bottom == null || top == null || pin == null) return null;
            var bottomMesh = bottom.GetComponent<MeshFilter>().sharedMesh;
            var topMesh = top.GetComponent<MeshFilter>().sharedMesh;
            var pinMesh = pin.GetComponent<MeshFilter>().sharedMesh;
            var g = Measure(bottom.transform, bottomMesh, top.transform, topMesh, pinMesh);
            GameObject Piece(string name, Transform parent, Mesh mesh, Material[] materials, Vector3 position) {
                var go = new GameObject(name) { layer = layer };
                go.transform.SetParent(parent, false);
                go.transform.localPosition = position;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = materials;
                return go;
            }
            var root = new GameObject("Hinge Picture") { layer = layer };
            root.transform.position = new Vector3(0f, -6000f, 0f);
            Piece("Bottom", root.transform, bottomMesh, bottom.GetComponent<MeshRenderer>().sharedMaterials, Vector3.zero);
            var turn = new GameObject("Pivot") { layer = layer }.transform;
            turn.SetParent(root.transform, false);
            turn.localPosition = g.pinPoint;
            turn.localRotation = Flip;
            Piece("Top", turn, topMesh, top.GetComponent<MeshRenderer>().sharedMaterials, g.leafOffset);
            Piece("Pin", root.transform, pinMesh, pin.GetComponent<MeshRenderer>().sharedMaterials, g.pinOffset);
            return root;
        }

        private void Awake() {
            if (!TryGetComponent(out SavedObject saved) || !IsHinge(saved.id)) { enabled = false; return; }
            var (_, top, pin) = Templates(saved.id);
            if (top == null || pin == null) { enabled = false; return; }
            var bottomMesh = GetComponent<MeshFilter>().sharedMesh;
            var g = Measure(transform, bottomMesh, top.transform, top.GetComponent<MeshFilter>().sharedMesh, pin.GetComponent<MeshFilter>().sharedMesh);
            pinPoint = g.pinPoint;
            fold = g.fold;

            // A copy (duplicate) already has its leaf.
            pivot = transform.Find("Hinge Pivot");
            if (pivot == null) {
                pivot = new GameObject("Hinge Pivot") { layer = gameObject.layer }.transform;
                pivot.SetParent(transform, false);
                pivot.localPosition = pinPoint;
                var leafObject = Instantiate(top.gameObject, pivot);
                leafObject.name = "Hinge Leaf";
                foreach (var c in leafObject.GetComponents<Component>())
                    if (c is SavedObject || c is PartData || c is Parts_List.PartName) DestroyImmediate(c);
                leafObject.transform.localPosition = g.leafOffset;
                leafObject.AddComponent<SelectAs>().target = gameObject;
                foreach (var hole in leafObject.GetComponentsInChildren<HoleCollider>(true)) hole.Refresh();
                var pinObject = new GameObject("Hinge Pin") { layer = gameObject.layer };
                pinObject.transform.SetParent(transform, false);
                pinObject.transform.localPosition = g.pinOffset;
                pinObject.AddComponent<MeshFilter>().sharedMesh = pin.GetComponent<MeshFilter>().sharedMesh;
                pinObject.AddComponent<MeshRenderer>().sharedMaterials = pin.GetComponent<MeshRenderer>().sharedMaterials;
                pinObject.AddComponent<SelectAs>().target = gameObject;
            }
            leaf = pivot.Find("Hinge Leaf");
            SetInstant(Flat);
        }

        private void Start() {
            var token = Dynamics.Token(gameObject, "hinge");
            if (token != null && float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var a)) SetInstant(a);
        }

        private void SetInstant(float degrees) {
            angle = Mathf.Clamp(degrees, MinAngle, MaxAngle);
            if (pivot != null) pivot.localRotation = Quaternion.AngleAxis(fold * (angle - Flat), Vector3.up) * Flip;
            Dynamics.SetToken(gameObject, "hinge", Mathf.Abs(angle - Flat) < 0.01f ? null : angle.ToString("0.##", CultureInfo.InvariantCulture));
        }

        // ------------------------------------------------------------------ turning it by hand

        /// <summary>What's fastened to the top leaf (through its holes), not reaching the bottom leaf.</summary>
        public List<GameObject> Riders(out bool frame) {
            frame = false;
            if (leaf == null) return new List<GameObject>();
            var found = Dynamics.Fastened(new[] { leaf.gameObject }, new[] { gameObject }, null, out frame);
            found.Remove(leaf.gameObject);
            return found.Where(o => o != null && o.GetComponent<SavedObject>() != null && !o.transform.IsChildOf(transform)).ToList();
        }

        private List<GameObject> manualRiders;
        private List<IElement> manualBefore;
        private float manualStart;

        public bool BeginManual() {
            var riders = Riders(out var frame);
            if (frame) {
                Interface.Interface.Say("Can't turn the hinge: what's on its top leaf is also fastened to what its bottom leaf is on", false);
                Audio.Sounds.Play(Audio.Sounds.Error);
                return false;
            }
            manualRiders = riders;
            manualBefore = riders.Select(r => (IElement)new ObjectElement(r)).ToList();
            manualBefore.Add(new HingeElement(this, angle));
            manualStart = angle;
            return true;
        }

        public void ManualTo(float degrees) {
            if (manualRiders == null) return;
            var to = Mathf.Clamp(degrees, MinAngle, MaxAngle);
            var turn = Quaternion.AngleAxis(fold * (to - angle), PinAxis);
            var point = PinPoint;
            foreach (var rider in manualRiders)
                if (rider != null) rider.transform.SetPositionAndRotation(point + turn * (rider.transform.position - point), turn * rider.transform.rotation);
            SetInstant(to);
        }

        public void EndManual() {
            if (manualRiders == null) return;
            if (Mathf.Abs(angle - manualStart) > 0.01f) {
                StateSystem.AddElements(manualBefore);
                var after = manualRiders.Select(r => (IElement)new ObjectElement(r)).ToList();
                after.Add(new HingeElement(this, angle));
                StateSystem.AddState(new State(after));
            }
            manualRiders = null;
        }

        private class HingeElement : IElement {
            private readonly HingePart hinge;
            private readonly float angle;
            public HingeElement(HingePart hinge, float angle) { this.hinge = hinge; this.angle = angle; }
            public void Load() { if (hinge != null) hinge.SetInstant(angle); }
        }

        // ------------------------------------------------------------------ the window (right-click > Hinge angle…)

        public static void Edit(HingePart hinge) {
            if (hinge == null || !hinge.BeginManual()) return;
            var dialog = Dialog.Open("Hinge angle", new Vector2(460f, 200f));
            Ui.Column(dialog.Body, 8f);   // V2: the body lays its rows out (they overlapped)
            Dialog.Heading(dialog.Body, "Between the leaves (0° shut, 180° flat, 270° most)");
            MotionUi.Slider(dialog.Body, hinge.angle / MaxAngle, 0f, 5f / MaxAngle, f => (f * MaxAngle).ToString("0", CultureInfo.InvariantCulture) + "°", f => hinge.ManualTo(f * MaxAngle));
            dialog.OnClose += () => {
                hinge.EndManual();
                Interface.Interface.Say("Hinge at " + hinge.angle.ToString("0", CultureInfo.InvariantCulture) + "°");
            };
            var done = Ui.Button(dialog.Footer, "Done", "Done", dialog.Close, true, 6f);
            done.Size(110f, 34f);
        }
    }
}
