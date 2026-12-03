using System.Collections.Generic;
using Protobot.Motion;
using Protobot.Transformations;
using UnityEngine;

namespace Protobot {
    /// <summary>V2 (build 134, the user's ask: lead screw segments snap together on a shaft so many in a row make one long
    /// screw the nut keeps going along): a lead screw segment (or a worm) held near another of its kind goes on the end of
    /// it, boss into the other's recess, turned the same as it so the thread runs on (VEX's segment is 1.196" between its
    /// ends: six turns of its 0.2" thread). Over the other segment, the end nearer the mouse; over the shaft they're on,
    /// the free end within 3/4" of the mouse. GearKit.Nut joins segments butted end to end into one screw.</summary>
    public static class LeadScrewSnap {
        public static bool Stacks(string id) {
            var kind = GearKit.Kind(id);
            return kind == KitKind.LeadScrew || kind == KitKind.Worm;
        }

        // A segment's frame in its own space: the middle hole's centre, the way to its boss end and how far apart two
        // segments' centres are when joined (the hole's length: the boss of one goes into the next one's recess).
        private struct Frame { public Vector3 center, axis; public float pitch; }
        private static readonly Dictionary<Mesh, Frame> frames = new();

        private static bool FrameOf(GameObject part, out Frame frame) {
            frame = default;
            if (part == null || !part.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) return false;
            var mesh = filter.sharedMesh;
            if (frames.TryGetValue(mesh, out frame)) return frame.pitch > 0f;
            HoleCollider middle = null;
            var best = float.MaxValue;
            foreach (var hole in part.GetComponentsInChildren<HoleCollider>(true)) {
                if (hole.transform.parent != part.transform) continue;
                var d = (hole.transform.localPosition - mesh.bounds.center).sqrMagnitude;
                if (d < best) { best = d; middle = hole; }
            }
            if (middle == null) {
                frames[mesh] = frame;
                return false;
            }
            var axis = (middle.transform.localRotation * Vector3.forward).normalized;
            var center = middle.transform.localPosition;
            float low = 0f, high = 0f;
            if (mesh.isReadable)
                foreach (var v in mesh.vertices) {
                    var along = Vector3.Dot(v - center, axis);
                    low = Mathf.Min(low, along);
                    high = Mathf.Max(high, along);
                }
            // The boss is the end that reaches past the hole.
            var pitch = middle.transform.localScale.z;
            frame = new Frame { center = center, axis = -low > high ? -axis : axis, pitch = pitch };
            frames[mesh] = frame;
            return pitch > 0.1f;
        }

        public static bool Snap(GameObject template, string id, GameObject self, MouseCast mouseCast, Quaternion current, out Displacement displacement) {
            displacement = null;
            if (mouseCast == null || mouseCast.gameObject == null) return false;
            return Snap(template, id, self, mouseCast.gameObject, mouseCast.hit.point, current, out displacement);
        }

        /// <summary>Where a segment held over `hover` (the mouse on it at `point`) goes on the end of another.</summary>
        public static bool Snap(GameObject template, string id, GameObject self, GameObject hover, Vector3 point, Quaternion current, out Displacement displacement) {
            displacement = null;
            if (hover == null || !FrameOf(template, out var mine)) return false;
            var kind = GearKit.Kind(id);
            var hoverPart = hover.GetComponentInParent<SavedObject>();
            var shaft = hover.GetComponentInParent<Shaft>();
            var all = Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None);
            var bestDistance = 0.75f;
            Vector3 bestSpot = default;
            Quaternion bestTurn = default;
            var found = false;
            foreach (var other in all) {
                if (other == null || other.gameObject == self || other.gameObject.IsDeleted() || GearKit.Kind(other.id) != kind) continue;
                if (!FrameOf(other.gameObject, out var theirs)) continue;
                var t = other.transform;
                var center = t.TransformPoint(theirs.center);
                var boss = t.TransformDirection(theirs.axis).normalized;
                var onIt = hoverPart != null && hoverPart.gameObject == other.gameObject;
                if (!onIt) {
                    // over the shaft it's on
                    if (shaft == null) continue;
                    var st = shaft.transform;
                    var line = st.forward;
                    var middle = shaft.TryGetComponent(out MeshFilter sf) && sf.sharedMesh != null ? st.TransformPoint(sf.sharedMesh.bounds.center) : st.position;
                    if (Mathf.Abs(Vector3.Dot(line, boss)) < 0.99f || Vector3.ProjectOnPlane(center - middle, line).magnitude > 0.06f) continue;
                }
                foreach (var way in new[] { 1f, -1f }) {
                    var spot = center + boss * (way * (theirs.pitch + mine.pitch) / 2f);
                    var distance = onIt ? Vector3.Distance(point, center + boss * (way * theirs.pitch / 2f)) * 0.5f
                                        : Mathf.Abs(Vector3.Dot(point - spot, boss));
                    if (distance >= bestDistance || Taken(all, self, kind, spot, mine.pitch)) continue;
                    // turned as it is (the same model: the thread runs on), else only lined up
                    var turn = other.id == id ? t.rotation
                        : Quaternion.FromToRotation(current * mine.axis, boss) * current;
                    bestDistance = distance;
                    bestSpot = spot;
                    bestTurn = turn;
                    found = true;
                }
            }
            if (!found) return false;
            displacement = new Displacement(bestSpot - bestTurn * mine.center, bestTurn);
            return true;
        }

        // Another segment already there.
        private static bool Taken(SavedObject[] all, GameObject self, KitKind kind, Vector3 spot, float pitch) {
            foreach (var other in all) {
                if (other == null || other.gameObject == self || other.gameObject.IsDeleted() || GearKit.Kind(other.id) != kind) continue;
                if (!FrameOf(other.gameObject, out var theirs)) continue;
                if (Vector3.Distance(other.transform.TransformPoint(theirs.center), spot) < pitch * 0.45f) return true;
            }
            return false;
        }
    }
}
