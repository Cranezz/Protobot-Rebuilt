using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Protobot.Online {
    // V2: a guest (signed in anonymously, no username) is asked to make an account. V2 (build 131, the owner's ask: most
    // players were guests): a pop-up after 10 minutes of use, on every launch, once per launch (it was a notice card after
    // 3 minutes, at most once a week). It waits until nothing is going on: no game run or online match, no other window,
    // the sketcher and Multiplayer screen closed, no part being placed, not typing, no mouse button held.
    public class AccountAsk : MonoBehaviour {
        internal static float After = 600f;   // seconds of use (the app focused) before asking; tests set it
        private float used;
        private static Dialog dialog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode) return;
            var go = new GameObject("Account Ask") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<AccountAsk>();
        }

        private static bool IsGuest =>
            OnlineServices.SignedIn && Accounts.IsGuest && string.IsNullOrEmpty(PlayerPrefs.GetString("V2.Profile.Username", ""));

        private static bool Busy =>
            (Game.SkillsGame.Active && Motion.Sandbox.Running) || OnlineMatch.Active || Dialog.OpenCount > 0 || Popup.IsOpen
            || Polycarb.SheetEditor.IsOpen || OnlineWindow.IsOpen || Placement.IsPlacing || InputEvents.TextInput.IsTyping
            || Interface.Interface.Root == null
            || (Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.rightButton.isPressed));

        private void Update() {
            if (Application.isFocused) used += Time.unscaledDeltaTime;
            if (used < After || Busy || !IsGuest) return;
            Ask();
            enabled = false;   // once per launch
        }

        /// <summary>The pop-up (tests call it).</summary>
        internal static void Ask() {
            if (dialog != null) return;
            dialog = Dialog.Open("Make a free account", new Vector2(520f, 250f));
            dialog.OnClose = () => dialog = null;
            Ui.Column(dialog.Body, 8f);
            var text = Ui.Text(dialog.Body, "Text",
                "You're playing as a guest. Make an account to get more out of Protobot: keep your badges, stats and " +
                "leaderboard scores, use them on any computer, and play online under your own name. It only takes a " +
                "username and password.", Theme.FontBody, Theme.Text);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.Size(-1, 110f);
            var d = dialog;
            Ui.Button(d.Footer, "Not now", "Not now", d.Close, false, 6f).Size(110f, 34f);
            Ui.Button(d.Footer, "Make an account", "Make an account", () => {
                d.Close();
                OnlineLaunch.CloseLaunchWindow();   // (over the home menu the Profile page opened under it)
                OnlineWindow.OpenProfile();
            }, true, 6f).Size(170f, 34f);
        }
    }
}
