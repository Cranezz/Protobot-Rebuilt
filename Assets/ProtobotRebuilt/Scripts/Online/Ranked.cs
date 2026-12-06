using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Online {
    /// <summary>
    /// V2 (build 156): ranked match play, built but HIDDEN (<see cref="Enabled"/> is false, and Cloud Code RecordMatch.js
    /// has RANKED_OPEN false): nothing is ranked, shown or sent until both are switched on.
    /// How it works (the owner asked for ranks like the team shooters'): a hidden rating (mmr) and a shown rank of 8 tiers
    /// x 3 divisions (Iron 1 .. Grandmaster 3) then Champion; each division is 100 Rank Points (RP). A win gives about
    /// 20 RP, a loss takes about 20, pulled toward where the rating says the player belongs and scaled by their share of
    /// their alliance's points; 5 placement matches set the first rank; the first loss after a promotion can't drop a
    /// division. The server keeps it (protected Cloud Save "rank": { mmr, points, placed, matches, wins, peak, shield });
    /// this class reads the player's own, names ranks, draws their icons (<see cref="Icon"/>) and puts the icon beside a
    /// player's name (<see cref="Beside"/>, player property <see cref="RankKey"/>).
    /// With so few players there's no queue yet: any online match marked ranked counts, against whoever is in it.
    /// </summary>
    public static class Ranked {
        /// <summary>Off until ranked opens (also RANKED_OPEN in RecordMatch.js).</summary>
        public const bool Enabled = false;
        public const string RankKey = "rank";
        public const int Divisions = 3, DivisionPoints = 100, Placements = 5;

        public static readonly string[] Tiers = { "Iron", "Bronze", "Silver", "Gold", "Platinum", "Diamond", "Master", "Grandmaster", "Champion" };
        public static readonly Color[] TierColors = {
            new Color(0.46f, 0.48f, 0.52f), new Color(0.74f, 0.46f, 0.24f), new Color(0.78f, 0.81f, 0.86f), new Color(0.98f, 0.76f, 0.2f),
            new Color(0.25f, 0.82f, 0.8f), new Color(0.42f, 0.6f, 1f), new Color(0.66f, 0.36f, 0.98f), new Color(0.96f, 0.26f, 0.36f),
            new Color(1f, 0.88f, 0.42f),
        };
        public const int ChampionPoints = 8 * Divisions * DivisionPoints;   // 2400

        public class Rank {
            public int points, matches, wins, peak, mmr;
            public bool placed;
            public int Index => placed ? IndexOf(points) : -1;   // 0 Iron 1 .. 23 Grandmaster 3, 24 Champion; -1 placing
            public int RankPoints => points >= ChampionPoints ? points - ChampionPoints : points % DivisionPoints;
        }

        /// <summary>The signed-in player's rank (null until loaded, or when ranked is off).</summary>
        public static Rank Mine { get; private set; }
        public static event Action Changed;

        public static int IndexOf(int points) => Mathf.Clamp(points / DivisionPoints, 0, 8 * Divisions);
        public static int TierOf(int index) => Mathf.Clamp(index / Divisions, 0, 8);
        public static int DivisionOf(int index) => index >= 8 * Divisions ? 0 : index % Divisions + 1;

        /// <summary>"Gold 2", "Champion", "Placing (3 of 5)".</summary>
        public static string Name(int index) => index < 0 ? "Unranked" : index >= 8 * Divisions ? "Champion" : Tiers[TierOf(index)] + " " + DivisionOf(index);
        public static string Describe(Rank r) => r == null ? "Unranked" : !r.placed ? "Placing (" + Mathf.Min(r.matches, Placements) + " of " + Placements + ")"
            : Name(r.Index) + " · " + r.RankPoints + " RP";

        /// <summary>Reads the player's own rank from their protected data (only when ranked is on).</summary>
        public static async Task Refresh() {
            if (!Enabled || !OnlineServices.SignedIn) return;
            try {
                var items = await Unity.Services.CloudSave.CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { RankKey },
                    new Unity.Services.CloudSave.Models.Data.Player.LoadOptions(new Unity.Services.CloudSave.Models.Data.Player.ProtectedReadAccessClassOptions()));
                if (items.TryGetValue(RankKey, out var item)) {
                    Mine = Parse(item.Value.GetAs<JObject>());
                    if (MatchSessions.Current != null) MatchSessions.Set(RankKey, KeyText(Mine));
                    Changed?.Invoke();
                }
            }
            catch (Exception e) { Debug.LogWarning("[Online] rank: " + e.Message); }
        }

        public static Rank Parse(JObject o) => o == null ? null : new Rank {
            points = o.Value<int?>("points") ?? 0, matches = o.Value<int?>("matches") ?? 0, wins = o.Value<int?>("wins") ?? 0,
            peak = o.Value<int?>("peak") ?? 0, mmr = o.Value<int?>("mmr") ?? 1000, placed = o.Value<bool?>("placed") ?? false,
        };

        /// <summary>The player property: the rank index ("-1" placing), sent only while ranked is on.</summary>
        public static string KeyText(Rank r) => r == null ? "" : r.Index.ToString();

        /// <summary>RecordMatch's answer: the rank after a ranked match.</summary>
        public static void Recorded(JObject rank) {
            if (!Enabled || rank == null) return;
            Mine ??= new Rank();
            Mine.points = rank.Value<int?>("points") ?? Mine.points;
            Mine.placed = rank.Value<bool?>("placed") ?? Mine.placed;
            Mine.matches = rank.Value<int?>("matches") ?? Mine.matches;
            Changed?.Invoke();
        }

        /// <summary>The rank icon before a player's name (only while ranked is on and the player has one).</summary>
        public static void Beside(TMP_Text name, string key) {
            if (!Enabled || name == null || !int.TryParse(key, out var index)) return;
            var holder = Ui.Rect("Rank", name.transform.parent);
            holder.SetSiblingIndex(name.transform.GetSiblingIndex());
            holder.Size(22f, 22f);
            Icon(holder, index, 22f);
            holder.gameObject.AddComponent<TipSource>().title = Name(index);
        }

        // ------------------------------------------------------------------ icons

        /// <summary>Draws a rank's icon filling <paramref name="parent"/> (a square <paramref name="size"/> px): the
        /// tier's shape and color (a shield for Iron and Bronze, a hex nut for Silver and Gold, a cut gem for Platinum
        /// and Diamond, a gear for Master and Grandmaster, a winged star for Champion) with 1-3 bars for the division.
        /// index -1: an outline (unranked/placing).</summary>
        public static ShapeGraphic Icon(Transform parent, int index, float size) {
            var g = ShapeGraphic.Create(parent);
            var r = size * 0.5f;
            if (index < 0) {
                g.Ring(Vector2.zero, r * 0.8f, new Color(1f, 1f, 1f, 0.45f), Mathf.Max(1.5f, size * 0.06f), 36);
                return g;
            }
            var tier = TierOf(index);
            var color = TierColors[tier];
            var dark = Color.Lerp(color, Color.black, 0.62f);
            var light = Color.Lerp(color, Color.white, 0.45f);
            var shape = Outline(tier, r);
            Fill(g, Scale(shape, 1f), dark);
            Fill(g, Scale(shape, 0.84f), color);
            Fill(g, Scale(Inner(tier, r), 1f), light);
            Fill(g, Scale(Inner(tier, r), 0.78f), color);
            if (tier == 8) {
                // Champion: wings either side and a glow round the star
                foreach (var side in new[] { -1f, 1f }) {
                    for (var k = 0; k < 3; k++) {
                        var y = r * (0.25f - k * 0.28f);
                        var a = new Vector2(side * r * 0.42f, y + r * 0.08f);
                        var b = new Vector2(side * r * (1.0f - k * 0.12f), y + r * 0.2f);
                        var c = new Vector2(side * r * 0.42f, y - r * 0.12f);
                        g.Triangle(a, b, c, Color.Lerp(color, Color.white, 0.2f + k * 0.15f));
                    }
                }
                g.Disc(Vector2.zero, r * 0.18f, Color.white, 20);
                return g;
            }
            // the division: 1-3 white bars in the middle
            var division = DivisionOf(index);
            var bar = new Vector2(r * 0.12f, r * 0.42f);
            var gap = r * 0.2f;
            for (var i = 0; i < division; i++) {
                var x = (i - (division - 1) * 0.5f) * gap;
                g.Rect(new Vector2(x - bar.x * 0.5f, -bar.y * 0.5f), new Vector2(x + bar.x * 0.5f, bar.y * 0.5f), Color.white);
            }
            return g;
        }

        private static List<Vector2> Outline(int tier, float r) {
            switch (tier) {
                case 0: case 1: return Shield(r);
                case 2: case 3: return Regular(6, r * 0.98f, 90f);
                case 4: case 5: return Gem(r);
                case 6: case 7: return Gear(10, r, r * 0.8f);
                default: return Star(5, r * 0.82f, r * 0.42f);
            }
        }

        private static List<Vector2> Inner(int tier, float r) {
            switch (tier) {
                case 0: case 1: return Scale(Shield(r), 0.62f);
                case 2: case 3: return Regular(6, r * 0.56f, 90f);
                case 4: case 5: return Regular(8, r * 0.52f, 22.5f);
                case 6: case 7: return Regular(24, r * 0.52f, 0f);
                default: return Star(5, r * 0.5f, r * 0.26f);
            }
        }

        private static List<Vector2> Shield(float r) => new() {
            new Vector2(-r * 0.82f, r * 0.9f), new Vector2(r * 0.82f, r * 0.9f), new Vector2(r * 0.82f, r * 0.05f),
            new Vector2(r * 0.55f, -r * 0.55f), new Vector2(0f, -r * 0.98f), new Vector2(-r * 0.55f, -r * 0.55f), new Vector2(-r * 0.82f, r * 0.05f),
        };

        private static List<Vector2> Gem(float r) => new() {
            new Vector2(-r * 0.5f, r * 0.85f), new Vector2(r * 0.5f, r * 0.85f), new Vector2(r * 0.98f, r * 0.3f),
            new Vector2(0f, -r * 0.98f), new Vector2(-r * 0.98f, r * 0.3f),
        };

        private static List<Vector2> Regular(int sides, float r, float startDegrees) {
            var list = new List<Vector2>();
            for (var i = 0; i < sides; i++) {
                var a = (startDegrees + i * 360f / sides) * Mathf.Deg2Rad;
                list.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            return list;
        }

        private static List<Vector2> Gear(int teeth, float outer, float inner) {
            var list = new List<Vector2>();
            for (var i = 0; i < teeth; i++) {
                var a0 = i * Mathf.PI * 2f / teeth;
                var step = Mathf.PI * 2f / teeth;
                foreach (var (t, rr) in new[] { (0f, inner), (0.18f, outer), (0.5f, outer), (0.68f, inner) })
                    list.Add(new Vector2(Mathf.Cos(a0 + t * step), Mathf.Sin(a0 + t * step)) * rr);
            }
            return list;
        }

        private static List<Vector2> Star(int points, float outer, float inner) {
            var list = new List<Vector2>();
            for (var i = 0; i < points * 2; i++) {
                var a = (90f + i * 180f / points) * Mathf.Deg2Rad;
                list.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? outer : inner));
            }
            return list;
        }

        private static List<Vector2> Scale(List<Vector2> shape, float k) => shape.Select(p => p * k).ToList();

        // A fan from the middle (the shapes are star-shaped round it, so this fills them).
        private static void Fill(ShapeGraphic g, List<Vector2> shape, Color color) {
            var points = new List<Vector2> { Vector2.zero };
            points.AddRange(shape);
            var tris = new List<int>();
            for (var i = 0; i < shape.Count; i++) tris.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % shape.Count });
            g.Triangles(points, tris, color);
        }
    }
}
