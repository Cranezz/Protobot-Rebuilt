using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Protobot.Interface {
    /// <summary>
    /// V2 (build 186): typing a number straight into a drag, as Blender and Fusion do (Tab while holding a rotate ring):
    /// no text box, the characters typed on any keyboard go into <see cref="Text"/>. While it's on, shortcuts wait
    /// (InputEvents.TextInput.IsTyping), so typing 45 doesn't pick tools 4 and 5.
    /// </summary>
    public static class TypeIn {
        public static bool Active { get; private set; }
        public static string Text { get; private set; } = "";

        private static readonly List<Keyboard> watched = new();
        private static readonly Queue<char> typed = new();
        private static int readFrame = -1;

        public static void Start() {
            Watch();
            typed.Clear();
            Text = "";
            Active = true;
        }

        public static void Stop() {
            if (!Active) return;
            Active = false;
            Text = "";
            InputEvents.TextInput.EditEndedFrame = Time.frameCount;   // the Enter/Esc that ended it isn't a shortcut too
        }

        /// <summary>Reads this frame's typing (once a frame): digits, a point, a minus; Backspace takes one back.</summary>
        public static void Read() {
            Watch();
            if (readFrame == Time.frameCount) return;
            readFrame = Time.frameCount;
            while (typed.Count > 0) {
                var c = typed.Dequeue();
                if (!Active) continue;
                if ((char.IsDigit(c) || c is '.' or '-' or ',') && Text.Length < 12) Text += c == ',' ? '.' : c;
            }
            var keyboard = Keyboard.current;
            if (Active && keyboard != null && keyboard.backspaceKey.wasPressedThisFrame && Text.Length > 0)
                Text = Text.Substring(0, Text.Length - 1);
        }

        /// <summary>The number typed (null while it's empty or not a number yet).</summary>
        public static float? Value =>
            float.TryParse(Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : null;

        private static void Watch() {
            foreach (var device in InputSystem.devices) {
                if (device is not Keyboard keyboard || watched.Contains(keyboard)) continue;
                keyboard.onTextInput += c => typed.Enqueue(c);
                watched.Add(keyboard);
            }
        }
    }
}
