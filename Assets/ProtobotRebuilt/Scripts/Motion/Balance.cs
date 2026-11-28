using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 95): how a robot balances: its centre of gravity (every part's VEX weight at its middle; in the
    // simulation, each body's mass at its centre of mass), the area it stands on (where the wheels touch the floor:
    // their contact lines' outline; no wheels: the lowest parts), and how hard it can speed up, brake or turn before it
    // tips: the distance from the centre of gravity's point on the floor to the edge of that area, over its height,
    // in g (a robot speeding up leans back on its rear edge; braking, forward; turning, sideways).
    public static class Balance {
        public const float Gravity = 386.1f;   // in/s²

        public class State {
            public Vector3 center;        // centre of gravity
            public float grams;
            public float floor;           // the floor's height under it
            public List<Vector3> support = new();   // the area it stands on, round its edge, on the floor
            public Vector3 forward, right;          // the robot's front and right, level
            public float speedUp, brake, turn;      // g before it tips; NaN: can't tell; 0: tipping now
            public bool tipping;
        }

        private static bool IsWheel(GameObject part) {
            var id = (part.GetComponent<SavedObject>()?.id ?? "").ToUpperInvariant();
            return id.StartsWith("OMNI-") || id.StartsWith("TWHL-") || id.StartsWith("FWHL-") || id.StartsWith("MECN")
                   || ((id.Contains("WHEEL") || id.Contains("OMNI") || id.Contains("TIRE")) && !id.Contains("LOCKED"));
        }

        // A part's box as built: all its pieces (a wheel is many), switched off or not (the simulation hides them).
        private static Bounds? Bounds(GameObject part) {
            Bounds? box = null;
            foreach (var r in part.GetComponentsInChildren<Renderer>(true)) {
                if (r is ParticleSystemRenderer || r is LineRenderer) continue;
                if (box == null) box = r.bounds;
                else {
                    var b = box.Value;
                    b.Encapsulate(r.bounds);
                    box = b;
                }
            }
            return box;
        }

        private static float Grams(GameObject part) {
            var grams = part.TryGetComponent(out Parts_List.PartName name) ? name.weightInGrams : 0f;
            if (grams > 0f) return grams;
            var r = part.GetComponentInChildren<Renderer>();
            if (r == null) return 0f;
            var s = r.bounds.size;
            return Mathf.Clamp(s.x * s.y * s.z * 16.387f * 0.4f, 1f, 2000f);   // as the sandbox guesses
        }

        /// <summary>The robot now: in the simulation when it runs (where the bodies are), else as built.</summary>
        public static State Measure() {
            var parts = Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)
                .Where(s => s.gameObject.activeInHierarchy && !s.gameObject.IsDeleted() && !Game.SkillsGame.IsGameElement(s.id))
                .Select(s => s.gameObject).ToList();
            if (parts.Count == 0) return null;
            var sim = Sandbox.Running && Sandbox.Instance != null;
            Vector3 Where(GameObject part, Vector3 p) => sim ? Sandbox.SimPoint(part, p) : p;

            // The centre of gravity.
            var state = new State();
            var sum = Vector3.zero;
            var weight = 0f;   // the sum's weights (kg in the simulation, grams as built)
            if (sim) {
                foreach (var (nodes, rb) in Sandbox.Instance.Bodies()) {
                    if (rb == null || rb.gameObject.layer != 16) continue;   // the robot's bodies
                    sum += rb.worldCenterOfMass * rb.mass;
                    weight += rb.mass;
                    state.grams += rb.mass * 1000f;
                }
            }
            if (weight <= 0f) {
                state.grams = 0f;
                sum = Vector3.zero;
                foreach (var part in parts) {
                    var g = Grams(part);
                    var b = Bounds(part);
                    if (g <= 0f || b == null) continue;
                    sum += Where(part, b.Value.center) * g;
                    weight += g;
                    state.grams += g;
                }
            }
            if (weight <= 0f) return null;
            state.center = sum / weight;

            // Where it stands: each wheel's contact line (across its tread, along its axle) at its bottom.
            var contacts = new List<Vector3>();
            foreach (var part in parts.Where(IsWheel)) {
                var box = Bounds(part);
                if (box == null) continue;
                var b = box.Value;   // as built (every piece of the wheel)
                var e = b.extents;
                var axle = e.x <= e.z ? Vector3.right * e.x : Vector3.forward * e.z;   // the thin way is the axle
                var bottom = new Vector3(b.center.x, b.min.y, b.center.z);
                contacts.Add(Where(part, bottom - axle));
                contacts.Add(Where(part, bottom + axle));
            }
            if (contacts.Count == 0)   // no wheels: the lowest parts' corners
                foreach (var part in parts) {
                    var box = Bounds(part);
                    if (box == null) continue;
                    var b = box.Value;
                    foreach (var x in new[] { b.min.x, b.max.x })
                        foreach (var z in new[] { b.min.z, b.max.z })
                            contacts.Add(Where(part, new Vector3(x, b.min.y, z)));
                }
            state.floor = contacts.Min(c => c.y);
            var touching = contacts.Where(c => c.y < state.floor + 0.3f).Select(c => new Vector2(c.x, c.z)).ToList();
            var hull = Hull(touching);
            state.support = hull.Select(p => new Vector3(p.x, state.floor, p.y)).ToList();

            // The robot's front (the build's +Z, turned with the robot in the simulation).
            var anchor = parts.OrderByDescending(Grams).First();
            var forward = sim ? Sandbox.SimDirection(anchor, Vector3.forward) : Vector3.forward;
            forward.y = 0f;
            state.forward = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
            state.right = Vector3.Cross(Vector3.up, state.forward);

            // How far it can lean: from its point on the floor to the edge, over its height.
            var height = state.center.y - state.floor;
            var foot = new Vector2(state.center.x, state.center.z);
            state.tipping = hull.Count >= 3 && !Inside(hull, foot);
            if (hull.Count < 3 || height <= 0.01f) {
                state.speedUp = state.brake = state.turn = float.NaN;
                return state;
            }
            var f = new Vector2(state.forward.x, state.forward.z);
            var rt = new Vector2(state.right.x, state.right.z);
            state.speedUp = state.tipping ? 0f : Edge(hull, foot, -f) / height;     // leans onto its back edge
            state.brake = state.tipping ? 0f : Edge(hull, foot, f) / height;        // onto its front edge
            state.turn = state.tipping ? 0f : Mathf.Min(Edge(hull, foot, rt), Edge(hull, foot, -rt)) / height;
            return state;
        }

        // ------------------------------------------------------------------ flat geometry

        /// <summary>The convex outline round the points (counter-clockwise).</summary>
        public static List<Vector2> Hull(List<Vector2> points) {
            var p = points.Distinct().OrderBy(a => a.x).ThenBy(a => a.y).ToList();
            if (p.Count < 3) return p;
            float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
            var hull = new List<Vector2>();
            foreach (var pt in p) {
                while (hull.Count >= 2 && Cross(hull[hull.Count - 2], hull[hull.Count - 1], pt) <= 0f) hull.RemoveAt(hull.Count - 1);
                hull.Add(pt);
            }
            var lower = hull.Count + 1;
            for (var i = p.Count - 2; i >= 0; i--) {
                while (hull.Count >= lower && Cross(hull[hull.Count - 2], hull[hull.Count - 1], p[i]) <= 0f) hull.RemoveAt(hull.Count - 1);
                hull.Add(p[i]);
            }
            hull.RemoveAt(hull.Count - 1);
            return hull;
        }

        private static bool Inside(List<Vector2> hull, Vector2 point) {
            for (var i = 0; i < hull.Count; i++) {
                var a = hull[i];
                var b = hull[(i + 1) % hull.Count];
                if ((b.x - a.x) * (point.y - a.y) - (b.y - a.y) * (point.x - a.x) < 0f) return false;
            }
            return true;
        }

        /// <summary>How far from <paramref name="from"/> (inside the outline) to its edge going <paramref name="way"/>.</summary>
        private static float Edge(List<Vector2> hull, Vector2 from, Vector2 way) {
            way.Normalize();
            var best = float.PositiveInfinity;
            for (var i = 0; i < hull.Count; i++) {
                var a = hull[i];
                var e = hull[(i + 1) % hull.Count] - a;
                var denom = way.x * e.y - way.y * e.x;
                if (Mathf.Abs(denom) < 1e-6f) continue;
                var d = a - from;
                var t = (d.x * e.y - d.y * e.x) / denom;   // along the way
                var u = (d.x * way.y - d.y * way.x) / denom;   // along the edge
                if (t >= 0f && u >= -1e-4f && u <= 1.0001f) best = Mathf.Min(best, t);
            }
            return float.IsInfinity(best) ? 0f : best;
        }
    }
}
