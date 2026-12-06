using System;
using System.Linq;
using System.Threading.Tasks;
using Protobot.Builds;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Online {
    /// <summary>V2: command-line options for online play (invite links can launch the app this way; it's also how a
    /// second copy is tested): "-open BUILD.pbb" opens that build, "-join CODE" joins that match, "-team red|blue" picks
    /// the alliance and says ready. What happened goes to the log ("[Online] -join ...").</summary>
    public static class OnlineLaunch {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin() {
            // V2: copies started from the command line (testing, several on one computer) run even when not in front.
            Application.runInBackground = true;
            var open = Argument("-open");
            var code = Argument("-join");
            var host = Argument("-host");
            var eventCode = Argument("-event");   // V2 (build 88, testing): join this event and lock in the opened build
            // V2 (build 104, testing): "-buildjoin CODE" joins that shared build; "-buildpoke" then moves a part up 2"
            // (one undo step) and places a copy of it 6" to the side, so the host sees a joiner's changes come in.
            // V2 (build 107, testing): "-recordtest MATCHID" records a made-up match result (7 to 3, red) with that id through
            // Cloud Code RecordMatch, as an online match's end does, and logs the answer (use a throwaway -profile).
            var recordTest = Argument("-recordtest");
            if (!string.IsNullOrEmpty(recordTest)) {
                _ = RecordTest(recordTest);
                return;
            }
            var buildCode = Argument("-buildjoin");
            if (!string.IsNullOrEmpty(buildCode)) {
                _ = BuildJoin(buildCode, HasFlag("-buildpoke"));
                return;
            }
            if (string.IsNullOrEmpty(open) && string.IsNullOrEmpty(code) && string.IsNullOrEmpty(host) && string.IsNullOrEmpty(eventCode) && !HasFlag("-quickmatch")) return;
            _ = Run(open, code, Argument("-team"), host, HasFlag("-autostart"), eventCode);
        }

        private static async Task RecordTest(string match) {
            await Task.Delay(3000);
            CloseLaunchWindow();
            for (var i = 0; i < 30 && !(OnlineServices.SignedIn && AgeCheck.Ready); i++) {
                if (i == 0) _ = OnlineServices.Start();
                await Task.Delay(1000);
            }
            try {
                var answer = await Unity.Services.CloudCode.CloudCodeService.Instance.CallEndpointAsync("RecordMatch", new System.Collections.Generic.Dictionary<string, object> {
                    { "mine", 7 }, { "theirs", 3 }, { "red", "1" }, { "match", match }, { "others", "testotherA,testotherB" },   // build 155: the repeat cap
                });
                Debug.Log("[Stats] -recordtest " + match + " player " + OnlineServices.PlayerId + ": " + answer);
            }
            catch (Exception e) { Debug.Log("[Stats] -recordtest failed: " + e.Message); }
        }

        private static async Task BuildJoin(string code, bool poke) {
            await Task.Delay(3000);
            CloseLaunchWindow();
            for (var i = 0; i < 30 && !(OnlineServices.SignedIn && AgeCheck.Ready); i++) {
                if (i == 0) _ = OnlineServices.Start();
                await Task.Delay(1000);
            }
            var problem = await BuildTogether.Join(code);
            Debug.Log("[Build together] -buildjoin " + code + ": " + (problem ?? "ok"));
            if (problem != null) return;
            for (var i = 0; i < 60 && BuildTogether.Active && BuildTogether.Current.Loading; i++) await Task.Delay(500);
            Debug.Log("[Build together] loaded: " + PartsManager.FindLoadedObjects().Count + " parts");
            if (poke) {
                await Task.Delay(4000);   // (the opened build settles)
                var part = PartsManager.FindLoadedObjects().Where(p => p.GetComponent<SavedObject>() != null).OrderBy(p => p.GetComponent<SavedObject>().uid).FirstOrDefault();
                if (part != null) {
                    StateSystems.StateSystem.AddElement(new StateSystems.ObjectElement(part));
                    part.transform.position += Vector3.up * 2f;
                    StateSystems.StateSystem.AddState(new StateSystems.State(new System.Collections.Generic.List<StateSystems.IElement> { new StateSystems.ObjectElement(part) }));
                    Debug.Log("[Build together] -buildpoke moved uid " + part.GetComponent<SavedObject>().uid + " up 2\"");
                    await Task.Delay(2000);
                    var data = SceneBuild.PartData(part);
                    data.uid = 0;
                    data.xPos += 6;
                    var copy = SceneBuild.GeneratePart(data, new BuildData { version = Application.version });
                    StateSystems.StateSystem.AddState(new StateSystems.State(new System.Collections.Generic.List<StateSystems.IElement> { new StateSystems.ObjectElement(copy) }));
                    Debug.Log("[Build together] -buildpoke placed a copy, uid " + copy.GetComponent<SavedObject>().uid);
                }
            }
            // V2 (build 105, testing): "-buildcmd FILE": a command each time the file's text changes ("N command", N any counter):
            // move (the lowest-uid part up 2" as one undo step), deletemany K (K parts in one undo step), count, rejoin CODE.
            var commands = Argument("-buildcmd");
            string last = null;
            for (var i = 0; i < 2400; i++) {
                await Task.Delay(500);
                if (i % 10 == 0 && BuildTogether.Active)
                    Debug.Log("[Build together] status: " + PartsManager.FindLoadedObjects().Count + " parts, " + BuildTogether.Current.people.Count + " people, role " + BuildTogether.MyRole
                              + string.Concat(BuildTogether.Current.people.Select(p => ", seat " + p.seat + " has " + p.selected + " selected")));
                if (string.IsNullOrEmpty(commands)) {
                    if (!BuildTogether.Active) break;
                    continue;
                }
                if (!System.IO.File.Exists(commands)) continue;
                var text = System.IO.File.ReadAllText(commands).Trim();
                if (text == last) continue;
                last = text;
                string result;
                try { result = await GuestCommand(text.Split(' ').Skip(1).ToArray()); }
                catch (Exception e) { result = "failed: " + e.Message; }
                Debug.Log("[Build together] cmd " + text + ": " + result);
            }
        }

        private static async Task<string> GuestCommand(string[] cmd) {
            if (cmd.Length == 0) return "nothing";
            var parts = PartsManager.FindLoadedObjects().Where(p => p != null && p.GetComponent<SavedObject>() != null && !p.IsDeleted())
                .OrderBy(p => p.GetComponent<SavedObject>().uid).ToList();
            switch (cmd[0]) {
                case "move": {
                    var part = parts.FirstOrDefault();
                    if (part == null) return "no parts";
                    var uid = part.GetComponent<SavedObject>().uid;
                    var y = part.transform.position.y;
                    StateSystems.StateSystem.AddElement(new StateSystems.ObjectElement(part));
                    part.transform.position += Vector3.up * 2f;
                    StateSystems.StateSystem.AddState(new StateSystems.State(new System.Collections.Generic.List<StateSystems.IElement> { new StateSystems.ObjectElement(part) }));
                    await Task.Delay(2000);
                    var now = Timeline.Find(uid);
                    return "uid " + uid + " y " + y.ToString("0.00") + " -> " + (now != null ? now.transform.position.y.ToString("0.00") : "gone");
                }
                case "deletemany": {
                    var count = int.Parse(cmd[1]);
                    var chosen = parts.Skip(5).Take(count).ToList();
                    var before = parts.Count;
                    StateSystems.StateSystem.AddElements(chosen.Select(p => (StateSystems.IElement)new StateSystems.ObjectElement(p)).ToList());
                    foreach (var p in chosen) new StateSystems.ObjectElement(p).ApplyExistence(false);
                    StateSystems.StateSystem.AddState(new StateSystems.State(chosen.Select(p => (StateSystems.IElement)new StateSystems.ObjectElement(p)).ToList()));
                    await Task.Delay(2000);
                    return "deleted " + chosen.Count + ": " + before + " -> " + PartsManager.FindLoadedObjects().Count(p => p != null && !p.IsDeleted()) + " parts";
                }
                case "count":
                    return parts.Count + " parts, role " + BuildTogether.MyRole + ", active " + BuildTogether.Active;
                case "rejoin":
                    return await BuildTogether.Join(cmd[1]) ?? "joined";
            }
            return "unknown " + cmd[0];
        }

        /// <summary>"-eventauto" (testing): an event match called for this player is joined at once.</summary>
        public static readonly bool EventAuto = Environment.GetCommandLineArgs().Contains("-eventauto");

        private static async Task Run(string open, string code, string team, string host, bool autostart, string eventCode = null) {
            await Task.Delay(3000); // let the app finish starting (menus, part types)
            if (!string.IsNullOrEmpty(open)) {
                CloseLaunchWindow();
                var manager = UnityEngine.Object.FindAnyObjectByType<BuildsManager>();
                var data = BuildsManager.ParsePath(open);
                if (manager != null && data != null) {
                    manager.AttemptLoad(data, open);
                    Debug.Log("[Online] -open " + open + ": " + (data.parts?.Length ?? 0) + " parts");
                }
                else Debug.Log("[Online] -open " + open + ": couldn't read it");
                await Task.Delay(1500);   // screws find their holes
            }
            if (!string.IsNullOrEmpty(eventCode)) {
                for (var i = 0; i < 30 && !(OnlineServices.SignedIn && AgeCheck.Ready); i++) {
                    if (i == 0) _ = OnlineServices.Start();
                    await Task.Delay(1000);
                }
                var joined = await Events.Call("join", eventCode, new System.Collections.Generic.Dictionary<string, object> { { "name", OnlineServices.Name } });
                Debug.Log("[Event] -event " + eventCode + ": join " + (Events.Ok(joined) ? "ok" : Events.Reason(joined)));
                if (Events.Ok(joined)) {
                    Events.Remember(eventCode);
                    var lockProblem = await Events.LockIn(eventCode);
                    Debug.Log("[Event] -event " + eventCode + ": lock in " + (lockProblem ?? "ok"));
                }
                return;
            }
            if (!string.IsNullOrEmpty(host)) {
                await HostAndWait(host, team, autostart);
                return;
            }
            var quick = HasFlag("-quickmatch");   // V2 (build 142): testing Quick match
            if (string.IsNullOrEmpty(code) && !quick) return;
            if (quick) code = "quick";
            Debug.Log("[Online] -join " + code + ": joining");
            var problem = quick ? await MatchSessions.QuickMatch() : await MatchSessions.Join(code, false, null);
            if (problem != null) {
                Debug.Log("[Online] -join " + code + ": failed: " + problem);
                Interface.Interface.Say(problem, false);
                return;
            }
            OnlineWindow.Open();
            if (HasFlag("-sample")) {   // V2 (build 142, testing): bring the sample robot, as the room's Change robot does
                UnityEngine.Object.FindAnyObjectByType<OnlineScreen>()?.UseSample();
                Debug.Log("[Online] -sample: robot \"" + MatchSessions.RobotName() + "\"");
            }
            var session = MatchSessions.Current;
            Debug.Log("[Online] -join " + code + ": in the lobby \"" + session?.Name + "\" with " + session?.PlayerCount + " players");
            if (team == "red" || team == "blue") {
                // V2 (build 142): through Set (queued with the seat KeepSeat picks; a direct SetProperty was undone by
                // the answer to a save already on its way).
                MatchSessions.Set(MatchSessions.TeamKey, team);
                MatchSessions.Set(MatchSessions.RobotKey, MatchSessions.RobotName());
                MatchSessions.Set(MatchSessions.ReadyKey, "1");
            }
            // "-vote NAME" (testing): votes to kick that player once they're in the match.
            var vote = Argument("-vote");
            if (!string.IsNullOrEmpty(vote))
                for (var i = 0; i < 60 && MatchSessions.Current == session; i++) {
                    await Task.Delay(1000);
                    var target = session.Players.FirstOrDefault(p => vote == "any" ? MatchSessions.CanVoteKick(p.Id) : MatchSessions.Get(p, MatchSessions.NameKey) == vote);
                    if (target == null || !MatchSessions.CanVoteKick(target.Id)) continue;
                    MatchSessions.VoteKick(target.Id);
                    Debug.Log("[Online] -vote: voted to kick " + vote);
                    break;
                }
            // The Relay connection to the host's computer.
            for (var i = 0; i < 60; i++) {
                var net = NetworkManager.Singleton;
                if (net != null && net.IsConnectedClient) {
                    Debug.Log("[Online] -join " + code + ": connected to the host (client " + net.LocalClientId + ")");
                    return;
                }
                await Task.Delay(250);
            }
            Debug.Log("[Online] -join " + code + ": in the lobby but not connected to the host after 15 s");
        }

        // "-host NAME": hosts a match (its code goes to the log); "-autostart": starts it once 2+ players are ready.
        private static async Task HostAndWait(string name, string team, bool autostart) {
            var problem = await MatchSessions.Host(new MatchSessions.HostOptions { name = name, mode = 0, maxPlayers = 4 });
            if (problem != null) {
                Debug.Log("[Online] -host: failed: " + problem);
                return;
            }
            var session = MatchSessions.Current;
            Debug.Log("[Online] -host: code " + session.Code);
            OnlineWindow.Open();
            if (team == "red" || team == "blue") {
                session.CurrentPlayer?.SetProperty(MatchSessions.TeamKey, new Unity.Services.Multiplayer.PlayerProperty(team));
                session.CurrentPlayer?.SetProperty(MatchSessions.RobotKey, new Unity.Services.Multiplayer.PlayerProperty(MatchSessions.RobotName()));
                MatchSessions.Set(MatchSessions.ReadyKey, "1");
            }
            while (autostart && MatchSessions.Current == session) {
                await Task.Delay(1000);
                var ready = session.Players.Count >= 2;
                foreach (var player in session.Players)
                    if (MatchSessions.Get(player, MatchSessions.ReadyKey) != "1" || MatchSessions.Get(player, MatchSessions.TeamKey) == "") ready = false;
                if (!ready || OnlineMatch.Active) continue;
                var result = OnlineMatch.HostStart();
                Debug.Log("[Online] -autostart: " + (result ?? "started"));
                return;
            }
        }

        private static bool HasFlag(string name) {
            foreach (var a in Environment.GetCommandLineArgs())
                if (string.Equals(a, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>Closes the home menu (the launch window) if it's open.</summary>
        // (-autoready: OnlineMatch presses Ready by itself, at the default start.)
        public static void CloseLaunchWindow() {
            var launch = GameObject.Find("Launch Canvas");
            if (launch == null || !launch.activeInHierarchy) return;
            foreach (var b in launch.GetComponentsInChildren<Button>(true))
                if (b.name == "Close Button" && b.transform.parent != null && b.transform.parent.name == "Splash Screen" && b.gameObject.activeInHierarchy) {
                    b.onClick.Invoke();
                    return;
                }
        }

        private static string Argument(string name) {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i + 1 < args.Length; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }
    }
}
