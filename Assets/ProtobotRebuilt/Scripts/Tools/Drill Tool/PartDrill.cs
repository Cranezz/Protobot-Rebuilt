using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using Protobot.StateSystems;
using Protobot.UI;
using UnityEngine;

namespace Protobot.Tools {
    // V2: the drill. Hover a hole in a part: a red disc shows the round hole it will cut. Click drills it
    // (PartDrilling). The bit is chosen in the tool options bar: a jobber set from 1/16" to 1/2" in 64ths, then
    // 1/16" steps to 1". A round hole can be drilled again with a bigger bit. Undo brings the old hole back.
    public class PartDrill : MonoBehaviour {
        [SerializeField] private MouseCast mouseCast;
        [SerializeField] private FeedbackDisplay feedback;
        [SerializeField] private Material previewMaterial;

        private GameObject preview;

        /// <summary>The bits on offer, in inches.</summary>
        public static readonly float[] Bits = MakeBits();

        private const string BitKey = "V2.DrillBit";
        public static float Diameter {
            get => PlayerPrefs.GetFloat(BitKey, PartDrilling.BitDiameter);
            set => PlayerPrefs.SetFloat(BitKey, value);
        }

        private static float[] MakeBits() {
            var bits = new List<float>();
            for (var n = 4; n <= 32; n++)
                bits.Add(n / 64f);           // 1/16" .. 1/2" by 64ths
            for (var n = 9; n <= 16; n++)
                bits.Add(n / 16f);           // 9/16" .. 1" by 16ths
            return bits.ToArray();
        }

        [RuntimeInitializeOnLoadMethod]
        private static void RegisterOptions() => ToolRail.RegisterOptions("Drill", BuildOptions);

        // V2: one dropdown with every bit (the quick sizes beside it doubled it); the mouse wheel over it steps
        // through the sizes.
        private static void BuildOptions(RectTransform bar) {
            // V2 (build 219, #56): the nibbler shares the drill's place in the tool rail
            ToolOptions.Segmented(bar, new[] { "Drill", "Nibble" }, PartNibble.On ? 1 : 0, i => {
                PartNibble.On = i == 1;
                ToolOptions.Rebuild();
            });
            if (PartNibble.On) {
                ToolOptions.Note(bar, "Bite");
                var sizes = PartNibble.Bites.Select(b => Inch.Format(b / 16f)).ToArray();
                var bite = Popup.Choice(bar, sizes, System.Array.IndexOf(PartNibble.Bites, PartNibble.Bite), i => {
                    PartNibble.Bite = PartNibble.Bites[i];
                    ToolOptions.Rebuild();
                }, 90f);
                bite.gameObject.AddComponent<WheelStep>().step = direction => {
                    PartNibble.Bite = PartNibble.Bites[Mathf.Clamp(System.Array.IndexOf(PartNibble.Bites, PartNibble.Bite) + direction, 0, PartNibble.Bites.Length - 1)];
                    ToolOptions.Rebuild();
                };
                Ui.Tip(bite, "Bite", "Wheel", "How wide a square the nibbler takes.");
                Ui.Hint(bar, "Hold and drag", "over a wall: it's cut when you let go", "Shift", "off the grid");
                return;
            }
            ToolOptions.Note(bar, "Bit");
            var all = Bits.Select(b => Inch.Format(b) + "  (" + b.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "\")").ToArray();
            var index = System.Array.FindIndex(Bits, b => Mathf.Abs(b - Diameter) < 0.0001f);
            var choice = Popup.Choice(bar, all, index, i => {
                Diameter = Bits[i];
                Interface.Interface.Say("Bit: " + Inch.Format(Diameter));
                ToolOptions.Rebuild();
            }, 150f);
            choice.gameObject.AddComponent<WheelStep>().step = direction => {
                var current = System.Array.FindIndex(Bits, b => Mathf.Abs(b - Diameter) < 0.0001f);
                var next = Mathf.Clamp((current < 0 ? 0 : current) + direction, 0, Bits.Length - 1);
                if (next == current) return;
                Diameter = Bits[next];
                Interface.Interface.Say("Bit: " + Inch.Format(Diameter));
                ToolOptions.Rebuild();
            };
            Ui.Tip(choice, "Drill bit", "Wheel", "1/16\" to 1/2\" by 64ths, then to 1\" by 16ths. Scroll over it to step through the sizes.");
            Ui.Hint(bar, "Click", "a hole to drill it");
            Ui.Hint(bar, "Click", "a face: a new hole there", "Shift", "free");   // V2 (build 173)
            Ui.Hint(bar, "Click", "a shaft's side: a hole across", "its end", "a hole into it");   // V2
        }

