using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Motion;
using Protobot.Tools;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 219, GitHub #60: "make them movable", "it's a bit hard to tell where the exact ends are"): the size limit
    // as a box in the 3D view (View > Size box): 18 x 18 x 18 in, or any size typed in its card. It sits round the robot by
    // itself; drag the arrow on a face to move it. Each side says how much room is left there (or how far the robot
    // sticks out, in orange, with the parts that do outlined). Only a guide: nothing is refused.
    public class SizeBox : MonoBehaviour {
        private const string OnKey = "V2.SizeBox", SizeKey = "V2.SizeBox.Size";
        private static readonly Color Fits = new(0.35f, 0.85f, 0.55f, 1f), Over = new(1f, 0.62f, 0.2f, 1f);

        public static bool On {
            get => PlayerPrefs.GetInt(OnKey, 0) == 1;
            set => PlayerPrefs.SetInt(OnKey, value ? 1 : 0);
        }

        /// <summary>Across (x), up (y) and front to back (z), inches.</summary>
        public static Vector3 Size {
            get {
                var p = PlayerPrefs.GetString(SizeKey, "18,18,18").Split(',');
                float F(int i) => i < p.Length && float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? Mathf.Clamp(v, 1f, 200f) : 18f;
                return new Vector3(F(0), F(1), F(2));
            }
            set => PlayerPrefs.SetString(SizeKey, string.Join(",", new[] { value.x, value.y, value.z }.Select(v => v.ToString(CultureInfo.InvariantCulture))));
        }

        /// <summary>How far it's been moved from its own place round the robot.</summary>
        public static Vector3 Offset;

        public static void Create(RectTransform root) => Ui.Rect("Size Box", root).Fill().gameObject.AddComponent<SizeBox>().Build();

        private RectTransform card;
        private static RectTransform shownCard;
        /// <summary>How high its card reaches from the bottom (0 when it isn't shown).</summary>
        public static float CardTop => shownCard != null && shownCard.gameObject.activeInHierarchy ? shownCard.anchoredPosition.y + shownCard.rect.height : 0f;
        private TextMeshProUGUI verdict;
        private readonly TMP_InputField[] fields = new TMP_InputField[3];
        private Button center;
        private GameObject walls;
        private Material wallMaterial;
        private Bounds robot;
        private bool any;
        private long version = long.MinValue;
        private List<GameObject> sticking = new();
        private Bounds checkedFor;
        // dragging a face's arrow
        private int dragAxis = -1;
        private Vector3 dragFrom, dragLine, dragOffset;

        private void Build() {
            card = Ui.Panel(transform, "Card", Theme.Panel, 10f).rectTransform;
            card.anchorMin = card.anchorMax = card.pivot = Vector2.zero;
            card.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Column(card, 6f, new RectOffset(14, 14, 10, 12));
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            card.sizeDelta = new Vector2(300f, 0f);
            shownCard = card;

            var head = Ui.Rect("Head", card);
            Ui.Row(head, 6f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            head.Size(-1, 24f);
            Ui.Text(head, "Title", "Size box", Theme.FontBody, Theme.Text, Theme.SemiBold).Size(-1, 24f, 1f);
            Ui.IconButton(head, "Close", Theme.Icon("x"), () => On = false, 24f, 14f).Size(24f, 24f);

            var sizes = Ui.Rect("Sizes", card);
            Ui.Row(sizes, 6f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            sizes.Size(-1, 32f);
            var names = new[] { "Width", "Depth", "Height" };
            for (var i = 0; i < 3; i++) {
                var axis = i == 0 ? 0 : i == 1 ? 2 : 1;
                if (i > 0) Ui.Text(sizes, "By", "×", Theme.FontBody, Theme.TextDim, null, TextAlignmentOptions.Center).Size(14f, 32f);
                fields[i] = Ui.Field(sizes, names[i], "", text => {
                    var size = Size;
                    if (Inch.TryParse(text, out var v) && v > 0f) size[axis] = v;
                    Size = size;
                    Fill();
                });
                fields[i].Size(70f, 32f);
                Ui.Tip(fields[i], names[i], null, "Of the box, in inches");
            }

            verdict = Ui.Text(card, "Verdict", "", Theme.FontSmall, Theme.TextDim);
            verdict.textWrappingMode = TextWrappingModes.Normal;

            var row = Ui.Rect("Buttons", card);
            Ui.Row(row, 6f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            row.Size(-1, 30f);
            var eighteen = Ui.Button(row, "18", "18 in cube", () => { Size = Vector3.one * 18f; Fill(); }, false, 6f, Theme.FontSmall);
            eighteen.Size(100f, 30f);
            Ui.Tip(eighteen, "The V5RC starting size");
            center = Ui.Button(row, "Center", "Center on the robot", () => Offset = Vector3.zero, false, 6f, Theme.FontSmall);
            center.Size(160f, 30f);
            card.gameObject.SetActive(false);

            wallMaterial = new Material(Shader.Find("Sprites/Default")) { name = "Size Box Walls" };
            walls = GameObject.CreatePrimitive(PrimitiveType.Cube);
            walls.name = "Size Box Walls";
            Destroy(walls.GetComponent<Collider>());
            walls.layer = 2;   // (Ignore Raycast: clicks go through it)
            var renderer = walls.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = wallMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            walls.SetActive(false);
            Fill();
        }

        private void Fill() {
            var size = Size;
            var shown = new[] { size.x, size.z, size.y };
            for (var i = 0; i < 3; i++) fields[i].SetTextWithoutNotify(Inch.Format(shown[i]));
        }

        private void OnDestroy() {
            if (walls != null) Destroy(walls);
            if (wallMaterial != null) Destroy(wallMaterial);
            Highlights.Clear("size box");
        }

        private static bool Shown => On && !Sandbox.Running && !Game.SkillsGame.Active && !Game.ReplayViewer.Active && !Game.PlayPage.IsOpen && !NotebookPage.IsOpen
            && !Polycarb.SheetEditor.IsOpen && !HistoryView.IsOpen;

        private void Update() {
            if (!Shown) {
                if (!card.gameObject.activeSelf) return;
                card.gameObject.SetActive(false);
                walls.SetActive(false);
                Highlights.Clear("size box");
                sticking.Clear();
                version = long.MinValue;
                dragAxis = -1;
                return;
            }
            if (!card.gameObject.activeSelf) card.gameObject.SetActive(true);
            // Beside the code window, above the center of gravity's card when that's on.
            card.anchoredPosition = new Vector2(RobotCode.CodePanel.DockedWidth + 14f, Mathf.Max(14f, AdvancedView.CardTop + 10f));
            if (Dynamics.Version != version) {
                version = Dynamics.Version;
                var parts = Parts();
                var box = RobotPicture.BoundsOf(parts);
                any = box != null;
                if (any) robot = box.Value;
                checkedFor = default;
            }
            var limit = Place();
            if (!any) {
                verdict.text = "Nothing built yet";
            }
            else {
                if (checkedFor != limit) {
                    checkedFor = limit;
                    sticking = Parts().Where(p => RobotPicture.BoundsOf(new[] { p }) is { } b && Sticks(b, limit)).ToList();
                    if (sticking.Count > 0) Highlights.Set("size box", sticking, Over, true);
                    else Highlights.Clear("size box");
                }
                verdict.text = Says(limit);
            }
            verdict.color = sticking.Count > 0 ? Over : Theme.TextDim;
            center.gameObject.SetActive(Offset != Vector3.zero);
            walls.SetActive(true);
            walls.transform.SetPositionAndRotation(limit.center, Quaternion.identity);
            walls.transform.localScale = limit.size;
            var tint = sticking.Count > 0 ? Over : Fits;
            wallMaterial.color = new Color(tint.r, tint.g, tint.b, 0.07f);
            Draw(limit, tint);
        }

        private static List<GameObject> Parts() => PartsManager.FindLoadedObjects().Where(p => p != null && !p.IsDeleted() && p.activeInHierarchy).ToList();

        // Round the robot's middle, standing where its lowest part is.
        private Bounds Place() {
            var size = Size;
            var middle = any ? robot.center : new Vector3(0f, size.y / 2f, 0f);
            if (any) middle.y = robot.min.y + size.y / 2f;
            return new Bounds(middle + Offset, size);
        }

        private static bool Sticks(Bounds part, Bounds limit) {
            for (var i = 0; i < 3; i++)
                if (part.min[i] < limit.min[i] - 0.005f || part.max[i] > limit.max[i] + 0.005f) return true;
            return false;
        }

        private string Says(Bounds limit) {
            if (sticking.Count == 0) return "The robot fits. Drag an arrow to move the box.";
            var size = robot.size;
            var small = size.x <= limit.size.x + 0.005f && size.y <= limit.size.y + 0.005f && size.z <= limit.size.z + 0.005f;
            return (sticking.Count == 1 ? "1 part sticks" : sticking.Count + " parts stick") + " out." + (small ? " It fits if the box is moved." : "");
        }

        // ------------------------------------------------------------------ in the view

        private static readonly (int, int)[] Edges = { (0, 1), (2, 3), (4, 5), (6, 7), (0, 2), (1, 3), (4, 6), (5, 7), (0, 4), (1, 5), (2, 6), (3, 7) };

        private void Draw(Bounds limit, Color color) {
            var camera = Overlay.ViewCamera;
            if (camera == null) return;
            Overlay.Begin();
            Vector3 Corner(int i) => new((i & 1) == 0 ? limit.min.x : limit.max.x, (i & 2) == 0 ? limit.min.y : limit.max.y, (i & 4) == 0 ? limit.min.z : limit.max.z);
            foreach (var (a, b) in Edges) Overlay.Line(Corner(a), Corner(b), new Color(color.r, color.g, color.b, 0.9f), 2f);

            if (dragAxis >= 0) {
                var keyboard = UnityEngine.InputSystem.Keyboard.current;
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame || MouseInput.RightButton.wasPressedThisFrame) {
                    Offset = dragOffset;
                    dragAxis = -1;
                    return;
                }
                var along = MirrorTool.AlongLine(camera, dragFrom, dragLine);
                var to = dragOffset;
                to[dragAxis] += Mathf.Round(along * 8f) / 8f * Mathf.Sign(dragLine[dragAxis]);
                Offset = to;
                if (!MouseInput.LeftButton.isPressed) dragAxis = -1;
            }

            var idle = !Placement.IsPlacing && ToolRail.Current == "Transform" && !MouseInput.RightButton.isPressed && !MouseInput.MiddleButton.isPressed;
            for (var axis = 0; axis < 3; axis++)
                foreach (var side in new[] { 1f, -1f }) {
                    var direction = Vector3.zero;
                    direction[axis] = side;
                    // Only the three faces turned to the viewer: their labels don't cover each other.
                    var face = limit.center + Vector3.Scale(limit.extents, direction);
                    var view = camera.orthographic ? camera.transform.forward : (face - camera.transform.position).normalized;
                    if (Vector3.Dot(direction, view) > -0.05f || !Overlay.ToScreen(face, out var at)) continue;
                    var tip = face + direction * (34f * MirrorTool.PerPixel(camera, face));
                    if (!Overlay.ToScreen(tip, out var tipAt)) continue;
                    var outward = (tipAt - at).sqrMagnitude > 1f ? (tipAt - at).normalized : Vector2.up;
                    if (any) {
                        var room = side > 0f ? limit.max[axis] - robot.max[axis] : robot.min[axis] - limit.min[axis];
                        var out_ = room < -0.005f;
                        Overlay.Text(at - outward * 20f, out_ ? Inch.Format(-room) + " out" : Inch.Format(Mathf.Max(0f, room)) + " left", out_ ? Over : Color.white, null, out_);
                    }
                    if (Mathf.Abs(Vector3.Dot(direction, camera.transform.forward)) > 0.97f) continue;   // (can't be dragged pointing at the viewer)
                    var over = idle && dragAxis < 0 && Overlay.DistanceToSegment(Overlay.Mouse, at, tipAt) < 9f;
                    var lit = over || dragAxis == axis;
                    var shade = lit ? Theme.AccentHover : color;
                    Overlay.Line(at, tipAt, shade, lit ? 3.5f : 2.5f, idle, 9f);
                    Overlay.Arrowhead(tipAt + outward * 10f, tipAt, shade, 12f, 11f);
                    if (over && MouseInput.LeftButton.wasPressedThisFrame) {
                        dragAxis = axis;
                        dragFrom = face;
                        dragLine = direction;
                        dragOffset = Offset;
                    }
                }
        }
    }
}
