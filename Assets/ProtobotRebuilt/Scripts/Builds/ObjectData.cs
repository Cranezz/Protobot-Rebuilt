using UnityEngine;
using System.Collections;
using System;
using System.Collections.Generic;   // V2
using System.Globalization;
using System.Linq;
using UnityEngine.Serialization;

namespace Protobot.Builds {
    [Serializable]
    public class ObjectData {
        public double xPos, yPos, zPos;
        public double xRot, yRot, zRot;
        public double rColor, gColor, bColor;
        public string states;
        // V2: every color of a part made of several (motors, wheels...), "RRGGBB,RRGGBB,..." (empty: one color).
        [System.Runtime.Serialization.OptionalField] public string colors;
        [FormerlySerializedAs("meshId")] public string partId;
        // V2 (build 97): the part's lasting id (SavedObject.uid, Builds/Timeline); 0 in older files.
        [System.Runtime.Serialization.OptionalField] public int uid;
        public Vector3 GetPos() => new Vector3((float)xPos, (float)yPos, (float)zPos);
        public Quaternion GetRot() => Quaternion.Euler((float)xRot, (float)yRot, (float)zRot);
        public Color GetColor() => new Color((float)rColor, (float)gColor, (float)bColor, 1);

        public override bool Equals(object obj) {
            var data = obj as ObjectData;
            
            if (data.GetPos() != GetPos()) return false;
            if (data.GetRot() != GetRot()) return false;
            if (data.partId != partId) return false;

            return true;
        }

        // ------------------------------------------------------------------ V2 (build 214): colors and edits

        /// <summary>Whether two parts have the same colors and edits (holes, cuts, string turns, inserts...). Equals only looks
        /// at which part it is and where: changes to nothing else were never seen as unsaved.</summary>
        public bool SameLook(ObjectData other) => SameStates(states, other.states) && SameColors(other);

        private bool SameColors(ObjectData other) {
            // (an area with a skin on it shows the skin's color, which can come later than the part: the skin is in `states`)
            var skins = Motion.Dynamics.TokenIn(states, Online.PartSkins.Key) == null ? null : Online.PartSkins.AreasIn(states);
            var one = string.IsNullOrEmpty(colors) || string.IsNullOrEmpty(other.colors);
            if (one) return skins != null && skins.Contains(0)
                || Math.Abs(rColor - other.rColor) < 0.003 && Math.Abs(gColor - other.gColor) < 0.003 && Math.Abs(bColor - other.bColor) < 0.003;
            if (colors == other.colors) return true;
            string[] a = colors.Split(','), b = other.colors.Split(',');
            if (a.Length != b.Length) return false;
            for (var i = 0; i < a.Length; i++)
                if (a[i] != b[i] && (skins == null || !skins.Contains(i))) return false;
            return true;
        }

        /// <summary>The same edits: in any order of kinds (setting one again puts it last), numbers within 0.002 (a string or
        /// tie writes down where its parts are, which undoing a move brings back to the last digit but one).</summary>
        public static bool SameStates(string a, string b) {
            if (string.IsNullOrEmpty(a) && string.IsNullOrEmpty(b) || a == b) return true;
            List<string> x = Entries(a), y = Entries(b);
            if (x.Count != y.Count) return false;
            for (var i = 0; i < x.Count; i++)
                if (x[i] != y[i] && !SameEntry(x[i], y[i])) return false;
            return true;
        }

        private static List<string> Entries(string states) =>
            (states ?? "").Split(';').Where(e => e.Length > 0).OrderBy(e => e.IndexOf(':') < 0 ? e : e.Substring(0, e.IndexOf(':')), StringComparer.Ordinal).ToList();

        private static readonly char[] Between = { ',', '|', '/', ':', ' ' };

        private static bool SameEntry(string a, string b) {
            string[] x = a.Split(Between), y = b.Split(Between);
            if (x.Length != y.Length) return false;
            for (var i = 0; i < x.Length; i++) {
                if (x[i] == y[i]) continue;
                // (only numbers written with decimals: a color, a port or a count is the same or it isn't)
                if (x[i].IndexOf('.') < 0 && y[i].IndexOf('.') < 0) return false;
                if (!double.TryParse(x[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var p)
                    || !double.TryParse(y[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var q) || Math.Abs(p - q) > 0.002) return false;
            }
            return true;
        }
    }
}