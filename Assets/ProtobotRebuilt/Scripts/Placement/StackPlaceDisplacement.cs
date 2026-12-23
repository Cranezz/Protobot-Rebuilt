using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Protobot.Transformations;
using UnityEngine;

namespace Protobot {
    // V2 (build 112): Override pins and cups stack while they're placed (teams asked: "while placing the pins and cups
    // they snap together how they would perfectly sit, so you can quickly place and stack them high"). With a pin or cup
    // held (from the parts list, pasted, or the Move tool) and the mouse over another pin or cup, it goes on that piece's
    // axis, on top of the whole stack the piece is in, sunk as deep as the two models let it: a pin's end into a cup's
    // mouth, a cup over a pin's end, pins and cups into each other. How deep is measured from the real models (each
    // one's points cast along the axis against the other's surface) and kept per pair. The held piece keeps the way
    // up it had (R turns a cup's clear half up or down); a piece lying down stacks out of the end nearer the mouse.
    public class StackPlaceDisplacement : PlaceDisplacement {
        private MouseCast mouseCast;
        public override bool ModifyRotation => true;
        // 1/16" above where the models touch: the simulation's shapes for them reach a little past the drawn surface,
        // and a tower snapped exactly started 0.06" into itself, kicked apart and toppled at six pieces high.
        public const float Clearance = 0.0625f;

