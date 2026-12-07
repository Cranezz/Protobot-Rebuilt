using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Protobot.Builds;
using Protobot.Interface;
using Unity.Collections;
using Unity.Netcode;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Protobot.Online {
    // V2 (build 104, phase E slice 1): building one build together online. The host shares the build it has open (a
    // private session: joined only with its code, never in the match list); a joiner says hello, the host sends the whole
    // build file (custom parts in it) and a block of part ids of its own, and the joiner opens it as an unsaved copy.
    // From then on every change anyone makes (the timeline's: placed, moved, edited, deleted, undone or redone parts, by
    // uid) goes to the host as each part as it is now (or gone); the host applies others' changes and sends every change on
    // to everyone, the sender too, in the order it took them, so all computers end the same. A computer skips its own
    // change coming back unless someone else changed that part in between (then it applies it, to end in the host's order).
    // Changes from others are put in the build without an undo step (each person's undo is their own) and taken into the
    // timeline as no step's (Timeline.Absorb). Who's there: a roster from the host; each person's selected part is
    // outlined in their color on the others' screens.
    // Build 105 (slice 2): roles. The host is the owner; others join as editors or viewers (the owner's choice) and the owner
    // changes them, removes people or bans them (not back in this session). A viewer's own changes are taken back at once
    // (undone here) and the host refuses them too; an editor who deletes more than the owner's limit of parts at once
    // (not counting parts they placed themselves) gets them taken back and the owner is asked (the parts outlined): allowed,
    // the owner deletes them as an undo step of their own. The host keeps each person's parts as they were before that
    // person first changed them, so the owner can undo all of one person's changes (a version is saved first). Others'
    // changes show who made them on the timeline (Timeline.Entry.by). Names: under-13 players send their made-up name
    // (OnlineServices.Name) and the host filters everyone's (NameFilter.Shown); there's no chat or voice here.
    public class BuildTogether : MonoBehaviour {
        public const string SessionType = "build";
        private const string Channel = "protobot.build";
        private const int ChunkSize = 1000, IdBlock = 1_000_000;
        private enum Msg : byte { Hello = 1, Welcome = 2, Changes = 3, Roster = 4, Presence = 5, Chunk = 6, Reload = 7, Removed = 8, DeleteAsk = 9, Notice = 10 }

        public enum Role { Owner = 0, Editor = 1, Viewer = 2 }
        public static readonly string[] RoleNames = { "Owner", "Editor", "Viewer" };

        /// <summary>The host's choice: what new people join as (Editor or Viewer).</summary>
        public static Role JoinAs {
            get => PlayerPrefs.GetInt("V2.BuildTogether.JoinAs", 1) == 2 ? Role.Viewer : Role.Editor;
            set => PlayerPrefs.SetInt("V2.BuildTogether.JoinAs", (int)value);
        }
        /// <summary>The choices for how many parts an editor deletes at once without asking (0: no limit).</summary>
        public static readonly int[] DeleteLimits = { 5, 10, 25, 50, 0 };
        public static int DeleteLimitSetting {
            get => 10;   // V2: no longer a setting (the owner's ask): editors always ask before deleting more than 10 parts
            set => PlayerPrefs.SetInt("V2.BuildTogether.DeleteLimit", value);
        }

        public static readonly Color[] Colors = {
            new(0.25f, 0.62f, 1f), new(1f, 0.55f, 0.2f), new(0.35f, 0.85f, 0.45f), new(0.95f, 0.35f, 0.6f),
            new(0.75f, 0.5f, 1f), new(1f, 0.85f, 0.25f), new(0.3f, 0.85f, 0.85f), new(1f, 0.4f, 0.35f),
        };

        public static BuildTogether Current { get; private set; }
        public static bool Active => Current != null;
        public static bool IsHost => Current != null && Current.session != null && Current.session.IsHost;
        public static string Code => Current?.session?.Code ?? "";
        /// <summary>Changes when the roster or the state does (the panel redraws).</summary>
        public static event Action Changed;
        /// <summary>V2 (polish): everyone in the shared build (the roster), for the view of where the others are.</summary>
        public static IReadOnlyList<Person> People => Current != null ? Current.people : (IReadOnlyList<Person>)Array.Empty<Person>();
        public static int MySeat => Current != null ? Current.Seat : -1;

        [Serializable] public class Person {
            public int seat;
            public string name, playerId;
            public int selected;           // the uid of the part they have selected (0: none)
            public int role;               // Role
            public Color Color => Colors[seat % Colors.Length];
            public Role Role => (Role)role;
            // V2 (polish): where they look from and point at (presence, not in the roster)
            [NonSerialized] public Vector3 camera, pointer;
            [NonSerialized] public Quaternion cameraTurn = Quaternion.identity;
            [NonSerialized] public bool hasCamera, pointing;
            [NonSerialized] public float heard;
        }

        [Serializable] private class RosterMessage { public Person[] people; public int deleteLimit; }
        [Serializable] private class TextMessage { public string text; }
        [Serializable] private class DeleteAskMessage { public int seat; public int[] uids; }
        [Serializable] private class HelloMessage { public string name, playerId; }
        [Serializable] private class WelcomeMessage { public int seat, idStart; public string build; }
        [Serializable] private class PresenceMessage {
            public int seat, selected;
            public Vector3 camera, pointer;   // V2 (polish): the camera's position and the point under the mouse
            public Quaternion turn;
            public bool pointing;
        }
        [Serializable] private class Change { public int uid, seq; public bool gone; public ObjectData part; public string custom; }
        [Serializable] private class ChangeSet { public int seat; public Change[] changes; }

        private ISession session;
        public int Seat { get; private set; } = -1;   // -1 until the host welcomes us
        public bool Loading { get; private set; }
        public readonly List<Person> people = new();
        private readonly Dictionary<ulong, int> seatOf = new();   // host: network client -> seat
        private int nextSeat = 1, nextBlock;
        private readonly HashSet<int> pending = new();             // uids changed here, to send
        private readonly Dictionary<int, int> pendingOwn = new();  // uid -> my latest change's seq not yet back from the host
        private readonly HashSet<int> othersSince = new();         // uids others changed after my latest change
        private int mySeq;
        private bool helloSent, applying;
        private float presenceAt;
        private int lastSelected = -1;

        /// <summary>How many parts an editor deletes at once without asking (the host's setting; 0: no limit).</summary>
        public int DeleteLimit { get; private set; } = 10;
        public Person Me => people.FirstOrDefault(p => p.seat == Seat);
        /// <summary>This computer's role (Owner when not building together).</summary>
        public static Role MyRole => Current?.Me?.Role ?? Role.Owner;
        private int myIdStart;                                      // the first uid of this computer's block
        private string removedReason;                               // the owner removed us: why (said when we've left)
        private bool takeBack, takingBack;                          // a change of ours to undo next frame (viewer, too many deletes)
        private string takeBackSay;
        // the host
        private readonly Dictionary<string, int> roleOf = new();    // player id -> role (kept when they come back)
        private readonly HashSet<string> banned = new();            // player ids not let back in
        private readonly Dictionary<int, int> blockOf = new();      // seat -> the first uid of its block
        private readonly Dictionary<int, Dictionary<int, Change>> before = new();   // seat -> uid -> the part before their first change

        // ------------------------------------------------------------------ starting, joining, leaving

        /// <summary>Shares the open build; null when it worked, else what went wrong.</summary>
        public static async Task<string> Share() {
            if (Active) return null;
            if (MatchSessions.Current != null) return "Leave the match first: a match and a shared build can't both run.";
            if (!AgeCheck.Ready) return AgeCheck.NotReady;
            if (!await OnlineServices.Start()) return OnlineServices.Problem;
            try {
                var ready = Prepare();
                if (ready != null) return ready;
                var options = new SessionOptions {
                    Type = SessionType,
                    Name = OnlineServices.Shared(ModelExport.BuildName()),
                    MaxPlayers = 8,
                    IsPrivate = true,
                    SessionProperties = new Dictionary<string, SessionProperty> {
                        [MatchSessions.BuildKey] = new(BuildInfo.Build.ToString(), VisibilityPropertyOptions.Public, PropertyIndex.Number1),
                        [MatchSessions.VersionKey] = new(BuildInfo.Display, VisibilityPropertyOptions.Public),
                    },
                }.WithRelayNetwork();
                await MatchSessions.ClearStale(SessionType);   // V2 (Beta 2): a session left over from before
                var session = await MultiplayerService.Instance.CreateSessionAsync(options);
                var bt = Start(session);
                bt.Seat = 0;
                bt.nextBlock = (Timeline.MaxUid() / IdBlock + 1) * IdBlock;
                Timeline.UseIdsFrom(bt.nextBlock + 1);   // the host's own block too
                bt.myIdStart = bt.nextBlock + 1;
                bt.nextBlock += IdBlock;
                bt.DeleteLimit = DeleteLimitSetting;
                bt.people.Add(new Person { seat = 0, name = OnlineServices.Name, playerId = OnlineServices.PlayerId, role = (int)Role.Owner });
                ActionLog.Write("online", "sharing the build, code " + session.Code);
                Changed?.Invoke();
                return null;
            }
            catch (Exception e) {
                Debug.LogWarning("[Build together] Couldn't share: " + e);
                return "Couldn't share the build: " + Explain(e);
            }
        }

        /// <summary>Joins a shared build by its code; null when it worked (the build comes a moment later).</summary>
        public static async Task<string> Join(string code) {
            if (Active) await Leave(null);
            if (MatchSessions.Current != null) return "Leave the match first: a match and a shared build can't both run.";
            if (!AgeCheck.Ready) return AgeCheck.NotReady;
            if (!await OnlineServices.Start()) return OnlineServices.Problem;
            try {
                var ready = Prepare();
                if (ready != null) return ready;
                await MatchSessions.ClearStale(SessionType);   // V2 (Beta 2): a session left over from before
                var session = await MultiplayerService.Instance.JoinSessionByCodeAsync(MatchSessions.CleanCode(code), new JoinSessionOptions { Type = SessionType });
                var build = session.Properties.TryGetValue(MatchSessions.BuildKey, out var b) && int.TryParse(b.Value, out var n) ? n : 0;
                if (build != BuildInfo.Build) {
                    var theirs = session.Properties.TryGetValue(MatchSessions.VersionKey, out var v) ? v.Value : "build " + build;
                    await session.LeaveAsync();
                    return MatchSessions.VersionProblem(theirs, build).Replace("match", "shared build");
                }
                var bt = Start(session);
                bt.Loading = true;
                ActionLog.Write("online", "joined a shared build (" + session.Id + ")");
                Changed?.Invoke();
                return null;
            }
            catch (SessionException e) when (e.Error == SessionError.SessionNotFound) {
                return "No shared build has that code: check it, or ask for a new one.";
            }
            catch (Exception e) {
                Debug.LogWarning("[Build together] Couldn't join: " + e);
                return "Couldn't join: " + Explain(e);
            }
        }

        /// <summary>Leaves (the host ends the session for everyone); <paramref name="reason"/> is said when given.</summary>
        public static async Task Leave(string reason) {
            var bt = Current;
            if (bt == null) return;
            var session = bt.session;
            bt.Stop();
            if (!string.IsNullOrEmpty(reason)) Interface.Interface.Say(reason, false);
            try {
                if (session != null) {
                    if (session.IsHost) await session.AsHost().DeleteAsync();
                    else await session.LeaveAsync();
                }
            }
            catch (Exception e) { Debug.LogWarning("[Build together] Leaving: " + e.Message); }
            ActionLog.Write("online", "left the shared build");
        }

        // V2 (build 163, a player's "Object reference not set to an instance of an object" when building together):
        // everything sharing needs is checked first and said plainly, and a fault in Protobot itself goes to the bug
        // log with its whole stack (it was only a warning: bug reports didn't show where it came from).
        private static string Prepare() {
            if (MultiplayerService.Instance == null) return "The online services aren't ready yet: try again in a moment.";
            var net = MatchSessions.Network();
            if (net == null || net.NetworkConfig == null || net.NetworkConfig.NetworkTransport == null) {
                MatchSessions.ResetNetwork();
                net = MatchSessions.Network();
            }
            net.NetworkConfig.ConnectionData = System.Text.Encoding.UTF8.GetBytes(OnlineServices.PlayerId ?? "");
            return null;
        }

        private static string Explain(Exception e) {
            if (e is NullReferenceException || e is MissingReferenceException || e is InvalidOperationException) {
                Debug.LogException(e);
                return "something went wrong in Protobot. Try once more; if it happens again, send a bug report (Help > Report a bug) so it can be fixed.";
            }
            return OnlineServices.Explain(e);
        }

        private static BuildTogether Start(ISession session) {
            var go = new GameObject("Build Together");
            DontDestroyOnLoad(go);
            var bt = go.AddComponent<BuildTogether>();
            bt.session = session;
            Current = bt;
            session.RemovedFromSession += bt.OnRemoved;
            session.Deleted += bt.OnRemoved;
            Timeline.LocalChange += bt.OnLocalChange;
            SceneBuild.OnGenerateBuild += bt.OnBuildOpened;
            _ = Voice.JoinBuild(session.Id);   // V2 (build 132): voice chat for everyone in the shared build
            return bt;
        }

        private void OnRemoved() {
            if (Current != this) return;
            Stop();
            // V2 (Beta 2): a dropped connection ended it here but the multiplayer service still held the session: let go
            // of it (sharing or joining again was refused: "already registered")
            _ = MatchSessions.ClearStale(SessionType);
            Interface.Interface.Say(removedReason ?? (Seat == 0 ? "The shared build ended." : "The host stopped sharing. The build stays open here as an unsaved copy."), false);
        }

        private void Stop() {
            if (Current == this) Voice.Leave(true);   // V2 (build 132)
            if (session != null) {
                session.RemovedFromSession -= OnRemoved;
                session.Deleted -= OnRemoved;
            }
            Timeline.LocalChange -= OnLocalChange;
            SceneBuild.OnGenerateBuild -= OnBuildOpened;
            var net = NetworkManager.Singleton;
            if (net != null) {
                net.OnClientConnectedCallback -= OnConnected;
                net.OnClientDisconnectCallback -= OnDisconnected;
            }
            foreach (var p in people) Motion.Highlights.Clear("peer" + p.seat);
            if (Current == this) Current = null;
            Destroy(gameObject);
            Changed?.Invoke();
        }

        private void OnDestroy() {
            if (Current == this) Current = null;
        }

        // ------------------------------------------------------------------ the network

        private CustomMessagingManager listeningTo;

        private void Update() {
            var net = NetworkManager.Singleton;
            if (net == null || !net.IsListening || net.CustomMessagingManager == null) return;
            if (listeningTo != net.CustomMessagingManager) {
                listeningTo = net.CustomMessagingManager;
                net.CustomMessagingManager.RegisterNamedMessageHandler(Channel, Receive);
                if (net.IsServer) {
                    net.OnClientConnectedCallback += OnConnected;
                    net.OnClientDisconnectCallback += OnDisconnected;
                }
            }
            // A joiner says hello once it's connected and listening (the host answers with the build).
            if (!net.IsServer && net.IsConnectedClient && !helloSent) {
                helloSent = true;
                Send(NetworkManager.ServerClientId, Msg.Hello, Json(new HelloMessage { name = OnlineServices.Name, playerId = OnlineServices.PlayerId }));
            }
            SendPresence();
            if (takeBack) {
                takeBack = false;
                takingBack = true;
                try { FindAnyObjectByType<StateSystems.StateSystem>()?.Undo(); }
                finally { takingBack = false; }
                Interface.Interface.Say(takeBackSay, false);
            }
        }

        private void LateUpdate() => SendChanges();

        private void OnConnected(ulong client) { }   // (the joiner's hello starts it: its handler is registered by then)

        private void OnDisconnected(ulong client) {
            if (!seatOf.TryGetValue(client, out var seat)) {
                // a joiner's own connection to the host dropped
                var net = NetworkManager.Singleton;
                if (net != null && !net.IsServer && client == NetworkManager.ServerClientId) OnRemoved();
                return;
            }
            seatOf.Remove(client);
            people.RemoveAll(p => p.seat == seat);
            Motion.Highlights.Clear("peer" + seat);
            SendRoster();
            Changed?.Invoke();
        }

        private static byte[] Json(object o) => System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(o));
        private static T FromJson<T>(byte[] data) => JsonUtility.FromJson<T>(System.Text.Encoding.UTF8.GetString(data));

        private static readonly Dictionary<(ulong, int), byte[][]> partial = new();
        private static int nextChunkId;

        private void Receive(ulong sender, FastBufferReader reader) {
            reader.ReadByteSafe(out var type);
            reader.ReadValueSafe(out byte[] data);
            if ((Msg)type == Msg.Chunk) {
                using var stream = new MemoryStream(data);
                using var r = new BinaryReader(stream);
                var id = r.ReadInt32();
                var index = r.ReadInt32();
                var count = r.ReadInt32();
                var inner = r.ReadByte();
                var piece = r.ReadBytes(data.Length - 13);
                if (!partial.TryGetValue((sender, id), out var pieces)) partial[(sender, id)] = pieces = new byte[count][];
                pieces[index] = piece;
                if (pieces.Any(p => p == null)) return;
                partial.Remove((sender, id));
                Handle(sender, (Msg)inner, pieces.SelectMany(p => p).ToArray());
                return;
            }
            Handle(sender, (Msg)type, data);
        }

        private static void Send(ulong to, Msg type, byte[] data, bool reliable = true) {
            var net = NetworkManager.Singleton;
            if (net == null || !net.IsListening) return;
            if (reliable && data.Length > ChunkSize) {
                var id = ++nextChunkId;
                var count = (data.Length + ChunkSize - 1) / ChunkSize;
                for (var i = 0; i < count; i++) {
                    using var stream = new MemoryStream();
                    using (var w = new BinaryWriter(stream)) {
                        w.Write(id);
                        w.Write(i);
                        w.Write(count);
                        w.Write((byte)type);
                        w.Write(data, i * ChunkSize, Math.Min(ChunkSize, data.Length - i * ChunkSize));
                    }
                    SendRaw(net, to, Msg.Chunk, stream.ToArray(), true);
                }
                return;
            }
            SendRaw(net, to, type, data, reliable);
        }

        private static void SendRaw(NetworkManager net, ulong to, Msg type, byte[] data, bool reliable) {
            using var writer = new FastBufferWriter(data.Length + 16, Allocator.Temp);
            writer.WriteByteSafe((byte)type);
            writer.WriteValueSafe(data);
            net.CustomMessagingManager.SendNamedMessage(Channel, to, writer, reliable ? NetworkDelivery.ReliableSequenced : NetworkDelivery.Unreliable);
        }

        /// <summary>The host: to every joiner (not itself).</summary>
        private void ToJoiners(Msg type, byte[] data, bool reliable = true) {
            foreach (var client in seatOf.Keys.ToList()) Send(client, type, data, reliable);
        }

        private void Handle(ulong sender, Msg type, byte[] data) {
            try {
                var net = NetworkManager.Singleton;
                var host = net != null && net.IsServer;
                switch (type) {
                    case Msg.Hello when host: Welcome(sender, FromJson<HelloMessage>(data)); break;
                    case Msg.Welcome when !host: Welcomed(data, false); break;
                    case Msg.Reload when !host: Welcomed(data, true); break;
                    case Msg.Roster when !host:
                        var roster = FromJson<RosterMessage>(data);
                        var was = Me?.Role;
                        people.Clear();
                        people.AddRange(roster.people ?? Array.Empty<Person>());
                        foreach (var p in people) p.name = NameFilter.Shown(p.name);
                        DeleteLimit = roster.deleteLimit;
                        var now = Me?.Role;
                        if (was != null && now != null && was != now)
                            Interface.Interface.Announce(now == Role.Viewer ? "The owner made you a viewer: you can look, not change the build."
                                                                            : "The owner made you an editor: you can change the build.");
                        ShowPeers();
                        Changed?.Invoke();
                        break;
                    case Msg.Removed when !host:
                        removedReason = FromJson<TextMessage>(data).text;
                        _ = Leave(null);
                        Interface.Interface.Say(removedReason, false);
                        break;
                    case Msg.Notice when !host:
                        Interface.Interface.Say(FromJson<TextMessage>(data).text, false);
                        break;
                    case Msg.DeleteAsk when host:
                        AskOwner(sender, FromJson<DeleteAskMessage>(data));
                        break;
                    case Msg.Presence:
                        var presence = FromJson<PresenceMessage>(data);
                        if (host) ToJoiners(Msg.Presence, data, false);
                        var who = people.FirstOrDefault(p => p.seat == presence.seat);
                        if (who != null) {
                            who.camera = presence.camera;
                            who.cameraTurn = presence.turn;
                            who.pointer = presence.pointer;
                            who.pointing = presence.pointing;
                            who.hasCamera = presence.turn != default;
                            who.heard = Time.unscaledTime;
                        }
                        if (who != null && who.selected != presence.selected) {
                            who.selected = presence.selected;
                            ShowPeers();
                            Changed?.Invoke();
                        }
                        break;
                    case Msg.Changes:
                        var set = FromJson<ChangeSet>(data);
                        if (host) {
                            // others' changes go into the host's build; every change goes on to everyone, in this order
                            if (set.seat != 0) {
                                var from = people.FirstOrDefault(p => p.seat == set.seat);
                                if (from == null || from.Role == Role.Viewer || TooManyDeletes(set)) {
                                    Correct(sender, set);   // refused: their copy goes back to the host's
                                    break;
                                }
                                Remember(set);
                                Apply(set, false);
                            }
                            ToJoiners(Msg.Changes, data);
                        }
                        else Apply(set, true);
                        break;
                }
            }
            catch (Exception e) {
                Debug.LogException(e);
            }
        }

        // ------------------------------------------------------------------ joining: the build

        private void Welcome(ulong client, HelloMessage hello) {
            if (!string.IsNullOrEmpty(hello.playerId) && banned.Contains(hello.playerId)) {
                Send(client, Msg.Removed, Json(new TextMessage { text = "The owner removed you from this shared build." }));
                RemoveLater(hello.playerId);
                return;
            }
            if (!seatOf.TryGetValue(client, out var seat)) {
                seat = nextSeat++;
                seatOf[client] = seat;
            }
            var block = nextBlock;
            nextBlock += IdBlock;
            people.RemoveAll(p => p.seat == seat);
            var key = hello.playerId ?? "";
            if (!roleOf.TryGetValue(key, out var role)) roleOf[key] = role = (int)JoinAs;
            blockOf[seat] = block + 1;
            people.Add(new Person { seat = seat, name = NameFilter.Shown(hello.name), playerId = hello.playerId, role = role });
            Send(client, Msg.Welcome, Pack(new WelcomeMessage { seat = seat, idStart = block + 1, build = ModelExport.BuildName() }));
            SendRoster();
            ActionLog.Write("online", hello.name + " joined the shared build (seat " + seat + ")");
            Changed?.Invoke();
        }

        /// <summary>The header and the whole build file (with its custom parts).</summary>
        private static byte[] Pack(WelcomeMessage header) {
            var temp = Path.Combine(Application.temporaryCachePath, "shared build.pbb");
            var data = SceneBuild.ToBuildData();
            data.name = header.build;
            BuildFile.Write(temp, data);
            var file = File.ReadAllBytes(temp);
            File.Delete(temp);
            var head = Json(header);
            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream)) {
                w.Write(head.Length);
                w.Write(head);
                w.Write(file);
            }
            return stream.ToArray();
        }

        private void Welcomed(byte[] data, bool reload) {
            using var stream = new MemoryStream(data);
            using var r = new BinaryReader(stream);
            var head = FromJson<WelcomeMessage>(r.ReadBytes(r.ReadInt32()));
            var file = r.ReadBytes(data.Length - (int)stream.Position);
            var temp = Path.Combine(Application.temporaryCachePath, "joined build.pbb");
            File.WriteAllBytes(temp, file);
            var build = BuildFile.Read(temp);
            File.Delete(temp);
            if (build == null) {
                _ = Leave("Couldn't open the shared build.");
                return;
            }
            if (!reload) Seat = head.seat;
            applying = true;
            try {
                // An unsaved copy (no file: saving asks where, autosave leaves the joiner's own builds alone).
                var manager = FindAnyObjectByType<BuildsManager>();
                if (manager != null) manager.LoadRecovered(build, null);
                else SceneBuild.GenerateBuild(build);
            }
            finally {
                applying = false;
            }
            if (!reload) {
                Timeline.UseIdsFrom(head.idStart);
                myIdStart = head.idStart;
            }
            pending.Clear();
            pendingOwn.Clear();
            othersSince.Clear();
            Loading = false;
            Changed?.Invoke();
        }

        // The host opened another build: everyone gets it. A joiner who opens one leaves.
        private void OnBuildOpened(BuildData data) {
            if (applying) return;
            if (Seat == 0) {
                nextBlock = Mathf.Max(nextBlock, (Timeline.MaxUid() / IdBlock + 1) * IdBlock);
                Timeline.UseIdsFrom(nextBlock + 1);
                nextBlock += IdBlock;
                ToJoiners(Msg.Reload, Pack(new WelcomeMessage { seat = -1, build = ModelExport.BuildName() }));
            }
            else if (!Loading) _ = Leave("You opened another build, so you left the shared one.");
        }

        private void SendRoster() {
            if (Seat != 0) return;
            ToJoiners(Msg.Roster, Json(new RosterMessage { people = people.ToArray(), deleteLimit = DeleteLimit }));
            ShowPeers();
        }

        // ------------------------------------------------------------------ changes

        private void OnLocalChange(IReadOnlyCollection<int> uids) {
            if (applying || Loading || takingBack) return;
            if (Seat > 0 && Me != null) {
                if (Me.Role == Role.Viewer) {
                    TakeBack("You're a viewer in this shared build, so your change was undone. The owner can make you an editor.");
                    return;
                }
                if (DeleteLimit > 0) {
                    var removed = uids.Where(uid => Timeline.Find(uid) == null && !Mine(uid)).ToArray();
                    if (removed.Length > DeleteLimit) {
                        TakeBack("Deleting " + removed.Length + " parts at once needs the owner's OK. They've been asked, and the parts are back until then.");
                        Send(NetworkManager.ServerClientId, Msg.DeleteAsk, Json(new DeleteAskMessage { seat = Seat, uids = removed }));
                        return;
                    }
                }
            }
            if (pending.Count == 0) sendAt = Time.unscaledTime + SendDelay;
            foreach (var uid in uids) pending.Add(uid);
        }

        // Changes wait a moment before going out: an undo moves parts back over 0.25 s (DOTween), and quick edits go together.
        private const float SendDelay = 0.3f;
        private float sendAt;

        private void SendChanges() {
            if (pending.Count == 0 || Seat < 0 || Time.unscaledTime < sendAt) return;
            var changes = new List<Change>();
            foreach (var uid in pending) {
                var change = MakeChange(uid, ++mySeq);
                if (Seat != 0) {
                    pendingOwn[uid] = change.seq;
                    othersSince.Remove(uid);
                }
                changes.Add(change);
            }
            pending.Clear();
            var data = Json(new ChangeSet { seat = Seat, changes = changes.ToArray() });
            if (Seat == 0) ToJoiners(Msg.Changes, data);
            else Send(NetworkManager.ServerClientId, Msg.Changes, data);
        }

        /// <summary>The part with this uid as it is now (or gone).</summary>
        private static Change MakeChange(int uid, int seq) {
            var part = Timeline.Find(uid);
            var change = new Change { uid = uid, seq = seq, gone = part == null };
            if (part != null) {
                change.part = SceneBuild.PartData(part);
                var custom = Custom.CustomParts.Find(change.part.partId);
                if (custom != null) change.custom = JsonUtility.ToJson(custom);
            }
            return change;
        }

        /// <summary>Changes into this build. <paramref name="echo"/>: from the host, where this computer's own come back.
        /// Seat -1: the host putting this computer's copy back (a refused change).</summary>
        private void Apply(ChangeSet set, bool echo) {
            if (Loading) return;
            var build = new BuildData { version = Application.version };
            var by = set.seat >= 0 && set.seat != Seat ? people.FirstOrDefault(p => p.seat == set.seat)?.name : null;
            applying = true;
            try {
                foreach (var c in set.changes) {
                    if (set.seat == -1) {
                        pendingOwn.Remove(c.uid);
                        othersSince.Remove(c.uid);
                    }
                    else if (echo && set.seat == Seat) {
                        // my own change back: skip it unless someone else changed the part since (then the host's order wins)
                        if (pendingOwn.TryGetValue(c.uid, out var latest) && c.seq < latest) continue;
                        pendingOwn.Remove(c.uid);
                        if (!othersSince.Remove(c.uid)) continue;
                    }
                    else if (echo && pendingOwn.ContainsKey(c.uid)) othersSince.Add(c.uid);
                    ApplyOne(c, build, by);
                }
            }
            finally {
                applying = false;
            }
            pending.Clear();   // (what applying changed isn't this computer's change)
            ShowPeers();
        }

        private static void ApplyOne(Change c, BuildData build, string by) {
            var existing = Timeline.Find(c.uid);
            if (c.gone || c.part == null) {
                if (existing != null) Remove(existing);
            }
            else {
                if (!string.IsNullOrEmpty(c.custom)) {
                    try {
                        var custom = JsonUtility.FromJson<Custom.CustomPartData>(c.custom);
                        if (custom != null && !string.IsNullOrEmpty(custom.key)) Custom.CustomParts.AddFromBuild(custom, "others");
                    }
                    catch (Exception e) { Debug.LogWarning("[Build together] A custom part: " + e.Message); }
                }
                var same = existing != null && SameExceptPose(SceneBuild.PartData(existing), c.part);
                if (same) existing.transform.SetPositionAndRotation(c.part.GetPos(), c.part.GetRot());
                else {
                    if (existing != null) Remove(existing);
                    SceneBuild.GeneratePart(c.part, build, true);
                }
            }
            Timeline.Absorb(c.uid, by);
        }

        private static bool SameExceptPose(ObjectData a, ObjectData b) =>
            a.partId == b.partId && (a.states ?? "") == (b.states ?? "") && (a.colors ?? "") == (b.colors ?? "")
            && Math.Abs(a.rColor - b.rColor) < 0.004 && Math.Abs(a.gColor - b.gColor) < 0.004 && Math.Abs(a.bColor - b.bColor) < 0.004;

        private static void Remove(GameObject part) {
            part.SetActive(false);
            Destroy(part);
        }

        // ------------------------------------------------------------------ roles, limits, roll-back (build 105)

        private bool Mine(int uid) => myIdStart > 0 && uid >= myIdStart && uid < myIdStart + IdBlock - 1;

        private void TakeBack(string say) {
            takeBack = true;
            takeBackSay = say;
        }

        /// <summary>The host: an editor's set deletes more parts they didn't place than the limit.</summary>
        private bool TooManyDeletes(ChangeSet set) {
            if (DeleteLimit <= 0) return false;
            blockOf.TryGetValue(set.seat, out var start);
            var count = set.changes.Count(c => c.gone && Timeline.Find(c.uid) != null && !(start > 0 && c.uid >= start && c.uid < start + IdBlock - 1));
            return count > DeleteLimit;
        }

        /// <summary>The host: sends a refused set's parts back to the sender as they are here.</summary>
        private void Correct(ulong client, ChangeSet set) {
            var fix = new ChangeSet { seat = -1, changes = set.changes.Select(c => MakeChange(c.uid, 0)).ToArray() };
            Send(client, Msg.Changes, Json(fix));
        }

        /// <summary>The host: each part as it was before this person first changed it (for undoing their changes).</summary>
        private void Remember(ChangeSet set) {
            if (!before.TryGetValue(set.seat, out var map)) before[set.seat] = map = new Dictionary<int, Change>();
            foreach (var c in set.changes)
                if (!map.ContainsKey(c.uid)) map[c.uid] = MakeChange(c.uid, 0);
        }

        /// <summary>How many parts this person changed (that the owner could put back).</summary>
        public static int ChangedCount(int seat) => Current != null && Current.before.TryGetValue(seat, out var map) ? map.Count : 0;

        /// <summary>The owner: someone's role.</summary>
        public static void SetRole(int seat, Role role) {
            var bt = Current;
            if (!IsHost || seat == 0 || role == Role.Owner) return;
            var person = bt.people.FirstOrDefault(p => p.seat == seat);
            if (person == null) return;
            person.role = (int)role;
            if (person.playerId != null) bt.roleOf[person.playerId] = (int)role;
            ActionLog.Write("online", "made " + person.name + " " + RoleNames[(int)role].ToLowerInvariant());
            bt.SendRoster();
            Changed?.Invoke();
        }

        /// <summary>The owner: how many parts editors delete at once without asking (0: no limit).</summary>
        public static void SetDeleteLimit(int limit) {
            DeleteLimitSetting = limit;
            if (!IsHost) return;
            Current.DeleteLimit = limit;
            Current.SendRoster();
            Changed?.Invoke();
        }

        /// <summary>The owner: takes someone out of the session (<paramref name="ban"/>: they can't come back to it).</summary>
        public static void RemovePerson(int seat, bool ban) {
            var bt = Current;
            if (!IsHost || seat == 0) return;
            var person = bt.people.FirstOrDefault(p => p.seat == seat);
            if (person == null) return;
            if (ban && !string.IsNullOrEmpty(person.playerId)) bt.banned.Add(person.playerId);
            var text = ban ? "The owner removed you from this shared build." : "The owner removed you from this shared build. You can join again with its code.";
            foreach (var client in bt.seatOf.Where(kv => kv.Value == seat).Select(kv => kv.Key).ToList())
                Send(client, Msg.Removed, Json(new TextMessage { text = text }));
            bt.RemoveLater(person.playerId);
            ActionLog.Write("online", (ban ? "banned " : "removed ") + person.name + " from the shared build");
        }

        // (they leave on the message; taking them out of the session as well makes sure)
        private async void RemoveLater(string playerId) {
            if (string.IsNullOrEmpty(playerId) || session == null) return;
            await Task.Delay(1500);
            try {
                if (session != null && session.IsHost && session.Players.Any(p => p.Id == playerId)) await session.AsHost().RemovePlayerAsync(playerId);
            }
            catch (Exception e) { Debug.LogWarning("[Build together] Removing a player: " + e.Message); }
        }

        /// <summary>The owner: puts every part this person changed back as it was before (a version is saved first).</summary>
        public static void RollBack(int seat) {
            var bt = Current;
            if (!IsHost || !bt.before.TryGetValue(seat, out var map) || map.Count == 0) return;
            var name = bt.people.FirstOrDefault(p => p.seat == seat)?.name ?? "someone";
            Versions.Save("Before undoing " + name + "'s changes");
            var build = new BuildData { version = Application.version };
            bt.applying = true;
            try {
                foreach (var c in map.Values) ApplyOne(c, build, "undoing " + name);
            }
            finally {
                bt.applying = false;
            }
            bt.pending.Clear();
            bt.ToJoiners(Msg.Changes, Json(new ChangeSet { seat = 0, changes = map.Keys.Select(uid => MakeChange(uid, 0)).ToArray() }));
            bt.before.Remove(seat);
            ActionLog.Write("online", "undid " + name + "'s changes (" + map.Count + " parts)");
            Changed?.Invoke();
        }

        /// <summary>The host: an editor asks to delete more parts than the limit. The owner sees them and decides.</summary>
        private void AskOwner(ulong client, DeleteAskMessage ask) {
            var who = people.FirstOrDefault(p => p.seat == ask.seat);
            var parts = (ask.uids ?? Array.Empty<int>()).Select(Timeline.Find).Where(p => p != null).ToList();
            if (who == null || parts.Count == 0) return;
            const string key = "deleteask";
            Motion.Highlights.Set(key, parts, new Color(1f, 0.3f, 0.3f), true);
            var dialog = Interface.Dialog.Open("Delete " + parts.Count + " parts?", new Vector2(460f, 220f));
            Interface.Ui.Column(dialog.Body, 8f);
            var words = Interface.Ui.Text(dialog.Body, "Text", who.name + " wants to delete " + parts.Count + " parts (outlined in red). Editors delete up to "
                + DeleteLimit + " at once without asking.", Interface.Theme.FontBody, Interface.Theme.TextDim);
            words.textWrappingMode = TMPro.TextWrappingModes.Normal;
            words.Size(-1, 66f);
            var answered = false;
            dialog.OnClose = () => {
                Motion.Highlights.Clear(key);
                if (!answered) Send(client, Msg.Notice, Json(new TextMessage { text = "The owner didn't allow deleting those " + parts.Count + " parts." }));
            };
            Interface.Ui.Button(dialog.Footer, "Refuse", "Don't allow", dialog.Close, false, 6f).Size(-1, 34f);
            Interface.Ui.Button(dialog.Footer, "Allow", "Delete them", () => {
                answered = true;
                var alive = parts.Where(p => p != null && !p.IsDeleted()).ToList();
                if (alive.Count > 0) {
                    // one undo step of the owner's (their timeline sends it on to everyone)
                    StateSystems.StateSystem.AddElements(alive.Select(p => (StateSystems.IElement)new StateSystems.ObjectElement(p)).ToList());
                    foreach (var p in alive) new StateSystems.ObjectElement(p).ApplyExistence(false);
                    StateSystems.StateSystem.AddState(new StateSystems.State(alive.Select(p => (StateSystems.IElement)new StateSystems.ObjectElement(p)).ToList()));
                }
                ActionLog.Write("online", "allowed " + who.name + " to delete " + alive.Count + " parts");
                dialog.Close();
            }, true, 6f).Size(-1, 34f);
        }

        // ------------------------------------------------------------------ who's here

        // V2 (polish): sent 10 times a second while the camera or the pointer moves (and once a second anyway): the
        // selected part, the camera and the point under the mouse, so the others see where each person is.
        private Vector3 sentCamera, sentPointer;
        private Quaternion sentTurn;
        private bool sentPointing;
        private float sentAt;

        private void SendPresence() {
            if (Seat < 0 || Time.unscaledTime < presenceAt) return;
            presenceAt = Time.unscaledTime + 0.1f;
            var part = Tools.SelectTool.SelectedPart;
            var selected = part != null && part.TryGetComponent(out SavedObject saved) ? Timeline.IdOf(saved) : 0;
            var view = Camera.main;
            var cameraAt = view != null ? view.transform.position : Vector3.zero;
            var turn = view != null ? view.transform.rotation : Quaternion.identity;
            var pointing = PointerPoint(view, out var pointer);
            var moved = (cameraAt - sentCamera).sqrMagnitude > 0.01f || Quaternion.Angle(turn, sentTurn) > 0.5f
                        || pointing != sentPointing || (pointing && (pointer - sentPointer).sqrMagnitude > 0.0025f);
            if (selected == lastSelected && !moved && Time.unscaledTime - sentAt < 1f) return;
            var selectionChanged = selected != lastSelected;
            lastSelected = selected;
            sentCamera = cameraAt;
            sentTurn = turn;
            sentPointer = pointer;
            sentPointing = pointing;
            sentAt = Time.unscaledTime;
            var me = people.FirstOrDefault(p => p.seat == Seat);
            if (me != null) me.selected = selected;
            var data = Json(new PresenceMessage { seat = Seat, selected = selected, camera = cameraAt, turn = turn, pointer = pointer, pointing = pointing });
            if (Seat == 0) ToJoiners(Msg.Presence, data, false);
            else Send(NetworkManager.ServerClientId, Msg.Presence, data, false);
            if (selectionChanged) Changed?.Invoke();
        }

        // The point on the build (or the floor) under the mouse; false when it's over the interface or off the view.
        private static bool PointerPoint(Camera view, out Vector3 point) {
            point = Vector3.zero;
            if (view == null || MouseInput.overUI) return false;
            var mouse = (Vector2)MouseInput.Position;
            if (mouse.x < 0f || mouse.y < 0f || mouse.x > Screen.width || mouse.y > Screen.height) return false;
            var ray = view.ScreenPointToRay(mouse);
            const int skip = (1 << 2) | (1 << 5) | (1 << 8) | (1 << 9) | (1 << 11) | (1 << 12);
            if (Physics.Raycast(ray, out var hit, 5000f, ~skip, QueryTriggerInteraction.Ignore)) {
                point = hit.point;
                return true;
            }
            if (Mathf.Abs(ray.direction.y) > 1e-4f) {
                var t = -ray.origin.y / ray.direction.y;
                if (t > 0f && t < 5000f) {
                    point = ray.origin + ray.direction * t;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Everyone else's selected part outlined in their color.</summary>
        private void ShowPeers() {
            foreach (var p in people) {
                var key = "peer" + p.seat;
                var part = p.seat != Seat && p.selected != 0 ? Timeline.Find(p.selected) : null;
                if (part != null) Motion.Highlights.Set(key, new[] { part }, p.Color, false);
                else Motion.Highlights.Clear(key);
            }
        }
    }
}
