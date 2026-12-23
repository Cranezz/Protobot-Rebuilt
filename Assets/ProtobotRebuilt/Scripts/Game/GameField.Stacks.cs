using System.Collections.Generic;
using System.Linq;
using Protobot.Motion;
using UnityEngine;

namespace Protobot.Game {
    // V2 (build 206, #34): a chosen number of scored pieces on a Goal of the build's field (BuildField, View > Stacks on
    // goals): Pin, Cup, Pin, Cup... as the games stack them, copies of the field's own pieces, so MakePieces makes them live
    // in Simulate with the rest. Games never call this: their Goals start as the rules say.
    // How deep the pieces sit is the field model's own (both games' layouts, measured): a Pin 3.17" into any Goal (its low
    // end at 2.60 of 5.77 and 5.60 of 8.77) and 3.14" into a Cup (3.34 of 6.48); a Cup takes a Pin's end the same way.
    public partial class GameField {
        /// <summary>The most pieces on a Goal (over 40": neither manual names a limit, and no robot reaches higher).</summary>
        public const int StackMax = 12;
        public const float InGoal = 3.17f, Nested = 3.14f, PinLength = 6.49f, CupLength = 6.48f;

        private readonly Dictionary<Goal, (int count, List<GameObject> made)> stacked = new();
        private readonly Dictionary<Goal, GameObject> ownPins = new();

        /// <summary>How high the top of a Goal with this many pieces on it is above the tiles, in inches.</summary>
        public static float StackTop(float goalTop, int count) => count <= 0 ? goalTop : StackBottom(goalTop, count - 1) + (IsCup(count - 1) ? CupLength : PinLength);

        public static bool IsCup(int piece) => piece % 2 == 1;

        // The low end of a piece (0 = the Pin in the Goal).
        private static float StackBottom(float goalTop, int piece) {
            var y = goalTop - InGoal;
            for (var i = 0; i < piece; i++) y += (IsCup(i) ? CupLength : PinLength) - Nested;
            return y;
        }

        public bool CanStack => !HighStakes && goals.Count > 0;

        /// <summary>The pieces on a Goal now (Pinnacle's center Goal starts with its Pin).</summary>
        public int StackCount(Goal goal) => stacked.TryGetValue(goal, out var s) ? s.count : OwnPin(goal) != null ? 1 : 0;

        // The Pin the game itself starts in this Goal, if it's drawn.
        private GameObject OwnPin(Goal goal) {
            if (ownPins.TryGetValue(goal, out var own)) return own;
            own = display.GetComponentsInChildren<Transform>(false).Where(t => t.name.StartsWith("276-9250-80x"))
                .FirstOrDefault(t => (ToField(BoundsOf(t).center) - goal.position).magnitude < 2f)?.gameObject;
            return ownPins[goal] = own;
        }

        public void SetStack(Goal goal, int count) {
            count = Mathf.Clamp(count, 0, StackMax);
            var own = OwnPin(goal);
            if (stacked.TryGetValue(goal, out var old))
                foreach (var piece in old.made) if (piece != null) DestroyImmediate(piece);   // (this frame: PieceSpots and MakePieces look at once)
            if (own != null) own.SetActive(count > 0);
            var made = new List<GameObject>();
            for (var i = own != null ? 1 : 0; i < count; i++) {
                var source = IsCup(i) ? AnyCup() : StockPin(PinColors(goal, i)) ?? StockPin("Neutral-Neutral");
                if (source == null) break;
                var piece = Instantiate(source, display);
                piece.name = source.name;
                piece.SetActive(true);
                foreach (var r in piece.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = true;
                // upright as the model stands them: a Cup with its clear half up, a Pin with its goal's color up
                piece.transform.rotation = transform.rotation * Quaternion.Euler(IsCup(i) ? 90f : 270f, 0f, 0f);
                var b = BoundsOf(piece.transform);
                var at = ToWorld(goal.position, StackBottom(goal.top, i));
                piece.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
                made.Add(piece);
            }
            stacked[goal] = (count, made);
        }

        private GameObject AnyCup() => StockCup() ?? display.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("276-9250-81x"))?.gameObject;

        // An alliance Goal gets its own color's Pins; the neutral ones take turns.
        private static string PinColors(Goal goal, int piece) {
            var red = goal.alliance ? goal.name.Contains("_Red") : piece / 2 % 2 == 0;
            return red ? "Red-Neutral" : "Blue-Neutral";
        }

        // ------------------------------------------------------------------ in Simulate

