using UnityEngine;
using System;
using Protobot.InputEvents;

namespace Protobot {
    [RequireComponent(typeof(PivotCamera))]
    public class MousePivotCameraInput : MonoBehaviour, IPivotCameraInput {
        public event Action<Vector2> updateOrbit;
        public event Action<float> updateZoom;
        public event Action<Vector2> updatePan;

        [SerializeField] private float zoomSensitvity = 2f;
        [SerializeField] private float orbitSensitivity = 2f;
        [SerializeField] private bool invertOrbit;
        private int invertOrbitValue => invertOrbit ? -1 : 1;
        [SerializeField] private float panSensitivity = 0.15f;

        [SerializeField] private InputEvent orbitInput;
        [SerializeField] private InputEvent panInput;

        bool disableOrbitInput = false;
        bool disablePanInput = false;

        // V2: the same buttons turn and pan the previews in dialogs (the import window), and the scene behind a
        // dialog stays still.
        private static MousePivotCameraInput instance;
        public static bool OrbitPressed => instance != null && instance.orbitInput != null && instance.orbitInput.IsPressed;
        public static bool PanPressed => instance != null && instance.panInput != null && instance.panInput.IsPressed;

        // V2: the scene's current sensitivities (Preferences changes them), for views that drive the camera themselves
        // (sketching on a part): they used fixed numbers 800x too strong for the wheel.
        public static float ZoomSens => instance != null ? instance.zoomSensitvity : 2f;
        public static float OrbitSens => instance != null ? instance.orbitSensitivity * instance.invertOrbitValue : 2f;
        public static float PanSens => instance != null ? instance.panSensitivity : 0.15f;

        private void Awake() => instance = this;

        private void Start() {
            orbitInput.performed += () => {
                if (panInput.IsPressed) {
                    disablePanInput = true;
                }
            };

            panInput.performed += () => {
                if (orbitInput.IsPressed) {
                    disableOrbitInput = true;
                }
            };

            panInput.canceled += () => {
                disablePanInput = false;
                disableOrbitInput = false;
            };

            orbitInput.canceled += () => {
                disableOrbitInput = false;
                disablePanInput = false;
            };
        }

        private void Update() {
            if (TextInput.ShortcutsPaused)
                return;  // V2: a dialog or the sheet editor is open
            if (orbitInput.IsPressed && !disableOrbitInput) {
                Orbit();
            }

            if (panInput.IsPressed && !disablePanInput) {
                Pan();
            }

            if (!TrackPadScroll())  // V2 (build 141, issue #15): two-finger scroll orbits/pans, pinch zooms
                ZoomScroll();
        }

        // V2 (build 141, issue #15): laptop track pads. Two fingers send scroll events: as the wheel they zoomed, so the
        // view could only be turned with a held button. In track pad mode two-finger scroll orbits, Shift+two-finger pans
        // and a pinch (Windows sends it as Ctrl+scroll) or Ctrl/Cmd+two-finger scroll zooms. Auto (the default) tells a
        // track pad from a wheel by its events: once this computer has sent a sideways scroll in fractions of a notch (a
        // track pad; a mouse wheel goes in whole notches and only up/down), fractional scrolls count as the track pad and
        // whole notches still zoom, so a mouse plugged in beside it works as before.
        public enum TrackPadMode { Auto, Off, On }
        public const string TrackPadKey = "V2.Camera.TrackPad";
        public static TrackPadMode TrackPad {
            get => (TrackPadMode)Mathf.Clamp(PlayerPrefs.GetInt(TrackPadKey, 0), 0, 2);
            set { PlayerPrefs.SetInt(TrackPadKey, (int)value); PlayerPrefs.Save(); }
        }
        public static bool TrackPadSeen { get; private set; }
        // pixels of a mouse drag one notch of two-finger scroll stands for
        public const float PixelsPerNotch = 60f;

        // A scroll in notches (1 = one click of a wheel) on every platform.
        public static Vector2 ScrollNotches() {
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m == null) return Vector2.zero;
            var v = m.scroll.ReadValue();
            if (UnityEngine.InputSystem.InputSystem.settings.scrollDeltaBehavior != UnityEngine.InputSystem.InputSettings.ScrollDeltaBehavior.UniformAcrossAllPlatforms)
                v /= 120f;
            return v;
        }

