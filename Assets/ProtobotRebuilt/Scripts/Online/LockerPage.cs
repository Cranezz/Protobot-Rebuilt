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
        private enum LockerTab { Cases, Hat, Aura, Trail, Glow, Neon, Finish, Plate, Charm }   // (index - 1 = the Kind)
        private LockerTab lockerTab = LockerTab.Cases;

        /// <summary>V2 (build 158): the home menu's Shop (cases) or Inventory (the first kind of item).</summary>
        public void SetLockerTab(bool shop) {
            lockerTab = shop ? LockerTab.Cases : LockerTab.Hat;
            shopMode = shop;   // V2 (build 177): LockerScreen.cs
        }
        /// <summary>V2 (build 177): the Shop (cases) is showing rather than the Inventory.</summary>
        private bool InShop => shopMode;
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
            // V2 (build 146): title and Gears on top, a pill tab bar under it; the shop takes the whole page, the item tabs
            // show the robot on its stand beside them.
            var head = Row(56f);
            Ui.Text(head, "Heading", lockerTab == LockerTab.Cases ? "Shop" : "Locker", TitleSize, Theme.Text, Theme.Bold).Size(-1, 56f, 1f);
            if (lockerProblem != null) Ui.Text(head, "Problem", lockerProblem, DetailSize, new Color(1f, 0.6f, 0.56f)).Size(420f, 56f);
            GearsChip(head);
            TabBar(content);
            if (lockerTab == LockerTab.Cases) {
                StopPreview();
                ShopPage(content);
                return;
            }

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
            if (lockerStand != null) NoRobotCard(viewHolder);
            Caps(left, "WEARING", RoomFaint);
            var worn = Ui.Rect("Worn", left);
            var wornGrid = worn.gameObject.AddComponent<GridLayoutGroup>();
            wornGrid.cellSize = new Vector2(256f, 38f);
            wornGrid.spacing = new Vector2(12f, 6f);
            wornGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            wornGrid.constraintCount = 2;
            worn.Size(-1, 4 * 44f);
            foreach (Cosmetics.Kind kind in System.Enum.GetValues(typeof(Cosmetics.Kind))) if (kind != Cosmetics.Kind.Finish && kind != Cosmetics.Kind.Charm) WornRow(worn, kind);

            // Right: every item of the tab's kind.
            var right = Ui.Rect("Items", body);
            Ui.Column(right, 12f);
            right.Size(-1, -1, 1f);
            ItemsTab(right, (Cosmetics.Kind)((int)lockerTab - 1));
        }

        private async void LoadLocker() {
            lockerLoading = true;
            lockerProblem = await Cosmetics.Refresh();
            lockerLoading = false;
            if (this != null && page == Page.Locker) Rebuild();
            else if (this != null && page == Page.Servers) dirty = true;   // V2 (build 220): its quests strip
        }

        private void WornRow(RectTransform parent, Cosmetics.Kind kind) {
            var item = Cosmetics.Equipped(kind);
            var row = Ui.Image(parent, kind.ToString(), OnlineWindow.GlassRow, 8f, true).rectTransform;
            Ui.Row(row, 8f, new RectOffset(10, 4, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            Ui.Text(row, "Kind", Cosmetics.KindName(kind), DetailSize - 3f, RoomFaint).Size(78f, 38f);
            Ui.Text(row, "Item", item != null ? item.name : "Nothing", DetailSize - 2f, item != null ? Cosmetics.RarityColor(item.rarity) : RoomFaint, Theme.Medium).Size(-1, 38f, 1f);
            if (item == null) return;
            var off = Ui.Button(row, "Off", "×", () => { Cosmetics.Toggle(item); Rebuild(); }, false, 6f, DetailSize);
            off.targetGraphic.color = Theme.Hover;
            off.Size(30f, 30f);
            Ui.Tip(off, "Take off", null, null);
        }

        // ------------------------------------------------------------------ cases

        private async void OpenCase(Cosmetics.Case box) {
            if (opening || revealing) return;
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

        // ------------------------------------------------------------------ items

        private void ItemsTab(RectTransform parent, Cosmetics.Kind kind) {
            var list = ListIn(parent);
            var items = Cosmetics.Of(kind).ToList();
            var owned = items.Count(i => Cosmetics.Owned.Contains(i.id));
            var skins = kind == Cosmetics.Kind.Finish || kind == Cosmetics.Kind.Charm;   // (charms: hung in Build too)
            Ui.Text(list, "Count", owned + " of " + items.Count + (kind == Cosmetics.Kind.Charm ? " · charms hang on your robot: select a part in Build and press Hang a charm"
                : skins ? " · skins go on parts: select a part in Build and pick an area in its properties" : " · click one you have to wear it"), DetailSize, RoomFaint).Size(-1, 30f);
            var grid = Ui.Rect("Grid", list);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(176f, 196f);
            layout.spacing = new Vector2(12f, 12f);
            layout.padding = new RectOffset(4, 4, 4, 4);
            var rows = Mathf.CeilToInt(items.Count / 3f);
            grid.Size(-1, rows * 208f + 8f);
            foreach (var item in items.OrderBy(i => i.rarity)) {
                var have = Cosmetics.Owned.Contains(item.id);
                ItemTile(grid, item, 176f, have, have && !skins ? () => { Cosmetics.Toggle(item); Rebuild(); } : null);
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
            raw.raycastTarget = false;
            if (DrawnArt(item)) {   // V2 (build 177): themes, pictures and backgrounds are drawn, not rendered
                raw.color = Color.clear;
                var art = Ui.Rect("Art", picture).Fill();
                if (item.kind == Cosmetics.Kind.Theme) art.Fill(0f, (size - 40f) * 0.18f, 0f, (size - 40f) * 0.18f);
                ItemArt(art, item);
            }
            else raw.texture = Icon(item);
            var locked = parent.name == "Grid" && !owned;
            if (locked) raw.color = new Color(0.25f, 0.25f, 0.28f, 1f);
            var name = Ui.Text(tile.transform, "Name", locked ? "?  " + item.name : item.name, 16f, locked ? RoomFaint : Theme.Text, Theme.Medium, TextAlignmentOptions.Center);
            name.textWrappingMode = TextWrappingModes.Normal;
            name.Size(-1, 22f);
            Ui.Text(tile.transform, "Rarity", worn ? "WEARING" : item.rarity.ToString().ToUpperInvariant() + (Cosmetics.IsSkin(item) && owned ? "  ·  ×" + Cosmetics.CountOf(item.id) : ""), 12f, worn ? Theme.Text : color, Theme.Bold, TextAlignmentOptions.Center).Size(-1, 16f);
            if (click != null) {
                var button = tile.gameObject.AddComponent<Button>();
                button.targetGraphic = tile;
                button.onClick.AddListener(() => click());
            }
        }

        /// <summary>V2 (build 177): items drawn by ItemArt (a theme's little window, a profile picture or background).</summary>
        private static bool DrawnArt(Cosmetics.Item item) =>
            item.kind == Cosmetics.Kind.Theme || item.kind == Cosmetics.Kind.Avatar || item.kind == Cosmetics.Kind.Banner;

        /// <summary>An item's picture (rendered once: hats as models, the glows as their shapes).</summary>
        public static Texture2D Icon(Cosmetics.Item item) {
            if (itemIcons.TryGetValue(item.id, out var cached) && cached != null) return cached;
            GameObject stage;
            var view = Quaternion.Euler(24f, -30f, 0f);
            if (item.kind == Cosmetics.Kind.Hat) stage = Cosmetics.MakeHat(item);
            else if (item.kind == Cosmetics.Kind.Charm) {   // build 150
                stage = new GameObject("Icon " + item.id);
                PartCharms.Model(item).transform.SetParent(stage.transform, false);
                view = Quaternion.Euler(14f, -28f, 0f);
            }
            else if (item.kind == Cosmetics.Kind.Plate) {
                stage = new GameObject("Icon " + item.id);
                var plate = NamePlate.Make(item, "1234A", 6f, 2.4f);
                plate.transform.SetParent(stage.transform, false);
                plate.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // its face toward the picture's camera
                foreach (var tmp in plate.GetComponentsInChildren<TMP_Text>()) tmp.ForceMeshUpdate();
                view = Quaternion.Euler(12f, 160f, 0f);
            }
            else if (item.kind == Cosmetics.Kind.Neon || item.kind == Cosmetics.Kind.Finish) {
                // a C-channel-like bracket (neon) or a plastic panel (finish)
                stage = new GameObject("Icon " + item.id);
                var mesh = item.kind == Cosmetics.Kind.Neon ? IconBracket() : IconPanel();
                var go = new GameObject("Shape");
                go.transform.SetParent(stage.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                if (item.kind == Cosmetics.Kind.Neon) {
                    renderer.sharedMaterial = Cosmetics.Lit(new Color(0.22f, 0.23f, 0.26f), 0.3f, 0.5f);
                    var glowGo = new GameObject("Neon");
                    glowGo.transform.SetParent(stage.transform, false);
                    glowGo.AddComponent<MeshFilter>().sharedMesh = mesh;
                    glowGo.AddComponent<MeshRenderer>().sharedMaterial = Cosmetics.NeonFor(item, 2.4f);
                }
                else {
                    renderer.sharedMaterial = Cosmetics.FinishFor(item);
                    Cosmetics.FitFinish(renderer, mesh, Vector3.one);
                }
                view = Quaternion.Euler(30f, -32f, 0f);
            }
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
            var texture = Custom.Thumbnails.RenderView(stage, view, item.id, 320);
            Object.DestroyImmediate(stage);   // (now: several icons are made in one frame, at the same place)
            if (texture != null) itemIcons[item.id] = texture;
            return texture;
        }

        private static Mesh iconRing, iconDisc, iconStreak, iconBracket, iconPanel;
        private static Mesh IconBracket() => iconBracket ??= BoxesMesh("Icon bracket", new[] {
            (new Vector3(0f, 0f, 0f), new Vector3(5f, 0.12f, 1f)),          // web
            (new Vector3(0f, 0.5f, -0.44f), new Vector3(5f, 1f, 0.12f)),    // flanges
            (new Vector3(0f, 0.5f, 0.44f), new Vector3(5f, 1f, 0.12f)),
        });
        private static Mesh IconPanel() => iconPanel ??= BoxesMesh("Icon panel", new[] { (Vector3.zero, new Vector3(5f, 0.1f, 3.4f)) });

        // Boxes (centre, size) in inches joined into one mesh with flat faces.
        private static Mesh BoxesMesh(string name, (Vector3 centre, Vector3 size)[] boxes) {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            foreach (var (c, size) in boxes)
                foreach (var axis in new[] { Vector3.right, Vector3.up, Vector3.forward })
                    foreach (var sign in new[] { 1f, -1f }) {
                        var normal = axis * sign;
                        var u = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.5f ? Vector3.forward : Vector3.up);
                        var w = Vector3.Cross(normal, u);
                        var half = size / 2f;
                        var centre = c + Vector3.Scale(normal, half);
                        var hu = Vector3.Scale(u, half).magnitude;
                        var hw = Vector3.Scale(w, half).magnitude;
                        var b = v.Count;
                        v.Add(centre - u * hu - w * hw); v.Add(centre + u * hu - w * hw); v.Add(centre + u * hu + w * hw); v.Add(centre - u * hu + w * hw);
                        for (var i = 0; i < 4; i++) n.Add(normal);
                        t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                    }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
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
            CosmeticRig.Show(PreviewRig, parts, Cosmetics.Loadout, OnlineServices.Name);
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
            WatchLockerRobot();
            lockerYaw += Time.unscaledDeltaTime * 18f;
            var rect = lockerView.rectTransform.rect;
            if (rect.width < 10f || rect.height < 10f) return;
            var aspect = rect.width / rect.height;
            var from = Quaternion.Euler(0f, lockerYaw, 0f) * new Vector3(0f, 0.4f, 1f);
            lockerCamera.FitBox(lockerBox, from, aspect);
            if (CosmeticRig.Rigs.TryGetValue(PreviewRig, out var rig) && rig != null) rig.faceDirection = -from;
            var w = Mathf.Clamp(Mathf.RoundToInt(rect.width), 64, 1024);
            lockerTexture = lockerCamera.Render(new Color(0f, 0f, 0f, 0f), w, Mathf.RoundToInt(w / aspect), lockerTexture);
            lockerView.texture = lockerTexture;
        }

        // V2 (build 153): with no build open the stand is a plain block: a card over it opens a robot to dress up.
        private void NoRobotCard(RectTransform holder) {
            var card = OnlineWindow.GlassPanel(holder, "No robot", new Color(0.06f, 0.07f, 0.09f, 0.82f), 14f).rectTransform;
            card.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 196f));
            var column = Ui.Column(card, 10f, new RectOffset(22, 22, 20, 20));
            column.childAlignment = TextAnchor.UpperCenter;
            column.childForceExpandHeight = false;
            Ui.Text(card, "Title", "No robot open", DetailSize + 4f, Theme.Text, Theme.Bold, TMPro.TextAlignmentOptions.Center).Size(-1, 30f);
            var words = Ui.Text(card, "Words", "Open one of your builds to see what you wear on it.", DetailSize - 2f, RoomFaint, null, TMPro.TextAlignmentOptions.Center);
            words.textWrappingMode = TMPro.TextWrappingModes.Normal;
            words.Size(-1, 26f);
            Interface.Chunky.Make(card, "Open", "Open a robot…", () => { ChooseRobot(); robotWatchAt = 0f; }, Interface.Chunky.Blue, 18f, 48f, 11f).Size(-1, 48f);
            var sample = Ui.Button(card, "Sample", "Use the sample robot (" + SampleRobot + ")", () => { UseSample(); robotWatchAt = 0f; }, false, 8f, DetailSize - 3f);
            sample.targetGraphic.color = Theme.Hover;
            sample.Size(-1, 32f);
        }

        private float robotWatchAt;

        // A robot opened while the Locker shows the empty stand puts it on the stand.
        private void WatchLockerRobot() {
            if (lockerStand == null || Time.unscaledTime < robotWatchAt) return;
            robotWatchAt = Time.unscaledTime + 0.5f;
            if (PartsManager.FindLoadedObjects().Any(p => p != null && p.activeInHierarchy && !p.IsDeleted())) Rebuild();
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
