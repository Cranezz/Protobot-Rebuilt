using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Game {
    // V2 (build 141, issue #11): High Stakes scoring (game manual v4.0 SC2-SC9, Robot Skills RSC4-RSC7), read from where the
    // pieces are when the run ends.
    // - A Ring is Scored on a stake when part of the stake is inside the volume within the Ring's inner edge (SC3). Each
    //   stake holds a number (Mobile Goal and Neutral Wall Stake 6, Alliance Wall Stake 2, High Stake 1): past that, the
    //   highest Rings don't count. The Top Ring (furthest from the stake's base) is worth 3, others 1.
    // - Match: an Alliance Wall Stake only scores its own color; a Ring on the High Stake is 6 (3 + 3); Mobile Goals Placed
    //   in a Positive Corner (audience side) double their Rings, in a Negative Corner they're worth nothing and the same
    //   points come off that Alliance's other Rings (not below 0); climb Level 1/2/3 = 3/6/12 (+2 when the Alliance has
    //   the High Stake Ring).
    // - Skills: red Rings score; a blue Ring only as a Top Ring over red Rings, once every red Ring is scored; a red Ring
    //   above a blue one is worth nothing and any Ring worth nothing takes the stake's Top Ring points away; each Mobile
    //   Goal Placed in a Corner is 5 (no corner modifiers); climb 3/6/12; a Ring on the High Stake 6.
    public static class HighStakesScoring {
        public const int Ring = 1, TopRing = 3, HighStakeRing = 6, CornerGoal = 5;
        public static readonly int[] Climb = { 0, 3, 6, 12 };
        private const int SkillsRed = 24;

        private class StakeNow {
            public string name;
            public GameField.StakeKind kind;
            public PieceColor alliance;
            public Vector3 foot, tip;
            public MobileGoal goal;
            public int corner;   // a Mobile Goal Placed in a corner: +1 Positive, -1 Negative, 0 none
            public int Capacity => kind == GameField.StakeKind.High ? 1 : kind == GameField.StakeKind.Alliance ? 2 : 6;
            public readonly List<Ring> rings = new();
        }

        /// <summary>Whether part of the stake from foot to tip is inside the Ring's hole volume.</summary>
        public static bool OnStake(Ring ring, Vector3 foot, Vector3 tip) {
            var c = ring.Center;
            var n = ring.Axis;
            for (var i = 0; i <= 40; i++) {
                var p = Vector3.Lerp(foot, tip, i / 40f);
                var d = p - c;
                var along = Vector3.Dot(d, n);
                if (Mathf.Abs(along) > HighStakesShapes.TubeRadius) continue;
                if ((d - along * n).magnitude <= HighStakesShapes.HoleRadius) return true;
            }
            return false;
        }

        // A Mobile Goal is Placed in a Corner (SC5): its base on the floor, its top above the perimeter, its base into the
        // corner's triangle. The corner it's furthest into (or 0).
        private static (int corner, float depth) CornerOf(GameField field, MobileGoal goal) {
            if (field.HeightOf(goal.Top) < GameField.PerimeterTop) return (0, 0f);
            float lowest = float.MaxValue, deepest = float.MaxValue;
            var cornerSign = Vector2.zero;
            foreach (var c in goal.baseColliders) {
                var mc = c as MeshCollider;
                if (mc == null || mc.sharedMesh == null) continue;
                var m = mc.transform.localToWorldMatrix;
                foreach (var v in mc.sharedMesh.vertices) {
                    var w = m.MultiplyPoint3x4(v);
                    lowest = Mathf.Min(lowest, field.HeightOf(w));
                    var p = field.ToField(w);
                    var into = (GameField.Half - Mathf.Abs(p.x)) + (GameField.Half - Mathf.Abs(p.y));
                    if (into < deepest) {
                        deepest = into;
                        cornerSign = new Vector2(Mathf.Sign(p.x), Mathf.Sign(p.y));
                    }
                }
            }
            if (lowest > 0.5f || deepest > GameField.CornerLeg) return (0, 0f);
            return (cornerSign.y < 0f ? 1 : -1, deepest);   // audience side (-Y) = Positive
        }

        /// <summary>The score. climbRed/climbBlue: each Alliance's climbing robot's level (0-3). mineRed: whose total.</summary>
        public static SkillsScore Evaluate(GameField field, IList<Ring> rings, IList<MobileGoal> goals, bool match, int climbRed, int climbBlue,
                                           Vector3 robotPoint, bool mineRed) {
            var score = new SkillsScore { match = match };
            var all = new List<StakeNow>();
            foreach (var s in field.stakes)
                all.Add(new StakeNow {
                    name = GameField.StakeName(s.kind, s.alliance, s.position), kind = s.kind, alliance = s.alliance,
                    foot = field.ToWorld(s.position, s.bottom), tip = field.ToWorld(s.position, s.top),
                });
            // Corners: one Mobile Goal each, the one furthest in.
            var placed = new Dictionary<MobileGoal, int>();
            var byCorner = new Dictionary<(int, int), (MobileGoal goal, float depth)>();
            foreach (var g in goals) {
                if (g == null) continue;
                var (corner, depth) = CornerOf(field, g);
                if (corner == 0) continue;
                var p = field.ToField(g.Base);
                var key = ((int)Mathf.Sign(p.x), corner);
                if (!byCorner.TryGetValue(key, out var held) || depth < held.depth) byCorner[key] = (g, depth);
            }
            foreach (var kv in byCorner) placed[kv.Value.goal] = kv.Key.Item2;
            foreach (var g in goals)
                if (g != null) all.Add(new StakeNow { name = "Mobile Goal", kind = GameField.StakeKind.Mobile, foot = g.Base, tip = g.Top, goal = g, corner = placed.TryGetValue(g, out var c) ? c : 0 });

            // Each Ring on the stake it's on (one only), in order from the base.
            foreach (var ring in rings) {
                if (ring == null) continue;
                var stake = all.FirstOrDefault(s => OnStake(ring, s.foot, s.tip));
                stake?.rings.Add(ring);
            }
            foreach (var s in all) {
                var axis = (s.tip - s.foot).normalized;
                s.rings.Sort((a, b) => Vector3.Dot(a.Center - s.foot, axis).CompareTo(Vector3.Dot(b.Center - s.foot, axis)));
                if (s.rings.Count > s.Capacity) s.rings.RemoveRange(s.Capacity, s.rings.Count - s.Capacity);
            }

            if (match) Match(field, all, score, climbRed, climbBlue, robotPoint, mineRed);
            else Skills(field, all, score, climbRed, robotPoint);
            return score;
        }

        private static ScoredItem Item(Ring ring, int points, string kind, string where) =>
            new() { point = ring.Center, points = points, kind = kind, where = where, piece = ring };

        private static void Skills(GameField field, List<StakeNow> all, SkillsScore score, int climb, Vector3 robotPoint) {
            // First pass: which red Rings are scored with a value (not above a blue Ring).
            var redValued = 0;
            foreach (var s in all) {
                var blueBelow = false;
                foreach (var r in s.rings) {
                    if (r.color == PieceColor.Blue) blueBelow = true;
                    else if (!blueBelow) redValued++;
                }
            }
            var everyRed = redValued >= SkillsRed;
            foreach (var s in all) {
                if (s.rings.Count == 0) continue;
                var values = new int[s.rings.Count];
                var valueless = false;
                var blueBelow = false;
                for (var i = 0; i < s.rings.Count; i++) {
                    var r = s.rings[i];
                    var top = i == s.rings.Count - 1;
                    if (r.color == PieceColor.Red) {
                        if (blueBelow) { valueless = true; continue; }
                        values[i] = Ring;
                    }
                    else {
                        blueBelow = true;
                        if (top && everyRed && i > 0) values[i] = Ring;
                        else valueless = true;
                    }
                }
                var last = s.rings.Count - 1;
                if (!valueless && values[last] > 0) values[last] = TopRing;
                if (s.kind == GameField.StakeKind.High && values[0] > 0) values[0] = HighStakeRing;
                for (var i = 0; i < s.rings.Count; i++) {
                    if (values[i] == 0) continue;
                    var kind = s.kind == GameField.StakeKind.High ? "High Stake Ring" : i == last ? "Top Rings" : "Rings on stakes";
                    score.items.Add(Item(s.rings[i], values[i], kind, s.name));
                    score.total += values[i];
                    if (s.rings[i].color == PieceColor.Red) score.scoredRedBlueHalves++;
                }
                if (valueless) score.details.Add($"{s.name}: a Ring worth nothing takes its Top Ring points away");
            }
            foreach (var s in all.Where(s => s.goal != null && s.corner != 0)) {
                score.items.Add(new ScoredItem { point = s.tip, points = CornerGoal, kind = "Mobile Goals in corners", where = "Corners" });
                score.total += CornerGoal;
                score.placedCups++;
            }
            if (climb > 0) {
                score.items.Add(new ScoredItem { point = robotPoint, points = Climb[climb], kind = "Climb (Level " + climb + ")", where = "Ladder" });
                score.total += Climb[climb];
            }
            score.redBlue = score.total;
            score.details.Add($"{score.scoredRedBlueHalves} red Rings scored" + (everyRed ? " (all of them: blue Top Rings count)" : ""));
            if (climb > 0) score.details.Add("Climbed to Level " + climb);
        }

        private static void Match(GameField field, List<StakeNow> all, SkillsScore score, int climbRed, int climbBlue, Vector3 robotPoint, bool mineRed) {
            var items = new Dictionary<PieceColor, List<ScoredItem>> { [PieceColor.Red] = new(), [PieceColor.Blue] = new() };
            var negative = new Dictionary<PieceColor, int> { [PieceColor.Red] = 0, [PieceColor.Blue] = 0 };
            var highStake = new HashSet<PieceColor>();
            foreach (var s in all) {
                foreach (var color in new[] { PieceColor.Red, PieceColor.Blue }) {
                    if (s.kind == GameField.StakeKind.Alliance && s.alliance != color) continue;
                    var mine = s.rings.Where(r => r.color == color).ToList();
                    if (mine.Count == 0) continue;
                    var topRing = s.rings[s.rings.Count - 1];
                    foreach (var r in mine) {
                        var value = s.kind == GameField.StakeKind.High ? HighStakeRing : r == topRing ? TopRing : Ring;
                        if (s.kind == GameField.StakeKind.High) highStake.Add(color);
                        if (s.corner > 0) value *= 2;
                        if (s.corner < 0) {
                            negative[color] += value;
                            continue;
                        }
                        var kind = s.kind == GameField.StakeKind.High ? "High Stake Ring" : r == topRing ? "Top Rings" : "Rings on stakes";
                        if (s.corner > 0) kind += " (Positive Corner, doubled)";
                        items[color].Add(Item(r, value, kind, s.name));
                    }
                }
            }
            var climbs = new Dictionary<PieceColor, int> { [PieceColor.Red] = climbRed, [PieceColor.Blue] = climbBlue };
            var totals = new Dictionary<PieceColor, int>();
            foreach (var color in new[] { PieceColor.Red, PieceColor.Blue }) {
                // A Negative Corner's points come off the Alliance's other Ring points (not below 0).
                var take = negative[color];
                var list = items[color];
                for (var i = list.Count - 1; i >= 0 && take > 0; i--) {
                    var off = Mathf.Min(take, list[i].points);
                    list[i].points -= off;
                    take -= off;
                    if (list[i].points == 0) list.RemoveAt(i);
                }
                if (climbs[color] > 0) {
                    var points = Climb[climbs[color]] + (highStake.Contains(color) ? 2 : 0);
                    list.Add(new ScoredItem { point = robotPoint, points = points, kind = "Climb (Level " + climbs[color] + ")", where = "Ladder" });
                }
                totals[color] = list.Sum(i => i.points);
            }
            score.red = totals[PieceColor.Red];
            score.blue = totals[PieceColor.Blue];
            var me = mineRed ? PieceColor.Red : PieceColor.Blue;
            score.items.AddRange(items[me]);
            score.total = totals[me];
            if (negative[me] > 0) score.details.Add($"A Mobile Goal in a Negative Corner took {negative[me]} points off");
            if (all.Any(s => s.corner > 0)) score.details.Add("Positive Corner: its Mobile Goal's Rings count double");
            if (climbs[me] > 0) score.details.Add("Climbed to Level " + climbs[me]);
        }
    }
}