        static bool Fractional(float notches) => notches != 0 && Mathf.Abs(notches - Mathf.Round(notches)) > 0.01f;

        // Is this scroll from a track pad? (also notes that one is here)
        public static bool IsTrackPad(Vector2 notches) {
            if (notches == Vector2.zero) return false;
            if (Fractional(notches.x)) TrackPadSeen = true;
            switch (TrackPad) {
                case TrackPadMode.Off: return false;
                case TrackPadMode.On: return true;
                default: return TrackPadSeen && (Fractional(notches.x) || Fractional(notches.y) || notches.x != 0);
            }
        }

        static bool CtrlHeld() {
            var k = UnityEngine.InputSystem.Keyboard.current;
            return k != null && (k.ctrlKey.isPressed || k.leftCommandKey.isPressed || k.rightCommandKey.isPressed);
        }
        static bool ShiftHeld() {
            var k = UnityEngine.InputSystem.Keyboard.current;
            return k != null && k.shiftKey.isPressed;
        }

        // Test hook: a scroll to use instead of the mouse's this frame (notches), and keys.
        public static Vector2? TestScroll;
        public static bool TestCtrl, TestShift;

        // True when this frame's scroll was a track pad gesture (handled here).
        private bool TrackPadScroll() {
            var n = TestScroll ?? ScrollNotches();
            if (n == Vector2.zero || !IsTrackPad(n)) return false;
            if (ScrollClaimed != null && ScrollClaimed()) return true;
            if (MouseInput.overUI || !MouseInput.withinScreen) return true;
            if (CtrlHeld() || TestCtrl) {
                // a pinch: zoom by its vertical part, as far as the wheel goes per notch
                var z = Mathf.Abs(n.y) >= Mathf.Abs(n.x) ? n.y : n.x;
                updateZoom?.Invoke(z * 120f * zoomSensitvity);
                return true;
            }
            var drag = n * PixelsPerNotch;
            if (ShiftHeld() || TestShift)
                updatePan?.Invoke(drag * panSensitivity);
            else
                updateOrbit?.Invoke(new Vector2(drag.y * invertOrbitValue * orbitSensitivity, drag.x * orbitSensitivity));
            return true;
        }

        public void Orbit() {
            if (MouseInput.xAxis != 0 || MouseInput.yAxis != 0) {
                float xRot = MouseInput.yAxis * invertOrbitValue * orbitSensitivity;
                float yRot = MouseInput.xAxis * orbitSensitivity;

                updateOrbit?.Invoke(new Vector2(xRot, yRot));
            }
        }

        public void SetInvertOrbit(bool value) {
            invertOrbit = value;
        }

        public void SetOrbitSensitivity(float newSensitivity) {
            orbitSensitivity = newSensitivity;
        }

        public void ZoomMouseY() {
            float mouseYInput = (MouseInput.yAxis * zoomSensitvity) / 12;
            updateZoom?.Invoke(mouseYInput);
        }

        // V2: something else uses the wheel this frame (Ctrl+wheel changes a part's hole count while placing).
        public static System.Func<bool> ScrollClaimed;

        public void ZoomScroll() {
            if (ScrollClaimed != null && ScrollClaimed())
                return;
            if (!MouseInput.overUI && MouseInput.withinScreen) {
                float scrollInput = MouseInput.scrollAxis;
                if (scrollInput != 0)
                    updateZoom?.Invoke(scrollInput * zoomSensitvity);
            }
        }

        public void SetZoomSensitivity(float newSensitivity) {
            zoomSensitvity = newSensitivity;
        }

        public void Pan() {
            Vector2 panValue = new Vector3(MouseInput.xAxis, MouseInput.yAxis) * panSensitivity;
            updatePan?.Invoke(panValue);
        }

        public void SetPanSensitivity(float newSensitivity) {
            panSensitivity = newSensitivity;
        }
    }
}