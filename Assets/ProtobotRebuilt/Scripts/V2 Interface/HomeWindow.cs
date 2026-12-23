using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    /// <summary>
    /// V2 (build 177): the home menu as the approved design draws it (Design/mockups/Main.png): one window, the original's
    /// picture and logo on the left with the version and What's new, and on the right a welcome, Start building, Drive a
    /// robot and Sample robots side by side (build 197), Open file, Multiplayer, Inventory, Shop and the recent builds; Join the Discord under it, Report a bug / Patch notes /
    /// Credits in the bottom right corner and the players online in the top right. The original launch window stays
    /// (its buttons and lists do the work and other code watches it) but is see-through and can't be clicked: this
    /// window is shown exactly while it is. Colors are Theme's, so themes restyle it.
    /// </summary>
    public class HomeWindow : MonoBehaviour {
        private const float W = 1056f, H = 712f, LeftW = 408f, Pad = 38f;

        private Transform launch;
        private GameObject splash;
        private RectTransform root, window, recent, corner, discord, onlinePill;
        private TextMeshProUGUI welcome, player, multiplayerMeta, shopMeta, onlineText;
        private readonly List<GameObject> recentRows = new();
        private string recentKey;
        private float next;

        public static HomeWindow Instance { get; private set; }

        /// <summary>The home menu is up (and not covered by the Multiplayer screen).</summary>
        public static bool Shown => Instance != null && Instance.root != null && Instance.root.gameObject.activeSelf;

        public static void Make(Transform launch, Transform splash) {
            if (Instance != null || Interface.Root == null || splash == null) return;
            var go = new GameObject("Home Window");
            Instance = go.AddComponent<HomeWindow>();
            Instance.launch = launch;
            Instance.splash = splash.gameObject;
            Instance.Build();
        }

        private void Build() {
            // The original window: still there, drawn invisible and not clickable.
            var group = splash.GetOrAdd<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            root = Ui.Rect("Home Window", Interface.Root).Fill();
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            var home = splash.GetComponentInParent<Canvas>()?.rootCanvas;
            canvas.sortingOrder = (home != null ? home.sortingOrder : 20) + 1;
            root.gameObject.AddComponent<GraphicRaycaster>();
            // build 177: a theme from a case moves behind the window (nothing while the theme has no background)
            ((RectTransform)ThemeFx.Background(root, 0.85f).transform).Fill();

            // ---- the window
            window = Ui.Rect("Window", root).Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(W, H));
            var shadow = Ui.Image(window, "Shadow", new Color(0f, 0f, 0f, 0.22f), 22f);
            shadow.rectTransform.Fill(-4f, -2f, -4f, -10f);
            shadow.gameObject.AddComponent<ThemeKeep>();
            var back = Ui.Image(window, "Back", Theme.Panel, Theme.RadiusWindow, true);
            back.rectTransform.Fill();
            var edge = back.gameObject.AddComponent<Outline>();
            edge.effectColor = Theme.Border;
            edge.effectDistance = new Vector2(1f, -1f);

            BuildPicture();
            BuildRight();
            BuildCorner();
            Refresh(true);
        }

        // The left pane: the original's splash picture, cut to the window's rounded left side, logo, version, What's new.
        private void BuildPicture() {
            var mask = Ui.Image(window, "Picture", Color.white, Theme.RadiusWindow);
            mask.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(LeftW + Theme.RadiusWindow * 2f, H));
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            mask.gameObject.AddComponent<ThemeKeep>();
            // (the mask is wider than the pane: its right corners are hidden under the right side's panel)
            var clip = Ui.Rect("Clip", mask.transform).Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(LeftW, H));
            clip.gameObject.AddComponent<RectMask2D>();
            var sprite = FindSprite("Splash Background 1.3.7");
            var picture = Ui.Image(clip, "Image", Color.white);
            picture.sprite = sprite;
            picture.preserveAspect = false;
            var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = sprite != null ? sprite.rect.width / sprite.rect.height : 1f;
            // a dark wash at the bottom so the version reads on any picture
            var wash = Ui.Image(clip, "Wash", new Color(0f, 0f, 0f, 0.6f));
            wash.sprite = Theme.FadeUp;
            wash.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(LeftW, 170f));
            var logo = Ui.Image(clip, "Logo", Color.white);
            logo.sprite = FindSprite("Text Logo White Transparent");
            logo.preserveAspect = true;
            logo.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -30f), new Vector2(170f, 40f));
            var version = Ui.Text(clip, "Version", Builds.BuildInfo.Display, 14.5f, new Color(1f, 1f, 1f, 0.92f), Theme.Medium);
            version.textWrappingMode = TextWrappingModes.NoWrap;
            version.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(34f, 28f), new Vector2(240f, 22f));
            var whatsNew = Ui.Button(clip, "What's New", null, PatchNotes.Open, false, Theme.Radius);
            ((Image)whatsNew.targetGraphic).color = new Color(1f, 1f, 1f, 0f);
            var row = Ui.Rect("Row", whatsNew.transform).Fill();
            Ui.Row(row, 4f, new RectOffset(8, 6, 0, 0), TextAnchor.MiddleRight);
            var label = Ui.Text(row, "Label", "What's new", 14.5f, new Color(1f, 1f, 1f, 0.92f), Theme.Medium);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var chev = Ui.Image(row, "Chevron", new Color(1f, 1f, 1f, 0.92f));
            chev.sprite = Theme.Icon("chevron-right");
            chev.Size(14f, 14f);
            ((RectTransform)whatsNew.transform).Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 22f), new Vector2(130f, 34f));
            foreach (var g in clip.GetComponentsInChildren<Graphic>()) g.gameObject.GetOrAdd<ThemeKeep>();
        }

        private void BuildRight() {
            var right = Ui.Rect("Right", window);
            right.anchorMin = new Vector2(0f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.offsetMin = new Vector2(LeftW + Pad, 0f);
            right.offsetMax = new Vector2(-Pad, 0f);
            var width = W - LeftW - Pad * 2f;

            welcome = Ui.Text(right, "Welcome", Builds.Newcomer.FirstLaunch ? "Welcome to Protobot" : "Welcome back", 15.5f, Theme.TextDim, Theme.Regular);
            welcome.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -40f), new Vector2(width - 60f, 22f));
            player = Ui.Text(right, "Name", "", 29f, Theme.Text, Theme.Bold);
            player.textWrappingMode = TextWrappingModes.NoWrap;
            player.overflowMode = TextOverflowModes.Ellipsis;
            player.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -66f), new Vector2(width - 60f, 38f));
            var close = Ui.IconButton(window, "Close", Theme.Icon("x"), Close, 36f, 20f);
            ((RectTransform)close.transform).Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -24f), new Vector2(36f, 36f));
            close.transform.Find("Icon").GetComponent<Image>().color = Theme.TextDim;

            // Start building: the main action, filled.
            var start = Row(right, "Start building", "play", "New build", 128f, width, Close, true);
            var newBuild = start.transform.Find("Meta").GetComponent<TextMeshProUGUI>();
            var newButton = newBuild.gameObject.AddComponent<Button>();
            newButton.transition = Selectable.Transition.None;
            newButton.onClick.AddListener(NewBuild);
            newBuild.raycastTarget = true;

            // V2 (build 197): a robot to drive with one click, and the samples to open
            Half(right, "Drive a robot", "gamepad-2", 193f, 0f, (width - 10f) / 2f, () => Game.SampleDrive.Begin(Builds.SampleRobots.Clawbot));
            Half(right, "Sample robots", "bot", 193f, (width + 10f) / 2f, (width - 10f) / 2f, SamplesWindow.Open);

            Row(right, "Open file", "folder-open", Application.platform == RuntimePlatform.OSXPlayer ? "Cmd+O" : "Ctrl+O", 258f, width, () => PressOriginal("Open Button"));
            multiplayerMeta = Row(right, "Multiplayer", "users", "", 308f, width, () => PressOriginal("Multiplayer Button"))
                .transform.Find("Meta").GetComponent<TextMeshProUGUI>();
            Row(right, "Inventory", "package", "", 358f, width, () => PressOriginal("Inventory Button"));
            shopMeta = Row(right, "Shop", "shopping-bag", "", 408f, width, () => PressOriginal("Shop Button"))
                .transform.Find("Meta").GetComponent<TextMeshProUGUI>();

            var divider = Ui.Image(right, "Divider", Theme.Divider);
            divider.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -472f), new Vector2(width, 1f));
            var heading = Ui.Text(right, "Recent Heading", "RECENT BUILDS", 12.5f, Theme.TextFaint, Theme.SemiBold);
            heading.characterSpacing = 6f;
            heading.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -487f), new Vector2(300f, 22f));
            recent = Ui.Rect("Recent", right).Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -516f), new Vector2(width, 150f));
            var legal = Ui.Text(right, "Legal", "Not an official VEX product. VEX is a trademark of Innovation First.", 12.5f, Theme.TextFaint);
            legal.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 22f), new Vector2(width - 14f, 20f));
        }

        // A menu row: icon, label, a faint note on the right; filled with the accent for the main action.
        private Button Row(RectTransform parent, string label, string icon, string meta, float top, float width, Action onClick, bool main = false) {
            var height = main ? 55f : 48f;
            var button = Ui.Button(parent, label, null, onClick, main, Theme.Radius);
            var image = (Image)button.targetGraphic;
            ((RectTransform)button.transform).Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -top), new Vector2(width, height));
            if (!main) {
                image.color = new Color(Theme.Hover.r, Theme.Hover.g, Theme.Hover.b, 0f);
                button.transition = Selectable.Transition.None;
                var tint = button.gameObject.AddComponent<HoverTint>();
                tint.target = image;
                tint.hover = Theme.Hover;
            }
            var fore = main ? Theme.OnAccent : Theme.Text;
            var glyph = Ui.Image(button.transform, "Icon", main ? Theme.OnAccent : Theme.TextDim);
            glyph.sprite = Theme.Icon(icon);
            glyph.raycastTarget = false;
            glyph.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(main ? 20f : 14f, 0f), new Vector2(20f, 20f));
            var text = Ui.Text(button.transform, "Label", label, main ? 17.5f : 16.5f, fore, Theme.SemiBold);
            text.raycastTarget = false;
            text.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(main ? 54f : 50f, 0f), new Vector2(width - 220f, height));
            var note = Ui.Text(button.transform, "Meta", meta, 14f, main ? new Color(Theme.OnAccent.r, Theme.OnAccent.g, Theme.OnAccent.b, 0.92f) : Theme.TextFaint,
                main ? Theme.SemiBold : Theme.Regular, TextAlignmentOptions.MidlineRight);
            note.raycastTarget = false;
            note.textWrappingMode = TextWrappingModes.NoWrap;
            note.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(170f, height));
            return button;
        }

        // V2 (build 197): two raised buttons sharing a line, for what a newcomer can do without building first.
        private static void Half(RectTransform parent, string label, string icon, float top, float left, float width, Action onClick) {
            var button = Ui.Button(parent, label, null, onClick, false, Theme.Radius);
            ((RectTransform)button.transform).Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(left, -top), new Vector2(width, 50f));
            var glyph = Ui.Image(button.transform, "Icon", Theme.TextDim);
            glyph.sprite = Theme.Icon(icon);
            glyph.raycastTarget = false;
            glyph.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(20f, 20f));
            var text = Ui.Text(button.transform, "Label", label, 16.5f, Theme.Text, Theme.SemiBold);
            text.raycastTarget = false;
            text.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(width - 60f, 50f));
        }

        private void BuildCorner() {
            // Join the Discord: a pill under the window
            var d = Ui.Button(root, "Join the Discord", null, () => Application.OpenURL(LegalDocs.DiscordUrl), false, Theme.RadiusPanel);
            discord = (RectTransform)d.transform;
            discord.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, 24f - H / 2f - 26f), new Vector2(242f, 48f));
            Pill(d, "message-square", "Join the Discord");

            // Report a bug · Patch notes · Credits: one glass bar in the bottom right corner
            var bar = Ui.Image(root, "Corner Links", Theme.Panel, 12f, true);
            corner = bar.rectTransform;
            corner.Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 30f), new Vector2(590f, 54f));
            var row = Ui.Rect("Row", corner).Fill();
            Ui.Row(row, 4f, new RectOffset(8, 8, 7, 7), TextAnchor.MiddleCenter);
            var links = new (string icon, string label, Action action)[] {
                ("bug", "Report a bug", () => Builds.CrashGuard.ReportDialog(false)),
                ("sparkles", "Suggest a feature", () => Builds.CrashGuard.ReportDialog(true, true)),   // V2 (build 200)
                ("file-text", "Patch notes", PatchNotes.Open),
                ("info", "Credits", ShowCredits),
            };
            var total = 16f;
            foreach (var (icon, label, action) in links) {
                var b = Ui.Button(row, label, null, action, false, Theme.Radius);
                ((Image)b.targetGraphic).color = new Color(Theme.Hover.r, Theme.Hover.g, Theme.Hover.b, 0f);
                b.transition = Selectable.Transition.None;
                var tint = b.gameObject.AddComponent<HoverTint>();
                tint.target = (Image)b.targetGraphic;
                tint.hover = Theme.Hover;
                var w = Pill(b, icon, label, 15f);
                b.Size(w, 40f);
                total += w + 4f;
            }
            corner.sizeDelta = new Vector2(total, 54f);

            // the players online, top right
            var pill = Ui.Image(root, "Players Online", Theme.Panel, 22f, true);
            onlinePill = pill.rectTransform;
            onlinePill.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(170f, 40f));
            var dot = Ui.Image(onlinePill, "Dot", Theme.Success);
            dot.sprite = Theme.Circle;
            dot.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(9f, 9f));
            onlineText = Ui.Text(onlinePill, "Count", "", 15f, Theme.TextDim);
            onlineText.textWrappingMode = TextWrappingModes.NoWrap;
            onlineText.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(200f, 40f));
        }

        // An icon and a label in the middle of a button; returns the width it needs.
        private static float Pill(Button button, string icon, string label, float size = 16f) {
            var row = Ui.Rect("Content", button.transform).Fill();
            var layout = Ui.Row(row, 8f, new RectOffset(14, 16, 0, 0), TextAnchor.MiddleCenter);
            layout.childForceExpandWidth = false;
            var glyph = Ui.Image(row, "Icon", Theme.TextDim);
            glyph.sprite = Theme.Icon(icon);
            glyph.raycastTarget = false;
            glyph.Size(size + 2f, size + 2f);
            var text = Ui.Text(row, "Label", label, size, Theme.Text, Theme.Medium);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.Size(text.preferredWidth + 2f, 30f);
            return text.preferredWidth + size + 2f + 8f + 30f + 2f;
        }

        // ------------------------------------------------------------------ actions

        private void Close() {
            var close = splash.transform.Find("Close Button");
            if (close != null && close.TryGetComponent(out Button b)) b.onClick.Invoke();
        }

        private void NewBuild() {
            Audio.Sounds.Play(Audio.Sounds.Tick);
            var button = GameObject.Find("File Menu")?.transform.Find("New Button");
            Close();
            if (button != null && button.TryGetComponent(out Button b)) b.onClick.Invoke();
        }

        private void PressOriginal(string name) {
            var button = splash.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == name);
            if (button != null) button.onClick.Invoke();
        }

        private void ShowCredits() {
            var list = splash.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "Credits List");
            var dialog = Dialog.Open("Credits", new Vector2(620f, 640f));
            var scroll = Ui.Rect("Scroll", dialog.Body).Fill();
            scroll.gameObject.AddComponent<RectMask2D>();
            var text = Ui.Text(scroll, "Credits", list != null ? list.text : "", 16f, Theme.Text);
            text.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(560f, 2000f));
            text.alignment = TextAlignmentOptions.Top;
            if (list != null) text.styleSheet = list.styleSheet;
            var sr = scroll.gameObject.AddComponent<ScrollRect>();
            sr.CatchScroll();   // V2 (build 183): the wheel reaches it
            sr.content = text.rectTransform;
            sr.horizontal = false;
            sr.scrollSensitivity = 30f;
            sr.movementType = ScrollRect.MovementType.Clamped;
            text.rectTransform.sizeDelta = new Vector2(560f, Mathf.Max(text.preferredHeight + 20f, 400f));
            Ui.Button(dialog.Footer, "Done", "Done", dialog.Close, true).Size(110f, 38f);
        }

        // ------------------------------------------------------------------ live

        private void Update() {
            if (splash == null) return;
            var show = splash.activeInHierarchy && !Online.OnlineWindow.IsOpen;
            if (root.gameObject.activeSelf != show) {
                root.gameObject.SetActive(show);
                if (show) Refresh(true);
            }
            if (show && Time.unscaledTime > next) {
                next = Time.unscaledTime + 1f;
                Refresh(false);
            }
        }

        private void Refresh(bool all) {
            var name = Online.OnlineServices.Name;
            player.text = string.IsNullOrEmpty(name) ? "Builder" : name;
            var online = Online.Presence.Online;
            multiplayerMeta.text = online > 0 ? online.ToString("N0") + " online" : "";
            onlinePill.gameObject.SetActive(online >= 0);
            if (online >= 0) {
                onlineText.text = online == 1 ? "<b>1</b> player online" : "<b>" + online.ToString("N0") + "</b> players online";
                onlinePill.sizeDelta = new Vector2(onlineText.preferredWidth + 56f, 40f);
            }
            shopMeta.text = Online.Cosmetics.Gears > 0 ? Online.Cosmetics.Gears.ToString("N0") + " Gears" : "";
            RefreshRecent();
        }

        // The recent builds (the original list's own paths), three shown; each opens through the original's row.
        private void RefreshRecent() {
            var list = splash.GetComponentsInChildren<Protobot.UI.BuildsListUI>(true).FirstOrDefault();
            var paths = list != null ? list.GetPaths() : new List<string>();
            var key = string.Join("|", paths);
            if (key == recentKey) return;
            recentKey = key;
            foreach (var r in recentRows) Destroy(r);
            recentRows.Clear();
            var width = recent.rect.width > 1f ? recent.rect.width : W - LeftW - Pad * 2f;
            if (paths.Count == 0) {
                var none = Ui.Text(recent, "None", "Builds you open or save show up here.", 15f, Theme.TextFaint);
                none.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -6f), new Vector2(width, 30f));
                recentRows.Add(none.gameObject);
                return;
            }
            for (var i = 0; i < Mathf.Min(3, paths.Count); i++) {
                var path = paths[i];
                var b = Ui.Button(recent, "Recent " + i, null, () => OpenRecent(path), false, Theme.Radius);
                var image = (Image)b.targetGraphic;
                image.color = new Color(Theme.Hover.r, Theme.Hover.g, Theme.Hover.b, 0f);
                b.transition = Selectable.Transition.None;
                var tint = b.gameObject.AddComponent<HoverTint>();
                tint.target = image;
                tint.hover = Theme.Hover;
                ((RectTransform)b.transform).Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -i * 50f), new Vector2(width, 48f));
                var chip = Ui.Image(b.transform, "Icon Back", Theme.PanelRaised, 7f);
                chip.raycastTarget = false;
                chip.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(30f, 30f));
                var glyph = Ui.Image(chip.transform, "Icon", Theme.TextDim);
                glyph.sprite = Theme.Icon("box");
                glyph.raycastTarget = false;
                glyph.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
                var label = Ui.Text(b.transform, "Label", Path.GetFileNameWithoutExtension(path), 16f, Theme.Text, Theme.Medium);
                label.raycastTarget = false;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(54f, 0f), new Vector2(width - 190f, 48f));
                var when = Ui.Text(b.transform, "When", Ago(path), 14f, Theme.TextFaint, Theme.Regular, TextAlignmentOptions.MidlineRight);
                when.raycastTarget = false;
                when.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(130f, 48f));
                Ui.Tip(b, label.text, null, path);
                recentRows.Add(b.gameObject);
            }
        }

        private void OpenRecent(string path) {
            var row = splash.GetComponentsInChildren<Protobot.UI.BuildDisplayUI>(true).FirstOrDefault(d => d.buildPath == path);
            if (row != null && row.TryGetComponent(out Button b)) {
                b.onClick.Invoke();
                return;
            }
            if (row != null) row.LoadBuild();
        }

        private static string Ago(string path) {
            DateTime time;
            try { time = File.GetLastWriteTime(path); } catch { return ""; }
            var span = DateTime.Now - time;
            if (span.TotalMinutes < 1) return "Just now";
            if (span.TotalMinutes < 60) return (int)span.TotalMinutes + " min ago";
            if (span.TotalHours < 24) return (int)span.TotalHours + (span.TotalHours < 2 ? " hour ago" : " hours ago");
            if (span.TotalDays < 2) return "Yesterday";
            if (span.TotalDays < 7) return time.ToString("dddd", System.Globalization.CultureInfo.InvariantCulture);
            return time.ToString("MMM d", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static Sprite FindSprite(string name) =>
            Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s => s.name == name);

        private void OnDestroy() {
            if (Instance == this) Instance = null;
        }
    }
}
