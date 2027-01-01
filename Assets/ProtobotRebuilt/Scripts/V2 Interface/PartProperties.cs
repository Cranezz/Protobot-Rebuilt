using System.Collections.Generic;
using System.Linq;
using Protobot.Motion;
using Protobot.StateSystems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 147): the part's properties, bottom right, while one part is selected (Transform tool): its name, weight
    // and size, its areas (each material of the part: where colors and skins go), and what can be done to it (the same
    // list as the right-click menu: ground, joint, cartridge, run, mirror...). The parts panel moves up above it.
    public class PartProperties : MonoBehaviour {
        private const float Width = 420f;
        private static PartProperties instance;

        /// <summary>How far the parts panel's bottom is pushed up (the panel's height and a gap; 0 when closed).</summary>
        public static float BottomInset { get; private set; }

        private RectTransform root, body;
        private CanvasGroup group;
        private GameObject shownPart;
        private long shownVersion = -1;
        private GameObject closedFor;
        private float shownK;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode) return;
            var go = new GameObject("Part Properties") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PartProperties>();
        }

        /// <summary>The part the panel shows, or null.</summary>
        public static GameObject Shown => instance != null && instance.shownK > 0.5f ? instance.shownPart : null;

        private static GameObject Wanted() {
            if (ToolRail.Current != "Transform" || Placement.IsPlacing || Sandbox.Running || Game.SkillsGame.Active
                || HistoryView.IsOpen || InputEvents.TextInput.ShortcutsPaused) return null;
            var part = Tools.SelectTool.SelectedPart;
            if (part == null || !part.activeInHierarchy || part.GetComponent<SavedObject>() == null) return null;
            return part;
        }

        private void Update() {
            if (Interface.Root == null) return;
            if (root != null && !ReferenceEquals(builtTheme, Theme.Current)) {   // V2 (build 177): built again in the new theme
                Destroy(root.gameObject);
                root = null;
                shownVersion = -1;
            }
            if (root == null) {
                builtTheme = Theme.Current;
                using (Theme.IsLight ? Theme.Borrow(Theme.Default) : null) Build();   // V2 (build 177): a dark card: dark-theme colors
            }
            var part = Wanted();
            if (part != closedFor) closedFor = null;
            if (closedFor != null) part = null;

            if (Online.PartCharms.Placing != lastPlacing) {
                lastPlacing = Online.PartCharms.Placing;
                shownVersion = -1;
            }
            KeepPickedColor();
            var picked = part != null ? Tools.MultiSelect.Picked(part) : null;   // V2 (#51): several parts, changed together
            if (part != null && (part != shownPart || Dynamics.Version != shownVersion || !SameParts(picked, shownPicked))) {
                shownPart = part;
                shownPicked = picked;
                shownVersion = Dynamics.Version;
                using (Theme.IsLight ? Theme.Borrow(Theme.Default) : null) Fill(part);
            }
            var target = part != null ? 1f : 0f;
            shownK = Mathf.MoveTowards(shownK, target, Time.unscaledDeltaTime * 7f);
            var k = Mathf.SmoothStep(0f, 1f, shownK);
            group.alpha = k;
            group.blocksRaycasts = k > 0.5f;
            root.gameObject.SetActive(k > 0.001f);
            if (part == null && shownK <= 0f) shownPart = null;
            var height = root.rect.height;
            root.anchoredPosition = new Vector2(-14f, 14f - (1f - k) * 30f);
            BottomInset = k * (height + 12f);
            // Over the parts panel and tool bars, under menus, dialogs and tooltips.
            var tooltip = Interface.Root.Find("Tooltip");
            var browser = FindAnyObjectByType<PartsBrowser>();
            if (browser != null && root.GetSiblingIndex() < browser.transform.GetSiblingIndex()) root.SetSiblingIndex(browser.transform.GetSiblingIndex());
            if (tooltip != null && root.GetSiblingIndex() > tooltip.GetSiblingIndex()) root.SetSiblingIndex(tooltip.GetSiblingIndex());
        }

        private object builtTheme;

        private void Build() {
            // V2 (build 150): redone (the owner: "needs to be 10 times better"): a dark rounded card with a shadow, a
            // hero header (a render of the part as it looks now, its name, chips), Style / Actions tabs.
            // V2 (build 177): a dark card in every theme (its texts are white); dark themes tint it with their window color.
            // ThemeKeep: the theme repaint turned some of its words dark in light themes.
            var back = ReferenceEquals(Theme.Current, Theme.Default) ? new Color(0.07f, 0.075f, 0.1f, 0.97f) : Color.Lerp(Theme.Window, Color.black, 0.35f);
            back.a = 0.97f;
            var image = Ui.Image(Interface.Root, "Part Properties", back, 16f, true);
            image.gameObject.AddComponent<ThemeKeep>();
            root = image.rectTransform;
            var shadow = image.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -5f);
            var edge = image.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(1f, 1f, 1f, 0.06f);
            edge.effectDistance = new Vector2(1f, -1f);
            root.anchorMin = root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(1f, 0f);
            root.sizeDelta = new Vector2(Width, 200f);
            group = root.gameObject.AddComponent<CanvasGroup>();
            var column = Ui.Column(root, 10f, new RectOffset(10, 10, 10, 12));
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var fit = root.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            body = root;
            root.gameObject.SetActive(false);
        }

        private const string TabKey = "V2.Props.Tab";
        private static int tab = -1;
        private static int Tab {
            get => tab >= 0 ? tab : tab = PlayerPrefs.GetInt(TabKey, 0);
            set { tab = value; PlayerPrefs.SetInt(TabKey, value); }
        }

        private void Fill(GameObject part) {
            for (var i = body.childCount - 1; i >= 0; i--) Destroy(body.GetChild(i).gameObject);
            pending.Clear();
            var renderer = part.GetComponent<Renderer>();
            var areas = Areas(renderer);
            var skins = Online.PartSkins.Of(part);
            var main = areas.Count > 0 ? areas[0].color : Theme.Accent;
            if (areas.Count > 0 && skins.FirstOrDefault(sk => areas[0].slots.Contains(sk.index)).id is string mainSkin && Online.Cosmetics.Find(mainSkin) is { } ms)
                main = ms.color;
            var box = Bounds(part);
            Hero(part, main, box, skins);
            if (shownPicked != null) {   // V2 (#51): several: only the settings they share
                if (!Properties(shownPicked)) {
                    var none = Ui.Text(body, "None", "These parts have no settings in common.", 13f, Theme.TextDim, null, TextAlignmentOptions.Center);
                    none.Size(-1, 40f);
                }
                var picks = shownPicked;   // V2 (build 219)
                var together = Ui.Button(body, "Group", "Group them (they move together)", () => Tools.PartTogether.Group(picks), false, 8f);
                together.Size(-1, 36f);
                Ui.Tip(together, "Group", Tools.Keybinds.Label("GroupParts"), "Selecting one of them then selects and moves them all. In Simulate they're only held by their screws.");
                return;
            }

            var options = PartMenu.OptionsFor(part.GetComponent<SavedObject>(), box.center);
            options.RemoveAll(o => o.label == PartMenu.TakeInsertOut || o.label.Contains(" insert (") && Motion.Inserts.Names.Any(n => o.label.StartsWith(n)));   // V2 (#49): a row
            Tabs(options.Count);
            if (Tab == 0) {
                Colors(part, areas, skins);
                Charms(part);
            }
            else {
                var any = Properties(new List<GameObject> { part });
                if (options.Count > 0 || !any) Actions(options);
            }
        }

        // ------------------------------------------------------------------ V2 (#49, #51): settings as rows (what the part
        // is; what's done to it stays a button). With several parts picked: the ones every part has, changed together.

        private List<GameObject> shownPicked;

        private static bool SameParts(List<GameObject> a, List<GameObject> b) => a == null || b == null ? a == b : a.SequenceEqual(b);

        private bool Properties(List<GameObject> parts) {
            // V2 (build 219, #52): what it's made of, and which nut it is
            var inserts = parts.All(Motion.Inserts.Offered);
            var metals = parts.All(Builds.PartMetal.Offered);
            var nuts = parts.All(p => Tools.HardwareSwap.NutKind(p) >= 0);
            if (!inserts && !metals && !nuts) return false;
            var rows = Ui.Rect("Settings", body);
            var column = Ui.Column(rows, 6f);
            column.childControlWidth = column.childControlHeight = column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            if (nuts) {
                var nut = Popup.Choice(Property(rows, "Nut"), Tools.HardwareSwap.NutNames, Shared(parts, Tools.HardwareSwap.NutKind, -1), i => {
                    Tools.HardwareSwap.SetNut(parts, i);
                    shownVersion = -1;
                }, 296f, "Mixed");
                ((RectTransform)nut.transform).Fill();
                Ui.Tip(nut, "Nut", null, "Which nut it is: swapped in place, still tight against the same face.");
            }
            if (metals) {
                var metal = Popup.Choice(Property(rows, "Metal"), Builds.PartMetal.Names, Shared(parts, Builds.PartMetal.Of, -1), i => {
                    Builds.PartMetal.Set(parts, i);
                    shownVersion = -1;
                }, 296f, "Mixed");
                ((RectTransform)metal.transform).Fill();
                Ui.Tip(metal, "Metal", null, "Aluminum weighs about a third of steel. The weight, balance and parts list follow.");
            }
            if (!inserts) return true;
            var seen = parts.All(Motion.Inserts.Shows);
            var kind = Shared(parts, p => (int)Motion.Inserts.KindOf(p), -1);
            var choice = Popup.Choice(Property(rows, "Insert"), seen ? Motion.Inserts.Names : Motion.Inserts.Names.Take((int)Motion.Inserts.Kind.None).ToArray(), kind, i => {
                Motion.Inserts.Set(parts, (Motion.Inserts.Kind)i);
                shownVersion = -1;
            }, 296f, "Mixed");
            ((RectTransform)choice.transform).Fill();
            Ui.Tip(choice, "Insert", null, "What's in its middle hole. Square turns with the shaft; round spins freely on it (an idler). Plastic, metal or none is only how it looks.");
            if (seen && parts.All(Motion.Inserts.IsPlastic)) InsertColors(Property(rows, "Insert color"), parts);
            return true;
        }

        // A setting's row: its name at the left, room for the control at the right.
        private static RectTransform Property(RectTransform rows, string name) {
            var row = Ui.Rect(name, rows);
            row.Size(-1, 32f);
            var label = Ui.Text(row, "Label", name, Theme.FontSmall, Theme.TextDim);
            label.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(96f, 32f));
            return Ui.Rect("Control", row).Fill(Width - 20f - 296f);
        }

        private static T Shared<T>(List<GameObject> parts, System.Func<GameObject, T> of, T mixed) {
            var first = of(parts[0]);
            return parts.All(p => EqualityComparer<T>.Default.Equals(of(p), first)) ? first : mixed;
        }

        private void InsertColors(RectTransform control, List<GameObject> parts) {
            const string Mixed = "mixed";
            var now = Shared(parts, Motion.Inserts.ColorOf, Mixed);
            var x = 2f;
            Button Round(string name, Color color, bool chosen) {
                if (chosen) {
                    Ui.Image(control, "Ring", Theme.Accent, 18f).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x + 14f, 0f), new Vector2(36f, 36f));
                    Ui.Image(control, "Gap", root.GetComponent<Image>().color, 16f).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x + 14f, 0f), new Vector2(32f, 32f));
                }
                var edge = Ui.Image(control, name, Theme.Border, 14f, true);
                edge.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x + 14f, 0f), new Vector2(28f, 28f));
                Ui.Image(edge.transform, "Color", color, 13f).rectTransform.Fill(1f, 1f, 1f, 1f);
                x += 36f;
                var button = edge.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                Ui.Tip(edge, name);
                return button;
            }
            foreach (var (name, hex) in Motion.Inserts.Colors) {
                var pick = hex;
                Round(name, hex == null ? Motion.Inserts.Green : ColorPickerPanel.Hex(hex), now == hex).onClick.AddListener(() => {
                    Motion.Inserts.SetColor(parts, pick);
                    shownVersion = -1;
                });
            }
            var own = now != null && now != Mixed && Motion.Inserts.Colors.All(c => c.hex != now);
            var more = Round("More colors", own ? ColorPickerPanel.Hex(now) : Theme.Field, own);
            if (!own) {
                var glyph = Ui.Image(more.transform, "Icon", Theme.TextDim);
                glyph.sprite = Theme.Icon("palette");
                glyph.preserveAspect = true;
                glyph.rectTransform.Fill(6f, 6f, 6f, 6f);
            }
            more.onClick.AddListener(() => {
                if (ColorPickerPanel.JustClosed) return;
                var start = now == null || now == Mixed ? Motion.Inserts.Green : ColorPickerPanel.Hex(now);
                ColorPickerPanel.Toggle((RectTransform)more.transform, start, color => PickColor(parts, ColorUtility.ToHtmlStringRGB(color)));
            });
        }

        // The picker says every step of a drag: shown at most ten times a second, one undo step once it rests (or closes).
        private List<GameObject> coloring;
        private List<IElement> beforeColor;
        private string pickedColor, drawnColor;
        private float pickedAt, drawnAt;

        private void PickColor(List<GameObject> parts, string hex) {
            if (coloring == null) {
                coloring = parts;
                beforeColor = Motion.Inserts.Tokens(parts);
                drawnColor = null;
            }
            pickedColor = hex;
            pickedAt = Time.unscaledTime;
        }

        private void KeepPickedColor() {
            if (coloring == null) return;
            var done = !ColorPickerPanel.IsOpen || Time.unscaledTime - pickedAt > 0.6f && UnityEngine.InputSystem.Mouse.current?.leftButton.isPressed != true;
            if (pickedColor != drawnColor && (done || Time.unscaledTime - drawnAt > 0.1f)) {
                Motion.Inserts.ShowColor(coloring, pickedColor);
                drawnColor = pickedColor;
                drawnAt = Time.unscaledTime;
                shownVersion = -1;
            }
            if (!done) return;
            coloring.RemoveAll(p => p == null);
            if (coloring.Count > 0) {
                StateSystem.AddElements(beforeColor);
                StateSystem.AddState(new State(Motion.Inserts.Tokens(coloring)));
            }
            coloring = null;
        }

        // ------------------------------------------------------------------ header

        private void Hero(GameObject part, Color main, Bounds box, List<Online.PartSkins.Slot> skins) {
            var tint = Color.Lerp(new Color(0.13f, 0.14f, 0.18f, 1f), new Color(main.r, main.g, main.b, 1f), 0.16f);
            var card = Ui.Image(body, "Hero", tint, 12f).rectTransform;
            card.Size(-1, 116f);
            // a soft glow of the part's color behind its picture
            var glow = Ui.Rect("Glow", card).Place(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(58f, 0f), new Vector2(124f, 124f)).gameObject.AddComponent<RawImage>();
            glow.texture = SoftCircle();
            var light = main.grayscale < 0.18f ? new Color(0.45f, 0.6f, 0.9f) : Color.Lerp(main, Color.white, 0.35f);   // a dark part glows blue
            glow.color = new Color(light.r, light.g, light.b, 0.5f);
            glow.raycastTarget = false;
            var picture = Ui.Rect("Picture", card).Place(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(58f, 0f), new Vector2(100f, 100f)).gameObject.AddComponent<RawImage>();
            picture.texture = Portrait(part);
            picture.raycastTarget = false;
            if (picture.texture == null) picture.color = new Color(1f, 1f, 1f, 0f);

            var shortName = PartLabels.Short(part);
            var several = shownPicked;   // V2 (#51)
            if (several != null) shortName = Shared(several, PartLabels.Short, null) is string alike ? alike + " × " + several.Count : several.Count + " parts";
            var name = Ui.Text(card, "Name", shortName, 20f, Color.white, Theme.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.rectTransform.anchorMin = new Vector2(0f, 1f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.pivot = new Vector2(0f, 1f);
            name.rectTransform.offsetMin = new Vector2(118f, -40f);
            name.rectTransform.offsetMax = new Vector2(-38f, -12f);
            var full = part.TryGetComponent(out Parts_List.PartName partName) ? Fancy(partName.name) : Fancy(part.name);
            var sub = Ui.Text(card, "Kind", several != null ? "Changed together" : full != shortName ? full : Kind(part), 12f, new Color(1f, 1f, 1f, 0.6f));
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            sub.rectTransform.anchorMin = new Vector2(0f, 1f);
            sub.rectTransform.anchorMax = new Vector2(1f, 1f);
            sub.rectTransform.pivot = new Vector2(0f, 1f);
            sub.rectTransform.offsetMin = new Vector2(118f, -60f);
            sub.rectTransform.offsetMax = new Vector2(-14f, -40f);

            // chips: weight, size, states
            var chips = Ui.Rect("Chips", card);
            chips.anchorMin = new Vector2(0f, 1f);
            chips.anchorMax = new Vector2(1f, 1f);
            chips.pivot = new Vector2(0f, 1f);
            chips.offsetMin = new Vector2(118f, -114f);
            chips.offsetMax = new Vector2(-10f, -66f);
            var grams = partName != null ? partName.weightInGrams : 0f;
            if (several != null) grams = several.Sum(p => p.TryGetComponent(out Parts_List.PartName n) ? n.weightInGrams : 0f);
            var x = 0f;
            var y = 0f;
            void Chip(string text, Color color, string tip) {
                var t = Ui.Text(chips, "Chip", text, 11.5f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
                t.ForceMeshUpdate();
                var w = Mathf.Max(t.GetPreferredValues(text, 999f, 30f).x, text.Length * 7f) + 18f;
                if (x > 0f && x + w > Width - 148f) { x = 0f; y += 24f; }
                Destroy(t.gameObject);
                var chip = Ui.Image(chips, "Chip", color, 9f, true).rectTransform;
                chip.anchorMin = chip.anchorMax = chip.pivot = new Vector2(0f, 1f);
                chip.anchoredPosition = new Vector2(x, -y);
                chip.sizeDelta = new Vector2(w, 20f);
                var label = Ui.Text(chip, "Label", text, 11.5f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
                label.rectTransform.Fill();
                label.raycastTarget = false;
                if (tip != null) Ui.Tip(chip.GetComponent<Image>(), tip);
                x += w + 6f;
            }
            var chipBack = new Color(0f, 0f, 0f, 0.32f);
            var size = box.size == Vector3.zero ? null : Inch.Format(Round(box.size.x)) + " × " + Inch.Format(Round(box.size.z)) + " × " + Inch.Format(Round(box.size.y));
            var list = new List<(string, Color, string)>();
            if (grams > 0f) list.Add(((grams / 453.592f).ToString("0.00") + " lb", chipBack, several != null ? "Weight together" : "Weight"));
            if (several != null) size = null;
            if (size != null) list.Add((size, chipBack, "Size (width × depth × height)"));
            if (several == null && Linkage.IsGrounded(part)) list.Add(("Grounded", new Color(0.85f, 0.27f, 0.25f, 0.9f), "Fixed in place: it doesn't move"));
            if (several == null && part.GetComponent<Screw>() != null && Linkage.IsJoint(part)) list.Add(("Joint", new Color(0.55f, 0.36f, 0.95f, 0.9f), "Parts turn on this screw"));
            if (several == null && skins.Count > 0) list.Add(("Skinned", new Color(0.95f, 0.66f, 0.15f, 0.9f), "Wearing a skin from the Locker"));
            if (several == null && Online.PartCharms.Of(part).Count > 0) list.Add(("Charm", new Color(1f, 0.42f, 0.7f, 0.9f), "A charm hangs from it"));
            foreach (var (text, color, tip) in list) Chip(text, color, tip);

            var close = Ui.Button(card, "Close", "×", () => closedFor = shownPart, false, 14f, 20f);
            close.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.25f);
            ((RectTransform)close.transform).Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-8f, -8f), new Vector2(28f, 28f));
            Ui.Tip(close, "Hide until another part is selected");
        }

        private static string Kind(GameObject part) {
            var id = part.GetComponent<SavedObject>()?.id ?? "";
            var type = id.Split('-')[0];
            return PartsCatalog.Type(type) is { } t ? t.name.Replace("(Clone)", "").Trim() : id;
        }

        private void Tabs(int actions) {
            var bar = Ui.Image(body, "Tabs", new Color(0f, 0f, 0f, 0.3f), 11f).rectTransform;
            bar.Size(-1, 40f);
            var row = Ui.Row(bar, 4f, new RectOffset(4, 4, 4, 4));
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            void One(int index, string label, Sprite icon) {
                var on = Tab == index;
                var b = Ui.Image(bar, label, on ? Theme.Accent : new Color(1f, 1f, 1f, 0f), 8f, true);
                var button = b.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.highlightedColor = on ? new Color(1.1f, 1.1f, 1.1f) : new Color(1f, 1f, 1f, 1f);
                button.colors = colors;
                button.onClick.AddListener(() => { Tab = index; shownVersion = -1; });
                var inner = Ui.Rect("Inner", b.rectTransform).Fill();
                var innerRow = Ui.Row(inner, 7f, null, TextAnchor.MiddleCenter);
                innerRow.childForceExpandWidth = false;
                var glyph = Ui.Image(inner, "Icon", on ? Color.white : Theme.TextDim);
                glyph.sprite = icon;
                glyph.preserveAspect = true;
                glyph.raycastTarget = false;
                glyph.Size(16f, 16f);
                var text = Ui.Text(inner, "Label", label, 14f, on ? Color.white : Theme.TextDim, Theme.Bold, TextAlignmentOptions.Center);
                text.raycastTarget = false;
            }
            One(0, "Style", Icons.Brush());
            One(1, actions > 0 ? "Actions  " + actions : "Actions", Icons.Bolt());
        }

        private static void Section(RectTransform parent, string title, string right = null) {
            var row = Ui.Rect(title, parent);
            row.Size(-1, 20f);
            var t = Ui.Text(row, "Title", title, 11.5f, new Color(1f, 1f, 1f, 0.5f), Theme.Bold);
            t.characterSpacing = 3f;
            t.rectTransform.Fill(4f, 0f, 0f, 0f);
            if (right != null) {
                var r = Ui.Text(row, "Right", right, 11.5f, new Color(1f, 1f, 1f, 0.4f), Theme.Medium, TextAlignmentOptions.MidlineRight);
                r.richText = true;
                r.rectTransform.Fill(0f, 0f, 4f, 0f);
            }
        }

        // ------------------------------------------------------------------ style: colors and skins

        private void Colors(GameObject part, List<Area> areas, List<Online.PartSkins.Slot> slots) {
            if (areas.Count == 0) return;
            var owned = Online.Cosmetics.All.Where(i => Online.Cosmetics.IsSkin(i) && !i.retired && Online.Cosmetics.CountOf(i.id) > 0)   // V2 (build 170): no old plain colors
                .OrderBy(i => Online.Cosmetics.IsColor(i) ? 0 : 1).ThenBy(i => i.rarity).ThenBy(i => i.name).ToList();
            Section(body, "COLORS", owned.Count > 0 ? owned.Count + " skin" + (owned.Count == 1 ? "" : "s") + " owned" : null);
            if (openArea == null || areas.All(a => a.name != openArea)) openArea = areas[0].name;
            var area = areas.First(a => a.name == openArea);

            // each area as a round swatch, the chosen one ringed
            const float cell = 62f;
            var perRow = Mathf.FloorToInt((Width - 20f + 4f) / (cell + 4f));
            var rows = (areas.Count + perRow - 1) / perRow;
            var strip = Ui.Rect("Areas", body);
            strip.Size(-1, rows * 76f + (rows - 1) * 4f);
            var grid = strip.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(cell, 76f);
            grid.spacing = new Vector2(4f, 4f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = perRow;
            foreach (var a in areas) {
                var on = slots.FirstOrDefault(sk => a.slots.Contains(sk.index));
                var skin = on.id != null ? Online.Cosmetics.Find(on.id) : null;
                var chosen = a.name == openArea;
                var holder = Ui.Rect(a.name, strip);
                var ring = Ui.Image(holder, "Ring", chosen ? Color.white : new Color(1f, 1f, 1f, 0.12f), 27f, true);
                ring.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(54f, 54f));
                var swatch = Swatch(ring.rectTransform, skin != null ? skin : null, a.color, 46f);
                swatch.raycastTarget = false;
                if (skin != null && !Online.Cosmetics.IsPlainColor(skin) && swatch.transform.Find("Pattern") is Transform pattern) {
                    var raw = pattern.GetComponent<RawImage>();   // the part wearing it, zoomed in (V2 build 151)
                    var areaSlots = a.slots.ToList();
                    var areaSkin = skin;
                    var zoom = Mathf.Min(0.4f, ZoomFor(part));   // V2 (build 170): long parts zoomed further
                    raw.uvRect = new Rect(0.5f - zoom / 2f, 0.5f - zoom / 2f, zoom, zoom);
                    var size = ZoomFor(part) < 0.5f ? 256 : 128;
                    pending.Add((raw, () => Portrait(part, areaSlots, areaSkin, false, size)));
                }
                var label = Ui.Text(holder, "Name", a.name, 11f, chosen ? Color.white : Theme.TextDim, chosen ? Theme.Bold : Theme.Medium, TextAlignmentOptions.Top);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.Fit(0.75f);   // V2 (build 181): "Black Plastic" shrinks rather than "…"
                label.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(cell + 8f, 16f));
                var b = ring.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.ColorTint;
                var colors = b.colors;
                colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
                b.colors = colors;
                var name = a.name;
                b.onClick.AddListener(() => { openArea = name; shownVersion = -1; });
                Ui.Tip(ring, a.name, null, skin != null ? "Wearing " + skin.name : "Its own color");
            }
            Palette(part, area, areas, slots, owned);
        }

        // A round swatch of a color, or a skin's picture clipped round.
        private static Image Swatch(RectTransform parent, Online.Cosmetics.Item skin, Color original, float size) {
            var shown = skin != null ? skin.color : original;
            var swatch = Ui.Image(parent, "Swatch", new Color(shown.r, shown.g, shown.b, 1f), size / 2f);
            swatch.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            if (skin != null && !Online.Cosmetics.IsPlainColor(skin)) {
                swatch.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var pic = Ui.Rect("Pattern", swatch.rectTransform).Fill().gameObject.AddComponent<RawImage>();
                pic.texture = Online.OnlineScreen.Icon(skin);
                pic.uvRect = new Rect(0.15f, 0.15f, 0.7f, 0.7f);
                pic.raycastTarget = false;
            }
            var shine = Ui.Image(swatch.rectTransform, "Shine", new Color(1f, 1f, 1f, 0.14f), size / 2f);
            shine.rectTransform.anchorMin = new Vector2(0.18f, 0.5f);
            shine.rectTransform.anchorMax = new Vector2(0.82f, 0.95f);
            shine.rectTransform.offsetMin = shine.rectTransform.offsetMax = Vector2.zero;
            shine.raycastTarget = false;
            return swatch;
        }

        private static bool allAreas;

        // The skins the player has, for the chosen area (or all of the part's areas): Original first, then colors, then
        // patterns; each tile shows how many are left (one copy per part).
        private void Palette(GameObject part, Area area, List<Area> areas, List<Online.PartSkins.Slot> slots, List<Online.Cosmetics.Item> owned) {
            var tray = Ui.Image(body, "Palette", new Color(0f, 0f, 0f, 0.28f), 12f).rectTransform;
            var column = Ui.Column(tray, 8f, new RectOffset(10, 10, 10, 10));
            column.childForceExpandHeight = false;
            tray.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var targets = allAreas ? areas.SelectMany(a => a.slots).ToList() : area.slots;
            var onId = slots.FirstOrDefault(sk => area.slots.Contains(sk.index)).id;

            if (owned.Count == 0) {
                var none = Ui.Text(tray, "None", "<b>No skins yet.</b> Colors and patterns come from cases in the Locker's Shop: a Color case gives lots of plain colors at a time.", 13f, Theme.TextDim);
                none.richText = true;
                none.textWrappingMode = TextWrappingModes.Normal;
                none.Size(-1, 52f);
                Chunky.Make(tray, "Shop", "Get colors in the Shop", () => Online.OnlineWindow.OpenPage(Online.OnlineScreen.Page.Locker), Chunky.Gold, 15f, 42f, 10f, new Color(0.2f, 0.13f, 0.02f)).Size(-1, 42f);
                return;
            }

            // header: for which area, and This area / All areas
            var head = Ui.Rect("Head", tray);
            head.Size(-1, 26f);
            var title = Ui.Text(head, "For", allAreas ? "Whole part" : area.name, 13f, Color.white, Theme.Bold);
            title.rectTransform.Fill(2f, 0f, 150f, 0f);
            if (areas.Count > 1) {
                var pills = Ui.Image(head, "Which", new Color(0f, 0f, 0f, 0.3f), 9f).rectTransform;
                pills.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(146f, 26f));
                var pillRow = Ui.Row(pills, 2f, new RectOffset(2, 2, 2, 2));
                pillRow.childForceExpandWidth = pillRow.childForceExpandHeight = true;
                Pill(pills, "This area", !allAreas, () => { allAreas = false; shownVersion = -1; });
                Pill(pills, "All " + areas.Count, allAreas, () => { allAreas = true; shownVersion = -1; });
            }

            // the tiles scroll past two and a half rows
            const float tile = 58f;
            var perRow = Mathf.Max(1, Mathf.FloorToInt((Width - 20f - 20f + 6f) / (tile + 6f)));
            var count = owned.Count + 1;
            var rows = (count + perRow - 1) / perRow;
            var gridHeight = rows * tile + (rows - 1) * 6f;
            var view = Ui.Rect("Grid View", tray);
            view.Size(-1, Mathf.Min(gridHeight, 2.5f * (tile + 6f)));
            view.gameObject.AddComponent<RectMask2D>();
            var grid = Ui.Rect("Grid", view);
            grid.anchorMin = new Vector2(0f, 1f);
            grid.anchorMax = new Vector2(1f, 1f);
            grid.pivot = new Vector2(0.5f, 1f);
            grid.sizeDelta = new Vector2(0f, gridHeight);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.CatchScroll();   // V2 (build 183): the wheel reaches it
            scroll.content = grid;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            view.gameObject.GetOrAdd<Image>().color = new Color(0f, 0f, 0f, 0f);   // (build 187: CatchScroll may have added it: a second threw)
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(tile, tile);
            layout.spacing = new Vector2(6f, 6f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = perRow;

            var wears = slots.Select(sk => sk.id).ToHashSet();
            // Original: takes the skin off. Every tile is a render of this part wearing it (V2 build 151: the owner wanted
            // to see exactly how it looks on the part, not an icon), made a few a frame.
            {
                var chosen = onId == null && !(allAreas && wears.Count > 0);
                var back = SkinTile(grid, "Original", chosen, new Color(1f, 1f, 1f, 0.5f), true);
                Preview(back.rectTransform, part, targets, null, area.color, true);
                var label = Ui.Text(back.rectTransform, "Label", "Original", 9.5f, Color.white, Theme.Bold, TextAlignmentOptions.Bottom);
                label.rectTransform.Fill(0, 0, 0, 2);
                // V2 (build 159): no outline: TMP's outline threw (no material yet on a text just made under the
                // panel) and every skin tile after it was never made. A dark strip under the word instead.
                var strip = Ui.Image(back.rectTransform, "Shade", new Color(0f, 0f, 0f, 0.55f), 0f);
                strip.raycastTarget = false;
                strip.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(52f, 13f));
                label.transform.SetAsLastSibling();
                back.GetComponent<Button>().onClick.AddListener(() => { Online.PartSkins.Remove(part, targets); shownVersion = -1; });
                Ui.Tip(back, "Original", null, allAreas ? "Take every skin off this part" : "Its own color: takes the skin off");
            }
            foreach (var item in owned) {
                var left = Online.PartSkins.Left(item.id);
                var usable = left > 0 || wears.Contains(item.id);
                var rarity = Online.Cosmetics.RarityColor(item.rarity);
                var back = SkinTile(grid, item.id, item.id == onId, rarity, usable);
                var pic = Preview(back.rectTransform, part, targets, item, item.color, false);
                if (!usable) pic.color = new Color(1f, 1f, 1f, 0.3f);
                var badge = Ui.Image(back.rectTransform, "Count", new Color(0f, 0f, 0f, 0.7f), 7f);
                badge.rectTransform.Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-2f, 2f), new Vector2(22f, 14f));
                badge.raycastTarget = false;
                var n = Ui.Text(badge.rectTransform, "N", "×" + Mathf.Max(0, left), 9.5f, usable ? Color.white : Theme.TextFaint, Theme.Bold, TextAlignmentOptions.Center);
                n.rectTransform.Fill();
                var b = back.GetComponent<Button>();
                b.interactable = usable;
                var chosenItem = item;
                b.onClick.AddListener(() => { Online.PartSkins.Apply(part, targets, chosenItem); shownVersion = -1; });
                Ui.Tip(back, item.name, null, item.rarity + (Online.Cosmetics.IsColor(item) ? " color" : " skin") + " · " + Mathf.Max(0, left) + " left of " + Online.Cosmetics.CountOf(item.id));
            }
        }

        private readonly List<(RawImage image, System.Func<Texture2D> make)> pending = new();

        // How much of the render a tile shows: the part's second size over its longest (a square part: most of it).
        private static float ZoomFor(GameObject part) {
            var renderer = part != null ? part.GetComponent<MeshFilter>() : null;
            if (renderer == null || renderer.sharedMesh == null) return 0.76f;
            var size = Vector3.Scale(renderer.sharedMesh.bounds.size, part.transform.lossyScale);
            var sides = new[] { Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z) }.OrderByDescending(v => v).ToArray();
            if (sides[0] <= 0f) return 0.76f;
            return Mathf.Clamp(sides[1] / sides[0] * 1.8f, 0.16f, 0.76f);
        }

        // A tile's picture: the part as it would look with the skin on those areas (a flat color until it's rendered).
        private RawImage Preview(RectTransform parent, GameObject part, List<int> targets, Online.Cosmetics.Item item, Color color, bool original) {
            var pic = Ui.Rect("Picture", parent).Fill(2, 2, 2, 2).gameObject.AddComponent<RawImage>();
            pic.raycastTarget = false;
            // V2 (build 170): a long thin part (a C-channel) is a line across the whole render: zoom into its middle.
            var zoom = ZoomFor(part);
            pic.uvRect = new Rect(0.5f - zoom / 2f, 0.5f - zoom / 2f, zoom, zoom);
            var slotsCopy = targets.ToList();
            var size = zoom < 0.5f ? 256 : 128;
            System.Func<Texture2D> make = () => Portrait(part, slotsCopy, item, original, size);
            var key = PortraitKey(part, slotsCopy, item, original);
            if (key != null && portraits.TryGetValue(key, out var ready) && ready != null) pic.texture = ready;
            else {
                pic.texture = Texture2D.whiteTexture;
                pic.color = new Color(color.r, color.g, color.b, 0.0f);
                pending.Add((pic, make));
            }
            return pic;
        }

        private void LateUpdate() {
            if (pending.Count == 0) return;
            var start = Time.realtimeSinceStartup;
            while (pending.Count > 0 && Time.realtimeSinceStartup - start < 0.012f) {
                var (image, make) = pending[0];
                pending.RemoveAt(0);
                if (image == null) continue;
                var texture = make();
                if (texture == null) continue;
                image.texture = texture;
                image.color = new Color(1f, 1f, 1f, image.transform.parent.GetComponent<Button>()?.interactable == false ? 0.3f : 1f);
            }
        }

        private static Image SkinTile(RectTransform grid, string name, bool chosen, Color rarity, bool usable) {
            var back = Ui.Image(grid, name, chosen ? new Color(0.157f, 0.522f, 0.957f, 0.45f) : new Color(1f, 1f, 1f, 0.05f), 10f, true);
            var edge = back.gameObject.AddComponent<Outline>();
            edge.effectColor = chosen ? new Color(0.5f, 0.75f, 1f, 1f) : new Color(rarity.r, rarity.g, rarity.b, usable ? 0.55f : 0.15f);
            edge.effectDistance = new Vector2(1.5f, -1.5f);
            var b = back.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.ColorTint;
            var colors = b.colors;
            colors.highlightedColor = new Color(1.6f, 1.6f, 1.6f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.6f);
            b.colors = colors;
            return back;
        }

        private static void Pill(RectTransform parent, string label, bool on, System.Action click) {
            var b = Ui.Image(parent, label, on ? Theme.Accent : new Color(1f, 1f, 1f, 0f), 7f, true);
            var button = b.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => click());
            var t = Ui.Text(b.rectTransform, "Label", label, 11.5f, on ? Color.white : Theme.TextDim, Theme.Bold, TextAlignmentOptions.Center);
            t.rectTransform.Fill();
            t.raycastTarget = false;
        }

        // ------------------------------------------------------------------ actions

        private static bool moreOpen;

        // Words that make an action a "more" one (folded away), unless the part has few actions.
        private static readonly string[] Secondary = { "mirror", "save group", "ground", "unground", "run in reverse" };

        // V2 (build 151): fewer buttons (the owner: a motor had too many): the cartridges are one button that steps
        // red > green > blue, at most four big buttons, the rest under More.
        private void Actions(List<(string label, System.Action action)> options) {
            if (options.Count == 0) {
                var none = Ui.Text(body, "None", "Nothing to do with this part here.", 13f, Theme.TextDim, null, TextAlignmentOptions.Center);
                none.Size(-1, 40f);
                return;
            }
            var list = options.Where(o => !o.label.Contains("cartridge (") && !o.label.EndsWith("when stopped")).ToList();
            var motor = shownPart != null ? shownPart.GetComponent<MotorDrive>() : null;
            if (motor != null && motor.HasCartridge) {
                var rpm = motor.Rpm;
                var next = MotorDrive.Cartridges[(System.Array.IndexOf(MotorDrive.Cartridges, rpm) + 1) % MotorDrive.Cartridges.Length];
                var name = MotorDrive.CartridgeName(rpm);
                var m = motor;
                list.Insert(Mathf.Min(1, list.Count), (char.ToUpperInvariant(name[0]) + name.Substring(1) + " · " + rpm + " rpm cartridge", () => m.SetCartridge(next)));
            }
            // V2 (build 189): the stopping mode the same way, one button that steps Brake > Hold > Coast
            if (motor != null) {
                var part = motor.gameObject;
                var now = Controls.Stopping(part);
                var nextMode = now == "Brake" ? "Hold" : now == "Hold" ? "Coast" : "Brake";
                list.Insert(Mathf.Min(2, list.Count), ("When stopped: " + now, () => Controls.SetStopping(part, nextMode)));
            }
            var primary = new List<(string label, System.Action action)>();
            var more = new List<(string label, System.Action action)>();
            foreach (var o in list) {
                var l = o.label.ToLowerInvariant();
                var low = list.Count > 4 && Secondary.Any(w => l.StartsWith(w));
                if (low || primary.Count >= 4) more.Add(o);
                else primary.Add(o);
            }
            if (primary.Count == 0 && more.Count > 0) { primary.AddRange(more); more.Clear(); }

            var grid = Ui.Rect("Actions", body);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            const float h = 54f;
            layout.cellSize = new Vector2((Width - 20f - 8f) / 2f, h);
            layout.spacing = new Vector2(8f, 8f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;
            var rows = (primary.Count + 1) / 2;
            grid.Size(-1, rows * h + (rows - 1) * 8f);
            foreach (var (label, action) in primary) {
                var act = action;
                var (accent, icon) = Icons.For(label);
                var b = Chunky.Nav(grid, Shorten(label), false, () => { act(); shownVersion = -1; }, accent, icon, h);
                var face = (RectTransform)b.transform.Find("Face");
                var text = face.Find("Label").GetComponent<TextMeshProUGUI>();
                text.fontSize = 14f;
                text.textWrappingMode = TextWrappingModes.Normal;
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.lineSpacing = -8f;
                text.rectTransform.Fill(50f, 0f, 8f, 0f);
                var tileRect = (RectTransform)face.Find("Tile");
                tileRect.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(34f, 34f));
                if (tileRect.Find("Icon") is RectTransform glyph) glyph.Fill(7f, 7f, 7f, 7f);
                var stopTip = label.StartsWith("When stopped: ");
                Ui.Tip(b, label.EndsWith("rpm cartridge") ? "Cartridge" : stopTip ? "When stopped" : label, null,
                    label.EndsWith("rpm cartridge") ? "Click for the next one: red 100 rpm > green 200 rpm > blue 600 rpm"
                    : stopTip ? "What the motor does when it isn't driven. Click for the next one: Brake (stops), Hold (keeps its position: arms and lifts stay up), Coast (spins down freely)" : null);
                if (face.Find("Shine") is Transform shine) Destroy(shine.gameObject);
            }
            if (more.Count == 0) return;

            // More: a quiet row that opens a list of small one-line buttons
            var toggle = Ui.Image(body, "More", new Color(1f, 1f, 1f, moreOpen ? 0.07f : 0.04f), 9f, true);
            toggle.Size(-1, 32f);
            var tb = toggle.gameObject.AddComponent<Button>();
            tb.onClick.AddListener(() => { moreOpen = !moreOpen; shownVersion = -1; });
            var tt = Ui.Text(toggle.rectTransform, "Label", (moreOpen ? "Less" : "More…") + "   <color=#8A93A6>" + string.Join(" · ", more.Select(o => Shorten(o.label))) + "</color>", 12.5f, Theme.Text, Theme.Bold);
            tt.richText = true;
            tt.textWrappingMode = TextWrappingModes.NoWrap;
            tt.overflowMode = TextOverflowModes.Ellipsis;
            tt.rectTransform.Fill(12f, 0f, 12f, 0f);
            tt.raycastTarget = false;
            if (!moreOpen) return;
            var small = Ui.Rect("More list", body);
            var sl = small.gameObject.AddComponent<GridLayoutGroup>();
            sl.cellSize = new Vector2((Width - 20f - 8f) / 2f, 34f);
            sl.spacing = new Vector2(8f, 6f);
            sl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            sl.constraintCount = 2;
            var smallRows = (more.Count + 1) / 2;
            small.Size(-1, smallRows * 34f + (smallRows - 1) * 6f);
            foreach (var (label, action) in more) {
                var act = action;
                var (accent, icon) = Icons.For(label);
                var row = Ui.Image(small, label, new Color(0.12f, 0.13f, 0.17f, 0.95f), 8f, true);
                var button = row.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.highlightedColor = new Color(1.5f, 1.5f, 1.5f);
                button.colors = colors;
                button.onClick.AddListener(() => { act(); shownVersion = -1; });
                var glyph = Ui.Image(row.rectTransform, "Icon", accent);
                glyph.sprite = icon;
                glyph.preserveAspect = true;
                glyph.raycastTarget = false;
                glyph.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(16f, 16f));
                var t = Ui.Text(row.rectTransform, "Label", Shorten(label), 12.5f, Theme.Text, Theme.Medium);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.overflowMode = TextOverflowModes.Ellipsis;
                t.rectTransform.Fill(34f, 0f, 8f, 0f);
                t.raycastTarget = false;
                Ui.Tip(row, label);
            }
        }

        private static string Shorten(string label) {
            if (label.EndsWith(" rpm cartridge")) return label.Substring(0, label.Length - " cartridge".Length);
            var shortLabel = label.TrimEnd('…');
            var paren = shortLabel.IndexOf(" (");
            if (paren > 0) shortLabel = shortLabel.Substring(0, paren);
            return shortLabel.Length > 0 ? char.ToUpperInvariant(shortLabel[0]) + shortLabel.Substring(1) : shortLabel;
        }

        // ------------------------------------------------------------------ the part's picture

        private static readonly Dictionary<string, Texture2D> portraits = new();

        private static List<MeshRenderer> PortraitRenderers(GameObject part) =>
            part.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy
                && r.gameObject.layer != 11 && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null).ToList();

        private static string PortraitKey(GameObject part, List<int> slots, Online.Cosmetics.Item item, bool original) {
            var renderers = PortraitRenderers(part);
            if (renderers.Count == 0) return null;
            return part.GetInstanceID() + "|" + string.Join(",", renderers.SelectMany(r => r.sharedMaterials).Select(m => m != null ? m.GetInstanceID() : 0))
                   + "|" + string.Join(",", renderers.Select(r => r.GetComponent<MeshFilter>().sharedMesh.GetInstanceID()))
                   + (slots != null ? "|" + string.Join(",", slots) + "|" + (original ? "orig" : item?.id) : "");
        }

        // A render of the part as it is now (its skins and colors), in its own frame, as the parts list pictures it; with
        // slots, those areas of its own renderer wear the item (or their own material back, `original`).
        private static Texture2D Portrait(GameObject part, List<int> slots = null, Online.Cosmetics.Item item = null, bool original = false, int size = 256) {
            if (part == null) return null;
            var renderers = PortraitRenderers(part);
            if (renderers.Count == 0) return null;
            var key = PortraitKey(part, slots, item, original);
            if (portraits.TryGetValue(key, out var cached) && cached != null) return cached;
            if (portraits.Count > 120) {
                foreach (var t in portraits.Values) if (t != null) Destroy(t);
                portraits.Clear();
            }
            var made = new List<Material>();
            var stage = new GameObject("Portrait Stage");
            stage.transform.position = new Vector3(0f, -40000f, 0f);
            var inverse = Quaternion.Inverse(part.transform.rotation);
            var own = part.GetComponent<Renderer>();
            foreach (var r in renderers) {
                var copy = new GameObject("Copy") { layer = Custom.Thumbnails.PictureLayer };
                copy.transform.SetParent(stage.transform, false);
                copy.transform.localPosition = inverse * (r.transform.position - part.transform.position);
                copy.transform.localRotation = inverse * r.transform.rotation;
                copy.transform.localScale = r.transform.lossyScale;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                copy.AddComponent<MeshFilter>().sharedMesh = mesh;
                var materials = r.sharedMaterials.ToArray();
                if (slots != null && r == own)
                    foreach (var i in slots) {
                        if (i >= materials.Length) continue;
                        var source = Online.PartSkins.OriginalOf(r, i) ?? materials[i];
                        if (original) { materials[i] = source; continue; }
                        if (item == null) continue;
                        var m = Online.PartSkins.MaterialFor(item, source, mesh, r.transform.lossyScale);
                        if (m == null) continue;
                        made.Add(m);
                        materials[i] = m;
                    }
                copy.AddComponent<MeshRenderer>().sharedMaterials = materials;
            }
            Texture2D texture = null;
            try { texture = Custom.Thumbnails.RenderView(stage, Quaternion.Euler(28f, -35f, 0f), "Part portrait", size); }
            finally {
                DestroyImmediate(stage);
                foreach (var m in made) Destroy(m);
            }
            portraits[key] = texture;
            return texture;
        }

        private static Texture2D softCircle;

        private static Texture2D SoftCircle() {
            if (softCircle != null) return softCircle;
            const int size = 64;
            softCircle = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Soft circle" };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++) {
                    var d = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude / (size / 2f);
                    var a = Mathf.Clamp01(1f - d);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            softCircle.SetPixels32(pixels);
            softCircle.Apply();
            return softCircle;
        }

        private class Area {
            public string name;
            public Color color;
            public List<int> slots = new();
        }

        // The part's materials, same ones together (a VEX part often repeats one material on several sub-meshes).
        private static List<Area> Areas(Renderer renderer) {
            var list = new List<Area>();
            if (renderer == null) return list;
            var materials = renderer.sharedMaterials;
            for (var i = 0; i < materials.Length; i++) {
                var m = Online.PartSkins.OriginalOf(renderer, i) ?? materials[i];
                if (m == null) continue;
                var label = AreaName(m);
                var same = list.FirstOrDefault(a => a.name == label && (a.color - m.color).maxColorComponent < 0.01f && (m.color - a.color).maxColorComponent < 0.01f);
                if (same == null) list.Add(same = new Area { name = label, color = m.color });
                same.slots.Add(i);
            }
            return list;
        }

        private static string AreaName(Material m) {
            var n = m.name.Replace(" (Instance)", "").Replace("Instance", "").Trim();
            if (n.StartsWith("Field ")) n = n.Substring(6);
            if (string.IsNullOrEmpty(n) || n.StartsWith("Hat") || n.StartsWith("Default") || n.StartsWith("Skin ")) n = "Body";
            return n;
        }

        private string openArea;

        private bool charmTray;
        private Online.Cosmetics.Item lastPlacing;

        /// <summary>V2 (build 166): "left/owned" in a small pill at a tile's top right.</summary>
        /// <summary>V2 (build 182): a stat tracker's number along the bottom of its tile, in the counter's orange.</summary>
        public static void TrackerStrip(RectTransform tile, Online.Cosmetics.Tracker tracker) {
            var strip = Ui.Image(tile, "Tracker", new Color(0.12f, 0.07f, 0.02f, 0.92f), 6f);
            strip.raycastTarget = false;
            strip.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 3f), new Vector2(52f, 15f));
            var t = Ui.Text(strip.rectTransform, "Text", Online.StatTrackers.Digits(Online.StatTrackers.Value(tracker.id)), 10f, new Color(1f, 0.62f, 0.18f), Theme.Bold, TextAlignmentOptions.Center).Fit(0.7f);
            t.rectTransform.Fill(2, 0, 2, 0);
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        public static void CountBadge(RectTransform tile, int left, int owned) {
            var pill = Ui.Image(tile, "Count", left > 0 ? new Color(0.1f, 0.1f, 0.12f, 0.9f) : new Color(0.45f, 0.1f, 0.12f, 0.9f), 7f);
            pill.raycastTarget = false;
            pill.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-2f, -2f), new Vector2(30f, 15f));
            var t = Ui.Text(pill.rectTransform, "Text", left + "/" + owned, 10f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
            t.rectTransform.Fill();
            t.raycastTarget = false;
        }

        // V2 (build 150): the charms hanging from this part as tiles (× takes one off) and a + tile: the charms the
        // player has, then a click on the robot where it should hang (Online/PartCharms; also from the parts list).
        private void Charms(GameObject part) {
            var used = Online.PartCharms.Used();
            Section(body, "CHARMS", used + " of " + Online.PartCharms.MaxPerBuild + " on this robot");
            var spots = Online.PartCharms.Of(part);
            // V2 (build 166): charms this player doesn't own don't show (the build came from someone else): dimmed here
            var saved = part.GetComponent<SavedObject>();
            bool[] mask = null;
            if (saved != null) Online.PartCharms.Allowance().TryGetValue(saved, out mask);
            const float tile = 58f;
            var strip = Ui.Rect("Hung", body);
            strip.Size(-1, tile);
            var row = Ui.Row(strip, 6f);
            row.childControlWidth = row.childControlHeight = false;
            for (var i = 0; i < spots.Count; i++) {
                var item = Online.Cosmetics.Find(spots[i].id);
                if (item == null) continue;
                var rarity = Online.Cosmetics.RarityColor(item.rarity);
                var back = Ui.Image(strip, item.id, new Color(rarity.r * 0.25f, rarity.g * 0.25f, rarity.b * 0.25f, 1f), 12f, true);
                back.rectTransform.sizeDelta = new Vector2(tile, tile);
                var edge = back.gameObject.AddComponent<Outline>();
                edge.effectColor = new Color(rarity.r, rarity.g, rarity.b, 0.8f);
                edge.effectDistance = new Vector2(1.5f, -1.5f);
                var pic = Ui.Rect("Picture", back.rectTransform).Fill(4, 4, 4, 4).gameObject.AddComponent<RawImage>();
                pic.texture = Online.OnlineScreen.Icon(item);
                pic.raycastTarget = false;
                var hidden = mask != null && i < mask.Length && !mask[i];
                if (hidden) pic.color = new Color(1f, 1f, 1f, 0.3f);
                var tracker = !hidden && spots[i].tracker != null ? Online.Cosmetics.FindTracker(spots[i].tracker) : null;
                if (tracker != null) TrackerStrip(back.rectTransform, tracker);   // V2 (build 182)
                Ui.Tip(back, item.name + (tracker != null ? " · stat tracker" : ""), null,
                       hidden ? "You don't have this charm, so it doesn't show for you · × takes it off"
                              : tracker != null ? Online.Cosmetics.StatName(tracker.stat) + ": " + Online.StatTrackers.Digits(Online.StatTrackers.Value(tracker.id)) + " · × takes it off"
                                                : item.rarity + " charm · × takes it off");
                var index = i;
                var x = Ui.Button(back.rectTransform, "Off", "×", () => { Online.PartCharms.TakeOff(part, index); shownVersion = -1; }, false, 9f, 13f);
                x.GetComponent<Image>().color = new Color(0.85f, 0.25f, 0.25f, 1f);
                ((RectTransform)x.transform).Place(new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-6f, -6f), new Vector2(18f, 18f));
                Ui.Tip(x, "Take the " + item.name + " off");
            }
            var placing = Online.PartCharms.Placing;
            if (placing == null && used < Online.PartCharms.MaxPerBuild) {
                var add = Ui.Image(strip, "Add", charmTray ? new Color(1f, 0.42f, 0.7f, 0.35f) : new Color(1f, 1f, 1f, 0.05f), 12f, true);
                add.rectTransform.sizeDelta = new Vector2(tile, tile);
                var dash = add.gameObject.AddComponent<Outline>();
                dash.effectColor = new Color(1f, 0.42f, 0.7f, 0.7f);
                dash.effectDistance = new Vector2(1.5f, -1.5f);
                var plus = Ui.Text(add.rectTransform, "Plus", charmTray ? "–" : "+", 28f, new Color(1f, 0.6f, 0.82f), Theme.Bold, TextAlignmentOptions.Center);
                plus.rectTransform.Fill(0, 0, 0, 4);
                plus.raycastTarget = false;
                var b = add.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() => { charmTray = !charmTray; shownVersion = -1; });
                Ui.Tip(add, charmTray ? "Close" : "Hang a charm", null, "Pick one of your charms, then click the robot where it should hang");
            }
            if (spots.Count == 0 && placing == null && !charmTray) {
                var hint = Ui.Text(strip, "Hint", used < Online.PartCharms.MaxPerBuild ? "Hang a little something from this part." : "This robot already carries 3 charms.", 12f, Theme.TextDim);
                hint.textWrappingMode = TextWrappingModes.Normal;
                hint.rectTransform.sizeDelta = new Vector2(Width - 20f - tile - 12f, tile);
                hint.alignment = TextAlignmentOptions.MidlineLeft;
            }
            if (placing != null) {
                var note = Ui.Image(body, "Placing", new Color(1f, 0.42f, 0.7f, 0.18f), 10f).rectTransform;
                note.Size(-1, 44f);
                var t = Ui.Text(note, "Text", "<b>Click the robot</b> where the " + placing.name + " should hang", 13f, Color.white, Theme.Medium);
                t.richText = true;
                t.textWrappingMode = TextWrappingModes.Normal;
                t.rectTransform.Fill(12f, 0f, 96f, 0f);
                var cancel = Ui.Button(note, "Cancel", "Cancel", () => { Online.PartCharms.StopPlacing(); shownVersion = -1; }, false, 8f, 13f);
                ((RectTransform)cancel.transform).Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(80f, 30f));
                return;
            }
            if (!charmTray) return;
            // V2 (build 182): plain copies, then each stat tracker copy as a tile of its own
            var owned = Online.Cosmetics.Of(Online.Cosmetics.Kind.Charm)
                              .Where(i => Online.Cosmetics.CountOf(i.id) - Online.Cosmetics.TrackersOf(i.id).Count() > 0).OrderByDescending(i => i.rarity)
                              .Select(i => (item: i, tracker: (Online.Cosmetics.Tracker)null))
                              .Concat(Online.Cosmetics.Trackers.Where(t => Online.Cosmetics.Find(t.charm) != null).Select(t => (item: Online.Cosmetics.Find(t.charm), tracker: t)))
                              .ToList();
            var tray = Ui.Image(body, "Charms", new Color(0f, 0f, 0f, 0.28f), 12f).rectTransform;
            if (owned.Count == 0) {
                var column = Ui.Column(tray, 8f, new RectOffset(10, 10, 10, 10));
                column.childForceExpandHeight = false;
                tray.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var none = Ui.Text(tray, "None", "<b>No charms yet.</b> Open a Charm case in the Locker's Shop (tiered cases and crates can give one too).", 13f, Theme.TextDim);
                none.richText = true;
                none.textWrappingMode = TextWrappingModes.Normal;
                none.Size(-1, 52f);
                Chunky.Make(tray, "Shop", "Get charms in the Shop", () => Online.OnlineWindow.OpenPage(Online.OnlineScreen.Page.Locker), new Color(1f, 0.42f, 0.7f), 15f, 42f, 10f).Size(-1, 42f);
                return;
            }
            const float cell = 58f;
            var perRow = Mathf.Max(1, Mathf.FloorToInt((Width - 20f - 20f + 6f) / (cell + 6f)));
            var rows = (owned.Count + perRow - 1) / perRow;
            tray.Size(-1, rows * (cell + 16f) + (rows - 1) * 6f + 20f);
            var grid = tray.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(10, 10, 10, 10);
            grid.cellSize = new Vector2(cell, cell + 16f);
            grid.spacing = new Vector2(6f, 6f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = perRow;
            foreach (var (item, tracker) in owned) {
                var refusal = Online.PartCharms.Refusal(item, tracker?.id);
                var rarity = Online.Cosmetics.RarityColor(item.rarity);
                var cellRect = Ui.Rect(item.id, tray);
                var back = Ui.Image(cellRect, "Tile", new Color(rarity.r * 0.22f, rarity.g * 0.22f, rarity.b * 0.22f, 1f), 12f, true);
                back.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(cell, cell));
                var edge = back.gameObject.AddComponent<Outline>();
                edge.effectColor = new Color(rarity.r, rarity.g, rarity.b, refusal == null ? 0.8f : 0.25f);
                edge.effectDistance = new Vector2(1.5f, -1.5f);
                var pic = Ui.Rect("Picture", back.rectTransform).Fill(4, 4, 4, 4).gameObject.AddComponent<RawImage>();
                pic.texture = Online.OnlineScreen.Icon(item);
                pic.raycastTarget = false;
                if (refusal != null) pic.color = new Color(1f, 1f, 1f, 0.35f);
                if (tracker != null) TrackerStrip(back.rectTransform, tracker);
                else if (Online.Cosmetics.TrackersOf(item.id).Any())
                    CountBadge(back.rectTransform, Online.PartCharms.PlainLeft(item.id), Online.Cosmetics.CountOf(item.id) - Online.Cosmetics.TrackersOf(item.id).Count());
                else CountBadge(back.rectTransform, Online.PartCharms.Left(item.id), Online.Cosmetics.CountOf(item.id));
                var label = Ui.Text(cellRect, "Name", item.name, 10.5f, refusal == null ? Theme.TextDim : Theme.TextFaint, Theme.Medium, TextAlignmentOptions.Top);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(cell + 4f, 15f));
                var b = back.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.ColorTint;
                var colors = b.colors;
                colors.highlightedColor = new Color(1.6f, 1.6f, 1.6f, 1f);
                b.colors = colors;
                var chosen = item;
                var chosenTracker = tracker?.id;
                b.onClick.AddListener(() => { charmTray = false; Online.PartCharms.BeginPlacing(chosen, chosenTracker); shownVersion = -1; });
                Ui.Tip(back, item.name + (tracker != null ? " · stat tracker" : ""), null,
                       refusal ?? (tracker != null ? "Counts " + Online.Cosmetics.StatName(tracker.stat).ToLowerInvariant() + " while it hangs on your robot · click, then click where it hangs"
                                                   : item.rarity + " charm · click, then click the robot where it hangs"));
            }
        }

        // ------------------------------------------------------------------ action icons

        private static class Icons {
            private static readonly Dictionary<string, Sprite> made = new();

            private static Sprite Make(string name, System.Func<Vector2, float> inside) =>
                made.TryGetValue(name, out var s) && s != null ? s : made[name] = LaunchRestyle.Glyph(name + " icon", inside);

            private static float Box(Vector2 p, float cx, float cy, float hx, float hy) => Mathf.Min(hx - Mathf.Abs(p.x - cx), hy - Mathf.Abs(p.y - cy));
            private static float Circle(Vector2 p, float cx, float cy, float r) => r - (p - new Vector2(cx, cy)).magnitude;
            private static float Ring(Vector2 p, float cx, float cy, float r, float w) => w - Mathf.Abs((p - new Vector2(cx, cy)).magnitude - r);
            private static float Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c) {
                var sign = Mathf.Sign((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x));
                float E(Vector2 u, Vector2 v) {
                    var d = (v - u).normalized;
                    return Vector2.Dot(p - u, new Vector2(-d.y, d.x)) * sign;
                }
                return Mathf.Min(E(a, b), Mathf.Min(E(b, c), E(c, a)));
            }
            private static float Max(params float[] v) => v.Max();

            public static Sprite Play() => Make("Play", p => Tri(p, new(22, 12), new(52, 32), new(22, 52)));
            public static Sprite Reverse() => Make("Reverse", p => Tri(p, new(42, 12), new(12, 32), new(42, 52)));
            public static Sprite Stop() => Make("Stop", p => Box(p, 32, 32, 16, 16));
            public static Sprite Info() => Make("Info", p => Max(Ring(p, 32, 32, 24, 4f), Box(p, 32, 26, 3.5f, 10f), Circle(p, 32, 43, 4.5f)));
            public static Sprite Lift() => Make("Lift", p => Max(Tri(p, new(32, 56), new(12, 34), new(52, 34)), Box(p, 32, 20, 7f, 15f)));
            public static Sprite Ground() => Make("Ground", p => Max(Box(p, 32, 48, 4f, 10f), Box(p, 32, 35, 20f, 3.5f), Box(p, 32, 25, 13f, 3.5f), Box(p, 32, 15, 6f, 3.5f)));
            public static Sprite Joint() => Make("Joint", p => Max(Ring(p, 32, 32, 18f, 4.5f), Circle(p, 32, 32, 6.5f)));
            public static Sprite Screw() => Make("Screw", p => Mathf.Min(Circle(p, 32, 32, 20f), -Box(p, 32, 32, 13f, 3.5f)));
            public static Sprite Mirror() => Make("Mirror", p => Max(Box(p, 32, 32, 2f, 25f), Tri(p, new(26, 14), new(26, 50), new(7, 32)), Tri(p, new(38, 14), new(57, 32), new(38, 50))));
            public static Sprite Chain() => Make("Chain", p => Max(Ring(p, 22, 32, 12f, 4f), Ring(p, 42, 32, 12f, 4f)));
            public static Sprite Stack() => Make("Stack", p => Max(Box(p, 32, 46, 19f, 5f), Box(p, 32, 32, 19f, 5f), Box(p, 32, 18, 19f, 5f)));
            public static Sprite Cartridge() => Make("Cartridge", p => Max(Ring(p, 32, 32, 21f, 3.5f), Circle(p, 32, 32, 12f)));
            public static Sprite Pencil() => Make("Pencil", p => {
                var c = new Vector2(32f, 32f);
                var d = p - c;
                var q = new Vector2(d.x * 0.7071f + d.y * 0.7071f, -d.x * 0.7071f + d.y * 0.7071f) + c;   // turned 45°
                return Max(Box(q, 32, 36, 7f, 18f), Tri(q, new(25, 18), new(39, 18), new(32, 6)));
            });
            public static Sprite Brush() => Make("Drop", p => Max(Circle(p, 32, 24, 16f), Tri(p, new(32, 60), new(17.5f, 31), new(46.5f, 31))));
            public static Sprite Bolt() => Make("Bolt", p => Max(Tri(p, new(36, 60), new(16, 28), new(34, 28)), Tri(p, new(28, 4), new(48, 36), new(30, 36)), Box(p, 32, 32, 9f, 4f)));
            public static Sprite Tag() => Make("Tag", p => Max(Box(p, 34, 32, 18f, 14f), Tri(p, new(16, 18), new(16, 46), new(4, 32))) - Mathf.Max(0f, Circle(p, 14, 32, 3.5f)) * 3f);

            public static Sprite Picture() => Make("Picture", p => Max(Mathf.Min(Box(p, 32, 32, 26f, 20f), -Box(p, 32, 32, 21.5f, 15.5f)),
                Tri(p, new(14, 19), new(29, 40), new(45, 19)), Circle(p, 43, 40, 4.5f)));   // V2 (#53)

            /// <summary>An action's color and icon by its words (PartMenu's labels).</summary>
            public static (Color, Sprite) For(string label) {
                var l = label.ToLowerInvariant();
                if (l.Contains("cartridge")) {
                    var color = l.Contains("red") ? new Color(0.9f, 0.25f, 0.25f) : l.Contains("green") ? new Color(0.25f, 0.75f, 0.35f) : l.Contains("blue") ? new Color(0.25f, 0.5f, 0.95f) : Chunky.Gray;
                    return (color, Cartridge());
                }
                if (l.StartsWith("run forward") || l.StartsWith("extend") || l.StartsWith("open")) return (Chunky.Green, Play());
                if (l.StartsWith("run in reverse") || l.StartsWith("retract") || l.StartsWith("close")) return (Chunky.Orange, Reverse());
                if (l == "stop") return (Chunky.Red, Stop());
                if (l.StartsWith("when stopped")) return (Chunky.Teal, Stop());   // V2 (build 189)
                if (l.StartsWith("device info")) return (Chunky.Blue, Info());
                if (l.StartsWith("mechanism")) return (Chunky.Gold, Lift());
                if (l.StartsWith("ground")) return (Chunky.Red, Ground());
                if (l.StartsWith("unground")) return (Chunky.Gray, Ground());
                if (l.StartsWith("make it a joint")) return (Chunky.Purple, Joint());
                if (l.StartsWith("fasten tight")) return (Chunky.Teal, Screw());
                if (l.StartsWith("mirror")) return (Chunky.Teal, Mirror());
                if (l.StartsWith("swing")) return (Chunky.Purple, Joint());   // V2 (build 173)
                if (l.StartsWith("save group")) return (Chunky.Purple, Stack());
                if (l.Contains("chain")) return (Chunky.Gold, Chain());
                if (l.StartsWith("team number")) return (Chunky.Gold, Tag());
                if (l.Contains("screen")) return (l.StartsWith("remove") ? Chunky.Red : Chunky.Blue, Picture());   // V2 (#53)
                if (l.StartsWith("run ")) return (Chunky.Teal, Play());
                return (Chunky.Blue, Pencil());
            }
        }

        private static float Round(float inches) => Mathf.Round(inches * 16f) / 16f;

        private static Bounds Bounds(GameObject part) {
            var renderers = part.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToList();
            if (renderers.Count == 0) return new Bounds(part.transform.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        // "C-Channel 1x2x1x25" stays; ids and file-ish names get their dashes/underscores turned into spaces.
        private static string Fancy(string name) => name.Replace('_', ' ');
    }
}
