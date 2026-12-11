using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Protobot.Motion;
using UnityEngine;

namespace Protobot.Online {
    /// <summary>
    /// V2 (build 182, the owner's ask, like a stat counter on a game skin): counts the stat of every stat tracker charm
    /// hanging on the player's own robot (Cosmetics.Tracker; one stat each, chosen at random when it came out of a case):
    /// points scored, matches played, wins, skills runs (from <see cref="GameFinished"/>), inches driven (the charm's part
    /// in Simulate and games) and parts placed (Placement.Placed while it hangs on the build). Counts wait in PlayerPrefs
    /// (`V2.Cosmetics.TrackPending`) and go to Locker.js "track" about once a minute, which caps what one call and one day
    /// can add; <see cref="Value"/> is the server's number plus what's waiting.
    /// </summary>
    public class StatTrackers : MonoBehaviour {
        private const string PendingKey = "V2.Cosmetics.TrackPending";
        private const float FlushEvery = 60f;
        private static StatTrackers instance;
        private static Dictionary<string, long> pending = Load();
        private static readonly Dictionary<string, double> fraction = new();   // inches under one, per tracker
        private float lastFlush = -999f, lastSample, lastList;
        private bool flushing;
        private List<(SavedObject part, Cosmetics.Tracker tracker)> hung = new();
        private readonly Dictionary<string, Vector3> lastPoint = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode) return;
            var go = new GameObject("Stat Trackers") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<StatTrackers>();
            Placement.Placed += OnPlaced;
        }

        private static Dictionary<string, long> Load() {
            try { return JsonConvert.DeserializeObject<Dictionary<string, long>>(PlayerPrefs.GetString(PendingKey, "{}")) ?? new Dictionary<string, long>(); }
            catch { return new Dictionary<string, long>(); }
        }

        private static void Save() => PlayerPrefs.SetString(PendingKey, JsonConvert.SerializeObject(pending));

        /// <summary>A tracker's number now (the server's plus what's still to be sent).</summary>
        public static long Value(string id) => (Cosmetics.FindTracker(id)?.n ?? 0) + (pending.TryGetValue(id, out var p) ? p : 0);

        /// <summary>How a number reads on the tag (commas; past a million in M).</summary>
        public static string Digits(long value) => value >= 10_000_000 ? (value / 1_000_000d).ToString("0.#", CultureInfo.InvariantCulture) + "M"
                                                                         : value.ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>Adds to every tracker of that stat hanging on the player's robot.</summary>
        public static void Add(string stat, double amount) {
            if (amount <= 0) return;
            var any = false;
            foreach (var (_, tracker) in PartCharms.HungTrackers().Where(h => h.tracker.stat == stat)) {
                AddTo(tracker.id, amount);
                any = true;
            }
            if (any) Save();
        }

        private static void AddTo(string id, double amount) {
            fraction.TryGetValue(id, out var f);
            f += amount;
            var whole = (long)System.Math.Floor(f);
            fraction[id] = f - whole;
            if (whole <= 0) return;
            pending.TryGetValue(id, out var p);
            pending[id] = p + whole;
        }

        /// <summary>A game run ended (SkillsGame.Finish): points, a skills run or a match, a win.</summary>
        public static void GameFinished(int points, bool skillsRun, bool match, bool won) {
            Add("points", points);
            if (skillsRun) Add("runs", 1);
            if (match) Add("matches", 1);
            if (won) Add("wins", 1);
            Builds.ActionLog.Write("online", "trackers: game " + points + (skillsRun ? " run" : "") + (match ? " match" : "") + (won ? " won" : ""));
        }

        private static void OnPlaced(GameObject part) {
            if (Sandbox.Running || Game.SkillsGame.Active) return;
            Add("parts", 1);
        }

        private void Update() {
            var now = Time.unscaledTime;
            // inches driven: each inches tracker's part, as it moves in Simulate or a game
            if (Sandbox.Running && now - lastSample > 0.2f) {
                lastSample = now;
                if (now - lastList > 2f) {
                    lastList = now;
                    hung = PartCharms.HungTrackers().Where(h => h.tracker.stat == "inches").ToList();
                }
                var any = false;
                foreach (var (part, tracker) in hung) {
                    if (part == null) continue;
                    var at = Sandbox.SimPoint(part.gameObject, part.transform.position);
                    if (lastPoint.TryGetValue(tracker.id, out var was)) {
                        var moved = Vector2.Distance(new Vector2(at.x, at.z), new Vector2(was.x, was.z));
                        if (moved > 0.02f && moved < 40f) { AddTo(tracker.id, moved); any = true; }   // (a jump: the field placed round it)
                    }
                    lastPoint[tracker.id] = at;
                }
                if (any) Save();
            }
            else if (!Sandbox.Running && lastPoint.Count > 0) {
                lastPoint.Clear();
                hung.Clear();
                lastList = -999f;
            }
            if (!flushing && pending.Count > 0 && now - lastFlush > FlushEvery && !Sandbox.Running) Flush();
        }

        private async void Flush() {
            flushing = true;
            lastFlush = Time.unscaledTime;
            var sending = pending.Where(p => p.Value > 0 && Cosmetics.FindTracker(p.Key) != null).ToDictionary(p => p.Key, p => p.Value);
            foreach (var gone in pending.Keys.Where(k => Cosmetics.FindTracker(k) == null && Cosmetics.Loaded).ToList()) pending.Remove(gone);
            if (sending.Count > 0 && await Cosmetics.Track(sending)) {
                foreach (var pair in sending) {
                    pending.TryGetValue(pair.Key, out var p);
                    if (p - pair.Value > 0) pending[pair.Key] = p - pair.Value;
                    else pending.Remove(pair.Key);
                }
                Save();
            }
            flushing = false;
        }

        /// <summary>For tests: what's waiting to be sent.</summary>
        public static string PendingText() => string.Join(", ", pending.Select(p => p.Key + " " + p.Value));
    }
}