        private void OnDisable() {
            if (preview != null)
                preview.SetActive(false);
            PartNibble.Stop();   // V2 (build 219)
        }

        private static bool CanDrill(HoleCollider hole) =>
            !PartDrilling.IsRound(hole) || Diameter > hole.transform.localScale.x + 0.001f;

        private void Update() {
            if (PartNibble.On) {   // V2 (build 219)
                if (preview != null) preview.SetActive(false);
                PartNibble.Tick(mouseCast, feedback, previewMaterial);
                return;
            }
            PartNibble.Stop();
            HoleCollider hole = null;
            if (MouseInput.withinScreen && !MouseInput.overUI && mouseCast.overObj)
                hole = mouseCast.gameObject.GetComponent<HoleCollider>();
            // V2: the side of a standoff or HS shaft: a hole straight across it, for a screw.
            if (hole == null && Across()) return;
            if (hole == null && OnFace()) return;   // V2 (build 173): a new hole anywhere on a face

            var part = hole != null && hole.transform.parent != null ? hole.transform.parent.gameObject : null;
            var drillable = part != null && PartDrilling.IsDrillable(part) && CanDrill(hole);

            if (drillable)
                ShowPreview(hole);
            else if (preview != null)
                preview.SetActive(false);

            if (!MouseInput.LeftButton.wasPressedThisFrame || MouseInput.overUI || !mouseCast.overObj)
                return;

            if (hole == null) {
                feedback.Show("Click a hole to drill it", FeedbackDisplay.DisplayType.alert);
                return;
            }
            if (part == null || !PartDrilling.IsDrillable(part)) {
                feedback.Show("This part can't be drilled", FeedbackDisplay.DisplayType.alert);
                return;
            }
            if (!CanDrill(hole)) {
                feedback.Show("This hole is already " + Inch.Format(hole.transform.localScale.x) + " round: pick a bigger bit", FeedbackDisplay.DisplayType.alert);
                return;
            }
            Drill(part, hole);
        }

        private void Drill(GameObject part, HoleCollider hole) {
            var index = PartDrilling.Holes(part).IndexOf(hole);
            var before = new DrillElement(part);
            var diameter = Diameter;
            if (!PartDrilling.Drill(part, index, diameter)) {
                feedback.Show("The " + Inch.Format(diameter) + " bit is smaller than this hole: nothing to drill", FeedbackDisplay.DisplayType.alert);
                return;
            }
            PartDrilling.Record(part.GetComponent<SavedObject>(), index, diameter);

            StateSystem.AddElement(before);
            StateSystem.AddState(new State(new List<IElement> { new DrillElement(part) }));
            feedback.Show("Drilled a " + Inch.Format(diameter) + " round hole", FeedbackDisplay.DisplayType.success);
            SelectionSystem.HoverSelector.Changes++;   // the hole's outline shows its new shape at once
        }

