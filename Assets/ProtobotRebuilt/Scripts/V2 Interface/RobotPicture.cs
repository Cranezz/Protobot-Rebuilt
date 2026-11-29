using System.Collections.Generic;
using System.Linq;
using Protobot.Online;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Protobot.Interface {
    // V2 (build 93): a camera of its own for pictures of the robot (the Notebook's Pictures): a point it looks at, a turn
    // (yaw, pitch), a distance and a flat (orthographic) size. Fit sets it from a side the robot is seen from; Orbit, Pan
    // and Zoom move it like the build's camera. It renders through the main camera (turned and put back), with only
    // the chosen parts drawn when some are chosen. RayAt gives the ray through a point of the picture (clicking parts).
    public class RobotPicture {
        public const float Lens = 30f;   // a long lens, like a product photo
        public Vector3 target;
        public float yaw, pitch, distance = 30f, half = 10f;
        public bool orthographic;
        /// <summary>When it has parts, only those are drawn.</summary>
        public readonly HashSet<GameObject> only = new();
        /// <summary>Selection-style outlines drawn too (while choosing parts).</summary>
        public bool outlines;
        private float reach = 20f;   // the whole build's radius: how far the camera may go, the clip planes

        public static IEnumerable<GameObject> Parts() =>
            PartsManager.FindLoadedObjects().Where(p => p != null && !p.IsDeleted());

        public static Bounds? BoundsOf(IEnumerable<GameObject> parts) {
            var any = false;
            var box = new Bounds();
            foreach (var part in parts) {
                if (part == null) continue;
                foreach (var r in part.GetComponentsInChildren<Renderer>()) {
                    if (!r.enabled || r is ParticleSystemRenderer) continue;
                    if (any) box.Encapsulate(r.bounds);
                    else { box = r.bounds; any = true; }
                }
            }
            return any ? box : null;
        }

        private IEnumerable<GameObject> Shown => only.Count > 0 ? only.Where(p => p != null) : Parts();

        private Vector3 Direction => new(Mathf.Sin(yaw * Mathf.Deg2Rad) * Mathf.Cos(pitch * Mathf.Deg2Rad), Mathf.Sin(pitch * Mathf.Deg2Rad),
                                         Mathf.Cos(yaw * Mathf.Deg2Rad) * Mathf.Cos(pitch * Mathf.Deg2Rad));

        private Quaternion Rotation => Quaternion.LookRotation(-Direction, Vector3.up);

        /// <summary>Looks at what's shown from <paramref name="from"/> (a direction from its middle; the build's front is +Z),
        /// filling a picture of this aspect.</summary>
        public void Fit(Vector3 from, float aspect) {
            var all = BoundsOf(Parts());
            if (all != null) reach = Mathf.Max(all.Value.extents.magnitude, 1f);
            var box = BoundsOf(Shown) ?? all;
            if (box == null) return;
            FitBox(box.Value, from, aspect);
        }

        /// <summary>V2 (build 100): looks at <paramref name="b"/> (the build instructions' stand-ins) from <paramref name="from"/>.</summary>
        public void FitBox(Bounds b, Vector3 from, float aspect) {
            reach = Mathf.Max(reach, b.extents.magnitude, 1f);
            from = from.sqrMagnitude > 0f ? from.normalized : Vector3.forward;
            yaw = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(from.y, -1f, 1f)) * Mathf.Rad2Deg, -89.5f, 89.5f);
            target = b.center;
            // Near enough that every corner of the box is in the picture (a sphere round it left a flat robot small), and
            // the flat view's size: the box's own outline on the picture's plane.
            var rotation = Rotation;
            var right = rotation * Vector3.right;
            var up = rotation * Vector3.up;
            var back = Direction;
            var tan = Mathf.Tan(Lens * 0.5f * Mathf.Deg2Rad);
            half = 0f;
            distance = 0.5f;
            for (var i = 0; i < 8; i++) {
                var d = Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                var x = Mathf.Abs(Vector3.Dot(d, right)) / aspect;
                var y = Mathf.Abs(Vector3.Dot(d, up));
                half = Mathf.Max(half, x, y);
                distance = Mathf.Max(distance, Vector3.Dot(d, back) + Mathf.Max(x, y) * 1.08f / tan);
            }
            half = Mathf.Max(half * 1.08f, 0.25f);
        }

        /// <summary>V2 (build 102): pans and zooms (keeping the turn) so <paramref name="points"/> fill <paramref name="fill"/>
        /// of the picture, centred: tighter than FitBox, which fits the box round them.</summary>
        public void Tighten(List<Vector3> points, float aspect, float fill = 0.9f) {
            if (points.Count == 0) return;
            var tan = Mathf.Tan(Lens * 0.5f * Mathf.Deg2Rad);
            for (var pass = 0; pass < 3; pass++) {
                Vector2 min = new(float.MaxValue, float.MaxValue), max = new(float.MinValue, float.MinValue);
                foreach (var p in points) {
                    var uv = UvOf(p, aspect);
                    if (uv == null) continue;
                    min = Vector2.Min(min, uv.Value);
                    max = Vector2.Max(max, uv.Value);
                }
                if (min.x > max.x) return;
                var visibleHeight = orthographic ? half * 2f : 2f * distance * tan;
                var rotation = Rotation;
                var middle = (min + max) * 0.5f;
                target += rotation * new Vector3((middle.x - 0.5f) * visibleHeight * aspect, (middle.y - 0.5f) * visibleHeight, 0f);
                var scale = Mathf.Max(max.x - min.x, max.y - min.y) / fill;
                if (scale <= 0.001f) return;
                if (orthographic) half *= scale;
                else distance *= scale;
            }
        }

        /// <summary>Turns round the point it looks at (screen pixels dragged).</summary>
        public void Orbit(Vector2 delta) {
            yaw += delta.x * 0.3f;
            pitch = Mathf.Clamp(pitch - delta.y * 0.3f, -89.5f, 89.5f);
        }

        /// <summary>Slides the view so what's under the mouse follows it (<paramref name="height"/>: the picture's height in
        /// the same pixels as the drag).</summary>
        public void Pan(Vector2 delta, float height) {
            var visible = orthographic ? half * 2f : 2f * distance * Mathf.Tan(Lens * 0.5f * Mathf.Deg2Rad);
            var scale = visible / Mathf.Max(height, 1f);
            var rotation = Rotation;
            target -= (rotation * Vector3.right * delta.x + rotation * Vector3.up * delta.y) * scale;
        }

        /// <summary>Closer (steps > 0) or farther, toward the point it looks at.</summary>
        public void Zoom(float steps) {
            var factor = Mathf.Pow(0.88f, steps);
            distance = Mathf.Clamp(distance * factor, reach * 0.08f, reach * 12f);
            half = Mathf.Clamp(half * factor, reach * 0.02f, reach * 4f);
        }

        // Flat views stand well back (zooming only changes their size), so nothing is cut by the near plane.
        private Vector3 Position => target + Direction * (orthographic ? Mathf.Max(distance, reach * 3f) : distance);

        private Matrix4x4 Projection(float aspect, out float near, out float far) {
            var back = orthographic ? Mathf.Max(distance, reach * 3f) : distance;
            near = Mathf.Max(0.01f, back - reach * 3f);
            far = back + reach * 3f;
            return orthographic ? Matrix4x4.Ortho(-half * aspect, half * aspect, -half, half, near, far)
                : Matrix4x4.Perspective(Lens, aspect, near, far);
        }

        /// <summary>The way it looks from (its middle to the camera).</summary>
        public Vector3 Facing => Direction;

        /// <summary>Where a point shows in the picture (0-1 across and up), or null behind the camera.</summary>
        public Vector2? UvOf(Vector3 point, float aspect) {
            var v = Quaternion.Inverse(Rotation) * (point - Position);
            if (orthographic) return new Vector2(v.x / (half * aspect) * 0.5f + 0.5f, v.y / half * 0.5f + 0.5f);
            if (v.z <= 0.01f) return null;
            var t = Mathf.Tan(Lens * 0.5f * Mathf.Deg2Rad);
            return new Vector2(v.x / (v.z * t * aspect) * 0.5f + 0.5f, v.y / (v.z * t) * 0.5f + 0.5f);
        }

        /// <summary>The ray through a point of the picture (0-1 across and up).</summary>
        public Ray RayAt(Vector2 uv, float aspect) {
            var rotation = Rotation;
            var x = uv.x * 2f - 1f;
            var y = uv.y * 2f - 1f;
            if (orthographic) {
                var origin = Position + rotation * new Vector3(x * half * aspect, y * half, 0f);
                return new Ray(origin, rotation * Vector3.forward);
            }
            var t = Mathf.Tan(Lens * 0.5f * Mathf.Deg2Rad);
            return new Ray(Position, rotation * new Vector3(x * t * aspect, y * t, 1f).normalized);
        }

        /// <summary>Draws it into <paramref name="texture"/> (made when null or another size) on <paramref name="background"/>
        /// (alpha 0 = see-through). The grid, holes and interface are left out.</summary>
        public RenderTexture Render(Color background, int width, int height, RenderTexture texture = null) {
            var camera = Camera.main;
            if (camera == null) return texture;
            if (texture == null || texture.width != width || texture.height != height) {
                if (texture != null) {
                    texture.Release();
                    Object.Destroy(texture);
                }
                texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Robot picture" };
            }
            // Only the chosen parts: the others' renderers off for this render.
            var hidden = new List<Renderer>();
            if (only.Count > 0)
                foreach (var part in Parts())
                    if (!only.Contains(part))
                        foreach (var r in part.GetComponentsInChildren<Renderer>())
                            if (r.enabled) {
                                r.enabled = false;
                                hidden.Add(r);
                            }
            var data = camera.GetUniversalAdditionalCameraData();
            var stack = data != null ? new List<Camera>(data.cameraStack) : null;
            var mask = camera.cullingMask;
            var flags = camera.clearFlags;
            var color = camera.backgroundColor;
            var post = data != null && data.renderPostProcessing;
            var position = camera.transform.position;
            var rotation = camera.transform.rotation;
            var projection = camera.projectionMatrix;
            try {
                data?.cameraStack.Clear();
                camera.cullingMask = ViewHider.MaskOf(camera) & ~((1 << 2) | (1 << 5) | (1 << 8) | (1 << 9) | (1 << 10) | (1 << 11));
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = background;
                if (data != null) data.renderPostProcessing = false;   // post effects write over the alpha
                camera.transform.SetPositionAndRotation(Position, Rotation);
                camera.projectionMatrix = Projection((float)width / height, out _, out _);
                camera.targetTexture = texture;
                Rendering.OutlineFeature.Suppressed = !outlines;
                camera.Render();
            }
            finally {
                camera.targetTexture = null;
                Rendering.OutlineFeature.Suppressed = false;
                camera.transform.SetPositionAndRotation(position, rotation);
                camera.projectionMatrix = projection;
                camera.cullingMask = mask;
                camera.clearFlags = flags;
                camera.backgroundColor = color;
                if (data != null) {
                    data.renderPostProcessing = post;
                    if (stack != null) foreach (var c in stack) data.cameraStack.Add(c);
                }
                foreach (var r in hidden) if (r != null) r.enabled = true;
            }
            return texture;
        }
    }
}
