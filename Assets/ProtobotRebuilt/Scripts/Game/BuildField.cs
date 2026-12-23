using System.Collections.Generic;
using System.Linq;
using Protobot.Motion;
using UnityEngine;

namespace Protobot.Game {
    // V2 (build 168, GitHub #20): build on a field. View > Field picks one of the games' fields (or none); it stands
    // round the build while building (its middle on the grid's origin, the tiles' top on the grid, the grid hidden), and
    // Simulate runs on it: the walls, goals and loaders are solid and the game pieces are live (pushed, picked up),
    // as in the game mode, but with no timer or score. Stopping puts the pieces back. Hidden while a game or replay has
    // its own field.
    public class BuildField : MonoBehaviour {
        private static BuildField host;
        private GameField field;
        private readonly List<Renderer> hiddenGrid = new();
        private bool shown, simulating, placeWhenLoaded;

        /// <summary>0 = no field, else 1 + the game's index in <see cref="GameDefinition.All"/>.</summary>
        public static int Choice {
            get => Mathf.Max(0, PlayerPrefs.GetInt("V2.BuildField", 0));
            set => PlayerPrefs.SetInt("V2.BuildField", Mathf.Max(0, value));
        }

        public static string[] Names() => new[] { "None" }.Concat(GameDefinition.All().Select(g => g.title)).ToArray();

        /// <summary>V2 (build 197): the field for now, whatever View > Field says (driving a sample robot): it goes under
        /// the build's lowest point, with a Pin a little way in front of the robot when one can be.</summary>
        public static GameDefinition Forced;

        public static GameDefinition Chosen {
            get {
                if (Forced != null) return Forced;
                var all = GameDefinition.All();
                var i = Choice - 1;
                return i >= 0 && i < all.Length ? all[i] : null;
            }
        }

        public static bool Shown => host != null && host.shown;

        // ------------------------------------------------------------------ stacks on the goals (V2, build 206, #34)

        /// <summary>V2: the field shown whose Goals can hold a chosen stack (null: none, or High Stakes).</summary>
        public static GameField StackField => Shown && Forced == null && host.field != null && host.field.CanStack ? host.field : null;

        private static string StackKey(GameDefinition definition) => "V2.FieldStacks." + definition.title;

        /// <summary>V2: puts this many pieces on a Goal (null: on all of them), remembered with the field.</summary>
        public static void SetStack(GameField.Goal goal, int count) {
            var field = StackField;
            if (field == null || Sandbox.Running) return;
            foreach (var g in field.goals)
                if (goal == null || g == goal) field.SetStack(g, count);
            PlayerPrefs.SetString(StackKey(field.definition), string.Join(",", field.goals.Select(g => field.StackCount(g))));
        }

        private static void LoadStacks(GameField field) {
            if (!field.CanStack) return;
            var saved = PlayerPrefs.GetString(StackKey(field.definition), "").Split(',');
            if (saved.Length != field.goals.Count) return;
            for (var i = 0; i < saved.Length; i++)
                if (int.TryParse(saved[i], out var n) && n != field.StackCount(field.goals[i])) field.SetStack(field.goals[i], n);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            var go = new GameObject("Build Field");
            DontDestroyOnLoad(go);
            host = go.AddComponent<BuildField>();
        }

        private void Update() {
            var definition = Chosen;
            // V2 (GitHub #42): Build together shows the field too (it's this computer's own view, nothing is shared)
            var want = definition != null && !SkillsGame.Active && !ReplayViewer.Active && !(Sandbox.Running && Sandbox.Hosted);
            if (field != null && (definition == null || field.definition != definition)) {
                Destroy(field.gameObject);
                field = null;
            }
            if (want && field == null) {
                try {
                    field = GameField.Create(definition, true, false);   // the light model: it stays up while building
                    field.transform.SetParent(transform, false);
                    if (Forced == null) LoadStacks(field);   // V2 (build 206, #34)
                    // V2 (GitHub #42): a shared build's parts arrive after the field is made: place it once they're in
                    placeWhenLoaded = Online.BuildTogether.Active && Online.BuildTogether.Current.Loading;
                    if (!placeWhenLoaded) Place();
                }
                catch (System.Exception e) {
                    Debug.LogWarning("[BuildField] " + e);
                    if (Forced != null) Forced = null;
                    else Choice = 0;
                    return;
                }
            }
            if (field != null && field.gameObject.activeSelf != want) field.gameObject.SetActive(want);
            if (want != shown) {
                shown = want;
                if (want) HideGrid();
                else ShowGrid();
            }
            if (placeWhenLoaded && !(Online.BuildTogether.Active && Online.BuildTogether.Current.Loading)) {
                placeWhenLoaded = false;
                Place();
            }
            // Simulate (not a game's): the field's pieces come alive in it, and go back after.
            if (simulating && !Sandbox.Running) {
                simulating = false;
                if (field != null) field.ShowOriginals();
            }
        }

