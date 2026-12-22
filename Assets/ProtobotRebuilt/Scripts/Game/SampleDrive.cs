using System.Collections;
using System.Linq;
using Protobot.Builds;
using Protobot.GraphicsQuality;
using Protobot.InputEvents;
using Protobot.Interface;
using Protobot.Motion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Game {
    // V2 (build 197): "Drive a robot": from one click a sample robot stands on this season's field, simulated, with its
    // keys on screen: no setup, timer or score. SampleRobots opens a copy of it; once its screws have found their holes
    // the field goes under it (BuildField.Forced: View > Field isn't touched), the sandbox starts and the camera looks
    // over the robot's back. A card says what this is and leads on: a timed run, or building your own. Stopping leaves the
    // robot open to look at and change, like any build.
    public class SampleDrive : MonoBehaviour {
        private static SampleDrive current;

        /// <summary>A sample is being driven (or about to be): its keys are shown instead of the Devices window.</summary>
        public static bool Active => current != null;

        private SampleRobots.Sample sample;
        private string path;
        private float started;
        private bool driving;
        private Sandbox session;
        private Bounds robot;
        private System.Action then;
        private bool playable;   // (a game needs a Brain: the bare drivetrains have none)
        private RectTransform waiting, about, controls;

        /// <summary>Opens a copy of a sample and drives it, or, once it's ready, does <paramref name="then"/> instead (a game with it).</summary>
        public static void Begin(string name, System.Action then = null) {
            var sample = SampleRobots.Find(name);
            var copy = sample != null ? SampleRobots.CopyOf(sample.name) : null;
            if (copy == null) return;
            Cancel();
            if (Sandbox.Running) Sandbox.Stop();
            var go = new GameObject("Sample Drive");
            current = go.AddComponent<SampleDrive>();
            current.sample = sample;
            current.path = copy;
            current.then = then;
            current.started = Time.realtimeSinceStartup;
            SceneBuild.OnGenerateBuild += current.Opened;
            SampleRobots.OpenCopy(copy);   // (may first ask about unsaved changes: closing that question ends this)
        }

        /// <summary>Drops it: the cards go and the field is View > Field's again. The robot stays open.</summary>
        public static void Cancel() {
            if (current == null) return;
            var old = current;
            current = null;
            SceneBuild.OnGenerateBuild -= old.Opened;   // (at once: the next sample opens before this one is destroyed)
            BuildField.Forced = null;
            Destroy(old.gameObject);
        }

        private void OnDestroy() {
            SceneBuild.OnGenerateBuild -= Opened;
            foreach (var r in new[] { waiting, about, controls })
                if (r != null) Destroy(r.gameObject);
            if (current == this) {
                current = null;
                BuildField.Forced = null;
            }
        }

        private void Opened(BuildData data) {
            var manager = FindAnyObjectByType<BuildsManager>();
            if (driving || manager == null || manager.buildPath != path) {   // another build instead
                Cancel();
                return;
            }
            StopAllCoroutines();
            StartCoroutine(GetReady());
        }

        private IEnumerator GetReady() {
            Online.OnlineLaunch.CloseLaunchWindow();
            PlayPage.Close();
            Waiting();
            yield return null;   // (the last build's parts are gone after this frame)
            yield return null;
            // the light field; none on the lowest graphics preset (the grid's floor will do)
            var settings = GraphicsSettingsManager.Current;
            if (then == null && (settings == null || settings.preset != GraphicsPreset.VeryLow)) BuildField.Forced = GameDefinition.Current;
            // the screws find their holes over the next few physics steps: until the count stops growing
            var from = Time.realtimeSinceStartup;
            var changed = from;
            var last = -1;
            while (Time.realtimeSinceStartup - from < 10f) {
                var now = FindObjectsByType<HoleDetector>(FindObjectsSortMode.None).Sum(d => d.holes.Count);
                if (now != last) {
                    last = now;
                    changed = Time.realtimeSinceStartup;
                }
                if (Time.realtimeSinceStartup - changed > 0.6f && !TextInput.ShortcutsPaused) break;
                yield return null;
            }
            while (TextInput.ShortcutsPaused) yield return null;   // a window is open (it asked something): after it
            if (then != null) {
                var next = then;
                Cancel();
                next();
                yield break;
            }
            BuildField.Place();
            yield return null;
            robot = PageStyle.RobotBounds() ?? new Bounds(Vector3.zero, Vector3.one * 16f);   // (the parts are hidden while simulating)
            playable = SkillsGame.RobotProblem() == null;
            Sandbox.Begin();
            if (waiting != null) Destroy(waiting.gameObject);
            if (!Sandbox.Running) {
                Cancel();
                yield break;
            }
            driving = true;
            About();
            Keys();
        }

        private void Update() {
            if (!driving) {
                // the question about unsaved changes was closed, or the build never came
                if (waiting == null && Time.realtimeSinceStartup - started > 120f) Cancel();
                return;
            }
            if (!Sandbox.Running || SkillsGame.Active) {
                Cancel();
                return;
            }
            if (session != Sandbox.Instance) {   // started, or Start again
                session = Sandbox.Instance;
                LookOverIt();
            }
            // the code or devices window open: they're docked where the cards are
            if (about != null) about.gameObject.SetActive(RobotCode.CodePanel.DockedWidth <= 0f);
            if (controls != null) controls.gameObject.SetActive(Devices.DevicesPanel.DockedWidth <= 0f);
        }

        // From behind and above, looking the way the robot drives (the samples' front is +Z).
        private void LookOverIt() {
            if (PivotCamera.Main == null) return;
            var b = robot;
            PivotCamera.Main.SetTransform(new Vector3(b.center.x, b.min.y + 8f, b.center.z + 8f), new Vector3(24f, 0f, 0f), -Mathf.Max(46f, b.size.magnitude * 2.1f));
            session?.SetCamera(Sandbox.CameraMode.Robot);
        }

        // ------------------------------------------------------------------ the cards

        private static RectTransform Card(string name, Vector2 corner, Vector2 position, float width) {
            var panel = Ui.Panel(Interface.Interface.Root, name, Theme.Panel, Theme.RadiusPanel).rectTransform;
            panel.Place(corner, corner, position, new Vector2(width, 0f));
            panel.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Column(panel, 6f, new RectOffset(18, 18, 16, 16));
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var under = Interface.Interface.Root.Find("Tooltip");   // under the windows and tips
            if (under != null) panel.SetSiblingIndex(under.GetSiblingIndex());
            return panel;
        }

        private void Waiting() {
            if (waiting != null) return;
            waiting = Card("Getting Ready", new Vector2(0.5f, 0.5f), Vector2.zero, 380f);
            Ui.Text(waiting, "Title", "Getting " + sample.name + " ready…", 18f, Theme.Text, Theme.SemiBold, TextAlignmentOptions.Center).Size(-1, 28f);
            Ui.Text(waiting, "Line", "Setting up the field and the simulation.", Theme.FontBody, Theme.TextDim, null, TextAlignmentOptions.Center).Size(-1, 24f);
        }

        private void About() {
            about = Card("Sample Drive Card", new Vector2(0f, 1f), new Vector2(14f, -(Interface.Layout.TopBarBottom + 14f)), 330f);
            Ui.Text(about, "Title", sample.name, 19f, Theme.Text, Theme.Bold).Fit(0.8f).Size(-1, 28f);
            var line = Ui.Text(about, "Line", sample.motors.Any(m => m.motor == "Claw")
                ? "Grab a pin with the claw and lift it. There's no timer: Esc stops."
                : "Drive around and push things. There's no timer: Esc stops.", Theme.FontBody, Theme.TextDim);
            line.textWrappingMode = TextWrappingModes.Normal;
            line.Size(-1, 44f);
            Ui.Rect("Gap", about).Size(-1, 2f);
            if (playable) Ui.Button(about, "Timed Run", "Play a one-minute run", TimedRun, true, Theme.Radius).Size(-1, 42f);
            Ui.Button(about, "Build", "Build your own robot", BuildYourOwn, false, Theme.Radius).Size(-1, 42f);
        }

        private void Keys() {
            var card = ControlsCard.Create((RectTransform)Interface.Interface.Root, Interface.Layout.TopBarBottom + 250f);
            controls = (RectTransform)card.transform;
            var under = Interface.Interface.Root.Find("Tooltip");
            if (under != null) controls.SetSiblingIndex(under.GetSiblingIndex());
        }

        private static void TimedRun() {
            var settings = GraphicsSettingsManager.Current;
            var light = settings != null && settings.preset <= GraphicsPreset.Low;
            Cancel();
            Sandbox.Stop();
            SkillsGame.Open(GameDefinition.Current, light, SkillsGame.Mode.Skills);
        }

        private static void BuildYourOwn() {
            Cancel();
            Sandbox.Stop();
            FindAnyObjectByType<BuildsManager>()?.CreateNewBuild();
        }
    }
}
