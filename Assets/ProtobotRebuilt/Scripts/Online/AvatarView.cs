using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Online {
    /// <summary>
    /// V2 (build 177): a player's round picture: a ring and a disc with a glyph. With no picture chosen it's the
    /// design's default (a robot in the accent color); a profile picture from a case (Cosmetics Kind.Avatar) draws its
    /// own colors, glyph and, for animated ones, a turning sweep and a slow pulse (ProfileArt).
    /// </summary>
    public class AvatarView : MonoBehaviour {
        private Image ring, disc, glyph, sweep;
        private float size;
        private Cosmetics.Item item;
        public TextMeshProUGUI Initial { get; private set; }

        public static AvatarView Make(RectTransform parent, float size) {
            var view = parent.gameObject.AddComponent<AvatarView>();
            view.size = size;
            view.ring = Ui.Image(parent, "Ring", Theme.Accent);
            view.ring.sprite = Theme.Circle;
            view.ring.raycastTarget = false;
            view.ring.rectTransform.Fill();
            view.sweep = Ui.Image(parent, "Sweep", new Color(1f, 1f, 1f, 0f));
            view.sweep.sprite = ProfileArt.Sweep;
            view.sweep.raycastTarget = false;
            view.sweep.rectTransform.Fill();
            view.disc = Ui.Image(parent, "Disc", Theme.Window);
            view.disc.sprite = Theme.Circle;
            view.disc.raycastTarget = false;
            var inset = Mathf.Max(2f, size * 0.06f);
            view.disc.rectTransform.Fill(inset, inset, inset, inset);
            view.glyph = Ui.Image(view.disc.transform, "Glyph", Theme.AccentText);
            view.glyph.sprite = Theme.Icon("bot");
            view.glyph.raycastTarget = false;
            view.glyph.preserveAspect = true;
            var g = size * 0.46f;
            view.glyph.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(g, g));
            view.Initial = Ui.Text(view.disc.transform, "Initial", "", size * 0.42f, Theme.Text, Theme.Bold, TextAlignmentOptions.Center);
            view.Initial.rectTransform.Fill();
            view.Initial.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Shows a profile picture (null: the default robot).</summary>
        public void Show(Cosmetics.Item picture, string name = null) {
            item = picture;
            var themed = picture == null;
            // the default follows the theme; a picture keeps its own colors in every theme
            foreach (var graphic in new Graphic[] { ring, disc, glyph }) {
                var keep = graphic.GetComponent<ThemeKeep>();
                if (themed && keep != null) Destroy(keep);
                if (!themed && keep == null) graphic.gameObject.AddComponent<ThemeKeep>();
            }
            if (themed) {
                ring.color = Theme.Accent;
                disc.color = Theme.Window;
                disc.sprite = Theme.Circle;
                glyph.color = Theme.AccentText;
                glyph.sprite = Theme.Icon("bot");
                sweep.color = new Color(1f, 1f, 1f, 0f);
                return;
            }
            ProfileArt.Avatar(picture, ring, disc, glyph);
            sweep.color = picture.animated ? new Color(1f, 1f, 1f, 0.85f) : new Color(1f, 1f, 1f, 0f);
        }

        private void Update() {
            if (item == null || !item.animated) return;
            sweep.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Time.unscaledTime * 90f);
            if (item.rainbow) ring.color = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.12f, 1f), 0.7f, 1f);
            var pulse = 0.92f + 0.08f * Mathf.Sin(Time.unscaledTime * 2.4f);
            glyph.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
        }
    }
}
