using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using UnityEngine;

namespace Protobot.Motion {
    /// <summary>V2 (build 127, a team's ask): the winch cascade teams build without VEX's winch drum: standoffs (or
    /// screws) screwed into the face of a gear or sprocket round its axle, the string tied to them and wound round the
    /// ring they make as the gear turns. A string's post on one of them becomes a post on the gear's axle (a drum as big as
    /// the ring: the string round the outside of the standoffs, its length per turn the ring's outline), so everything that
    /// winds a drum (MotorRunner in the build, the simulator's spool) winds it. Also: any end round something that turns
    /// with a shaft on the shaft's own line (the shaft itself, a spacer or collar on it) is wound on it.</summary>
    public static class StandoffWinch {
        /// <summary>The standoffs or screws in a ring round a rotor's axle, at one place along it.</summary>
        public class Ring {
            public Rotor rotor;
            public GameObject hub;                 // what they're screwed to (the gear)
            public readonly List<GameObject> posts = new();
            public Vector3 center;                 // on the axle, at the place along it
            public float radius;                   // the drum the ring makes (the string's inside)
        }

        public static bool IsPostPart(GameObject part) {
            if (part == null) return false;
            if (part.GetComponent<Screw>() != null) return true;
            var id = part.GetComponent<SavedObject>()?.id ?? "";
            return id.StartsWith("SNDF") || id.Contains("Standoff");
        }

        private static Rotor RotorOf(GameObject part) => part == null ? null : GearTrain.Current().FirstOrDefault(r => r.parts.Contains(part));

        private static float OffLine(Rotor rotor, Vector3 point) => Vector3.ProjectOnPlane(point - rotor.start, rotor.axis).magnitude;

        // The span of a part along a line (its bounds' corners).
        private static (float low, float high) Span(GameObject part, Vector3 start, Vector3 axis) {
            if (!part.TryGetComponent(out Renderer r)) {
                var s = Vector3.Dot(part.transform.position - start, axis);
                return (s, s);
            }
            var b = r.bounds;
            float low = float.MaxValue, high = float.MinValue;
            for (var i = 0; i < 8; i++) {
                var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                var s = Vector3.Dot(c - start, axis);
                low = Mathf.Min(low, s);
                high = Mathf.Max(high, s);
            }
            return (low, high);
        }

        /// <summary>The ring a standoff or screw is in (at `point` along it), or null: it turns with a shaft, lies
        /// along it off its line, and at least one more like it is screwed on at about the same distance out.</summary>
        public static Ring Find(GameObject post, Vector3 point, float postRadius) {
            if (!IsPostPart(post)) return null;
            var rotor = RotorOf(post);
            if (rotor == null || !ElasticTool.PostLine(post, out var origin, out var line)) return null;
            var axis = rotor.axis.normalized;
            if (Mathf.Abs(Vector3.Dot(line.normalized, axis)) < 0.98f) return null;
            var d = OffLine(rotor, origin);
            if (d < 0.12f || d > 4f) return null;
            var along = Vector3.Dot(point - rotor.start, axis);
            var ring = new Ring { rotor = rotor, center = rotor.start + axis * along };
            var angles = new List<float>();
            var u = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var v = Vector3.Cross(axis, u);
            foreach (var part in rotor.parts) {
                if (part == null || !IsPostPart(part) || !ElasticTool.PostLine(part, out var o, out var l)) continue;
                if (Mathf.Abs(Vector3.Dot(l.normalized, axis)) < 0.98f) continue;
                var dd = OffLine(rotor, o);
                if (Mathf.Abs(dd - d) > 0.35f) continue;
                var (low, high) = Span(part, rotor.start, axis);
                if (along < low - 0.1f || along > high + 0.1f) continue;
                var off = Vector3.ProjectOnPlane(o - rotor.start, axis);
                var angle = Mathf.Atan2(Vector3.Dot(off, v), Vector3.Dot(off, u));
                // (a screw in line with a standoff, holding it on: one post)
                var same = angles.FindIndex(x => Mathf.Abs(Mathf.DeltaAngle(x * Mathf.Rad2Deg, angle * Mathf.Rad2Deg)) * Mathf.Deg2Rad * dd < 0.1f);
                if (same >= 0) {
                    if (part.GetComponent<Screw>() == null) ring.posts[same] = part;
                    continue;
                }
                ring.posts.Add(part);
                angles.Add(angle);
            }
            if (ring.posts.Count < 2) return null;
            // The string round the outside of the ring: its outline's length (chords between neighbours round it, plus
            // a turn round one post) over a turn is the drum's.
            var points = ring.posts.Select(p => {
                ElasticTool.PostLine(p, out var o, out _);
                return Vector3.ProjectOnPlane(o - rotor.start, axis);
            }).Zip(angles, (p, a) => (p, a)).OrderBy(x => x.a).Select(x => x.p).ToList();
            var outline = 0f;
            for (var i = 0; i < points.Count; i++) outline += (points[(i + 1) % points.Count] - points[i]).magnitude;
            ring.radius = outline / (2f * Mathf.PI) + Mathf.Max(postRadius, 0.03f);
            ring.hub = HubOf(rotor, ring.posts);
            return ring;
        }

