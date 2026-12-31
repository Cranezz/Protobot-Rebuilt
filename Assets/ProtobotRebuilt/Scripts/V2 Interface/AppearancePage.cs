using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    /// <summary>
    /// V2 (build 176, the theme template): Settings > Appearance. The themes the player has, as tiles with a small
    /// picture of the app in that theme; clicking one switches at once (Theme.Use repaints the open interface).
    /// Only themes the player owns show (the user's rule: no locked items); the built-in three are everyone's, more
    /// will come from theme cases.
    /// </summary>
    public class AppearancePage : MonoBehaviour {
        private readonly List<(Theme.Palette palette, Image ring, Image tick)> tiles = new();

        internal static AppearancePage Fill(Dialog dialog) {
            var page = dialog.gameObject.AddComponent<AppearancePage>();
            page.Build(dialog);
            return page;
        }

        private void Build(Dialog dialog) {
            // V2 (build 177): a scrolling list: the built-in three, then the themes from cases the player owns (only
            // those: no locked tiles), or a line pointing at the Shop when there are none yet.
            var body = dialog.Body;
            Ui.Column(body, 0f);
            var viewport = Ui.Rect("Scroll", body);
            viewport.Size(-1, 400f);
            viewport.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            viewport.gameObject.AddComponent<RectMask2D>();
            var list = Ui.Rect("List", viewport);
            list.anchorMin = new Vector2(0f, 1f);
            list.anchorMax = new Vector2(1f, 1f);
            list.pivot = new Vector2(0.5f, 1f);
            list.sizeDelta = Vector2.zero;
            Ui.Column(list, 12f, new RectOffset(0, 8, 0, 8));
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.CatchScroll();   // V2 (build 183): the wheel reaches it
            scroll.viewport = viewport;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            Dialog.Heading(list, "Built in");
            Grid(list, Theme.BuiltIn);
            var owned = new List<Theme.Palette>();
            foreach (var palette in ThemeCatalog.All)
                if (Protobot.Online.Cosmetics.CountOf(palette.id) > 0) owned.Add(palette);
            Dialog.Heading(list, owned.Count > 0 ? "From cases" : "More themes");
            if (owned.Count > 0) Grid(list, owned.ToArray());
            else {
                var row = Ui.Rect("Shop row", list);
                Ui.Row(row, 12f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
                row.Size(-1, 48f);
                // V2 (build 181): wraps onto a second line rather than ending in "…".
                var shopNote = Ui.Text(row, "Note", "Theme cases in the Shop have more, some with backgrounds that move and glow.", Theme.FontBody, Theme.TextDim);
                shopNote.enableWordWrapping = true;
                shopNote.overflowMode = TMPro.TextOverflowModes.Overflow;
                shopNote.Size(-1, 44f, 1f);
                Ui.Button(row, "Shop", "Open the Shop", () => {
                    dialog.Close();
                    Protobot.Online.OnlineWindow.OpenLocker(true);
                }, false, Theme.Radius).Size(150f, 36f);
            }
            var note = Ui.Text(list, "Note", "Themes change the colors of every window; layouts stay the same.", Theme.FontSmall, Theme.TextFaint);
            note.Size(-1, 24f);
            // V2 (build 182): an animated theme's background round the edges of the build view (BuildFx)
            var fxRow = ToolOptions.Switch(list, "Show animated themes round the edges of the build view", BuildFx.Enabled, on => BuildFx.Enabled = on);
            Ui.Tip(fxRow, "Animated themes", null, "Only themes that move. Turn it off to keep the build view plain, or on a slow computer.");
            // V2 (build 219, a player's ask): the 3D view's own background color
            Dialog.Heading(list, "3D view");
            var backRow = Ui.Rect("Background", list);
            Ui.Row(backRow, 10f, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            backRow.Size(-1, 36f);
            Ui.Text(backRow, "Label", "Background color", Theme.FontBody, Theme.TextDim).Size(160f, 36f);
            var swatch = Ui.Image(backRow, "Swatch", ViewLook.ViewColor, 6f, true);
            swatch.gameObject.AddComponent<ThemeKeep>();
            swatch.Size(64f, 30f);
            var pick = swatch.gameObject.AddComponent<Button>();
            pick.onClick.AddListener(() => {
                if (ColorPickerPanel.JustClosed) return;
                ColorPickerPanel.Toggle(swatch.rectTransform, ViewLook.ViewColor, color => {
                    ViewLook.Background = color;
                    swatch.color = new Color(color.r, color.g, color.b, 1f);
                });
            });
            Ui.Tip(swatch, "Background color", null, "Behind the robot in the 3D view. Click to choose one.");
            Ui.Button(backRow, "Reset", "Use the view's own", () => {
                ViewLook.Background = null;
                ViewLook.Repaint();
                swatch.color = ViewLook.ViewColor;
            }, false, 6f, Theme.FontSmall).Size(160f, 30f);
            dialog.Footer.gameObject.SetActive(true);
            Ui.Button(dialog.Footer, "Done", "Done", dialog.Close, true).Size(96f, 38f);
            Refresh();
        }

        private void Grid(RectTransform parent, Theme.Palette[] palettes) {
            var grid = Ui.Rect("Themes", parent);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(260f, 196f);
            layout.spacing = new Vector2(16f, 16f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 4;
            var rows = (palettes.Length + 3) / 4;
            grid.Size(-1, rows * 196f + (rows - 1) * 16f);
            foreach (var palette in palettes) Tile(grid, palette);
        }

        private void Tile(RectTransform parent, Theme.Palette palette) {
            // The ring is the tile's outline (blue when chosen); the card sits 2 px inside it.
            var ring = Ui.Image(parent, palette.name, Theme.Border, Theme.RadiusPanel + 2f, true);
            var card = Ui.Image(ring.transform, "Card", Theme.PanelRaised, Theme.RadiusPanel, false);
            card.rectTransform.Fill(2, 2, 2, 2);

            // A small picture of the app in this palette: top bar, tool rail, panel, accent tab.
            var picture = Ui.Image(card.transform, "Picture", palette.window, 8f);
            picture.gameObject.AddComponent<ThemeKeep>();
            picture.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(236f, 124f));
            var top = Ui.Image(picture.transform, "Top", palette.panel, 0f);
            top.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(236f, 16f));
            var tab = Ui.Image(top.transform, "Tab", palette.accent, 3f);
            tab.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 9f));
            for (var i = 0; i < 3; i++) {
                var word = Ui.Image(top.transform, "Menu", palette.textDim, 1f);
                word.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f + i * 18f, 0f), new Vector2(12f, 3f));
            }
            var rail = Ui.Image(picture.transform, "Rail", palette.panel, 5f);
            rail.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(7f, -23f), new Vector2(20f, 86f));
            var tool = Ui.Image(rail.transform, "Tool", palette.accent, 3f);
            tool.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(14f, 14f));
            var side = Ui.Image(picture.transform, "Panel", palette.panel, 5f);
            side.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-7f, -23f), new Vector2(68f, 94f));
            for (var i = 0; i < 4; i++) {
                var row = Ui.Image(side.transform, "Row", i == 0 ? palette.accentSoft : palette.raised, 3f);
                row.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f - i * 20f), new Vector2(56f, 15f));
            }
            // build 177: an animated theme shows its moving background in the picture
            if (palette.fx >= 0) {
                var fx = ThemeFx.Custom(picture.transform, palette.fx, palette.glowA, palette.glowB, palette.glowC, palette.fxStrength, palette.fxSpeed);
                fx.transform.SetSiblingIndex(0);
                ((RectTransform)fx.transform).Fill();
                var mask = picture.gameObject.AddComponent<RectMask2D>();
                mask.softness = Vector2Int.zero;
            }
            var model = Ui.Image(picture.transform, "Robot", palette.light ? new Color(0.62f, 0.65f, 0.7f) : new Color(0.55f, 0.57f, 0.6f), 4f);
            model.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-18f, -10f), new Vector2(64f, 40f));

            var name = Ui.Text(card.transform, palette.name, palette.name, Theme.FontBody, Theme.Text, Theme.SemiBold);
            name.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 34f), new Vector2(200f, 22f));
            var what = Ui.Text(card.transform, "What", Describe(palette), 13f, Theme.TextFaint);
            what.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 14f), new Vector2(220f, 18f));
            var tick = Ui.Image(card.transform, "Chosen", Theme.Accent, 11f);
            tick.rectTransform.Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-12f, 18f), new Vector2(22f, 22f));
            var mark = Ui.Image(tick.transform, "Tick", Theme.OnAccent);
            mark.sprite = Theme.Icon("check");
            mark.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 14f));

            var button = ring.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            button.onClick.AddListener(() => {
                if (palette == Theme.Current) return;
                Audio.Sounds.Play(Audio.Sounds.Tick);
                Theme.Use(palette);
                Refresh();
            });
            Ui.Tip(ring, palette.name);
            tiles.Add((palette, ring, tick));
        }

        private static string Describe(Theme.Palette p) =>
            p == Theme.Default ? "Protobot's own greys and blues" : p == Theme.SuperDark ? "Near black, for dark rooms" : p == Theme.Light ? "Bright, for daylight"
            : p.fx >= 0 ? "Animated · " + Rarity(p) : (p.light ? "Light · " : "Dark · ") + Rarity(p);

        private static string Rarity(Theme.Palette p) {
            var item = Protobot.Online.Cosmetics.Find(p.id);
            return item == null ? "From a case" : item.rarity.ToString();
        }

        private void Refresh() {
            foreach (var (palette, ring, tick) in tiles) {
                var on = palette == Theme.Current;
                ring.color = on ? Theme.Accent : Theme.Border;
                tick.gameObject.SetActive(on);
            }
        }
    }
}
