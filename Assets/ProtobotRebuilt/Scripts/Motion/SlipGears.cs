using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Protobot.Motion {
    /// <summary>V2 (build 128): slip gears, as teams make them for catapults and punchers: a gear with some teeth taken off
    /// (the saw's Gear teeth tool: "tooth:" in its state) drives the gear it meshes with only while it has teeth where they
    /// meet. Turning on, its gap comes round, the driven gear is let go (a catapult's arm, pulled down against its rubber
    /// bands, fires) and the next teeth catch it again. GearTrain leaves such meshes out of a drive system (each side is its
    /// own system) and lists them (`DriveSystem.slips`); MotorRunner turns the other side along while they're in mesh, and
    /// the simulator couples the two shafts' speeds while they are (Sandbox.SlipCouple).</summary>
    public static class SlipGears {
        private struct Missing {
            public Vector3 axis, a, b;   // the gear's own space: its axle and two directions across it
            public float angle, halfPitch;
        }

        private static readonly Dictionary<string, List<Missing>> parsed = new();

        /// <summary>Whether a gear has teeth taken off.</summary>
        public static bool IsSlip(GameObject part) {
            if (part == null || !part.TryGetComponent(out SavedObject saved) || string.IsNullOrEmpty(saved.state)) return false;
            return saved.state.Contains(Tools.GearTeeth.Prefix);
        }

        private static List<Missing> Of(GameObject part) {
            var state = part.GetComponent<SavedObject>().state;
            if (parsed.TryGetValue(state, out var list)) return list;
            list = new List<Missing>();
            foreach (var entry in state.Split(';')) {
                if (!entry.StartsWith(Tools.GearTeeth.Prefix)) continue;
                var v = entry.Substring(Tools.GearTeeth.Prefix.Length).Split(',');
                if (v.Length != 9) continue;
                var f = new float[9];
                var ok = true;
                for (var i = 0; i < 9 && ok; i++) ok = float.TryParse(v[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i]);
                if (!ok) continue;
                var axis = new Vector3(f[3], f[4], f[5]).normalized;
                // (the same frame GearTeeth measures its angles in)
                var a = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                list.Add(new Missing { axis = axis, a = a, b = Vector3.Cross(axis, a).normalized, angle = f[6], halfPitch = f[8] });
            }
            if (parsed.Count > 200) parsed.Clear();
            parsed[state] = list;
            return list;
        }

        /// <summary>Whether a gear has a tooth toward `localDirection` (in its own space, from its middle): false when that
        /// way is within a missing tooth's pitch.</summary>
        public static bool ToothToward(GameObject part, Vector3 localDirection) {
            if (!IsSlip(part)) return true;
            foreach (var m in Of(part)) {
                var d = Vector3.ProjectOnPlane(localDirection, m.axis);
                if (d.sqrMagnitude < 1e-8f) continue;
                var phi = Mathf.Atan2(Vector3.Dot(d, m.b), Vector3.Dot(d, m.a));
                if (Mathf.Abs(Mathf.DeltaAngle(phi * Mathf.Rad2Deg, m.angle * Mathf.Rad2Deg)) * Mathf.Deg2Rad < m.halfPitch) return false;
            }
            return true;
        }

        /// <summary>Whether two meshing gears are in mesh now (both have teeth where they meet), from where each one's
        /// middle is and how each is turned (world).</summary>
        public static bool InMesh(GameObject a, Vector3 centerA, Quaternion rotationA, GameObject b, Vector3 centerB, Quaternion rotationB) {
            var ab = centerB - centerA;
            if (ab.sqrMagnitude < 1e-8f) return true;
            return ToothToward(a, Quaternion.Inverse(rotationA) * ab) && ToothToward(b, Quaternion.Inverse(rotationB) * -ab);
        }

        /// <summary>In the build: whether a slip mesh is in mesh where the parts are now.</summary>
        public static bool InMesh(Gear a, Gear b) =>
            a.part == null || b.part == null || InMesh(a.part, Middle(a), a.part.transform.rotation, b.part, Middle(b), b.part.transform.rotation);

        // A gear's middle now (on its shaft's line, at its teeth; the Gear's center is where it was measured).
        public static Vector3 Middle(Gear gear) {
            var c = gear.part.TryGetComponent(out Renderer r) ? r.bounds.center : gear.part.transform.position;
            var rotor = gear.rotor;
            return rotor.start + rotor.axis * Vector3.Dot(c - rotor.start, rotor.axis);
        }
    }
}
