using System.Collections.Generic;
using System.Linq;
using Protobot.Motion;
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
            if (root == null) Build();
            var part = Wanted();
            if (part != closedFor) closedFor = null;
            if (closedFor != null) part = null;

            if (part != null && (part != shownPart || Dynamics.Version != shownVersion)) {
                shownPart = part;
                shownVersion = Dynamics.Version;
                Fill(part);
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

        private void Build() {
            root = Ui.Panel(Interface.Root, "Part Properties", Theme.Panel, 12f).rectTransform;
            root.anchorMin = root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(1f, 0f);
            root.sizeDelta = new Vector2(Width, 200f);
            group = root.gameObject.AddComponent<CanvasGroup>();
            var column = Ui.Column(root, 8f, new RectOffset(16, 16, 14, 16));
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var fit = root.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            body = root;
            root.gameObject.SetActive(false);
        }

        private void Fill(GameObject part) {
            for (var i = body.childCount - 1; i >= 0; i--) Destroy(body.GetChild(i).gameObject);

            // Header: the part's name, its kind, a close button.
            var head = Ui.Rect("Head", body);
            head.Size(-1, 46f);
            var name = Ui.Text(head, "Name", PartLabels.Short(part), 21f, Color.white, Theme.Bold);
            name.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.offsetMin = Vector2.zero;
            name.rectTransform.offsetMax = new Vector2(-36f, 0f);
            var full = part.TryGetComponent(out Parts_List.PartName partName) ? partName.name : part.name;
            var sub = Ui.Text(head, "Kind", Fancy(full), 13f, Theme.TextDim);
            sub.rectTransform.anchorMin = Vector2.zero;
            sub.rectTransform.anchorMax = new Vector2(1f, 0.42f);
            sub.rectTransform.offsetMin = Vector2.zero;
            sub.rectTransform.offsetMax = new Vector2(-36f, 0f);
            var close = Ui.Button(head, "Close", "×", () => closedFor = shownPart, false, 8f, 20f);
            ((RectTransform)close.transform).Place(new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(32f, 32f));
            Ui.Tip(close, "Hide until another part is selected");

            // Facts: weight, size.
            var facts = Ui.Rect("Facts", body);
            facts.Size(-1, 50f);
            var factRow = Ui.Row(facts, 8f);
            factRow.childForceExpandWidth = true;
            factRow.childForceExpandHeight = true;
            var grams = partName != null ? partName.weightInGrams : 0f;
            Fact(facts, "WEIGHT", grams > 0f ? (grams / 453.592f).ToString("0.00") + " lb" : "—");
            var box = Bounds(part);
            Fact(facts, "SIZE", box.size == Vector3.zero ? "—" : Inch.Format(Round(box.size.x)) + " × " + Inch.Format(Round(box.size.z)) + " × " + Inch.Format(Round(box.size.y)));
            if (Linkage.IsGrounded(part)) Fact(facts, "STATE", "Grounded");

            // Areas: each material of the part.
            var renderer = part.GetComponent<Renderer>();
            var areas = Areas(renderer);
            if (areas.Count > 0) {
                Heading(body, "COLORS & SKINS");
                foreach (var area in areas) AreaRow(body, area);
                var note = Ui.Text(body, "Skins note", "Colors and skins come from cases (Multiplayer > Locker).", 12f, Theme.TextFaint);
                note.Size(-1, 18f);
            }

            // What can be done to it.
            var options = PartMenu.OptionsFor(part.GetComponent<SavedObject>(), box.center);
            if (options.Count > 0) {
                Heading(body, "ACTIONS");
                var grid = Ui.Rect("Actions", body);
                var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
                layout.cellSize = new Vector2((Width - 32f - 8f) / 2f, 34f);
                layout.spacing = new Vector2(8f, 8f);
                layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                layout.constraintCount = 2;
                var rows = (options.Count + 1) / 2;
                grid.Size(-1, rows * 34f + (rows - 1) * 8f);
                foreach (var (label, action) in options) {
                    var act = action;
                    var shortLabel = label.TrimEnd('…');
                    var paren = shortLabel.IndexOf(" (");
                    if (paren > 0 && !shortLabel.Contains("cartridge")) shortLabel = shortLabel.Substring(0, paren);
                    if (shortLabel.Length > 0) shortLabel = char.ToUpperInvariant(shortLabel[0]) + shortLabel.Substring(1);
                    var b = Ui.Button(grid, label, shortLabel, () => { act(); shownVersion = -1; }, false, 8f, 14f);
                    var text = b.GetComponentInChildren<TextMeshProUGUI>();
                    text.overflowMode = TextOverflowModes.Ellipsis;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    Object.Destroy(b.GetComponent<HorizontalLayoutGroup>());
                    text.rectTransform.Fill(10, 0, 10, 0);
                    Ui.Tip(b, label);
                }
            }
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
                var m = materials[i];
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
            if (string.IsNullOrEmpty(n) || n.StartsWith("Hat") || n.StartsWith("Default")) n = "Body";
            return n;
        }

        private static void AreaRow(RectTransform parent, Area area) {
            var row = Ui.Image(parent, "Area", Theme.PanelRaised, 8f, true).rectTransform;
            row.Size(-1, 40f);
            var swatch = Ui.Image(row, "Swatch", new Color(area.color.r, area.color.g, area.color.b, 1f), 6f);
            swatch.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(26f, 26f));
            var edge = swatch.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(1f, 1f, 1f, 0.25f);
            var label = Ui.Text(row, "Name", area.name, 15f, Theme.Text, Theme.Medium);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(44f, 0f);
            label.rectTransform.offsetMax = new Vector2(-110f, 0f);
            var hex = Ui.Text(row, "Hex", "#" + ColorUtility.ToHtmlStringRGB(area.color), 12f, Theme.TextFaint, null, TextAlignmentOptions.MidlineRight);
            hex.rectTransform.anchorMin = Vector2.zero;
            hex.rectTransform.anchorMax = Vector2.one;
            hex.rectTransform.offsetMin = new Vector2(0f, 0f);
            hex.rectTransform.offsetMax = new Vector2(-12f, 0f);
        }

        private static void Heading(RectTransform parent, string text) {
            var t = Ui.Text(parent, text, text, 12f, Theme.TextDim, Theme.Bold);
            t.characterSpacing = 4f;
            t.Size(-1, 22f);
        }

        private static void Fact(RectTransform parent, string label, string value) {
            var box = Ui.Image(parent, label, Theme.Field, 8f).rectTransform;
            var l = Ui.Text(box, "Label", label, 10f, Theme.TextFaint, Theme.Bold);
            l.characterSpacing = 3f;
            l.rectTransform.anchorMin = new Vector2(0f, 0.55f);
            l.rectTransform.anchorMax = Vector2.one;
            l.rectTransform.offsetMin = new Vector2(10f, 0f);
            l.rectTransform.offsetMax = new Vector2(-6f, -4f);
            var v = Ui.Text(box, "Value", value, 15f, Theme.Text, Theme.Medium);
            v.rectTransform.anchorMin = Vector2.zero;
            v.rectTransform.anchorMax = new Vector2(1f, 0.6f);
            v.rectTransform.offsetMin = new Vector2(10f, 4f);
            v.rectTransform.offsetMax = new Vector2(-6f, 0f);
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
