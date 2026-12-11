using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    /// <summary>
    /// V2 (build 177): the animated background of a theme from a case (Theme.Palette.fx, Shaders/ThemeFx.shader through
    /// Resources/Themes/ThemeFx.mat). <see cref="Background"/> puts it over a page's backdrop (it hides itself while the
    /// theme has none); <see cref="Edge"/> is a thin glowing line (under the top bar). It follows theme changes.
    /// </summary>
    public class ThemeFx : MonoBehaviour {
        private Image image;
        private Material material;
        private float strength = 1f;
        private bool edge;
        private int lastFx = -2;
        // a fixed look instead of the theme's (profile backgrounds, previews of themes)
        private bool custom;
        private int customMode;
        private Color ca, cb, cc;
        private float customSpeed = 1f;
        private float vignette;   // V2 (build 182): drawn only this far in from the edges (screen heights)
        private static Material shared;

        private static Material Shared => shared != null ? shared : shared = Resources.Load<Material>("Themes/ThemeFx");

        public static ThemeFx Background(Transform parent, float strength = 1f) => Make(parent, "Theme Fx", strength, false);

        public static ThemeFx Edge(Transform parent, float strength = 1.6f) => Make(parent, "Theme Edge", strength, true);

        /// <summary>V2 (build 182): the theme's background only along the edges of `parent` (the build view's frame).</summary>
        public static ThemeFx Frame(Transform parent, float strength, float vignette) {
            var fx = Make(parent, "Theme Frame", strength, false);
            fx.vignette = vignette;
            fx.lastFx = -2;
            fx.Apply();
            return fx;
        }

        private static ThemeFx Make(Transform parent, string name, float strength, bool edge) {
            var image = Ui.Image(parent, name, Color.white);
            image.raycastTarget = false;
            image.gameObject.AddComponent<ThemeKeep>();
            var fx = image.gameObject.AddComponent<ThemeFx>();
            fx.image = image;
            fx.strength = strength;
            fx.edge = edge;
            if (Shared != null) {
                fx.material = new Material(Shared) { name = "ThemeFx (copy)" };
                image.material = fx.material;
            }
            fx.Apply();
            return fx;
        }

        /// <summary>An animated layer with a fixed look (mode as the palettes' fx), whatever the theme.</summary>
        public static ThemeFx Custom(Transform parent, int mode, Color a, Color b, Color c, float strength = 1f, float speed = 1f) {
            var fx = Make(parent, "Fx", strength, false);
            fx.SetLook(mode, a, b, c, strength, speed);
            return fx;
        }

        public void SetLook(int mode, Color a, Color b, Color c, float strength = 1f, float speed = 1f) {
            custom = true;
            customMode = mode;
            ca = a;
            cb = b;
            cc = c;
            this.strength = strength;
            customSpeed = speed;
            lastFx = -2;
            Apply();
        }

        /// <summary>Whether the current theme has an animated background.</summary>
        public static bool Animated => Theme.Current.fx >= 0;

        private void Update() {
            if (!custom && Theme.Current.fx != lastFx) Apply();
            if (material != null && image.enabled) {
                var rect = image.rectTransform.rect;
                material.SetFloat(Aspect, rect.height > 0f ? rect.width / rect.height : 1f);
            }
        }

        private static readonly int Mode = Shader.PropertyToID("_Mode"), A = Shader.PropertyToID("_ColorA"), B = Shader.PropertyToID("_ColorB"),
            C = Shader.PropertyToID("_ColorC"), Strength = Shader.PropertyToID("_Strength"), Speed = Shader.PropertyToID("_Speed"),
            Aspect = Shader.PropertyToID("_Aspect"), Vignette = Shader.PropertyToID("_Vignette");

        private void Apply() {
            if (custom) {
                lastFx = customMode;
                image.enabled = customMode >= 0 && material != null;
                if (!image.enabled) return;
                material.SetFloat(Mode, customMode);
                material.SetColor(A, ca);
                material.SetColor(B, cb);
                material.SetColor(C, cc);
                material.SetFloat(Strength, strength);
                material.SetFloat(Speed, customSpeed);
                return;
            }
            var palette = Theme.Current;
            lastFx = palette.fx;
            var on = palette.fx >= 0 && material != null;
            image.enabled = on;
            if (!on) return;
            material.SetFloat(Vignette, vignette);
            // the edge is always the soft flowing bands, in the theme's colors (a grid or stars on 2 px say nothing)
            material.SetFloat(Mode, edge ? (palette.fx == 6 ? 6 : 5) : palette.fx);
            material.SetColor(A, palette.glowA);
            material.SetColor(B, palette.glowB);
            material.SetColor(C, palette.glowC);
            material.SetFloat(Strength, palette.fxStrength * strength * (edge ? 2.2f : 1f));
            material.SetFloat(Speed, palette.fxSpeed * (edge ? 2f : 1f));
        }

        private void OnDestroy() {
            if (material != null) Destroy(material);
        }
    }
}