        /// <summary>A build's simulation: the Pins in the Goals rest as deep as they're drawn. A Pin's collider is a plain
        /// hull, fatter than the Pin between its end and its collar, so on the Goal's own shape it rode 1.1" high and a tower
        /// was thrown up and leaned. Those Pins pass the Goal's shape and stand in a seat of its size instead: a base under
        /// the end and two rings round the hull. A stack holds still until something touches it (HeldStack): a tall one
        /// has enough play in its joints to fall over by itself. Games keep their own physics.</summary>
        public void SettleStacks(Transform root, List<Pin> pins, List<Cup> cups) {
            var profile = PinHull();
            if (profile == null) return;
            foreach (var goal in goals) {
                var bottom = goal.top - InGoal;
                var pin = pins.FirstOrDefault(p => (ToField(p.transform.position) - goal.position).magnitude < 0.5f
                    && Mathf.Abs(HeightOf(p.transform.position) - bottom - PinLength / 2f) < 0.3f);
                if (pin == null) continue;
                HeldStack.Hold(pins.Select(p => p.body).Concat(cups.Select(c => c.body))
                    .Where(b => b != null && (ToField(b.position) - goal.position).magnitude < 0.5f).ToList());
                foreach (var shape in colliders.GetComponentsInChildren<MeshCollider>()) {
                    var b = shape.bounds;
                    if (b.size.x > 20f || b.size.z > 20f || (ToField(b.center) - goal.position).magnitude > 3f) continue;
                    foreach (var c in pin.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, shape);
                }
                var seat = new GameObject("Goal Seat") { layer = Sandbox.FieldLayer }.transform;
                seat.SetParent(root, false);
                seat.SetPositionAndRotation(ToWorld(goal.position, bottom), transform.rotation);
                void Box(Vector3 center, Quaternion turn, Vector3 size) {
                    var go = new GameObject("Seat") { layer = Sandbox.FieldLayer };
                    go.transform.SetParent(seat, false);
                    go.transform.SetLocalPositionAndRotation(center, turn);
                    var box = go.AddComponent<BoxCollider>();
                    box.size = size;
                    box.sharedMaterial = ElementShapes.Plastic;
                }
                Box(Vector3.down * 0.25f, Quaternion.identity, new Vector3(3f, 0.5f, 3f));
                foreach (var (low, high) in new[] { (0.1f, 0.6f), (InGoal - 0.6f, InGoal - 0.1f) }) {
                    // (from the end up; the hull widens upward, so its size at the ring's top clears the whole ring)
                    var inside = profile(high) + 0.03f;
                    const int Around = 12;
                    for (var i = 0; i < Around; i++) {
                        var turn = Quaternion.Euler(0f, i * 360f / Around, 0f);
                        Box(turn * Vector3.forward * (inside + 0.15f) + Vector3.up * (low + high) / 2f, turn, new Vector3(inside * 0.62f, high - low, 0.3f));
                    }
                }
            }
        }

        // The radius of a Pin half's hull this far from its end (the half runs along its +Z from the Pin's middle).
        private System.Func<float, float> PinHull() {
            if (pinHalf == null) return null;
            var length = pinHalf.bounds.max.z;
            var outer = new Dictionary<int, float>();
            foreach (var v in pinHalf.vertices) {
                var k = Mathf.RoundToInt((length - v.z) * 16f);
                var r = new Vector2(v.x, v.y).magnitude;
                if (!outer.TryGetValue(k, out var had) || r > had) outer[k] = r;
            }
            var points = outer.Select(p => new Vector2(p.Key / 16f, p.Value)).ToList();
            return at => {
                var best = 0f;
                foreach (var a in points)
                    foreach (var b in points)
                        if (a.x <= at && b.x >= at) best = Mathf.Max(best, b.x - a.x < 1e-4f ? Mathf.Max(a.y, b.y) : Mathf.Lerp(a.y, b.y, (at - a.x) / (b.x - a.x)));
                return best;
            };
        }

        /// <summary>What to call a Goal: its color and where it stands (Pinnacle has them on both sides of the field's
        /// middle, Override one of each kind to a Quadrant).</summary>
        public string GoalName(Goal goal) {
            if (goal.Midfield) return "Center goal";
            var kind = !goal.alliance ? "Neutral goal" : goal.name.Contains("_Red") ? "Red goal" : "Blue goal";
            return kind + ", " + (Pinnacle ? goal.position.y > 0f ? "far" : "near" : goal.quadrant.ToString().ToLowerInvariant());
        }
    }

    // V2 (build 206, #34): the pieces stacked on a Goal (the build's field's, or a placed one) stand still until anything but each other
    // touches one of them; then they're all live.
    public class HeldStack : MonoBehaviour {
        private List<Rigidbody> stack;

        public static void Hold(List<Rigidbody> pieces) {
            if (pieces.Count < 2) return;
            foreach (var body in pieces) {
                body.isKinematic = true;
                body.gameObject.AddComponent<HeldStack>().stack = pieces;
            }
        }

        private void OnCollisionEnter(Collision collision) {
            if (stack == null || collision.body == null || collision.body is Rigidbody other && stack.Contains(other)) return;
            foreach (var body in stack) {
                if (body == null) continue;
                body.isKinematic = false;
                body.WakeUp();
                if (body.TryGetComponent(out HeldStack held)) {
                    held.stack = null;
                    Destroy(held);
                }
            }
        }
    }
}
