using System.Collections.Generic;
using System.Linq;
using Protobot.SelectionSystem;
using Protobot.StateSystems;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Protobot.Tools {
    // V2 (build 168, GitHub #18): Shift+click parts to select several. The first part clicked stays the selection (its
    // gizmo, part panel, right-click menu); Shift+click another part adds it, Shift+click it again takes it out. While
    // several are picked, just those parts (not what they're screwed to) go together: the Transform gizmo moves and turns
    // them, Ctrl+C copies them (Ctrl+V places the copy), Delete deletes them in one undo step. A plain click or Esc
    // goes back to one part.
    public static class MultiSelect {
        private static readonly List<GameObject> extra = new();
        private static GameObject primary;
        private static readonly Color PickedColor = new(0.25f, 0.62f, 1f);

        /// <summary>The other parts picked with Shift+click (not the main selection), live ones only.</summary>
        public static IReadOnlyList<GameObject> Extra {
            get {
                Check();
                return extra;
            }
        }

        public static bool Active => Extra.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook() {
            extra.Clear();
            primary = null;
            SelectionManager.Intercept = Intercept;
        }

        // A click while Shift is held, with a part selected already, adds or removes the clicked part instead.
        private static bool Intercept(ISelection selection) {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.shiftKey.isPressed || selection?.selector == null || Placement.IsPlacing) return false;
            var current = SelectTool.SelectedPart;
            if (current == null) return false;
            var part = PartOf(selection.gameObject);
            if (part == null) return false;
            Check();
            if (part == current) return true;   // it's the main one
            if (extra.Contains(part)) extra.Remove(part);
            else extra.Add(part);
            primary = current;
            Show();
            Audio.Sounds.Play(Audio.Sounds.Tick);
            return true;
        }

        private static GameObject PartOf(GameObject obj) {
            if (obj == null) return null;
            if (obj.TryGetComponent(out HoleFace face) && face.hole != null && face.hole.part != null) return face.hole.part.gameObject;
            var saved = obj.GetComponentInParent<SavedObject>();
            return saved != null ? saved.gameObject : null;
        }


        // Forgets the extra parts when the main selection changes some other way, or parts are gone.
        private static void Check() {
            if (extra.Count == 0) return;
            var current = SelectTool.SelectedPart;
            if (current == null || current != primary) {
                Clear();
                return;
            }
            var before = extra.Count;
            extra.RemoveAll(e => e == null || e.IsDeleted() || !e.activeInHierarchy);
            if (extra.Count != before) Show();
        }

        public static void Clear() {
            extra.Clear();
            primary = null;
            Motion.Highlights.Clear("multiselect");
        }

        /// <summary>V2 (build 219): picks these parts, <paramref name="main"/> (the selection already) the main one.</summary>
        public static void Pick(GameObject main, IEnumerable<GameObject> parts) {
            extra.Clear();
            primary = main;
            foreach (var p in parts) if (p != null && p != main && !extra.Contains(p)) extra.Add(p);
            Show();
        }

        private static void Show() {
            if (extra.Count == 0) {
                Motion.Highlights.Clear("multiselect");
                return;
            }
            Motion.Highlights.Set("multiselect", extra, PickedColor, true);
        }

        /// <summary>The parts picked (the main one first) when several are and <paramref name="part"/> is the main
        /// selection, else null: what moving, copying and deleting it act on instead of its group.</summary>
        public static List<GameObject> Picked(GameObject part) {
            if (part == null || !Active || PartOf(part) != primary) return null;
            var list = new List<GameObject> { primary };
            list.AddRange(extra);
            return list;
        }

        /// <summary>Deletes the main selection and the extra parts in one undo step (as Delete does one part).</summary>
        public static void DeleteAll(GameObject main) {
            var parts = new List<GameObject>();
            foreach (var o in Picked(main) ?? new List<GameObject> { PartOf(main) })
                if (o != null && o.GetComponent<SavedObject>() != null && !o.IsDeleted() && !parts.Contains(o)) parts.Add(o);
            foreach (var p in parts) {
                var e = new ObjectElement(p);
                e.ApplyExistence(true);
                StateSystem.AddElement(e);
            }
            var after = new List<IElement>();
            foreach (var p in parts) {
                var e = new ObjectElement(p);
                e.ApplyExistence(false);
                after.Add(new ObjectElement(p));
            }
            StateSystem.AddState(new State(after));
            Clear();
            Object.FindAnyObjectByType<global::PartListOutput>()?.CalculatePartsList();
        }
    }
}
