using Protobot.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Online {
    /// <summary>
    /// V2 (build 177): a profile background (Cosmetics Kind.Banner): its picture (ProfileArt.Banner) filling a rect,
    /// and for the animated ones a moving layer over it (ThemeFx: stars twinkle, a sunset's grid runs, lights drift,
    /// lava rises). With none chosen: a quiet gradient in the theme's colors.
    /// </summary>
    public class BannerView : MonoBehaviour {
        private Image picture;
        private ThemeFx fx;

        public static BannerView Make(RectTransform parent) {
            var view = parent.gameObject.AddComponent<BannerView>();
            view.picture = Ui.Image(parent, "Banner", Color.white);
            view.picture.raycastTarget = false;
            view.picture.rectTransform.Fill();
            view.picture.preserveAspect = false;
            view.fx = ThemeFx.Custom(parent, -1, Color.white, Color.white, Color.white);
            view.fx.rectTransform().Fill();
            return view;
        }

        public void Show(Cosmetics.Item item) {
            if (item == null) {
                picture.sprite = null;
                var keep = picture.GetComponent<ThemeKeep>();
                if (keep != null) Destroy(keep);
                picture.color = Theme.AccentSoft;
                fx.SetLook(-1, Color.white, Color.white, Color.white);
                return;
            }
            if (picture.GetComponent<ThemeKeep>() == null) picture.gameObject.AddComponent<ThemeKeep>();
            picture.sprite = ProfileArt.Banner(item);
            picture.color = Color.white;
            if (!item.animated) {
                fx.SetLook(-1, Color.white, Color.white, Color.white);
                return;
            }
            var mode = item.rainbow ? 6 : item.pattern switch { 4 => 2, 2 => 3, 3 => item.id.Contains("sunset") ? 1 : 0, _ => 5 };
            var light = Color.Lerp(item.color, Color.white, 0.5f);
            fx.SetLook(mode, item.color, Color.Lerp(item.color, item.color2, 0.4f), light, mode == 6 ? 0.55f : 0.9f, 0.8f);
        }
    }

    internal static class RectOf {
        public static RectTransform rectTransform(this Component c) => (RectTransform)c.transform;
    }
}
