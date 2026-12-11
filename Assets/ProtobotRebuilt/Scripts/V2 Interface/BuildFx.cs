using UnityEngine;

namespace Protobot.Interface {
    /// <summary>
    /// V2 (build 182, the owner's ask): an animated theme from a case shows its moving background in the build view too:
    /// a soft frame of it along the screen's edges, behind every panel (ThemeFx.Frame, the shader's _Vignette), so the
    /// middle of the 3D view stays clear. Off for plain themes, in games, replays and Simulate's hosted runs, while the
    /// interface is hidden, and when the player switches it off (Settings > Appearance, PlayerPrefs `V2.Theme.BuildFx`).
    /// </summary>
    public class BuildFx : MonoBehaviour {
        public const string Key = "V2.Theme.BuildFx";
        public static bool Enabled {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        private ThemeFx fx;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode) return;
            var go = new GameObject("Build Fx") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<BuildFx>();
        }

        private void LateUpdate() {
            if (fx == null) {
                if (Interface.Root == null) return;
                fx = ThemeFx.Frame(Interface.Root, 0.55f, 0.2f);
                ((RectTransform)fx.transform).Fill();
                var layout = fx.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                layout.ignoreLayout = true;
                fx.transform.SetAsFirstSibling();
            }
            var show = Enabled && ThemeFx.Animated && !Game.SkillsGame.Active && !Game.ReplayViewer.Active && !Motion.Sandbox.Hosted;
            if (fx.gameObject.activeSelf != show) fx.gameObject.SetActive(show);
            if (show && fx.transform.GetSiblingIndex() != 0) fx.transform.SetAsFirstSibling();
        }
    }
}
