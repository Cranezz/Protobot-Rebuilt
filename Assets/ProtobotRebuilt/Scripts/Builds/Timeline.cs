using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Builds {
    // V2 (build 97, phase C of Docs/Team features plan.md): the build's timeline: when each part was placed, moved,
    // edited (cut, drilled, bent, recolored...) or deleted, by its stable id (SavedObject.uid, kept in the file).
    //
    // After each undo step (StateSystem.OnStateAdded, looked at once that frame is over) the build is compared with
    // what the timeline says it should be, and what's new is recorded: so every kind of change is caught, however it
    // was made. Undo hides the steps it undid (entries are tagged with their undo step), and a new action after an undo
    // drops them, as undo does. The file keeps the net timeline (BuildData.timeline): the parts still on the robot, each
    // placed and moved, as the build instructions use it; an old build without one gets its parts in file order.
    public class Timeline : MonoBehaviour {
        public enum Kind { Place, Move, Edit, Delete }

        public class Entry {
            public long time;          // unix seconds; 0: before the timeline was kept
            public Kind kind;
            public int uid;
            public string partId;
            public Vector3 position;
            public Vector3 euler;
            public string state, colors;
            public int step;           // the undo step it came with; -1: from the file (always there)
            public string by;          // V2 (build 105): who changed it, when it was someone else building together (not saved)
        }

        private static Timeline host;
        private static readonly List<Entry> entries = new();
        // What each part should be by the entries in force: its last entry (gone after a Delete).
        private static readonly Dictionary<int, Entry> expected = new();
        private static int nextUid = 1;
        private static int pendingStep = -1;
        // A build just opened settles for a moment (screws find their holes, motors color their cartridge window): until
        // the first change of the user's, or this time (unscaled), what it is counts as what the file said.
        private static float settleUntil = -1f;
        private const float SettleTime = 2f;
        // Saved to 0.001": a part counts as moved past this.
        private const float MoveTolerance = 0.003f;

        public static IReadOnlyList<Entry> Entries => entries;
        /// <summary>Changes every time the timeline does (views redraw then).</summary>
        public static int Version { get; private set; }

        [RuntimeInitializeOnLoadMethod]
        private static void Install() {
            if (host != null) return;
            var go = new GameObject("Timeline") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            host = go.AddComponent<Timeline>();
            StateSystem.OnStateAdded += _ => {
                // A new step after undos drops the undone ones (as undo itself does).
                var removed = entries.RemoveAll(e => e.step >= StateSystem.curIndex);
                if (removed > 0) Rebuild();
                pendingStep = StateSystem.curIndex;
            };
            // V2 (build 104): an undo or redo changes the parts of one step: they're this computer's changes too.
            StateSystem.OnUndo += _ => {
                Rebuild();
                ChangedBy(StateSystem.curIndex + 1);
            };
            StateSystem.OnRedo += _ => {
                Rebuild();
                ChangedBy(StateSystem.curIndex);
            };
            SceneBuild.OnGenerateBuild += Loaded;
        }

        // ------------------------------------------------------------------ building together (build 104)

        /// <summary>The parts this computer changed (placed, moved, edited, deleted, or an undo/redo put back), by uid,
        /// once it has seen them: Online/BuildTogether sends them to the others.</summary>
        public static event Action<IReadOnlyCollection<int>> LocalChange;

        private static void ChangedBy(int step) {
            var uids = new HashSet<int>(entries.Where(e => e.step == step).Select(e => e.uid));
            if (uids.Count > 0) LocalChange?.Invoke(uids);
        }

        /// <summary>A part someone else changed (put in the build by BuildTogether): what it is now is what the timeline
        /// expects, as an entry of no undo step, so it isn't taken for this computer's change.</summary>
        public static void Absorb(int uid, string by = null) {
            var part = Parts().FirstOrDefault(p => p.uid == uid);
            expected.TryGetValue(uid, out var was);
            if (part == null) {
                if (was != null && was.kind != Kind.Delete)
                    Add(new Entry { time = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), kind = Kind.Delete, uid = uid, partId = was.partId, position = was.position, euler = was.euler, step = -1, by = by });
            }
            else {
                var entry = Snapshot(part, uid, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), -1);
                entry.kind = was == null || was.kind == Kind.Delete ? Kind.Place
                    : (was.state ?? "") != (entry.state ?? "") || (was.colors ?? "") != (entry.colors ?? "") || was.partId != entry.partId ? Kind.Edit : Kind.Move;
                entry.by = by;
                Add(entry);
            }
            Version++;
        }

        /// <summary>The biggest uid in the build or its timeline.</summary>
        public static int MaxUid() => Mathf.Max(Parts().Select(p => p.uid).DefaultIfEmpty(0).Max(), entries.Select(e => e.uid).DefaultIfEmpty(0).Max(), nextUid - 1);

        /// <summary>New parts get ids from <paramref name="start"/> (each computer in a shared build has its own block).</summary>
        public static void UseIdsFrom(int start) => nextUid = Mathf.Max(1, start);

        // ------------------------------------------------------------------ ids

        /// <summary>Something else about the build changed (a version saved): saving and recovery copies follow.</summary>
        public static void Touch() => Version++;

        /// <summary>Gives copies made whole their own ids (before saving).</summary>
        public static void PrepareIds() => Unshare(Parts().ToList());

        /// <summary>The part's lasting id (given one if it has none yet).</summary>
        public static int IdOf(SavedObject part) => Uid(part);

        private static int Uid(SavedObject part) {
            if (part.uid <= 0) part.uid = nextUid++;
            return part.uid;
        }

        // ------------------------------------------------------------------ recording

        private static bool Active(Entry e) => e.step < 0 || e.step <= StateSystem.curIndex;

        private static void Rebuild() {
            expected.Clear();
            foreach (var e in entries)
                if (Active(e)) expected[e.uid] = e;
            Version++;
        }

        private void LateUpdate() {
            if (pendingStep < 0) {
                if (settleUntil > 0f) {
                    if (Time.unscaledTime < settleUntil) Settle();
                    else settleUntil = -1f;
                }
                return;
            }
            // (an undo step the opening itself made, while it settles, is settling too)
            if (settleUntil > 0f && Time.unscaledTime < settleUntil) {
                pendingStep = -1;
                Settle();
                return;
            }
            settleUntil = -1f;
            // (not while the build is put away: a game hides the parts it leaves behind, the simulation its copies)
            if (Motion.Sandbox.Running || Game.SkillsGame.Active) return;
            var step = pendingStep;
            pendingStep = -1;
            try {
                Record(step);
            }
            catch (Exception e) {
                Debug.LogWarning("[Timeline] " + e);
            }
        }

        private static IEnumerable<SavedObject> Parts() =>
            FindObjectsByType<SavedObject>(FindObjectsSortMode.None).Where(s => s.gameObject.activeInHierarchy && !s.gameObject.IsDeleted());

        private static void Record(int step) {
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var alive = new HashSet<int>();
            var added = false;
            var parts = Parts().ToList();
            Unshare(parts);
            foreach (var part in parts) {
                var uid = Uid(part);
                alive.Add(uid);
                var entry = Snapshot(part, uid, now, step);
                if (!expected.TryGetValue(uid, out var was) || was.kind == Kind.Delete) entry.kind = Kind.Place;
                else if ((was.state ?? "") != (entry.state ?? "") || (was.colors ?? "") != (entry.colors ?? "")) entry.kind = Kind.Edit;
                else if (Vector3.Distance(was.position, entry.position) > MoveTolerance || Quaternion.Angle(Quaternion.Euler(was.euler), Quaternion.Euler(entry.euler)) > 0.05f)
                    entry.kind = Kind.Move;
                else continue;
                Add(entry);
                added = true;
            }
            foreach (var (uid, was) in expected.ToList())
                if (was.kind != Kind.Delete && !alive.Contains(uid)) {
                    Add(new Entry { time = now, kind = Kind.Delete, uid = uid, partId = was.partId, position = was.position, euler = was.euler, step = step });
                    added = true;
                }
            if (added) {
                Version++;
                ChangedBy(step);   // V2 (build 104)
            }
        }

        // A part copied whole (Instantiate: the Mirror tool, some copies) carries its original's uid: the one where the
        // timeline expects it keeps it, the others get their own.
        private static void Unshare(List<SavedObject> parts) {
            foreach (var group in parts.Where(p => p.uid > 0).GroupBy(p => p.uid).Where(g => g.Count() > 1)) {
                expected.TryGetValue(group.Key, out var was);
                var keep = was == null ? group.First() : group.OrderBy(p => Vector3.Distance(p.transform.position, was.position)).First();
                foreach (var part in group)
                    if (part != keep) part.uid = nextUid++;
            }
        }

        // While a build settles: each part's last entry takes what the part is now (no new entries).
        private static void Settle() {
            foreach (var part in Parts()) {
                var uid = Uid(part);
                if (!expected.TryGetValue(uid, out var was) || was.kind == Kind.Delete) continue;
                var now = Snapshot(part, uid, was.time, was.step);
                was.position = now.position;
                was.euler = now.euler;
                was.state = now.state;
                was.colors = now.colors;
            }
        }

        private static void Add(Entry entry) {
            entries.Add(entry);
            expected[entry.uid] = entry;
        }

        private static Entry Snapshot(SavedObject part, int uid, long time, int step) {
            var t = part.transform;
            var renderer = part.GetComponent<Renderer>();
            string colors = null;
            if (renderer != null) {
                var materials = renderer.sharedMaterials;
                colors = string.Join(",", materials.Select(m => m != null && m.HasProperty("_Color") ? ColorUtility.ToHtmlStringRGB(m.color) : ""));
            }
            return new Entry {
                time = time, uid = uid, partId = part.id, position = t.position, euler = t.eulerAngles,
                state = part.state, colors = colors, step = step,
            };
        }

        // ------------------------------------------------------------------ the file

        /// <summary>The net timeline for the file: the parts still in the build, each placed (then moved, edited).</summary>
        public static string Serialize() {
            var alive = new HashSet<int>(Parts().Select(Uid));
            var sb = new StringBuilder();
            var inv = CultureInfo.InvariantCulture;
            string F(float v) => v.ToString("0.###", inv);
            foreach (var e in entries) {
                if (!Active(e) || e.kind == Kind.Delete || !alive.Contains(e.uid)) continue;
                sb.Append(e.time.ToString(inv)).Append('\t').Append(e.kind.ToString()[0]).Append('\t').Append(e.uid.ToString(inv)).Append('\t')
                  .Append(e.kind == Kind.Place ? e.partId : "").Append('\t')
                  .Append(F(e.position.x)).Append(',').Append(F(e.position.y)).Append(',').Append(F(e.position.z)).Append('\t')
                  .Append(e.euler.x.ToString("0.##", inv)).Append(',').Append(e.euler.y.ToString("0.##", inv)).Append(',').Append(e.euler.z.ToString("0.##", inv)).Append('\t')
                  .Append(e.kind == Kind.Move ? "" : Clean(e.state)).Append('\t')
                  .Append(e.kind == Kind.Move ? "" : Clean(e.colors)).Append('\n');
            }
            return sb.ToString();
        }

        private static string Clean(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace('\t', ' ').Replace('\n', ' ');

        private static List<Entry> Parse(string text) {
            var list = new List<Entry>();
            if (string.IsNullOrEmpty(text)) return list;
            var inv = CultureInfo.InvariantCulture;
            var last = new Dictionary<int, Entry>();
            foreach (var line in text.Split('\n')) {
                var f = line.Split('\t');
                if (f.Length < 8) continue;
                try {
                    var uid = int.Parse(f[2], inv);
                    var kind = f[1] == "P" ? Kind.Place : f[1] == "M" ? Kind.Move : f[1] == "E" ? Kind.Edit : Kind.Delete;
                    var p = f[4].Split(',').Select(v => float.Parse(v, inv)).ToArray();
                    var r = f[5].Split(',').Select(v => float.Parse(v, inv)).ToArray();
                    last.TryGetValue(uid, out var before);
                    var e = new Entry {
                        time = long.Parse(f[0], inv), kind = kind, uid = uid,
                        partId = f[3] != "" ? f[3] : before?.partId,
                        position = new Vector3(p[0], p[1], p[2]), euler = new Vector3(r[0], r[1], r[2]),
                        // (a move keeps what the part was before)
                        state = kind == Kind.Move ? before?.state : f[6], colors = kind == Kind.Move ? before?.colors : f[7],
                        step = -1,
                    };
                    list.Add(e);
                    last[uid] = e;
                }
                catch (Exception ex) {
                    Debug.LogWarning("[Timeline] a line couldn't be read: " + ex.Message);
                }
            }
            return list;
        }

        // A build was opened (or a new one made): its timeline, its parts' ids.
        private static void Loaded(BuildData data) {
            entries.Clear();
            expected.Clear();
            pendingStep = -1;
            entries.AddRange(Parse(data.timeline));
            var parts = Parts().ToList();
            nextUid = Mathf.Max(1, parts.Count == 0 ? 1 : parts.Max(p => p.uid) + 1, entries.Count == 0 ? 1 : entries.Max(e => e.uid) + 1);
            // A part the timeline doesn't know (an old build, or one saved before it was kept): placed before it began,
            // in the file's order.
            var known = new HashSet<int>(entries.Select(e => e.uid));
            foreach (var part in parts) {
                var uid = Uid(part);
                if (known.Contains(uid)) continue;
                var e = Snapshot(part, uid, 0, -1);
                e.kind = Kind.Place;
                entries.Insert(entries.Count(x => x.time == 0), e);   // (after the other unknown-time ones)
            }
            Rebuild();
            settleUntil = Time.unscaledTime + SettleTime;
        }

        /// <summary>The part with this uid in the build now, or null.</summary>
        public static GameObject Find(int uid) => Parts().FirstOrDefault(p => p.uid == uid)?.gameObject;
    }
}