        // What the ring is screwed to (the gear, sprocket or wheel), else the shaft.
        private static GameObject HubOf(Rotor rotor, List<GameObject> posts) {
            // the gear or sprocket nearest the ring along the axle
            var axis = rotor.axis.normalized;
            var at = posts.Average(p => Vector3.Dot((p.TryGetComponent(out Renderer r) ? r.bounds.center : p.transform.position) - rotor.start, axis));
            var gear = rotor.gears.Where(g => g.part != null).OrderBy(g => Mathf.Abs(Vector3.Dot(g.center - rotor.start, axis) - at)).FirstOrDefault();
            if (gear != null) return gear.part;
            foreach (var post in posts)
                foreach (var next in GroupManager.Neighbours(post))
                    if (next != null && rotor.parts.Contains(next) && !IsPostPart(next) && next != rotor.shaft
                        && !(next.GetComponent<SavedObject>()?.id ?? "").StartsWith("NUT"))
                        return next;
            return rotor.shaft != null ? rotor.shaft : posts[0];
        }

        /// <summary>A string's post on a standoff or screw of a ring: the ring's drum on the gear's axle instead.</summary>
        public static bool Convert(BandPost post) {
            if (post == null || post.part == null || post.hole || !post.HasAxis) return false;
            // V2 (#61): a spacer (or collar, washer, nut) on one of the ring's screws or standoffs: the ring that screw is
            // in, the string round the outside of the spacers (screws through stacked gears with spacers between them as
            // the drum: an end on a spacer was tied round that one spacer and never wound)
            // V2 (build 219): the shaft (or a spacer on it) seen between the ring's posts: the string goes round the ring there
            var on = IsPostPart(post.part) ? post.part : PostUnder(post.part, post.Center, post.Axis) ?? PostAround(post);
            if (on == null) return false;
            var ring = Find(on, post.Center, post.radius);
            if (ring == null) return false;
            var t = ring.hub.transform;
            post.part = ring.hub;
            post.local = t.InverseTransformPoint(ring.center);
            post.axisLocal = t.InverseTransformDirection(ring.rotor.axis.normalized);
            post.radius = ring.radius;
            post.what = "standoff winch";
            return true;
        }

        /// <summary>V2 (#61): the standoff or screw a round part (a spacer) sits on, turning with the same shaft, or null.</summary>
        private static GameObject PostUnder(GameObject part, Vector3 center, Vector3 axis) {
            var rotor = RotorOf(part);
            if (rotor == null) return null;
            foreach (var p in rotor.parts) {
                if (p == null || p == part || !IsPostPart(p) || !ElasticTool.PostLine(p, out var o, out var l)) continue;
                if (Mathf.Abs(Vector3.Dot(l.normalized, axis.normalized)) < 0.98f) continue;
                if (Vector3.ProjectOnPlane(center - o, l).magnitude > 0.06f) continue;
                var (low, high) = Span(p, o, l.normalized);
                var along = Vector3.Dot(center - o, l.normalized);
                if (along >= low - 0.1f && along <= high + 0.1f) return p;
            }
            return null;
        }

        /// <summary>V2 (build 219): a standoff or screw running past a point on its shaft's own line (the shaft inside a
        /// winch's ring), or null.</summary>
        private static GameObject PostAround(BandPost post) {
            if (post.what == "Gear" || !Winds(post)) return null;
            var rotor = RotorOf(post.part);
            var axis = rotor.axis.normalized;
            var along = Vector3.Dot(post.Center - rotor.start, axis);
            foreach (var p in rotor.parts) {
                if (p == null || p == post.part || !IsPostPart(p) || !ElasticTool.PostLine(p, out var o, out var l)) continue;
                if (Mathf.Abs(Vector3.Dot(l.normalized, axis)) < 0.98f || OffLine(rotor, o) < 0.12f) continue;
                var (low, high) = Span(p, rotor.start, axis);
                if (along > low + 0.15f && along < high - 0.15f) return p;
            }
            return null;
        }

        /// <summary>Whether a post is on the line of a shaft that turns what it's on (an end there winds on it): a
        /// ring of standoffs on a gear, the shaft itself, a spacer or collar locked on it.</summary>
        public static bool Winds(BandPost post) {
            if (post == null || post.part == null || post.hole || !post.HasAxis) return false;
            var rotor = RotorOf(post.part);
            if (rotor == null) return false;
            return Mathf.Abs(Vector3.Dot(post.Axis, rotor.axis.normalized)) > 0.98f && OffLine(rotor, post.Center) < 0.06f;
        }

        /// <summary>The part on a turning shaft's line at a point (a reopened winch: its gear), or null.</summary>
        public static GameObject HubAt(Vector3 center, Vector3 axis) {
            if (axis.sqrMagnitude < 1e-8f) return null;
            foreach (var rotor in GearTrain.Current()) {
                if (Mathf.Abs(Vector3.Dot(axis.normalized, rotor.axis.normalized)) < 0.98f || OffLine(rotor, center) > 0.06f) continue;
                var along = Vector3.Dot(center - rotor.start, rotor.axis.normalized);
                if (along < rotor.low - 0.5f || along > rotor.high + 0.5f) continue;
                var posts = rotor.parts.Where(p => p != null && IsPostPart(p) && p.TryGetComponent(out Renderer _)).Where(p => {
                    var (low, high) = Span(p, rotor.start, rotor.axis.normalized);
                    return along >= low - 0.1f && along <= high + 0.1f && OffLine(rotor, p.GetComponent<Renderer>().bounds.center) > 0.12f;
                }).ToList();
                if (posts.Count >= 2) return HubOf(rotor, posts);
            }
            return null;
        }

        public static string Label(BandPost post) => post?.what == "standoff winch" ? "standoff winch" : post != null && post.part != null ? PartLabels.Short(post.part) : "point";
    }
}
