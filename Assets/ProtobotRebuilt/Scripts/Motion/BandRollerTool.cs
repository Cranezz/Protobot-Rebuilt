using System;
using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using Protobot.StateSystems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Motion {
    // V2 (build 162): making a rubber band roller (parts list > Motion > Rubber bands & tubing > Rubber band roller).
    // Hover a sprocket: when there's one other sprocket on its shaft the roller between them is shown, and a click makes
    // it; with more, the first click picks this one and the next picks the other end. The bar: the band, a band every so
    // many teeth, and the twist (teeth round the far sprocket each band goes on). Esc lets go, then stops.
    public class BandRollerTool : MonoBehaviour {
        private static BandRollerTool active;
        public static bool Active => active != null;

        private static readonly BandRollerUi.Settings settings = new();   // kept for the session
        private BandRoller.Rim first;
        private RectTransform bar;
        private readonly RollerPreview look = new();

        public static void Begin() {
            if (Sandbox.Running) return;
            if (active != null) Destroy(active.gameObject);
            if (Placement.IsPlacing) Placement.Instance.StopPlacing();
            ChainTool.Stop();
            TubeTool.Stop();
            StringTool.Stop();
            ElasticTool.Stop();
            ZipTieTool.Stop();
            foreach (var manager in FindObjectsByType<SelectionSystem.SelectionManager>(FindObjectsSortMode.None)) manager.ClearCurrent();
            active = Ui.Rect("Band Roller Tool", Interface.Interface.Root).Fill().gameObject.AddComponent<BandRollerTool>();
            ToolBlock.Push();
            active.Rebuild();
        }

        public static void Stop() {
            if (active == null) return;
            Destroy(active.gameObject);
            active = null;
        }

        private void OnDestroy() {
            look.Dispose();
            ToolBlock.Pop();
            if (active == this) active = null;
        }

        private void Rebuild() {
            if (bar != null) Destroy(bar.gameObject);
            bar = BandRollerUi.Bar(transform, settings, () => { planKey = null; Rebuild(); }, Stop);
            if (first == null) Ui.Hint(bar, "Click a sprocket", "bands from it to the other sprocket on its shaft", "Esc", "done");
            else Ui.Hint(bar, "Click", "the sprocket at the other end", "Esc", "let go");
        }

        /// <summary>Makes a roller round two sprockets (scripts and tests too). Null when it can't.</summary>
        public static BandRoller Make(GameObject a, GameObject b, ElasticKind kind, int every, int twist) {
            var plan = BandRoller.PlanOf(BandRoller.RimOf(a), BandRoller.RimOf(b), kind, every, twist);
            if (!plan.Valid) {
                Interface.Interface.Say(plan.problem ?? "It can't go round those", false);
                Audio.Sounds.Play(Audio.Sounds.Error);
                return null;
            }
            var type = PartsManager.GetPartType("BNDR");
            var generator = type.GetComponent<PartGenerator>();
            generator.param1.value = kind.key;
            var obj = generator.Generate(BandRoller.RimOf(a).center, Quaternion.identity);
            var roller = obj.GetComponent<BandRoller>();
            roller.Set(a, b, kind, every, twist);
            StateSystem.AddElement(new ObjectElement(obj) { existing = false });
            StateSystem.AddState(new State(new List<IElement> { new ObjectElement(obj), new BandRoller.RollerElement(roller) }));
            Audio.Sounds.Play(Audio.Sounds.Clack);
            return roller;
        }

        // ------------------------------------------------------------------ the mouse

        private static BandRoller.Rim SprocketAt(Ray ray) {
            var hits = Physics.RaycastAll(ray, Mathf.Infinity, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            foreach (var hit in hits) {
                if (hit.collider.GetComponentInParent<BandRoller>() != null) continue;
                var saved = hit.collider.GetComponentInParent<SavedObject>();
                if (saved == null || saved.gameObject.IsDeleted()) continue;
                return ChainFamily.ForSprocket(saved.gameObject) != null ? BandRoller.RimOf(saved.gameObject) : null;
            }
            return null;
        }

        private void Update() {
            if (Sandbox.Running) {
                Stop();
                return;
            }
            var keyboard = Keyboard.current;
            if (keyboard != null && !InputEvents.TextInput.IsTyping && !InputEvents.TextInput.ShortcutsPaused && keyboard.escapeKey.wasPressedThisFrame) {
                if (first != null) {
                    first = null;
                    Rebuild();
                }
                else Stop();
                return;
            }
            var camera = Overlay.ViewCamera;
            if (camera == null) return;
            Overlay.Begin();
            var ray = camera.ScreenPointToRay(MouseInput.Position);
            var mouse = Mouse.current;
            var clicked = mouse != null && mouse.leftButton.wasPressedThisFrame && !MouseInput.overUI;
            var hover = MouseInput.overUI ? null : SprocketAt(ray);
            if (first != null) Ring(first, Theme.Accent);
            if (hover != null) Ring(hover, Color.white);

            // which two it would go round
            BandRoller.Rim x = null, y = null;
            string why = null;
            if (first != null) {
                if (hover != null && hover.part != first.part) {
                    x = first;
                    y = hover;
                    if (!BandRoller.OneLine(x, y, out _)) why = "Not on the same shaft as the first sprocket";
                }
            }
            else if (hover != null) {
                var partners = BandRoller.Partners(hover);
                if (partners.Count == 0) why = "No other sprocket on this shaft (up to " + Inch.Format(BandRoller.MaxApart) + " along it): put one on for the other end";
                else if (partners.Count == 1) {
                    x = hover;
                    y = partners[0];
                }
                else why = "Click: start a roller here (" + partners.Count + " other sprockets on this shaft: click the other end next)";
            }

            if (x != null && y != null && why == null) {
                var plan = PlanFor(x, y);
                look.Show(plan, Mathf.Min(x.pitch, y.pitch));
                Ring(y, Theme.Accent);
                var text = BandRoller.Describe(plan, x, y, settings.every, settings.twist);
                Overlay.MouseText((plan.Valid ? "Click: make the roller\n" : "") + text, plan.Valid ? Color.white : Theme.Danger);
                if (clicked && plan.Valid) {
                    Make(x.part, y.part, settings.kind, settings.every, settings.twist);
                    first = null;
                    Rebuild();
                }
                else if (clicked) Audio.Sounds.Play(Audio.Sounds.Error);
                return;
            }
            look.Hide();
            if (why != null) Overlay.MouseText(why, first != null || why.StartsWith("No") ? Theme.Danger : Color.white);
            else if (first != null) Overlay.MouseText("Click the sprocket at the other end", Color.white);
            if (clicked && hover != null && first == null && BandRoller.Partners(hover).Count > 1) {
                first = hover;
                Audio.Sounds.Play(Audio.Sounds.Tick);
                Rebuild();
            }
        }

        private string planKey;
        private BandRoller.Plan plan;

        private BandRoller.Plan PlanFor(BandRoller.Rim x, BandRoller.Rim y) {
            var key = x.part.GetInstanceID() + "|" + y.part.GetInstanceID() + "|" + settings.kind.key + "|" + settings.every + "|" + settings.twist
                      + "|" + x.part.transform.localToWorldMatrix.GetHashCode();
            if (key != planKey || plan == null) {
                planKey = key;
                plan = BandRoller.PlanOf(x, y, settings.kind, settings.every, settings.twist);
            }
            return plan;
        }

        private static void Ring(BandRoller.Rim rim, Color color) => Overlay.WorldCircle(rim.center, rim.axis, rim.tipRadius + 0.06f, color, 2f);
    }

    public static class BandRollerUi {
        public class Settings {
            public ElasticKind kind = ElasticKind.Of("V32");
            public int every = 2;
            public int twist;
        }

        public static IList<ElasticKind> Kinds => ElasticKind.All.Where(k => !k.tubing).ToList();

        public static RectTransform Bar(Transform parent, Settings s, Action onChange, Action onDone) {
            var bar = Ui.Panel(parent, "Band Roller Bar", Theme.Panel, 10f).rectTransform;
            bar.anchorMin = bar.anchorMax = new Vector2(0f, 1f);
            bar.pivot = new Vector2(0f, 1f);
            bar.anchoredPosition = new Vector2(76f, -(Layout.TopBarBottom + 60f));
            bar.sizeDelta = new Vector2(640f, 0f);
            Ui.Column(bar, 8f, new RectOffset(12, 12, 10, 10));
            bar.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            bar.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            var row = Ui.Rect("Row", bar);
            Ui.Row(row, 10f);
            row.Size(-1, 32f);
            var kinds = Kinds;
            var at = Mathf.Max(0, kinds.IndexOf(s.kind));
            Choice(row, "Band", s.kind.shortName, 170f, d => { s.kind = kinds[(at + d + kinds.Count) % kinds.Count]; onChange(); },
                   "The rubber band: VEX's #32/#64 synthetic, silicone (grips plastic) and EPDM, or RoboSource's. #32 is 1/8\" wide, #64 1/4\".");
            var gap = Ui.Rect("Gap", row);
            gap.Size(-1, 28f, 1f);
            Ui.Button(row, "Done", "Done", onDone, false, 6f).Size(-1, 28f);

            var row2 = Ui.Rect("Row 2", bar);
            Ui.Row(row2, 10f);
            row2.Size(-1, 32f);
            Choice(row2, "A band every", s.every + (s.every == 1 ? " tooth" : " teeth"), 80f, d => { s.every = Mathf.Clamp(s.every + d, 1, 12); onChange(); },
                   "How many teeth apart the bands go round the first sprocket: 1 = a band in every gap (a solid roller), 2 = every other one.");
            Choice(row2, "Twist", s.twist == 0 ? "none" : (s.twist > 0 ? "+" : "") + s.twist, 60f, d => { s.twist = Mathf.Clamp(s.twist + d, -24, 24); onChange(); },
                   "How many teeth round the far sprocket each band goes on: 0 = straight across; more makes the bands lean round the roller (a twist, like a helix), either way.");
            Ui.Text(bar, "Spec", s.kind.name + " · " + s.kind.Size + " · " + s.kind.material, Theme.FontSmall, Theme.TextDim).Size(-1, 18f);
            return bar;
        }

        // A label with ‹ value › (the wheel over it steps it too).
        private static void Choice(RectTransform row, string label, string value, float valueWidth, Action<int> step, string tip) {
            var holder = Ui.Rect(label, row);
            Ui.Row(holder, 4f);
            holder.Size(-1, 28f);
            Ui.Text(holder, "Label", label, Theme.FontSmall, Theme.TextDim).Size(Mathf.Max(34f, label.Length * 7.5f), 28f);
            Ui.Button(holder, "Less", "‹", () => step(-1), false, 5f).Size(28f, 28f);
            Ui.Text(holder, "Value", value, Theme.FontBody, Theme.Text, Theme.Medium, TMPro.TextAlignmentOptions.Center).Size(valueWidth, 28f);
            Ui.Button(holder, "More", "›", () => step(1), false, 5f).Size(28f, 28f);
            holder.gameObject.AddComponent<WheelStep>().step = d => step(d > 0 ? 1 : -1);
            Ui.Tip(holder, label, null, tip);
        }
    }

    // The roller as it will be, drawn while it's placed.
    public class RollerPreview {
        private GameObject go;
        private Mesh mesh;
        private BandRoller.Plan shown;

        public void Show(BandRoller.Plan plan, float pitch) {
            if (plan == null || plan.bands.Count == 0) {
                Hide();
                return;
            }
            if (go == null) {
                go = new GameObject("Band Roller Preview");
                mesh = new Mesh { name = "Band roller preview" };
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>();
            }
            go.GetComponent<MeshRenderer>().sharedMaterial = BandRollerPartGenerator.MaterialOf(plan.kind);
            if (plan != shown) {
                shown = plan;
                var origin = plan.bands[0][0];
                go.transform.position = origin;
                BandRoller.BuildMesh(mesh, plan, origin, pitch);
            }
            go.SetActive(true);
        }

        public void Hide() {
            if (go != null) go.SetActive(false);
        }

        public void Dispose() {
            if (go != null) UnityEngine.Object.Destroy(go);
            if (mesh != null) UnityEngine.Object.Destroy(mesh);
        }
    }

    // A selected roller (Transform tool): its bar, to change the band, the spacing or the twist.
    public class BandRollerEditor : MonoBehaviour {
        private static BandRollerEditor instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (instance != null) return;
            instance = new GameObject("Band Roller Editor").AddComponent<BandRollerEditor>();
        }

        private BandRoller shownFor;
        private string shownKey;
        private RectTransform panel;
        private TMPro.TextMeshProUGUI readout;

        private void Update() {
            var part = Interface.ToolRail.Current == "Transform" && !Placement.IsPlacing && !Sandbox.Running && !BandRollerTool.Active ? Tools.SelectTool.SelectedPart : null;
            var roller = part != null ? part.GetComponent<BandRoller>() : null;
            if (roller != null && roller.gameObject.IsDeleted()) roller = null;
            var key = roller == null ? null : roller.kind.key + "|" + roller.every + "|" + roller.twist;
            if (roller != shownFor || key != shownKey) {
                if (panel != null) Destroy(panel.gameObject);
                panel = null;
                shownFor = roller;
                shownKey = key;
                if (roller != null && Interface.Interface.Root != null) {
                    var s = new BandRollerUi.Settings { kind = roller.kind, every = roller.every, twist = roller.twist };
                    panel = BandRollerUi.Bar(Interface.Interface.Root, s, () => Change(roller, s),
                        () => GameObject.Find("Primary Selection Manager")?.GetComponent<SelectionSystem.SelectionManager>()?.ClearCurrent());
                    panel.name = "Band Roller Panel";
                    readout = Ui.Text(panel, "Readout", "", Theme.FontBody, Theme.Text);
                    readout.textWrappingMode = TMPro.TextWrappingModes.Normal;
                    readout.Size(-1, 58f);
                }
            }
            if (readout != null && roller != null) readout.text = roller.Describe();
        }

        private void Change(BandRoller roller, BandRollerUi.Settings s) {
            var before = new BandRoller.RollerElement(roller);
            var was = (roller.kind, roller.every, roller.twist);
            roller.Change(s.kind, s.every, s.twist);
            if (roller.Shape == null || !roller.Shape.Valid) {
                Interface.Interface.Say(roller.Shape?.problem ?? "It can't go round those", false);
                Audio.Sounds.Play(Audio.Sounds.Error);
                roller.Change(was.kind, was.every, was.twist);
                shownKey = null;
                return;
            }
            StateSystem.AddElement(before);
            StateSystem.AddState(new BandRoller.RollerElement(roller));
            Audio.Sounds.Play(Audio.Sounds.Tick);
        }

        private void OnDestroy() {
            if (panel != null) Destroy(panel.gameObject);
        }
    }
}
