using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 176): repaints the open interface when the theme changes. The interface is built in code with the
    // palette's colors, so every graphic whose color is one of the old palette's (same red/green/blue; its own alpha
    // kept in proportion) takes the new palette's color for the same role. Code that sets colors every frame reads
    // Theme again by itself; anything else that keeps a color of its own listens to Theme.Changed.
    /// <summary>Marks a part of the interface that keeps its colors when the theme changes (a theme's own preview).</summary>
    public class ThemeKeep : MonoBehaviour { }

    public static class ThemeSwap {
        private struct Pair { public Color from, to; }

        private static readonly string[] ToolCanvases = { "Transform Canvas", "Rotate Ring Canvas", "Move Tool Canvas", "Orbit UI", "Camera Dot Canvas" };

        public static void Repaint(Theme.Palette from, Theme.Palette to) {
            var pairs = Pairs(from, to);
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (!canvas.isRootCanvas) continue;
                // V2 (build 177): the 3D tools' canvases (the Transform gizmo's arrows and rings) keep their red/green/blue
                if (canvas.renderMode == RenderMode.WorldSpace && System.Array.IndexOf(ToolCanvases, canvas.name) >= 0) continue;
                // Pictures (part renders, the view cube, robot portraits) are RawImages: they keep their own colors.
                foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true))
                    if (!(graphic is RawImage) && graphic.GetComponentInParent<ThemeKeep>(true) == null)
                        graphic.color = Map(graphic.color, pairs);
                foreach (var field in canvas.GetComponentsInChildren<TMP_InputField>(true)) {
                    field.caretColor = Map(field.caretColor, pairs);
                    field.selectionColor = Map(field.selectionColor, pairs);
                }
                foreach (var effect in canvas.GetComponentsInChildren<Shadow>(true))
                    effect.effectColor = Map(effect.effectColor, pairs);
                foreach (var tint in canvas.GetComponentsInChildren<HoverTint>(true))
                    tint.hover = Map(tint.hover, pairs);
                // Buttons lighten on hover in dark themes and darken in light ones (Ui.Button).
                if (from.light != to.light)
                    foreach (var button in canvas.GetComponentsInChildren<UnityEngine.UI.Selectable>(true)) {
                        if (button.transition != Selectable.Transition.ColorTint) continue;
                        var colors = button.colors;
                        foreach (var accent in new[] { false, true })
                            if (Same(colors.highlightedColor, Ui.HoverMultiplier(accent, from.light)))
                                colors.highlightedColor = Ui.HoverMultiplier(accent, to.light);
                        button.colors = colors;
                    }
            }
        }

        private static List<Pair> Pairs(Theme.Palette a, Theme.Palette b) => new() {
            // Most specific roles first: text before panels, so a color two roles share maps to the likelier one.
            new() { from = a.text, to = b.text }, new() { from = a.textDim, to = b.textDim }, new() { from = a.textFaint, to = b.textFaint },
            new() { from = a.accentText, to = b.accentText }, new() { from = a.accent, to = b.accent },
            new() { from = a.accentHover, to = b.accentHover }, new() { from = a.accentSoft, to = b.accentSoft },
            new() { from = a.panel, to = b.panel }, new() { from = a.raised, to = b.raised }, new() { from = a.window, to = b.window },
            new() { from = a.field, to = b.field }, new() { from = a.hover, to = b.hover }, new() { from = a.pressed, to = b.pressed },
            new() { from = a.border, to = b.border }, new() { from = a.divider, to = b.divider }, new() { from = a.backdrop, to = b.backdrop },
            new() { from = a.danger, to = b.danger }, new() { from = a.success, to = b.success }, new() { from = a.warning, to = b.warning },
        };

        private static bool Same(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.004f && Mathf.Abs(a.g - b.g) < 0.004f && Mathf.Abs(a.b - b.b) < 0.004f;

        private static Color Map(Color c, List<Pair> pairs) {
            // Of the roles with this color, the one nearest in strength wins (Light has white solid for text on the
            // accent and white at 98% for panels). A faint role (a border is white at 10%) only matches at its own
            // strength, so solid white text is never taken for a border; a strong one also takes faded copies (a
            // panel drawn at 82%), which keep their share of the new alpha.
            Pair best = default;
            var bestGap = float.MaxValue;
            foreach (var p in pairs) {
                if (!Same(c, p.from)) continue;
                var gap = Mathf.Abs(c.a - p.from.a);
                if (p.from.a < 0.5f ? gap > 0.03f : c.a < 0.3f) continue;
                if (gap < bestGap) { best = p; bestGap = gap; }
            }
            if (bestGap < float.MaxValue) {
                var a = bestGap < 0.004f ? best.to.a : Mathf.Clamp01(c.a * (best.to.a / Mathf.Max(best.from.a, 0.01f)));
                return new Color(best.to.r, best.to.g, best.to.b, a);
            }
            return c;
        }
    }
}
