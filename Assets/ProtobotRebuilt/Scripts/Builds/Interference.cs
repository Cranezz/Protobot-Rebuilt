using System.Collections.Generic;
using System.Linq;
using Protobot.Motion;
using UnityEngine;

namespace Protobot.Builds {
    /// <summary>V2 (build 128): an interference check, as CAD programs have (Onshape's and SolidWorks' "check
    /// interference"): parts placed through each other, which a real robot can't be built with. Each pair of parts whose
    /// boxes overlap is tested both ways: points of one's mesh (its vertices, a few hundred at most) inside the other's
    /// (a ray from the point crosses its surface an odd number of times), and how deep (the nearest surface along the
    /// six axes). Pairs meant to overlap are left out: parts fastened together (screws in holes, nuts on them), a shaft
    /// and what's on it or what it turns in, gears in mesh, and cables, chains, bands, string and zip ties.</summary>
    public static class Interference {
        public class Hit {
            public GameObject a, b;
            public float depth;      // inches, the deepest point found
            public Vector3 where;    // a point in the overlap (world)
            public int points;       // how many sample points were inside
            public int copies;       // V2 (build 195): this many of the same part in one place (Doubles)
        }

        public const float Tolerance = 0.03f;   // touching faces and modelling slop aren't overlaps
        private const int MaxSamples = 300;

        private static bool Skipped(GameObject part) {
            if (part.GetComponent<Screw>() != null || part.GetComponent<ChainLoop>() != null || part.GetComponent<ElasticBand>() != null
                || part.GetComponent<PneumaticTube>() != null || part.GetComponent<StringLine>() != null || part.GetComponent<ZipTie>() != null || part.GetComponent<BandRoller>() != null) return true;
            var id = part.GetComponent<SavedObject>()?.id ?? "";
            return id.StartsWith("NUT") || Game.SkillsGame.IsGameElement(id);
        }

        /// <summary>The overlapping pairs in the build, deepest first.</summary>
        public static List<Hit> Check() {
            var parts = new List<(GameObject part, Bounds bounds, Mesh mesh)>();
            foreach (var saved in Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)) {
                var part = saved.gameObject;
                if (!part.activeInHierarchy || part.IsDeleted() || Skipped(part)) continue;
                if (!part.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
                if (!part.TryGetComponent(out Renderer renderer)) continue;
                parts.Add((part, renderer.bounds, filter.sharedMesh));
            }
            // what's meant to touch or pass through
            var allowed = new HashSet<(GameObject, GameObject)>();
            void Allow(GameObject x, GameObject y) {
                if (x == null || y == null) return;
                allowed.Add((x, y));
                allowed.Add((y, x));
            }
            foreach (var (part, _, _) in parts)
                foreach (var next in GroupManager.Neighbours(part)) Allow(part, next);
            var rotors = GearTrain.Current();
            foreach (var rotor in rotors) {
                foreach (var p in rotor.parts) {
                    foreach (var q in rotor.parts) if (p != q) Allow(p, q);
                    foreach (var (bearing, _) in rotor.bearings) Allow(p, bearing);
                }
                foreach (var motor in rotor.motors) foreach (var p in rotor.parts) Allow(p, motor.gameObject);
            }
            var gears = rotors.SelectMany(r => r.gears).ToList();
            foreach (var g in gears)
                foreach (var h in gears)
                    if (g != h && GearTrain.Meshes(g, h)) Allow(g.part, h.part);

            var hits = new List<Hit>();
            var probes = new Dictionary<GameObject, MeshCollider>();
            var holder = new GameObject("Interference probes") { hideFlags = HideFlags.HideAndDontSave };
            var backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            try {
                MeshCollider Probe(GameObject part, Mesh mesh) {
                    if (probes.TryGetValue(part, out var probe)) return probe;
                    var go = new GameObject("probe") { layer = 2, hideFlags = HideFlags.HideAndDontSave };
                    go.transform.SetParent(holder.transform, false);
                    go.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation);
                    go.transform.localScale = part.transform.lossyScale;
                    probe = go.AddComponent<MeshCollider>();
                    probe.sharedMesh = mesh;
                    probes[part] = probe;
                    return probe;
                }
                for (var i = 0; i < parts.Count; i++)
                    for (var k = i + 1; k < parts.Count; k++) {
                        var (a, ba, ma) = parts[i];
                        var (b, bb, mb) = parts[k];
                        if (allowed.Contains((a, b))) continue;
                        var shrunk = ba;
                        shrunk.Expand(-2f * Tolerance);
                        if (!shrunk.Intersects(bb)) continue;
                        var hit = new Hit { a = a, b = b };
                        Inside(a, ma, bb, Probe(b, mb), hit);
                        Inside(b, mb, ba, Probe(a, ma), hit);
                        if (hit.depth > Tolerance) hits.Add(hit);
                    }
            }
            finally {
                Physics.queriesHitBackfaces = backfaces;
                Object.DestroyImmediate(holder);
            }
            return hits.OrderByDescending(h => h.depth).ToList();
        }

