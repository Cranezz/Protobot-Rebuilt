using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode;
using UnityEngine;

namespace Protobot.Online {
    /// <summary>
    /// V2 (build 183, the user: friend requests, ways to invite friends (no messaging), a waiting list that tells the
    /// others when someone wants to play, other players' profiles with their match stats): the app's side of Cloud Code
    /// Friends.js. Its answer (the player's friends, requests, invites, the waiting list) is kept here; the runner asks
    /// for it every 20 s while the Multiplayer screen is open, the player is in a room or on the waiting list, else every
    /// 60 s. Invites and "wants to play" become Notices cards. Friends need an account; the waiting list and profiles
    /// work for guests too.
    /// </summary>
    public class Friends : MonoBehaviour {
        public class Person {
            public string id, name, avatar, room, roomname, mode;
            public bool online, waiting, friend;
            public long at, since;
        }

        public class ProfileData {
            public string id, name, avatar, banner, relation;
            public bool known, account, online, hidden;
            public int friends;
            public Accounts.Stats stats;
            public List<string> badges = new();
        }

        public static List<Person> List { get; private set; } = new();
        public static List<Person> Incoming { get; private set; } = new();
        public static List<Person> Outgoing { get; private set; } = new();
        public static List<Person> Blocked { get; private set; } = new();
        public static List<Person> Waiting { get; private set; } = new();
        /// <summary>The player has an account (friends need one).</summary>
        public static bool Account { get; private set; }
        public static bool Loaded { get; private set; }
        public static string Problem { get; private set; } = "";
        public static event Action Changed;

        /// <summary>On the waiting list ("looking to play") for this session.</summary>
        public static bool LookingToPlay { get; private set; }

        /// <summary>A card when someone joins the waiting list (also off the list).</summary>
        public static bool TellMe {
            get => PlayerPrefs.GetInt("V2.Friends.TellMe", 1) == 1;
            set => PlayerPrefs.SetInt("V2.Friends.TellMe", value ? 1 : 0);
        }

        /// <summary>The player's match stats are hidden on their profile.</summary>
        public static bool HideStats {
            get => PlayerPrefs.GetInt("V2.Profile.HideStats", 0) == 1;
            set {
                PlayerPrefs.SetInt("V2.Profile.HideStats", value ? 1 : 0);
                RefreshSoon();
            }
        }

        public static string Shown(string name) => NameFilter.Shown(string.IsNullOrWhiteSpace(name) ? "Player" : name, "Player");

