using System.Collections.Generic;
using System.Linq;
using Protobot.Builds;
using Protobot.Motion;
using UnityEngine;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import with mates): parts the CAD file holds together where Protobot can't put a screw: rigid
    /// mates between parts with no holes lined up, and parts a file without mates just has touching. They're held as
    /// modelled: one piece when moved, one body in the simulation (`Sandbox`, `Linkage.Analyze`, gear trains), no screw
    /// made up. Saved in both parts' state as "held:uid,uid" (the parts' lasting ids, `Timeline.IdOf`).
    /// An axle the importer added (the file had none: teams rarely draw them) is "kept" with what it goes through: it
    /// moves with them, but doesn't fasten them (the gears on it turn in the channels): "kept:uid,uid".
    /// A pivot the mates make where no screw or axle can go (no holes on its line): the two parts turn about that line
    /// as a joint screw would let them: "cadpin:uid/x,y,z,dx,dy,dz|..." (the line in the part's own frame).
    /// The Inspect tab lists held joints so the user can put real screws in.</summary>
    public class CadHold : MonoBehaviour {
        public const string HeldKey = "held", KeptKey = "kept", PinKey = "cadpin";

        private static CadHold host;
        private static readonly HashSet<(int, int)> held = new(), kept = new();
        private static readonly List<(GameObject a, GameObject b)> links = new();
        private static readonly List<(GameObject a, GameObject b, Vector3 point, Vector3 axis)> pins = new();   // point/axis in a's frame
        private static long version = -1;
        private static int nextCheck;
        private static bool dirty = true;

        [RuntimeInitializeOnLoadMethod]
        private static void Install() {
            if (host != null) return;
            var go = new GameObject("CAD Holds") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            host = go.AddComponent<CadHold>();
        }

        private static (int, int) Key(GameObject a, GameObject b) {
            int x = a.GetInstanceID(), y = b.GetInstanceID();
            return x < y ? (x, y) : (y, x);
        }

        /// <summary>Whether the two parts are held together as modelled (rigid, no screw).</summary>
        public static bool IsHeld(GameObject a, GameObject b) => a != null && b != null && held.Contains(Key(a, b));

        /// <summary>Whether an added axle is kept with a part it goes through (moves with it, doesn't fasten it).</summary>
        public static bool IsKept(GameObject a, GameObject b) => a != null && b != null && kept.Contains(Key(a, b));

        /// <summary>Every pair held as modelled now (for the simulation and the Inspect tab).</summary>
        public static IEnumerable<(GameObject a, GameObject b)> HeldPairs() {
            Refresh();
            return links.Where(l => l.a != null && l.b != null && held.Contains(Key(l.a, l.b)));
        }

        /// <summary>Every pivot without a screw now: the two parts and the line they turn about (world).</summary>
        public static IEnumerable<(GameObject a, GameObject b, Vector3 point, Vector3 axis)> Pins() {
            Refresh();
            foreach (var (a, b, p, d) in pins)
                if (a != null && b != null) yield return (a, b, a.transform.TransformPoint(p), a.transform.TransformDirection(d).normalized);
        }

        /// <summary>Whether the two parts turn on a pivot without a screw.</summary>
        public static bool IsPinned(GameObject a, GameObject b) {
            Refresh();
            return a != null && b != null && pins.Any(p => (p.a == a && p.b == b) || (p.a == b && p.b == a));
        }

        /// <summary>A pivot between two parts about a line (world) with no screw: saved in both parts' state.</summary>
        public static void Pin(GameObject a, GameObject b, Vector3 point, Vector3 axis) {
            if (a == null || b == null || a == b) return;
            var sa = a.GetComponent<SavedObject>();
            var sb = b.GetComponent<SavedObject>();
            if (sa == null || sb == null) return;
            AddPin(a, Timeline.IdOf(sb), point, axis);
            AddPin(b, Timeline.IdOf(sa), point, axis);
            dirty = true;
        }

        private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

        private static List<(int id, Vector3 point, Vector3 axis)> PinsOf(GameObject part) {
            var list = new List<(int, Vector3, Vector3)>();
            var token = Dynamics.Token(part, PinKey);
            if (string.IsNullOrEmpty(token)) return list;
            foreach (var entry in token.Split('|')) {
                var halves = entry.Split('/');
                if (halves.Length != 2 || !int.TryParse(halves[0], System.Globalization.NumberStyles.Integer, Inv, out var id)) continue;
                var n = halves[1].Split(',');
                if (n.Length != 6) continue;
                var v = new float[6];
                var ok = true;
                for (var i = 0; i < 6; i++) ok &= float.TryParse(n[i], System.Globalization.NumberStyles.Float, Inv, out v[i]);
                if (ok) list.Add((id, new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], v[5])));
            }
            return list;
        }

        private static void AddPin(GameObject part, int id, Vector3 point, Vector3 axis) {
            var list = PinsOf(part).Where(p => p.id != id).ToList();
            list.Add((id, part.transform.InverseTransformPoint(point), part.transform.InverseTransformDirection(axis).normalized));
            WritePins(part, list);
        }

        private static void WritePins(GameObject part, List<(int id, Vector3 point, Vector3 axis)> list) {
            string F(float x) => x.ToString("0.#####", Inv);
            Dynamics.SetToken(part, PinKey, list.Count == 0 ? null : string.Join("|", list.Select(p => p.id.ToString(Inv) + "/" + F(p.point.x) + "," + F(p.point.y) + "," + F(p.point.z) + "," + F(p.axis.x) + "," + F(p.axis.y) + "," + F(p.axis.z))));
        }

        /// <summary>Holds two parts together (rigid) or keeps an axle with a part, saved in both parts' state.</summary>
        public static void Hold(GameObject a, GameObject b, bool rigid) {
            if (a == null || b == null || a == b) return;
            var sa = a.GetComponent<SavedObject>();
            var sb = b.GetComponent<SavedObject>();
            if (sa == null || sb == null) return;
            var key = rigid ? HeldKey : KeptKey;
            Add(a, key, Timeline.IdOf(sb));
            Add(b, key, Timeline.IdOf(sa));
            dirty = true;
        }

        /// <summary>Lets two parts go (a screw now holds them, or the user took the hold off).</summary>
        public static void Release(GameObject a, GameObject b) {
            if (a == null || b == null) return;
            var sa = a.GetComponent<SavedObject>();
            var sb = b.GetComponent<SavedObject>();
            if (sa == null || sb == null) return;
            foreach (var key in new[] { HeldKey, KeptKey }) {
                Remove(a, key, sb.uid);
                Remove(b, key, sa.uid);
            }
            WritePins(a, PinsOf(a).Where(p => p.id != sb.uid).ToList());
            WritePins(b, PinsOf(b).Where(p => p.id != sa.uid).ToList());
            dirty = true;
        }

        private static List<int> Ids(GameObject part, string key) {
            var token = Dynamics.Token(part, key);
            var ids = new List<int>();
            if (string.IsNullOrEmpty(token)) return ids;
            foreach (var s in token.Split(','))
                if (int.TryParse(s, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var id) && id > 0) ids.Add(id);
            return ids;
        }

        private static void Add(GameObject part, string key, int id) {
            var ids = Ids(part, key);
            if (ids.Contains(id)) return;
            ids.Add(id);
            Dynamics.SetToken(part, key, string.Join(",", ids.Select(i => i.ToString(System.Globalization.CultureInfo.InvariantCulture))));
        }

        private static void Remove(GameObject part, string key, int id) {
            var ids = Ids(part, key);
            if (!ids.Remove(id)) return;
            Dynamics.SetToken(part, key, ids.Count == 0 ? null : string.Join(",", ids.Select(i => i.ToString(System.Globalization.CultureInfo.InvariantCulture))));
        }

        private void Update() {
            if (!dirty && version == Dynamics.Version && Time.frameCount < nextCheck) return;
            Refresh();
        }

        /// <summary>Links the parts as their saved holds say (after opening a build, undo, a part deleted...).</summary>
        public static void Refresh() {
            if (!dirty && version == Dynamics.Version && Time.frameCount < nextCheck) return;
            dirty = false;
            version = Dynamics.Version;
            nextCheck = Time.frameCount + 60;
            var parts = Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)
                              .Where(s => s.uid > 0 && s.gameObject.activeInHierarchy && !s.gameObject.IsDeleted() && !string.IsNullOrEmpty(s.state)
                                          && (s.state.Contains(HeldKey + ":") || s.state.Contains(KeptKey + ":") || s.state.Contains(PinKey + ":"))).ToList();
            var byUid = new Dictionary<int, GameObject>();
            foreach (var s in Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None))
                if (s.uid > 0 && s.gameObject.activeInHierarchy && !s.gameObject.IsDeleted()) byUid[s.uid] = s.gameObject;
            var wantHeld = new HashSet<(int, int)>();
            var wantKept = new HashSet<(int, int)>();
            var want = new Dictionary<(int, int), (GameObject, GameObject)>();
            foreach (var s in parts) {
                foreach (var (key, set) in new[] { (HeldKey, wantHeld), (KeptKey, wantKept) })
                    foreach (var id in Ids(s.gameObject, key)) {
                        if (!byUid.TryGetValue(id, out var other) || other == s.gameObject) continue;
                        var k = Key(s.gameObject, other);
                        set.Add(k);
                        want[k] = (s.gameObject, other);
                    }
            }
            var wantPins = new List<(GameObject, GameObject, Vector3, Vector3)>();
            foreach (var s in parts)
                foreach (var (id, point, axis) in PinsOf(s.gameObject)) {
                    if (!byUid.TryGetValue(id, out var other) || other == s.gameObject) continue;
                    if (s.gameObject.GetInstanceID() > other.GetInstanceID()) continue;   // once a pair (the other side has it too)
                    wantPins.Add((s.gameObject, other, point, axis));
                    want.TryAdd(Key(s.gameObject, other), (s.gameObject, other));
                }
            foreach (var (a, b) in links.ToList()) {
                if (a == null || b == null) continue;
                if (!want.ContainsKey(Key(a, b))) GroupManager.Unlink(a, b);
            }
            links.Clear();
            held.Clear();
            kept.Clear();
            pins.Clear();
            pins.AddRange(wantPins);
            foreach (var (k, (a, b)) in want) {
                GroupManager.Link(a, b);
                links.Add((a, b));
                if (wantHeld.Contains(k)) held.Add(k);
                else if (wantKept.Contains(k)) kept.Add(k);
            }
        }
    }
}
