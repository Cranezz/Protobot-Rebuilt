using System.Globalization;
using System.Linq;
using Parts_List;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Tools {
    // V2 (build 164, the owner's ask: "umbrella" flex wheels for claws and intakes): teams cut the outer ring (the
    // tread) off a flex wheel so its curved spokes stick out, then chamfer it so it reads as an umbrella. The saw's
    // Flex wheel options: Remove outer ring = a 64-sided ring of plane cuts (PartCutting) just inside where the ring
    // starts (measured from the mesh: going in from the rim, the radius where the wheel stops covering every angle),
    // and Chamfer = the gear chamfer (GearChamfer) on its rim. Saved as "ring:centre (3), axle (3), radius;" (part
    // space), made again on load (PartDrilling.ApplySaved).
    public static class FlexWheelCut {
        public const string Prefix = "ring:";
        private const int Facets = 64;
        private const float Inside = 0.03f;   // the cut sits this far inside the ring (no sliver of tread left)

        public static bool IsFlexWheel(GameObject part) {
            if (part == null || !part.TryGetComponent(out SavedObject saved) || string.IsNullOrEmpty(saved.id)) return false;
            var id = saved.id;
            var flex = id.StartsWith("FWHL-") || (id.StartsWith("VXWHEELS") && id.IndexOf("Flex", System.StringComparison.OrdinalIgnoreCase) >= 0);
            return flex && PartCutting.IsCuttable(part);
        }

        public static bool RingOff(GameObject part) =>
            part != null && part.TryGetComponent(out SavedObject saved) && saved.state != null && saved.state.Contains(Prefix);

        /// <summary>Where the outer ring starts (its inner radius, part space), 0 if no ring was found. Samples points
        /// over the mesh's faces (by area): the ring covers every angle round the axle, the spokes only some.</summary>
        public static float RingInner(GameObject part, GearChamfer.Face face) =>
            RingInner(part.GetComponent<MeshFilter>().sharedMesh, face.center, face.inward, face.radius);

        /// <summary>The same for a mesh round an axle line (Sandbox: on a wheel whose ring is off it's the hub's edge).</summary>
        public static float RingInner(Mesh mesh, Vector3 center, Vector3 axle, float rim) {
            var face = new GearChamfer.Face { center = center, inward = axle, radius = rim };
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            var axis = face.inward.normalized;
            Perpendicular(axis, out var a, out var b);
            const float bin = 0.02f;
            const int angles = 90;
            var rings = Mathf.CeilToInt(rim / bin) + 1;
            var covered = new bool[rings, angles];
            var random = new System.Random(7);
            var area = 0f;
            for (var i = 0; i < triangles.Length; i += 3)
                area += Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]], vertices[triangles[i + 2]] - vertices[triangles[i]]).magnitude / 2f;
            var perArea = 60000f / Mathf.Max(area, 1e-4f);
            for (var i = 0; i < triangles.Length; i += 3) {
                var p0 = vertices[triangles[i]];
                var p1 = vertices[triangles[i + 1]];
                var p2 = vertices[triangles[i + 2]];
                var tri = Vector3.Cross(p1 - p0, p2 - p0).magnitude / 2f;
                var samples = Mathf.Max(1, Mathf.RoundToInt(tri * perArea));
                for (var s = 0; s < samples; s++) {
                    var u = (float)random.NextDouble();
                    var v = (float)random.NextDouble();
                    if (u + v > 1f) {
                        u = 1f - u;
                        v = 1f - v;
                    }
                    var p = p0 + (p1 - p0) * u + (p2 - p0) * v - face.center;
                    var x = Vector3.Dot(p, a);
                    var y = Vector3.Dot(p, b);
                    var r = Mathf.Sqrt(x * x + y * y);
                    var ring = Mathf.Min(rings - 1, Mathf.FloorToInt(r / bin));
                    var angle = Mathf.Clamp(Mathf.FloorToInt((Mathf.Atan2(y, x) / (2f * Mathf.PI) + 0.5f) * angles), 0, angles - 1);
                    covered[ring, angle] = true;
                }
            }
            // From the rim inward: bands with mesh at nearly every angle are the ring (an empty band, between its two
            // faces' edges, too); the first band partly covered is the spokes.
            var inner = 0f;
            var seenRing = false;
            for (var ring = rings - 1; ring >= 0; ring--) {
                var count = 0;
                for (var angle = 0; angle < angles; angle++) if (covered[ring, angle]) count++;
                var share = count / (float)angles;
                if (share >= 0.85f) {
                    seenRing = true;
                    inner = ring * bin;
                } else if (share > 0.02f && seenRing) break;
            }
            if (!seenRing || inner < rim * 0.25f || inner > rim - 0.03f) return 0f;
            return inner;
        }

        /// <summary>Cuts everything outside `radius` round the axle away.</summary>
        public static bool CutRing(GameObject part, Vector3 center, Vector3 axis, float radius) {
            Perpendicular(axis.normalized, out var a, out var b);
            var any = false;
            for (var i = 0; i < Facets; i++) {
                var angle = i * Mathf.PI * 2f / Facets;
                var radial = a * Mathf.Cos(angle) + b * Mathf.Sin(angle);
                if (PartCutting.Cut(part, center + radial * radius, -radial)) any = true;
            }
            return any;
        }

        private static void Perpendicular(Vector3 axis, out Vector3 a, out Vector3 b) {
            a = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            b = Vector3.Cross(axis, a).normalized;
        }

        /// <summary>The cut radius it would use (0 if it can't find the ring).</summary>
        public static float CutRadius(GameObject part, out GearChamfer.Face face) {
            face = GearChamfer.Faces(part)[0];
            var inner = RingInner(part, face);
            return inner > 0f ? inner - Inside : 0f;
        }

        /// <summary>Takes the outer ring off as one undo step. The message to show, and whether it worked.</summary>
        public static (string message, bool ok) RemoveRing(GameObject part) {
            if (RingOff(part)) return ("Its outer ring is already off", false);
            var radius = CutRadius(part, out var face);
            if (radius <= 0f) return ("Couldn't find this wheel's outer ring", false);
            var before = new ChamferElement(part);
            if (!CutRing(part, face.center, face.inward, radius)) return ("Nothing to cut there", false);
            var saved = part.GetComponent<SavedObject>();
            saved.state += Prefix + string.Join(",", new[] { face.center.x, face.center.y, face.center.z, face.inward.x, face.inward.y, face.inward.z, radius }
                .Select(v => v.ToString("R", CultureInfo.InvariantCulture))) + ";";
            MarkName(part);
            StateSystem.AddElement(before);
            StateSystem.AddState(new State(new System.Collections.Generic.List<IElement> { new ChamferElement(part) }));
            Object.FindAnyObjectByType<PartListOutput>()?.CalculatePartsList();
            return ("Took the outer ring off (" + Interface.Inch.Format(radius * 2f) + " across the spokes)", true);
        }

        /// <summary>Makes a saved "ring:" entry again (false if it isn't one).</summary>
        public static bool ApplyEntry(GameObject part, string entry) {
            if (!entry.StartsWith(Prefix)) return false;
            var values = entry.Substring(Prefix.Length).Split(',');
            if (values.Length != 7) return true;
            var f = new float[7];
            for (var i = 0; i < 7; i++)
                if (!float.TryParse(values[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i])) return true;
            if (CutRing(part, new Vector3(f[0], f[1], f[2]), new Vector3(f[3], f[4], f[5]), f[6])) MarkName(part);
            return true;
        }

        private static void MarkName(GameObject part) {
            if (part.TryGetComponent(out PartName partName) && !partName.name.Contains("(no outer ring)"))
                partName.name += " (no outer ring)";
        }
    }
}
