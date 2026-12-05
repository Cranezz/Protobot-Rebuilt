using System.Collections.Generic;
using System.Linq;
using Protobot.Motion;
using UnityEngine;

namespace Protobot.Game {
    // V2 (build 141, issue #11): High Stakes (V5RC 2024-25) game pieces in the simulation.

    /// <summary>A Ring (game manual: 7" across, a 3" hole, 2" thick), red or blue. Its shape is a torus of convex
    /// segments, so it's really hollow: it drops over a stake.</summary>
    public class Ring : MonoBehaviour {
        public Rigidbody body;
        public PieceColor color;
        public Vector3 centerLocal;              // the hole's middle (local)
        public Vector3 axisLocal = Vector3.up;   // through the hole (local)

        public Vector3 Center => transform.TransformPoint(centerLocal);
        public Vector3 Axis => transform.TransformDirection(axisLocal).normalized;
    }

    /// <summary>A Mobile Goal: a hexagonal base with a stake standing up from its middle (holds 6 Rings).</summary>
    public class MobileGoal : MonoBehaviour {
        public Rigidbody body;
        public Vector3 baseLocal, topLocal;      // the stake's foot (on the base) and its top (local)
        public readonly List<Collider> baseColliders = new();
        public Vector3 Base => transform.TransformPoint(baseLocal);
        public Vector3 Top => transform.TransformPoint(topLocal);
    }

    public static class HighStakesShapes {
        public const float RingMass = 0.09f;      // kg (a High Stakes Ring weighs about 0.2 lb)
        public const float GoalMass = 1.05f;      // kg (about 2.3 lb)
        public const float RingRadius = 2.5f;     // to the middle of the tube
        public const float TubeRadius = 1f;
        public const float HoleRadius = 1.5f;
        public const float StakeRadius = 0.4f;

        private static readonly Dictionary<int, Mesh> Segments = new();

        /// <summary>One segment of a torus round local +Y (an arc of 360/count degrees starting at 0), as a convex hull's points.</summary>
        private static Mesh Segment(int count) {
            if (Segments.TryGetValue(count, out var m) && m != null) return m;
            var points = new List<Vector3>();
            var arc = 2f * Mathf.PI / count;
            for (var i = 0; i <= 2; i++) {
                var theta = arc * i / 2f;
                var radial = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                for (var j = 0; j < 10; j++) {
                    var phi = 2f * Mathf.PI * j / 10f;
                    points.Add(radial * (RingRadius + TubeRadius * Mathf.Cos(phi)) + Vector3.up * TubeRadius * Mathf.Sin(phi));
                }
            }
            var triangles = new List<int>();
            for (var i = 1; i + 1 < points.Count; i++) triangles.AddRange(new[] { 0, i, i + 1 });
            m = new Mesh { name = "Ring segment" };
            m.SetVertices(points);
            m.SetTriangles(triangles, 0);
            m.RecalculateBounds();
            Segments[count] = m;
            return m;
        }

        /// <summary>The Ring's shape: 16 convex segments round its hole (center/axis in the ring object's space).</summary>
        public static void RingShape(Transform owner, Vector3 center, Vector3 axis, int layer) {
            const int Count = 16;
            var mesh = Segment(Count);
            var frame = Quaternion.FromToRotation(Vector3.up, axis);
            for (var k = 0; k < Count; k++) {
                var go = new GameObject("Ring Shape") { layer = layer };
                go.transform.SetParent(owner, false);
                go.transform.localPosition = center;
                go.transform.localRotation = frame * Quaternion.AngleAxis(-360f * k / Count, Vector3.up);
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.convex = true;
                collider.sharedMaterial = ElementShapes.Plastic;
                FlexGrip.RegisterElement(collider);
            }
        }

        /// <summary>A mesh's middle and its thinnest axis (local): a ring's hole and the way through it.</summary>
        public static (Vector3 center, Vector3 axis) ThinAxis(Mesh mesh) {
            var b = mesh.bounds;
            var s = b.size;
            var axis = s.x <= s.y && s.x <= s.z ? Vector3.right : s.y <= s.z ? Vector3.up : Vector3.forward;
            return (b.center, axis);
        }
    }
}