        /// <summary>Moves the field so the build stands on a clear spot (nothing of the field or its pieces in the
        /// robot's footprint), the nearest one to the field's middle.</summary>
        public static void Place() {
            if (host == null || host.field == null) return;
            var field = host.field;
            field.transform.position = Vector3.zero;
            Physics.SyncTransforms();
            var any = false;
            var build = new Bounds();
            foreach (var part in PartsManager.FindLoadedObjects()) {
                if (part == null || part.IsDeleted()) continue;
                foreach (var r in part.GetComponentsInChildren<Renderer>()) {
                    if (!r.enabled) continue;
                    if (!any) { build = r.bounds; any = true; }
                    else build.Encapsulate(r.bounds);
                }
            }
            var size = Mathf.Clamp(any ? Mathf.Max(build.size.x, build.size.z) : 18f, 12f, 40f) + (Forced != null ? 14f : 3f);   // (room to turn when it's driven)
            var middle = any ? build.center : Vector3.zero;
            var tiles = new Bounds();
            var first = true;
            var pieces = new List<Vector3>();
            var pins = new List<Vector3>();   // V2 (build 197): standing or lying on the tiles, by themselves
            foreach (var r in field.GetComponentsInChildren<MeshRenderer>()) {
                if (first) { tiles = r.bounds; first = false; }
                else tiles.Encapsulate(r.bounds);
                // V2 (build 197): by their own name or their piece's (a Pin's and Cup's halves are named by the half, so
                // they weren't found and a build could be put on top of one)
                bool Named(string start) => r.name.StartsWith(start) || (r.transform.parent != null && r.transform.parent.name.StartsWith(start));
                if (Named("276-9250-80x") || Named("276-9250-81x") || Named("276-8868-001") || Named("276-8868-20")) pieces.Add(r.bounds.center);
                if (Named("276-9250-80x")) pins.Add(r.bounds.center);
            }
            var half = Mathf.Min(tiles.extents.x, tiles.extents.z) - size / 2f - 8f;
            Vector3? best = null;
            var bestAhead = float.MaxValue;
            for (var x = -half; x <= half; x += 3f)
                for (var z = -half; z <= half; z += 3f) {
                    var p = new Vector3(tiles.center.x + x, 0f, tiles.center.z + z);
                    if (Forced == null && best.HasValue && new Vector2(x, z).sqrMagnitude >= new Vector2(best.Value.x - tiles.center.x, best.Value.z - tiles.center.z).sqrMagnitude) continue;
                    if (Physics.CheckBox(p + Vector3.up * 9f, new Vector3(size / 2f, 8.5f, size / 2f), Quaternion.identity, 1 << Sandbox.FieldLayer, QueryTriggerInteraction.Ignore)) continue;
                    if (pieces.Any(q => Mathf.Abs(q.x - p.x) < size / 2f + 4f && Mathf.Abs(q.z - p.z) < size / 2f + 4f)) continue;
                    if (Forced != null) {
                        // the clear spot with a Pin most nearly straight ahead (+Z), about 18" past the robot's front
                        var ahead = pins.Count > 0 ? pins.Min(q => Mathf.Abs(q.x - p.x) * 3f + Mathf.Abs(q.z - p.z - size / 2f - 12f)) : 0f;
                        ahead += new Vector2(x, z).magnitude * 0.02f;
                        // nothing between it and the camera behind it
                        var back = new Vector3(0f, 0f, -size / 2f - 16f);
                        if (Physics.CheckBox(p + back + Vector3.up * 12f, new Vector3(9f, 11f, 16f), Quaternion.identity, 1 << Sandbox.FieldLayer, QueryTriggerInteraction.Ignore)
                            || pieces.Any(q => Mathf.Abs(q.x - p.x) < 9f && Mathf.Abs(q.z - p.z - back.z) < 16f)) ahead += 20f;
                        if (ahead >= bestAhead) continue;
                        bestAhead = ahead;
                    }
                    best = p;
                }
            var spot = best ?? tiles.center;
            field.transform.position = new Vector3(middle.x - spot.x, Forced != null && any ? build.min.y : 0f, middle.z - spot.z);
        }

        /// <summary>Called by Sandbox.Begin before it builds: a plain simulation on the chosen field.</summary>
        public static void BeforeSimulate() {
            if (host == null || Sandbox.Hosted || !host.shown || host.field == null) return;
            var field = host.field;
            Sandbox.FloorHeight = field.transform.position.y;   // the tiles' top
            Sandbox.BuildEnvironment = root => {
                if (field == null) return;
                if (field.definition.HighStakes) field.MakeHighStakesPieces(root);
                else {
                    var (pins, cups, _) = field.MakePieces(root);
                    field.SettleStacks(root, pins, cups);   // V2 (build 206, #34): as deep in the Goals as they're drawn
                }
            };
            host.simulating = true;
        }

        /// <summary>Called by Sandbox.Stop: what BeforeSimulate set is cleared.</summary>
        public static void AfterSimulate() {
            if (host == null || !host.simulating) return;
            Sandbox.FloorHeight = null;
            Sandbox.BuildEnvironment = null;
        }

        // The build's grid planes and axis lines would show through the tiles.
        private void HideGrid() {
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if ((r.gameObject.layer == 9 || (r is LineRenderer && r.transform.parent != null && r.transform.parent.gameObject.layer == 9) || r.name == "Red Line" || r.name == "Blue Line")
                    && r.enabled && !r.transform.IsChildOf(transform)) {
                    r.enabled = false;
                    hiddenGrid.Add(r);
                }
        }

        private void ShowGrid() {
            foreach (var r in hiddenGrid)
                if (r != null) r.enabled = true;
            hiddenGrid.Clear();
        }
    }
}
