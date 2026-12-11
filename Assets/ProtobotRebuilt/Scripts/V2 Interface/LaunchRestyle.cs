using System.Collections.Generic;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2: the launch window (the original's home menu) in the new interface's colours, laid out as it was: the panel
    // and text in Theme's graphite, rows that light up under the mouse, the version and build number (BuildInfo)
    // instead of the original's "Beta 1.3.7", a play icon for Play game, recent builds by name (the path in a tip), and
    // "Report an Issue" opening the bug report (with the session's log) instead of the original project's GitHub.
    public class LaunchRestyle : MonoBehaviour {
        private Transform launch, splashPanel;
        private RectTransform cornerLinks, discordRow;

        // Join the Discord: just under the window's bottom edge, in its middle, shown with it.
        private void PlaceDiscord() {
            if (discordRow == null || !(splashPanel is RectTransform window)) return;
            var shown = window.gameObject.activeInHierarchy && HomeWindow.Instance == null;   // V2 (build 177): HomeWindow has its own
            if (discordRow.gameObject.activeSelf != shown) discordRow.gameObject.SetActive(shown);
            if (!shown) return;
            var corners = new Vector3[4];
            window.GetWorldCorners(corners);
            var bottom = (corners[0] + corners[3]) * 0.5f;
            discordRow.position = bottom - window.up * (10f * window.lossyScale.y);
        }   // V2 (build 158): Report a bug, Patch notes, Credits, bottom right of the screen
        private GameObject creditsPanel, recentBuilds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying) return;
            new GameObject("Launch Restyle").AddComponent<LaunchRestyle>();
        }

        private IEnumerator Start() {
            yield return null;   // after GameUi adds Play game
            var canvas = GameObject.Find("Launch Canvas");
            if (canvas == null) {
                Destroy(gameObject);
                yield break;
            }
            launch = canvas.transform;
            Apply();
        }

        private void Apply() {
            var splash = launch.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Splash Screen");
            splashPanel = splash;
            if (splash != null) Online.ProfileCard.Make(splash.gameObject);   // V2: your profile, bottom left
            if (splash != null) HomeWindow.Make(launch, splash);   // V2 (build 177): the home menu as designed
            // V2: the Multiplayer screen's look: a blurred, slowly drifting picture of the field behind, and the window
            // itself see-through (smoky glass with a light edge); its layout, picture and logo stay as they were.
            var tint = launch.Find("Background Tint");
            if (tint != null && tint.TryGetComponent(out Image tintImage)) {
                var holder = Ui.Rect("Blurred Background", launch).Fill();
                holder.SetSiblingIndex(tint.GetSiblingIndex());
                holder.gameObject.AddComponent<RectMask2D>();
                var picture = Online.Backgrounds.Blurred();
                if (picture != null) {
                    var raw = background = Ui.Rect("Picture", holder).gameObject.AddComponent<RawImage>();
                    backgroundFit = raw.gameObject.AddComponent<AspectRatioFitter>();
                    raw.texture = picture;
                    raw.raycastTarget = false;
                    var fit = backgroundFit;
                    fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                    fit.aspectRatio = (float)picture.width / picture.height;
                    raw.gameObject.AddComponent<Online.BackgroundDrift>();
                    tintImage.color = new Color(0.03f, 0.04f, 0.06f, 0.38f);
                }
            }
            if (splash != null && splash.TryGetComponent(out Image panel)) {
                panel.color = new Color(0.07f, 0.08f, 0.1f, 0.55f);
                var edge = panel.gameObject.GetOrAdd<Outline>();
                edge.effectColor = new Color(1f, 1f, 1f, 0.12f);
                edge.effectDistance = new Vector2(1f, -1f);
            }
            foreach (var text in launch.GetComponentsInChildren<TMP_Text>(true)) {
                if (text.name == "Version") {
                    text.text = Builds.BuildInfo.Display;
                    text.fontSize = Mathf.Min(text.fontSize, 15f);
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.overflowMode = TextOverflowModes.Overflow;
                }
                else if (text.name == "Title") text.color = Theme.TextDim;
                else if (text.name == "Legal Text") text.color = Theme.TextFaint;
                else if (text.color.r > 0.9f && text.color.g > 0.9f) text.color = Theme.Text;
            }
            foreach (var button in launch.GetComponentsInChildren<Button>(true)) Restyle(button);
            var buttons = launch.GetComponentsInChildren<Button>(true);
            var play = buttons.FirstOrDefault(b => b.name == "Play Game Button");
            if (play != null && play.transform.Find("Icon") is Transform playIcon && playIcon.TryGetComponent(out Image image)) {
                image.sprite = PlaySprite();
                image.color = Color.white;
            }
            var multiplayer = buttons.FirstOrDefault(b => b.name == "Multiplayer Button");
            if (multiplayer != null && multiplayer.transform.Find("Icon") is Transform peopleIcon && peopleIcon.TryGetComponent(out Image people)) {
                people.sprite = PeopleSprite();
                people.color = Color.white;
            }
            var report = buttons.FirstOrDefault(b => b.name == "Report Bugs Button");
            if (report != null) {
                var bug = launch.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Report Bug Button");
                if (bug != null && bug.TryGetComponent(out Image bugImage) && report.transform.Find("Icon") is Transform icon && icon.TryGetComponent(out Image reportImage))
                    reportImage.sprite = bugImage.sprite;
                var label = report.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = "Report a bug";
                report.onClick = new Button.ButtonClickedEvent();
                report.onClick.AddListener(() => Builds.CrashGuard.ReportDialog(false));
            }
            // V2: Patch Notes shows this version's notes (the original's button opened its own project's page).
            var notes = buttons.FirstOrDefault(b => b.name == "Patch Notes Button");
            if (notes != null) {
                notes.onClick = new Button.ButtonClickedEvent();
                notes.onClick.AddListener(PatchNotes.Open);
            }
            // V2: the credits name this version's work and what it's made from, under the original's.
            var credits = launch.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "Credits List");
            if (credits != null) {
                creditsPanel = credits.transform.parent.gameObject;
                recentBuilds = launch.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Builds Menu")?.gameObject;
            }
            if (credits != null && !credits.text.Contains("Rebuilt V2"))
                credits.text += "\n<line-height=125%>\n<line-height=100%><size=100%>Protobot Rebuilt V2:<line-height=100%>\n<size=65%>Crane | 11777C\n"
                                + "Parts: VEX-CAD library · Field: VEX Robotics\nUnity · DOTween · Velopack\n"
                                + "<size=55%>Not affiliated with or endorsed by VEX Robotics or the REC Foundation. VEX and V5 are trademarks of Innovation First, Inc.";
            Arrange(buttons);
        }

        // V2 (build 158, the owner's menu): the window lists Play (back to building), Open file, Multiplayer, Inventory
        // and Shop; Report a bug, Patch notes and Credits sit in the screen's bottom right corner; Join the Discord right
        // under the window. Play game is left out (the top bar's Play has it) and so is Watch a replay (File > Open replay…).
        private void Arrange(Button[] buttons) {
            Button Find(string name) => buttons.FirstOrDefault(b => b != null && b.name == name);
            var close = buttons.FirstOrDefault(b => b.name == "Close Button" && b.transform.parent.name == "Splash Screen");
            var create = Find("Create New Button");
            if (create != null) {
                var label = create.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = "Play";
                SetIcon((RectTransform)create.transform, PlaySprite());
                create.onClick = new Button.ButtonClickedEvent();
                create.onClick.AddListener(() => { if (close != null) close.onClick.Invoke(); });
                Ui.Tip(create, "Play", null, "Go to build mode with the build you have open.");
            }
            var open = Find("Open Button");
            if (open != null && open.GetComponentInChildren<TMP_Text>(true) is TMP_Text openLabel) openLabel.text = "Open file";
            var playGame = Find("Play Game Button");
            if (playGame != null) playGame.gameObject.SetActive(false);
            var inventory = Find("Inventory Button");
            if (inventory != null) SetIcon((RectTransform)inventory.transform, Chunky.Chest());
            var shop = Find("Shop Button");
            if (shop != null) SetIcon((RectTransform)shop.transform, Chunky.Gear());
            // Join the Discord: under the window, in its middle
            var discord = Find("Discord Button");
            if (discord != null && splashPanel != null) {
                // (the window masks its children: the button is the window's sibling, kept under it by PlaceDiscord)
                var rt = discordRow = (RectTransform)discord.transform;
                rt.SetParent(splashPanel.parent, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 1f);
                var label = discord.GetComponentInChildren<TMP_Text>(true);
                var height = open != null ? ((RectTransform)open.transform).rect.height : 20f;
                rt.sizeDelta = new Vector2(label != null ? label.preferredWidth + 52f : 200f, height);
                SetIcon(rt, ChatSprite());
                PlaceDiscord();
            }
            // the small links: a column in the screen's bottom right corner, shown with the menu
            cornerLinks = Ui.Rect("Corner Links", launch);
            cornerLinks.anchorMin = cornerLinks.anchorMax = cornerLinks.pivot = new Vector2(1f, 0f);
            cornerLinks.anchoredPosition = new Vector2(-28f, 24f);
            var y = 0f;
            var widest = 0f;
            foreach (var name in new[] { "Credits", "Patch Notes Button", "Report Bugs Button" }) {
                var b = Find(name);
                if (b == null) continue;
                var rt = (RectTransform)b.transform;
                rt.SetParent(cornerLinks, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
                var label = b.GetComponentInChildren<TMP_Text>(true);
                var width = label != null ? label.preferredWidth + 52f : rt.sizeDelta.x;
                rt.sizeDelta = new Vector2(width, rt.sizeDelta.y);
                rt.anchoredPosition = new Vector2(0f, y);
                y += rt.sizeDelta.y + 4f;
                widest = Mathf.Max(widest, width);
            }
            cornerLinks.sizeDelta = new Vector2(widest, y);
            cornerLinks.gameObject.SetActive(splashPanel != null && splashPanel.gameObject.activeInHierarchy);
        }

        private static void Restyle(Button button) {
            if (button.name.StartsWith("Close Button")) return;
            if (button.targetGraphic is Image image) image.color = Color.white;
            var colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0f);
            colors.selectedColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.12f);   // V2: see-through like the panel
            colors.pressedColor = new Color(1f, 1f, 1f, 0.2f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.transition = Selectable.Transition.ColorTint;
        }

        // Recent builds: the list is remade when the window opens, so its names are tidied as they come.
        private float next;

        private RawImage background;
        private AspectRatioFitter backgroundFit;
        private bool menuShown;

        // V2: going back to the home menu with a build open shows that build, blurred, behind the menu (you haven't
        // left it); with nothing built, the field picture.
        private void ChooseBackground() {
            if (background == null) return;
            var parts = 0;
            foreach (var saved in FindObjectsByType<SavedObject>(FindObjectsSortMode.None))
                if (saved.gameObject.activeInHierarchy && saved.gameObject.layer != LayerMask.NameToLayer("Deleted")) parts++;
            var picture = parts > 0 ? Online.Backgrounds.BlurredView(PivotCamera.Main != null ? PivotCamera.Main.camera : Camera.main) : null;
            if (picture == null) picture = Online.Backgrounds.Blurred();
            if (picture == null) return;
            background.texture = picture;
            backgroundFit.aspectRatio = (float)picture.width / picture.height;
        }

        private void Update() {
            // V2: the 3D view isn't drawn while the home menu covers it (looked at once first, for its background).
            if (splashPanel != null) {
                var shown = splashPanel.gameObject.activeInHierarchy;
                if (shown && !menuShown) ChooseBackground();
                var links = shown && HomeWindow.Instance == null;   // V2 (build 177): HomeWindow has its own corner links
                if (cornerLinks != null && cornerLinks.gameObject.activeSelf != links) cornerLinks.gameObject.SetActive(links);
                PlaceDiscord();
                menuShown = shown;
                Online.ViewHider.Set(this, shown);
            }
            // V2: the credits are longer now: the recent builds step aside while they show.
            if (creditsPanel != null && recentBuilds != null && recentBuilds.activeSelf == creditsPanel.activeInHierarchy) recentBuilds.SetActive(!creditsPanel.activeInHierarchy);
            if (launch == null || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.3f;
            LayOutMenu();
            foreach (var button in launch.GetComponentsInChildren<Button>()) {
                if (!button.name.StartsWith("IconTextButtonBUILD")) continue;
                var label = button.GetComponentInChildren<TMP_Text>();
                if (label == null || button.GetComponent<TipSource>() != null) continue;
                var path = label.text;
                Restyle(button);
                if (path.Contains("/") || path.Contains("\\") || path.EndsWith(".pbb")) {
                    label.text = Path.GetFileNameWithoutExtension(path);
                    Ui.Tip(button, label.text, null, path);
                }
                else button.gameObject.AddComponent<TipSource>().title = path;
            }
        }

        // V2 (polish): the menu's rows evenly spaced in one order (the original's last rows were 20 px apart, the
        // added ones 25), and their own icons for Watch a replay and Join the Discord (both had the folder's).
        private static readonly string[] MenuOrder = {
            "Create New Button", "Open Button", "Multiplayer Button", "Inventory Button", "Shop Button",   // V2 (build 158)
        };
        private float buildsBaseY = float.NaN;

        private void LayOutMenu() {
            Transform list = null;
            var rows = new List<RectTransform>();
            foreach (var name in MenuOrder) {
                var row = launch.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == name && b.transform.parent.name == "Other Options");
                if (row == null) continue;
                list = row.transform.parent;
                rows.Add((RectTransform)row.transform);
            }
            if (rows.Count == 0) return;
            // V2 (build 158): rows at the original's spacing; the recent builds come up under the last one
            const float Top = -30f, Step = 23.1f;
            var Bottom = Top - (rows.Count - 1) * Step;
            var step = Step;
            if (list != null && list.parent != null && list.parent.Find("Builds Menu") is RectTransform recent) {
                if (float.IsNaN(buildsBaseY)) buildsBaseY = recent.anchoredPosition.y;
                var at = new Vector2(recent.anchoredPosition.x, buildsBaseY + (Bottom + 215f));
                if (recent.anchoredPosition != at) recent.anchoredPosition = at;
            }
            for (var i = 0; i < rows.Count; i++) {
                var at = new Vector2(rows[i].anchoredPosition.x, Top - i * step);
                if (rows[i].anchoredPosition != at) rows[i].anchoredPosition = at;
            }

        }

        private static void SetIcon(RectTransform row, Sprite sprite) {
            if (row == null || !(row.Find("Icon") is Transform icon) || !icon.TryGetComponent(out Image image) || image.sprite == sprite) return;
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
        }

        private static Sprite replaySprite, chatSprite;

        // A white 64 px glyph from an inside-distance function (pixels, negative outside), anti-aliased.
        internal static Sprite Glyph(string name, System.Func<Vector2, float> inside) {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = name };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(inside(new Vector2(x + 0.5f, y + 0.5f)) + 0.5f) * 255));
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // Watch a replay: a ring going round (an arrowhead on it) with a play triangle inside.
        internal static Sprite ReplaySprite() => replaySprite != null ? replaySprite : replaySprite = Glyph("Replay icon", p => {
            var c = new Vector2(32f, 32f);
            var d = p - c;
            var ring = 4f - Mathf.Abs(d.magnitude - 25f);
            var angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            if (angle > 95f && angle < 140f) ring = -1f;   // the ring's gap, where the arrowhead is
            Vector2 a = new(c.x - 30f, c.y + 22f), b = new(c.x - 10f, c.y + 34f), e = new(c.x - 14f, c.y + 12f);
            float Edge(Vector2 u, Vector2 v) => Vector2.Dot(p - u, new Vector2(v.y - u.y, u.x - v.x).normalized);
            var head = Mathf.Max(Mathf.Min(Edge(a, b), Mathf.Min(Edge(b, e), Edge(e, a))), Mathf.Min(-Edge(a, b), Mathf.Min(-Edge(b, e), -Edge(e, a))));
            Vector2 t1 = new(26f, 20f), t2 = new(26f, 44f), t3 = new(45f, 32f);
            float TEdge(Vector2 u, Vector2 v) => Vector2.Dot(p - u, new Vector2(v.y - u.y, u.x - v.x).normalized);
            var tri = Mathf.Min(TEdge(t1, t2), Mathf.Min(TEdge(t2, t3), TEdge(t3, t1)));
            tri = Mathf.Max(tri, Mathf.Min(-TEdge(t1, t2), Mathf.Min(-TEdge(t2, t3), -TEdge(t3, t1))));
            return Mathf.Max(ring, Mathf.Max(head, tri));
        });

        // Join the Discord: a speech bubble with three dots.
        internal static Sprite ChatSprite() => chatSprite != null ? chatSprite : chatSprite = Glyph("Chat icon", p => {
            // A rounded rectangle 52 x 36 (corners 10) above a small tail at its bottom left.
            var q = new Vector2(Mathf.Abs(p.x - 32f), Mathf.Abs(p.y - 36f)) - new Vector2(26f - 10f, 18f - 10f);
            var box = 10f - (Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f));
            Vector2 a = new(14f, 20f), b = new(28f, 20f), e = new(12f, 6f);
            float Edge(Vector2 u, Vector2 v) => Vector2.Dot(p - u, new Vector2(v.y - u.y, u.x - v.x).normalized);
            var tail = Mathf.Min(Edge(a, b), Mathf.Min(Edge(b, e), Edge(e, a)));
            tail = Mathf.Max(tail, Mathf.Min(-Edge(a, b), Mathf.Min(-Edge(b, e), -Edge(e, a))));
            var shape = Mathf.Max(box, tail);
            // the three dots cut out
            foreach (var x in new[] { 20f, 32f, 44f }) shape = Mathf.Min(shape, Vector2.Distance(p, new Vector2(x, 36f)) - 4f);
            return shape;
        });

        private static Sprite play, peopleSprite;

        // Two people (heads and shoulders), for Multiplayer.
        internal static Sprite PeopleSprite() {
            if (peopleSprite != null) return peopleSprite;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "People icon" };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++) {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    var alpha = 0f;
                    // Back person (right, a little smaller), then the front one over it with a gap round it.
                    var back = Person(p, new Vector2(41f, 0f), 0.82f);
                    var front = Person(p, new Vector2(25f, 0f), 1f);
                    var gap = Person(p, new Vector2(25f, 0f), 1f) - 3f;
                    alpha = Mathf.Max(Mathf.Clamp01(front + 0.5f), Mathf.Clamp01(back + 0.5f) * Mathf.Clamp01(-gap + 0.5f));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return peopleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // Inside distance (pixels, negative outside) of a head over shoulders centred at x = at.x.
        internal static float Person(Vector2 p, Vector2 at, float scale) {
            var head = 9f * scale - Vector2.Distance(p, new Vector2(at.x, 40f * scale + 6f));
            var shoulderCentre = new Vector2(at.x, 8f);
            var body = 17f * scale - Vector2.Distance(p, shoulderCentre);
            body = Mathf.Min(body, p.y - 8f);   // the flat bottom
            body = Mathf.Min(body, 27f * scale - p.y + 1f);
            return Mathf.Max(head, body);
        }

        // A white play triangle, like the menu's other glyphs.
        internal static Sprite PlaySprite() {
            if (play != null) return play;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Play icon" };
            var pixels = new Color32[size * size];
            Vector2 a = new(18f, 10f), b = new(18f, 54f), c = new(56f, 32f);
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++) {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    // Distance inside the triangle (negative outside), anti-aliased over a pixel.
                    float Edge(Vector2 u, Vector2 v) {
                        var n = new Vector2(v.y - u.y, u.x - v.x).normalized;
                        return Vector2.Dot(p - u, n);
                    }
                    var inside = Mathf.Min(Edge(a, b), Mathf.Min(Edge(b, c), Edge(c, a)));
                    var alpha = Mathf.Clamp01(inside + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return play = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
