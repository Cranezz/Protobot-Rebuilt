using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Online {
    // V2 (Phase C/D of Docs/Arena plan.md): the Locker page of the Multiplayer screen: your robot turning on a stand with
    // what you wear (a CosmeticRig on the open build, drawn through a RobotPicture), your Gears, the cases (price, odds,
    // Open: the server rolls, then a strip of items spins and stops on what it gave), and every item by kind (owned ones
    // put on with a click, the rest locked).
    public partial class OnlineScreen {
        private enum LockerTab { Cases, Hat, Aura, Trail, Glow }
        private LockerTab lockerTab = LockerTab.Cases;
        private string lockerProblem;
        private bool lockerLoading, opening;
        private RawImage lockerView;
        private RobotPicture lockerCamera;
        private RenderTexture lockerTexture;
        private Bounds lockerBox;
        private GameObject lockerStand;
        private float lockerYaw = 35f;
        private static readonly Dictionary<string, Texture2D> itemIcons = new();
        public const int PreviewRig = -50;

        private void LockerPage() {
            if (!Cosmetics.Loaded && !lockerLoading && lockerProblem == null) LoadLocker();
            var head = Row(52f);
            Ui.Text(head, "Heading", "Locker", TitleSize, Color.white, Theme.Medium).Size(-1, 52f, 1f);
            var gears = OnlineWindow.GlassPanel(head, "Gears", new Color(1f, 0.75f, 0.2f, 0.16f), 12f).rectTransform;
            Ui.Row(gears, 10f, new RectOffset(18, 18, 0, 0)).childAlignment = TextAnchor.MiddleCenter;
            gears.Size(230f, 48f);
            gears.GetComponent<LayoutElement>().flexibleWidth = 0f;   // (a rounded Image asks to stretch)
            Ui.Text(gears, "Amount", "<b>" + Cosmetics.Gears.ToString("N0") + "</b>  Gears", 26f, new Color(1f, 0.85f, 0.45f), Theme.Medium, TextAlignmentOptions.Center).Size(-1, 48f, 1f);
            Ui.Tip(gears, "Gears", null, null);
            Ui.Text(content, "Sub", lockerProblem ?? "Gears come only from playing: 25 a match, 25 more for a win, 50 for your first match of the day, 15 a skills run.",
                SubSize, lockerProblem != null ? new Color(1f, 0.6f, 0.56f) : RoomDim).Size(-1, 30f);

            var body = Ui.Rect("Body", content);
            Ui.Row(body, 22f).childForceExpandHeight = true;
            body.Size(-1, 400f);
            body.GetComponent<LayoutElement>().flexibleHeight = 1f;

            // Left: the robot on its stand and what it wears.
            var left = OnlineWindow.GlassPanel(body, "Robot", OnlineWindow.GlassDeep, 14f).rectTransform;
            Ui.Column(left, 12f, new RectOffset(18, 18, 18, 18));
            left.Size(560f, -1);
            var viewHolder = Ui.Rect("View", left);
            viewHolder.Size(-1, 380f);
            viewHolder.GetComponent<LayoutElement>().flexibleHeight = 1f;
            var view = Ui.Rect("Picture", viewHolder).Fill();
            lockerView = view.gameObject.AddComponent<RawImage>();
            lockerView.raycastTarget = false;
            StartPreview();
            Caps(left, "WEARING", RoomFaint);
            foreach (var kind in new[] { Cosmetics.Kind.Hat, Cosmetics.Kind.Aura, Cosmetics.Kind.Trail, Cosmetics.Kind.Glow }) WornRow(left, kind);

            // Right: cases and every item.
            var right = Ui.Rect("Items", body);
            Ui.Column(right, 12f);
            right.Size(-1, -1, 1f);
            var tabs = Ui.Rect("Tabs", right);
            Ui.Row(tabs, 8f);
            tabs.Size(-1, 48f);
            foreach (var tab in new[] { LockerTab.Cases, LockerTab.Hat, LockerTab.Aura, LockerTab.Trail, LockerTab.Glow }) {
                var label = tab == LockerTab.Cases ? "Cases" : Cosmetics.KindNames((Cosmetics.Kind)((int)tab - 1));
                var b = Ui.Button(tabs, label, label, () => { lockerTab = tab; Rebuild(); }, false, 10f, DetailSize + 1f);
                b.targetGraphic.color = lockerTab == tab ? new Color(0.157f, 0.522f, 0.957f, 0.55f) : new Color(1f, 1f, 1f, 0.07f);
                b.Size(-1, 48f, 1f);
            }
            if (lockerTab == LockerTab.Cases) CasesTab(right);
            else ItemsTab(right, (Cosmetics.Kind)((int)lockerTab - 1));
        }

        private async void LoadLocker() {
            lockerLoading = true;
            lockerProblem = await Cosmetics.Refresh();
            lockerLoading = false;
            if (this != null && page == Page.Locker) Rebuild();
        }

        private void WornRow(RectTransform parent, Cosmetics.Kind kind) {
            var item = Cosmetics.Equipped(kind);
            var row = Ui.Image(parent, kind.ToString(), OnlineWindow.GlassRow, 8f, true).rectTransform;
            Ui.Row(row, 12f, new RectOffset(14, 8, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            row.Size(-1, 44f);
            Ui.Text(row, "Kind", Cosmetics.KindName(kind), DetailSize, RoomFaint).Size(120f, 44f);
            Ui.Text(row, "Item", item != null ? item.name : "Nothing", DetailSize + 1f, item != null ? Cosmetics.RarityColor(item.rarity) : RoomFaint, Theme.Medium).Size(-1, 44f, 1f);
            if (item == null) return;
            var off = Ui.Button(row, "Off", "Take off", () => { Cosmetics.Toggle(item); Rebuild(); }, false, 8f, DetailSize - 1f);
            off.targetGraphic.color = new Color(1f, 1f, 1f, 0.08f);
            off.Size(110f, 34f);
        }

        // ------------------------------------------------------------------ cases

        private void CasesTab(RectTransform parent) {
            var row = Ui.Rect("Cases", parent);
            Ui.Row(row, 16f).childForceExpandHeight = true;
            row.Size(-1, 300f);
            row.GetComponent<LayoutElement>().flexibleHeight = 1f;
            foreach (var box in Cosmetics.Cases) CaseCard(row, box);
            var note = Ui.Text(parent, "Note", "Gears can't be bought, traded or cashed out. A duplicate gives Gears back (15 common, 30 rare, 60 epic, 120 legendary, 250 mythic).",
                DetailSize - 1f, RoomFaint);
            note.textWrappingMode = TextWrappingModes.Normal;
            note.Size(-1, 44f);
        }

        private void CaseCard(RectTransform parent, Cosmetics.Case box) {
            var card = OnlineWindow.GlassPanel(parent, box.name, OnlineWindow.GlassDeep, 14f).rectTransform;
            Ui.Column(card, 8f, new RectOffset(22, 22, 20, 20));
            card.Size(-1, -1, 1f);
            Ui.Text(card, "Name", box.name, 30f, Color.white, Theme.Medium).Size(-1, 40f);
            Ui.Text(card, "About", box.about + " " + Cosmetics.In(box).Count() + " items.", DetailSize, RoomDim).Size(-1, 26f);
            Ui.Rect("Space", card).Size(-1, 6f);
            Caps(card, "ODDS", RoomFaint);
            var items = Cosmetics.In(box).ToList();
            for (var r = 0; r < 5; r++) {
                var rarity = (Cosmetics.Rarity)r;
                var count = items.Count(i => i.rarity == rarity);
                if (count == 0) continue;
                var line = Ui.Rect(rarity.ToString(), card);
                Ui.Row(line, 10f).childAlignment = TextAnchor.MiddleLeft;
                line.Size(-1, 26f);
                var dot = Ui.Image(line, "Dot", Cosmetics.RarityColor(rarity), 6f);
                dot.Size(12f, 12f);
                Ui.Text(line, "Rarity", rarity + "  <alpha=#80>(" + count + ")", DetailSize, Cosmetics.RarityColor(rarity), Theme.Medium).Size(-1, 26f, 1f);
                Ui.Text(line, "Odds", Cosmetics.Odds[r] + "%", DetailSize, Color.white, Theme.Medium, TextAlignmentOptions.MidlineRight).Size(70f, 26f);
            }
            Ui.Rect("Space", card).Size(-1, 4f).GetComponent<LayoutElement>().flexibleHeight = 1f;
            var short_ = box.price - Cosmetics.Gears;
            var open = Ui.Button(card, "Open", "x", () => OpenCase(box), true, 12f, ButtonSize);
            open.GetComponentInChildren<TextMeshProUGUI>().text = opening ? "Opening…"
                : short_ > 0 ? "<b>" + box.price + " Gears</b>  <alpha=#B0><size=16>(" + short_ + " more)</size>"
                : "<b>Open</b>  <alpha=#C0>" + box.price + " Gears";
            open.Size(-1, 60f);
            open.interactable = !opening && short_ <= 0 && Cosmetics.Loaded;
        }

        private async void OpenCase(Cosmetics.Case box) {
            if (opening) return;
            opening = true;
            Rebuild();
            var result = await Cosmetics.Open(box);
            opening = false;
            if (this == null) return;
            Rebuild();
            if (result.problem != null && result.item == null) {
                Interface.Interface.Say(result.problem, false);
                return;
            }
            StartCoroutine(Reveal(box, result));
        }

        // The strip of items spinning past a marker and stopping on what the server rolled.
        private IEnumerator Reveal(Cosmetics.Case box, Cosmetics.Opened result) {
            var dialog = OnlineWindow.GlassDialog(box.name, new Vector2(980f, 560f));
            Ui.Column(dialog.Body, 14f);
            var window = Ui.Image(dialog.Body, "Window", new Color(0f, 0f, 0f, 0.35f), 12f).rectTransform;
            window.Size(-1, 230f);
            window.gameObject.AddComponent<RectMask2D>();
            var strip = Ui.Rect("Strip", window);
            strip.anchorMin = strip.anchorMax = new Vector2(0f, 0.5f);
            strip.pivot = new Vector2(0f, 0.5f);
            const float tile = 170f, gap = 12f;
            const int count = 44, target = 38;
            var pool = Cosmetics.In(box).ToList();
            var rng = new System.Random();
            Cosmetics.Item Pick() {
                var roll = rng.Next(100);
                for (var r = 0; r < 5; r++) {
                    if (roll < Cosmetics.Odds[r]) {
                        var of = pool.Where(i => (int)i.rarity == r).ToList();
                        if (of.Count > 0) return of[rng.Next(of.Count)];
                    }
                    roll -= Cosmetics.Odds[r];
                }
                return pool[rng.Next(pool.Count)];
            }
            for (var i = 0; i < count; i++) ItemTile(strip, i == target ? result.item : Pick(), tile, false, null);
            strip.sizeDelta = new Vector2(count * (tile + gap), tile);
            var horizontal = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            horizontal.spacing = gap;
            horizontal.childControlWidth = horizontal.childControlHeight = true;
            horizontal.childForceExpandWidth = horizontal.childForceExpandHeight = false;
            horizontal.childAlignment = TextAnchor.MiddleLeft;
            var marker = Ui.Image(window, "Marker", new Color(1f, 0.85f, 0.4f), 2f);
            marker.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            marker.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 220f));
            var words = Ui.Text(dialog.Body, "Words", "", 30f, Color.white, Theme.Medium, TextAlignmentOptions.Center);
            words.Size(-1, 44f);
            var detail = Ui.Text(dialog.Body, "Detail", "", SubSize, RoomDim, null, TextAlignmentOptions.Center);
            detail.Size(-1, 30f);
            var buttons = Ui.Rect("Buttons", dialog.Body);
            Ui.Row(buttons, 12f).childAlignment = TextAnchor.MiddleCenter;
            buttons.Size(-1, 56f);

            yield return null;
            var width = window.rect.width;
            var end = -(target * (tile + gap) + tile / 2f) + width / 2f + Random.Range(-tile * 0.35f, tile * 0.35f);
            var startX = width * 0.5f;
            var seconds = 5f;
            var lastTile = -1;
            for (var t = 0f; t < seconds && dialog != null; t += Time.unscaledDeltaTime) {
                var k = 1f - Mathf.Pow(1f - t / seconds, 4f);   // fast, then slowing to a stop
                var x = Mathf.Lerp(startX, end, k);
                strip.anchoredPosition = new Vector2(x, 0f);
                var under = Mathf.FloorToInt((width / 2f - x) / (tile + gap));
                if (under != lastTile) {
                    lastTile = under;
                    Audio.Sounds.Play(Audio.Sounds.Tick, 0.35f);
                }
                yield return null;
            }
            if (dialog == null) yield break;
            strip.anchoredPosition = new Vector2(end, 0f);
            var item = result.item;
            Audio.Sounds.Play(Audio.Sounds.Fanfare, item.rarity >= Cosmetics.Rarity.Epic ? 0.6f : 0.35f);
            words.text = "<color=#" + ColorUtility.ToHtmlStringRGB(Cosmetics.RarityColor(item.rarity)) + ">" + item.rarity + "</color>  " + item.name;
            detail.text = result.duplicate ? "You already have it: +" + result.refund + " Gears back" : "New! It's in your Locker.";
            if (!result.duplicate) {
                var wear = Ui.Button(buttons, "Wear", "Wear it", () => {
                    if (Cosmetics.Equipped(item.kind)?.id != item.id) Cosmetics.Toggle(item);
                    dialog.Close();
                    Rebuild();
                }, true, 10f, ButtonSize);
                wear.Size(200f, 52f);
            }
            var again = Ui.Button(buttons, "Again", "Open another", () => { dialog.Close(); OpenCase(box); }, false, 10f, ButtonSize);
            again.targetGraphic.color = new Color(1f, 1f, 1f, 0.1f);
            again.Size(220f, 52f);
            again.interactable = Cosmetics.Gears >= box.price;
            var done = Ui.Button(buttons, "Done", "Done", () => { dialog.Close(); Rebuild(); }, false, 10f, ButtonSize);
            done.targetGraphic.color = new Color(1f, 1f, 1f, 0.1f);
            done.Size(140f, 52f);
        }

        // ------------------------------------------------------------------ items

        private void ItemsTab(RectTransform parent, Cosmetics.Kind kind) {
            var list = ListIn(parent);
            var items = Cosmetics.Of(kind).ToList();
            var owned = items.Count(i => Cosmetics.Owned.Contains(i.id));
            Ui.Text(list, "Count", owned + " of " + items.Count + " · click one you have to wear it", DetailSize, RoomFaint).Size(-1, 30f);
            var grid = Ui.Rect("Grid", list);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(176f, 196f);
            layout.spacing = new Vector2(12f, 12f);
            layout.padding = new RectOffset(4, 4, 4, 4);
            var rows = Mathf.CeilToInt(items.Count / 3f);
            grid.Size(-1, rows * 208f + 8f);
            foreach (var item in items.OrderBy(i => i.rarity)) {
                var have = Cosmetics.Owned.Contains(item.id);
                ItemTile(grid, item, 176f, have, have ? () => { Cosmetics.Toggle(item); Rebuild(); } : null);
            }
        }

        // A tile: the item's picture on its rarity's color, its name; locked ones dimmed.
        private void ItemTile(RectTransform parent, Cosmetics.Item item, float size, bool owned, System.Action click) {
            var color = Cosmetics.RarityColor(item.rarity);
            var tile = Ui.Image(parent, item.id, new Color(color.r, color.g, color.b, 0.16f), 12f, true);
            tile.Size(size, size + 20f);
            var edge = tile.gameObject.AddComponent<Outline>();
            var worn = Cosmetics.Equipped(item.kind)?.id == item.id;
            edge.effectColor = worn ? Color.white : new Color(color.r, color.g, color.b, 0.7f);
            edge.effectDistance = worn ? new Vector2(3f, -3f) : new Vector2(1.5f, -1.5f);
            Ui.Column(tile.rectTransform, 2f, new RectOffset(10, 10, 10, 8)).childAlignment = TextAnchor.UpperCenter;
            var picture = Ui.Rect("Picture", tile.transform);
            picture.Size(size - 40f, size - 40f);
            var raw = picture.gameObject.AddComponent<RawImage>();
            raw.texture = Icon(item);
            raw.raycastTarget = false;
            var locked = parent.name == "Grid" && !owned;
            if (locked) raw.color = new Color(0.25f, 0.25f, 0.28f, 1f);
            var name = Ui.Text(tile.transform, "Name", locked ? "?  " + item.name : item.name, 16f, locked ? RoomFaint : Color.white, Theme.Medium, TextAlignmentOptions.Center);
            name.textWrappingMode = TextWrappingModes.Normal;
            name.Size(-1, 22f);
            Ui.Text(tile.transform, "Rarity", worn ? "WEARING" : item.rarity.ToString().ToUpperInvariant(), 12f, worn ? Color.white : color, Theme.Bold, TextAlignmentOptions.Center).Size(-1, 16f);
            if (click != null) {
                var button = tile.gameObject.AddComponent<Button>();
                button.targetGraphic = tile;
                button.onClick.AddListener(() => click());
            }
        }

        /// <summary>An item's picture (rendered once: hats as models, the glows as their shapes).</summary>
        public static Texture2D Icon(Cosmetics.Item item) {
            if (itemIcons.TryGetValue(item.id, out var cached) && cached != null) return cached;
            GameObject stage;
            var view = Quaternion.Euler(24f, -30f, 0f);
            if (item.kind == Cosmetics.Kind.Hat) stage = Cosmetics.MakeHat(item);
            else {
                stage = new GameObject("Icon " + item.id);
                var go = new GameObject("Shape");
                go.transform.SetParent(stage.transform, false);
                var filter = go.AddComponent<MeshFilter>();
                var renderer = go.AddComponent<MeshRenderer>();
                switch (item.kind) {
                    case Cosmetics.Kind.Aura:
                        filter.sharedMesh = IconRing();
                        renderer.sharedMaterial = Cosmetics.GlowFor(item, 0f, 0, 2.2f);
                        view = Quaternion.Euler(55f, 0f, 0f);
                        break;
                    case Cosmetics.Kind.Glow:
                        filter.sharedMesh = IconDisc();
                        renderer.sharedMaterial = Cosmetics.GlowFor(item, 0f, 1, 1.8f);
                        view = Quaternion.Euler(60f, 0f, 0f);
                        break;
                    default:
                        filter.sharedMesh = IconStreak();
                        renderer.sharedMaterial = Cosmetics.GlowFor(item, 0f, 0, 2.2f);
                        view = Quaternion.Euler(70f, 0f, 0f);
                        break;
                }
            }
            foreach (var t in stage.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Custom.Thumbnails.PictureLayer;
            stage.transform.position = new Vector3(0f, -30000f, 0f);
            var texture = Custom.Thumbnails.RenderView(stage, view, item.id);
            Object.DestroyImmediate(stage);   // (now: several icons are made in one frame, at the same place)
            if (texture != null) itemIcons[item.id] = texture;
            return texture;
        }

        private static Mesh iconRing, iconDisc, iconStreak;
        private static Mesh IconRing() => iconRing ??= FlatMesh(48, (i, n, outer) => {
            var a = i * Mathf.PI * 2f / n;
            return (new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (outer ? 1.25f : 0.75f), new Vector2(i / (float)n, outer ? 1f : 0f));
        }, true);
        private static Mesh IconDisc() => iconDisc ??= FlatMesh(48, (i, n, outer) => {
            var a = i * Mathf.PI * 2f / n;
            return (outer ? new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.3f : Vector3.zero, new Vector2(i / (float)n, outer ? 1f : 0f));
        }, true);
        private static Mesh IconStreak() => iconStreak ??= FlatMesh(24, (i, n, outer) => {
            var x = Mathf.Lerp(-1.6f, 1.6f, i / (float)n);
            var w = Mathf.Lerp(0.15f, 0.55f, i / (float)n);
            return (new Vector3(x, 0f, outer ? w : -w), new Vector2(i / (float)n, outer ? 1f : 0f));
        }, false);

        // A strip of quads between an inner and an outer edge (closed round when `loop`).
        private static Mesh FlatMesh(int n, System.Func<int, int, bool, (Vector3, Vector2)> at, bool loop) {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (var i = 0; i <= n; i++) {
                var (p0, u0) = at(i, n, false);
                var (p1, u1) = at(i, n, true);
                v.Add(p0); uv.Add(u0);
                v.Add(p1); uv.Add(u1);
            }
            for (var i = 0; i < n; i++) {
                var b = i * 2;
                t.AddRange(new[] { b, b + 1, b + 2, b + 2, b + 1, b + 3 });
            }
            var mesh = new Mesh { name = "Cosmetic icon" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------------ the robot on its stand

        private void StartPreview() {
            var parts = PartsManager.FindLoadedObjects().Where(p => p != null && p.activeInHierarchy && !p.IsDeleted()
                                                                  && !(p.TryGetComponent<SavedObject>(out var so) && so.id != null && Game.SkillsGame.IsGameElement(so.id))).ToList();
            CosmeticRig.Clear(PreviewRig);
            if (lockerStand != null) Object.Destroy(lockerStand);
            if (parts.Count == 0) {
                // No robot open: the cosmetics on a plain stand of a robot's size.
                lockerStand = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lockerStand.name = "Locker Stand";
                Object.Destroy(lockerStand.GetComponent<Collider>());
                lockerStand.transform.position = new Vector3(0f, -10000f, 0f);
                lockerStand.transform.localScale = new Vector3(15f, 2f, 15f);
                lockerStand.GetComponent<MeshRenderer>().sharedMaterial = Cosmetics.Lit(new Color(0.3f, 0.32f, 0.36f));
                parts.Add(lockerStand);
            }
            CosmeticRig.Show(PreviewRig, parts, Cosmetics.Loadout);
            var any = false;
            foreach (var p in parts)
                foreach (var r in p.GetComponentsInChildren<Renderer>()) {
                    if (!r.enabled || r.gameObject.layer == 11 || r.gameObject.layer == 2) continue;
                    if (any) lockerBox.Encapsulate(r.bounds);
                    else { lockerBox = r.bounds; any = true; }
                }
            // room for the hat above and the aura round it
            var size = Mathf.Max(lockerBox.size.x, lockerBox.size.z);
            lockerBox.Encapsulate(lockerBox.center + Vector3.up * (lockerBox.extents.y + 7f));
            lockerBox.Expand(new Vector3(size * 0.2f + 2f, 0f, size * 0.2f + 2f));
            lockerCamera = new RobotPicture { pitch = 22f };
        }

        private void LockerFrame() {
            if (lockerView == null || lockerCamera == null) return;
            lockerYaw += Time.unscaledDeltaTime * 18f;
            var rect = lockerView.rectTransform.rect;
            if (rect.width < 10f || rect.height < 10f) return;
            var aspect = rect.width / rect.height;
            var from = Quaternion.Euler(0f, lockerYaw, 0f) * new Vector3(0f, 0.4f, 1f);
            lockerCamera.FitBox(lockerBox, from, aspect);
            var w = Mathf.Clamp(Mathf.RoundToInt(rect.width), 64, 1024);
            lockerTexture = lockerCamera.Render(new Color(0f, 0f, 0f, 0f), w, Mathf.RoundToInt(w / aspect), lockerTexture);
            lockerView.texture = lockerTexture;
        }

        private void StopPreview() {
            CosmeticRig.Clear(PreviewRig);
            if (lockerStand != null) Object.Destroy(lockerStand);
            lockerStand = null;
            lockerView = null;
            lockerCamera = null;
        }
    }
}
