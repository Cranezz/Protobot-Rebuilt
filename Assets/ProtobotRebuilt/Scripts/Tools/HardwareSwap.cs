using System.Collections.Generic;
using System.Linq;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Tools {
    // V2 (build 219, GitHub #52): the kind of nut a placed nut is (keps, nylock, hex, low profile, thin, nylon, aluminum),
    // changed in the part panel, several at once too. Each is swapped for the new kind with its face still against
    // what it holds; one undo step. "Select all nuts" (any type of hardware, or the same metal) picks every one in the build.
    public static class HardwareSwap {
        public static string[] NutNames => QuickPlace.Nuts.Select(n => n.name).ToArray();

        public static int NutKind(GameObject part) =>
            part != null && part.TryGetComponent(out SavedObject saved) ? System.Array.FindIndex(QuickPlace.Nuts, n => n.id == saved.id) : -1;

        public static void SetNut(List<GameObject> nuts, int kind) {
            if (kind < 0 || kind >= QuickPlace.Nuts.Length) return;
            var id = QuickPlace.Nuts[kind].id;
            var before = new List<IElement>();
            var after = new List<IElement>();
            var made = new List<GameObject>();
            var main = SelectTool.SelectedPart;
            GameObject newMain = null;
            foreach (var nut in nuts) {
                var was = NutKind(nut);
                if (was < 0 || was == kind) {
                    if (was == kind) made.Add(nut);
                    continue;
                }
                // Its origin to the face it holds with, for both kinds: along its own -z when its z faces the screw's head
                // (as C puts it), else the other face.
                var t = nut.transform;
                Vector2 old = QuickPlace.NutSpan(QuickPlace.Nuts[was].id), now = QuickPlace.NutSpan(id);
                var shift = FacesHead(nut) ? old.x - now.x : old.y - now.y;
                var copy = PartsManager.GeneratePart(id, t.position - t.forward * shift, t.rotation);
                if (copy == null) continue;
                copy.transform.SetParent(t.parent, true);
                CopySettings(nut, copy);
                before.Add(new ObjectElement(nut) { existing = true });
                before.Add(new ObjectElement(copy) { existing = false });
                new ObjectElement(nut).ApplyExistence(false);
                after.Add(new ObjectElement(nut) { existing = false });
                after.Add(new ObjectElement(copy) { existing = true });
                made.Add(copy);
                if (nut == main) newMain = copy;
            }
            if (after.Count == 0) return;
            StateSystem.AddElements(before);
            StateSystem.AddState(new State(after));
            Object.FindAnyObjectByType<PartListOutput>()?.CalculatePartsList();
            Audio.Sounds.Play(Audio.Sounds.Clack);
            if (newMain == null) return;
            MultiSelect.Clear();
            PartLength.Select(newMain);
            if (made.Count > 1) MultiSelect.Pick(newMain, made);
        }

        // Its group, joint and ground settings go along; a paint color stays with the old one (another kind of nut has its own look).
        private static void CopySettings(GameObject from, GameObject to) {
            foreach (var key in new[] { "together", "ground" }) {
                var value = Motion.Dynamics.Token(from, key);
                if (value != null) Motion.Dynamics.SetToken(to, key, value);
            }
        }

        private static bool FacesHead(GameObject nut) {
            var screw = GroupManager.Neighbours(nut).FirstOrDefault(n => n != null && n.GetComponent<Screw>() != null && n.GetComponent<Renderer>() != null);
            if (screw == null) return true;
            // The screw's middle is on the head's side of a nut near its end.
            return Vector3.Dot(screw.GetComponent<Renderer>().bounds.center - nut.transform.position, nut.transform.forward) >= 0f;
        }

        // ------------------------------------------------------------------ every one in the build

        private static readonly Dictionary<string, string> Plural = new() {
            { "SCRW", "screws" }, { "NUT", "nuts" }, { "SPCR", "spacers" }, { "VXSPACERS", "spacers" }, { "WSHR", "washers" }, { "SNDF", "standoffs" }, { "VXSTANDOFFVEX", "standoffs" },
            { "CLMP", "shaft collars" }, { "CCHL", "C-channels" }, { "ANGL", "angles" }, { "UCHL", "U-channels" }, { "SHFT", "shafts" }, { "GEAR", "gears" }, { "SPKT", "sprockets" },
        };

        private static string TypeOf(GameObject part) {
            var id = part.TryGetComponent(out SavedObject saved) ? saved.id : null;
            if (string.IsNullOrEmpty(id)) return null;
            return NutKind(part) >= 0 ? "NUT" : id.Split('-')[0];
        }

        /// <summary>Every part of this one's type in the build (any size), and what they're called; null for one of a kind.</summary>
        public static (string name, List<GameObject> parts)? AllLike(GameObject part) {
            var type = TypeOf(part);
            if (type == null) return null;
            var id = part.GetComponent<SavedObject>().id;
            var known = Plural.TryGetValue(type, out var name);
            var all = PartsManager.FindLoadedObjects().Where(p => p != null && !p.IsDeleted() && p.activeInHierarchy && (known ? TypeOf(p) == type : p.TryGetComponent(out SavedObject s) && s.id == id)).ToList();
            if (all.Count < 2) return null;
            return (known ? name : "like this", all);
        }
    }
}
