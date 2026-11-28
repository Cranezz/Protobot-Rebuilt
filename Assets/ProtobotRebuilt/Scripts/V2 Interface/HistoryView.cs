using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DG.Tweening;
using Protobot.Builds;
using Protobot.StateSystems;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 99): the build's history played back in the build view, with a timeline along the bottom like Blender's:
    // start, step back, play / pause, step on, end, a track to drag along, the speed. The robot is shown as it was at
    // that step: parts appear in the order they were placed, moves glide, the parts of the step are outlined.
    //
    // It only looks: the real parts are hidden (their renderers off) and stand-in copies (meshes and materials only,
    // no colliders or scripts) are posed instead, so nothing in the build moves, connects or comes apart; editing is
    // paused (no selecting, tools hidden, no shortcuts) while the camera still turns. "Make the build this point" is the
    // one way to change the build from here, behind two warnings: the build as it was is kept as a version first, and
    // the change is one undo step. Steps are the timeline's entries for the parts still in the build, one per undo step
    // (a part with its screws and nuts placed at once is one step); parts from before the timeline, one at a time.
    public class HistoryView : MonoBehaviour {
        private static HistoryView open;
        public static bool IsOpen => open != null;

        private const string HighlightKey = "history";
        private static readonly float[] Speeds = { 0.5f, 1f, 2f, 4f };
        private const float StepSeconds = 0.45f;   // a step at 1x

        private class Stand {
            public int uid;
            public GameObject root;
            public bool shown;
        }

        private readonly List<List<Timeline.Entry>> steps = new();
        private readonly Dictionary<int, Stand> stands = new();
        private readonly Dictionary<int, GameObject> parts = new();
        private readonly List<Renderer> hidden = new();
        private Transform holder;
        private int at;               // steps shown (0: nothing yet; steps.Count: the build as it is)
        private bool playing;
        private int speed = 1;
        private float nextStep;
        private RectTransform bar, track, fill, head, ticks;
        private TextMeshProUGUI label, playLabel;
        private readonly List<(Image image, int index)> speedPills = new();

        public static void Open() {
            if (open != null) return;
            if (Motion.Sandbox.Running || Game.SkillsGame.Active) {
                Interface.Say("Stop the simulation or game first", false);
                return;
            }
            open = new GameObject("Build History").AddComponent<HistoryView>();
            if (!open.Build()) {
                Destroy(open.gameObject);
                open = null;
            }
        }

        public static void Close() {
            if (open == null) return;
            Destroy(open.gameObject);
            open = null;
        }

        // ------------------------------------------------------------------ the stand-ins

        private bool Build() {
            foreach (var saved in FindObjectsByType<SavedObject>(FindObjectsSortMode.None))
                if (saved.gameObject.activeInHierarchy && !saved.gameObject.IsDeleted()) parts[Timeline.IdOf(saved)] = saved.gameObject;
            // The steps: the entries for parts still in the build, grouped by undo step (the file's by time).
            var inForce = Timeline.Entries.Where(e => (e.step < 0 || e.step <= StateSystem.curIndex) && e.kind != Timeline.Kind.Delete && parts.ContainsKey(e.uid)).ToList();
            foreach (var entry in inForce) {
                var last = steps.Count > 0 ? steps[^1] : null;
                var together = last != null && entry.time > 0 && last[0].time > 0
                               && (entry.step >= 0 ? last[0].step == entry.step : last[0].step < 0 && last[0].time == entry.time);
                if (together) last.Add(entry);
                else steps.Add(new List<Timeline.Entry> { entry });
            }
            if (steps.Count == 0) {
                Interface.Say("Nothing to play back yet: the timeline starts with the next part you place", false);
                return false;
            }
            // The copies (meshes and materials only), and the real parts hidden.
            holder = new GameObject("Stand-ins").transform;
            holder.SetParent(transform, false);
            foreach (var (uid, part) in parts) {
                var root = new GameObject(part.name).transform;
                root.SetParent(holder, false);
                root.SetPositionAndRotation(part.transform.position, part.transform.rotation);
                foreach (var renderer in part.GetComponentsInChildren<Renderer>()) {
                    if (!renderer.enabled || renderer is not MeshRenderer || !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                    var copy = new GameObject(renderer.name);
                    copy.transform.SetParent(root, false);
                    copy.transform.localPosition = part.transform.InverseTransformPoint(renderer.transform.position);
                    copy.transform.localRotation = Quaternion.Inverse(part.transform.rotation) * renderer.transform.rotation;
                    var scale = renderer.transform.lossyScale;
                    var parent = part.transform.lossyScale;
                    copy.transform.localScale = new Vector3(scale.x / Mathf.Max(parent.x, 1e-6f), scale.y / Mathf.Max(parent.y, 1e-6f), scale.z / Mathf.Max(parent.z, 1e-6f));
                    copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    copy.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                    renderer.enabled = false;
                    hidden.Add(renderer);
                }
                stands[uid] = new Stand { uid = uid, root = root.gameObject, shown = true };
            }
            // Editing paused: no selecting, the tools' rail and options away.
            var manager = GameObject.Find("Primary Selection Manager");
            if (manager != null && manager.TryGetComponent(out SelectionSystem.SelectionManager selection)) selection.ClearCurrent();
            Motion.ToolBlock.Push();
            Chrome(true);
            SceneBuild.OnGenerateBuild += OnBuildOpened;   // (another build opened: these copies are of the old one)
            MakeBar();
            Show(steps.Count, false);
            return true;
        }

        private void OnBuildOpened(BuildData _) => Close();

        private void OnDestroy() {
            SceneBuild.OnGenerateBuild -= OnBuildOpened;
            DOTween.Kill(this);
            foreach (var renderer in hidden) if (renderer != null) renderer.enabled = true;
            Motion.Highlights.Clear(HighlightKey);
            Motion.ToolBlock.Pop();
            Chrome(false);
            if (bar != null) Destroy(bar.gameObject);
            if (open == this) open = null;
        }

        private static void Chrome(bool hide) {
            foreach (var name in new[] { "Tool Rail", "Tool Options" }) {
                var t = Interface.Root != null ? Interface.Root.Find(name) : null;
                if (t == null) continue;
                var group = t.gameObject.GetOrAdd<CanvasGroup>();
                group.alpha = hide ? 0f : 1f;
                group.blocksRaycasts = !hide;
            }
        }

        // Where each part is after `count` steps (null: not placed yet).
        private Dictionary<int, (Vector3 position, Quaternion rotation)> PosesAfter(int count) {
            var poses = new Dictionary<int, (Vector3, Quaternion)>();
            for (var i = 0; i < count && i < steps.Count; i++)
                foreach (var e in steps[i]) poses[e.uid] = (e.position, Quaternion.Euler(e.euler));
            return poses;
        }

        // The build after `count` steps; `glide`: moves glide and new parts grow in (playing, stepping on).
        private void Show(int count, bool glide) {
            at = Mathf.Clamp(count, 0, steps.Count);
            var poses = PosesAfter(at);
            DOTween.Kill(this);
            foreach (var stand in stands.Values) {
                var t = stand.root.transform;
                if (!poses.TryGetValue(stand.uid, out var pose)) {
                    if (stand.shown) stand.root.SetActive(false);
                    stand.shown = false;
                    continue;
                }
                if (!stand.shown) {
                    stand.root.SetActive(true);
                    t.SetPositionAndRotation(pose.position, pose.rotation);
                    if (glide) {
                        t.localScale = Vector3.one * 0.6f;
                        t.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetId(this);
                    }
                    else t.localScale = Vector3.one;
                    stand.shown = true;
                    continue;
                }
                t.localScale = Vector3.one;
                if (glide && (Vector3.Distance(t.position, pose.position) > 0.001f || Quaternion.Angle(t.rotation, pose.rotation) > 0.05f)) {
                    t.DOMove(pose.position, 0.3f).SetEase(Ease.InOutQuad).SetId(this);
                    t.DORotateQuaternion(pose.rotation, 0.3f).SetEase(Ease.InOutQuad).SetId(this);
                }
                else t.SetPositionAndRotation(pose.position, pose.rotation);
            }
            // The step's parts outlined.
            if (at > 0 && at <= steps.Count) Motion.Highlights.Set(HighlightKey, steps[at - 1].Select(e => stands.TryGetValue(e.uid, out var s) ? s.root : null).Where(o => o != null), Theme.Accent, true);
            else Motion.Highlights.Clear(HighlightKey);
            UpdateBar();
        }

        private void Update() {
            if (Motion.Sandbox.Running || Game.SkillsGame.Active) {
                Close();
                return;
            }
            if (UnityEngine.InputSystem.Keyboard.current is { } keyboard && Dialog.OpenCount == 0) {
                if (keyboard.escapeKey.wasPressedThisFrame) {
                    Close();
                    return;
                }
                if (keyboard.spaceKey.wasPressedThisFrame) TogglePlay();
                if (keyboard.rightArrowKey.wasPressedThisFrame) StepBy(1);
                if (keyboard.leftArrowKey.wasPressedThisFrame) StepBy(-1);
                if (keyboard.homeKey.wasPressedThisFrame) { playing = false; Show(0, false); }
                if (keyboard.endKey.wasPressedThisFrame) { playing = false; Show(steps.Count, false); }
            }
            if (!playing) return;
            if (Time.unscaledTime < nextStep) return;
            if (at >= steps.Count) {
                playing = false;
                UpdateBar();
                return;
            }
            Show(at + 1, true);
            nextStep = Time.unscaledTime + StepSeconds / Speeds[speed];
        }

        private void StepBy(int by) {
            playing = false;
            Show(at + by, by > 0);
        }

        private void TogglePlay() {
            playing = !playing;
            if (playing && at >= steps.Count) Show(0, false);   // from the start again
            nextStep = Time.unscaledTime;
            UpdateBar();
        }

        // ------------------------------------------------------------------ the bar

        private void MakeBar() {
            bar = Ui.Panel(Interface.Root, "History Bar", Theme.Panel, 10f).rectTransform;
            var tooltip = Interface.Root.Find("Tooltip");
            if (tooltip != null) bar.SetSiblingIndex(tooltip.GetSiblingIndex());
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.offsetMin = new Vector2(16f, 14f);
            bar.offsetMax = new Vector2(-(PartsPanelWidth() + 30f), 14f + 86f);
            bar.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Column(bar, 6f, new RectOffset(14, 14, 8, 10));

            var top = Ui.Rect("Top", bar);
            Ui.Row(top, 6f);
            top.Size(-1, 30f);
            Ui.Text(top, "Title", "Build history", Theme.FontBody, Theme.Text, Theme.Medium).Size(-1, 30f);
            label = Ui.Text(top, "Step", "", Theme.FontSmall, Theme.TextDim);
            label.Size(-1, 30f, 1f);
            for (var i = 0; i < Speeds.Length; i++) {
                var index = i;
                var pill = Ui.Button(top, "Speed " + i, Speeds[i].ToString("0.#", CultureInfo.InvariantCulture) + "×", () => {
                    speed = index;
                    UpdateBar();
                }, false, 6f, 12.5f);
                pill.Size(-1, 26f);
                speedPills.Add(((Image)pill.targetGraphic, i));
            }
            Ui.Rect("Gap", top).Size(8f, 1f);
            var restore = Ui.Button(top, "Restore", "Make the build this point…", RestoreDialog, false, 6f, 12.5f);
            restore.Size(-1, 26f);
            Ui.Tip(restore, "Make the build this point", null, "Turns the real build back to this step (parts placed after it are removed, moved parts go back). Asks twice; the build as it is now is kept as a version first.");
            var close = Ui.Button(top, "Close", "Close", Close, true, 6f, 12.5f);
            close.Size(-1, 26f);
            Ui.Tip(close, "Close the history", "Esc", "Back to building: the build as it is now.");

            var bottom = Ui.Rect("Bottom", bar);
            Ui.Row(bottom, 6f);
            bottom.Size(-1, 30f);
            Button("Start", "Start", () => { playing = false; Show(0, false); }, "The beginning (Home)");
            Button("Back", "Back", () => StepBy(-1), "One step back (Left arrow)");
            var play = Button("Play", "Play", TogglePlay, "Play the build in order (Space)");
            playLabel = play.GetComponentInChildren<TextMeshProUGUI>();
            play.GetComponent<LayoutElement>().preferredWidth = play.GetComponent<LayoutElement>().minWidth = 72f;
            Button("Next", "Next", () => StepBy(1), "One step on (Right arrow)");
            Button("End", "End", () => { playing = false; Show(steps.Count, false); }, "The build as it is now (End)");
            Ui.Rect("Gap", bottom).Size(6f, 1f);

            // The track: a step per tick, the playhead; click or drag along it.
            track = Ui.Image(bottom, "Track", Theme.Field, 5f, true).rectTransform;
            track.Size(-1, 24f, 1f);
            fill = Ui.Image(track, "Fill", Theme.AccentSoft, 5f).rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            ticks = Ui.Rect("Ticks", track).Fill();
            head = Ui.Image(track, "Head", Theme.Accent, 2f).rectTransform;
            head.anchorMin = head.anchorMax = new Vector2(0f, 0.5f);
            head.pivot = new Vector2(0.5f, 0.5f);
            head.sizeDelta = new Vector2(4f, 30f);
            track.gameObject.AddComponent<TrackInput>().view = this;
            if (steps.Count <= 400)
                for (var i = 1; i < steps.Count; i++) {
                    var tick = Ui.Image(ticks, "Tick", new Color(1f, 1f, 1f, 0.16f)).rectTransform;
                    tick.anchorMin = new Vector2((float)i / steps.Count, 0.25f);
                    tick.anchorMax = new Vector2((float)i / steps.Count, 0.75f);
                    tick.sizeDelta = new Vector2(1f, 0f);
                }

            Button Button(string name, string text, Action click, string tip) {
                var b = Ui.Button(bottom, name, text, click, false, 6f, Theme.FontSmall);
                b.Size(-1, 30f);
                Ui.Tip(b, text, null, tip);
                return b;
            }
        }

        private static float PartsPanelWidth() {
            var browser = Interface.Root != null ? Interface.Root.Find("Parts Browser/Panel") as RectTransform : null;
            return browser != null && browser.gameObject.activeInHierarchy ? browser.rect.width + 14f : 0f;
        }

        private void UpdateBar() {
            if (bar == null) return;
            var share = steps.Count == 0 ? 0f : (float)at / steps.Count;
            fill.anchorMax = new Vector2(share, 1f);
            head.anchorMin = head.anchorMax = new Vector2(share, 0.5f);
            playLabel.text = playing ? "Pause" : "Play";
            foreach (var (image, index) in speedPills) image.color = index == speed ? Theme.AccentSoft : Theme.PanelRaised;
            string text;
            if (at == 0) text = "Step 0 of " + steps.Count + " · before the first part";
            else {
                var step = steps[at - 1];
                var first = step[0];
                var what = first.kind == Timeline.Kind.Place ? "Placed" : first.kind == Timeline.Kind.Move ? "Moved" : "Changed";
                var name = parts.TryGetValue(first.uid, out var part) && part != null ? PartLabels.Short(part) : first.partId;
                var others = step.Count - 1;
                var when = first.time > 0 ? " · " + When(first.time) : "";
                text = "Step " + at + " of " + steps.Count + " · " + what + " " + name + (others > 0 ? " and " + others + " more" : "") + when;
            }
            label.text = text;
        }

        private static string When(long time) {
            var local = DateTimeOffset.FromUnixTimeSeconds(time).LocalDateTime;
            var day = local.Date == DateTime.Today ? "today" : local.Date == DateTime.Today.AddDays(-1) ? "yesterday" : local.ToString("MMM d", CultureInfo.InvariantCulture);
            return day + " " + local.ToString("h:mm tt", CultureInfo.InvariantCulture);
        }

        private void Scrub(Vector2 screen) {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, screen, null, out var local)) return;
            var share = Mathf.Clamp01((local.x - track.rect.xMin) / Mathf.Max(track.rect.width, 1f));
            playing = false;
            var count = Mathf.RoundToInt(share * steps.Count);
            if (count != at) Show(count, false);
        }

        private class TrackInput : MonoBehaviour, IPointerDownHandler, IDragHandler {
            public HistoryView view;
            public void OnPointerDown(PointerEventData e) => view.Scrub(e.position);
            public void OnDrag(PointerEventData e) => view.Scrub(e.position);
        }

        // ------------------------------------------------------------------ making the build this point

        private void RestoreDialog() {
            playing = false;
            UpdateBar();
            if (at >= steps.Count) {
                Interface.Say("This is the build as it is now", false);
                return;
            }
            var poses = PosesAfter(at);
            var removed = parts.Keys.Count(uid => !poses.ContainsKey(uid));
            var moved = parts.Count(p => poses.TryGetValue(p.Key, out var pose) && p.Value != null
                                         && (Vector3.Distance(p.Value.transform.position, pose.position) > 0.003f || Quaternion.Angle(p.Value.transform.rotation, pose.rotation) > 0.05f));
            var first = Dialog.Open("Make the build step " + at + "?", new Vector2(520f, 250f));
            Ui.Column(first.Body, 8f);
            var text = Ui.Text(first.Body, "Text",
                "This changes your real build, not just this view: " + removed + (removed == 1 ? " part" : " parts") + " placed after this step will be removed and "
                + moved + (moved == 1 ? " part" : " parts") + " will go back to where they were. Cuts, holes and colors made since stay as they are now.\n\n"
                + "The build as it is now is kept as a version first (Timeline tab), and you can undo it.", Theme.FontBody, Theme.TextDim);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.Size(-1, 150f);
            Ui.Button(first.Footer, "Cancel", "Cancel", first.Close, false, 6f).Size(-1, 34f);
            Ui.Button(first.Footer, "Continue", "Continue…", () => {
                first.Close();
                var second = Dialog.Open("Are you sure?", new Vector2(460f, 190f));
                Ui.Column(second.Body, 8f);
                var sure = Ui.Text(second.Body, "Text", "Remove " + removed + (removed == 1 ? " part" : " parts") + " and move " + moved + " back, so the build is step " + at + " of " + steps.Count + ".", Theme.FontBody, Theme.Warning);
                sure.textWrappingMode = TextWrappingModes.Normal;
                sure.Size(-1, 60f);
                Ui.Button(second.Footer, "Cancel", "Keep the build", second.Close, true, 6f).Size(-1, 34f);
                Ui.Button(second.Footer, "Do it", "Make it step " + at, () => {
                    second.Close();
                    Restore(poses);
                }, false, 6f).Size(-1, 34f);
            }, true, 6f).Size(-1, 34f);
        }

        private void Restore(Dictionary<int, (Vector3 position, Quaternion rotation)> poses) {
            var step = at;
            Versions.Save("Before making it step " + step);
            var targets = parts.Where(p => p.Value != null).ToList();
            Close();   // (the real parts show again)
            // One undo step: every part as it was, then as it becomes.
            foreach (var (_, part) in targets) StateSystem.AddElement(new ObjectElement(part));
            foreach (var (uid, part) in targets) {
                if (!poses.TryGetValue(uid, out var pose)) {
                    new ObjectElement(part).ApplyExistence(false);
                    continue;
                }
                part.transform.SetPositionAndRotation(pose.position, pose.rotation);
            }
            StateSystem.AddState(new State(targets.Select(p => (IElement)new ObjectElement(p.Value)).ToList()));
            Interface.Announce("The build is now step " + step + " (the build before is kept as a version)");
        }
    }
}
