using Protobot.Interface;
using UnityEngine;

namespace Protobot.Tools {
    /// <summary>
    /// V2 (build 186, the user: like SolidWorks): in the Move tool the flat face under the mouse (not a hole: holes
    /// still grab the part) is highlighted; clicking it picks it, and the next face clicked (another part's, or the
    /// floor) is the one it goes flush against (FlushTool: the least turn, then square to the faces; Shift puts the
    /// point on the point). Its own object, always running (MoveToolManager sits on the Move tool's handles, which
    /// are only switched on while a part is selected).
    /// </summary>
    public class MoveFaces : MonoBehaviour {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() {
            var go = new GameObject("Move Faces");
            DontDestroyOnLoad(go);
            go.AddComponent<MoveFaces>();
        }

        private Placement placement;
        private bool Placing {
            get {
                if (placement == null) placement = FindAnyObjectByType<Placement>();
                return placement != null && placement.placing;
            }
        }

        private void Update() {
            PickFace();
            DrawFace();
        }

        // (moved from MoveToolManager): in the Move tool the flat face under the mouse (not a hole: holes
        // still grab the part) is highlighted; clicking it picks it, and the next face clicked (another part's, or the
        // floor) is the one it goes flush against (FlushTool: the least turn, then square to the faces; Shift puts
        // the point on the point).
        private bool drewFace;
        // The face under the mouse as of the last frame: a click uses it (the click's own frame selects the part first,
        // which puts the Move tool's handles under the mouse).
        private FacePatch hovered;
        private GameObject hoveredPart;
        private Vector3 hoveredPoint;

        private void PickFace() {
            if (ToolRail.Current != "Move" || Placing || FlushTool.Instance != null || Motion.Sandbox.Running) {
                hovered = null;
                return;
            }
            if (MouseInput.LeftButton.wasPressedThisFrame && hovered != null && hoveredPart != null) {
                var normal = hovered.Normal;
                var ray = Overlay.ViewCamera.ScreenPointToRay(MouseInput.Position);
                if (Vector3.Dot(normal, ray.direction) > 0f) normal = -normal;   // the side the mouse sees
                FlushTool.Begin(hoveredPart, hoveredPoint, normal, hovered);
                hovered = null;
                return;
            }
            hovered = null;
            hoveredPart = null;
            if (MouseInput.overUI || !MouseInput.withinScreen || SelectionSystem.SelectionManager.Blocked?.Invoke() == true) return;
            var part = FeaturePicker.PartUnderMouse(out var hit);
            if (part == null || hit.collider.GetComponent<HoleCollider>() != null) return;   // holes grab the part, as before
            hovered = FacePatch.At(hit);
            hoveredPart = part;
            hoveredPoint = hit.point;
        }

        private void DrawFace() {
            if (hovered == null || hovered.transform == null) {
                if (drewFace) Overlay.Begin();
                drewFace = false;
                return;
            }
            Overlay.Begin();
            drewFace = true;
            hovered.Draw(Theme.Accent);   // (build 187: no words by the mouse, as SolidWorks)
        }
    }
}
