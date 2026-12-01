using System;
using System.Globalization;
using UnityEngine;

namespace Protobot.Online {
    // V2: a guest (signed in anonymously, no username) is asked to make an account: a notice card after a few
    // minutes of use, at most once a week (its id carries the week), never during a run or an online match
    // (Notices holds cards then).
    public class AccountAsk : MonoBehaviour {
        private const float After = 180f;   // seconds of use before asking
        private float next = After;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode) return;
            var go = new GameObject("Account Ask") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<AccountAsk>();
        }

        private static bool IsGuest =>
            OnlineServices.SignedIn && Accounts.IsGuest && string.IsNullOrEmpty(PlayerPrefs.GetString("V2.Profile.Username", ""));

        private void Update() {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 15f;
            if (!IsGuest) return;
            var week = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(DateTime.Now, CalendarWeekRule.FirstDay, DayOfWeek.Monday);
            Notices.Show("account-ask " + DateTime.Now.Year + "-" + week, "Make a free account",
                "Keep your badges, stats and leaderboard scores, and use them on any computer. It only takes a username and password.",
                "Make an account", OnlineWindow.OpenProfile, "Not now", null);
            enabled = false;
        }
    }
}
