using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using Protobot.Rendering;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Game {
    /// <summary>One thing that scored, where it is on the field (scoring lists them for the reveal).</summary>
    public class ScoredItem {
        public Vector3 point;       // world
        public int points;
        public string kind;         // "Red/blue pin halves", "Yellow pin halves", "Robot in the Midfield"
        public string where;        // "Left Quadrant goal", "Midfield Goal", "Midfield"
        public Pin pin;
        public Component piece;     // V2 (build 141): another game's piece (a High Stakes Ring), lit like a pin
    }

    /// <summary>V2: the end of a run, like a game's score screen: the camera circles the field, each thing that scored
    /// lights up blue in turn with its points over it, and the points lift off and fly into the total in the middle of
    /// the screen, which counts up as they land; then the breakdown (what scored and where) and the buttons appear.
    /// Any key or click skips to the end.</summary>
    public class ScoreReveal : MonoBehaviour {
        private static readonly Color Glow = new(0.3f, 0.65f, 1f, 1f);

        private SkillsGame game;
        private bool newBest;
        private RectTransform root, panel, totalRect, breakdown, buttons;
        private TextMeshProUGUI totalText;
        private readonly List<Flyer> flyers = new();
        private readonly List<Renderer> outlined = new();
        private float start, shown, target, pulse, tickTimer;
        private AudioSource ticker;
        private int landed;
        private bool done;
        private Vector3 fromFocus, fromAngles;
        private float fromDistance;

        private class Flyer {
            public ScoredItem item;
            public float at;                 // when it lights up (seconds after start)
            public RectTransform halo, label;
            public Vector2 launch;           // where the label was when it took off
            public bool lit, flying, arrived;
        }

        private const float LightFor = 0.35f, HoverFor = 0.45f, FlyFor = 0.65f, FirstAt = 1.3f;

        public static void Play(SkillsGame game, bool newBest) {
            var rect = Ui.Rect("Score Reveal", Interface.Interface.Root).Fill();
            rect.pivot = new Vector2(0.5f, 0.5f);
            var reveal = rect.gameObject.AddComponent<ScoreReveal>();
            reveal.game = game;
            reveal.newBest = newBest;
            reveal.root = rect;
            reveal.Build();
        }

        private void Build() {
            start = Time.unscaledTime;
            GameUi.HideHud();
            if (Motion.Sandbox.Instance != null) Motion.Sandbox.Instance.Follow = false;
            var camera = PivotCamera.Main;
            if (camera != null) {
                fromFocus = camera.transform.position;
                fromAngles = camera.transform.eulerAngles;
                fromDistance = camera.camera.transform.localPosition.z;
            }

            // The total, in a glass card at the top middle.
            panel = Online.OnlineWindow.GlassPanel(root, "Score", new Color(0.07f, 0.08f, 0.1f, 0.92f), 16f).rectTransform;   // V2 (build 177): 0.92 (0.72 let the field fight the text)
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
            panel.pivot = new Vector2(0.5f, 1f);
            panel.anchoredPosition = new Vector2(0f, -(Layout.TopBarBottom + 24f));
            panel.sizeDelta = new Vector2(560f, 0f);
            Ui.Column(panel, 4f, new RectOffset(28, 28, 18, 20)).childAlignment = TextAnchor.UpperCenter;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var title = Ui.Text(panel, "Title", game.ModeName.ToUpperInvariant() + "  ·  SCORE", 13f, new Color(1f, 1f, 1f, 0.6f), Theme.Medium, TextAlignmentOptions.Center);
            title.characterSpacing = 6f;
            title.Size(-1, 22f);
            totalText = Ui.Text(panel, "Total", "0", 96f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
            totalText.overflowMode = TextOverflowModes.Overflow;
            totalText.Size(-1, 110f);
            totalRect = totalText.rectTransform;
            breakdown = Ui.Rect("Breakdown", panel);
            Ui.Column(breakdown, 3f);
            breakdown.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            // V2 (Beta 2): two rows of two (four in one row ran past the card)
            buttons = Ui.Rect("Buttons", panel);
            Ui.Column(buttons, 8f, new RectOffset(0, 0, 12, 0));
            buttons.Size(-1, 108f);
            buttons.gameObject.SetActive(false);
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            // What scored, one after another: slow at first, then faster and faster.
            var items = game.score.items;
            var at = FirstAt;
            for (var i = 0; i < items.Count; i++) {
                flyers.Add(new Flyer { item = items[i], at = at });
                at += Mathf.Max(0.045f, 0.55f * Mathf.Pow(0.8f, i));
            }
            // The counting tick: its own 2D source so its pitch can climb.
            ticker = gameObject.AddComponent<AudioSource>();
            ticker.playOnAwake = false;
            ticker.spatialBlend = 0f;
            target = 0f;
        }

        private void Update() {
            if (game == null || SkillsGame.Current != game || game.state != SkillsGame.State.Results) {
                Destroy(gameObject);
                return;
            }
            var t = Time.unscaledTime - start;
            Orbit(t);
            var group = panel.GetComponent<CanvasGroup>();
            group.alpha = Mathf.Clamp01((t - 0.3f) / 0.4f);

            if (!done && Skipped()) SkipToEnd();

            var targetPoint = Local(RectTransformUtility.WorldToScreenPoint(null, totalRect.position));
            foreach (var f in flyers) {
                if (f.arrived || t < f.at) continue;
                var since = t - f.at;
                if (!f.lit) Light(f);
                var screen = Camera.main != null ? Camera.main.WorldToScreenPoint(f.item.point) : Vector3.zero;
                var behind = screen.z < 0f;
                var at = Local(screen);
                // The halo: grows in, then breathes while the points hover, then fades as they leave.
                var grow = Mathf.Clamp01(since / LightFor);
                var fade = 1f - Mathf.Clamp01((since - LightFor - HoverFor) / FlyFor);
                f.halo.gameObject.SetActive(!behind);
                f.halo.anchoredPosition = at;
                f.halo.localScale = Vector3.one * (0.4f + 0.6f * EaseOut(grow)) * (1f + 0.08f * Mathf.Sin(since * 9f));
                f.halo.GetComponent<Image>().color = new Color(Glow.r, Glow.g, Glow.b, 0.85f * fade);
                // The points: rise over it, then fly into the total.
                if (since < LightFor + HoverFor) {
                    var rise = EaseOut(Mathf.Clamp01(since / (LightFor + HoverFor)));
                    f.label.anchoredPosition = at + new Vector2(0f, 26f + 34f * rise);
                    f.label.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, EaseOut(Mathf.Clamp01(since / LightFor)));
                    f.label.gameObject.SetActive(!behind);
                    f.launch = f.label.anchoredPosition;
                }
                else {
                    var k = Mathf.Clamp01((since - LightFor - HoverFor) / FlyFor);
                    var e = k * k * (3f - 2f * k);
                    // A curve: up and over, into the number.
                    var control = Vector2.Lerp(f.launch, targetPoint, 0.35f) + new Vector2(0f, 160f);
                    var p = Vector2.Lerp(Vector2.Lerp(f.launch, control, e), Vector2.Lerp(control, targetPoint, e), e);
                    f.label.anchoredPosition = p;
                    f.label.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, e);
                    f.label.gameObject.SetActive(true);
                    if (k >= 1f) Land(f);
                }
            }

            // The total counts up a point at a time, a tick each, slowly at first and faster and faster as it climbs.
            if (shown < target) {
                tickTimer -= Time.unscaledDeltaTime;
                while (tickTimer <= 0f && shown < target) {
                    var final = Mathf.Max(1f, game.score.items.Sum(i => i.points));
                    var progress = Mathf.Clamp01(shown / final);
                    var step = Mathf.Max(1f, Mathf.Ceil((target - shown) / 40f));   // never far behind the flying points
                    shown = Mathf.Min(target, shown + step);
                    tickTimer += Mathf.Lerp(0.16f, 0.012f, Mathf.Pow(progress, 0.6f));
                    pulse = Mathf.Max(pulse, 0.3f);
                    Tick(progress);
                }
            }
            totalText.text = Mathf.RoundToInt(shown).ToString();
            pulse = Mathf.MoveTowards(pulse, 0f, Time.unscaledDeltaTime * 3f);
            totalRect.localScale = Vector3.one * (1f + 0.12f * pulse);
            totalText.color = Color.Lerp(Color.white, Glow, pulse);

            if (!done && flyers.All(f => f.arrived) && shown >= target && t > (flyers.Count > 0 ? flyers[^1].at + LightFor + HoverFor + FlyFor + 0.25f : 1.2f)) ShowBreakdown();
        }

        private void Light(Flyer f) {
            f.lit = true;
            var halo = Ui.Image(root, "Glow", Glow);
            halo.sprite = HaloSprite();
            halo.raycastTarget = false;
            f.halo = halo.rectTransform;
            f.halo.anchorMin = f.halo.anchorMax = new Vector2(0.5f, 0.5f);
            f.halo.sizeDelta = new Vector2(90f, 90f);
            f.halo.SetAsFirstSibling();
            var label = Ui.Text(root, "Points", "+" + f.item.points, 30f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
            label.overflowMode = TextOverflowModes.Overflow;
            label.outlineWidth = 0.18f;
            label.outlineColor = new Color32(20, 70, 160, 255);
            f.label = label.rectTransform;
            f.label.anchorMin = f.label.anchorMax = new Vector2(0.5f, 0.5f);
            f.label.sizeDelta = new Vector2(120f, 40f);
            Component lit = f.item.pin != null ? f.item.pin : f.item.piece;   // V2 (build 141)
            if (lit != null)
                foreach (var r in lit.GetComponentsInChildren<Renderer>()) {
                    OutlineFeature.SetOutline(r, true, Glow);
                    outlined.Add(r);
                }
            Audio.Sounds.Play(Audio.Sounds.Pop, 0.35f);
        }

        private void Land(Flyer f) {
            f.arrived = true;
            if (f.label != null) Destroy(f.label.gameObject);
            if (f.halo != null) Destroy(f.halo.gameObject);
            target += f.item.points;
            landed++;
            pulse = 1f;
        }

        private float lastTick;

        // A tick per point added, climbing in pitch as the total climbs (at most one every 15 ms, or it's a buzz).
        private void Tick(float progress) {
            if (ticker == null || Time.unscaledTime - lastTick < 0.015f) return;
            lastTick = Time.unscaledTime;
            ticker.pitch = Mathf.Lerp(0.9f, 1.7f, progress);
            ticker.PlayOneShot(Audio.Sounds.Tick, 0.75f);
        }

        private bool Skipped() {
            if (Time.unscaledTime - start < 0.4f) return false;
            var k = Keyboard.current;
            var m = Mouse.current;
            return (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame))
                   || (m != null && m.leftButton.wasPressedThisFrame && !buttons.gameObject.activeSelf);
        }

        private void SkipToEnd() {
            foreach (var f in flyers) {
                if (f.arrived) continue;
                if (!f.lit) Light(f);
                Land(f);
            }
            shown = target;
            ShowBreakdown();
        }

        // The camera: from where it was, round the field slowly.
        private void Orbit(float t) {
            var camera = PivotCamera.Main;
            if (camera == null || game.field == null) return;
            // Close, as if sitting just above the field walls looking down: about 61" out from the middle and 55" up
            // (the walls are ~70" out), round the middle.
            var focus = game.field.ToWorld(Vector2.zero, 4f);
            var blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 1.6f));
            var yaw = fromAngles.y + t * 8f;
            var angles = new Vector3(Mathf.LerpAngle(fromAngles.x, 40f, blend), yaw, 0f);
            camera.SetTransform(Vector3.Lerp(fromFocus, focus, blend), angles, Mathf.Lerp(fromDistance, -80f, blend));
        }

        // ---- the breakdown and the buttons

        private void ShowBreakdown() {
            if (done) return;
            done = true;
            var s = game.score;
            // V2 (build 177, Design/mockups/ScoreReveal.png): the card widens into two columns, what scored (a dot per
            // kind, count × value, points) and where (a bar per goal), then the best line and the buttons in one row.
            panel.sizeDelta = new Vector2(820f, 0f);
            totalText.alignment = TextAlignmentOptions.Center;
            if (s.match) {
                var verdict = s.red > s.blue ? "RED WINS" : s.blue > s.red ? "BLUE WINS" : "A TIE";
                var vc = s.red > s.blue ? new Color(0.86f, 0.22f, 0.25f) : s.blue > s.red ? new Color(0.1f, 0.48f, 0.88f) : new Color(0.45f, 0.47f, 0.52f);
                var chipRow = Ui.Rect("Verdict", breakdown);
                Ui.Row(chipRow, 0f).childAlignment = TextAnchor.MiddleCenter;
                chipRow.Size(-1, 30f);
                var chip = Ui.Image(chipRow, "Chip", vc, 6f);
                chip.Size(130f, 26f);
                var chipText = Ui.Text(chip.transform, "Label", verdict, 12f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
                chipText.characterSpacing = 3f;
                chipText.rectTransform.Fill();
                var both = Ui.Text(breakdown, "Both", $"<color=#F07A7D>{s.red}</color>  <alpha=#66>–</alpha>  <color=#6FB0F5>{s.blue}</color>", 30f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
                both.Size(-1, 40f);
            }
            var columns = Ui.Rect("Columns", breakdown);
            var columnsRow = Ui.Row(columns, 36f, new RectOffset(0, 0, 10, 4));
            columnsRow.childAlignment = TextAnchor.UpperLeft;
            columnsRow.childForceExpandHeight = false;
            var left = Ui.Rect("What scored", columns);
            Ui.Column(left, 0f);
            left.Size(-1, -1, 1f);
            var right = Ui.Rect("Where", columns);
            Ui.Column(right, 0f);
            right.Size(-1, -1, 1f);
            TextMeshProUGUI Caps(RectTransform parent, string words) {
                var h = Ui.Text(parent, "Heading", words, 11.5f, new Color(1f, 1f, 1f, 0.5f), Theme.SemiBold);
                h.characterSpacing = 3f;
                h.Size(-1, 30f);
                return h;
            }
            Color DotFor(string kind) {
                var k = kind.ToLowerInvariant();
                if (k.Contains("red")) return new Color(0.9f, 0.3f, 0.32f);
                if (k.Contains("blue")) return new Color(0.25f, 0.55f, 0.95f);
                if (k.Contains("yellow")) return new Color(0.98f, 0.78f, 0.25f);
                if (k.Contains("robot") || k.Contains("climb")) return new Color(0.2f, 0.6f, 1f);
                if (k.Contains("toggle") || k.Contains("corner")) return new Color(0.25f, 0.8f, 0.5f);
                return new Color(0.82f, 0.84f, 0.88f);
            }
            var delay = 0f;
            void Fade(Component c) {
                var fade = c.gameObject.AddComponent<FadeIn>();
                fade.delay = delay;
                delay += 0.1f;
            }
            Caps(left, "WHAT SCORED");
            if (s.items.Count == 0) {
                var none = Ui.Text(left, "None", "No points this time", Theme.FontBody, new Color(1f, 1f, 1f, 0.6f));
                none.Size(-1, 36f);
                Fade(none);
            }
            foreach (var group in s.items.GroupBy(i => i.kind)) {
                var each = group.First().points;
                var count = group.Count();
                var row = Ui.Rect("Row", left);
                Ui.Row(row, 10f).childAlignment = TextAnchor.MiddleLeft;
                row.Size(-1, 37f);
                var dot = Ui.Image(row, "Dot", DotFor(group.Key), 3f);
                dot.Size(10f, 10f);
                Ui.Text(row, "Label", group.Key, Theme.FontBody, Color.white, Theme.Medium).Size(-1, 36f, 1f);
                Ui.Text(row, "Count", count + " × " + each, Theme.FontSmall, new Color(1f, 1f, 1f, 0.55f), null, TextAlignmentOptions.MidlineRight).Size(80f, 36f);
                Ui.Text(row, "Points", group.Sum(g => g.points).ToString(), Theme.FontBody + 1f, Color.white, Theme.Bold, TextAlignmentOptions.MidlineRight).Size(48f, 36f);
                var line = Ui.Image(left, "Line", new Color(1f, 1f, 1f, 0.07f));
                line.Size(-1, 1f);
                Fade(row);
            }
            Caps(right, "WHERE");
            var places = s.items.Where(i => !string.IsNullOrEmpty(i.where)).GroupBy(i => i.where).OrderByDescending(p => p.Sum(i => i.points)).ToList();
            if (places.Count == 0) {
                var none = Ui.Text(right, "None", s.items.Count == 0 ? "Nothing on the goals yet" : "Points not on a goal", Theme.FontBody, new Color(1f, 1f, 1f, 0.6f));
                none.Size(-1, 36f);
                Fade(none);
            }
            var most = places.Count > 0 ? Mathf.Max(1, places.Max(p => p.Sum(i => i.points))) : 1;
            foreach (var place in places) {
                var points = place.Sum(i => i.points);
                var row = Ui.Rect("Row", right);
                Ui.Row(row, 8f).childAlignment = TextAnchor.MiddleLeft;
                row.Size(-1, 28f);
                Ui.Text(row, "Label", place.Key, Theme.FontBody, Color.white, Theme.Medium).Size(-1, 28f, 1f);
                Ui.Text(row, "Points", points.ToString(), Theme.FontBody + 1f, Color.white, Theme.Bold, TextAlignmentOptions.MidlineRight).Size(48f, 28f);
                var track = Ui.Image(right, "Track", new Color(1f, 1f, 1f, 0.1f), 2f);
                track.Size(-1, 4f);
                var bar = Ui.Image(track.transform, "Bar", Glow, 2f);
                bar.rectTransform.anchorMin = Vector2.zero;
                bar.rectTransform.anchorMax = new Vector2(points / (float)most, 1f);
                bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
                var gap = Ui.Rect("Gap", right);
                gap.Size(-1, 14f);
                Fade(row);
            }
            var placedText = game.field != null && game.field.HighStakes ? $"{s.scoredRedBlueHalves} red Rings scored, {s.placedCups} Mobile Goals in corners" : $"{s.placedPins} pins and {s.placedCups} cups placed";
            var divider = Ui.Image(breakdown, "Divider", new Color(1f, 1f, 1f, 0.08f));
            divider.Size(-1, 1f);

            buttons.gameObject.SetActive(true);
            buttons.gameObject.AddComponent<FadeIn>().delay = delay + 0.2f;
            foreach (Transform child in buttons) Destroy(child.gameObject);
            var layout = buttons.GetComponent<VerticalLayoutGroup>();
            if (layout != null) DestroyImmediate(layout);
            var footer = Ui.Row(buttons, 10f, new RectOffset(0, 0, 12, 0));
            footer.childAlignment = TextAnchor.MiddleLeft;
            buttons.Size(-1, 58f);
            var best = Ui.Text(buttons, "Best", (newBest ? "<color=#F5C451>New best!</color>  " : "Best " + game.best + "  ·  ") + placedText, Theme.FontSmall,
                new Color(1f, 1f, 1f, 0.6f), Theme.Medium);
            best.overflowMode = TextOverflowModes.Ellipsis;
            best.Size(-1, 44f, 1f);
            Button Ghost(string name, string label, System.Action click, float width) {
                var b = Ui.Button(buttons, name, label, click, false, Theme.Radius);
                b.targetGraphic.color = new Color(1f, 1f, 1f, 0.1f);
                b.gameObject.AddComponent<ThemeKeep>();
                foreach (var t in b.GetComponentsInChildren<TextMeshProUGUI>()) t.color = Color.white;
                b.Size(width, 44f);
                return b;
            }
            if (game.online) {   // V2: an online match goes back to its lobby (the host starts the next one)
                var lobby = Ui.Button(buttons, "Lobby", "Back to the lobby", game.Exit, true, Theme.Radius);
                lobby.Size(190f, 44f);
                Audio.Sounds.Play(Audio.Sounds.Pop, 0.5f);
                return;
            }
            var exit = Ghost("Exit", "Exit", game.Exit, 70f);
            exit.targetGraphic.color = Color.clear;
            if (Replays.Last != null) Ghost("Replay", "Watch replay", () => ReplayViewer.Open(Replays.Last), 140f);   // V2
            Ghost("Setup", "Change start", game.BackToSetup, 134f);
            var again = Ui.Button(buttons, "Again", "Run again", game.StartRunNextFrame, true, Theme.Radius);
            again.Size(130f, 44f);
            Audio.Sounds.Play(Audio.Sounds.Pop, 0.5f);
        }

        private void OnDestroy() {
            foreach (var r in outlined)
                if (r != null) OutlineFeature.SetOutline(r, false);
        }

        // ---- helpers

        private Vector2 Local(Vector2 screen) {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local);
            return local;
        }

        private static float EaseOut(float x) => 1f - (1f - x) * (1f - x);

        private static Sprite halo;

        // A soft round glow (bright middle, fading out).
        private static Sprite HaloSprite() {
            if (halo != null) return halo;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Glow" };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++) {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                    var a = Mathf.Clamp01(1f - d);
                    a = a * a * (0.6f + 0.4f * a);
                    var ring = Mathf.Exp(-Mathf.Pow((d - 0.55f) / 0.08f, 2f)) * 0.5f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a + ring) * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return halo = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Fades a row in after a delay.</summary>
        private class FadeIn : MonoBehaviour {
            public float delay;
            private float born;
            private CanvasGroup group;

            private void Start() {
                born = Time.unscaledTime;
                group = gameObject.GetOrAdd<CanvasGroup>();
                group.alpha = 0f;
            }

            private void Update() {
                var k = Mathf.Clamp01((Time.unscaledTime - born - delay) / 0.25f);
                group.alpha = k;
                if (k >= 1f) Destroy(this);
            }
        }
    }
}
