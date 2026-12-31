using System.Collections.Generic;
using System.Globalization;
using Protobot.Motion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 95): the advanced view (View > Advanced view, Settings > Preferences): the robot's centre of gravity
    // (the black-and-white marker, a dashed line down to the floor), the area it stands on (the outline under its
    // wheels; red when the centre of gravity is outside it), and a card with how hard it can speed up, brake and turn
    // before it tips (Motion/Balance), and while simulating how hard it's speeding up now and how far it leans.
    public class AdvancedView : MonoBehaviour {
        private const string Key = "V2.AdvancedView";
        private static readonly Color Line = new(0.35f, 0.85f, 0.55f, 1f);
        private static readonly Color Over = new(0.95f, 0.33f, 0.3f, 1f);

        public static bool On {
            get => PlayerPrefs.GetInt(Key, 0) == 1;
            set => PlayerPrefs.SetInt(Key, value ? 1 : 0);
        }

        private RectTransform card;
        private static RectTransform shownCard;
        /// <summary>V2 (build 219): how high its card reaches from the bottom (0 when it isn't shown).</summary>
        public static float CardTop => shownCard != null && shownCard.gameObject.activeInHierarchy ? shownCard.anchoredPosition.y + shownCard.rect.height : 0f;
        private TextMeshProUGUI text;
        private Balance.State state;
        private int frame;
        private long measuredVersion = long.MinValue;
        // While simulating: the robot's speed a moment ago, to tell how hard it's speeding up.
        private Vector3 lastVelocity;
        private float lastTime, accel;

        public static void Create(RectTransform root) {
            Ui.Rect("Advanced View", root).Fill().gameObject.AddComponent<AdvancedView>().Build();
        }

        private void Build() {
            card = Ui.Panel(transform, "Card", Theme.Panel, 10f).rectTransform;
            card.anchorMin = card.anchorMax = card.pivot = Vector2.zero;
            card.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Column(card, 4f, new RectOffset(14, 14, 10, 12));
            var fit = card.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            card.sizeDelta = new Vector2(290f, 0f);
            shownCard = card;
            text = Ui.Text(card, "Text", "", Theme.FontSmall, Theme.Text);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.richText = true;
            card.gameObject.SetActive(false);
        }

        private static bool Shown => On && !Game.PlayPage.IsOpen && !NotebookPage.IsOpen && !Polycarb.SheetEditor.IsOpen;

        private void Update() {
            if (!Shown) {
                if (card.gameObject.activeSelf) card.gameObject.SetActive(false);
                state = null;
                return;
            }
            var sim = Sandbox.Running;
            var version = Dynamics.Version;
            if (sim ? ++frame % 2 == 0 : version != measuredVersion || ++frame % 30 == 0) {
                measuredVersion = version;
                state = Balance.Measure();
            }
            if (state == null) {
                if (card.gameObject.activeSelf) card.gameObject.SetActive(false);
                return;
            }
            Draw(state);
            Card(state, sim);
        }

        // ------------------------------------------------------------------ in the view

        private static void Draw(Balance.State s) {
            Overlay.Begin();
            var color = s.tipping ? Over : Line;
            var lift = Vector3.up * 0.05f;
            for (var i = 0; i < s.support.Count && s.support.Count >= 2; i++)
                Overlay.Line(s.support[i] + lift, s.support[(i + 1) % s.support.Count] + lift, color, 2.5f);
            var foot = new Vector3(s.center.x, s.floor, s.center.z);
            if (!Overlay.ToScreen(s.center, out var c) || !Overlay.ToScreen(foot + lift, out var f)) return;
            // A dashed line from it down to the floor, and its point there.
            var length = (f - c).magnitude;
            var dir = length > 0.01f ? (f - c) / length : Vector2.down;
            for (var d = 12f; d < length; d += 10f)
                Overlay.Line(c + dir * d, c + dir * Mathf.Min(d + 6f, length), new Color(1f, 1f, 1f, 0.85f), 1.5f);
            Overlay.Disc(f, 4f, color);
            // The marker: a circle in quarters, black and white.
            const float r = 10f;
            Overlay.Disc(c, r + 1.5f, new Color(0.07f, 0.08f, 0.09f, 1f));
            Overlay.Disc(c, r, Color.white);
            foreach (var start in new[] { 0f, 180f }) {
                var points = new List<Vector2> { c };
                for (var a = start; a <= start + 90f + 0.01f; a += 15f)
                    points.Add(c + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * r);
                Overlay.Fan(points, new Color(0.07f, 0.08f, 0.09f, 1f));
            }
        }

        // ------------------------------------------------------------------ the card

        private void Card(Balance.State s, bool sim) {
            if (!card.gameObject.activeSelf) card.gameObject.SetActive(true);
            var left = RobotCode.CodePanel.DockedWidth;
            card.anchoredPosition = new Vector2(left + 14f, 14f);
            var inv = CultureInfo.InvariantCulture;
            var lines = new System.Text.StringBuilder();
            lines.Append("<b>Centre of gravity</b>  ").Append((s.center.y - s.floor).ToString("0.0", inv)).Append(" in up · ")
                 .Append((s.grams / 453.592f).ToString("0.0", inv)).Append(" lb\n");
            if (s.tipping) lines.Append("<color=#F2564E>Tipping over: it's outside what the robot stands on</color>\n");
            else if (float.IsNaN(s.speedUp)) lines.Append("<color=#9EA6B3>It doesn't stand on three or more points yet</color>\n");
            else {
                var least = Mathf.Min(s.speedUp, Mathf.Min(s.brake, s.turn));
                Margin(lines, "Speeding up", "tips back", s.speedUp, least);
                Margin(lines, "Braking", "tips forward", s.brake, least);
                Margin(lines, "Turning", "tips over", s.turn, least);
            }
            if (sim) {
                // How hard it's speeding up now (level), from the heaviest body's velocity.
                Rigidbody chassis = null;
                foreach (var (_, rb) in Sandbox.Instance.Bodies())
                    if (rb != null && rb.gameObject.layer == 16 && (chassis == null || rb.mass > chassis.mass)) chassis = rb;
                if (chassis != null) {
                    var now = Time.time;
                    var v = chassis.linearVelocity;
                    if (now > lastTime + 0.0001f) {
                        var a = Vector3.ProjectOnPlane(v - lastVelocity, Vector3.up).magnitude / (now - lastTime) / Balance.Gravity;
                        accel = Mathf.Lerp(accel, a, 0.2f);
                    }
                    lastVelocity = v;
                    lastTime = now;
                    var pitch = Mathf.Asin(Mathf.Clamp(Vector3.Dot(chassis.transform.rotation * Vector3.up, s.forward), -1f, 1f)) * Mathf.Rad2Deg;
                    var roll = Mathf.Asin(Mathf.Clamp(Vector3.Dot(chassis.transform.rotation * Vector3.up, s.right), -1f, 1f)) * Mathf.Rad2Deg;
                    var lean = Mathf.Max(Mathf.Abs(pitch), Mathf.Abs(roll));
                    lines.Append("<color=#9EA6B3>Now ").Append(accel.ToString("0.00", inv)).Append(" g")
                         .Append(lean > 0.5f ? " · leaning " + lean.ToString("0.0", inv) + "°" : "").Append("</color>");
                }
            }
            var value = lines.ToString().TrimEnd('\n');
            if (text.text != value) text.text = value;
        }

        // "Speeding up: tips back past 0.55 g", the closest one in yellow when it's under 0.6 g (a strong drive can
        // speed up harder than that).
        private static void Margin(System.Text.StringBuilder lines, string what, string tips, float g, float least) {
            var warn = Mathf.Approximately(g, least) && g < 0.6f;
            lines.Append(warn ? "<color=#F6BE6E>" : "").Append(what).Append(": ").Append(tips).Append(" past ")
                 .Append(g.ToString("0.00", CultureInfo.InvariantCulture)).Append(" g")
                 .Append(warn ? "</color>" : "").Append('\n');
        }
    }
}