        /// <summary>V2 (build 195): parts placed more than once in the same place (pasted twice): nothing shows it, but they
        /// weigh double and count double. One hit for each place, screws and nuts included.</summary>
        public static List<Hit> Doubles() {
            var hits = new List<Hit>();
            var kinds = Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)
                .Where(s => s.gameObject.activeInHierarchy && !s.gameObject.IsDeleted() && !string.IsNullOrEmpty(s.id) && s.GetComponent<MeshFilter>() != null
                            && s.GetComponent<ChainLoop>() == null && s.GetComponent<ElasticBand>() == null && s.GetComponent<PneumaticTube>() == null
                            && s.GetComponent<StringLine>() == null && s.GetComponent<ZipTie>() == null && s.GetComponent<BandRoller>() == null)
                .GroupBy(s => s.id);
            foreach (var kind in kinds) {
                var left = kind.Select(s => s.gameObject).ToList();
                while (left.Count > 1) {
                    var first = left[0].transform;
                    var round = left[0].GetComponent<Screw>() != null || kind.Key.StartsWith("NUT") || kind.Key.StartsWith("FSTN");
                    var same = left.Where(o => (o.transform.position - first.position).magnitude < 0.06f
                                               && (round ? Vector3.Angle(o.transform.forward, first.forward) : Quaternion.Angle(o.transform.rotation, first.rotation)) < 1f).ToList();
                    left.RemoveAll(o => o == left[0] || same.Contains(o));
                    if (same.Count > 1) hits.Add(new Hit { a = same[0], b = same[1], copies = same.Count, where = first.position });
                }
            }
            return hits.OrderByDescending(h => h.copies).ToList();
        }

        private static readonly Vector3[] Ways = {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back,
        };

        // Points of `part` inside `other` (its probe), within its box: the deepest.
        private static void Inside(GameObject part, Mesh mesh, Bounds otherBounds, MeshCollider other, Hit hit) {
            var vertices = mesh.vertices;
            var step = Mathf.Max(1, vertices.Length / MaxSamples);
            var t = part.transform;
            for (var v = 0; v < vertices.Length; v += step) {
                var p = t.TransformPoint(vertices[v]);
                if (!otherBounds.Contains(p)) continue;
                // pulled a hair toward the part's middle (a vertex on a face that only touches isn't inside)
                var c = part.GetComponent<Renderer>().bounds.center;
                p += (c - p).normalized * 0.005f;
                if (!InsideOf(other, p)) continue;
                var depth = float.MaxValue;
                foreach (var way in Ways)
                    if (other.Raycast(new Ray(p, way), out var h, 10f)) depth = Mathf.Min(depth, h.distance);
                if (depth == float.MaxValue) continue;
                hit.points++;
                if (depth > hit.depth) {
                    hit.depth = depth;
                    hit.where = p;
                }
            }
        }

        // An odd number of crossings along a ray (two rays must agree: a ray along a face or an edge miscounts).
        private static bool InsideOf(MeshCollider collider, Vector3 p) {
            var odd = 0;
            foreach (var way in new[] { new Vector3(0.31f, 0.87f, 0.38f).normalized, new Vector3(-0.66f, -0.27f, 0.70f).normalized }) {
                var crossings = 0;
                var ray = new Ray(p, way);
                for (var n = 0; n < 40 && collider.Raycast(ray, out var h, 60f); n++) {
                    crossings++;
                    ray.origin = h.point + way * 0.001f;
                }
                if (crossings % 2 == 1) odd++;
            }
            return odd == 2;
        }
    }
}
