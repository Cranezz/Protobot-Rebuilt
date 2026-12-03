using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Protobot.Transformations;
using UnityEngine;

namespace Protobot {
    // V2: a cam follower into its mounting bracket (the user's ask: the bracket holds the follower). Placing a cam
    // follower (from the parts list or the Move tool) over a Cam Follower Mounting Bracket puts it through the
    // bracket's window, square to the bracket and centred in it, sliding along with the mouse; it keeps its own turn
    // about its length. The gear kit (Motion/GearKit) then lets a cam push it up and down through the bracket.
    public class FollowerPlaceDisplacement : PlaceDisplacement {
        private MouseCast mouseCast;
        public override bool ModifyRotation => true;

        public static void AddTo(Placement placement, List<PlaceDisplacement> list) {
            var displacement = placement.gameObject.AddComponent<FollowerPlaceDisplacement>();
            foreach (var other in list)
                if (other is HolePlaceDisplacement hole)
                    displacement.mouseCast = typeof(HolePlaceDisplacement).GetField("mouseCast", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(hole) as MouseCast;
            list.Insert(0, displacement);
        }

        public static bool IsBracket(GameObject part) =>
            part != null && part.TryGetComponent(out SavedObject saved) && saved.id != null && saved.id.Contains("Cam Follower Mounting Bracket");

        /// <summary>The bracket's guide: the slot under its plate the follower's bar slides along (its deepest hole:
        /// centre, the way along it, and its narrow side, world). V2: it took the biggest hole, one of the four shallow
        /// pockets on top, so the follower stood up through the plate.</summary>
        public static bool Window(GameObject bracket, out Vector3 center, out Vector3 axis) => Window(bracket, out center, out axis, out _);

        public static bool Window(GameObject bracket, out Vector3 center, out Vector3 axis, out Vector3 narrow) {
            center = axis = narrow = Vector3.zero;
            var slot = bracket.GetComponentsInChildren<HoleCollider>(true).Where(h => h.transform.parent == bracket.transform)
                              .OrderByDescending(h => h.transform.localScale.z).FirstOrDefault();
            if (slot == null || slot.transform.localScale.z < 0.6f) return false;
            var t = slot.transform;
            center = t.position;
            axis = t.forward;
            narrow = t.localScale.x <= t.localScale.y ? t.right : t.up;
            // V2 (build 134): the scanner's box has its sides the wrong way round (its 0.189" side along the plate's
            // normal), but the bar runs between the two walls under the plate: its narrow way lies in the plate, square
            // to the slot. The plate's normal is the mounting holes' axis, so the follower's holes and its roller's
            // pin point the same way as the screws holding the bracket (the cam's shaft goes through that plate).
            var mount = bracket.GetComponentsInChildren<HoleCollider>(true).FirstOrDefault(h => h != slot && h.transform.parent == bracket.transform);
            if (mount != null) {
                var across = Vector3.Cross(axis, mount.transform.forward);
                if (across.sqrMagnitude > 0.25f) narrow = across.normalized;
            }
            return true;
        }

        // The follower's bar (its own space): the long axis, the narrow way across it, the middle of its cross-section
        // (measured on the middle of the bar, not the roller end) and how far the bar runs each way along it.
        private class Bar { public Vector3 along, narrow, middle; public float from, to, roller; }   // roller: +1 its roller is at `to`, -1 at `from`
        private static readonly Dictionary<Mesh, Bar> bars = new();

        private static Bar BarOf(Mesh mesh) {
            if (bars.TryGetValue(mesh, out var known)) return known;
            var b = mesh.bounds;
            var size = b.size;
            var a = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            int c1 = (a + 1) % 3, c2 = (a + 2) % 3;
            Vector3 lo = Vector3.one * 1e9f, hi = Vector3.one * -1e9f;
            var vertices = mesh.isReadable ? mesh.vertices : new Vector3[0];
            foreach (var v in vertices) {
                if (Mathf.Abs(v[a] - b.center[a]) > size[a] * 0.2f) continue;
                lo = Vector3.Min(lo, v);
                hi = Vector3.Max(hi, v);
            }
            if (lo.x > hi.x) { lo = b.min; hi = b.max; }
            var mid = (lo + hi) / 2f;
            mid[a] = b.center[a];
            var bar = new Bar {
                along = Vector3.zero, narrow = Vector3.zero, middle = mid,
                from = b.min[a], to = b.max[a],
            };
            bar.along[a] = 1f;
            bar.narrow[(hi[c1] - lo[c1]) <= (hi[c2] - lo[c2]) ? c1 : c2] = 1f;
            // The roller end: the end with more of the mesh wider than the bar (the other has only a thin foot).
            int atTo = 0, atFrom = 0;
            foreach (var v in vertices) {
                var wide = v[c1] < lo[c1] - 0.03f || v[c1] > hi[c1] + 0.03f || v[c2] < lo[c2] - 0.03f || v[c2] > hi[c2] + 0.03f;
                if (!wide) continue;
                if (v[a] > b.center[a]) atTo++; else atFrom++;
            }
            bar.roller = atTo >= atFrom ? 1f : -1f;
            bars[mesh] = bar;
            return bar;
        }

        public override bool TryGetDisplacement(PlacementData placementData, out Displacement displacement) {
            displacement = null;
            if (mouseCast == null || mouseCast.gameObject == null) return false;
            string id = null;
            GameObject self = null;
            Mesh mesh = null;
            if (placementData is PartPlacementData part && part.partGenerator != null) {
                id = part.partGenerator.GetId();
                mesh = part.partGenerator.GetMesh();
            }
            else if (placementData.TryParse(out GameObjectPlacementData moving) && moving.GetGameObject() != null && moving.GetGameObject().TryGetComponent(out SavedObject saved)) {
                self = moving.GetGameObject();
                id = saved.id;
                mesh = self.GetComponent<MeshFilter>()?.sharedMesh;
            }
            if (Motion.GearKit.Kind(id) != Motion.KitKind.Follower || mesh == null) return false;
            var hovered = mouseCast.gameObject.GetComponentInParent<SavedObject>();
            var bracket = hovered != null ? hovered.gameObject : null;
            if (!IsBracket(bracket) || bracket == self) return false;
            var current = Placement.Instance != null ? Placement.Instance.transform.rotation : Quaternion.identity;
            if (!Seat(mesh, bracket, current, mouseCast.hit.point, out var position, out var rotation)) return false;
            displacement = new Displacement(position, rotation);
            return true;
        }

        /// <summary>Where a follower (its mesh, held turned `current`) goes in a bracket's slot, nearest `point` along it.</summary>
        public static bool Seat(Mesh mesh, GameObject bracket, Quaternion current, Vector3 point, out Vector3 position, out Quaternion rotation) {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            if (mesh == null || !Window(bracket, out var center, out var axis, out var narrow)) return false;
            var bar = BarOf(mesh);
            // V2: the bar along the slot (keeping which end leads, as it's held), its narrow side across the slot's
            // narrow side, and of the two ways that leaves, the one nearer how it's turned now.
            // The roller toward a cam the slot points at (within 5"), else the end it leads with as it's held.
            var toward = Vector3.Dot(current * bar.along * bar.roller, axis) >= 0f ? axis : -axis;
            var nearest = 5f;
            GameObject camPart = null;
            foreach (var saved in Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)) {
                if (Motion.GearKit.Kind(saved.gameObject) != Motion.KitKind.Cam || saved.gameObject.IsDeleted()) continue;
                var r = saved.GetComponent<Renderer>();
                if (r == null) continue;
                var off = r.bounds.center - center;
                var d = off.magnitude;
                if (d < nearest && Vector3.ProjectOnPlane(off, axis).magnitude < 1.5f) { nearest = d; camPart = saved.gameObject; toward = Vector3.Dot(off, axis) >= 0f ? axis : -axis; }
            }
            axis = toward * bar.roller;   // the way the bar's +along goes
            var best = -2f;
            foreach (var sign in new[] { 1f, -1f }) {
                var r = Quaternion.LookRotation(axis, Vector3.Cross(axis, narrow * sign)) *
                        Quaternion.Inverse(Quaternion.LookRotation(bar.along, Vector3.Cross(bar.along, bar.narrow)));
                var score = Vector3.Dot(r * Vector3.Cross(bar.along, bar.narrow), current * Vector3.Cross(bar.along, bar.narrow));
                if (score > best) { best = score; rotation = r; }
            }
            // Slides with the mouse, kept in the slot: the bracket (1.5" long) stays on the bar between its two ends.
            var slotHalf = 0.75f;
            var fromMiddle = Vector3.Dot(bar.middle, bar.along);
            // (the roller end, ~0.6" wide of the slot, and the thin foot at the other end don't go through it)
            var lowest = bar.from - fromMiddle + slotHalf + (bar.roller < 0f ? 0.6f : 0.2f);
            var highest = bar.to - fromMiddle - slotHalf - (bar.roller > 0f ? 0.6f : 0.2f);
            var along = Vector3.Dot(point - center, axis);
            // On a cam: the roller rests on it (the cam then moves it from there as it turns).
            var rollerEnd = (bar.roller > 0f ? bar.to : bar.from) - fromMiddle;   // along the bar from its middle
            if (camPart != null && Motion.GearKit.CamSurface(camPart, center, -toward, out var contact))
                along = Vector3.Dot(contact - center, axis) - rollerEnd;
            along = Mathf.Clamp(along, -highest, -lowest);
            position = center + axis * along - rotation * bar.middle;
            return true;
        }
    }
}