        public static void AddTo(Placement placement, List<PlaceDisplacement> list) {
            var displacement = placement.gameObject.AddComponent<StackPlaceDisplacement>();
            foreach (var other in list)
                if (other is HolePlaceDisplacement hole)
                    displacement.mouseCast = typeof(HolePlaceDisplacement).GetField("mouseCast", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(hole) as MouseCast;
            list.Insert(0, displacement);
        }

        /// <summary>The parts that stack: Override pins and cups.</summary>
        public static bool Stacks(string id) => id != null && (id.StartsWith("OVPN") || id.StartsWith("OVCP"));

        /// <summary>V2 (Beta 2): what a stack can start on: a Goal (its post), as on the field.</summary>
        public static bool Base(string id) => id != null && (id.StartsWith("OVGL") || id.StartsWith("OVSG") || id.StartsWith("OVTG") || id.StartsWith("OVAG"));

        // Both models run along their local up from their origin: the length along it.
        private static float Length(Mesh mesh) => mesh.bounds.max.y;

        public override bool TryGetDisplacement(PlacementData placementData, out Displacement displacement) {
            displacement = null;
            if (mouseCast == null || mouseCast.gameObject == null) return false;
            string id = null;
            GameObject self = null;
            Mesh mesh = null;
            if (placementData is PartPlacementData part && part.partGenerator != null) {
                id = part.partGenerator.GetId();
                // V2 (build 114): only a pin's or cup's model, and never letting a bad one stop placing
                if (!Stacks(id)) return false;
                try { mesh = part.partGenerator.GetMesh(); }
                catch { return false; }
            }
            else if (placementData.TryParse(out GameObjectPlacementData moving) && moving.GetGameObject() != null && moving.GetGameObject().TryGetComponent(out SavedObject saved)) {
                self = moving.GetGameObject();
                id = saved.id;
                mesh = self.GetComponent<MeshFilter>()?.sharedMesh;
            }
            if (!Stacks(id) || mesh == null || !mesh.isReadable) return false;
            var target = mouseCast.gameObject.GetComponentInParent<SavedObject>();
            if (target == null || target.gameObject == self || !(Stacks(target.id) || Base(target.id))) return false;
            var current = Placement.Instance != null ? Placement.Instance.FreeTurn : Quaternion.identity;
            return For(mesh, current, target.gameObject, mouseCast.hit.point, self, out displacement, id);
        }

        /// <summary>Where a pin or cup (its model, held turned `turn`) goes on the stack `target` is in
        /// (`heldId`: its part id, when `self` isn't it yet).</summary>
        public static bool For(Mesh mesh, Quaternion turn, GameObject target, Vector3 mousePoint, GameObject self, out Displacement displacement, string heldId = null) {
            displacement = null;
            var targetMesh = MeshOf(target);
            if (targetMesh == null || !targetMesh.isReadable) return false;
            // which end of the target it goes on: the upper one, or (lying down) the one nearer the mouse
            var up = target.transform.up;
            var upright = Mathf.Abs(up.y) > 0.5f;
            var outward = upright ? Mathf.Sign(up.y) : Mathf.Sign(Vector3.Dot(mousePoint - Middle(target, targetMesh), up));
            if (outward == 0f) outward = 1f;
            // on top of whatever already sits there
            var way = up * outward;
            for (var guard = 0; guard < 64; guard++) {
                var next = Above(target, targetMesh, way, self);
                if (next == null) break;
                target = next;
                targetMesh = MeshOf(target);
                up = target.transform.up;
                outward = Vector3.Dot(up, way) >= 0f ? 1f : -1f;
            }
            var axis = up * outward;                                           // out of the target's top end
            var top = target.transform.position + (outward > 0f ? up * Length(targetMesh) : Vector3.zero);
            // the held piece: its up along the axis or against it, as it's held now
            var heldUp = turn * Vector3.up;
            var same = Vector3.Dot(heldUp, upright ? Vector3.up : axis) >= 0f;
            var rotation = Quaternion.FromToRotation(heldUp, same ? axis : -axis) * turn;
            // V2 (build 207): as deep as VEX's field model has them; other pairs to where the models touch
            if (heldId == null && self != null && self.TryGetComponent(out SavedObject held)) heldId = held.id;
            var gap = target.TryGetComponent(out SavedObject under) && Depth(heldId, under.id) is float sunk ? -sunk - Clearance : Gap(mesh, targetMesh, same, outward > 0f);
            if (float.IsNaN(gap)) return false;
            // its facing end (its origin when its up runs along the axis, else its far end) that far beyond the top
            var facing = top + axis * (gap + Clearance);
            var origin = same ? facing : facing + axis * Length(mesh);
            displacement = new Displacement(origin, rotation);
            return true;
        }

        // V2 (build 207): how far a piece sits in the one under it on VEX's field (a pin in a Goal, a pin and a cup in each
        // other); null for pairs that don't go into each other there. The models' ribs overlap a little at that depth, so
        // stopping where they touch left a pin 1.7" high in a Goal and each joint of a tower about 0.5".
        private static float? Depth(string held, string under) {
            if (held == null || under == null) return null;
            if (Base(under)) return held.StartsWith("OVPN") ? Game.GameField.InGoal : null;
            return held.StartsWith("OVPN") && under.StartsWith("OVCP") || held.StartsWith("OVCP") && under.StartsWith("OVPN") ? Game.GameField.Nested : null;
        }

        /// <summary>V2 (build 206, #34): the pins and cups standing on a placed Goal, from the lowest.</summary>
        public static List<GameObject> StackOn(GameObject goal, IEnumerable<SavedObject> parts = null) {
            var list = new List<GameObject>();
            var part = goal;
            var axis = goal.transform.up.y < 0f ? -goal.transform.up : goal.transform.up;
            var pieces = (parts ?? FindObjectsByType<SavedObject>(FindObjectsSortMode.None)).Where(o => Stacks(o.id)).ToArray();
            while (list.Count < 64) {
                var mesh = MeshOf(part);
                var next = mesh != null ? Above(part, mesh, axis, null, pieces) : null;
                if (next == null || list.Contains(next)) break;
                list.Add(part = next);
            }
            return list;
        }

        private static Mesh MeshOf(GameObject part) => part.GetComponent<MeshFilter>()?.sharedMesh;

        private static Vector3 Middle(GameObject part, Mesh mesh) => part.transform.position + part.transform.up * (Length(mesh) / 2f);

        // The stackable piece sitting on `part`'s end along `axis`: on its axis line, its middle beyond the part's middle.
        private static GameObject Above(GameObject part, Mesh mesh, Vector3 axis, GameObject self, SavedObject[] pieces = null) {
            var middle = Middle(part, mesh);
            GameObject best = null;
            var nearest = float.MaxValue;
            foreach (var other in pieces ?? FindObjectsByType<SavedObject>(FindObjectsSortMode.None)) {
                if (other.gameObject == part || other.gameObject == self || !other.gameObject.activeInHierarchy || !Stacks(other.id)) continue;
                if (Mathf.Abs(Vector3.Dot(other.transform.up, axis)) < 0.98f) continue;
                var otherMesh = MeshOf(other.gameObject);
                if (otherMesh == null) continue;
                var d = Middle(other.gameObject, otherMesh) - middle;
                var along = Vector3.Dot(d, axis);
                if (along < 1f || (d - along * axis).magnitude > 0.3f || along > Length(mesh) + Length(otherMesh)) continue;
                if (along < nearest) {
                    nearest = along;
                    best = other.gameObject;
                }
            }
            return best;
        }

        private static readonly Dictionary<(int, int, bool, bool), float> Gaps = new();
        private static GameObject probe;

        // How far beyond the lower piece's top end the upper piece's facing end rests (negative: sunk in), the upper piece
        // (mesh `upper`) lowered along the lower one's axis. sameWay: the upper piece's up points along the stack (away
        // from the lower piece); lowerUp: it sits on the lower piece's far end (its up end).
        private static float Gap(Mesh upper, Mesh lower, bool sameWay, bool lowerUp) {
            var key = (upper.GetInstanceID(), lower.GetInstanceID(), sameWay, lowerUp);
            if (Gaps.TryGetValue(key, out var known)) return known;
            // Worked in the lower piece's frame turned so the stack runs along +y: the lower piece's top end at 0.
            var lowerLength = Length(lower);
            var upperLength = Length(upper);
            Matrix4x4 lowerFrame = lowerUp ? Matrix4x4.Translate(Vector3.down * lowerLength) : Matrix4x4.Rotate(Quaternion.Euler(180f, 0f, 0f));
            const float Start = 20f;   // the upper piece's facing end starts this far up, clear of it
            Matrix4x4 upperFrame = sameWay ? Matrix4x4.Translate(Vector3.up * Start)
                : Matrix4x4.Translate(Vector3.up * (Start + upperLength)) * Matrix4x4.Rotate(Quaternion.Euler(180f, 0f, 0f));
            if (probe == null) {
                probe = new GameObject("Stack probe") { hideFlags = HideFlags.HideAndDontSave, layer = 2 };
                probe.transform.position = new Vector3(0f, -50000f, 0f);
                probe.AddComponent<MeshCollider>();
                var second = new GameObject("Stack probe 2") { hideFlags = HideFlags.HideAndDontSave, layer = 2 };
                second.transform.SetParent(probe.transform, false);
                second.AddComponent<MeshCollider>();
            }
            var lowerCollider = probe.GetComponent<MeshCollider>();
            var upperCollider = probe.transform.GetChild(0).GetComponent<MeshCollider>();
            probe.SetActive(true);
            var place = Matrix4x4.Translate(probe.transform.position);
            lowerCollider.sharedMesh = lower;
            upperCollider.sharedMesh = upper;
            SetPose(lowerCollider.transform, place * lowerFrame);
            SetPose(upperCollider.transform, place * upperFrame);
            Physics.SyncTransforms();
            var drop = float.MaxValue;
            // the upper piece's points straight down onto the lower one, and the lower one's points up onto the upper one
            foreach (var (from, frame, onto, way) in new[] { (upper, place * upperFrame, lowerCollider, Vector3.down), (lower, place * lowerFrame, upperCollider, Vector3.up) }) {
                var vertices = from.vertices;
                var step = Mathf.Max(1, vertices.Length / 3000);
                for (var i = 0; i < vertices.Length; i += step) {
                    var p = frame.MultiplyPoint3x4(vertices[i]);
                    if (onto.Raycast(new Ray(p - way * 0.001f, way), out var hit, Start + 40f)) drop = Mathf.Min(drop, hit.distance - 0.001f);
                }
            }
            probe.SetActive(false);
            var gap = drop == float.MaxValue ? 0f : Start - drop;   // (nothing below it: end to end)
            Gaps[key] = gap;
            return gap;
        }

        private static void SetPose(Transform t, Matrix4x4 m) {
            t.SetPositionAndRotation(m.GetColumn(3), m.rotation);
        }
    }
}