        // A hole across a standoff or HS shaft: shown where it goes, drilled on a click. True when the mouse is on one.
        private bool Across() {
            var camera = Camera.main;
            if (camera == null || !MouseInput.withinScreen || MouseInput.overUI) return false;
            if (!Physics.Raycast(camera.ScreenPointToRay(MouseInput.Position), out var hit, Mathf.Infinity, LayerMask.GetMask("Default"))) return false;
            var part = Interface.FeaturePicker.PartOf(hit.collider.gameObject);
            if (!PartDrilling.CanCrossDrill(part)) return false;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var free = keyboard != null && keyboard.shiftKey.isPressed;
            var diameter = Diameter;
            if (IntoEnd(part, hit.point, hit.normal, diameter)) return true;   // V2: the end: a hole into its middle
            if (!PartDrilling.CrossSpot(part, hit.point, hit.normal, diameter, free, out var center, out var axis, out var width, out var along)) {
                if (preview != null) preview.SetActive(false);
                return false;
            }
            // Where it is now (the straight spot carried by the part's bends).
            var bends = PartBend.SavedBends(part);
            var (point, turn) = PartBend.CenterAt(part, along, bends);
            var world = PartBend.ToWorld(part, point);
            var worldAxis = part.transform.rotation * (turn * axis);
            if (preview == null) ShowPreview(null);
            preview.SetActive(true);
            preview.transform.SetPositionAndRotation(world, Quaternion.LookRotation(worldAxis) * Quaternion.Euler(90f, 0f, 0f));
            preview.transform.localScale = new Vector3(diameter, width / 2f + 0.02f, diameter);
            Interface.Overlay.Begin();
            var (_, _, partLength, _) = PartBend.Frame(part, PartBend.Straight(part));
            var atMiddle = Mathf.Abs(along - partLength / 2f) < 0.001f;
            Interface.Overlay.MouseText(Inch.Format(diameter) + " hole across, " + (atMiddle ? "in the middle" : Inch.Format(along) + " from the end") + " (Shift: free)", Color.white);
            if (MouseInput.LeftButton.wasPressedThisFrame) {
                if (diameter > width - 0.04f) {
                    feedback.Show("A " + Inch.Format(diameter) + " hole is too big for this part: pick a smaller bit (11/64\" fits a screw)", FeedbackDisplay.DisplayType.alert);
                    return true;
                }
                var before = new DrillElement(part);
                if (!PartDrilling.CrossDrill(part, center, axis, diameter)) {
                    feedback.Show("Couldn't drill there", FeedbackDisplay.DisplayType.alert);
                    return true;
                }
                PartDrilling.RecordCross(part.GetComponent<SavedObject>(), center, axis, diameter);
                StateSystem.AddElement(before);
                StateSystem.AddState(new State(new List<IElement> { new DrillElement(part) }));
                feedback.Show("Drilled a " + Inch.Format(diameter) + " hole across the " + PartLabels.Short(part) + ": a screw goes through it", FeedbackDisplay.DisplayType.success);
                SelectionSystem.HoverSelector.Changes++;
            }
            return true;
        }

        /// <summary>The grid a new hole snaps to on a face, from the nearest hole in that wall (so offset holes line up
        /// with the part's own: VEX's 1/2" pitch, half of it is 1/4").</summary>
        public const float FaceStep = 0.0625f;

