using System;
using System.Text;
using UnityEngine;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import, build 138): every step of an import written down for troubleshooting. Each line goes to
    /// the Unity log as "[CadImport] ..." (so the session log and bug reports have it) and is kept for the import that's
    /// under way, which a report of custom parts sends along (`CadCustomList`). Only file names are written, never
    /// folders (they carry the user's name).</summary>
    public static class CadLog {
        private static readonly StringBuilder text = new();
        private static DateTime started = DateTime.Now;

        /// <summary>A new import: forgets the last one's lines.</summary>
        public static void Begin(string what) {
            text.Clear();
            started = DateTime.Now;
            Line(what + " · " + Builds.BuildInfo.Display + " · " + SystemInfo.operatingSystem);
        }

        public static void Line(string line) {
            Debug.Log("[CadImport] " + line);
            text.Append('+').Append(((DateTime.Now - started).TotalSeconds).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture))
                .Append("s ").AppendLine(line);
            if (text.Length > 400_000) text.Remove(0, 100_000);   // a huge robot: the newest lines matter most
        }

        public static void Warn(string line) {
            Debug.LogWarning("[CadImport] " + line);
            text.Append("WARNING ").AppendLine(line);
        }

        public static void Error(string what, Exception e) {
            Debug.LogWarning("[CadImport] " + what + ": " + e);
            text.Append("ERROR ").Append(what).Append(": ").AppendLine(e.ToString());
        }

        public static string Text => text.ToString();

        public static string F(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        public static string F(Vector3 v) => "(" + F(v.x) + ", " + F(v.y) + ", " + F(v.z) + ")";
    }
}
