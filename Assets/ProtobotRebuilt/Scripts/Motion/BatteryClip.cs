using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (Clawbot): the V5 Battery snaps into V5 Battery Clips (276-6020, the original's "BTCL"), as VEX's Clawbot holds it
    // (two clips on the frame, the battery pressed into both). The battery has no holes, so it can't be screwed on: in a
    // clip it's held (GroupManager.Link: it moves with the robot, plays in games, is one body with the clip in the
    // simulation). A clip: a strap with five holes on its flat base (local z up, x across the battery, y along it); the
    // battery's flat bottom sits on the base, its 1.83" side across, its length along y. Placing (Placement/
    // BatteryPlaceDisplacement): held over a clip, it goes into it, centred between the clips in line with it that it
    // reaches. BatteryHold (on every battery) links it to the clips it's seated in, checked as the build changes.
    public static class BatteryClip {
        public static bool IsClip(string id) => id == "BTCL" || (id != null && id.StartsWith("VXV5ELECTRONICS") && id.EndsWith("Battery Clip"));
        public static bool IsBattery(string id) => id == "BTRY";

        private static readonly Dictionary<Mesh, float> seats = new();

        /// <summary>The top of a clip's base in its own space (z), measured on its model once.</summary>
        public static float SeatHeight(GameObject clip) {
            var mesh = clip.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null) return 0f;
            if (seats.TryGetValue(mesh, out var z)) return z;
            z = mesh.bounds.min.z;
            if (clip.TryGetComponent(out MeshCollider collider) && collider.sharedMesh != null) {
                // straight down onto the base between its holes (they're on its middle line, 1/4" apart)
                var from = clip.transform.TransformPoint(new Vector3(0.125f, 0.15f, mesh.bounds.max.z + 1f));
                if (collider.Raycast(new Ray(from, -clip.transform.forward), out var hit, 10f))
                    z = clip.transform.InverseTransformPoint(hit.point).z;
            }
            seats[mesh] = z;
            return z;
        }

        // The battery's bottom middle in its own space (its model: x along, y across, z up from its bottom).
        public static Vector3 BottomMiddle(Mesh battery) => new(battery.bounds.center.x, battery.bounds.center.y, battery.bounds.min.z);
        public static float Length(Mesh battery) => battery.bounds.size.x;

        /// <summary>Where a battery (its model, held turned `turn`) goes in `clip`: centred between the clips in line
        /// with it that it reaches, the way round nearest how it's held.</summary>
        public static (Vector3 position, Quaternion rotation) Seat(GameObject clip, Mesh battery, Quaternion turn, GameObject self = null) {
            var t = clip.transform;
            var seat = SeatHeight(clip);
            var length = Length(battery);
            // other clips on the same line (their seats within 0.1" of it, square the same way) the battery reaches
            var ys = new List<float> { 0f };
            foreach (var other in Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)) {
                if (other.gameObject == clip || other.gameObject == self || !IsClip(other.id) || !other.gameObject.activeInHierarchy || other.gameObject.IsDeleted()) continue;
                var o = other.transform;
                if (Vector3.Dot(o.forward, t.forward) < 0.97f || Mathf.Abs(Vector3.Dot(o.up, t.up)) < 0.97f) continue;
                var local = t.InverseTransformPoint(o.TransformPoint(new Vector3(0f, 0f, SeatHeight(other.gameObject))));
                if (Mathf.Abs(local.x) > 0.1f || Mathf.Abs(local.z - seat) > 0.1f) continue;
                if (Mathf.Abs(local.y) > length - 0.5f) continue;
                ys.Add(local.y);
            }
            var nearest = ys.OrderBy(Mathf.Abs).Take(2).ToList();
            var along = nearest.Count == 2 ? (nearest[0] + nearest[1]) / 2f : 0f;
            // its z up the clip's, its across side along the clip's x (either way round: nearest the held turn)
            var a = t.rotation * Quaternion.LookRotation(Vector3.forward, Vector3.right);
            var b = a * Quaternion.AngleAxis(180f, Vector3.forward);
            var heldAlong = turn * Vector3.right;
            var rotation = Vector3.Dot(a * Vector3.right, heldAlong) >= Vector3.Dot(b * Vector3.right, heldAlong) ? a : b;
            var point = t.TransformPoint(new Vector3(0f, along, seat));
            return (point - rotation * BottomMiddle(battery), rotation);
        }

        /// <summary>Whether a battery sits in a clip (its bottom on the base, square in it, the clip under its length).</summary>
        public static bool Holds(GameObject clip, GameObject battery, Mesh batteryMesh) {
            var t = clip.transform;
            var b = battery.transform;
            if (Vector3.Dot(b.forward, t.forward) < 0.97f || Mathf.Abs(Vector3.Dot(b.right, t.up)) < 0.97f) return false;
            var local = t.InverseTransformPoint(b.TransformPoint(BottomMiddle(batteryMesh)));
            return Mathf.Abs(local.x) < 0.15f && Mathf.Abs(local.z - SeatHeight(clip)) < 0.15f && Mathf.Abs(local.y) < Length(batteryMesh) / 2f + 0.1f;
        }
    }

    /// <summary>V2 (Clawbot): on a battery: held by the clips it sits in (GroupManager links, checked as the build changes).</summary>
    public class BatteryHold : MonoBehaviour {
        private readonly List<GameObject> clips = new();
        private long version = -1;
        private int nextCheck;

        public IReadOnlyList<GameObject> Clips => clips;

        private void Update() {
            if (Time.frameCount < nextCheck && version == Dynamics.Version) return;
            version = Dynamics.Version;
            nextCheck = Time.frameCount + 30;
            Check();
        }

        public void Check() {
            var mesh = GetComponent<MeshFilter>()?.sharedMesh;
            var now = new List<GameObject>();
            if (mesh != null && gameObject.activeInHierarchy && !gameObject.IsDeleted() && gameObject.layer != Placement.PLACEMENT_LAYER) {
                var bounds = GetComponent<Renderer>().bounds;
                bounds.Expand(0.5f);
                foreach (var saved in FindObjectsByType<SavedObject>(FindObjectsSortMode.None)) {
                    if (!BatteryClip.IsClip(saved.id) || !saved.gameObject.activeInHierarchy || saved.gameObject.IsDeleted()) continue;
                    if (!bounds.Contains(saved.transform.position)) continue;
                    if (BatteryClip.Holds(saved.gameObject, gameObject, mesh)) now.Add(saved.gameObject);
                }
            }
            foreach (var old in clips.Where(c => c == null || !now.Contains(c)).ToList()) {
                if (old != null) GroupManager.Unlink(gameObject, old);
                clips.Remove(old);
            }
            foreach (var clip in now.Where(c => !clips.Contains(c))) {
                GroupManager.Link(gameObject, clip);
                clips.Add(clip);
            }
        }

        private void OnDisable() {
            foreach (var clip in clips) if (clip != null) GroupManager.Unlink(gameObject, clip);
            clips.Clear();
        }
    }
}
