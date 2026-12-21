using System.Collections.Generic;
using System.Linq;
using Protobot.Builds;
using Protobot.Motion;
using UnityEngine;

namespace Protobot.Interface {
    // V2 (build 100): an order to build the parts that have no recorded history (a build saved before the timeline, or
    // made by a script): their entries come in file order, which is no order at all (screws before the channels they
    // go through). As a team builds: the biggest piece of structure first, then whatever joins what's already built,
    // structure before bearings, motors, shafts, then gears and wheels, electronics last; each part's step carries the
    // screws, nuts and spacers that fasten it to what's built (a fastener goes in with the last part it holds).
    public static class AssemblyOrder {
        public static List<List<Timeline.Entry>> Steps(List<Timeline.Entry> entries, Dictionary<int, GameObject> parts) {
            var byPart = new Dictionary<GameObject, Timeline.Entry>();
            foreach (var e in entries)
                if (parts.TryGetValue(e.uid, out var go) && go != null) byPart[go] = e;   // a part's last entry: where it ends up
            var links = Links(byPart.Keys.ToList());
            var majors = byPart.Keys.Where(p => !IsFastener(p)).ToList();
            var size = byPart.Keys.ToDictionary(p => p, Size);

            // Majors in build order.
            var order = new List<GameObject>();
            var built = new HashSet<GameObject>();
            var left = new HashSet<GameObject>(majors);
            while (left.Count > 0) {
                // What a part reaches through fasteners only (a screw with its nut and spacers, joining two channels).
                var touching = new Dictionary<GameObject, int>();
                foreach (var b in built)
                    foreach (var m in Reach(b, links))
                        if (left.Contains(m)) touching[m] = touching.TryGetValue(m, out var n) ? n + 1 : 1;
                var pool = touching.Count > 0 ? touching.Keys.ToList() : left.ToList();
                var next = pool.OrderBy(Rank)
                    .ThenByDescending(p => touching.TryGetValue(p, out var n) ? n : 0)
                    .ThenByDescending(p => size[p])
                    .First();
                order.Add(next);
                built.Add(next);
                left.Remove(next);
            }

            // Fasteners: each joined group of them goes in with the latest of the majors it touches.
            var stepOf = new Dictionary<GameObject, int>();
            for (var i = 0; i < order.Count; i++) stepOf[order[i]] = i;
            var steps = order.Select(p => new List<Timeline.Entry> { byPart[p] }).ToList();
            var placed = new HashSet<GameObject>();
            var loose = new List<Timeline.Entry>();
            foreach (var f in byPart.Keys.Where(IsFastener)) {
                if (placed.Contains(f)) continue;
                var group = new List<GameObject>();
                var majorsTouched = new HashSet<GameObject>();
                var queue = new Queue<GameObject>();
                queue.Enqueue(f);
                placed.Add(f);
                while (queue.Count > 0) {
                    var at = queue.Dequeue();
                    group.Add(at);
                    if (!links.TryGetValue(at, out var next)) continue;
                    foreach (var n in next) {
                        if (!byPart.ContainsKey(n)) continue;
                        if (IsFastener(n)) {
                            if (placed.Add(n)) queue.Enqueue(n);
                        }
                        else majorsTouched.Add(n);
                    }
                }
                // Screw first, then spacers and nuts, as they go on.
                var entriesOf = group.OrderBy(g => g.GetComponent<Screw>() != null ? 0 : WirePorts.Id(g).StartsWith("NUT") ? 2 : 1).Select(g => byPart[g]);
                if (majorsTouched.Count == 0) loose.AddRange(entriesOf);
                else steps[majorsTouched.Max(m => stepOf[m])].AddRange(entriesOf);
            }
            foreach (var e in loose) steps.Add(new List<Timeline.Entry> { e });
            return steps;
        }

        /// <summary>Screws, nuts, spacers and washers: they go in with the parts they hold.</summary>
        public static bool IsFastener(GameObject part) => part.GetComponent<Screw>() != null || IsFastenerId(WirePorts.Id(part));

