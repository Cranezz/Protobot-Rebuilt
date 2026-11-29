using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Protobot.Builds;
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
    // outlined in their color on the others' screens. Roles, limits and roll-backs are the next slice.
    public class BuildTogether : MonoBehaviour {
        public const string SessionType = "build";
        private const string Channel = "protobot.build";
        private const int ChunkSize = 1000, IdBlock = 1_000_000;
        private enum Msg : byte { Hello = 1, Welcome = 2, Changes = 3, Roster = 4, Presence = 5, Chunk = 6, Reload = 7 }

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

        [Serializable] public class Person {
            public int seat;
            public string name, playerId;
            public int selected;           // the uid of the part they have selected (0: none)
            public Color Color => Colors[seat % Colors.Length];
        }

        [Serializable] private class RosterMessage { public Person[] people; }
        [Serializable] private class HelloMessage { public string name, playerId; }
        [Serializable] private class WelcomeMessage { public int seat, idStart; public string build; }
        [Serializable] private class PresenceMessage { public int seat, selected; }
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

        // ------------------------------------------------------------------ starting, joining, leaving

        /// <summary>Shares the open build; null when it worked, else what went wrong.</summary>
        public static async Task<string> Share() {
            if (Active) return null;
            if (MatchSessions.Current != null) return "Leave the match first: a match and a shared build can't both run.";
            if (!AgeCheck.Ready) return AgeCheck.NotReady;
            if (!await OnlineServices.Start()) return OnlineServices.Problem;
            Prepare();
            try {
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
                var session = await MultiplayerService.Instance.CreateSessionAsync(options);
                var bt = Start(session);
                bt.Seat = 0;
                bt.nextBlock = (Timeline.MaxUid() / IdBlock + 1) * IdBlock;
                Timeline.UseIdsFrom(bt.nextBlock + 1);   // the host's own block too
                bt.nextBlock += IdBlock;
                bt.people.Add(new Person { seat = 0, name = OnlineServices.Name, playerId = OnlineServices.PlayerId });
                ActionLog.Write("online", "sharing the build, code " + session.Code);
                Changed?.Invoke();
                return null;
            }
            catch (Exception e) {
                Debug.LogWarning("[Build together] Couldn't share: " + e);
                return "Couldn't share the build: " + OnlineServices.Explain(e);
            }
        }

        /// <summary>Joins a shared build by its code; null when it worked (the build comes a moment later).</summary>
        public static async Task<string> Join(string code) {
            if (Active) await Leave(null);
            if (MatchSessions.Current != null) return "Leave the match first: a match and a shared build can't both run.";
            if (!AgeCheck.Ready) return AgeCheck.NotReady;
            if (!await OnlineServices.Start()) return OnlineServices.Problem;
            Prepare();
            try {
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
                return "Couldn't join: " + OnlineServices.Explain(e);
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

        private static void Prepare() {
            var net = MatchSessions.Network();
            net.NetworkConfig.ConnectionData = System.Text.Encoding.UTF8.GetBytes(OnlineServices.PlayerId ?? "");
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
            return bt;
        }

        private void OnRemoved() {
            if (Current != this) return;
            Stop();
            Interface.Interface.Say(Seat == 0 ? "The shared build ended." : "The host stopped sharing. The build stays open here as an unsaved copy.", false);
        }

        private void Stop() {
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
                        people.Clear();
                        people.AddRange(roster.people ?? Array.Empty<Person>());
                        ShowPeers();
                        Changed?.Invoke();
                        break;
                    case Msg.Presence:
                        var presence = FromJson<PresenceMessage>(data);
                        if (host) ToJoiners(Msg.Presence, data, false);
                        var who = people.FirstOrDefault(p => p.seat == presence.seat);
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
                            if (set.seat != 0) Apply(set, false);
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
            if (!seatOf.TryGetValue(client, out var seat)) {
                seat = nextSeat++;
                seatOf[client] = seat;
            }
            var block = nextBlock;
            nextBlock += IdBlock;
            people.RemoveAll(p => p.seat == seat);
            people.Add(new Person { seat = seat, name = NameFilter.Shown(hello.name), playerId = hello.playerId });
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
            if (!reload) Timeline.UseIdsFrom(head.idStart);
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
            ToJoiners(Msg.Roster, Json(new RosterMessage { people = people.ToArray() }));
            ShowPeers();
        }

        // ------------------------------------------------------------------ changes

        private void OnLocalChange(IReadOnlyCollection<int> uids) {
            if (applying || Loading) return;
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
                var part = Timeline.Find(uid);
                var change = new Change { uid = uid, seq = ++mySeq, gone = part == null };
                if (part != null) {
                    change.part = SceneBuild.PartData(part);
                    var custom = Custom.CustomParts.Find(change.part.partId);
                    if (custom != null) change.custom = JsonUtility.ToJson(custom);
                }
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

        /// <summary>Changes into this build. <paramref name="echo"/>: from the host, where this computer's own come back.</summary>
        private void Apply(ChangeSet set, bool echo) {
            if (Loading) return;
            var build = new BuildData { version = Application.version };
            applying = true;
            try {
                foreach (var c in set.changes) {
                    if (echo && set.seat == Seat) {
                        // my own change back: skip it unless someone else changed the part since (then the host's order wins)
                        if (pendingOwn.TryGetValue(c.uid, out var latest) && c.seq < latest) continue;
                        pendingOwn.Remove(c.uid);
                        if (!othersSince.Remove(c.uid)) continue;
                    }
                    else if (echo && pendingOwn.ContainsKey(c.uid)) othersSince.Add(c.uid);
                    ApplyOne(c, build);
                }
            }
            finally {
                applying = false;
            }
            pending.Clear();   // (what applying changed isn't this computer's change)
            ShowPeers();
        }

        private static void ApplyOne(Change c, BuildData build) {
            var existing = Timeline.Find(c.uid);
            if (c.gone || c.part == null) {
                if (existing != null) Remove(existing);
            }
            else {
                if (!string.IsNullOrEmpty(c.custom)) {
                    try {
                        var custom = JsonUtility.FromJson<Custom.CustomPartData>(c.custom);
                        if (custom != null && !string.IsNullOrEmpty(custom.key)) Custom.CustomParts.AddFromBuild(custom);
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
            Timeline.Absorb(c.uid);
        }

        private static bool SameExceptPose(ObjectData a, ObjectData b) =>
            a.partId == b.partId && (a.states ?? "") == (b.states ?? "") && (a.colors ?? "") == (b.colors ?? "")
            && Math.Abs(a.rColor - b.rColor) < 0.004 && Math.Abs(a.gColor - b.gColor) < 0.004 && Math.Abs(a.bColor - b.bColor) < 0.004;

        private static void Remove(GameObject part) {
            part.SetActive(false);
            Destroy(part);
        }

        // ------------------------------------------------------------------ who's here

        private void SendPresence() {
            if (Seat < 0 || Time.unscaledTime < presenceAt) return;
            presenceAt = Time.unscaledTime + 0.2f;
            var part = Tools.SelectTool.SelectedPart;
            var selected = part != null && part.TryGetComponent(out SavedObject saved) ? Timeline.IdOf(saved) : 0;
            if (selected == lastSelected) return;
            lastSelected = selected;
            var me = people.FirstOrDefault(p => p.seat == Seat);
            if (me != null) me.selected = selected;
            var data = Json(new PresenceMessage { seat = Seat, selected = selected });
            if (Seat == 0) ToJoiners(Msg.Presence, data, false);
            else Send(NetworkManager.ServerClientId, Msg.Presence, data, false);
            Changed?.Invoke();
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
