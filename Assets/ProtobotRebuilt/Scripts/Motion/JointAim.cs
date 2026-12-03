using Protobot.Interface;
using Protobot.Tools;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (the user's ask: a universal joint's ends can each be pointed where they should go, and they stay that way while
    // it turns): a selected universal joint (Transform tool) shows a handle off the end of each yoke, on the line its
    // shaft goes along. Drag one and that end swings round the cross toward the mouse (up to 45° from the other end's
    // line), with what's on it (its shaft and what's locked on that). An end whose shaft turns in bearings stays put
    // (aim the other end). One undo step. Turning the shafts afterwards keeps both ends where they were aimed
    // (UniversalJoint.Resync).
    public class JointAim : MonoBehaviour {
        private static JointAim instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || instance != null) return;
            instance = new GameObject("Joint Aim") { hideFlags = HideFlags.HideInHierarchy }.AddComponent<JointAim>();
            DontDestroyOnLoad(instance.gameObject);
        }

        public static bool Busy => instance != null && instance.aiming != null;

        private UniversalJoint aiming;
        private bool far;
        private const float Reach = 0.95f;   // inches from the cross to a handle

        private void Update() {
            var joint = aiming;
            if (joint == null) {
                var part = ToolRail.Current == "Transform" && !Placement.IsPlacing && !Sandbox.Running && !TurnDrag.Busy ? SelectTool.SelectedPart : null;
                joint = part != null ? part.GetComponent<UniversalJoint>() : null;
            }
            if (joint == null || !joint.enabled || joint.Yoke == null || joint.gameObject.IsDeleted() || Sandbox.Running) {
                Stop();
                return;
            }
            if (Overlay.ViewCamera == null) return;
            Overlay.Begin();
            var c = joint.Cross;
            var mouse = Overlay.Mouse;
            if (!Overlay.ToScreen(c, out var sc)) return;
            var hoverEnd = -1;
            for (var end = 0; end < 2; end++) {
                var isFar = end == 1;
                var tip = c + (isFar ? joint.FarOut : joint.NearOut) * Reach;
                if (!Overlay.ToScreen(tip, out var st)) continue;
                var active = aiming != null && far == isFar;
                var hovered = aiming == null && Vector2.Distance(mouse, st) < 11f;
                if (hovered) hoverEnd = end;
                var color = active || hovered ? Theme.AccentHover : Theme.Accent;
                Overlay.Line(sc, st, color * new Color(1f, 1f, 1f, 0.7f), 1.5f);
                Overlay.Disc(st, active || hovered ? 7.5f : 6f, color, true);
                Overlay.Ring(st, active || hovered ? 7.5f : 6f, Color.white, 1.5f);
            }
            if (aiming != null) {
                // Toward where the mouse meets the plane through the cross facing the camera.
                var camera = Overlay.ViewCamera;
                var ray = camera.ScreenPointToRay(MouseInput.Position);
                var plane = new Plane(-camera.transform.forward, c);
                if (plane.Raycast(ray, out var enter)) joint.AimTo(ray.GetPoint(enter) - c);
                Overlay.MouseText("Bent " + joint.Bend.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "° (45° most)", Theme.Accent, null, true);
                if (!MouseInput.LeftButton.isPressed) Stop();
                return;
            }
            if (hoverEnd >= 0) {
                Overlay.MouseText(hoverEnd == 1 ? "Drag to aim the far end" : "Drag to aim this end", Color.white);
                if (MouseInput.LeftButton.wasPressedThisFrame && joint.BeginAim(hoverEnd == 1)) {
                    aiming = joint;
                    far = hoverEnd == 1;
                }
            }
        }

        private void Stop() {
            if (aiming != null) aiming.EndAim();
            aiming = null;
        }
    }
}