        // V2 (build 173, a player's ask: offset holes in C-channels): a new hole anywhere on a part's face, snapped to
        // 1/16" steps from the nearest hole in that wall (Shift: free). True when the mouse is on such a face.
        private bool OnFace() {
            var camera = Camera.main;
            if (camera == null || !MouseInput.withinScreen || MouseInput.overUI) return false;
            if (!Physics.Raycast(camera.ScreenPointToRay(MouseInput.Position), out var hit, Mathf.Infinity, LayerMask.GetMask("Default"))) return false;
            var part = Interface.FeaturePicker.PartOf(hit.collider.gameObject);
            if (!PartDrilling.CanFaceDrill(part)) return false;
            var t = part.transform;
            var normal = t.InverseTransformDirection(hit.normal).normalized;
            if (!PartDrilling.FaceWall(part, t.InverseTransformPoint(hit.point), normal, out var middle, out var thickness)) return false;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var free = keyboard != null && keyboard.shiftKey.isPressed;
            var diameter = Diameter;

            // The holes in this wall (axis along the normal, in the wall).
            var wallHoles = PartDrilling.Holes(part).Where(h => Mathf.Abs(Vector3.Dot(h.transform.localRotation * Vector3.forward, normal)) > 0.98f
                                                              && Mathf.Abs(Vector3.Dot(h.transform.localPosition - middle, normal)) < thickness).ToList();
            Vector3 InPlane(Vector3 v) => v - normal * Vector3.Dot(v, normal);
            HoleCollider nearest = null;
            foreach (var h in wallHoles)
                if (nearest == null || InPlane(h.transform.localPosition - middle).sqrMagnitude < InPlane(nearest.transform.localPosition - middle).sqrMagnitude)
                    nearest = h;
            if (!free) {
                Vector3 origin, right, up;
                if (nearest != null) {
                    origin = nearest.transform.localPosition;
                    right = InPlane(nearest.transform.localRotation * Vector3.right).normalized;
                    up = Vector3.Cross(normal, right);
                } else {
                    origin = Vector3.zero;
                    right = InPlane(Mathf.Abs(normal.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
                    up = Vector3.Cross(normal, right);
                }
                var offset = InPlane(middle - origin);
                var a = Mathf.Round(Vector3.Dot(offset, right) / FaceStep) * FaceStep;
                var b = Mathf.Round(Vector3.Dot(offset, up) / FaceStep) * FaceStep;
                var snapped = middle + InPlane(origin + right * a + up * b - middle);
                if (PartDrilling.FaceWall(part, snapped + normal * (thickness / 2f), normal, out var onWall, out var snappedThickness)) {
                    middle = onWall;
                    thickness = snappedThickness;
                }
            }

            // Too close to a hole there: it would cut into it.
            HoleCollider blocking = null;
            foreach (var h in wallHoles) {
                var holeRadius = Mathf.Max(Mathf.Abs(h.transform.localScale.x), Mathf.Abs(h.transform.localScale.y)) / 2f;
                if (InPlane(h.transform.localPosition - middle).magnitude < diameter / 2f + holeRadius + 0.01f) { blocking = h; break; }
            }

            if (preview == null) ShowPreview(null);
            preview.SetActive(true);
            var worldNormal = t.TransformDirection(normal);
            preview.transform.SetPositionAndRotation(t.TransformPoint(middle), Quaternion.LookRotation(worldNormal) * Quaternion.Euler(90f, 0f, 0f));
            preview.transform.localScale = new Vector3(diameter, thickness / 2f + 0.01f, diameter);
            Interface.Overlay.Begin();
            if (blocking != null) {
                Interface.Overlay.MouseText("Too close to a hole: click the hole to drill it bigger", Theme.Warning);
                if (MouseInput.LeftButton.wasPressedThisFrame)
                    feedback.Show("Too close to a hole: click the hole itself to drill it bigger", FeedbackDisplay.DisplayType.alert);
                return true;
            }
            var where = nearest != null ? ", " + Inch.Format(InPlane(nearest.transform.localPosition - middle).magnitude) + " from the nearest hole" : "";
            Interface.Overlay.MouseText(Inch.Format(diameter) + " hole" + where + (free ? "" : " (Shift: free)"), Color.white);
            if (nearest != null)
                Interface.Overlay.Line(t.TransformPoint(middle), nearest.transform.position, new Color(1f, 1f, 1f, 0.6f));
            if (MouseInput.LeftButton.wasPressedThisFrame) {
                var before = new DrillElement(part);
                if (!PartDrilling.FaceDrill(part, middle, normal, diameter)) {
                    feedback.Show("Couldn't drill there", FeedbackDisplay.DisplayType.alert);
                    return true;
                }
                PartDrilling.RecordFace(part.GetComponent<SavedObject>(), middle, normal, diameter);
                StateSystem.AddElement(before);
                StateSystem.AddState(new State(new List<IElement> { new DrillElement(part) }));
                SelectionSystem.HoverSelector.Changes++;
            }
            return true;
        }

        // V2: the end of a standoff or HS shaft: a hole straight into its middle (teams drill and tap a shaft's end for a
        // screw). True when the mouse is on an end.
        private bool IntoEnd(GameObject part, Vector3 hitPoint, Vector3 normal, float diameter) {
            if (!PartDrilling.EndSpot(part, hitPoint, normal, diameter, out var center, out var outward, out var depth)) {
                if (PartDrilling.EndSpot(part, hitPoint, normal, 0.0625f, out _, out _, out _)) {   // an end, but the bit's too big
                    if (preview != null) preview.SetActive(false);
                    Interface.Overlay.Begin();
                    Interface.Overlay.MouseText("A " + Inch.Format(diameter) + " hole is too big for this end: pick a smaller bit (9/64\" taps it for a screw)", Theme.Warning);
                    if (MouseInput.LeftButton.wasPressedThisFrame)
                        feedback.Show("A " + Inch.Format(diameter) + " hole is too big for this end: pick a smaller bit (9/64\" taps it for a screw)", FeedbackDisplay.DisplayType.alert);
                    return true;
                }
                return false;
            }
            var (axisIndex, low, _, _) = PartBend.Frame(part, PartBend.Straight(part));
            var along = center[axisIndex] - low;
            var bends = PartBend.SavedBends(part);
            var (point, turn) = PartBend.CenterAt(part, along, bends);
            var world = PartBend.ToWorld(part, point);
            var worldOut = part.transform.rotation * (turn * outward);
            if (preview == null) ShowPreview(null);
            preview.SetActive(true);
            preview.transform.SetPositionAndRotation(world - worldOut * (depth / 2f - 0.01f), Quaternion.LookRotation(worldOut) * Quaternion.Euler(90f, 0f, 0f));
            preview.transform.localScale = new Vector3(diameter, depth / 2f + 0.01f, diameter);
            var tapped = PartDrilling.Tapped(diameter);
            Interface.Overlay.Begin();
            Interface.Overlay.MouseText(Inch.Format(diameter) + " hole into the end, " + Inch.Format(depth) + " deep" + (tapped ? " (tapped 8-32: a screw goes in)" : ""), Color.white);
            if (MouseInput.LeftButton.wasPressedThisFrame) {
                var before = new DrillElement(part);
                if (!PartDrilling.EndDrill(part, center, outward, diameter, depth)) {
                    feedback.Show("Couldn't drill there", FeedbackDisplay.DisplayType.alert);
                    return true;
                }
                PartDrilling.RecordEnd(part.GetComponent<SavedObject>(), center, outward, diameter, depth);
                StateSystem.AddElement(before);
                StateSystem.AddState(new State(new List<IElement> { new DrillElement(part) }));
                feedback.Show("Drilled into the end of the " + PartLabels.Short(part), FeedbackDisplay.DisplayType.success);
                SelectionSystem.HoverSelector.Changes++;
            }
            return true;
        }

        private void ShowPreview(HoleCollider hole) {
            if (preview == null) {
                preview = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                preview.name = "Drill Preview";
                Destroy(preview.GetComponent<Collider>());
                preview.GetComponent<Renderer>().sharedMaterial = previewMaterial;
                preview.layer = LayerMask.NameToLayer("Ignore Raycast");
            }
            preview.SetActive(true);
            if (hole == null) return;   // V2: made for a hole across a part (placed by the caller)

            var t = hole.transform;
            var depth = Mathf.Abs(t.lossyScale.z) + 0.02f;
            // A Unity cylinder is 2 units tall along its y axis and 1 unit across.
            preview.transform.SetPositionAndRotation(t.position, t.rotation * Quaternion.Euler(90f, 0f, 0f));
            preview.transform.localScale = new Vector3(Diameter, depth / 2f, Diameter);
        }
    }
}
