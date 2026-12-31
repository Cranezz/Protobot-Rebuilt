using System.Collections.Generic;
using Protobot.Tools;
using UnityEngine;

namespace Protobot.Interface {
    // V2 (build 219, a player's asks: "having a way to toggle shade quickly and remove everything on the ui would help",
    // "maybe changing the background color"):
    // - Even light (View menu, the sun button under the view cube, Shift+S): no shadows and light from every side, so nothing
    //   in the robot's dark insides is hidden. Edges still read: the main light stays the strongest.
    // - Hide the interface (View menu, F10; F10 or Esc brings it back): just the robot.
    // - The 3D view's background color (Settings > Appearance), over the light or dark view's own; none = the view's own.
    public class ViewLook : MonoBehaviour {
        private const string EvenKey = "V2.EvenLight", BackKey = "V2.Background";
        private static ViewLook instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            Keybinds.Add("EvenLight", "Camera", "Even light: no shadows or dark sides, on and off", "Shift+S");
            Keybinds.Add("HideInterface", "Camera", "Hide the interface (again, or Esc, brings it back)", "F10");
            if (Application.isBatchMode) return;
            instance = new GameObject("View Look").AddComponent<ViewLook>();
            DontDestroyOnLoad(instance.gameObject);
        }

        // ------------------------------------------------------------------ even light

        public static bool EvenLight {
            get => PlayerPrefs.GetInt(EvenKey, 0) == 1;
            set => PlayerPrefs.SetInt(EvenKey, value ? 1 : 0);
        }

        private bool even;
        private readonly Dictionary<Light, (float intensity, LightShadows shadows)> lights = new();
        private readonly List<GameObject> fill = new();

        // The scene's lights lose their shadows and some strength; soft ones from the viewer and round about fill in the
        // rest. (More ambient light alone made it darker: the parts are metal, and metal only shows light that hits it.)
        private void ShowEven(bool on) {
            even = on;
            foreach (var (light, was) in lights)
                if (light != null) (light.intensity, light.shadows) = was;
            lights.Clear();
            foreach (var f in fill) if (f != null) Destroy(f);
            fill.Clear();
            if (!on || Camera.main == null) return;
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None)) {
                if (light.type != LightType.Directional || !light.enabled) continue;
                lights[light] = (light.intensity, light.shadows);
                light.intensity *= 0.6f;
                light.shadows = LightShadows.None;
            }
            Fill(Camera.main.transform, Vector3.zero, 0.55f);
            Fill(null, new Vector3(-60f, 30f, 0f), 0.35f);    // up from below
            Fill(null, new Vector3(10f, 120f, 0f), 0.3f);
            Fill(null, new Vector3(10f, 240f, 0f), 0.3f);
        }

        private void Fill(Transform with, Vector3 angles, float intensity) {
            var go = new GameObject("Even Light");
            go.transform.SetParent(with != null ? with : transform, false);
            go.transform.localEulerAngles = angles;
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            fill.Add(go);
        }

        // ------------------------------------------------------------------ the interface out of the way

        public static bool Hidden { get; private set; }
        private static readonly List<(Canvas canvas, bool was)> canvases = new();

        public static void Hide(bool on) {
            if (Hidden == on) return;
            Hidden = on;
            if (!on) {
                foreach (var (canvas, was) in canvases) if (canvas != null) canvas.enabled = was;
                canvases.Clear();
                ShowCube(true);
                return;
            }
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) {
                if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
                canvases.Add((canvas, canvas.enabled));
                canvas.enabled = false;
            }
            ShowCube(false);
            hintUntil = Time.unscaledTime + 3f;
        }

        // The view cube is a 3D object with a camera of its own.
        private static void ShowCube(bool on) {
            var cube = GameObject.Find("Orbit UI");
            if (cube == null) return;
            foreach (var r in cube.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !on;
            foreach (var c in cube.GetComponentsInChildren<Collider>(true)) c.enabled = on;
        }

        private static float hintUntil;
        private GUIStyle hint;

        // The one line on how to get it back (the canvases are off, so it's drawn here), gone after three seconds.
        private void OnGUI() {
            if (!Hidden || Time.unscaledTime > hintUntil) return;
            hint ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            hint.fontSize = Mathf.RoundToInt(Mathf.Max(13f, Screen.height / 60f));
            var alpha = Mathf.Clamp01(hintUntil - Time.unscaledTime);
            var size = new Vector2(hint.fontSize * 24f, hint.fontSize * 2.4f);
            var box = new Rect((Screen.width - size.x) / 2f, Screen.height - size.y * 1.8f, size.x, size.y);
            var before = GUI.color;
            GUI.color = new Color(0.05f, 0.06f, 0.08f, 0.8f * alpha);
            GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, GUI.color, 0f, size.y / 2f);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(box, "Press " + Keybinds.Label("HideInterface") + " or Esc to show the interface", hint);
            GUI.color = before;
        }

        // ------------------------------------------------------------------ background color

        /// <summary>The 3D view's color, or null for the light or dark view's own.</summary>
        public static Color? Background {
            get => ColorUtility.TryParseHtmlString("#" + PlayerPrefs.GetString(BackKey, "-"), out var c) ? c : null;
            set {
                if (value == null) PlayerPrefs.DeleteKey(BackKey);
                else PlayerPrefs.SetString(BackKey, ColorUtility.ToHtmlStringRGB(value.Value));
            }
        }

        private Color own;                      // the view's own color, for when the chosen one is taken off
        private Color? painted;

        /// <summary>What the view's own color is now, for the picker to start from.</summary>
        public static Color ViewColor {
            get {
                var c = Background ?? (Camera.main != null ? Camera.main.backgroundColor : Color.gray);
                c.a = 1f;
                return c;
            }
        }

        /// <summary>Shows a changed color at once.</summary>
        public static void Repaint() { if (instance != null) instance.PaintBackground(); }

        private void PaintBackground() {
            var camera = Camera.main;
            if (camera == null) return;
            var want = Background;
            // The original's Light Mode sets the color itself: what's there and isn't ours is the view's own.
            if (painted == null || camera.backgroundColor != painted.Value) own = camera.backgroundColor;
            if (want == null) {
                if (painted != null && camera.backgroundColor == painted.Value) camera.backgroundColor = own;
                painted = null;
                return;
            }
            var color = want.Value;
            color.a = own.a;
            if (camera.backgroundColor != color) camera.backgroundColor = color;
            painted = camera.backgroundColor;
        }

        // ------------------------------------------------------------------

        private void Update() {
            var building = !Game.SkillsGame.Active && !Game.ReplayViewer.Active;
            if (even != (EvenLight && building)) ShowEven(EvenLight && building);
            if (Time.frameCount % 5 == 0) PaintBackground();
            if (Hidden && (!building || UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)) Hide(false);
            if (InputEvents.TextInput.IsTyping || InputEvents.TextInput.ShortcutsPaused && !Hidden) return;
            if (Keybinds.Pressed("EvenLight") && building) EvenLight = !EvenLight;
            if (Keybinds.Pressed("HideInterface") && building && Dialog.OpenCount == 0) Hide(!Hidden);
        }
    }
}
