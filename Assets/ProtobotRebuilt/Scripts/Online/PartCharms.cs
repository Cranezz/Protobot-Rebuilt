using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Interface;
using Protobot.Motion;
using Protobot.StateSystems;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Protobot.Online {
    /// <summary>
    /// V2 (build 150, the owner's ask): charms, little ornaments hung anywhere on the robot that swing as it moves; purely
    /// for looks (no collider, no weight). Build 166: charms are counted (a duplicate adds one) and a build hangs
    /// as many of each as its opener owns; a build holds up to <see cref="MaxPerBuild"/>. Saved in the part's state ("charms:id@x,y,z|...", the point in the part's
    /// own frame), so everyone who opens or shares the build sees them; they follow the part in Simulate and games
    /// (<see cref="Sandbox.SimPoint"/>). Hanging: the properties panel's Hang a charm, then a click on the robot.
    /// </summary>
    public class PartCharms : MonoBehaviour {
        public const string Key = "charms";
        public const int MaxPerBuild = 3;
        private const float Length = 0.8f;      // inches of chain from the loop to the charm
        private const float Size = 1.4f;        // the models are made about 0.8" long: charms are 1" or so
        private const float Gravity = 386.1f;   // in/s²
        private static PartCharms instance;
        private long seenVersion = -1;
        private readonly Dictionary<SavedObject, string> applied = new();
        private readonly Dictionary<SavedObject, List<Hanging>> hung = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode) return;
            var go = new GameObject("Part Charms") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PartCharms>();
        }

        public struct Spot {
            public string id;
            public Vector3 local;
            public string tracker;   // V2 (build 182): a stat tracker copy ("charm.dice~t123@x,y,z"), else null
        }

        public static List<Spot> Of(GameObject part) {
            var list = new List<Spot>();
            var token = Dynamics.Token(part, Key);
            if (string.IsNullOrEmpty(token)) return list;
            foreach (var entry in token.Split('|')) {
                var bits = entry.Split('@');
                if (bits.Length < 2) continue;
                var xyz = bits[1].Split(',');
                if (xyz.Length < 3) continue;
                float F(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 0f;
                var name = bits[0].Split('~');
                list.Add(new Spot { id = name[0], tracker = name.Length > 1 && name[1].Length > 0 ? name[1] : null, local = new Vector3(F(xyz[0]), F(xyz[1]), F(xyz[2])) });
            }
            return list;
        }

        private static string Write(IEnumerable<Spot> spots) {
            string F(float f) => f.ToString("0.###", CultureInfo.InvariantCulture);
            var list = spots.Select(s => s.id + (s.tracker != null ? "~" + s.tracker : "") + "@" + F(s.local.x) + "," + F(s.local.y) + "," + F(s.local.z)).ToList();
            return list.Count > 0 ? string.Join("|", list) : null;
        }

        private static IEnumerable<SavedObject> Live() =>
            Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)
                  .Where(s => s.gameObject.activeInHierarchy && !s.gameObject.IsDeleted() && !string.IsNullOrEmpty(s.state) && s.state.Contains(Key + ":"));

        /// <summary>Charms hanging (and shown) in the open build (all, or of one kind).</summary>
        public static int Used(string id = null) {
            var shown = Allowance();
            var n = 0;
            foreach (var pair in shown) {
                var spots = Of(pair.Key.gameObject);
                for (var i = 0; i < spots.Count && i < pair.Value.Length; i++)
                    if (pair.Value[i] && (id == null || spots[i].id == id)) n++;
            }
            return n;
        }

        /// <summary>V2 (build 166): how many of a charm this player can still hang (owned, less those on the robot).</summary>
        public static int Left(string id) => Mathf.Max(0, Cosmetics.CountOf(id) - Used(id));

        /// <summary>V2 (build 166, the owner's rule): a build's charms show only as many of each kind as the person who
        /// opened it owns, so a build someone sent with charms you haven't won shows none of those (they stay in the
        /// file). Other players' robots in an online match show theirs. Per part, which of its charms show.</summary>
        public static Dictionary<SavedObject, bool[]> Allowance() {
            var shown = new Dictionary<SavedObject, bool[]>();
            var left = new Dictionary<string, int>();
            var trackersUsed = new HashSet<string>();   // V2 (build 182): each tracker copy shows once
            foreach (var saved in Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)
                         .Where(x => !x.gameObject.IsDeleted() && !string.IsNullOrEmpty(x.state) && x.state.Contains(Key + ":")).OrderBy(x => x.uid).ThenBy(x => x.GetInstanceID())) {
                var spots = Of(saved.gameObject);
                var mask = new bool[spots.Count];
                var others = saved.GetComponent<NetPart>() is NetPart net && net.robot != Sandbox.LocalRobot;
                for (var i = 0; i < spots.Count; i++) {
                    if (others) { mask[i] = true; continue; }
                    // V2 (build 182): a tracker this player owns shows as itself; plain copies use what's left after
                    // the player's trackers of that charm
                    if (spots[i].tracker != null && Cosmetics.FindTracker(spots[i].tracker) is Cosmetics.Tracker mine && mine.charm == spots[i].id
                        && trackersUsed.Add(spots[i].tracker)) { mask[i] = true; continue; }
                    if (!left.TryGetValue(spots[i].id, out var n)) n = Cosmetics.CountOf(spots[i].id) - Cosmetics.TrackersOf(spots[i].id).Count();
                    mask[i] = n > 0;
                    left[spots[i].id] = n - 1;
                }
                shown[saved] = mask;
            }
            return shown;
        }

        /// <summary>V2 (build 182): the stat trackers hanging (and shown) on the open robot.</summary>
        public static List<(SavedObject part, Cosmetics.Tracker tracker)> HungTrackers() {
            var list = new List<(SavedObject, Cosmetics.Tracker)>();
            foreach (var pair in Allowance()) {
                if (pair.Key.GetComponent<NetPart>() is NetPart net && net.robot != Sandbox.LocalRobot) continue;
                if (!pair.Key.gameObject.activeInHierarchy) continue;
                var spots = Of(pair.Key.gameObject);
                for (var i = 0; i < spots.Count && i < pair.Value.Length; i++)
                    if (pair.Value[i] && spots[i].tracker != null && Cosmetics.FindTracker(spots[i].tracker) is Cosmetics.Tracker t && t.charm == spots[i].id)
                        list.Add((pair.Key, t));
            }
            return list;
        }

        /// <summary>V2 (build 182): plain (not tracker) copies of a charm the player can still hang.</summary>
        public static int PlainLeft(string id) {
            var plainUsed = 0;
            foreach (var pair in Allowance()) {
                var spots = Of(pair.Key.gameObject);
                for (var i = 0; i < spots.Count && i < pair.Value.Length; i++)
                    if (pair.Value[i] && spots[i].id == id && !(spots[i].tracker != null && Cosmetics.FindTracker(spots[i].tracker) != null)) plainUsed++;
            }
            return Mathf.Max(0, Cosmetics.CountOf(id) - Cosmetics.TrackersOf(id).Count() - plainUsed);
        }

        public static bool TrackerHung(string tracker) => HungTrackers().Any(h => h.tracker.id == tracker);

        /// <summary>Why this charm (or this tracker copy of it) can't be hung now (null: it can).</summary>
        public static string Refusal(Cosmetics.Item charm, string tracker = null) {
            if (charm == null || Cosmetics.CountOf(charm.id) <= 0) return "Not yours yet: open the Charm case in the Shop to win it";
            if (tracker != null) {
                if (Cosmetics.FindTracker(tracker) == null) return "That stat tracker isn't yours";
                if (TrackerHung(tracker)) return "That stat tracker is already on this robot";
                if (Used() >= MaxPerBuild) return "A robot can carry " + MaxPerBuild + " charms: take one off first";
                return null;
            }
            if (Cosmetics.TrackersOf(charm.id).Any() && PlainLeft(charm.id) <= 0) {
                var have = Cosmetics.CountOf(charm.id) - Cosmetics.TrackersOf(charm.id).Count();
                return have <= 0 ? "Your " + charm.name + " is a stat tracker: hang it from its own tile" : "All your plain " + charm.name + " charms are on this robot";
            }
            if (Left(charm.id) <= 0) {
                var have = Cosmetics.CountOf(charm.id);
                return have == 1 ? "Your " + charm.name + " is already on this robot: take it off there first"
                                 : "All " + have + " of your " + charm.name + " charms are on this robot";
            }
            if (Used() >= MaxPerBuild) return "A robot can carry " + MaxPerBuild + " charms: take one off first";
            return null;
        }

        public static void Hang(GameObject part, Cosmetics.Item charm, Vector3 local, string tracker = null) {
            var refusal = Refusal(charm, tracker);
            if (refusal != null) {
                Interface.Interface.Say(refusal, false);
                return;
            }
            var spots = Of(part);
            spots.Add(new Spot { id = charm.id, local = local, tracker = tracker });
            Change(part, spots);
            Audio.Sounds.Play(Audio.Sounds.Clack, 0.45f);
        }

        public static void TakeOff(GameObject part, int index) {
            var spots = Of(part);
            if (index < 0 || index >= spots.Count) return;
            spots.RemoveAt(index);
            Change(part, spots);
            Audio.Sounds.Play(Audio.Sounds.Tick, 0.4f);
        }

        private static void Change(GameObject part, List<Spot> spots) {
            var before = new CharmElement(part);
            Dynamics.SetToken(part, Key, Write(spots));
            StateSystem.AddElement(before);
            StateSystem.AddState(new CharmElement(part));
            if (instance != null) instance.seenVersion = -1;
        }

        // ------------------------------------------------------------------ hanging one: a click on the robot

        public static Cosmetics.Item Placing { get; private set; }
        public static string PlacingTracker { get; private set; }   // V2 (build 182)

        public static void BeginPlacing(Cosmetics.Item charm, string tracker = null) {
            var refusal = Refusal(charm, tracker);
            if (refusal != null) {
                Interface.Interface.Say(refusal, false);
                return;
            }
            if (Placing == null) ToolBlock.Push();
            Placing = charm;
            PlacingTracker = tracker;
            placingSince = Time.frameCount;
        }

        public static void StopPlacing() {
            if (Placing == null) return;
            Placing = null;
            ToolBlock.Pop();
            if (instance != null && instance.ghost != null) Destroy(instance.ghost.gameObject);
        }

        private static int placingSince;
        private Transform ghost;
        private string ghostId;

        // Placing (from the parts list or the properties panel): a see-through charm hangs where it would go under the
        // mouse; a click hangs it there. Esc or a right click stops.
        private void Update() {
            if (Placing == null) return;
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (mouse != null && mouse.rightButton.wasPressedThisFrame) || Sandbox.Running) {
                StopPlacing();
                return;
            }
            if (ghost == null || ghostId != Placing.id) {
                if (ghost != null) Destroy(ghost.gameObject);
                ghost = Rig(Placing, transform, true, out _, out _, out _);
                ghostId = Placing.id;
            }
            var over = mouse == null || (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject());
            GameObject part = null;
            var point = Vector3.zero;
            var found = !over && Under(mouse.position.ReadValue(), out part, out point);
            ghost.gameObject.SetActive(found);
            KeyHint.Show("Esc", found ? "Click to hang the " + Placing.name + " here" : "Point at the robot where the " + Placing.name + " should hang");
            if (!found) return;
            ghost.position = point;
            ghost.rotation = Quaternion.identity;
            if (!mouse.leftButton.wasPressedThisFrame || Time.frameCount <= placingSince + 1) return;
            var charm = Placing;
            var tracker = PlacingTracker;
            StopPlacing();
            Hang(part, charm, part.transform.InverseTransformPoint(point), tracker);
        }

        // The part under the screen point and where a charm would hang from it.
        private static bool Under(Vector2 screen, out GameObject part, out Vector3 point) {
            part = null;
            point = default;
            var camera = PivotCamera.Main != null ? PivotCamera.Main.camera : Camera.main;
            if (camera == null) return false;
            var ray = camera.ScreenPointToRay(screen);
            const int mask = ~((1 << 2) | (1 << 5) | (1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12) | (1 << 14));
            foreach (var hit in Physics.RaycastAll(ray, 5000f, mask, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) {
                var saved = hit.collider.GetComponentInParent<SavedObject>();
                if (saved == null || saved.gameObject.IsDeleted()) continue;
                part = saved.gameObject;
                point = HangPoint(part, hit);
                return true;
            }
            return false;
        }

        // A charm on its loop and chain, hanging straight down from the root (see-through for the placing ghost).
        private static Transform Rig(Cosmetics.Item item, Transform parent, bool seeThrough, out Transform loop, out Transform link, out Transform model) {
            var root = new GameObject("Charm " + item.id).transform;
            root.SetParent(parent, false);
            loop = Piece(root, "Loop", Cosmetics.Cached("charmloop", () => Cosmetics.Torus(0.07f, 0.018f, 20, 8)), Steel);
            link = Piece(root, "Link", Cosmetics.Cached("charmlink", () => Cosmetics.Lathe(new[] { (0.012f, 0f), (0.012f, 1f), (0f, 1f) }, 8)), Steel);
            model = Model(item).transform;
            model.SetParent(root, false);
            model.localScale = Vector3.one * Size;
            link.localRotation = Quaternion.Euler(180f, 0f, 0f);
            link.localScale = new Vector3(1f, Length - 0.05f, 1f);
            model.localPosition = Vector3.down * Length;
            loop.localRotation = Quaternion.Euler(0f, 0f, 90f);
            if (seeThrough)
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) {
                    var m = new Material(r.sharedMaterial);
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 0f);
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    m.SetInt("_ZWrite", 0);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = 3000;
                    var c = m.GetColor("_BaseColor");
                    c.a = 0.55f;
                    m.SetColor("_BaseColor", c);
                    r.sharedMaterial = m;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            return root;
        }

        /// <summary>Where a charm clicked onto this spot hangs from: a side or underside as clicked; on a top face, moved
        /// out to the part's nearest side (a charm hanging from the middle of a top face would swing into the part).</summary>
        public static Vector3 HangPoint(GameObject part, RaycastHit hit) {
            var point = hit.point + hit.normal * 0.03f;
            if (hit.normal.y < 0.5f || !part.TryGetComponent(out Renderer renderer)) return point;
            var box = renderer.bounds;
            var away = point - box.center;
            if (Mathf.Abs(away.x) / Mathf.Max(box.extents.x, 0.01f) > Mathf.Abs(away.z) / Mathf.Max(box.extents.z, 0.01f))
                point.x = box.center.x + Mathf.Sign(away.x) * (box.extents.x + 0.05f);
            else point.z = box.center.z + Mathf.Sign(away.z) * (box.extents.z + 0.05f);
            return point;
        }

        // ------------------------------------------------------------------ drawing and swinging

        private class Hanging {
            public GameObject part;
            public Vector3 local;
            public Transform root, loop, link, model;
            public Vector3 bob, last;
            public float spin;
            public bool started;
            public Cosmetics.Tracker tracker;   // V2 (build 182)
            public TMPro.TextMeshPro[] digits;
            public long shownValue = -1;
        }

        private void LateUpdate() {
            var owns = OwnsSignature();
            if (Dynamics.Version != seenVersion || owns != seenOwns) {
                seenVersion = Dynamics.Version;
                seenOwns = owns;
                var shown = Allowance();   // V2 (build 166): only the charms this player owns
                foreach (var saved in Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None)) {
                    shown.TryGetValue(saved, out var mask);
                    var token = (Dynamics.Token(saved.gameObject, Key) ?? "") + "#" + (mask == null ? "" : string.Concat(mask.Select(b => b ? '1' : '0'))) + "#" + owns;
                    applied.TryGetValue(saved, out var was);
                    if ((was ?? "") == token) continue;
                    Rebuild(saved, mask);
                    applied[saved] = token;
                }
                foreach (var gone in hung.Keys.Where(k => k == null).ToList()) {
                    foreach (var h in hung[gone]) if (h.root != null) Destroy(h.root.gameObject);
                    hung.Remove(gone);
                    applied.Remove(gone);
                }
            }
            var dt = Mathf.Min(Time.deltaTime, 0.05f);
            foreach (var pair in hung) {
                var saved = pair.Key;
                if (saved == null) continue;
                var shown = saved.gameObject.activeInHierarchy && !saved.gameObject.IsDeleted();
                foreach (var h in pair.Value) {
                    if (h.root == null) continue;
                    if (h.root.gameObject.activeSelf != shown) h.root.gameObject.SetActive(shown);
                    if (shown) Swing(h, dt);
                    if (shown && h.digits != null) {   // V2 (build 182): the tracker's number
                        var value = StatTrackers.Value(h.tracker.id);
                        if (value != h.shownValue) {
                            h.shownValue = value;
                            foreach (var d in h.digits) if (d != null) d.text = StatTrackers.Digits(value);
                        }
                    }
                }
            }
        }

        private string seenOwns;
        private static string OwnsSignature() =>
            string.Join(",", Cosmetics.All.Where(i => i.kind == Cosmetics.Kind.Charm).Select(i => Cosmetics.CountOf(i.id))) + "/" + Sandbox.LocalRobot
            + "/" + string.Join(",", Cosmetics.Trackers.Select(t => t.id));   // V2 (build 182)

        private void Rebuild(SavedObject saved, bool[] mask) {
            if (hung.TryGetValue(saved, out var old)) foreach (var h in old) if (h.root != null) Destroy(h.root.gameObject);
            var list = new List<Hanging>();
            var spots = Of(saved.gameObject);
            for (var i = 0; i < spots.Count; i++) {
                var spot = spots[i];
                if (mask == null || i >= mask.Length || !mask[i]) continue;   // V2 (build 166): not one of this player's
                var item = Cosmetics.Find(spot.id);
                if (item == null) continue;   // a charm from a newer version
                var root = Rig(item, transform, false, out var loop, out var link, out var model);
                var h = new Hanging { part = saved.gameObject, local = spot.local, root = root, loop = loop, link = link, model = model };
                // V2 (build 182): a stat tracker this player owns carries its counter tag (other players' robots online
                // don't send their numbers: no tag there)
                var others = saved.GetComponent<NetPart>() is NetPart net && net.robot != Sandbox.LocalRobot;
                if (!others && spot.tracker != null && Cosmetics.FindTracker(spot.tracker) is Cosmetics.Tracker t && t.charm == spot.id) {
                    h.tracker = t;
                    h.digits = Tag(model);
                }
                list.Add(h);
            }
            if (list.Count > 0) hung[saved] = list;
            else hung.Remove(saved);
        }

        // V2 (build 182): the stat tracker's tag: a little dark plate clipped beside the charm with orange digits on both
        // faces (like a counter display), in the model's own units.
        private static TMPro.TextMeshPro[] Tag(Transform model) {
            var tag = new GameObject("Tracker tag").transform;
            tag.SetParent(model, false);
            tag.localPosition = new Vector3(0.36f, -0.22f, 0f);
            var plate = Piece(tag, "Plate", Cosmetics.Cached("trackerplate", () => Box(1f, 0f)), Cosmetics.Lit(new Color(0.07f, 0.07f, 0.08f), 0.1f, 0.6f));
            plate.localScale = new Vector3(0.42f, 0.17f, 0.045f);
            var rim = Piece(tag, "Rim", Cosmetics.Cached("trackerplate", () => Box(1f, 0f)), Cosmetics.Lit(new Color(1f, 0.55f, 0.12f), 0.2f, 0.6f, 0.4f));
            rim.localScale = new Vector3(0.44f, 0.19f, 0.03f);
            var faces = new List<TMPro.TextMeshPro>();
            foreach (var side in new[] { 1f, -1f }) {
                var go = new GameObject("Digits");
                go.transform.SetParent(tag, false);
                go.transform.localPosition = new Vector3(0f, 0f, side * 0.024f);
                go.transform.localRotation = Quaternion.Euler(0f, side > 0f ? 180f : 0f, 0f);
                var tmp = go.AddComponent<TMPro.TextMeshPro>();
                tmp.rectTransform.sizeDelta = new Vector2(0.38f, 0.14f);
                tmp.alignment = TMPro.TextAlignmentOptions.Center;
                tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 0.05f;
                tmp.fontSizeMax = 1.2f;
                tmp.color = new Color(1f, 0.62f, 0.18f);
                if (Theme.Bold != null) tmp.font = Theme.Bold;
                tmp.text = "0";
                faces.Add(tmp);
            }
            return faces.ToArray();
        }

        private static Material Steel => Cosmetics.Lit(new Color(0.75f, 0.77f, 0.8f), 0.35f, 0.7f);

        private static Transform Piece(Transform parent, string name, Mesh mesh, Material material) {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go.transform;
        }

        // A pendulum on a chain from the hanging point: gravity, the point's own motion, a little air drag.
        private static void Swing(Hanging h, float dt) {
            var world = h.part.transform.TransformPoint(h.local);
            var anchor = Sandbox.Running ? Sandbox.SimPoint(h.part, world) : world;
            if (!h.started) {
                h.bob = h.last = anchor + Vector3.down * Length;
                h.started = true;
            }
            const int steps = 3;
            var step = dt / steps;
            for (var i = 0; i < steps && step > 0f; i++) {
                var velocity = (h.bob - h.last) * Mathf.Exp(-2.2f * step);
                h.last = h.bob;
                h.bob += velocity + Vector3.down * (Gravity * step * step);
                var arm = h.bob - anchor;
                h.bob = anchor + (arm.sqrMagnitude > 1e-8f ? arm.normalized : Vector3.down) * Length;
            }
            if ((h.bob - anchor).sqrMagnitude > 100f) h.bob = h.last = anchor + Vector3.down * Length;   // jumped (a build opened, the field placed)
            var down = (h.bob - anchor).normalized;
            var sideways = Vector3.ProjectOnPlane(h.bob - h.last, down).magnitude / Mathf.Max(dt, 1e-4f);
            h.spin += (12f + sideways * 6f) * dt;
            var turn = Quaternion.FromToRotation(Vector3.down, down) * Quaternion.Euler(0f, h.spin, 0f);
            h.loop.position = anchor;
            h.loop.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Cross(down, Vector3.right).sqrMagnitude > 0.01f ? Vector3.Cross(down, Vector3.right).normalized : Vector3.forward);
            h.link.position = h.bob;
            h.link.rotation = Quaternion.FromToRotation(Vector3.up, -down);
            h.link.localScale = new Vector3(1f, Length - 0.05f, 1f);
            h.model.position = h.bob;
            h.model.rotation = turn;
        }

        // ------------------------------------------------------------------ the charms' models (top at the origin, hanging along -y)

        public static GameObject Model(Cosmetics.Item item) {
            var root = new GameObject("Charm model " + item.id);
            void Part(Mesh mesh, Material mat, Vector3 at, Quaternion? turn = null, Vector3? scale = null) {
                var go = new GameObject("Part");
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = at;
                go.transform.localRotation = turn ?? Quaternion.identity;
                go.transform.localScale = scale ?? Vector3.one;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            var c = item.color;
            var side = Quaternion.Euler(90f, 0f, 0f);
            switch (item.id) {
                case "charm.dice": {
                    Part(Cosmetics.Cached("charmbox", () => Box(0.5f, 0.06f)), Cosmetics.Lit(c, 0f, 0.5f), new Vector3(0f, -0.3f, 0f));
                    var pip = Cosmetics.Cached("charmpip", () => Cosmetics.Sphere(0.05f));
                    var black = Cosmetics.Lit(new Color(0.05f, 0.05f, 0.06f));
                    foreach (var p in new[] { Vector2.zero, new(0.13f, 0.13f), new(-0.13f, -0.13f), new(0.13f, -0.13f), new(-0.13f, 0.13f) })
                        Part(pip, black, new Vector3(p.x, -0.3f + p.y, 0.235f));
                    foreach (var p in new[] { new Vector2(0.12f, 0.12f), new(-0.12f, -0.12f) }) Part(pip, black, new Vector3(0.235f, -0.3f + p.y, p.x));
                    foreach (var p in new[] { new Vector2(0.12f, -0.12f), new(-0.12f, 0.12f), Vector2.zero }) Part(pip, black, new Vector3(-0.235f, -0.3f + p.y, p.x));
                    break;
                }
                case "charm.gear":
                    Part(Cosmetics.Cached("charmgear", () => Cosmetics.GearMesh(0.42f, 0.34f, 12, 0.1f, 0.1f)), Cosmetics.Lit(c, 0.2f, 0.55f), new Vector3(0f, -0.45f, 0f), side);
                    break;
                case "charm.cone":
                    Part(Cosmetics.Cached("charmcone", () => Cosmetics.Lathe(new[] { (0.28f, 0f), (0.05f, 0.62f), (0f, 0.62f) }, 24)), Cosmetics.Lit(c, 0f, 0.4f), new Vector3(0f, -0.72f, 0f));
                    Part(Cosmetics.Cached("charmband", () => Cosmetics.Torus(0.17f, 0.025f, 24, 6)), Cosmetics.Lit(Color.white), new Vector3(0f, -0.42f, 0f));
                    Part(Cosmetics.Cached("charmconebase", () => Box(0.62f, 0.02f, 0.06f)), Cosmetics.Lit(new Color(0.08f, 0.08f, 0.09f)), new Vector3(0f, -0.75f, 0f));
                    break;
                case "charm.wheel":
                    Part(Cosmetics.Cached("charmtire", () => Cosmetics.Torus(0.3f, 0.1f, 32, 10)), Cosmetics.Lit(new Color(0.12f, 0.12f, 0.13f), 0f, 0.2f), new Vector3(0f, -0.42f, 0f), side);
                    Part(Cosmetics.Cached("charmhub", () => Cosmetics.Lathe(new[] { (0.24f, -0.07f), (0.24f, 0.07f), (0f, 0.07f) }, 24)), Cosmetics.Lit(c, 0f, 0.45f), new Vector3(0f, -0.42f, 0f), side);
                    break;
                case "charm.pin": {
                    var half = Cosmetics.Cached("charmpin", () => Cosmetics.Lathe(new[] { (0.16f, 0f), (0.26f, 0.08f), (0.26f, 0.2f), (0.13f, 0.4f), (0f, 0.4f) }, 24));
                    Part(half, Cosmetics.Lit(c, 0f, 0.4f), new Vector3(0f, -0.82f, 0f));
                    Part(half, Cosmetics.Lit(item.color2, 0f, 0.4f), new Vector3(0f, -0.06f, 0f), Quaternion.Euler(180f, 0f, 0f));
                    break;
                }
                case "charm.duck":
                    Part(Cosmetics.Cached("charmduckbody", () => Cosmetics.Sphere(0.28f)), Cosmetics.Lit(c, 0f, 0.6f), new Vector3(0f, -0.55f, 0f), null, new Vector3(1.25f, 0.85f, 1f));
                    Part(Cosmetics.Cached("charmduckhead", () => Cosmetics.Sphere(0.17f)), Cosmetics.Lit(c, 0f, 0.6f), new Vector3(0.16f, -0.3f, 0f));
                    Part(Cosmetics.Cached("charmbeak", () => Cosmetics.Lathe(new[] { (0.07f, 0f), (0f, 0.14f) }, 12)), Cosmetics.Lit(new Color(1f, 0.5f, 0.1f)), new Vector3(0.3f, -0.32f, 0f), Quaternion.Euler(0f, 0f, -90f));
                    break;
                case "charm.trophy": {
                    var gold = Cosmetics.Lit(c, 0.35f, 0.75f);
                    Part(Cosmetics.Cached("charmcup", () => Cosmetics.Lathe(new[] { (0.16f, 0f), (0.16f, 0.06f), (0.04f, 0.1f), (0.04f, 0.3f), (0.26f, 0.42f), (0.28f, 0.7f), (0.24f, 0.7f), (0f, 0.48f) }, 28)), gold, new Vector3(0f, -0.82f, 0f));
                    var handle = Cosmetics.Cached("charmhandle", () => Cosmetics.Torus(0.08f, 0.02f, 16, 6));
                    Part(handle, gold, new Vector3(0.29f, -0.27f, 0f), side);
                    Part(handle, gold, new Vector3(-0.29f, -0.27f, 0f), side);
                    break;
                }
                // V2 (build 182): more charms
                case "charm.donut":
                    Part(Cosmetics.Cached("charmdough", () => Cosmetics.Torus(0.24f, 0.12f, 32, 12)), Cosmetics.Lit(new Color(0.85f, 0.6f, 0.3f), 0f, 0.3f), new Vector3(0f, -0.4f, 0f), side);
                    Part(Cosmetics.Cached("charmicing", () => Cosmetics.Torus(0.24f, 0.1f, 32, 12)), Cosmetics.Lit(c, 0f, 0.6f), new Vector3(0f, -0.4f, 0.035f), side);
                    break;
                case "charm.battery": {
                    Part(Cosmetics.Cached("charmcell", () => Cosmetics.Lathe(new[] { (0.15f, 0f), (0.15f, 0.62f), (0f, 0.62f) }, 24)), Cosmetics.Lit(new Color(0.1f, 0.1f, 0.11f), 0f, 0.5f), new Vector3(0f, -0.82f, 0f));
                    Part(Cosmetics.Cached("charmcellband", () => Cosmetics.Lathe(new[] { (0.155f, 0f), (0.155f, 0.24f), (0f, 0.24f) }, 24)), Cosmetics.Lit(c, 0f, 0.5f), new Vector3(0f, -0.82f, 0f));
                    Part(Cosmetics.Cached("charmnub", () => Cosmetics.Lathe(new[] { (0.06f, 0f), (0.06f, 0.06f), (0f, 0.06f) }, 16)), Steel, new Vector3(0f, -0.2f, 0f));
                    break;
                }
                case "charm.cup":   // the Override cup, small
                    Part(Cosmetics.Cached("charmovcup", () => Cosmetics.Lathe(new[] { (0.22f, 0f), (0.22f, 0.05f), (0.3f, 0.5f), (0.26f, 0.5f), (0.18f, 0.1f), (0f, 0.1f) }, 24)), Cosmetics.Lit(c, 0f, 0.35f), new Vector3(0f, -0.7f, 0f));
                    Part(Cosmetics.Cached("charmcupring", () => Cosmetics.Torus(0.29f, 0.025f, 24, 6)), Cosmetics.Lit(new Color(1f, 0.82f, 0.1f)), new Vector3(0f, -0.2f, 0f));
                    break;
                case "charm.bulb":
                    Part(Cosmetics.Cached("charmglass", () => Cosmetics.Lathe(new[] { (0f, 0f), (0.16f, 0.06f), (0.27f, 0.25f), (0.25f, 0.45f), (0.12f, 0.6f), (0.11f, 0.7f) }, 24)), Cosmetics.Lit(c, 0f, 0.9f, 1.4f), new Vector3(0f, -0.95f, 0f));
                    Part(Cosmetics.Cached("charmbase", () => Cosmetics.Lathe(new[] { (0.12f, 0f), (0.12f, 0.2f), (0.05f, 0.26f), (0f, 0.26f) }, 20)), Steel, new Vector3(0f, -0.27f, 0f));
                    break;
                case "charm.rocket": {
                    Part(Cosmetics.Cached("charmrocket", () => Cosmetics.Lathe(new[] { (0.1f, 0f), (0.14f, 0.1f), (0.14f, 0.5f), (0.08f, 0.68f), (0f, 0.78f) }, 24)), Cosmetics.Lit(c, 0.1f, 0.6f), new Vector3(0f, -0.9f, 0f));
                    var red = Cosmetics.Lit(new Color(0.9f, 0.18f, 0.15f), 0f, 0.5f);
                    var fin = Cosmetics.Cached("charmfin", () => Box(0.02f, 0f, 0.2f));
                    for (var k = 0; k < 3; k++) {
                        var turn = Quaternion.Euler(0f, k * 120f, 0f);
                        Part(fin, red, new Vector3(0f, -0.82f, 0f) + turn * new Vector3(0.17f, 0f, 0f), turn, new Vector3(10f, 1f, 1f));
                    }
                    Part(Cosmetics.Cached("charmflame", () => Cosmetics.Lathe(new[] { (0.08f, 0f), (0f, -0.22f) }, 12)), Cosmetics.Lit(new Color(1f, 0.55f, 0.1f), 0f, 0.3f, 2f), new Vector3(0f, -0.9f, 0f));
                    break;
                }
                // V2 (build 191): more charms
                case "charm.mushroom": {
                    Part(Cosmetics.Cached("charmstem", () => Cosmetics.Lathe(new[] { (0.1f, 0f), (0.12f, 0.3f), (0f, 0.3f) }, 20)), Cosmetics.Lit(new Color(0.95f, 0.92f, 0.85f), 0f, 0.3f), new Vector3(0f, -0.85f, 0f));
                    Part(Cosmetics.Cached("charmcap", () => Cosmetics.Lathe(new[] { (0.06f, 0f), (0.34f, 0.04f), (0.3f, 0.2f), (0.15f, 0.32f), (0f, 0.34f) }, 24)), Cosmetics.Lit(c, 0f, 0.5f), new Vector3(0f, -0.58f, 0f));
                    var spot = Cosmetics.Cached("charmspot", () => Cosmetics.Sphere(0.045f));
                    var white = Cosmetics.Lit(Color.white, 0f, 0.4f);
                    for (var k = 0; k < 5; k++) {
                        var a = k * Mathf.PI * 2f / 5f;
                        Part(spot, white, new Vector3(Mathf.Cos(a) * 0.22f, -0.42f, Mathf.Sin(a) * 0.22f));
                    }
                    Part(spot, white, new Vector3(0f, -0.25f, 0f));
                    break;
                }
                case "charm.wrench": {
                    var steel = Cosmetics.Lit(c, 0.3f, 0.7f);
                    Part(Cosmetics.Cached("charmwrenchbar", () => Box(0.08f, 0.01f, 0.6f)), steel, new Vector3(0f, -0.55f, 0f), null, new Vector3(1f, 1f, 0.5f));
                    Part(Cosmetics.Cached("charmwrenchhead", () => Cosmetics.Torus(0.1f, 0.04f, 20, 8)), steel, new Vector3(0f, -0.95f, 0f), side);
                    Part(Cosmetics.Cached("charmwrenchring", () => Cosmetics.Torus(0.08f, 0.035f, 20, 8)), steel, new Vector3(0f, -0.2f, 0f), side);
                    break;
                }
                case "charm.ghost": {
                    Part(Cosmetics.Cached("charmghost", () => Cosmetics.Lathe(new[] { (0.26f, 0f), (0.28f, 0.1f), (0.27f, 0.4f), (0.2f, 0.58f), (0f, 0.64f) }, 24)), Cosmetics.Lit(c, 0f, 0.5f, 0.35f), new Vector3(0f, -0.9f, 0f));
                    var eye = Cosmetics.Cached("charmeye", () => Cosmetics.Sphere(0.05f));
                    var black = Cosmetics.Lit(new Color(0.05f, 0.05f, 0.06f));
                    Part(eye, black, new Vector3(0.09f, -0.5f, 0.24f));
                    Part(eye, black, new Vector3(-0.09f, -0.5f, 0.24f));
                    break;
                }
                case "charm.planet":
                    Part(Cosmetics.Cached("charmplanet", () => Cosmetics.Sphere(0.25f)), Cosmetics.Lit(c, 0f, 0.4f), new Vector3(0f, -0.5f, 0f));
                    Part(Cosmetics.Cached("charmplanetring", () => Cosmetics.Torus(0.4f, 0.03f, 40, 6)), Cosmetics.Lit(new Color(0.9f, 0.85f, 0.7f), 0.2f, 0.6f), new Vector3(0f, -0.5f, 0f), Quaternion.Euler(25f, 0f, 15f), new Vector3(1f, 0.3f, 1f));
                    break;
                case "charm.star":
                    Part(Cosmetics.Cached("charmstar", () => Star(0.36f, 0.16f, 0.1f)), Cosmetics.Lit(c, 0.3f, 0.75f, 0.5f), new Vector3(0f, -0.42f, 0f));
                    break;
                // V2 (build 191): the case label was lost (the Mythic crystal drew nothing)
                case "charm.crystal":
                    Part(Cosmetics.Cached("charmgem", () => Cosmetics.Lathe(new[] { (0f, 0f), (0.24f, 0.32f), (0.24f, 0.42f), (0f, 0.78f) }, 6)), Cosmetics.Lit(c, 0.2f, 0.85f, 1.6f), new Vector3(0f, -0.85f, 0f));
                    break;
            }
            return root;
        }

        // V2 (build 182): a five-pointed star facing +z, `thick` deep, centred on the origin.
        private static Mesh Star(float outer, float inner, float thick) {
            var outline = new List<Vector2>();
            for (var i = 0; i < 10; i++) {
                var a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                outline.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? outer : inner));
            }
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (var z in new[] { thick / 2f, -thick / 2f }) {
                var center = v.Count;
                v.Add(new Vector3(0f, 0f, z * 1.6f));   // a little raised in the middle
                for (var i = 0; i < 10; i++) v.Add(new Vector3(outline[i].x, outline[i].y, z));
                for (var i = 0; i < 10; i++) {
                    int p = center + 1 + i, q = center + 1 + (i + 1) % 10;
                    if (z > 0) t.AddRange(new[] { center, q, p }); else t.AddRange(new[] { center, p, q });
                }
            }
            var s = v.Count;
            for (var i = 0; i < 10; i++) {
                var o = outline[i];
                v.Add(new Vector3(o.x, o.y, thick / 2f));
                v.Add(new Vector3(o.x, o.y, -thick / 2f));
            }
            for (var i = 0; i < 10; i++) {
                int p = s + i * 2, q = s + (i + 1) % 10 * 2;
                t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 });
            }
            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A box with chamfered-looking edges (just a box: size across, height, depth = size unless given).
        private static Mesh Box(float size, float bevel, float height = -1f) {
            var h = height > 0f ? height : size;
            var mesh = new Mesh();
            var half = new Vector3(size / 2f, h / 2f, size / 2f);
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            void Face(Vector3 normal, Vector3 u, Vector3 w) {
                var b = v.Count;
                var center = Vector3.Scale(normal, half);
                var du = Vector3.Scale(u, half);
                var dw = Vector3.Scale(w, half);
                v.Add(center - du - dw); v.Add(center + du - dw); v.Add(center + du + dw); v.Add(center - du + dw);
                for (var i = 0; i < 4; i++) n.Add(normal);
                t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            Face(Vector3.up, Vector3.right, Vector3.forward);
            Face(Vector3.down, Vector3.forward, Vector3.right);
            Face(Vector3.right, Vector3.forward, Vector3.up);
            Face(Vector3.left, Vector3.up, Vector3.forward);
            Face(Vector3.forward, Vector3.up, Vector3.right);
            Face(Vector3.back, Vector3.right, Vector3.up);
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private class CharmElement : IElement {
            private readonly GameObject part;
            private readonly string value;

            public CharmElement(GameObject part) {
                this.part = part;
                value = Dynamics.Token(part, Key);
            }

            public void Load() {
                if (part == null) return;
                Dynamics.SetToken(part, Key, value);
                if (instance != null) instance.seenVersion = -1;
            }
        }
    }
}