        public static bool IsFastenerId(string id) =>
            id != null && (id.StartsWith("SCRW") || id.StartsWith("NUT") || id.StartsWith("SPCR") || id.StartsWith("PSPC")
                           || id.StartsWith("VXSPACERS") || id.StartsWith("FSTN") || id.StartsWith("RSSP") || id.StartsWith("WSHR"));

        // 0 structure, 1 bearings, 2 motors, 3 shafts, 4 gears/sprockets/wheels/collars, 5 electronics.
        private static int Rank(GameObject part) {
            var id = WirePorts.Id(part);
            if (part.GetComponent<MotorDrive>() != null || id.StartsWith("MOTR")) return 2;
            if (id.StartsWith("BRNG")) return 1;
            if (part.GetComponent<Shaft>() != null || id.StartsWith("SHFT")) return 3;
            if (GearTrain.Teeth(part, out _) > 0 || id.StartsWith("OMNI") || id.StartsWith("WHL") || id.StartsWith("TRAC")
                || id.StartsWith("FWHL") || id.StartsWith("COLR") || id.StartsWith("CLLR")) return 4;
            if (WirePorts.IsBrain(part) || WirePorts.DeviceKind(part) != null || id.StartsWith("BATT")) return 5;
            return 0;
        }

        private static float Size(GameObject part) {
            Bounds? box = null;
            foreach (var r in part.GetComponentsInChildren<Renderer>()) {
                if (box == null) box = r.bounds;
                else {
                    var b = box.Value;
                    b.Encapsulate(r.bounds);
                    box = b;
                }
            }
            return box == null ? 0f : box.Value.size.x + box.Value.size.y + box.Value.size.z;
        }

        private static IEnumerable<GameObject> Reach(GameObject from, Dictionary<GameObject, HashSet<GameObject>> links) {
            var found = new HashSet<GameObject>();
            var seen = new HashSet<GameObject> { from };
            var queue = new Queue<GameObject>();
            queue.Enqueue(from);
            while (queue.Count > 0) {
                var at = queue.Dequeue();
                if (!links.TryGetValue(at, out var next)) continue;
                foreach (var n in next) {
                    if (!seen.Add(n)) continue;
                    if (IsFastener(n)) queue.Enqueue(n);
                    else found.Add(n);
                }
            }
            return found;
        }

        /// <summary>What touches what: fastened (GroupManager), a screw's or shaft's holes, a shaft's rotor and bearings.</summary>
        internal static Dictionary<GameObject, HashSet<GameObject>> Links(List<GameObject> parts) {
            var set = new HashSet<GameObject>(parts);
            var links = new Dictionary<GameObject, HashSet<GameObject>>();
            void Link(GameObject a, GameObject b) {
                if (a == null || b == null || a == b || !set.Contains(a) || !set.Contains(b)) return;
                if (!links.TryGetValue(a, out var la)) links[a] = la = new HashSet<GameObject>();
                if (!links.TryGetValue(b, out var lb)) links[b] = lb = new HashSet<GameObject>();
                la.Add(b);
                lb.Add(a);
            }
            foreach (var p in parts) {
                foreach (var n in GroupManager.Neighbours(p)) Link(p, n);
                foreach (var detector in p.GetComponentsInChildren<HoleDetector>(true))
                    foreach (var hole in detector.holes)
                        if (hole != null) Link(p, hole.GetComponentInParent<SavedObject>()?.gameObject);
            }
            try {
                foreach (var rotor in GearTrain.Current()) {
                    foreach (var part in rotor.parts) Link(rotor.shaft, part);
                    foreach (var (bearing, _) in rotor.bearings) Link(rotor.shaft, bearing);
                }
            }
            catch (System.Exception e) { Debug.LogWarning("V2: assembly order (rotors): " + e.Message); }
            return links;
        }
    }
}
