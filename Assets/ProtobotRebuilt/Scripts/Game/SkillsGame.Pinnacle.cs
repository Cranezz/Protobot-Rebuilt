using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using Protobot.Motion;
using UnityEngine;

namespace Protobot.Game {
    // V2 (build 188): RECF's Pinnacle (2026-27) in the game mode (GameField.Pinnacle lays out the field, PinnacleScoring
    // scores it). What differs from Override:
    // - The start: the robot touches one of its Alliance's Loaders (red: the two on the red wall), inside the field, not
    //   touching a Pin or Cup; it needn't touch the wall (Slide and FromWall move it in its Alliance's frame, as High
    //   Stakes). The default: its back against the Loader nearer the far wall, as far toward that wall as fits.
    // - Solo Driving / Solo Coding (this app's Driving / Programming Skills): one minute from the red Loader, the red
    //   driver box's Match Loads (20 Cups, 10 red/yellow, 2 blue/yellow and 7 yellow/yellow Pins); nothing scores until the
    //   robot has left its Loader. A match: the same Match Loads in its Alliance's colors, 21 for a robot touching its
    //   Alliance's Loader at the end. Runs aren't posted (the leaderboards are VEX's Override).
    public partial class SkillsGame {
        private bool Pinnacle => field != null && field.Pinnacle;

        private bool pinnacleLeftLoader;   // this run: the robot has been off its Loaders

        private const float LoaderY = 58.8f;   // the Loaders' middles along their wall (field frame, ±)

        // The Alliance's Loaders' outlines (field frame).
        private IEnumerable<Rect> OwnLoaders => field.loaderBoxes.Where(l => l.red == Red).Select(l => l.box);

        /// <summary>Keeps the robot's footprint inside the field (Pinnacle's SnapToWall: it needn't touch the wall).</summary>
        private void SnapInside() {
            var offsets = Offsets(heading, depth, width);
            x = Mathf.Clamp(x, -GameField.Half + 0.02f - offsets.Min(o => o.x), GameField.Half - 0.02f - offsets.Max(o => o.x));
            y = Mathf.Clamp(y, -GameField.Half + 0.02f - offsets.Min(o => o.y), GameField.Half - 0.02f - offsets.Max(o => o.y));
        }

        private void PinnacleDefaultStart() {
            var q = StartQuadrant;
            heading = HeadingOf(FromLeft(q, Vector2.right));
            var offsets = Offsets(90f, depth, width);   // (in the Left frame, facing +x)
            // the Loader nearer the far wall, its front face in the Left frame
            var loaderAt = FromLeft(q, new Vector2(-GameField.Half, LoaderY));
            var box = OwnLoaders.OrderBy(b => (b.center - loaderAt).sqrMagnitude).FirstOrDefault();
            var front = box.width > 0f
                ? new[] { box.min, box.max, new Vector2(box.xMin, box.yMax), new Vector2(box.xMax, box.yMin) }.Max(p => ToLeft(q, p).x)
                : -GameField.Half + 3.7f;
            var c = new Vector2(front + 0.02f - offsets.Min(o => o.x), GameField.Half - 0.02f - offsets.Max(o => o.y));
            var p0 = FromLeft(q, c);
            x = p0.x;
            y = p0.y;
            var toolAt = FromLeft(q, new Vector2(-GameField.Half + 0.02f, 0f));
            toolX = toolAt.x;
            toolY = toolAt.y;
            toolHeading = heading;
            SnapInside();
            Apply();
        }

        private static Vector2[] BoxCorners(Rect b) => new[] { new Vector2(b.xMin, b.yMin), new Vector2(b.xMax, b.yMin), new Vector2(b.xMax, b.yMax), new Vector2(b.xMin, b.yMax) };

        // How far the nearer Loader's front face is from the wall (Left frame), for the robot where it is.
        private float LoaderFront() {
            var q = StartQuadrant;
            var here = new Vector2(x, y);
            var box = OwnLoaders.OrderBy(b => (b.center - here).sqrMagnitude).FirstOrDefault();
            if (box.width <= 0f) return 3.7f;
            return BoxCorners(box).Max(p => ToLeft(q, p).x) + GameField.Half;
        }

        /// <summary>Pinnacle's KeepLegal: the nearest place along the wall where the robot, against the front of a Loader
        /// (as it's turned now), starts legally; false when there's none (then it's put against the Loader where it was).</summary>
        private bool PinnacleKeepLegal() {
            if (Legal) return true;
            var (keepX, keepY) = (x, y);
            var from = Slide;
            for (var i = 0; i <= 96; i++) {
                foreach (var sign in i == 0 ? new[] { 1f } : new[] { 1f, -1f }) {
                    MoveAlong(from + sign * i * 0.25f);
                    SetFromWall(LoaderFront() + 0.02f);
                    if (Legal) return true;
                }
            }
            // none at this angle (a turned robot reaches the Pins beside the Loader): against the Loader where it was
            x = keepX;
            y = keepY;
            MoveAlong(from);
            SetFromWall(LoaderFront() + 0.02f);
            return false;
        }

        /// <summary>To the other Loader on the Alliance's wall (the same way round).</summary>
        public void OtherLoader() {
            var fromWall = FromWall;
            MoveAlong(-Slide);
            SetFromWall(fromWall);
            PinnacleKeepLegal();
        }

