using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Motion {
    /// <summary>V2 (build 127, a team's ask): the ratchet teams make on any gear or sprocket: a screw (or standoff) on a
    /// small arm that pivots on a joint screw, a rubber band pulling it into the teeth. The teeth coming toward the arm's
    /// pivot push the screw along the arm and jam it (the gear can't turn that way); going away they lift it and it
    /// clicks over them. Worked out like the advanced kit's ratchet and pawl (GearKit.Blocked): the train can't turn the
    /// blocked way in the build (MotorRunner, the hand crank) or in the simulator (Sandbox's ratchet hold).</summary>
    public static class ScrewPawl {
        public class Pawl {
            public GameObject post;       // the screw or standoff in the teeth
            public GameObject gear;
            public Vector3 tip, pivot;    // where it's in the teeth (in the gear's plane), the arm's joint
            public int blocked;           // the way the gear's rotor can't turn (+1 / -1 about its axis)
            public bool banded;           // a rubber band pulls on its arm
        }

        private static readonly Dictionary<Rotor, List<Pawl>> found = new();
        private static long foundVersion = -1;

        /// <summary>The screw pawls in a rotor's gears' teeth (kept until the build changes).</summary>
        public static List<Pawl> Of(Rotor rotor) {
            if (foundVersion != Dynamics.Version) {
                found.Clear();
                foundVersion = Dynamics.Version;
            }
            if (found.TryGetValue(rotor, out var list)) return list;
            if (found.Count > 400) found.Clear();   // (Rotors() makes new rotors each time it looks)
            found[rotor] = list = Find(rotor);
            return list;
        }

        /// <summary>The way a rotor can't turn because of a screw pawl (0: free).</summary>
        public static int Blocked(Rotor rotor) {
            foreach (var pawl in Of(rotor)) return pawl.blocked;
            return 0;
        }

        // The tips of a gear's teeth and their roots (inches from its axle).
        public static (float root, float tip) Teeth(Gear gear) {
            if (gear.sprocket) {
                var family = ChainFamily.ForSprocket(gear.part);
                var pitch = family != null ? family.PitchRadius(gear.teeth) : gear.teeth / 48f;
                var p = family != null ? family.pitch : 0.145f;
                return (pitch - p * 0.45f, pitch + p * 0.3f);
            }
            // VEX gears are 24 diametral pitch: pitch radius T/48, addendum 1/24", dedendum about 1/20"
            var r = gear.teeth / 48f;
            return (r - 0.05f, r + 1f / 24f);
        }

        private static float PostRadius(GameObject part) => part.GetComponent<Screw>() != null ? 0.082f : 0.125f;

        private static List<Pawl> Find(Rotor rotor) {
            var list = new List<Pawl>();
            if (rotor.gears.Count == 0) return list;
            var axis = rotor.axis.normalized;
            var candidates = new List<GameObject>();
            foreach (var screw in Object.FindObjectsByType<Screw>(FindObjectsSortMode.None))
                if (screw.GetComponent<SavedObject>() != null) candidates.Add(screw.gameObject);
            foreach (var saved in Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None))
                if (saved.id != null && (saved.id.StartsWith("SNDF") || saved.id.Contains("Standoff"))) candidates.Add(saved.gameObject);
            foreach (var gear in rotor.gears) {
                if (gear.part == null) continue;
                var (root, tip) = Teeth(gear);
                var gearBounds = gear.part.TryGetComponent(out Renderer gr) ? gr.bounds : new Bounds(gear.center, Vector3.one);
                var search = gearBounds;
                search.Expand(0.6f);
                foreach (var post in candidates) {
                    if (post == null || rotor.parts.Contains(post) || post.IsDeleted() || !post.activeInHierarchy) continue;
                    if (!post.TryGetComponent(out Renderer pr) || !search.Intersects(pr.bounds)) continue;
                    if (!ElasticTool.PostLine(post, out var origin, out var line) || Mathf.Abs(Vector3.Dot(line.normalized, axis)) < 0.95f) continue;
                    // in the teeth: its side between the teeth's roots and tips, across the gear's face
                    var off = Vector3.ProjectOnPlane(origin - gear.center, axis);
                    var inner = off.magnitude - PostRadius(post);
                    if (inner > tip + 0.02f || inner < root - 0.3f) continue;
                    var gearAlong = Vector3.Dot(gear.center - rotor.start, axis);
                    float low = float.MaxValue, high = float.MinValue;
                    var b = pr.bounds;
                    for (var i = 0; i < 8; i++) {
                        var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                        var s = Vector3.Dot(c - rotor.start, axis);
                        low = Mathf.Min(low, s);
                        high = Mathf.Max(high, s);
                    }
                    if (gearAlong < low - 0.05f || gearAlong > high + 0.05f) continue;
                    // the arm it's on turns on a joint along the gear's axle (a screw fastened to the frame would just lock it)
                    var group = post.GetConnectedObjects(true);
                    if (group == null || group.Count == 0) continue;
                    var mechanism = Linkage.Analyze(group);
                    if (!mechanism.bodyOf.TryGetValue(post, out var body) || body.objects.Any(o => rotor.parts.Contains(o))) continue;
                    var at = gear.center + off;
                    Linkage.Pin pivot = null;
                    foreach (var pin in mechanism.pins) {
                        if (pin.a != body && pin.b != body) continue;
                        if (Mathf.Abs(Vector3.Dot(pin.axis.normalized, axis)) < 0.95f) continue;
                        if (Vector3.ProjectOnPlane(pin.point - gear.center, axis).magnitude < 0.3f) continue;   // (on the gear's own axle)
                        if (pivot == null || (pin.point - at).sqrMagnitude < (pivot.point - at).sqrMagnitude) pivot = pin;
                    }
                    if (pivot == null) continue;
                    var surface = Vector3.Cross(axis, at - gear.center);   // the teeth's way under it, turning +
                    var toPivot = Vector3.ProjectOnPlane(pivot.point - at, axis);
                    var lean = Vector3.Dot(surface.normalized, toPivot.normalized);
                    if (Mathf.Abs(lean) < 0.1f) continue;   // (an arm straight out from the axle holds neither way better)
                    list.Add(new Pawl {
                        post = post, gear = gear.part, tip = at, pivot = pivot.point, blocked = lean > 0f ? 1 : -1,
                        banded = body.objects.Any(o => ElasticBand.All.Any(band => band != null && band.posts.Any(p => p.part == o))),
                    });
                }
            }
            return list;
        }
    }
}
