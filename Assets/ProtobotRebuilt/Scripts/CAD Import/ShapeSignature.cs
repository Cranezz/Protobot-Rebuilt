using System;
using System.Collections.Generic;
using UnityEngine;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import, `Docs/CAD import concept.md`): what a part's shape is like, independent of where it
    /// is, how it's turned or what it's called: its volume, surface area, the size of its box along its principal
    /// axes (the axes its weight spreads along least and most) and how far its weight is spread (radii of
    /// gyration). Two models of the same VEX part made in different CAD programs agree on these to a few percent.
    /// Also its frame (centroid + principal axes), so a match can be turned onto the body.</summary>
    [Serializable]
    public class ShapeSignature {
        public float volume, area;
        public Vector3 extents;     // box size along axis0..2, largest first
        public Vector3 gyration;    // sqrt(principal moment / volume) about axis0..2
        public Vector3 centroid;
        public Vector3 axis0, axis1, axis2;   // principal axes, axis0 along the largest extent
        public Vector3 boxCenter;   // middle of the box along the axes (from the centroid, in the axes' frame)


        /// <summary>Measures a closed triangle mesh (inches). Open or inside-out meshes give the volume of what
        /// they enclose: absolute values are used.</summary>
        public static ShapeSignature Of(IList<Vector3> vertices, IList<int> triangles, int first = 0, int count = -1) {
            if (count < 0) count = triangles.Count / 3 - first;
            // V2 (build 138): volume integrals by tetrahedra from the surface's middle (area-weighted). Eberly's
            // one-axis flux sums were exact for closed meshes only: VEX models with their hidden insides taken out
            // aren't closed, and measured differently when turned (a 4" omni: 7.9 in³ one way, 6.1 another), so a
            // part in a CAD file never matched its own baked shape.
            var origin = Vector3.zero;
            double areaSum = 0;
            for (var t = first; t < first + count; t++) {
                var a0 = vertices[triangles[t * 3]];
                var b0 = vertices[triangles[t * 3 + 1]];
                var c0 = vertices[triangles[t * 3 + 2]];
                var ar = Vector3.Cross(b0 - a0, c0 - a0).magnitude * 0.5f;
                origin += (a0 + b0 + c0) * (ar / 3f);
                areaSum += ar;
            }
            origin = areaSum > 0 ? origin / (float)areaSum : vertices[triangles[first * 3]];
            double vol = 0, area = 0;
            double cx = 0, cy = 0, cz = 0, xx = 0, yy = 0, zz = 0, xy = 0, yz = 0, zx = 0;
            for (var t = first; t < first + count; t++) {
                var a = vertices[triangles[t * 3]] - origin;
                var b = vertices[triangles[t * 3 + 1]] - origin;
                var c = vertices[triangles[t * 3 + 2]] - origin;
                area += Vector3.Cross(b - a, c - a).magnitude * 0.5;
                double det = (double)a.x * ((double)b.y * c.z - (double)b.z * c.y) - (double)a.y * ((double)b.x * c.z - (double)b.z * c.x) + (double)a.z * ((double)b.x * c.y - (double)b.y * c.x);
                var v6 = det / 6.0;
                vol += v6;
                double sx = (double)a.x + b.x + c.x, sy = (double)a.y + b.y + c.y, sz = (double)a.z + b.z + c.z;
                cx += v6 * sx / 4.0; cy += v6 * sy / 4.0; cz += v6 * sz / 4.0;
                var k = v6 / 20.0;
                xx += k * ((double)a.x * a.x + (double)b.x * b.x + (double)c.x * c.x + sx * sx);
                yy += k * ((double)a.y * a.y + (double)b.y * b.y + (double)c.y * c.y + sy * sy);
                zz += k * ((double)a.z * a.z + (double)b.z * b.z + (double)c.z * c.z + sz * sz);
                xy += k * ((double)a.x * a.y + (double)b.x * b.y + (double)c.x * c.y + sx * sy);
                yz += k * ((double)a.y * a.z + (double)b.y * b.z + (double)c.y * c.z + sy * sz);
                zx += k * ((double)a.z * a.x + (double)b.z * b.x + (double)c.z * c.x + sz * sx);
            }
            var sign = vol < 0 ? -1 : 1;
            vol *= sign; cx *= sign; cy *= sign; cz *= sign; xx *= sign; yy *= sign; zz *= sign; xy *= sign; yz *= sign; zx *= sign;
            var s = new ShapeSignature { volume = (float)vol, area = (float)area };
            if (vol < 1e-9) {
                // Not closed at all (a sheet): fall back to the vertices' spread.
                return PointsOnly(vertices, triangles, first, count, s);
            }
            cx /= vol; cy /= vol; cz /= vol;
            // Inertia tensor about the centroid (per unit density).
            var ixx = yy + zz - vol * (cy * cy + cz * cz);
            var iyy = zz + xx - vol * (cz * cz + cx * cx);
            var izz = xx + yy - vol * (cx * cx + cy * cy);
            var ixy = -(xy - vol * cx * cy);
            var iyz = -(yz - vol * cy * cz);
            var izx = -(zx - vol * cz * cx);
            var m = new double[3, 3] { { ixx, ixy, izx }, { ixy, iyy, iyz }, { izx, iyz, izz } };
            Jacobi(m, out var values, out var vectors);
            s.centroid = origin + new Vector3((float)cx, (float)cy, (float)cz);
            Finish(s, vertices, triangles, first, count, values, vectors, vol);
            return s;
        }

        private static void Sub(float w0, float w1, float w2, out double f1, out double f2, out double f3, out double g0, out double g1, out double g2) {
            double t0 = w0 + w1, t1 = w0 * w0, t2 = t1 + w1 * t0;
            f1 = t0 + w2; f2 = t2 + w2 * f1; f3 = w0 * t1 + w1 * t2 + w2 * f2;
            g0 = f2 + w0 * (f1 + w0); g1 = f2 + w1 * (f1 + w1); g2 = f2 + w2 * (f1 + w2);
        }

        private static ShapeSignature PointsOnly(IList<Vector3> vertices, IList<int> triangles, int first, int count, ShapeSignature s) {
            var used = new HashSet<int>();
            for (var t = first * 3; t < (first + count) * 3; t++) used.Add(triangles[t]);
            var mean = Vector3.zero;
            foreach (var i in used) mean += vertices[i];
            mean /= Mathf.Max(1, used.Count);
            var m = new double[3, 3];
            foreach (var i in used) {
                var d = vertices[i] - mean;
                m[0, 0] += d.y * d.y + d.z * d.z; m[1, 1] += d.z * d.z + d.x * d.x; m[2, 2] += d.x * d.x + d.y * d.y;
                m[0, 1] -= d.x * d.y; m[1, 2] -= d.y * d.z; m[0, 2] -= d.z * d.x;
            }
            m[1, 0] = m[0, 1]; m[2, 1] = m[1, 2]; m[2, 0] = m[0, 2];
            Jacobi(m, out var values, out var vectors);
            s.centroid = mean;
            Finish(s, vertices, triangles, first, count, values, vectors, Mathf.Max(1, used.Count));
            return s;
        }

        private static void Finish(ShapeSignature s, IList<Vector3> vertices, IList<int> triangles, int first, int count, double[] values, Vector3[] vectors, double mass) {
            // Box along each principal axis; order the axes by box size, largest first.
            var lo = new float[3];
            var hi = new float[3];
            for (var k = 0; k < 3; k++) { lo[k] = float.MaxValue; hi[k] = float.MinValue; }
            for (var t = first * 3; t < (first + count) * 3; t++) {
                var d = vertices[triangles[t]] - s.centroid;
                for (var k = 0; k < 3; k++) {
                    var p = Vector3.Dot(d, vectors[k]);
                    if (p < lo[k]) lo[k] = p;
                    if (p > hi[k]) hi[k] = p;
                }
            }
            var order = new[] { 0, 1, 2 };
            Array.Sort(order, (a, b) => (hi[b] - lo[b]).CompareTo(hi[a] - lo[a]));
            var axes = new Vector3[3];
            for (var k = 0; k < 3; k++) {
                var o = order[k];
                axes[k] = vectors[o];
                s.extents[k] = hi[o] - lo[o];
                s.gyration[k] = (float)Math.Sqrt(Math.Max(0, values[o]) / mass);
                s.boxCenter[k] = (hi[o] + lo[o]) * 0.5f;
            }
            // Right-handed set (a proper turn maps one onto the other).
            if (Vector3.Dot(Vector3.Cross(axes[0], axes[1]), axes[2]) < 0) {
                axes[2] = -axes[2];
                s.boxCenter[2] = -s.boxCenter[2];
            }
            s.axis0 = axes[0]; s.axis1 = axes[1]; s.axis2 = axes[2];
        }

        /// <summary>The rotation whose x, y, z are axis0, axis1, axis2.</summary>
        public Quaternion AxesRotation => Quaternion.LookRotation(axis2, axis1);

        // Symmetric 3x3 eigen decomposition (cyclic Jacobi).
        private static void Jacobi(double[,] a, out double[] values, out Vector3[] vectors) {
            var v = new double[3, 3] { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };
            for (var sweep = 0; sweep < 50; sweep++) {
                var off = Math.Abs(a[0, 1]) + Math.Abs(a[0, 2]) + Math.Abs(a[1, 2]);
                if (off < 1e-14 * (Math.Abs(a[0, 0]) + Math.Abs(a[1, 1]) + Math.Abs(a[2, 2]) + 1e-30)) break;
                for (var p = 0; p < 2; p++)
                for (var q = p + 1; q < 3; q++) {
                    if (Math.Abs(a[p, q]) < 1e-30) continue;
                    var theta = (a[q, q] - a[p, p]) / (2 * a[p, q]);
                    var t = Math.Sign(theta) / (Math.Abs(theta) + Math.Sqrt(theta * theta + 1));
                    if (theta == 0) t = 1;
                    var c = 1 / Math.Sqrt(t * t + 1);
                    var s = t * c;
                    for (var k = 0; k < 3; k++) {
                        var akp = a[k, p]; var akq = a[k, q];
                        a[k, p] = c * akp - s * akq; a[k, q] = s * akp + c * akq;
                    }
                    for (var k = 0; k < 3; k++) {
                        var apk = a[p, k]; var aqk = a[q, k];
                        a[p, k] = c * apk - s * aqk; a[q, k] = s * apk + c * aqk;
                    }
                    for (var k = 0; k < 3; k++) {
                        var vkp = v[k, p]; var vkq = v[k, q];
                        v[k, p] = c * vkp - s * vkq; v[k, q] = s * vkp + c * vkq;
                    }
                }
            }
            values = new[] { a[0, 0], a[1, 1], a[2, 2] };
            vectors = new Vector3[3];
            for (var k = 0; k < 3; k++) vectors[k] = new Vector3((float)v[0, k], (float)v[1, k], (float)v[2, k]).normalized;
        }

        /// <summary>How different two shapes are (0 = the same): relative differences of the box sizes (most
        /// weight: the outside is what every CAD model gets right), volume and gyration. A missing inside (VEX's
        /// motors have their insides removed here) changes volume, not the box.</summary>
        public static float Difference(ShapeSignature a, ShapeSignature b, float volumeWeight = 1f) {
            float Rel(float x, float y, float floor) => Mathf.Abs(x - y) / Mathf.Max(floor, Mathf.Max(x, y));
            var d = 0f;
            for (var k = 0; k < 3; k++) d += 2f * Rel(a.extents[k], b.extents[k], 0.05f);
            for (var k = 0; k < 3; k++) d += Rel(a.gyration[k], b.gyration[k], 0.02f);
            d += volumeWeight * Rel(a.volume, b.volume, 0.0005f);
            return d / (9f + volumeWeight);
        }

        public override string ToString() =>
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "vol {0:0.###} box {1:0.###} x {2:0.###} x {3:0.###} gyr {4:0.###} {5:0.###} {6:0.###}",
                          volume, extents.x, extents.y, extents.z, gyration.x, gyration.y, gyration.z);
    }
}
