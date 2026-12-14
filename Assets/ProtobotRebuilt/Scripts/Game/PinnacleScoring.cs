using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Game {
    // V2 (build 188): RECF Pinnacle's scoring (games.recf.org, 2026-27), read from where the pieces end up. Stacks are
    // Override's (OverrideScoring.Stacks: a Pin nested in a Goal, Cups on Placed Pins, Pins in Placed Cups; a half inside
    // the Goal or a Cup's opaque half isn't visible). Each Goal's zone has a Roller (Override's Toggle on that wall): the
    // red Alliance Goals the red wall's, the blue ones the blue wall's, each neutral Goal the wall it's nearer.
    // - Solo runs: each Cup on a Goal 1; a visible red half on a red or neutral Goal 5, a blue half on a blue or neutral
    //   Goal 5; a yellow half 5 on a red or neutral Goal whose Roller shows red, or on a blue Goal whose Roller shows blue;
    //   any half on the center Goal 10. Nothing scores until the robot has left the Loader it started on.
    // - Matches: on an Alliance Goal its Alliance's halves 5, its Cups 1 and its yellow halves 5 when the Roller shows its
    //   color; on a neutral Goal each Alliance's halves 7, and its Cups (1) and yellow halves (7) for the Alliance its
    //   Roller shows; on the center Goal each Alliance's halves 10, and its Cups (1) and yellow halves (10) for the
    //   Alliance with more of its own halves showing there; a robot touching its Alliance's Loader at the end 21.
    public static class PinnacleScoring {
        public const int Cup = 1, Half = 5, NeutralHalf = 7, CenterHalf = 10, Parked = 21;

        public static SkillsScore Evaluate(GameField field, IList<Pin> pins, IList<Cup> cups, IList<Toggle> rollers, bool match,
                                           bool leftLoader, int redParked, int blueParked, bool mineRed, Vector3 robotAt = default) {
            var score = new SkillsScore { match = match };
            var (placedPins, placedCups) = OverrideScoring.Stacks(field, pins, cups);
            score.placedPins = placedPins.Count;
            score.placedCups = placedCups.Count;
            if (!match && !leftLoader) {
                score.details.Add("Leave the Loader to score");
                return score;
            }
            PieceColor Roller(GameField.Goal goal) => rollers.FirstOrDefault(r => r != null && r.quadrant == goal.quadrant)?.SetColor ?? PieceColor.Yellow;
            PieceColor GoalColor(GameField.Goal goal) => !goal.alliance ? PieceColor.Yellow : goal.position.x < 0f ? PieceColor.Red : PieceColor.Blue;
            string Where(GameField.Goal goal) => goal.Midfield ? "Center Goal" : goal.alliance ? (goal.position.x < 0f ? "Red" : "Blue") + " Goal" : "Neutral Goal";

            // every visible half on a Goal, and every Cup on one
            var halves = new List<(Pin pin, int half, PieceColor color, GameField.Goal goal, Vector3 middle)>();
            foreach (var (pin, stack) in placedPins) {
                OverrideScoring.Ends(pin, out var low, out var high);
                foreach (var (half, hidden) in new[] { (low, stack.lowerHidden), (high, stack.upperHidden) })
                    if (!hidden) halves.Add((pin, half, pin.ColorOf(half), stack.goal, Vector3.Lerp(pin.transform.position, pin.End(half), 0.5f)));
            }

            void Add(bool forRed, int points, Vector3 at, string kind, string where, Pin pin = null) {
                if (forRed) score.red += points;
                else score.blue += points;
                if (match && forRed != mineRed) return;
                score.items.Add(new ScoredItem { point = at, points = points, kind = kind, where = where, pin = pin });
                if (kind.StartsWith("Yellow")) { score.scoredYellowHalves++; score.yellow += points; }
                else if (kind.EndsWith("pin halves")) { score.scoredRedBlueHalves++; score.redBlue += points; }
            }
            static string Kind(PieceColor c) => c == PieceColor.Yellow ? "Yellow pin halves" : (c == PieceColor.Red ? "Red" : "Blue") + " pin halves";

            if (!match) {
                // solo: everything counts for the one robot (kept as red)
                foreach (var (cup, info) in placedCups) Add(true, Cup, cup.transform.position, "Cups on Goals", Where(info.goal));
                foreach (var (pin, _, color, goal, middle) in halves) {
                    if (color != PieceColor.Red && color != PieceColor.Blue && color != PieceColor.Yellow) continue;
                    if (goal.Midfield) { Add(true, CenterHalf, middle, Kind(color), Where(goal), pin); continue; }
                    var goalColor = GoalColor(goal);
                    var counts = color switch {
                        PieceColor.Red => goalColor != PieceColor.Blue,
                        PieceColor.Blue => goalColor != PieceColor.Red,
                        _ => goalColor == PieceColor.Blue ? Roller(goal) == PieceColor.Blue : Roller(goal) == PieceColor.Red,
                    };
                    if (counts) Add(true, Half, middle, Kind(color), Where(goal), pin);
                }
                score.total = score.red;
                score.blue = 0;
                score.match = false;
                Details(score, false, mineRed, 0);
                return score;
            }

            // a match
            foreach (var goal in field.goals) {
                var here = halves.Where(h => h.goal == goal).ToList();
                var cupsHere = placedCups.Where(c => c.Value.goal == goal).Select(c => c.Key).ToList();
                // who gets the Goal's Cups and yellow halves
                PieceColor owner;
                if (goal.Midfield) {
                    var redShown = here.Count(h => h.color == PieceColor.Red);
                    var blueShown = here.Count(h => h.color == PieceColor.Blue);
                    owner = redShown > blueShown ? PieceColor.Red : blueShown > redShown ? PieceColor.Blue : PieceColor.Yellow;
                }
                else if (goal.alliance) owner = Roller(goal) == GoalColor(goal) ? GoalColor(goal) : PieceColor.Yellow;
                else owner = Roller(goal);
                var ownHalf = goal.Midfield ? CenterHalf : goal.alliance ? Half : NeutralHalf;
                foreach (var (pin, _, color, _, middle) in here) {
                    if (color == PieceColor.Red || color == PieceColor.Blue) {
                        if (goal.alliance && color != GoalColor(goal)) continue;   // (the other Alliance's halves score nothing on yours)
                        Add(color == PieceColor.Red, ownHalf, middle, Kind(color), Where(goal), pin);
                    }
                    else if (color == PieceColor.Yellow && (owner == PieceColor.Red || owner == PieceColor.Blue))
                        Add(owner == PieceColor.Red, ownHalf, middle, Kind(color), Where(goal), pin);
                }
                // an Alliance Goal's Cups are its Alliance's
                var cupOwner = goal.alliance ? GoalColor(goal) : owner;
                if (cupOwner == PieceColor.Red || cupOwner == PieceColor.Blue)
                    foreach (var cup in cupsHere) Add(cupOwner == PieceColor.Red, Cup, cup.transform.position, "Cups on Goals", Where(goal));
            }
            score.red += Parked * redParked;
            score.blue += Parked * blueParked;
            var mine = mineRed ? redParked : blueParked;
            score.midfieldPoints = Parked * mine;
            if (mine > 0) {
                var loader = field.loaderBoxes.Where(l => l.red == mineRed).Select(l => l.box.center).OrderBy(c => (field.ToWorld(c) - robotAt).sqrMagnitude).DefaultIfEmpty(Vector2.zero).First();
                score.items.Add(new ScoredItem { point = field.ToWorld(loader, 10f), points = Parked * mine, kind = "Parked at the Loader", where = "Loader" });
            }
            score.total = mineRed ? score.red : score.blue;
            Details(score, true, mineRed, mine);
            return score;
        }

        private static void Details(SkillsScore score, bool match, bool mineRed, int parked) {
            if (match) score.details.Add($"Red {score.red} · Blue {score.blue}");
            var cups = score.items.Count(i => i.kind == "Cups on Goals");
            if (cups > 0) score.details.Add($"Cups on Goals: {cups} × {Cup}");
            if (score.scoredRedBlueHalves > 0) score.details.Add($"{(match ? (mineRed ? "Red" : "Blue") : "Red/blue")} pin halves: {score.scoredRedBlueHalves} = {score.redBlue}");
            if (score.scoredYellowHalves > 0) score.details.Add($"Yellow pin halves: {score.scoredYellowHalves} = {score.yellow}");
            if (parked > 0) score.details.Add($"Parked at your Loader: {parked} × {Parked}");
        }
    }
}