        private static Friends runner;
        private static float next = 6f;
        private static bool calling;
        private static readonly HashSet<string> waitersSeen = new();
        private static float waitCardAt = -999f;
        private static bool firstAnswer = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode || runner != null) return;
            var go = new GameObject("Friends") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            runner = go.AddComponent<Friends>();
        }

        private static bool Ready => AgeCheck.Ready && OnlineServices.SignedIn;
        private static bool Busy => OnlineWindow.IsOpen || LookingToPlay || MatchSessions.Current != null;

        public static void RefreshSoon() => next = Mathf.Min(next, Time.unscaledTime + 0.3f);

        private void Update() {
            if (calling || Time.unscaledTime < next) return;
            next = Time.unscaledTime + (Busy ? 20f : 60f);
            if (!Ready) return;
            _ = Do("me");
        }

        // ------------------------------------------------------------------ calls

        // The player's own details, as one JSON string (Cloud Code takes at most 10 parameters).
        private static Dictionary<string, object> MeArgs() {
            var session = MatchSessions.Current;
            var me = new JObject {
                ["name"] = OnlineServices.Name,
                ["avatar"] = Cosmetics.Equipped(Cosmetics.Kind.Avatar)?.id ?? "",
                ["banner"] = Cosmetics.Equipped(Cosmetics.Kind.Banner)?.id ?? "",
                ["room"] = session != null && !OnlineMatch.Active ? session.Code ?? "" : "",
                ["roomname"] = session != null ? session.Name ?? "" : "",
                ["waiting"] = LookingToPlay && session == null ? "1" : "0",
                ["mode"] = "2v2",
                ["hide"] = HideStats ? "1" : "0",
                ["kid"] = AgeCheck.Under13 ? "1" : "0",
            };
            if (!Accounts.IsGuest && !AgeCheck.Under13) me["user"] = Accounts.Username ?? "";
            return new Dictionary<string, object> { { "me", me.ToString(Newtonsoft.Json.Formatting.None) } };
        }

        /// <summary>One of Friends.js's actions (`to` = a player id, `extra` = more arguments). Returns its refusal, or
        /// null when it went through.</summary>
        public static async Task<string> Do(string action, string to = null, Dictionary<string, object> extra = null) {
            if (!Ready) return "Not online yet";
            var args = MeArgs();
            args["action"] = action;
            if (to != null) args["to"] = to;
            if (extra != null) foreach (var pair in extra) args[pair.Key] = pair.Value;
            calling = true;
            try {
                var json = await CloudCodeService.Instance.CallEndpointAsync("Friends", args);
                var answer = JObject.Parse(json);
                Apply(answer);
                var said = (string)answer["said"] ?? "";
                return said.Length > 0 ? said : null;
            }
            catch (Exception e) {
                Problem = "Friends aren't available right now";
                Debug.LogWarning("[Friends] " + action + ": " + e.Message);
                return Problem;
            }
            finally {
                calling = false;
                next = Time.unscaledTime + (Busy ? 20f : 60f);
            }
        }

        /// <summary>Someone's profile (name, picture, background, badges, stats unless hidden, how you know them).</summary>
        public static async Task<ProfileData> Profile(string id) {
            if (!Ready || string.IsNullOrEmpty(id)) return null;
            var args = MeArgs();
            args["action"] = "profile";
            args["to"] = id;
            try {
                var answer = JObject.Parse(await CloudCodeService.Instance.CallEndpointAsync("Friends", args));
                Apply(answer);
                if (!(answer["profile"] is JObject p)) return null;
                var data = new ProfileData {
                    id = (string)p["id"], name = Shown((string)p["name"]), avatar = (string)p["avatar"], banner = (string)p["banner"],
                    relation = (string)p["relation"] ?? "none", known = (bool?)p["known"] ?? false, account = (bool?)p["account"] ?? false,
                    online = (bool?)p["online"] ?? false, hidden = (bool?)p["hidden"] ?? false, friends = (int?)p["friends"] ?? 0,
                };
                if (p["stats"] is JObject s) data.stats = s.ToObject<Accounts.Stats>();
                if (p["badges"] is JArray b) data.badges = b.Select(x => (string)x).Where(x => !string.IsNullOrEmpty(x)).ToList();
                return data;
            }
            catch (Exception e) {
                Debug.LogWarning("[Friends] profile: " + e.Message);
                return null;
            }
        }

        /// <summary>Joins or leaves the waiting list (it's said to the server at once).</summary>
        public static async Task SetLookingToPlay(bool on) {
            LookingToPlay = on;
            Changed?.Invoke();
            await Do("me");
        }

        // ------------------------------------------------------------------ the answer

        private static List<Person> People(JToken token, bool friend = false) {
            var list = new List<Person>();
            if (!(token is JArray array)) return list;
            foreach (var o in array.OfType<JObject>())
                list.Add(new Person {
                    id = (string)o["id"], name = Shown((string)o["name"]), avatar = (string)o["avatar"] ?? "", room = (string)o["room"] ?? "",
                    roomname = (string)o["roomname"] ?? "", mode = (string)o["mode"] ?? "", online = (bool?)o["online"] ?? false,
                    waiting = (bool?)o["waiting"] ?? false, friend = friend || ((bool?)o["friend"] ?? false),
                    at = (long?)o["at"] ?? 0, since = (long?)o["since"] ?? 0,
                });
            return list;
        }

        private static void Apply(JObject answer) {
            if (answer["friends"] == null) return;   // a refusal with nothing else
            Account = (bool?)answer["account"] ?? false;
            List = People(answer["friends"], true);
            Incoming = People(answer["incoming"]);
            Outgoing = People(answer["outgoing"]);
            Blocked = People(answer["blocked"]);
            Waiting = People(answer["waiting"]);
            Loaded = true;
            Problem = "";
            // Leaving for a room takes the player off the waiting list.
            if (LookingToPlay && MatchSessions.Current != null) LookingToPlay = false;
            if (answer["inbox"] is JArray inbox)
                foreach (var card in inbox.OfType<JObject>()) Card(card);
            WaitingCards();
            firstAnswer = false;
            Changed?.Invoke();
        }

        // An invite to a friend's room, or "wants to play".
        private static void Card(JObject card) {
            var id = "f" + (string)card["id"];
            var who = Shown((string)card["name"]);
            var kind = (string)card["kind"];
            var code = (string)card["code"] ?? "";
            var room = (string)card["room"] ?? "";
            Builds.ActionLog.Write("online", "friends card " + kind + " from " + (string)card["from"]);
            if (kind == "invite" && code.Length > 0)
                Notices.Show(id, "Room invite", who + " invited you to " + (room.Length > 0 ? "\"" + room + "\"" : "their room") + ".",
                    "Join", () => OnlineWindow.JoinRoom(code), "Not now", null);
            else if (kind == "play")
                Notices.Show(id, who + " wants to play", who + " is looking for a match. Join their room, or start one they can join.",
                    "Play online", OnlineWindow.OpenFriends, "Not now", null);
        }

        // Someone new on the waiting list: a card (when this player is waiting too, asked to be told, or it's a friend).
        private static void WaitingCards() {
            var fresh = Waiting.Where(w => waitersSeen.Add(w.id + "|" + w.since)).ToList();
            if (fresh.Count == 0 || MatchSessions.Current != null || OnlineMatch.Active) return;
            var wanted = fresh.Where(w => LookingToPlay || TellMe || w.friend).ToList();
            if (wanted.Count == 0 || Time.unscaledTime - waitCardAt < 90f) return;
            waitCardAt = Time.unscaledTime;
            var first = wanted[0];
            var others = Waiting.Count - 1;
            var title = firstAnswer && wanted.Count > 1 ? wanted.Count + " players are looking to play" : first.name + " is looking to play";
            var text = (others > 0 ? (others + 1) + " players are on the waiting list. " : "") + "Quick match puts you all in one room.";
            Notices.Show("w" + first.id + first.since, title, text, "Quick match", OnlineWindow.QuickMatchNow, "Not now", null);
        }
    }
}
