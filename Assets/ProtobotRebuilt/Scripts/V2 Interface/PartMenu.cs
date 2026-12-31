using Protobot.Custom;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Protobot.Interface {
    // V2: right-click (without dragging: a right drag still turns the camera) on a part, in any tool, opens a
    // small menu for it: a polycarbonate piece's sketch or an imported part's holes to edit, a cylinder to extend
    // or retract, a motor to run (and its cartridge), a screw to make a joint, any part to ground.
    public class PartMenu : MonoBehaviour {
        private Vector2 pressedAt;
        private float pressedTime;
        private bool pressed;
        private RectTransform anchor;

        public static void Create(Transform root) => root.gameObject.AddComponent<PartMenu>();

        /// <summary>The custom part (plastic piece or imported model) a scene object is, or null.</summary>
        public static CustomPartData CustomOf(GameObject part) =>
            part != null && part.TryGetComponent(out SavedObject saved) && !string.IsNullOrEmpty(saved.id) ? CustomParts.Find(saved.id) : null;

        public static void Edit(CustomPartData part, GameObject piece = null) {
            if (part == null) return;
            if (part.kind == CustomParts.Polycarbonate)
                Polycarb.SheetEditor.Edit(part, piece);
            else
                ImportDialog.Edit(part);
        }

        private void Update() {
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (mouse.rightButton.wasPressedThisFrame && !MouseInput.overUI) {
                pressed = true;
                pressedAt = mouse.position.ReadValue();
                pressedTime = Time.unscaledTime;
            }
            if (!mouse.rightButton.wasReleasedThisFrame || !pressed) return;
            pressed = false;
            if ((mouse.position.ReadValue() - pressedAt).magnitude > 5f || Time.unscaledTime - pressedTime > 0.5f) return;
            if (InputEvents.TextInput.ShortcutsPaused || Motion.Sandbox.Running || Motion.ChainTool.Active || Motion.ElasticTool.Active || Motion.TubeTool.Active || Motion.StringTool.Active) return;

            var camera = Camera.main;
            if (camera == null || !Physics.Raycast(camera.ScreenPointToRay(pressedAt), out var hit, Mathf.Infinity, LayerMask.GetMask("Default", "HoleCollisions")))
                return;
            var saved = hit.collider.GetComponentInParent<SavedObject>();
            if (saved == null) return;
            // V2: in the Paint tool a right-click lists the part's colors to change.
            if (ToolRail.Current == "Paint") {
                Tools.PaintTool.EditColorsOf(SelectAs.Resolve(hit.collider.gameObject) ?? saved.gameObject, hit.collider.GetComponent<Renderer>());
                return;
            }
            var options = OptionsFor(saved, hit.point);
            if (options.Count == 0) return;

            if (anchor == null) anchor = Ui.Rect("Part Menu Anchor", Interface.Root);
            anchor.anchorMin = anchor.anchorMax = Vector2.zero;
            anchor.pivot = new Vector2(0f, 1f);
            anchor.sizeDelta = new Vector2(200f, 0f);
            anchor.anchoredPosition = Layout.FromScreen(pressedAt);
            // V2 (build 177): a context menu with the part's name on top and an icon per action
            Popup.OpenMenu(anchor, PartLabels.Short(saved.gameObject), "Right-click on a part", options.ConvertAll(o => o.label).ToArray(), MenuIcon, i => options[i].action());
        }

        /// <summary>V2 (build 189): a motor's stopping modes and their menu words ("when stopped").</summary>
        public static readonly (string mode, string label)[] StopModes = {
            ("Brake", "Brake when stopped"), ("Hold", "Hold its position when stopped"), ("Coast", "Coast when stopped"),
        };

        public const string TakeInsertOut = "Take the insert out";   // V2 (#49)

        /// <summary>V2 (build 177): the Lucide icon for an action, by its words.</summary>
        private static string MenuIcon(string label) {
            var l = label.ToLowerInvariant();
            if (l.StartsWith("run forward") || l.StartsWith("extend") || l.StartsWith("open")) return "play";
            if (l.StartsWith("run in reverse") || l.StartsWith("retract") || l.StartsWith("close")) return "rewind";
            if (l == "stop") return "square";
            if (l.Contains("cartridge")) return "circle";
            if (l.EndsWith("when stopped")) return "pause";   // V2 (build 189)
            if (l.StartsWith("device info")) return "info";
            if (l.StartsWith("mechanism")) return "gauge";
            if (l.StartsWith("ground") || l.StartsWith("unground")) return "anchor";
            if (l.StartsWith("make it a joint") || l.StartsWith("swing") || l.StartsWith("hinge") || l.StartsWith("bend")) return "rotate-cw";
            if (l.StartsWith("fasten tight")) return "lock";
            if (label == TakeInsertOut) return "circle-x";   // V2 (#49)
            if (l.Contains("insert")) return "hexagon";
            if (l.StartsWith("mirror")) return "flip-horizontal-2";
            if (l.StartsWith("put flush") || l.StartsWith("stacks on")) return "layers";   // V2 (build 184, 206)
            if (l.StartsWith("group") || l.StartsWith("ungroup")) return l[0] == 'g' ? "box-select" : "square-dashed";   // V2 (build 219)
            if (l.StartsWith("select all")) return "mouse-pointer-click";
            if (l.StartsWith("save group")) return "save";
            if (l.Contains("chain")) return "link";
            if (l.Contains("string")) return "spline";
            if (l.Contains("tubing")) return "droplet";
            if (l.Contains("band")) return "infinity";
            if (l.StartsWith("team number")) return "hash";
            if (l.Contains("screen")) return l.StartsWith("remove") ? "trash-2" : "image";   // V2 (#53)
            if (l.StartsWith("change length")) return "ruler";
            if (l.Contains("sketch") || l.Contains("holes") || l.StartsWith("edit")) return "pencil";
            if (l.StartsWith("rod position")) return "sliders-horizontal";
            if (l.StartsWith("delete")) return "trash-2";
            if (l.Contains("library")) return "library";
            return "dot";
        }

        /// <summary>V2 (build 147): what can be done to a part: the right-click menu and the properties panel's buttons.</summary>
        public static System.Collections.Generic.List<(string label, System.Action action)> OptionsFor(SavedObject saved, Vector3 point) {
            var options = new System.Collections.Generic.List<(string label, System.Action action)>();
            var custom = CustomOf(saved.gameObject);
            if (custom != null)
                options.Add((custom.kind == CustomParts.Polycarbonate ? "Edit sketch" : "Edit holes", () => Edit(custom, saved.gameObject)));
            // V2: a plastic piece's sketch edited where the piece is, with the robot around it.
            if (custom != null && custom.kind == CustomParts.Polycarbonate) {
                var piece = saved.gameObject;
                options.Add(("Edit sketch on the robot", () => Polycarb.SheetEditor.EditInPlace(custom, piece)));
                options.Add(("Split into pieces…", () => Polycarb.SheetEditor.Split(custom, piece)));   // V2 (build 219, #55)
            }
            if (saved.TryGetComponent(out Motion.UniversalJoint uj) && uj.enabled)
                options.Add(("Bend joint…", () => Motion.UniversalJoint.Edit(uj)));
            // V2: a hinge's angle.
            if (saved.TryGetComponent(out Motion.HingePart hinge) && hinge.enabled)
                options.Add(("Hinge angle…", () => Motion.HingePart.Edit(hinge)));
            // V2 (V5 Claw): open it or close it by hand.
            if (saved.TryGetComponent(out Motion.ClawMotion claw) && claw.enabled)
                options.Add((claw.IsOpen ? "Close the claw" : "Open the claw", () => claw.OpenOrClose(!claw.IsOpen)));
            // V2: a band's posts, count and wraps; tubing from a fitting's end.
            if (saved.TryGetComponent(out Motion.ElasticBand band))
                options.Add(("Edit band", () => Motion.BandEditor.Select(band)));
            // V2 (build 88): a string's points; a pulley or winch drum starts one.
            if (saved.TryGetComponent(out Motion.StringLine stringLine))
                options.Add(("Edit string", () => Motion.StringEditor.Select(stringLine)));
            if (Motion.StringUi.IsGrooved(saved.gameObject)) {
                var from = saved.gameObject;
                options.Add(("Run string from here", () => Motion.StringTool.BeginFrom(from)));
            }
            var port = Motion.TubeTool.PortNear(saved.gameObject, point);
            if (port != null)
                options.Add(("Run tubing from here", () => Motion.TubeTool.Begin(port)));
            // V2: a license plate's team number.
            if (Motion.LicensePlate.Is(saved.gameObject)) {
                var plate = saved.gameObject;
                options.Add(("Team number…", () => Motion.LicensePlate.Edit(plate)));
            }
            // V2 (#53): the player's own picture on the Brain's screen.
            if (saved.TryGetComponent(out Devices.BrainPicture brain)) {
                options.Add((brain.HasPicture ? "Change the screen picture…" : "Put a picture on the screen…", brain.Choose));
                if (brain.HasPicture) options.Add(("Remove the screen picture", brain.Remove));
            }
            // Moving parts: a cylinder extends and retracts, a motor runs.
            if (saved.TryGetComponent(out Motion.PneumaticCylinder cylinder) && cylinder.enabled) {
                options.Add(cylinder.Extended ? ("Retract", () => cylinder.Set(false)) : ("Extend", () => cylinder.Set(true)));
                options.Add(("Rod position and air…", () => Motion.CylinderDialog.Open(cylinder)));   // V2
            }
            if (saved.TryGetComponent(out Motion.MotorDrive motor)) {
                options.Add(("Device info (speed, torque, keys)", () => Motion.MotorControls.Control(new[] { motor })));
                options.Add(("Mechanism check (what it can lift)", () => MechanismPanel.Open(motor)));   // V2 (build 106)
                if (motor.Toggled != 0) options.Add(("Stop", () => motor.Run(0)));
                else {
                    options.Add(("Run forward", () => motor.Run(1)));
                    options.Add(("Run in reverse", () => motor.Run(-1)));
                }
                if (motor.HasCartridge)
                    foreach (var rpm in Motion.MotorDrive.Cartridges)
                        if (rpm != motor.Rpm) options.Add((Motion.MotorDrive.CartridgeName(rpm) + " cartridge (" + rpm + " rpm)", () => motor.SetCartridge(rpm)));
                // V2 (build 189, a player's ask): what it does when it isn't driven, here as well as on its Devices card
                // (works while simulating too)
                var stopping = Motion.Controls.Stopping(motor.gameObject);
                foreach (var mode in StopModes)
                    if (mode.mode != stopping) {
                        var m = mode.mode;
                        options.Add((mode.label, () => Motion.Controls.SetStopping(motor.gameObject, m)));
                    }
            }
            // V2: a sensor or solenoid: its Brain screen (readings, port).
            else if (Devices.V5Brain.KindOf(saved.gameObject) is Devices.DeviceKind kind && kind != Devices.DeviceKind.Motor)
                options.Add(("Device info (port, readings)", () => Devices.DevicesPanel.Focus(saved.gameObject)));
            // V2: chains: made round sprockets, and changed.
            if (saved.TryGetComponent(out Motion.ChainLoop chain))
                options.Add(("Edit chain (sprockets, sides)", () => Motion.ChainTool.Begin(null, chain)));
            else if (Motion.ChainFamily.ForSprocket(saved.gameObject) != null)
                options.Add(("Make a chain from this sprocket", () => Motion.ChainTool.Begin(saved.gameObject)));
            // V2: a screw can be a joint (the parts on it turn about it); any part can be grounded (it stays put).
            var part = saved.gameObject;
            if (part.GetComponent<Screw>() != null && part.GetComponent<Motion.RodThread>() == null)
                options.Add(Motion.Linkage.IsJoint(part) ? ("Fasten tight (not a joint)", () => Motion.Linkage.SetJoint(part, false))
                                                         : ("Make it a joint (parts turn on it)", () => Motion.Linkage.SetJoint(part, true)));
            // V2 (build 168): a wheel, gear or sprocket's insert: square turns with the shaft, round spins on it (an idler)
            // V2 (build 192): plastic or metal, square or round (the part panel shows these as one Insert dropdown)
            if (Motion.Inserts.Offered(part)) {
                var now = Motion.Inserts.KindOf(part);
                for (var k = 0; k < Motion.Inserts.Names.Length; k++) {
                    var kind = (Motion.Inserts.Kind)k;
                    if (kind == now || kind == Motion.Inserts.Kind.None && !Motion.Inserts.Shows(part)) continue;
                    if (kind == Motion.Inserts.Kind.None) {   // V2 (#49)
                        options.Add((TakeInsertOut, () => Motion.Inserts.Set(part, kind)));
                        continue;
                    }
                    var round = kind == Motion.Inserts.Kind.PlasticRound || kind == Motion.Inserts.Kind.MetalRound;
                    options.Add((Motion.Inserts.Names[k] + " insert" + (round ? " (spins on the shaft)" : " (turns with the shaft)"), () => Motion.Inserts.Set(part, kind)));
                }
            }
            options.Add(Motion.Linkage.IsGrounded(part) ? ("Unground", () => Motion.Linkage.SetGrounded(part, false))
                                                        : ("Ground (fix in place)", () => Motion.Linkage.SetGrounded(part, true)));
            // V2 (build 163): a placed C-channel, angle or rail made longer or shorter
            if (Tools.PartLength.CanChange(part, out _, out _, out _))
                options.Add(("Change length", () => Tools.PartLength.Edit(part, point)));
            // V2 (build 173, a player's ask): swing it on its screw until another of its holes lands on a clicked hole
            if (Tools.PartDrilling.Holes(part).Count >= 2)
                options.Add(("Swing onto a hole", () => Tools.SwingTool.Begin(part)));
            // V2 (build 184, a player's ask): a face flat against another part's face, or on the floor
            // (V2 build 186: "Put flush against…" moved into the Move tool: click a face, then the face it goes against)
            options.Add(("Mirror…", () => Tools.MirrorTool.OpenFor(part)));   // V2: was in the Select tool
            if (part.TryGetComponent(out SavedObject goalPart) && StackPlaceDisplacement.Base(goalPart.id)) options.Add(("Stacks on goals…", GoalStacks.Open));   // V2 (build 206, #34)
            // V2 (build 219): parts that move together without being screwed to each other, and every part of a type
            var several = Tools.MultiSelect.Picked(part) ?? (Tools.MultiSelect.Active && System.Linq.Enumerable.Contains(Tools.MultiSelect.Extra, part) ? Tools.MultiSelect.Picked(Tools.SelectTool.SelectedPart) : null);
            if (several != null) options.Add(("Group " + several.Count + " parts (they move together)", () => Tools.PartTogether.Group(several)));
            var grouped = Tools.PartTogether.Members(part).Count;
            if (grouped > 0) options.Add(("Ungroup (" + grouped + " parts)", () => Tools.PartTogether.Ungroup(part)));
            if (Tools.HardwareSwap.AllLike(part) is { } alike)
                options.Add(("Select all " + alike.name + " (" + alike.parts.Count + ")", () => {
                    Tools.PartLength.Select(part);
                    Tools.MultiSelect.Pick(part, alike.parts);
                }));
            options.Add(("Save group…", () => Builds.SavedGroups.SaveDialog(part)));   // V2: a sub-assembly to place again
            return options;
        }
    }
}
