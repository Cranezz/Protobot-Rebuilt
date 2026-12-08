using System;
using UnityEngine;

namespace Protobot.Builds {
    // V2 (build 168, GitHub #19): which rules the robot is checked against (Settings > Preferences > Rules, or the
    // Inspect tab). V5RC: Inspection's rows, the plastic limits (12 pieces of 4" x 8", up to 0.070"), as an inspector
    // checks them. Free build: nothing is checked or warned about and plastic comes up to 1/4" thick, for robots
    // under other rules (or none). Nothing is ever refused either way: a V5RC limit only warns.
    public static class RuleSet {
        public enum Kind { V5RC, Free }

        public static readonly string[] Names = { "V5RC (Override 2026-27)", "Free build (no rules)" };

        public static Kind Current {
            get => (Kind)Mathf.Clamp(PlayerPrefs.GetInt("V2.Rules", 0), 0, 1);
            set {
                if (Current == value) return;
                PlayerPrefs.SetInt("V2.Rules", (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>The robot is checked against V5RC's rules.</summary>
        public static bool Checks => Current == Kind.V5RC;

        public static event Action Changed;
    }
}
