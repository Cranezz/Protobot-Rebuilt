using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 102, phase D): the Notebook's Exploded view: the robot (or the parts chosen in Pictures) pulled apart for
    // a notebook picture, as CAD exploded views are: each part moves out from the middle (every way, sideways only, or
    // upward), and screws, nuts and spacers slide out along their own axis away from the parts they hold, with a thin
    // trace line back to where they go. Shown through stand-in copies (StandIns): the build itself never moves. The camera,
    // background and size are the Pictures section's (same preview controls); saved in Pictures\Protobot.
    public partial class NotebookPage {
        private static readonly string[] ExplodeWays = { "Out from the middle", "Sideways", "Upward" };
        private StandIns explodeStands;
        private Dictionary<int, GameObject> explodeLive;
        private readonly Dictionary<int, ExplodePart> explodeData = new();
        private Transform explodeLines;
        private Material lineMaterial;

        private class ExplodePart {
            public Vector3 position, center;
            public Quaternion rotation;
            public bool fastener;
            public Vector3 axis;              // a fastener's: the way it slides out (away from what it holds)
            public float length;              // a fastener's size along its axis
            public readonly List<int> holds = new();   // the parts a fastener is in
        }

        private static float ExplodeAmount {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(Key + "Explode", 0.5f));
            set => PlayerPrefs.SetFloat(Key + "Explode", Mathf.Clamp01(value));
        }

        private static int ExplodeWay {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Key + "ExplodeWay", 0), 0, ExplodeWays.Length - 1);
            set => PlayerPrefs.SetInt(Key + "ExplodeWay", value);
        }

        private static bool ExplodeFasteners {
            get => PlayerPrefs.GetInt(Key + "ExplodeFasteners", 1) == 1;
            set => PlayerPrefs.SetInt(Key + "ExplodeFasteners", value ? 1 : 0);
        }

        private static bool ExplodeLinesOn {
            get => PlayerPrefs.GetInt(Key + "ExplodeLines", 1) == 1;
            set => PlayerPrefs.SetInt(Key + "ExplodeLines", value ? 1 : 0);
        }

        private void EnterExploded() {
            if (explodeStands != null) return;
            LeaveInstructions();
            explodeLive = StandIns.LiveParts();
            explodeStands = new StandIns(explodeLive, transform);
            explodeLines = new GameObject("Trace lines").transform;
            explodeLines.SetParent(transform, false);
            // What each part is: where it is, its middle; a fastener's axis and the parts it holds.
            explodeData.Clear();
            var byObject = explodeLive.ToDictionary(p => p.Value, p => p.Key);
            var links = AssemblyOrder.Links(explodeLive.Values.ToList());
            foreach (var (uid, part) in explodeLive) {
                var data = new ExplodePart { position = part.transform.position, rotation = part.transform.rotation };
                var box = RobotPicture.BoundsOf(new[] { explodeStands.roots[uid] });
                data.center = box?.center ?? part.transform.position;
                data.fastener = AssemblyOrder.IsFastener(part);
                if (data.fastener) {
                    var detector = part.GetComponentInChildren<HoleDetector>(true);
                    var hole = part.GetComponentInChildren<HoleCollider>(true);
                    var axis = detector != null ? detector.transform.up : hole != null ? hole.transform.forward : Vector3.zero;
                    if (axis.sqrMagnitude < 0.5f) data.fastener = false;
                    else {
                        if (links.TryGetValue(part, out var next))
                            foreach (var n in next)
                                if (byObject.TryGetValue(n, out var held) && !AssemblyOrder.IsFastener(n)) data.holds.Add(held);
                        data.axis = axis.normalized;
                        data.length = box != null ? Mathf.Abs(Vector3.Dot(box.Value.size, new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z)))) : 0.5f;
                    }
                }
                explodeData[uid] = data;
            }
            // Which way each fastener slides: away from the middle of what it holds.
            foreach (var data in explodeData.Values.Where(d => d.fastener && d.holds.Count > 0)) {
                var middle = Vector3.zero;
                foreach (var held in data.holds) middle += explodeData[held].center;
                middle /= data.holds.Count;
                if (Vector3.Dot(data.center - middle, data.axis) < 0f) data.axis = -data.axis;
            }
            view.only.Clear();   // the stand-ins show what's chosen (the real parts are hidden while this is open)
            PoseExploded();
            FitExploded();
        }

        private void LeaveExploded() {
            if (explodeStands == null) return;
            explodeStands.Dispose();
            explodeStands = null;
            if (explodeLines != null) {
                explodeLines.gameObject.SetActive(false);   // V2 (build 171): gone at once (Destroy waits for the frame's end)
                Destroy(explodeLines.gameObject);
            }
            explodeLines = null;
            if (lineMaterial != null) Destroy(lineMaterial);
            lineMaterial = null;
            view.only.Clear();
            if (chosenOnly && !picking) foreach (var part in chosen) if (part != null) view.only.Add(part);
        }

        private HashSet<int> ExplodedShown() {
            if (!chosenOnly || chosen.Count == 0) return new HashSet<int>(explodeLive.Keys);
            var uids = new HashSet<int>();
            foreach (var (uid, part) in explodeLive) if (chosen.Contains(part)) uids.Add(uid);
            return uids;
        }

        /// <summary>Where each part goes at the current amount, and the trace lines.</summary>
        private void PoseExploded() {
            if (explodeStands == null) return;
            var shown = ExplodedShown();
            var amount = ExplodeAmount * 1.5f;
            var way = ExplodeWay;
            Bounds? all = null;
            foreach (var uid in shown) {
                var c = explodeData[uid].center;
                if (all == null) all = new Bounds(c, Vector3.zero);
                else {
                    var b = all.Value;
                    b.Encapsulate(c);
                    all = b;
                }
            }
            var middle = all?.center ?? Vector3.zero;
            var bottom = all?.min.y ?? 0f;
            Vector3 Offset(ExplodePart d) {
                var away = d.center - middle;
                return way switch {
                    1 => new Vector3(away.x, 0f, away.z) * amount,
                    2 => Vector3.up * (d.center.y - bottom) * amount * 2f,
                    _ => away * amount
                };
            }
            var poses = new Dictionary<int, (Vector3 position, Quaternion rotation)>();
            var lines = new List<(Vector3 from, Vector3 to)>();
            foreach (var uid in shown) {
                var d = explodeData[uid];
                var offset = Offset(d);
                if (d.fastener && ExplodeFasteners) {
                    // With what it holds (their average move), then out along its axis.
                    var held = d.holds.Where(shown.Contains).ToList();
                    var with = held.Count > 0 ? held.Aggregate(Vector3.zero, (s, h) => s + Offset(explodeData[h])) / held.Count : offset;
                    var slide = d.axis * (d.length + 0.75f) * amount * 1.2f;
                    offset = with + slide;
                    if (slide.magnitude > 0.2f) lines.Add((d.center + with, d.center + offset));
                }
                poses[uid] = (d.position + offset, d.rotation);
            }
            explodeStands.Pose(poses);
            DrawTraceLines(ExplodeLinesOn ? lines : new List<(Vector3, Vector3)>());
            redraw = Mathf.Max(redraw, 1);
        }

        private void DrawTraceLines(List<(Vector3 from, Vector3 to)> lines) {
            if (explodeLines == null) return;
            if (lineMaterial == null) {
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                lineMaterial = new Material(shader) { name = "Trace line" };
                var color = background == 1 ? new Color(0.35f, 0.38f, 0.45f) : new Color(0.62f, 0.68f, 0.78f);
                if (lineMaterial.HasProperty("_BaseColor")) lineMaterial.SetColor("_BaseColor", color);
                lineMaterial.color = color;
            }
            var width = Mathf.Max(0.012f, (RobotPicture.BoundsOf(explodeStands.roots.Values.Where(r => r.activeSelf))?.extents.magnitude ?? 10f) * 0.0018f);
            var renderers = explodeLines.GetComponentsInChildren<LineRenderer>(true);
            for (var i = 0; i < Mathf.Max(lines.Count, renderers.Length); i++) {
                if (i >= lines.Count) {
                    renderers[i].gameObject.SetActive(false);
                    continue;
                }
                LineRenderer line;
                if (i < renderers.Length) line = renderers[i];
                else {
                    line = new GameObject("Line").AddComponent<LineRenderer>();
                    line.transform.SetParent(explodeLines, false);
                    line.sharedMaterial = lineMaterial;
                    line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    line.receiveShadows = false;
                    line.positionCount = 2;
                    line.numCapVertices = 2;
                }
                line.gameObject.SetActive(true);
                line.startWidth = line.endWidth = width;
                line.SetPosition(0, lines[i].from);
                line.SetPosition(1, lines[i].to);
            }
        }

        // ------------------------------------------------------------------ the section

        private void ExplodedPage(RectTransform content) {
            EnterExploded();
            PageStyle.Heading(content, "Exploded view", "The robot pulled apart so every part shows, with screws and nuts out along their axes. Its angle and background are its own; the size is the one set in Pictures.");
            var middle = Ui.Rect("Middle", content);
            var row = Ui.Row(middle, 24f);
            row.childForceExpandHeight = true;
            middle.Size(-1, 380f);
            middle.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;

            var left = Ui.Rect("Left", middle);
            Ui.Column(left, 6f);
            left.Size(-1, -1, 1f);
            var frame = Ui.Image(left, "Picture", background == 1 ? Color.white : PageStyle.Stage, 12f);
            frame.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            image = Ui.Rect("Preview", frame.transform).gameObject.AddComponent<RawImage>();
            image.color = Color.white;
            var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = Aspect;
            image.gameObject.AddComponent<PreviewInput>().page = this;
            box = Ui.Image(image.transform, "Box", Color.clear).rectTransform;
            box.gameObject.SetActive(false);
            redraw = Mathf.Max(redraw, 1);
            Ui.Text(left, "Hint", "Drag to turn · right-drag to pan · scroll to zoom", 13f, PageStyle.Faint, null, TextAlignmentOptions.Center).Size(-1, 20f);

            var options = Ui.Rect("Options", middle);
            Ui.Column(options, 6f);
            options.Size(380f, -1f, 0f);
            PageStyle.Label(options, "How far apart");
            var holder = Ui.Rect("Amount", options);
            holder.Size(-1, 30f);
            Ui.Row(holder, 0f);
            var slider = Motion.MotionUi.Slider(holder, ExplodeAmount, 0f, 0f, v => v < 0.005f ? "Together" : Mathf.RoundToInt(v * 100f) + "%", v => {
                ExplodeAmount = v;
                PoseExploded();
            });
            slider.Size(-1, 26f, 1f);
            PageStyle.Label(options, "Parts move");
            PageStyle.Pills(options, ExplodeWays, ExplodeWay, i => {
                ExplodeWay = i;
                PoseExploded();
                Show(section);
            });
            PageStyle.Label(options, "Screws, nuts and spacers");
            PageStyle.Pills(options, new[] { "With their part", "Out along their axis" }, ExplodeFasteners ? 1 : 0, i => {
                ExplodeFasteners = i == 1;
                PoseExploded();
                Show(section);
            });
            if (ExplodeFasteners)
                PageStyle.Pills(options, new[] { "No lines", "Trace lines" }, ExplodeLinesOn ? 1 : 0, i => {
                    ExplodeLinesOn = i == 1;
                    PoseExploded();
                    Show(section);
                });
            ViewOptions(options);   // V2 (build 171): its own angle and background
            PageStyle.Label(options, "Parts");
            PageStyle.Pills(options, new[] { "Whole robot", chosen.Count > 0 ? "Chosen (" + chosen.Count + ")" : "Chosen parts" }, chosenOnly && chosen.Count > 0 ? 1 : 0, i => {
                if (i == 1 && chosen.Count == 0) {
                    Interface.Say("Choose the parts in Pictures (Parts > Chosen parts), then come back", false);
                    return;
                }
                chosenOnly = i == 1;
                PoseExploded();
                FitExploded();
                Show(section);
            });
            PageStyle.Soft(options, "Fit", "Fit the view", () => {
                FitExploded();
                redraw = Mathf.Max(redraw, 1);
            }, 36f);

            var bottom = Ui.Rect("Bottom", content);
            Ui.Row(bottom, 10f);
            bottom.Size(-1, 48f);
            PageStyle.Soft(bottom, "Folder", "Show the folder", Builds.PictureSaver.OpenFolder, 48f);
            Ui.Rect("Space", bottom).Size(-1, -1, 1f);
            var save = Ui.Button(bottom, "Save", "Save picture", () => Save("exploded"), true, 10f, Theme.FontTitle);
            save.Size(200f, 48f);
        }

        /// <summary>Frames the exploded parts from the side the view looks from.</summary>
        private void FitExploded() {
            var shown = explodeStands?.ShownBounds();
            if (shown == null) return;
            view.FitBox(shown.Value, view.Facing, Aspect);
            // then as tight as the parts themselves (the corners of each part's box) and the trace lines allow
            var points = new List<Vector3>();
            foreach (var root in explodeStands.roots.Values)
                if (root.activeSelf)
                    foreach (var r in root.GetComponentsInChildren<Renderer>()) {
                        var b = r.bounds;
                        for (var i = 0; i < 8; i++)
                            points.Add(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)));
                    }
            if (explodeLines != null)
                foreach (var line in explodeLines.GetComponentsInChildren<LineRenderer>())
                    for (var i = 0; i < line.positionCount; i++) points.Add(line.GetPosition(i));
            view.Tighten(points, Aspect);
        }
    }
}
