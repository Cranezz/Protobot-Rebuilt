using System;
using System.Collections.Generic;
using System.Linq;
using Protobot.Game;
using Protobot.Motion;
using Protobot.Tools;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 219, GitHub #45: "figure out whether designed mechanisms reach the right positions"): View > Practice
    // field: one goal, stake or game piece from the field stands in front of the robot while building, at the distance
    // typed or dragged, and the card says how much higher, lower or farther out a spot on the robot has to go to reach it.
    // The spot is one the player clicks (it goes with its part, so turning a lift by hand moves the numbers) or, until
    // then, whatever part of the robot is nearest. Nothing here is part of the build (Game/PracticePiece); it's gone
    // while Simulate or a game runs, and off when another build is opened.
    public class PracticeField : MonoBehaviour {
        private const string PieceKey = "V2.Practice.Piece";
        private const float Near = 0.25f;        // close enough to count as reaching
        private const float FirstGap = 6f;
        private static readonly Color Reaches = new(0.35f, 0.85f, 0.55f, 1f);   // (in the 3D view; the card uses the theme's)
        private static readonly string[] Sides = { "front", "right side", "back", "left side" };
        private static readonly Vector3[] Ways = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };

        private static bool on;
        private static int fieldBefore;

        /// <summary>Shown while building. The whole field (View > Field) goes off meanwhile: they'd stand in each other.</summary>
        public static bool On {
            get => on;
            set {
                if (on == value) return;
                on = value;
                if (value) {
                    fieldBefore = BuildField.Choice;
                    BuildField.Choice = 0;
                }
                else if (BuildField.Choice == 0) BuildField.Choice = fieldBefore;
            }
        }

        public static void Create(RectTransform root) => Ui.Rect("Practice Field", root).Fill().gameObject.AddComponent<PracticeField>().Build();

        private static RectTransform shownCard;
        /// <summary>How high its card reaches from the bottom (0 when it isn't shown).</summary>
        public static float CardTop => shownCard != null && shownCard.gameObject.activeInHierarchy ? shownCard.anchoredPosition.y + shownCard.rect.height : 0f;

        // the card
        private RectTransform card, body;
        private TextMeshProUGUI verdict;
        private TMP_InputField gapField, sideField;

        // what stands there, and where (the middle of its foot, or of the wall's foot)
        private GameDefinition[] games;
        private int game, kind, stack, side;
        private float turn;
        private PracticePiece piece;
        private Vector3 anchor;
        private bool placed;

        // the robot
        private readonly RobotReach robot = new();
        private long version = long.MinValue;

        // the spot on the robot: on a part, in its own space
        private GameObject spotPart;
        private Vector3 spotLocal;
        private bool picking, blocking;
        private int lastPress;

        // dragging an arrow
        private bool dragging;
        private Vector3 dragFrom, dragLine, dragAnchor;

        private void Build() {
            on = false;
            card = Ui.Panel(transform, "Card", Theme.Panel, 10f).rectTransform;
            card.anchorMin = card.anchorMax = card.pivot = Vector2.zero;
            card.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Column(card, 6f, new RectOffset(14, 14, 10, 12));
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            card.sizeDelta = new Vector2(352f, 0f);
            shownCard = card;

            var head = Ui.Rect("Head", card);
            Ui.Row(head, 6f);
            head.Size(-1, 24f);
            Ui.Text(head, "Title", "Practice field", Theme.FontBody, Theme.Text, Theme.SemiBold).Size(-1, 24f, 1f);
            Ui.IconButton(head, "Close", Theme.Icon("x"), () => On = false, 24f, 14f).Size(24f, 24f);
            body = Ui.Rect("Body", card);
            Ui.Column(body, 6f);
            verdict = Ui.Text(card, "Verdict", "", Theme.FontSmall, Theme.TextDim);
            verdict.textWrappingMode = TextWrappingModes.Normal;
            card.gameObject.SetActive(false);
            Builds.SceneBuild.OnGenerateBuild += BuildOpened;
        }

        private void OnDestroy() {
            Builds.SceneBuild.OnGenerateBuild -= BuildOpened;
            Clear();
            if (blocking) ToolBlock.Pop();
            blocking = false;
        }

        private void OnApplicationQuit() => On = false;   // (View > Field as it was, for the next start)

        private void BuildOpened(Builds.BuildData _) {
            On = false;
            placed = false;
            spotPart = null;
        }

        private static bool Shown => On && BuildField.Forced == null && !Sandbox.Running && !SkillsGame.Active && !ReplayViewer.Active && !PlayPage.IsOpen
            && !NotebookPage.IsOpen && !Polycarb.SheetEditor.IsOpen && !HistoryView.IsOpen;

        // ------------------------------------------------------------------ the card's rows

        private PracticePiece.Kind Kind => PracticePiece.KindsOf(games[game])[kind];

        private void Load() {
            games = GameDefinition.All().Where(g => g.fieldLight != null || g.field != null).ToArray();
            game = kind = 0;
            var saved = PlayerPrefs.GetString(PieceKey, "").Split('|');
            if (saved.Length != 2) return;
            game = Mathf.Max(0, Array.FindIndex(games, g => g.title == saved[0]));
            if (games.Length > 0) kind = Mathf.Max(0, Array.FindIndex(PracticePiece.KindsOf(games[game]), k => k.name == saved[1]));
        }

        private void Fill() {
            foreach (Transform child in body) {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            RectTransform Row(string name) {
                var row = Ui.Rect(name, body);
                Ui.Row(row, 6f);
                row.Size(-1, 32f);
                return row;
            }
            void Label(RectTransform row, string text, float width) => Ui.Text(row, "Label", text, Theme.FontSmall, Theme.TextDim).Size(width, 32f);

            var what = Row("What");
            Popup.Choice(what, games.Select(g => g.title).ToArray(), game, i => {
                game = i;
                kind = stack = 0;
                turn = 0f;
                Change();
            }, 126f);
            var kinds = PracticePiece.KindsOf(games[game]);
            Popup.Choice(what, kinds.Select(k => PracticePiece.NameOf(games[game], k)).ToArray(), kind, i => {
                kind = i;
                stack = 0;
                turn = 0f;
                Change();
            }, 192f);

            var where = Row("Where");
            Label(where, "At the robot's", 92f);
            Popup.Choice(where, Sides, side, i => {
                var (gap, across) = (Gap, Across);
                side = i;
                turn = 0f;
                Place(gap, across);
                Fill();
            }, 116f);
            if (!Kind.wall) {
                var turner = Ui.IconButton(where, "Turn", Theme.Icon("rotate-cw"), () => {
                    turn = (turn + 45f) % 360f;
                    Change();
                }, 32f, 16f, Theme.Field);
                turner.Size(32f, 32f);
                Ui.Tip(turner, "Turn it 45°");
            }

            var far = Row("Distance");
            Label(far, "Gap", 28f);
            gapField = Number(far, "Gap", v => Place(Mathf.Clamp(v, -100f, 200f), Across), "From the front of the robot's base to the nearest side of it (0 = touching)");
            Label(far, "Right", 34f);
            sideField = Number(far, "Right", v => Place(Gap, Mathf.Clamp(v, -200f, 200f)), "From the robot's middle; -3 is 3\" to the left");
            var center = Ui.Button(far, "Center", "Center", () => Place(Gap, 0f), false, 6f, Theme.FontSmall);
            center.Size(64f, 32f);
            Ui.Tip(center, "Line it up with the robot's middle");

            if (Kind.stacks) {
                var on = Row("Stack");
                Label(on, "Pins and cups on it", 146f);
                void Step(int by) {
                    stack = Mathf.Clamp(stack + by, 0, GameField.StackMax);
                    Change();
                }
                Ui.IconButton(on, "Fewer", Theme.Icon("minus"), () => Step(-1), 32f, 14f, Theme.Field).Size(32f, 32f);
                Ui.Text(on, "Count", stack.ToString(), Theme.FontBody, Theme.Text, null, TextAlignmentOptions.Center).Size(28f, 32f);
                Ui.IconButton(on, "More", Theme.Icon("plus"), () => Step(1), 32f, 14f, Theme.Field).Size(32f, 32f);
            }

            var spot = Row("Spot");
            var pick = Ui.Button(spot, "Pick", picking ? "Click a spot…" : spotPart != null ? "Pick another spot" : "Pick the spot that reaches", () => {
                SetPicking(!picking);
                Fill();
            }, spotPart == null && !picking, 6f, Theme.FontSmall);
            pick.Size(spotPart != null ? 150f : 210f, 32f);
            Ui.Tip(pick, "The spot that has to get there", null, "Click a hole, corner, edge or face, like the end of a claw. It moves with its part.");
            if (spotPart != null) {
                var nearest = Ui.Button(spot, "Nearest", "Nearest part", () => {
                    spotPart = null;
                    Fill();
                }, false, 6f, Theme.FontSmall);
                nearest.Size(120f, 32f);
                Ui.Tip(nearest, "Measure from whatever is nearest");
            }
        }

        private TMP_InputField Number(RectTransform row, string name, Action<float> set, string tip) {
            var field = Ui.Field(row, name, "", text => {
                if (piece == null) return;   // (closed while it was being typed in)
                if (Inch.TryParse(text, out var v)) set(v);
                else if (!string.IsNullOrWhiteSpace(text)) Interface.Say("Type a length like 3 1/2 or 3.5", false);
            }, Theme.FontSmall);
            field.Size(70f, 32f);
            Ui.Tip(field, name, null, tip);
            return field;
        }

        // Another piece, or the same one turned or stacked: it stands the same distance away.
        private void Change() {
            var (gap, across) = placed && piece != null ? (Gap, Across) : (FirstGap, 0f);
            PlayerPrefs.SetString(PieceKey, games[game].title + "|" + Kind.name);
            piece?.Remove();
            dragging = false;
            piece = PracticePiece.Make(games[game], Kind, stack, turn);
            if (piece == null) {
                Interface.Say("That piece couldn't be loaded", false);
                On = false;
                return;
            }
            Place(gap, across);
            Fill();
        }

        private void Clear() {
            piece?.Remove();
            piece = null;
            robot.Clear();
            version = long.MinValue;
            dragging = false;
        }

        // ------------------------------------------------------------------ where it stands

        private Vector3 Ahead => Ways[side];
        private Vector3 Right => Vector3.Cross(Vector3.up, Ahead);
        private float Front => Vector3.Dot(robot.Base.center, Ahead) + Mathf.Abs(Vector3.Dot(robot.Base.extents, Ahead));

        private float Gap => Vector3.Dot(anchor, Ahead) + piece.Box.min.z - Front;
        private float Across => Vector3.Dot(anchor - robot.Base.center, Right);

        private void Place(float gap, float across) {
            anchor = Right * (Vector3.Dot(robot.Base.center, Right) + across) + Ahead * (Front + gap - piece.Box.min.z);
            placed = true;
        }

        // ------------------------------------------------------------------ each frame

        private void Update() {
            // Selecting comes back once the click that picked the spot is over.
            if (MouseInput.LeftButton.isPressed || MouseInput.LeftButton.wasReleasedThisFrame) lastPress = Time.frameCount;
            if (blocking && !picking && Time.frameCount > lastPress + 1) {
                ToolBlock.Pop();
                blocking = false;
            }
            if (on && BuildField.Forced == null && BuildField.Choice > 0) On = false;   // (a whole field was chosen instead)
            if (!Shown) {
                if (!card.gameObject.activeSelf && piece == null) return;
                SetPicking(false);
                card.gameObject.SetActive(false);
                Clear();
                return;
            }
            var changed = Dynamics.Version != version;
            if (changed) {
                version = Dynamics.Version;
                robot.Read();
            }
            if (piece == null) {
                if (games == null || games.Length == 0) Load();
                if (games.Length == 0) {
                    On = false;
                    return;
                }
                card.gameObject.SetActive(true);
                if (!placed) side = FrontSide();
                var (keep, was) = (placed, anchor);
                Change();
                if (piece == null) return;
                if (keep) anchor = was;   // back from Simulate: where it was
            }
            if (spotPart != null && (spotPart.IsDeleted() || !spotPart.activeInHierarchy) || spotPart is not null && spotPart == null) {
                spotPart = null;
                Fill();
            }
            // Beside the code window, above the other cards in this corner.
            card.anchoredPosition = new Vector2(RobotCode.CodePanel.DockedWidth + 14f, Mathf.Max(14f, Mathf.Max(AdvancedView.CardTop, SizeBox.CardTop) + 10f));

            Overlay.Begin();
            if (picking) Pick();
            Arrows();
            piece.root.SetPositionAndRotation(new Vector3(anchor.x, robot.Floor, anchor.z), Quaternion.LookRotation(Ahead));
            if (!gapField.isFocused) gapField.SetTextWithoutNotify(Length(Gap));
            if (!sideField.isFocused) sideField.SetTextWithoutNotify(Length(Across));
            Measure();
        }

        // The drive's front when its motors have sides, else the build's (+Z), as a game starts it.
        private static int FrontSide() {
            Vector3? Middle(string of) {
                var at = MotorDrive.Live().Where(m => Controls.Side(m.gameObject) == of).Select(m => m.transform.position).ToList();
                return at.Count > 0 ? at.Aggregate(Vector3.zero, (s, p) => s + p) / at.Count : null;
            }
            if (Middle("L") is not { } left || Middle("R") is not { } right) return 0;
            var front = Vector3.Cross(right - left, Vector3.up);
            return Enumerable.Range(0, 4).OrderByDescending(i => Vector3.Dot(Ways[i], front)).First();
        }

        // ------------------------------------------------------------------ the spot

        private void SetPicking(bool value) {
            if (picking == value) return;
            picking = value;
            if (!value || blocking) return;
            ToolBlock.Push();   // (clicks don't select parts meanwhile)
            blocking = true;
        }

        private void Pick() {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame || Placement.IsPlacing) {
                SetPicking(false);
                Fill();
                return;
            }
            if (MouseInput.overUI || !MouseInput.withinScreen) return;
            var hover = FeaturePicker.Pick();
            FeaturePicker.DrawHover(hover, Theme.Accent);
            if (!hover.Valid) {
                Overlay.MouseText("Click the spot that has to reach", Theme.Text);
                return;
            }
            if (!MouseInput.LeftButton.wasPressedThisFrame) return;
            spotPart = hover.part;
            spotLocal = hover.part.transform.InverseTransformPoint(hover.point);
            SetPicking(false);
            Fill();
        }

        // ------------------------------------------------------------------ does it reach?

        private static float Round(float inches) => Mathf.Round(inches * 16f) / 16f;
        private static string Length(float inches) => Inch.Format(Round(inches));

        private void Measure() {
            var target = piece.root.TransformPoint(piece.Target);
            var spot = spotPart != null ? spotPart.transform.TransformPoint(spotLocal) : robot.Nearest(target);
            var targetName = Kind.aim + " " + Length(piece.Target.y) + " up";
            if (Overlay.ToScreen(target, out var at)) {
                Overlay.Ring(at, 8f, Theme.Dimension, 2f);
                Overlay.Disc(at, 2.5f, Theme.Dimension);
                Overlay.Text(at + new Vector2(0f, 24f), targetName, Theme.Text);
            }
            if (spot == null) {
                verdict.text = "Nothing built yet";
                verdict.color = Theme.TextDim;
                return;
            }
            var from = spot.Value;
            var apart = target - from;
            float ahead = Vector3.Dot(apart, Ahead), right = Vector3.Dot(apart, Right), up = apart.y;
            var above = Kind.fromAbove && up < 0f;
            var needs = new List<string>();
            if (Mathf.Abs(up) > Near && !above) needs.Add(Length(Mathf.Abs(up)) + (up > 0f ? " higher" : " lower"));
            if (Mathf.Abs(ahead) > Near) needs.Add(Length(Mathf.Abs(ahead)) + (ahead > 0f ? " farther out" : " back"));
            if (Mathf.Abs(right) > Near) needs.Add(Length(Mathf.Abs(right)) + (right > 0f ? " to the right" : " to the left"));
            var reaches = needs.Count == 0;

            var text = (spotPart != null ? "Your spot" : "The nearest part") + " is " + Length(from.y - robot.Floor) + " up and " + Length(apart.magnitude) + " away.\n";
            text += reaches ? "It reaches" + (above && -up > Near ? ", " + Length(-up) + " above the top." : ".") : "It has to go " + string.Join(", ", needs) + ".";
            // Driving closer only helps until the robot's base is against it.
            if (spotPart != null && ahead > Near) {
                var missing = ahead - Mathf.Max(0f, Gap);
                text += missing > Near ? "\nDriven up against it, it's still " + Length(missing) + " short." : "\nDriving closer gets it out far enough.";
            }
            verdict.text = text;
            verdict.color = reaches ? Theme.Success : spotPart != null ? Theme.Warning : Theme.TextDim;
            Draw(from, target, ahead, right, up, reaches ? Reaches : Theme.Dimension);
        }

        // Out, across, then up, in the axes' colors as the Measure tool draws them, and the straight way.
        private void Draw(Vector3 from, Vector3 target, float ahead, float right, float up, Color color) {
            var alongX = Mathf.Abs(Ahead.x) > 0.5f;
            var legs = new[] {
                (way: Ahead * ahead, length: ahead, name: ahead > 0f ? "Out " : "Back ", axis: alongX ? 0 : 2),
                (way: Right * right, length: right, name: right > 0f ? "Right " : "Left ", axis: alongX ? 2 : 0),
                (way: Vector3.up * up, length: up, name: up > 0f ? "Up " : "Down ", axis: 1),
            };
            Overlay.Line(from, target, color, 2f);
            var at = from;
            foreach (var (way, length, name, axis) in legs) {
                if (Mathf.Abs(length) < 1f / 32f) continue;
                var next = at + way;
                Overlay.Line(at, next, Theme.Axis(axis), 1.4f);
                if (Overlay.ToScreen(at, out var a) && Overlay.ToScreen(next, out var b) && Vector2.Distance(a, b) > 24f)
                    Overlay.Text((a + b) / 2f, name + Length(Mathf.Abs(length)), Theme.Axis(axis));
                at = next;
            }
            if (!Overlay.ToScreen(from, out var dot)) return;
            Overlay.Disc(dot, 5.5f, Color.black);
            Overlay.Disc(dot, 4.5f, color);
        }

        // An arrow toward the robot and one to the side: dragging one moves the piece along it.
        private void Arrows() {
            var camera = Overlay.ViewCamera;
            if (camera == null) return;
            if (dragging) {
                var keyboard = Keyboard.current;
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame || MouseInput.RightButton.wasPressedThisFrame) {
                    anchor = dragAnchor;
                    dragging = false;
                }
                else {
                    anchor = dragAnchor + dragLine * (Mathf.Round(MirrorTool.AlongLine(camera, dragFrom, dragLine) * 8f) / 8f);
                    if (!MouseInput.LeftButton.isPressed) dragging = false;
                }
            }
            var idle = !picking && !Placement.IsPlacing && ToolRail.Current == "Transform" && !MouseInput.RightButton.isPressed && !MouseInput.MiddleButton.isPressed;
            var foot = new Vector3(anchor.x, robot.Floor + 0.1f, anchor.z);
            foreach (var (from, way) in new[] { (foot + Ahead * piece.Box.min.z, -Ahead), (foot + Right * piece.Box.max.x, Right) }) {
                if (Mathf.Abs(Vector3.Dot(way, camera.transform.forward)) > 0.97f || !Overlay.ToScreen(from, out var at)) continue;
                var tip = from + way * (34f * MirrorTool.PerPixel(camera, from));
                if (!Overlay.ToScreen(tip, out var tipAt) || (tipAt - at).sqrMagnitude < 1f) continue;
                var over = idle && !dragging && Overlay.DistanceToSegment(Overlay.Mouse, at, tipAt) < 9f;
                var lit = over || dragging && Mathf.Abs(Vector3.Dot(way, dragLine)) > 0.5f;
                var shade = lit ? Theme.AccentHover : Theme.Accent;
                Overlay.Line(at, tipAt, shade, lit ? 3.5f : 2.5f, idle, 9f);
                Overlay.Arrowhead(tipAt + (tipAt - at).normalized * 10f, tipAt, shade, 12f, 11f);
                if (!over || !MouseInput.LeftButton.wasPressedThisFrame) continue;
                dragging = true;
                dragFrom = from;
                dragLine = way;
                dragAnchor = anchor;
            }
        }
    }

    // V2 (build 219, #45): the robot's drawn meshes for the practice field: its floor, its base, and the point of it
    // nearest a target (on its triangles; looked for ten times a second at most, and only when something moved). All by the
    // meshes' vertices: a turned wheel's renderer box reaches most of an inch past the wheel.
    public class RobotReach {
        private const float BaseHeight = 3f;   // parts that start this near the floor are the robot's base

        private class Shape {
            public Vector3[] vertices;
            public int[] triangles;
        }

        private readonly List<MeshRenderer> drawn = new();
        private readonly Dictionary<Mesh, Shape> read = new();
        private readonly List<(float distance, MeshRenderer renderer)> order = new();
        private Vector3? nearest;
        private Vector3 nearestLocal;
        private Transform nearestOn;
        private int looked;
        private float nextLook;

        /// <summary>The height of its lowest point.</summary>
        public float Floor { get; private set; }
        /// <summary>The box round the parts at the floor (wheels, chassis, an intake that's down): what bumps into things.</summary>
        public Bounds Base { get; private set; }

        /// <summary>Looks at the build again (it changed).</summary>
        public void Read() {
            drawn.Clear();
            read.Clear();
            nextLook = 0f;
            looked = 0;
            foreach (var saved in UnityEngine.Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)) {
                if (saved.gameObject.IsDeleted() || !saved.gameObject.activeInHierarchy || IsField(saved.id ?? "")) continue;
                foreach (var r in saved.GetComponentsInChildren<MeshRenderer>())
                    if (r.enabled && r.gameObject.layer != HoleCollider.HOLE_COLLISIONS_LAYER && r.GetComponent<HoleFace>() == null
                        && r.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null) drawn.Add(r);
            }
            Floor = 0f;
            Base = new Bounds();
            if (drawn.Count == 0) return;
            Floor = -Farthest(drawn, Vector3.down);
            var low = drawn.Where(r => r.bounds.min.y < Floor + BaseHeight).ToList();
            var box = new Bounds();
            box.SetMinMax(new Vector3(-Farthest(low, Vector3.left), Floor, -Farthest(low, Vector3.back)),
                          new Vector3(Farthest(low, Vector3.right), Floor + BaseHeight, Farthest(low, Vector3.forward)));
            Base = box;
        }

        // How far these reach this way: the farthest boxes first, until the next box can't reach past what's found.
        private float Farthest(List<MeshRenderer> from, Vector3 way) {
            var best = float.MinValue;
            var size = new Vector3(Mathf.Abs(way.x), Mathf.Abs(way.y), Mathf.Abs(way.z));
            foreach (var (renderer, reach) in from.Select(r => (r, Vector3.Dot(r.bounds.center, way) + Vector3.Dot(r.bounds.extents, size))).OrderByDescending(r => r.Item2)) {
                if (reach <= best) break;
                var shape = ShapeOf(renderer.GetComponent<MeshFilter>().sharedMesh);
                if (shape == null) {
                    best = reach;
                    break;
                }
                var m = renderer.transform.localToWorldMatrix;
                var local = m.transpose.MultiplyVector(way);
                var offset = Vector3.Dot((Vector3)m.GetColumn(3), way);
                foreach (var v in shape.vertices) best = Mathf.Max(best, Vector3.Dot(v, local) + offset);
            }
            return best;
        }

        private Shape ShapeOf(Mesh mesh) {
            if (mesh == null || !mesh.isReadable) return null;
            if (!read.TryGetValue(mesh, out var shape)) read[mesh] = shape = new Shape { vertices = mesh.vertices };
            return shape;
        }

        // Goals and other field parts placed in the build aren't the robot (a Pin or Cup it holds is).
        private static bool IsField(string id) => SkillsGame.IsFieldPart(id) || id.StartsWith("OVGL") || id.StartsWith("OVSG") || id.StartsWith("OVTG") || id.StartsWith("OVAG");

        public void Clear() {
            drawn.Clear();
            read.Clear();
            order.Clear();
            nearest = null;
            nearestOn = null;
            looked = 0;
        }

        public Vector3? Nearest(Vector3 target) {
            if (Time.unscaledTime >= nextLook) {
                nextLook = Time.unscaledTime + 0.1f;
                var now = target.GetHashCode();
                order.Clear();
                foreach (var r in drawn) {
                    if (r == null) continue;
                    var b = r.bounds;
                    now = unchecked(now * 31 + b.center.GetHashCode() * 7 + b.extents.GetHashCode());
                    order.Add((b.SqrDistance(target), r));
                }
                if (now != looked) {
                    looked = now;
                    Look(target);
                }
            }
            return nearestOn != null ? nearestOn.TransformPoint(nearestLocal) : nearest;
        }

        // The nearest boxes first, until the next box is farther than what's found.
        private void Look(Vector3 target) {
            order.Sort((a, b) => a.distance.CompareTo(b.distance));
            nearest = null;
            nearestOn = null;
            var best = float.MaxValue;
            foreach (var (distance, renderer) in order) {
                if (distance >= best) break;
                var mesh = renderer.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                if (mesh == null) continue;
                var at = renderer.transform;
                var local = at.InverseTransformPoint(target);
                var shape = ShapeOf(mesh);
                var found = shape == null ? mesh.bounds.ClosestPoint(local) : ClosestOn(shape.vertices, shape.triangles ??= mesh.triangles, local);
                var world = at.TransformPoint(found);
                var apart = (world - target).sqrMagnitude;
                if (apart >= best) continue;
                best = apart;
                nearest = world;
                nearestOn = at;
                nearestLocal = found;
            }
        }

        private static Vector3 ClosestOn(Vector3[] vertices, int[] triangles, Vector3 point) {
            var best = float.MaxValue;
            var found = point;
            for (var i = 0; i + 2 < triangles.Length; i += 3) {
                var p = MotorDrive.ClosestOnTriangle(point, vertices[triangles[i]], vertices[triangles[i + 1]], vertices[triangles[i + 2]]);
                var apart = (p - point).sqrMagnitude;
                if (apart >= best) continue;
                best = apart;
                found = p;
            }
            return found;
        }
    }
}
