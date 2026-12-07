using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Protobot.Interface {
    // V2 (build 163, a player's ask: "snap to a view like Onshape", and the owner's: "make the gizmo top right a viewing
    // square"): the axis gizmo is a view cube (faces FRONT/BACK/LEFT/RIGHT/TOP/BOTTOM in the same orbit picture, turning
    // with the camera). Click a face, an edge or a corner and the camera turns to look from there (26 views, as Onshape's
    // and SolidWorks' cubes); the part under the mouse lights up; dragging it still orbits. Keys Shift+1..7 are Onshape's
    // Front, Back, Left, Right, Top, Bottom and Isometric; the View menu lists them. The build's front is +Z.
    public class ViewSnap : MonoBehaviour {
        public static ViewSnap Instance { get; private set; }

        public static readonly (string id, string label, string key, Vector3 from)[] Views = {
            ("ViewFront", "Front", "Shift+Digit1", Vector3.forward),
            ("ViewBack", "Back", "Shift+Digit2", Vector3.back),
            ("ViewLeft", "Left", "Shift+Digit3", Vector3.left),
            ("ViewRight", "Right", "Shift+Digit4", Vector3.right),
            ("ViewTop", "Top", "Shift+Digit5", Vector3.up),
            ("ViewBottom", "Bottom", "Shift+Digit6", Vector3.down),
            ("ViewIso", "Isometric", "Shift+Digit7", new Vector3(1f, 1f, 1f)),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() {
            foreach (var v in Views) Tools.Keybinds.Add(v.id, "Camera", v.label + " view", v.key);
            if (Instance != null) return;
            var go = new GameObject("View Snap");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ViewSnap>();
        }

        /// <summary>Turns the camera (round its focus, same distance) to look at the build from <paramref name="from"/>
        /// (a direction in the world: the camera ends up that way from the focus).</summary>
        public static void Snap(Vector3 from) {
            var cam = PivotCamera.Main;
            if (cam == null || from.sqrMagnitude < 1e-6f) return;
            from.Normalize();
            // Seen from straight above or below, the front (+Z) is at the bottom (top) of the screen, as in CAD programs.
            var up = Mathf.Abs(from.y) > 0.99f ? (from.y > 0f ? Vector3.back : Vector3.forward) : Vector3.up;
            var target = Quaternion.LookRotation(-from, up);
            cam.transform.DOKill();
            cam.orbitRot = target.eulerAngles;
            cam.transform.DORotateQuaternion(target, 0.35f).SetEase(Ease.OutCubic);
            Audio.Sounds.Play(Audio.Sounds.Tick);
        }

        private bool Blocked() =>
            Protobot.InputEvents.TextInput.IsTyping || Protobot.InputEvents.TextInput.ShortcutsPaused || Game.SkillsGame.Active || Game.ReplayViewer.Active || HistoryView.IsOpen;

        // ------------------------------------------------------------------ clicks on the axis gizmo

        private RectTransform button;
        private Camera orbitCamera;
        private Transform gizmo;
        private Vector2 downAt;
        private float downTime;
        private bool down;

        private void Update() {
            if (Blocked()) {
                down = false;
                return;
            }
            foreach (var v in Views)
                if (Tools.Keybinds.Pressed(v.id)) {
                    Snap(v.from);
                    return;
                }
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (!Find()) return;
            var pos = mouse.position.ReadValue();
            // the part of the cube under the mouse lights up (not while dragging it round)
            Highlight(!mouse.leftButton.isPressed && Over(pos) && Pick(pos, out var hover) ? hover : Vector3.zero);
            if (mouse.leftButton.wasPressedThisFrame && Over(pos)) {
                down = true;
                downAt = pos;
                downTime = Time.unscaledTime;
            }
            if (down && mouse.leftButton.wasReleasedThisFrame) {
                down = false;
                // A click, not a drag (dragging the gizmo orbits, as before).
                if ((pos - downAt).magnitude < 5f && Time.unscaledTime - downTime < 0.5f && Over(pos) && Pick(pos, out var from)) Snap(from);
            }
        }

        private bool Find() {
            if (button == null) {
                var canvas = GameObject.Find("Build Canvas");
                button = canvas != null ? canvas.transform.Find("Camera Options/Orbit Button") as RectTransform : null;
            }
            if (orbitCamera == null) {
                var named = GameObject.Find("Orbit Camera");
                if (named != null) orbitCamera = named.GetComponent<Camera>();
            }
            if (gizmo == null) {
                var orbit = GameObject.Find("Orbit UI");
                if (orbit != null) gizmo = orbit.transform;
            }
            if (gizmo != null && cube == null && Theme.Bold != null) BuildCube();
            return button != null && button.gameObject.activeInHierarchy && orbitCamera != null && gizmo != null;
        }

        private Camera UiCamera() {
            var canvas = button.GetComponentInParent<Canvas>();
            return canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
        }

        private bool Over(Vector2 screen) => RectTransformUtility.RectangleContainsScreenPoint(button, screen, UiCamera());

        /// <summary>Which view a point on the cube asks for: a face looks square at it, an edge from between its two
        /// faces, a corner from between three (the camera then looks from that side).</summary>
        public bool Pick(Vector2 screen, out Vector3 from) {
            from = Vector3.zero;
            if (cube == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(button, screen, UiCamera(), out var local)) return false;
            var rect = button.rect;
            var uv = new Vector2((local.x - rect.xMin) / rect.width, (local.y - rect.yMin) / rect.height);
            var ray = orbitCamera.ViewportPointToRay(uv);
            var inCube = new Ray(cube.InverseTransformPoint(ray.origin), cube.InverseTransformDirection(ray.direction));
            if (!new Bounds(Vector3.zero, Vector3.one * Half * 2f).IntersectRay(inCube, out var distance)) return false;
            var p = inCube.GetPoint(distance);
            for (var i = 0; i < 3; i++)
                if (Mathf.Abs(p[i]) > Half - Band) from[i] = Mathf.Sign(p[i]);
            return from != Vector3.zero;
        }

        // ------------------------------------------------------------------ the cube

        private const float Half = 0.55f;    // in the gizmo's units (its arrows reached 1)
        private const float Band = 0.17f;    // how far in from a face's edge counts as the edge (or corner)
        private Transform cube, lit;
        private MeshRenderer litRenderer;
        private Vector3 litNow;

        private static readonly (Vector3 normal, Vector3 up, string label, float shade)[] Faces = {
            (Vector3.forward, Vector3.up, "FRONT", 0.86f),
            (Vector3.back, Vector3.up, "BACK", 0.86f),
            (Vector3.right, Vector3.up, "RIGHT", 0.8f),
            (Vector3.left, Vector3.up, "LEFT", 0.8f),
            (Vector3.up, Vector3.back, "TOP", 0.94f),
            (Vector3.down, Vector3.forward, "BOTTOM", 0.72f),
        };

        private static Material Flat(Color color) {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(shader);
            m.SetColor("_BaseColor", color);
            m.color = color;
            return m;
        }

        private void BuildCube() {
            // The arrows and the ball go (kept in the scene, not drawn)
            foreach (Transform child in gizmo) {
                foreach (var g in child.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) g.enabled = false;
                foreach (var r in child.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
            var layer = gizmo.gameObject.layer;
            cube = new GameObject("View Cube").transform;
            cube.SetParent(gizmo, false);
            cube.gameObject.layer = layer;
            var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var box = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            GameObject Piece(string name, Mesh mesh, Material material, Transform parent) {
                var go = new GameObject(name) { layer = layer };
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                return go;
            }
            foreach (var (normal, up, label, shade) in Faces) {
                var rotation = Quaternion.LookRotation(-normal, up);
                var face = Piece(label, quad, Flat(new Color(shade, shade * 1.01f, shade * 1.04f)), cube);
                face.transform.localPosition = normal * Half;
                face.transform.localRotation = rotation;
                face.transform.localScale = Vector3.one * Half * 2f;
                var text = new GameObject(label + " label") { layer = layer }.AddComponent<TextMeshPro>();
                text.transform.SetParent(cube, false);
                text.transform.localPosition = normal * (Half + 0.01f);
                text.transform.localRotation = rotation;
                text.rectTransform.sizeDelta = new Vector2(Half * 1.8f, Half * 0.6f);
                text.font = Theme.Bold;
                text.text = label;
                text.enableAutoSizing = true;
                text.fontSizeMin = 0.5f;
                text.fontSizeMax = 2.6f;
                text.alignment = TextAlignmentOptions.Center;
                text.color = new Color(0.22f, 0.24f, 0.28f);
                text.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // dark edges
            var edgeMaterial = Flat(new Color(0.36f, 0.38f, 0.42f));
            for (var axis = 0; axis < 3; axis++)
                for (var a = -1; a <= 1; a += 2)
                    for (var b = -1; b <= 1; b += 2) {
                        var edge = Piece("Edge", box, edgeMaterial, cube);
                        var at = Vector3.zero;
                        at[(axis + 1) % 3] = a * Half;
                        at[(axis + 2) % 3] = b * Half;
                        edge.transform.localPosition = at;
                        var size = Vector3.one * 0.035f;
                        size[axis] = Half * 2f + 0.035f;
                        edge.transform.localScale = size;
                    }
            // what the mouse is over
            var highlight = Piece("Highlight", box, Flat(new Color(0.42f, 0.68f, 1f)), cube);
            lit = highlight.transform;
            litRenderer = highlight.GetComponent<MeshRenderer>();
            litRenderer.enabled = false;
        }

        // Lights the face, edge or corner a view direction stands for (zero: nothing).
        private void Highlight(Vector3 from) {
            if (lit == null || from == litNow) return;
            litNow = from;
            litRenderer.enabled = from != Vector3.zero;
            if (from == Vector3.zero) return;
            var middle = Vector3.zero;
            var size = Vector3.zero;
            for (var i = 0; i < 3; i++) {
                if (from[i] != 0f) {
                    // the band along this face's edge (a face: a thin slab just over it)
                    var faces = Mathf.Abs(from.x) + Mathf.Abs(from.y) + Mathf.Abs(from.z);
                    if (faces == 1f) { middle[i] = from[i] * (Half + 0.002f); size[i] = 0.004f; }
                    else { middle[i] = from[i] * (Half - Band / 2f + 0.004f); size[i] = Band + 0.008f; }
                }
                else size[i] = (Half - Band) * 2f;
            }
            lit.localPosition = middle;
            lit.localScale = size;
        }
    }
}
