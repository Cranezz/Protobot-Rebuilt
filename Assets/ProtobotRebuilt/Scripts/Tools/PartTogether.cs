using System.Collections.Generic;
using System.Linq;
using Protobot.Motion;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Tools {
    // V2 (build 219, a player's ask: "a way to group non connected parts … to move intakes"): parts that aren't screwed
    // together can be grouped: Shift+click them (or box them), then Ctrl+G (or right-click > Group). From then on clicking
    // any one of them selects, moves, copies and mirrors the whole group, with what's screwed to each part. It only
    // holds them together for editing: nothing is fastened, so Simulate still lets them move apart.
    // Kept in each part's saved state ("together:<number>"), one undo step; copies get a group of their own.
    public static class PartTogether {
        private const string Token = "together";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            const string group = "Placing and editing";
            Keybinds.Add("GroupParts", group, "Group the picked parts: they move together (Shift+click picks several)", "Ctrl+G");
            Keybinds.Add("UngroupParts", group, "Ungroup the selected part's group", "Ctrl+Shift+G");
            new GameObject("Part Groups").AddComponent<Keys>();
        }

        private class Keys : MonoBehaviour {
            private void Awake() => DontDestroyOnLoad(gameObject);

            private void Update() {
                if (InputEvents.TextInput.IsTyping || InputEvents.TextInput.ShortcutsPaused || Sandbox.Running || Placement.IsPlacing || Game.SkillsGame.Active || Interface.HistoryView.IsOpen) return;
                if (Keybinds.Pressed("GroupParts")) Group(MultiSelect.Picked(SelectTool.SelectedPart));
                else if (Keybinds.Pressed("UngroupParts")) Ungroup(SelectTool.SelectedPart);
            }
        }

        public static string IdOf(GameObject part) => Dynamics.Token(part, Token);

        /// <summary>Every part grouped with this one (itself too), or an empty list.</summary>
        public static List<GameObject> Members(GameObject part) {
            var id = IdOf(part);
            return id == null ? new List<GameObject>() : Tagged().Where(p => IdOf(p) == id).ToList();
        }

        private static List<GameObject> Tagged() => Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)
            .Where(s => s.state != null && s.state.Contains(Token + ":") && !s.gameObject.IsDeleted()).Select(s => s.gameObject).ToList();

        public static void Group(List<GameObject> picked) {
            var parts = picked?.Where(p => p != null && p.GetComponent<SavedObject>() != null && !p.IsDeleted()).Distinct().ToList();
            if (parts == null || parts.Count < 2) {
                Interface.Interface.Say("Pick the parts to group first: select one, then Shift+click the others", false);
                return;
            }
            // Parts already in a group bring the rest of it along: the groups become one.
            foreach (var p in parts.ToList())
                foreach (var m in Members(p))
                    if (!parts.Contains(m)) parts.Add(m);
            Set(parts, NewId());
        }

        public static void Ungroup(GameObject part) {
            var members = part != null ? Members(part) : new List<GameObject>();
            if (members.Count == 0) {
                Interface.Interface.Say("The selected part isn't in a group", false);
                return;
            }
            Set(members, null);
        }

        private static void Set(List<GameObject> parts, string id) {
            StateSystem.AddElements(parts.Select(p => (IElement)new Linkage.TokenElement(p, Token)).ToList());
            foreach (var p in parts) Dynamics.SetToken(p, Token, id);
            StateSystem.AddState(new State(parts.Select(p => (IElement)new Linkage.TokenElement(p, Token)).ToList()));
            Audio.Sounds.Play(Audio.Sounds.Clack);
            // One of them selected shows the whole group from now on.
            var main = SelectTool.SelectedPart;
            MultiSelect.Clear();
            if (main != null) PartLength.Select(main);
        }

        private static string NewId() => Random.Range(1, int.MaxValue).ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Copies made together (a paste, a mirror, a saved group) keep their grouping but as groups of their
        /// own: with the original's numbers, moving a copy would drag the original along.</summary>
        public static void Renew(IEnumerable<GameObject> copies) {
            var fresh = new Dictionary<string, string>();
            foreach (var part in copies) {
                var id = IdOf(part);
                if (id == null) continue;
                if (!fresh.TryGetValue(id, out var now)) fresh[id] = now = NewId();
                Dynamics.SetToken(part, Token, now);
            }
        }

        /// <summary>What moves with a part, grown by the groups its parts are in (each member with what's screwed to it and
        /// the shafts in it).</summary>
        public static List<GameObject> Grow(List<GameObject> moving, GameObject obj) {
            var tagged = Tagged();
            if (tagged.Count == 0) return moving;
            var result = new List<GameObject>(moving);
            var set = new HashSet<GameObject>(moving);
            if (obj != null) set.Add(obj);
            var done = new HashSet<string>();
            for (var grew = true; grew;) {
                grew = false;
                foreach (var id in tagged.Where(set.Contains).Select(IdOf).Distinct().ToList()) {
                    if (!done.Add(id)) continue;
                    grew = true;
                    foreach (var member in tagged.Where(p => IdOf(p) == id && !set.Contains(p)).ToList()) {
                        if (set.Contains(member)) continue;
                        foreach (var o in ConnectedObjExtensions.WithShafts(member.GetConnectedObjects(true) ?? new List<GameObject> { member }, member))
                            if (o != null && set.Add(o)) result.Add(o);
                    }
                }
            }
            return result;
        }
    }
}
