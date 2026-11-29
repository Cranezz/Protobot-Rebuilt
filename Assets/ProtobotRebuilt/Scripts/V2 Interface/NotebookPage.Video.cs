using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Protobot.Builds;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Protobot.Interface {
    // V2 (build 101, phase D): a video of the build from the instructions (Build instructions > Save video…): every step
    // in the chosen range (and parts), its new parts dropping into place and moved parts gliding, outlined while they
    // come in, then the finished build turning. Options (PlayerPrefs): seconds a step (a slider), the camera (still,
    // following the new parts, or orbiting the build), turning to see the new parts (candidate angles near the current
    // one, scored by rays from the camera to points on the new parts against the parts already built: the real parts'
    // colliders, which stay where the parts end up), and see-through parts in the way (the parts those rays hit fade
    // while the step's parts go in). Written as an MP4 by Windows' own encoder (Builds/VideoWriter), or elsewhere (Macs) a
    // QuickTime .mov of JPEG frames (Builds/MovWriter), 30 frames a second,
    // one frame rendered per Unity frame (so the app keeps drawing its progress).
    public partial class NotebookPage {
        private const int VideoFps = 30;
        private const float MinSeconds = 0.3f, MaxSeconds = 3f;
        private static readonly string[] CameraNames = { "Still", "Follows the new parts", "Orbits the build" };
        private bool videoCancel;
        private int videoTurned, videoGhosted;   // steps where the camera turned to see / parts went see-through (tests)

        private static float VideoSeconds {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(Key + "VideoSeconds", 1.2f), MinSeconds, MaxSeconds);
            set => PlayerPrefs.SetFloat(Key + "VideoSeconds", Mathf.Clamp(value, MinSeconds, MaxSeconds));
        }

        // 0 still, 1 follows the new parts, 2 orbits the build
        private static int VideoCamera {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Key + "VideoCamera", 1), 0, 2);
            set => PlayerPrefs.SetInt(Key + "VideoCamera", value);
        }

        private static bool VideoClearView {
            get => PlayerPrefs.GetInt(Key + "VideoClearView", 1) == 1;
            set => PlayerPrefs.SetInt(Key + "VideoClearView", value ? 1 : 0);
        }

        private static bool VideoSeeThrough {
            get => PlayerPrefs.GetInt(Key + "VideoSeeThrough", 1) == 1;
            set => PlayerPrefs.SetInt(Key + "VideoSeeThrough", value ? 1 : 0);
        }

        private static bool VideoFullHd {
            get => PlayerPrefs.GetInt(Key + "Video1080", 1) == 1;
            set => PlayerPrefs.SetInt(Key + "Video1080", value ? 1 : 0);
        }

        // The slider: 0.3 s to 3 s a step, evenly by ratio.
        private static float SecondsAt(float v) => MinSeconds * Mathf.Pow(MaxSeconds / MinSeconds, Mathf.Clamp01(v));
        private static float SliderOf(float seconds) => Mathf.Log(seconds / MinSeconds) / Mathf.Log(MaxSeconds / MinSeconds);

        /// <summary>The steps the video shows: each step of the range on its own (only the chosen parts' entries).</summary>
        private List<Instructions.Page> VideoSteps() => Instructions.Pages(steps, fromStep, toStep, OnlyParts(), int.MaxValue);

        private void VideoDialog() {
            if (exporting) return;
            var dialog = Dialog.Open("Save a video of the build", new Vector2(560f, 560f));
            void Fill() {
                foreach (Transform child in dialog.Body) Destroy(child.gameObject);
                foreach (Transform child in dialog.Footer) Destroy(child.gameObject);
                Ui.Column(dialog.Body, 6f);
                var count = VideoSteps().Count;
                TextMeshProUGUI about = null;
                void Length() {
                    var seconds = count * Mathf.Round(VideoSeconds * VideoFps) / VideoFps + 4f;
                    if (about != null)
                        about.text = count + (count == 1 ? " step" : " steps") + " (the range and parts set for the instructions), about "
                                     + (int)(seconds / 60f) + ":" + ((int)seconds % 60).ToString("00") + " long. "
                                     + (VideoFile.PathFor("", "x").EndsWith(".mp4") ? "Saved as an MP4"
                                         : "Saved as a QuickTime .mov (about " + Mathf.CeilToInt(seconds * (VideoFullHd ? 6f : 3f)) + " MB)") + " in Pictures\\Protobot.";
                }
                PageStyle.Label(dialog.Body, "Speed");
                var speed = Ui.Rect("Speed", dialog.Body);
                Ui.Row(speed, 8f);
                speed.Size(-1, 30f);
                Ui.Text(speed, "Fast", "Fast", Theme.FontSmall, Theme.TextDim).Size(36f, 26f);
                var holder = Ui.Rect("Slider", speed);
                holder.Size(-1, 30f, 1f);
                Ui.Row(holder, 0f);
                var slider = Motion.MotionUi.Slider(holder, SliderOf(VideoSeconds), 0f, 0f, v => SecondsAt(v).ToString("0.0") + " s a step", v => {
                    VideoSeconds = SecondsAt(v);
                    Length();
                });
                slider.Size(-1, 26f, 1f);
                var value = slider.GetComponentInChildren<TextMeshProUGUI>();
                if (value != null) value.Size(96f, 26f);
                Ui.Text(speed, "Slow", "Slow", Theme.FontSmall, Theme.TextDim).Size(36f, 26f);
                PageStyle.Label(dialog.Body, "Camera");
                PageStyle.Pills(dialog.Body, CameraNames, VideoCamera, i => { VideoCamera = i; Fill(); });
                if (VideoCamera != 2)
                    PageStyle.Pills(dialog.Body, new[] { "Keep its angle", "Turn to see the new parts" }, VideoClearView ? 1 : 0, i => { VideoClearView = i == 1; Fill(); });
                PageStyle.Label(dialog.Body, "Parts in the way");
                PageStyle.Pills(dialog.Body, new[] { "Solid", "See-through while parts go in" }, VideoSeeThrough ? 1 : 0, i => { VideoSeeThrough = i == 1; Fill(); });
                PageStyle.Label(dialog.Body, "Size");
                PageStyle.Pills(dialog.Body, new[] { "1280 × 720", "1920 × 1080" }, VideoFullHd ? 1 : 0, i => { VideoFullHd = i == 1; Fill(); });
                about = Ui.Text(dialog.Body, "About", "", Theme.FontSmall, Theme.TextDim);
                about.textWrappingMode = TextWrappingModes.Normal;
                about.Size(-1, 48f);
                Length();
                Ui.Button(dialog.Footer, "Cancel", "Cancel", dialog.Close, false, 6f).Size(-1, 34f);
                var make = Ui.Button(dialog.Footer, "Make video", "Make video", () => {
                    dialog.Close();
                    StartCoroutine(MakeVideo());
                }, true, 6f);
                make.Size(-1, 34f);
                make.interactable = count > 0;
            }
            Fill();
        }

        private static float EaseOut(float t) {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t) * (1f - t);
        }

        private static Vector3 DirectionOf(float yaw, float pitch) =>
            new(Mathf.Sin(yaw * Mathf.Deg2Rad) * Mathf.Cos(pitch * Mathf.Deg2Rad), Mathf.Sin(pitch * Mathf.Deg2Rad),
                Mathf.Cos(yaw * Mathf.Deg2Rad) * Mathf.Cos(pitch * Mathf.Deg2Rad));

        // A camera pose: where it looks, how far, the flat size, its turn.
        private struct Shot {
            public Vector3 target;
            public float distance, half, yaw, pitch;

            public static Shot Of(RobotPicture p) => new() { target = p.target, distance = p.distance, half = p.half, yaw = p.yaw, pitch = p.pitch };

            public static Shot Fit(Bounds box, Vector3 from, float aspect, bool flat) {
                var p = new RobotPicture { orthographic = flat };
                p.FitBox(box, from, aspect);
                return Of(p);
            }

            public void Apply(RobotPicture p) {
                p.target = target;
                p.distance = distance;
                p.half = half;
                p.yaw = yaw;
                p.pitch = pitch;
            }

            public static Shot Lerp(Shot a, Shot b, float t) => new() {
                target = Vector3.Lerp(a.target, b.target, t), distance = Mathf.Lerp(a.distance, b.distance, t), half = Mathf.Lerp(a.half, b.half, t),
                yaw = Mathf.LerpAngle(a.yaw, b.yaw, t), pitch = Mathf.Lerp(a.pitch, b.pitch, t)
            };

            public Vector3 Direction => DirectionOf(yaw, pitch);
        }

        // ------------------------------------------------------------------ what's in the way

        private readonly Dictionary<Mesh, Vector3[]> meshSamples = new();
        private readonly Dictionary<Collider, int> colliderOwners = new();

        /// <summary>Points on the stand-ins of <paramref name="uids"/> as they're posed now (a few vertices of each mesh
        /// and each part's middle), at most about 48.</summary>
        private List<Vector3> PointsOn(IEnumerable<int> uids) {
            var points = new List<Vector3>();
            var roots = uids.Select(uid => stands.roots.TryGetValue(uid, out var r) ? r : null).Where(r => r != null).ToList();
            var each = Mathf.Max(3, 48 / Mathf.Max(1, roots.Count));
            foreach (var root in roots) {
                var filters = root.GetComponentsInChildren<MeshFilter>();
                foreach (var filter in filters) {
                    var mesh = filter.sharedMesh;
                    if (mesh == null) continue;
                    if (!meshSamples.TryGetValue(mesh, out var sample)) {
                        var vertices = mesh.isReadable ? mesh.vertices : new[] { mesh.bounds.center };
                        var take = Mathf.Min(16, vertices.Length);
                        sample = new Vector3[take];
                        for (var i = 0; i < take; i++) sample[i] = vertices[i * vertices.Length / take];
                        meshSamples[mesh] = sample;
                    }
                    var step = Mathf.Max(1, sample.Length * filters.Length / each);
                    for (var i = 0; i < sample.Length; i += step) points.Add(filter.transform.TransformPoint(sample[i]));
                    points.Add(filter.transform.TransformPoint(mesh.bounds.center));
                }
            }
            return points;
        }

        private int OwnerOf(Collider collider) {
            if (colliderOwners.TryGetValue(collider, out var uid)) return uid;
            var saved = collider.GetComponentInParent<SavedObject>();
            uid = saved != null ? Timeline.IdOf(saved) : 0;
            colliderOwners[collider] = uid;
            return uid;
        }

        // The real parts' colliders (where every part ends up; the stand-ins have none): parts and what's in them,
        // without holes, the grid, the interface or deleted parts.
        private const int SightMask = ~((1 << 2) | (1 << 5) | (1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12) | (1 << 14));
        private readonly RaycastHit[] sightHits = new RaycastHit[32];

        /// <summary>How much of <paramref name="points"/> the camera at <paramref name="shot"/> can't see, and which
        /// parts (of <paramref name="blockers"/>) are in the way.</summary>
        private float Blocked(Shot shot, bool flat, float reach, List<Vector3> points, HashSet<int> blockers, HashSet<int> inWay) {
            if (points.Count == 0) return 0f;
            var dir = shot.Direction;
            var eye = shot.target + dir * shot.distance;
            var hidden = 0;
            foreach (var p in points) {
                var origin = flat ? p + dir * reach : eye;
                var toPoint = p - origin;
                var length = toPoint.magnitude - 0.04f;
                if (length <= 0f) continue;
                var count = Physics.RaycastNonAlloc(origin, toPoint.normalized, sightHits, length, SightMask, QueryTriggerInteraction.Ignore);
                var blocked = false;
                for (var i = 0; i < count; i++) {
                    var uid = OwnerOf(sightHits[i].collider);
                    if (uid == 0 || !blockers.Contains(uid)) continue;
                    blocked = true;
                    inWay?.Add(uid);
                }
                if (blocked) hidden++;
            }
            return (float)hidden / points.Count;
        }

        // ------------------------------------------------------------------ see-through

        private readonly Dictionary<Renderer, Material[]> ghosted = new();
        private readonly Dictionary<Material, Material> ghostOf = new();

        private static Material MakeGhost(Material from) {
            var m = new Material(from) { name = from.name + " (see-through)" };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        /// <summary>These parts see-through (the others solid again).</summary>
        private void Ghost(HashSet<int> uids) {
            var want = new HashSet<Renderer>();
            foreach (var uid in uids)
                if (stands.roots.TryGetValue(uid, out var root))
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true)) want.Add(r);
            foreach (var r in ghosted.Keys.ToList())
                if (!want.Contains(r)) {
                    if (r != null) r.sharedMaterials = ghosted[r];
                    ghosted.Remove(r);
                }
            foreach (var r in want) {
                if (ghosted.ContainsKey(r)) continue;
                var originals = r.sharedMaterials;
                ghosted[r] = originals;
                r.sharedMaterials = originals.Select(m => {
                    if (m == null) return null;
                    if (!ghostOf.TryGetValue(m, out var g)) ghostOf[m] = g = MakeGhost(m);
                    return g;
                }).ToArray();
            }
        }

        /// <summary>How solid the see-through parts are (1 solid .. 0 gone).</summary>
        private void GhostAlpha(float alpha) {
            foreach (var (original, ghost) in ghostOf) {
                var color = original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor") : Color.white;
                color.a *= alpha;
                if (ghost.HasProperty("_BaseColor")) ghost.SetColor("_BaseColor", color);
            }
        }

        private void ClearGhosts() {
            foreach (var (r, originals) in ghosted) if (r != null) r.sharedMaterials = originals;
            ghosted.Clear();
            foreach (var ghost in ghostOf.Values) Destroy(ghost);
            ghostOf.Clear();
        }

        // ------------------------------------------------------------------ making it

        private IEnumerator MakeVideo() {
            if (exporting || stands == null) yield break;
            var shots = VideoSteps();
            if (shots.Count == 0) yield break;
            exporting = true;
            videoCancel = false;
            var name = ModelExport.BuildName();
            var folder = PictureSaver.Folder;
            Directory.CreateDirectory(folder);
            var path = VideoFile.PathFor(folder, name + " build");
            var width = VideoFullHd ? 1920 : 1280;
            var height = VideoFullHd ? 1080 : 720;
            var aspect = (float)width / height;
            var mode = VideoCamera;
            var clearView = VideoClearView && mode != 2;
            var seeThrough = VideoSeeThrough;
            var only = OnlyParts();
            var bg = background == 1 ? Color.white : PageStyle.Stage;
            bg.a = 1f;
            var keep = pageIndex;
            var flat = view.orthographic;

            IVideoFile video = null;
            RenderTexture target = null;
            string failed = null;
            try {
                video = VideoFile.Open(path, width, height, VideoFps);
            }
            catch (Exception e) {
                failed = e.Message;
            }
            if (video == null) {
                exporting = false;
                Interface.Say("Couldn't make the video: " + failed, false);
                yield break;
            }
            var frame = new Texture2D(video.Width, video.Height, TextureFormat.RGBA32, false);
            colliderOwners.Clear();
            videoTurned = videoGhosted = 0;
            Physics.SyncTransforms();

            // The whole range as built, framed from the Pictures side (the still camera; where a following one starts
            // and ends); an orbiting camera stands back far enough for every side.
            var cam = new RobotPicture { outlines = true, orthographic = flat };
            stands.Pose(Instructions.PosesAt(steps, shots[^1], only));
            var whole = stands.ShownBounds() ?? new Bounds(Vector3.zero, Vector3.one * 10f);
            var reach = whole.extents.magnitude * 4f + 10f;
            var wide = Shot.Fit(whole, view.Facing, aspect, flat);
            var orbit = wide;
            if (mode == 2)
                for (var a = 0; a < 360; a += 45) {
                    var side = Shot.Fit(whole, DirectionOf(wide.yaw + a, wide.pitch), aspect, flat);
                    orbit.distance = Mathf.Max(orbit.distance, side.distance);
                    orbit.half = Mathf.Max(orbit.half, side.half);
                }
            orbit.target = whole.center;
            const float OrbitSpeed = 15f;   // degrees a second
            var drop = Mathf.Max(6f, whole.size.y * 0.8f);
            (mode == 2 ? orbit : wide).Apply(cam);
            var frames = 0;

            bool Render() {
                if (stands == null || videoCancel) return false;
                target = cam.Render(bg, video.Width, video.Height, target);
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, video.Width, video.Height), 0, 0);
                RenderTexture.active = previous;
                try {
                    video.Add(frame);
                }
                catch (Exception e) {
                    failed = e.Message;
                    return false;
                }
                frames++;
                return true;
            }

            var ok = true;
            var before = Instructions.PosesAt(steps, new Instructions.Page { lastStep = shots[0].firstStep - 1 }, only);
            var framesPerStep = Mathf.Max(6, Mathf.RoundToInt(VideoSeconds * VideoFps));
            var moving = Mathf.Max(4, Mathf.RoundToInt(framesPerStep * 0.6f));
            for (var s = 0; s < shots.Count && ok; s++) {
                var shot = shots[s];
                var after = Instructions.PosesAt(steps, shot, only);
                var changed = new HashSet<int>(shot.entries.Select(e => e.uid).Where(after.ContainsKey));
                // What's built already (and can be in the way): the parts there after this step but the step's own.
                var built = new HashSet<int>(after.Keys.Where(uid => !changed.Contains(uid)));
                stands.Pose(after);
                Bounds? box = null;
                foreach (var uid in changed)
                    if (stands.roots.TryGetValue(uid, out var root))
                        foreach (var r in root.GetComponentsInChildren<Renderer>()) {
                            if (box == null) box = r.bounds;
                            else {
                                var b = box.Value;
                                b.Encapsulate(r.bounds);
                                box = b;
                            }
                        }
                var stepDrop = drop;
                if (mode == 1 && box != null) stepDrop = Mathf.Clamp(box.Value.extents.magnitude * 0.8f, 2f, drop);
                var points = clearView || seeThrough ? PointsOn(changed) : new List<Vector3>();

                // Where the camera goes for this step.
                var from = Shot.Of(cam);
                Shot Frame(Vector3 direction) {
                    if (mode != 1 || box == null) return Shot.Fit(whole, direction, aspect, flat);
                    var near = box.Value;
                    near.Encapsulate(new Bounds(box.Value.center + Vector3.up * stepDrop, box.Value.size));
                    near.size = Vector3.Max(near.size, whole.size * 0.6f);
                    return Shot.Fit(near, direction, aspect, flat);
                }
                Shot to;
                if (mode == 2) {
                    to = orbit;
                    to.yaw = from.yaw + OrbitSpeed * framesPerStep / VideoFps;
                }
                else {
                    // Back toward the chosen side when the view from there is clear; else the angle near it that sees the
                    // new parts best. Straying from the chosen side and turning both cost a little, so the camera only
                    // turns when it clearly helps and comes back after.
                    to = Frame(wide.Direction);
                    if (clearView && points.Count > 0) {
                        float Cost(Shot c, float hidden) =>
                            hidden + 0.12f * Vector3.Angle(c.Direction, wide.Direction) / 90f + 0.2f * Vector3.Angle(c.Direction, from.Direction) / 90f;
                        var home = Blocked(to, flat, reach, points, built, null);
                        // (with parts in the way see-through the new parts show anyway: it turns only for a mostly hidden step)
                        if (home > (seeThrough ? 0.4f : 0.1f)) {
                            var best = to;
                            var bestCost = Cost(to, home);
                            var here = Frame(from.Direction);
                            var candidates = new List<Shot> { here };
                            foreach (var dPitch in new[] { 0f, 12f, 24f, -10f })
                                foreach (var dYaw in new[] { 20f, -20f, 40f, -40f, 60f, -60f, 0f })
                                    candidates.Add(Frame(DirectionOf(wide.yaw + dYaw, Mathf.Clamp(wide.pitch + dPitch, 12f, 65f))));
                            foreach (var candidate in candidates) {
                                var hidden = Blocked(candidate, flat, reach, points, built, null);
                                if (hidden > home - 0.1f) continue;   // not clearly better than the chosen side
                                var cost = Cost(candidate, hidden);
                                if (cost < bestCost) {
                                    bestCost = cost;
                                    best = candidate;
                                }
                            }
                            if (Vector3.Angle(best.Direction, wide.Direction) > 1f) videoTurned++;
                            to = best;
                        }
                    }
                }
                // Parts still in the way from there: see-through while the step's parts go in (and those in front of
                // where the new parts drop from).
                var inWay = new HashSet<int>();
                if (seeThrough && points.Count > 0) {
                    Blocked(to, flat, reach, points, built, inWay);
                    Blocked(to, flat, reach, points.Select(p => p + Vector3.up * stepDrop * 0.5f).ToList(), built, inWay);
                }
                if (inWay.Count > 0) videoGhosted++;
                Ghost(inWay);
                GhostAlpha(1f);
                Motion.Highlights.Set(InstructionsKey, changed.Select(uid => stands.roots.TryGetValue(uid, out var r) ? r : null).Where(r => r != null), Theme.Accent, true);

                // The step's parts where they start (new ones above their place, shown so Highlights finds them).
                var startPoses = before;
                void PoseAt(float t) {
                    var poses = new Dictionary<int, (Vector3 position, Quaternion rotation)>(after);
                    foreach (var uid in changed) {
                        var end = after[uid];
                        (Vector3 position, Quaternion rotation) start = startPoses.TryGetValue(uid, out var was) ? was : (end.position + Vector3.up * stepDrop, end.rotation);
                        poses[uid] = (Vector3.LerpUnclamped(start.position, end.position, t), Quaternion.Slerp(start.rotation, end.rotation, t));
                    }
                    stands.Pose(poses);
                }
                PoseAt(0f);
                yield return null;   // the outlines go on in Highlights' LateUpdate
                for (var f = 0; f < framesPerStep && ok; f++) {
                    if (stands == null) {
                        ok = false;
                        break;
                    }
                    if (exportStatus != null) exportStatus.text = "Making the video: step " + (s + 1) + " of " + shots.Count + "…";
                    if (mode == 2) Shot.Lerp(from, to, (f + 1f) / framesPerStep).Apply(cam);
                    else Shot.Lerp(from, to, EaseOut((f + 1f) / Mathf.Max(1, moving * 0.8f))).Apply(cam);
                    // See-through fades in quickly, holds while the parts go in, then turns solid again.
                    if (inWay.Count > 0) {
                        var fadeIn = Mathf.SmoothStep(0f, 1f, (f + 1f) / Mathf.Max(1f, moving * 0.25f));
                        var fadeOut = Mathf.SmoothStep(0f, 1f, (framesPerStep - f - 1f) / Mathf.Max(1f, (framesPerStep - moving) * 0.8f));
                        GhostAlpha(1f - 0.8f * Mathf.Min(fadeIn, fadeOut));
                    }
                    PoseAt(EaseOut((f + 1f) / moving));
                    ok = Render();
                    yield return null;
                }
                before = after;
            }
            // The finished build: the camera easing back out and turning a little (an orbit carries on).
            if (stands != null) {
                Ghost(new HashSet<int>());
                Motion.Highlights.Clear(InstructionsKey);
            }
            if (ok) {
                yield return null;
                var from = Shot.Of(cam);
                var end = mode == 2 ? orbit : wide;
                var ending = VideoFps * 4;
                for (var f = 0; f < ending && ok; f++) {
                    if (exportStatus != null) exportStatus.text = "Making the video: the finished build…";
                    var c = EaseOut((f + 1f) / (VideoFps * 0.8f));
                    var at = Shot.Lerp(from, end, c);
                    at.yaw = mode == 2 ? from.yaw + OrbitSpeed * (f + 1f) / VideoFps : Mathf.LerpAngle(from.yaw, end.yaw, c) + 40f * Mathf.SmoothStep(0f, 1f, (float)f / ending);
                    at.Apply(cam);
                    ok = Render();
                    yield return null;
                }
            }

            try {
                if (ok) video.Finish();
                else video.Dispose();
            }
            catch (Exception e) {
                failed = e.Message;
                ok = false;
            }
            if (!ok) {
                try {
                    if (File.Exists(path)) File.Delete(path);
                }
                catch { }
            }
            if (target != null) {
                target.Release();
                Destroy(target);
            }
            Destroy(frame);
            ClearGhosts();
            exporting = false;
            if (stands != null) ShowPage(keep);
            if (exportStatus != null) exportStatus.text = ok ? "Saved in Pictures\\Protobot" : "";
            if (ok) {
                Audio.Sounds.Play(Audio.Sounds.Tick);
                Interface.Announce("Saved a video of the build in Pictures\\Protobot: " + Path.GetFileName(path));
            }
            else if (!videoCancel || failed != null) Interface.Say("Couldn't make the video" + (failed != null ? ": " + failed : ""), false);
        }
    }
}
