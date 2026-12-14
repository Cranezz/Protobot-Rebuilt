using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using Protobot.Motion;
using UnityEngine;

namespace Protobot.Game {
    // V2 (build 141, issue #11): High Stakes (V5RC 2024-25) in the game mode. What differs from Override:
    // - The start (SG1, SG2, SG5): the robot touches or breaks the plane of its Alliance's Starting Line (the white tape
    //   parallel to its Alliance Station, its ladder-side edge |X| = 57.5"), inside the field, not touching a Ring or a
    //   Mobile Goal (its Preload aside: one Ring of its color touching it). It needn't touch the wall: Slide moves it
    //   along the line and FromWall away from the wall, both in its Quadrant's frame (red: Left, blue: Right).
    // - No Match Loads or Loaders. Skills (RSC3): the red start, one red Preload. Climbing: the robot touching the Ladder
    //   and not the tiles; its lowest point above 0 / 18" / 32" = Level 1 / 2 / 3.
    public partial class SkillsGame {
        private List<Ring> rings = new();
        private List<MobileGoal> mobileGoals = new();
        public List<Ring> Rings => rings;
        public List<MobileGoal> MobileGoals => mobileGoals;

        private bool HighStakes => field != null && field.HighStakes;

        /// <summary>The Preload's name ("red ring", "red/yellow pin").</summary>
        public string PreloadName => HighStakes ? (Red ? "red ring" : "blue ring") : LoadName(PreloadColors);

        private GameObject PreloadStock => HighStakes ? field.StockRing(Red) : field.StockPin(PreloadColors);

        // ------------------------------------------------------------------ the start

        /// <summary>How far the back of the robot's footprint is from its Alliance's wall (inches).</summary>
        public float FromWall {
            get {
                var c = ToLeft(StartQuadrant, new Vector2(x, y));
                return c.x + Offsets(HeadingOf(ToLeft(StartQuadrant, Dir(heading))), depth, width).Min(o => o.x) + GameField.Half;
            }
        }

        public void SetFromWall(float inches) {
            var q = StartQuadrant;
            var c = ToLeft(q, new Vector2(x, y));
            c.x = -GameField.Half + inches - Offsets(HeadingOf(ToLeft(q, Dir(heading))), depth, width).Min(o => o.x);
            var p = FromLeft(q, c);
            x = p.x;
            y = p.y;
            if (Pinnacle) SnapInside();   // V2 (build 188): Pinnacle uses this row too
            else SnapToLine();
            Apply();
        }

        /// <summary>Keeps the footprint across its Starting Line and inside the field (SnapToWall's High Stakes rule).</summary>
        private void SnapToLine() {
            var q = StartQuadrant;
            var c = ToLeft(q, new Vector2(x, y));
            var offsets = Offsets(HeadingOf(ToLeft(q, Dir(heading))), depth, width);
            float minX = offsets.Min(o => o.x), maxX = offsets.Max(o => o.x), minY = offsets.Min(o => o.y), maxY = offsets.Max(o => o.y);
            var lo = Mathf.Max(-GameField.StartLine - maxX, -GameField.Half + 0.02f - minX);
            var hi = -GameField.StartLine - minX;
            if (lo <= hi) c.x = Mathf.Clamp(c.x, lo, hi);
            c.y = Mathf.Clamp(c.y, -GameField.Half + 0.02f - minY, GameField.Half - 0.02f - maxY);
            var p = FromLeft(q, c);
            x = p.x;
            y = p.y;
        }

        private void HighStakesDefaultStart() {
            var q = StartQuadrant;
            heading = HeadingOf(FromLeft(q, Vector2.right));
            var offsets = Offsets(90f, depth, width);
            var p = FromLeft(q, new Vector2(-GameField.Half + 0.25f - offsets.Min(o => o.x), 0f));
            x = p.x;
            y = p.y;
            var toolAt = FromLeft(q, new Vector2(-GameField.Half + 0.02f, 0f));
            toolX = toolAt.x;
            toolY = toolAt.y;
            toolHeading = heading;
            SnapToLine();
            ClearOfPieces();
            Apply();
        }

        private List<(string rule, bool ok)> HighStakesChecks() {
            var list = new List<(string, bool)>();
            const float Slack = 0.02f;
            list.Add(($"Fits in 18\" × 18\" × 18\" ({Number(depth)} × {Number(width)} × {Number(height)})", depth <= 18f + Slack && width <= 18f + Slack && height <= 18f + Slack));
            var corners = Corners();
            var local = corners.Select(p => ToLeft(StartQuadrant, p)).ToList();
            list.Add(($"Touching or crossing the {(Red ? "red" : "blue")} Starting Line",
                local.Min(p => p.x) <= -GameField.StartLine + Slack && local.Max(p => p.x) >= -GameField.StartLine - Slack));
            list.Add(("Inside the field", corners.All(p => Mathf.Abs(p.x) <= GameField.Half + Slack && Mathf.Abs(p.y) <= GameField.Half + Slack)));
            var touching = field.PieceSpots().Any(s => Inside(corners, s.at) || EdgeDistance(corners, s.at) < s.reach);
            list.Add(("Not touching a Ring, Mobile Goal or stake", !touching));
            if (preload) list.Add(("Preload touching the robot (within 1/8\")", PreloadTouching(PreloadPose())));
            return list;
        }