        // Whether the footprint (corners) comes within `gap` of a box.
        private static bool Touches(Vector2[] corners, Rect box, float gap) {
            var center = box.center;
            var half = box.size / 2f + Vector2.one * gap;
            var square = new[] { center + new Vector2(-half.x, -half.y), center + new Vector2(half.x, -half.y), center + new Vector2(half.x, half.y), center + new Vector2(-half.x, half.y) };
            var axes = new List<Vector2> { Vector2.right, Vector2.up, (corners[1] - corners[0]).normalized, (corners[2] - corners[1]).normalized };
            foreach (var axis in axes) {
                var (a0, a1) = Project(corners, axis);
                var (b0, b1) = Project(square, axis);
                if (a1 < b0 || b1 < a0) return false;
            }
            return true;
        }

        private List<(string rule, bool ok)> PinnacleChecks() {
            var list = new List<(string, bool)>();
            const float Slack = 0.02f;
            list.Add(($"Fits in 18\" × 18\" × 18\" ({Number(depth)} × {Number(width)} × {Number(height)})", depth <= 18f + Slack && width <= 18f + Slack && height <= 18f + Slack));
            var corners = Corners();
            list.Add(($"Touching one of your {(Red ? "red" : "blue")} Loaders", OwnLoaders.Any(b => Touches(corners, b, 0.1f))));
            list.Add(("Not inside a Loader", field.loaderBoxes.All(l => Overlap(corners, BoxCorners(l.box)) <= 0.1f)));
            list.Add(("Inside the field", corners.All(p => Mathf.Abs(p.x) <= GameField.Half + Slack && Mathf.Abs(p.y) <= GameField.Half + Slack)));
            var touching = field.PieceSpots().Any(s => Inside(corners, s.at) || EdgeDistance(corners, s.at) < s.reach * 0.8f);
            list.Add(("Not touching a Pin or Cup", !touching));
            if (preload) list.Add(("Preload touching the robot (within 1/8\")", PreloadTouching(PreloadPose())));
            return list;
        }

        // The Match Loads in the Alliance's driver box (the manual's field figure): Cups, Pins of its color with yellow,
        // two of the other color with yellow, yellow/yellow.
        private void PinnacleMatchLoads() {
            matchLoads[Red ? "Red-Neutral" : "Blue-Neutral"] = 10;
            matchLoads[Red ? "Blue-Neutral" : "Red-Neutral"] = 2;
            matchLoads["Neutral-Neutral"] = 7;
            matchLoads["Cup"] = 20;
        }

        // Whether the robot (its simulated colliders) touches one of an Alliance's Loaders (their zones: the drawn Loaders).
        private bool RobotTouchesLoader(bool red) {
            var colliders = RobotColliders();
            if (colliders.Count == 0 || field == null) return false;
            foreach (var zone in field.LoaderZones(red)) {
                var b = zone.bounds;
                foreach (var c in colliders) {
                    if (!c.bounds.Intersects(b)) continue;
                    if (Physics.ComputePenetration(c, c.transform.position, c.transform.rotation, zone, zone.transform.position, zone.transform.rotation, out _, out _)) return true;
                }
            }
            return false;
        }

        private SkillsScore EvaluatePinnacle() {
            var running = state == State.Running || state == State.Ending || state == State.Results;
            var onLoader = running && Sandbox.Running && RobotTouchesLoader(Red);
            if (state == State.Running && Sandbox.Running && !onLoader) pinnacleLeftLoader = true;
            var match = mode == Mode.Match;
            var parked = match && onLoader && state != State.Running ? 1 : 0;   // (at the end: while it runs, it isn't parked yet)
            return PinnacleScoring.Evaluate(field, pins.Where(p => p != null).ToList(), cups.Where(c => c != null).ToList(), toggles.Where(t => t != null).ToList(),
                match, pinnacleLeftLoader, Red ? parked : 0, Red ? 0 : parked, Red, RobotColliders().Select(c => c.bounds.center).DefaultIfEmpty(Vector3.zero).First());
        }

        // ------------------------------------------------------------------ setup view

        private void DrawPinnacleSetup() {
            var color = Red ? new Color(0.95f, 0.3f, 0.3f, 0.95f) : new Color(0.3f, 0.58f, 1f, 0.95f);
            foreach (var box in OwnLoaders) {
                var b = new Rect(box.position - Vector2.one * 0.5f, box.size + Vector2.one);
                var c = new[] { new Vector2(b.xMin, b.yMin), new Vector2(b.xMax, b.yMin), new Vector2(b.xMax, b.yMax), new Vector2(b.xMin, b.yMax) };
                for (var i = 0; i < 4; i++) Dashed(c[i], c[(i + 1) % 4], color, 0.12f, 1.2f);
            }
            var label = OwnLoaders.OrderBy(b => (b.center - new Vector2(x, y)).sqrMagnitude).FirstOrDefault();
            if (label.width > 0f && Overlay.ToScreen(field.ToWorld(label.center, 16f), out var at))
                Overlay.Text(at + new Vector2(0f, -18f), "Touch a " + (Red ? "red" : "blue") + " Loader", Red ? new Color(0.95f, 0.45f, 0.45f) : new Color(0.45f, 0.65f, 1f));
        }
    }
}
