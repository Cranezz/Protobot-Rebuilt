using System.Collections.Generic;
using System.Linq;
using Protobot.InputEvents;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Protobot.Tools {
    /// <summary>
    /// V2: copy and paste parts. Ctrl+C copies the selected part with everything screwed to it (what moving it moves: a
    /// wheel with the gear bolted to it, a bracket with its screws and nuts); Ctrl+V starts placing a copy of the group,
    /// like a part from the parts list: the part that was selected follows the mouse and snaps onto screws, shafts and
    /// holes the same way, the rest come along where they were around it. Every click places another; Esc stops. Each
    /// copy keeps its turn, colors and saved edits (cuts, drilled holes, motor settings...). One undo step per paste.
    /// </summary>
    public class PartClipboard : MonoBehaviour {
        private struct Item {
            public string id, state;
            public Vector3 position;        // in the anchor's frame (unscaled)
            public Quaternion rotation;     // relative to the anchor's
            public List<Color> colors;
        }

        private static Item anchor;
        private static readonly List<Item> rest = new();
        private static Quaternion copiedTurn = Quaternion.identity;
        private static Mesh groupMesh;     // the group in the anchor's frame (the placing ghost)
        private static bool pasting;
        /// <summary>V2: a paste is placing (a pasted claw brings its copied hardware, not new: ClawHardware).</summary>
        public static bool Pasting => pasting;

        public static bool HasCopy => !string.IsNullOrEmpty(anchor.id);
        /// <summary>How many parts the last copy holds (the part and what's screwed to it).</summary>
        public static int Count => HasCopy ? rest.Count + 1 : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            Keybinds.Add("CopyPart", "Placing and editing", "Copy the selected part (with what's screwed to it)", "Ctrl+C");
            Keybinds.Add("PastePart", "Placing and editing", "Paste: place a copy of it (click to place, Esc stops)", "Ctrl+V");
            var go = new GameObject("Part Clipboard");
            DontDestroyOnLoad(go);
            go.AddComponent<PartClipboard>();
            Placement.Placed += OnPlaced;
        }

        private static void OnPlaced(GameObject part) {
            if (!pasting || part == null || !part.TryGetComponent(out SavedObject saved) || saved.id != anchor.id) return;
            skinsTaken.Clear();
            Apply(part, anchor);
            var t = part.transform;
            foreach (var item in rest) {
                var copy = PartsManager.GeneratePart(item.id, t.position + t.rotation * item.position, t.rotation * item.rotation);
                if (copy == null) continue;
                Apply(copy, item);
                Placement.PlacedWith.Add(copy);
            }
            PartTogether.Renew(Placement.PlacedWith.Append(part));   // V2 (build 219): a copied group is a group of its own
            var list = FindAnyObjectByType<PartListOutput>();
            if (list != null) list.CalculatePartsList();
        }

        // V2 (build 170): skins pasted this paste, per id (each part wearing one uses a copy).
        private static readonly Dictionary<string, int> skinsTaken = new();

        private static void Apply(GameObject part, Item item) {
            List<Online.PartSkins.Slot> dropped = null;
            if (!string.IsNullOrEmpty(item.state) && part.TryGetComponent(out SavedObject saved)) {
                saved.state = item.state;
                // V2 (build 170): a skin only comes along while the player has a copy of it left; otherwise those areas
                // paste in the part's own colors (copy and paste made skins nobody had).
                var slots = Online.PartSkins.Of(part);
                if (slots.Count > 0) {
                    var kept = new List<Online.PartSkins.Slot>();
                    dropped = new List<Online.PartSkins.Slot>();
                    foreach (var group in slots.GroupBy(x => x.id)) {
                        skinsTaken.TryGetValue(group.Key, out var taken);
                        if (Online.PartSkins.Left(group.Key) - taken > 0) {
                            skinsTaken[group.Key] = taken + 1;
                            kept.AddRange(group);
                        } else dropped.AddRange(group);
                    }
                    if (dropped.Count > 0) Motion.Dynamics.SetToken(part, Online.PartSkins.Key, Online.PartSkins.Write(kept));
                }
                PartDrilling.ApplySaved(part);
            }
            if (item.colors != null && part.TryGetComponent(out Renderer renderer)) {
                var materials = renderer.materials;
                for (var i = 0; i < materials.Length && i < item.colors.Count; i++)
                    if (materials[i] != null) materials[i].color = item.colors[i];
                if (dropped != null)
                    foreach (var slot in dropped)
                        if (slot.index >= 0 && slot.index < materials.Length && materials[slot.index] != null) materials[slot.index].color = slot.original;
            }
        }

        private static bool Blocked(Keyboard keyboard) =>
            TextInput.IsTyping || TextInput.ShortcutsPaused || Motion.Sandbox.Running || Game.SkillsGame.Active || Placement.Instance == null || Interface.HistoryView.IsOpen;

        private void Update() {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (pasting && !Placement.IsPlacing) pasting = false;
            if (Blocked(keyboard)) return;
            if (Keybinds.Pressed("CopyPart")) Copy(SelectTool.SelectedPart);
            else if (Keybinds.Pressed("PastePart")) Paste();
        }

        // Made by their own tools (they're shaped round what they go on): not copied.
        private static bool Skipped(string id) =>
            id.StartsWith("CHAN") || id.StartsWith("BAND") || id.StartsWith("PTUB") || id.StartsWith("WIRE") || id.StartsWith("ZIPT") || id.StartsWith("BNDR");

        private static Item Remember(GameObject part, Transform frame) {
            var saved = part.GetComponent<SavedObject>();
            var item = new Item {
                id = saved.id,
                state = saved.state,
                position = Quaternion.Inverse(frame.rotation) * (part.transform.position - frame.position),
                rotation = Quaternion.Inverse(frame.rotation) * part.transform.rotation,
            };
            if (part.TryGetComponent(out Renderer renderer)) {
                item.colors = new List<Color>();
                foreach (var m in renderer.sharedMaterials) item.colors.Add(m != null ? m.color : Color.white);
            }
            return item;
        }

        /// <summary>Copies a part (the selected one from Ctrl+C) and everything screwed to it.</summary>
        public static void Copy(GameObject part) {
            if (part == null || !part.TryGetComponent(out SavedObject saved)) {
                Interface.Interface.Say("Select a part to copy", false);
                return;
            }
            if (Skipped(saved.id)) {
                Interface.Interface.Say("Chains, bands, tubing and cables are made with their own tools: they can't be copied", false);
                return;
            }
            var group = (part.GetMovingGroup(true, true) ?? new List<GameObject> { part })   // V2 (build 189): with shafts
                .Where(o => o != null && o != part && o.activeInHierarchy && !o.IsDeleted() && o.TryGetComponent(out SavedObject s) && !Skipped(s.id))
                .Distinct().ToList();
            // V2 (build 168): several parts picked with Shift+click: just those are copied
            var picked = MultiSelect.Picked(part);
            if (picked != null)
                group = picked.Where(o => o != null && o != part && o.activeInHierarchy && !o.IsDeleted() && o.TryGetComponent(out SavedObject s2) && !Skipped(s2.id)).ToList();
            anchor = Remember(part, part.transform);
            rest.Clear();
            foreach (var o in group) rest.Add(Remember(o, part.transform));
            copiedTurn = part.transform.rotation;
            if (groupMesh != null) Destroy(groupMesh);
            // V2 (build 163, a player: "the preview before you paste a bent plate looks straight"): an edited part (bent,
            // cut, drilled) shows its own shape too, not the plain model its generator makes.
            groupMesh = group.Count > 0 || !string.IsNullOrEmpty(saved.state) ? MeshCombiner.CombineMeshes(new List<GameObject> { part }.Concat(group).ToList(), part.transform.position, part.transform.rotation) : null;
            Audio.Sounds.Play(Audio.Sounds.Tick);
        }

        /// <summary>Starts placing a copy of what was copied.</summary>
        public static void Paste() {
            if (!HasCopy) {
                Interface.Interface.Say("Nothing copied yet: select a part and press " + Keybinds.Label("CopyPart"), false);
                return;
            }
            var type = PartsManager.GetPartType(anchor.id);
            var generator = type != null ? type.GetComponent<PartGenerator>() : null;
            if (generator == null) {
                Interface.Interface.Say("That part can't be pasted", false);
                return;
            }
            PartsManager.SetParams(generator, anchor.id);
            if (Placement.IsPlacing) Placement.Instance.StopPlacing();
            pasting = true;
            var data = new PartPlacementData(generator, type, Placement.Instance.transform);
            if (groupMesh != null) data.display = () => Instantiate(groupMesh);
            Placement.Instance.StartPlacing(data, copiedTurn);
            Audio.Sounds.Play(Audio.Sounds.Tick);
        }
    }
}