        // A Ring lying flat with its middle at `center` (the Preload's model: its hole's axis up).
        private (Vector3, Quaternion) RingPose(Vector3 center) {
            var stock = PreloadStock;
            var mesh = stock != null ? stock.GetComponent<MeshFilter>()?.sharedMesh : null;
            if (mesh == null) return (center, Quaternion.identity);
            var (c, a) = HighStakesShapes.ThinAxis(mesh);
            var rotation = Quaternion.FromToRotation(a, Vector3.up);
            return (center - rotation * c, rotation);
        }

        private (Vector3, Quaternion) RingSpot(Vector3 center, Vector3 f, Vector3 side) {
            if (preloadSpot == PreloadSpot.Top) return RingPose(center + Vector3.up * (height + HighStakesShapes.TubeRadius + 0.05f));
            var (dir, reach) = preloadSpot switch {
                PreloadSpot.Back => (-f, depth / 2f), PreloadSpot.Left => (-side, width / 2f), PreloadSpot.Right => (side, width / 2f), _ => (f, depth / 2f),
            };
            return RingPose(center + dir * (reach + 3.6f) + Vector3.up * (HighStakesShapes.TubeRadius + 0.02f));
        }

        // ------------------------------------------------------------------ the run

        private void MakeHighStakesPieces(Transform root) {
            (rings, mobileGoals) = field.MakeHighStakesPieces(root);
            if (preload && !online) {
                var stock = PreloadStock;
                if (stock != null) {
                    var (p, r) = PreloadPose();
                    rings.Add(field.MakeRing(stock.transform, root, p, r, false));
                }
            }
        }

        private bool HighStakesStill() {
            foreach (var r in rings) if (r != null && r.body != null && !r.body.IsSleeping() && r.body.linearVelocity.magnitude > 0.5f) return false;
            foreach (var g in mobileGoals) if (g != null && g.body != null && !g.body.IsSleeping() && g.body.linearVelocity.magnitude > 0.5f) return false;
            return true;
        }

        private List<Collider> RobotColliders() {
            if (Sandbox.Instance == null || Sandbox.Instance.Root == null) return new List<Collider>();
            return Sandbox.Instance.Root.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger && c.gameObject.layer == Sandbox.Layer).ToList();
        }

        /// <summary>The robot's climb (SC7): touching the Ladder, off the tiles; its lowest point above 0 / 18" / 32".</summary>
        public int ClimbLevel() {
            var colliders = RobotColliders();
            if (colliders.Count == 0 || field == null) return 0;
            var lowest = colliders.Min(c => field.HeightOf(c.bounds.min));
            if (lowest < 0.3f) return 0;
            var ladder = new HashSet<Collider>(field.Ladder);
            var hits = new Collider[16];
            var touching = false;
            foreach (var c in colliders) {
                var count = Physics.OverlapBoxNonAlloc(c.bounds.center, c.bounds.extents + Vector3.one * 0.15f, hits, Quaternion.identity, 1 << Sandbox.FieldLayer, QueryTriggerInteraction.Ignore);
                for (var i = 0; i < count && !touching; i++) touching = ladder.Contains(hits[i]);
                if (touching) break;
            }
            if (!touching) return 0;
            return lowest > 32f ? 3 : lowest > 18f ? 2 : 1;
        }

        private Vector3 RobotTop() {
            var colliders = RobotColliders();
            if (colliders.Count == 0) return field.ToWorld(new Vector2(x, y), height);
            var b = colliders[0].bounds;
            foreach (var c in colliders) b.Encapsulate(c.bounds);
            return b.center + Vector3.up * b.extents.y;
        }

        private SkillsScore EvaluateHighStakes() {
            var climb = state == State.Setup ? 0 : ClimbLevel();
            return HighStakesScoring.Evaluate(field, rings.Where(r => r != null).ToList(), mobileGoals.Where(g => g != null).ToList(),
                mode == Mode.Match, Red ? climb : 0, Red ? 0 : climb, RobotTop(), Red);
        }

        // ------------------------------------------------------------------ setup view

        private void DrawHighStakesSetup() {
            foreach (var red in new[] { true, false }) {
                var lineX = red ? -GameField.StartLine : GameField.StartLine;
                var color = red ? new Color(0.95f, 0.3f, 0.3f, red == Red ? 0.9f : 0.3f) : new Color(0.3f, 0.58f, 1f, red == Red ? 0.9f : 0.3f);
                if (red == Red) Dashed(new Vector2(lineX, -GameField.Half), new Vector2(lineX, GameField.Half), color, 0.12f, 2.5f);
                else Overlay.Line(field.ToWorld(new Vector2(lineX, -GameField.Half), 0.1f), field.ToWorld(new Vector2(lineX, GameField.Half), 0.1f), color, 1.5f);
            }
            if (Overlay.ToScreen(field.ToWorld(new Vector2(Red ? -GameField.StartLine : GameField.StartLine, -GameField.Half + 6f), 0.2f), out var at))
                Overlay.Text(at + new Vector2(0f, 18f), (Red ? "Red" : "Blue") + " Starting Line", Red ? new Color(0.95f, 0.45f, 0.45f) : new Color(0.45f, 0.65f, 1f));
        }
    }
}
