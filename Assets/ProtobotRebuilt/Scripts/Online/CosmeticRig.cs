using System.Collections.Generic;
using System.Linq;
using Protobot.Game;
using Protobot.Motion;
using TMPro;
using UnityEngine;

namespace Protobot.Online {
    /// <summary>
    /// V2 (Phase C): a robot's cosmetics (Cosmetics): a hat floating over its top, an aura ring round it on the floor, light
    /// under it and a trail behind it. Nothing is a part: plain renderers, no colliders, under their own root (not the
    /// build). The robot is followed through one of its parts (the biggest): `Sandbox.SimPoint` while it's simulated, its
    /// transform otherwise. The robot's own cosmetics are shown in games and Simulate (`Driver`); an online match shows
    /// every robot's (`OnlineMatch.LoadRobots` -> Show).
    /// </summary>
    public class CosmeticRig : MonoBehaviour {
        private static readonly Dictionary<int, CosmeticRig> rigs = new();
        public static IReadOnlyDictionary<int, CosmeticRig> Rigs => rigs;

        private GameObject anchor;
        private Vector3 anchorStart;
        private Quaternion anchorStartRot;
        private Vector3 topLocal, centerLocal, bottomLocal;
        private Vector2 footprint;
        private Transform hat, aura, aura2, glow, trail;
        private Transform spin;
        private bool spinsOnZ;
        public string loadout;
        public int partCount;
        private List<GameObject> parts;
        private string plateName;

        // V2 (build 146): copies of parts' meshes drawn over them (neon edges, finishes) and name plate panels, each
        // following one part (its sim copy while simulated).
        private class Overlay {
            public GameObject part;
            public Transform source, self;
            public Renderer sourceRenderer, renderer;
            public bool scaled = true;
            public List<Renderer> hide;   // V2 (build 154): the license plate's own renderers, hidden under a styled plate
            public List<Renderer> hiddenCopies;
        }
        private readonly List<(Renderer renderer, UnityEngine.Rendering.ShadowCastingMode mode)> hidden = new();
        private readonly List<Overlay> overlays = new();
        private Transform banner;
        private float bannerHeight;
        /// <summary>Which way the banner faces (the Locker's turntable view); null: toward the main camera.</summary>
        public Vector3? faceDirection;

        /// <summary>Shows a loadout on a robot (its parts as built); replaces what that robot had. <paramref name="name"/>:
        /// the player's name, on a name plate banner when the robot has no license plate.</summary>
        public static CosmeticRig Show(int robot, IEnumerable<GameObject> parts, string loadout, string name = null) {
            Clear(robot);
            var list = parts.Where(p => p != null).ToList();
            var items = Cosmetics.Parse(loadout).ToList();
            if (list.Count == 0 || items.Count == 0) return null;
            var rig = new GameObject("Cosmetics " + robot).AddComponent<CosmeticRig>();
            rig.loadout = loadout;
            rig.partCount = list.Count;
            rig.parts = list;
            rig.plateName = string.IsNullOrWhiteSpace(name) ? "ROBOT" : name;
            if (!rig.Measure(list)) {
                Destroy(rig.gameObject);
                return null;
            }
            foreach (var item in items) rig.Make(item);
            rigs[robot] = rig;
            rig.LateUpdate();
            return rig;
        }

        // V2 (build 154): the plates show again. Run at once by Clear (Destroy waits for the frame's end: a rig shown
        // straight after would find them hidden and the old one's OnDestroy would then bring them back under it).
        private void Restore() {
            foreach (var (r, mode) in hidden) if (r != null) r.shadowCastingMode = mode;
            hidden.Clear();
        }

        private void OnDestroy() => Restore();

        public static void Clear(int robot) {
            if (rigs.TryGetValue(robot, out var rig) && rig != null) {
                rig.Restore();
                Destroy(rig.gameObject);
            }
            rigs.Remove(robot);
        }

        public static void ClearAll() {
            foreach (var rig in rigs.Values) if (rig != null) {
                rig.Restore();
                Destroy(rig.gameObject);
            }
            rigs.Clear();
        }

        // The robot's box (from its meshes: a part's renderer may be off while it's simulated), kept in the frame of its
        // biggest part.
        /// <summary>What the last Measure chose (tests).</summary>
        public string Measured;

        private bool Measure(List<GameObject> parts) {
            var any = false;
            var box = new Bounds();
            float biggest = -1f;
            // V2 (build 160): never a part a shaft turns (the Clawbot's arm was its biggest part: the hat and name
            // plate swung far off the robot when the arm moved; a wheel would spin them).
            var turning = new HashSet<GameObject>();
            try {
                foreach (var rotor in Motion.GearTrain.Current())
                    if (!rotor.fixedToFrame) foreach (var p in rotor.parts) if (p != null) turning.Add(p);
            }
            catch (System.Exception e) { Debug.LogWarning("[Cosmetics] rotors: " + e.Message); }
            float biggestStill = -1f;
            GameObject still = null;
            var boxes = new List<(GameObject part, Bounds box)>();
            foreach (var part in parts)
                foreach (var f in part.GetComponentsInChildren<MeshFilter>(true)) {
                    if (f.sharedMesh == null || f.GetComponent<MeshRenderer>() == null) continue;
                    if (f.gameObject.layer == 11 || f.gameObject.layer == 2) continue;   // holes, axis lines
                    var b = f.sharedMesh.bounds;
                    var m = f.transform.localToWorldMatrix;
                    var partBox = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
                    for (var c = 0; c < 8; c++)
                        partBox.Encapsulate(m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1))));
                    boxes.Add((part, partBox));
                    var volume = partBox.size.x * partBox.size.y * partBox.size.z;
                    if (volume > biggest) {
                        biggest = volume;
                        anchor = part;
                    }
                    if (volume > biggestStill && !turning.Contains(part)) {
                        biggestStill = volume;
                        still = part;
                    }
                }
            if (still != null) anchor = still;
            // V2 (build 161): the size is the robot the anchor is part of: loose parts lying about the build (a spare
            // gear 2 feet away, game pieces) put the hat in mid-air beside the robot.
            // (the biggest group of parts fastened together: a loose plate lying under it isn't the robot)
            HashSet<GameObject> robot = null;
            try {
                var seen = new HashSet<GameObject>();
                foreach (var part in parts) {
                    if (part == null || seen.Contains(part)) continue;
                    var group = new HashSet<GameObject>(part.GetConnectedObjects(true));
                    group.Add(part);
                    seen.UnionWith(group);
                    if (robot == null || group.Count > robot.Count) robot = group;
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[Cosmetics] group: " + e.Message); robot = null; }
            if (robot != null && robot.Count < 2) robot = null;
            if (robot != null && (anchor == null || !robot.Contains(anchor))) {
                var best = -1f;
                foreach (var (part, partBox) in boxes) {
                    if (!robot.Contains(part) || turning.Contains(part)) continue;
                    var volume = partBox.size.x * partBox.size.y * partBox.size.z;
                    if (volume > best) { best = volume; anchor = part; }
                }
            }
            // V2 (build 161): and the anchor is on the robot's frame: the body (Linkage: parts held tight together) with
            // the most parts. A lift's bar on joint screws was the biggest part: the hat swung off and the trail went
            // under the floor as the lift moved.
            if (robot != null)
                try {
                    var mechanism = Motion.Linkage.Analyze(robot);
                    var frame = mechanism.bodies.OrderByDescending(b => b.objects.Count).FirstOrDefault();
                    if (frame != null && mechanism.bodies.Count > 1) {
                        var inFrame = new HashSet<GameObject>(frame.objects);
                        var best = -1f;
                        foreach (var (part, partBox) in boxes) {
                            if (!inFrame.Contains(part) || turning.Contains(part)) continue;
                            var volume = partBox.size.x * partBox.size.y * partBox.size.z;
                            if (volume > best) { best = volume; anchor = part; }
                        }
                    }
                }
                catch (System.Exception e) { Debug.LogWarning("[Cosmetics] frame: " + e.Message); }
            foreach (var (part, partBox) in boxes) {
                if (robot != null && !robot.Contains(part)) continue;
                if (!any) { box = partBox; any = true; }
                else box.Encapsulate(partBox);
            }
            if (!any || anchor == null) return false;
            anchorStart = anchor.transform.position;
            anchorStartRot = anchor.transform.rotation;
            var inverse = Quaternion.Inverse(anchorStartRot);
            topLocal = inverse * (new Vector3(box.center.x, box.max.y, box.center.z) - anchorStart);
            centerLocal = inverse * (box.center - anchorStart);
            bottomLocal = inverse * (new Vector3(box.center.x, box.min.y, box.center.z) - anchorStart);
            footprint = new Vector2(box.size.x, box.size.z);
            Measured = anchor.name + " at " + anchor.transform.position.ToString("F1") + " box " + box.center.ToString("F1") + " size " + box.size.ToString("F1") + " robot " + (robot?.Count ?? 0);
            return true;
        }

        private float Radius => Mathf.Max(footprint.x, footprint.y) * 0.5f * 1.2f + 1.5f;

        private void Make(Cosmetics.Item item) {
            switch (item.kind) {
                case Cosmetics.Kind.Hat: {
                    hat = Cosmetics.MakeHat(item).transform;
                    hat.SetParent(transform, false);
                    // about a third of the robot's width, 3" to 7" across
                    var scale = Mathf.Clamp(Mathf.Min(footprint.x, footprint.y) * 0.3f, 3f, 7f) / 4f;
                    hat.localScale = Vector3.one * scale;
                    spin = hat.Find("Spin");
                    spinsOnZ = item.id == "hat.gear";
                    break;
                }
                case Cosmetics.Kind.Aura: {
                    var mesh = Ring(1f, 0.08f, 64);
                    aura = Flat("Aura", mesh, Cosmetics.GlowFor(item, 2.5f, 0, 1.4f));
                    if (item.id == "aura.twin") aura2 = Flat("Aura 2", mesh, Cosmetics.GlowFor(item, 3.5f, 0, 1.4f));
                    break;
                }
                case Cosmetics.Kind.Glow:
                    glow = Flat("Underglow", Disc(48, 6), Cosmetics.GlowFor(item, 1.2f, 1, 0.9f));
                    break;
                case Cosmetics.Kind.Trail: {
                    var go = new GameObject("Trail");
                    go.transform.SetParent(transform, false);
                    var t = go.AddComponent<TrailRenderer>();
                    var comet = item.id == "trail.comet";
                    t.time = comet ? 1.6f : 0.9f;
                    t.minVertexDistance = 0.5f;
                    t.widthMultiplier = Mathf.Clamp(Mathf.Min(footprint.x, footprint.y) * (comet ? 0.9f : 0.55f), 4f, 16f);
                    t.alignment = LineAlignment.TransformZ;   // flat on the floor (its z points up)
                    t.textureMode = LineTextureMode.Stretch;
                    t.sharedMaterial = Cosmetics.GlowFor(item, 0f, 0, comet ? 1.8f : 1.2f);
                    t.colorGradient = new Gradient {
                        colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                        alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) },
                    };
                    t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    t.receiveShadows = false;
                    trail = go.transform;
                    break;
                }
                case Cosmetics.Kind.Neon: {
                    var material = Cosmetics.NeonFor(item);
                    var count = 0;
                    foreach (var part in parts) {
                        if (part == null || Interface.AssemblyOrder.IsFastener(part)) continue;
                        foreach (var f in part.GetComponentsInChildren<MeshFilter>()) {
                            if (count >= 600) break;   // (a huge robot: the biggest parts come first anyway)
                            if (!Drawable(f)) continue;
                            AddOverlay(part, f, material, false);
                            count++;
                        }
                    }
                    break;
                }
                case Cosmetics.Kind.Finish:
                    break;   // build 148: finishes are skins now, put on a part's areas in the build (Online/PartSkins)
                case Cosmetics.Kind.Plate: {
                    var plates = parts.Where(p => p != null && LicensePlate.Is(p)).ToList();
                    foreach (var plate in plates) PlateOn(plate, item);
                    if (plates.Count == 0) {
                        banner = NamePlate.Make(item, plateName, 7f, 1.6f).transform;
                        banner.SetParent(transform, false);
                        bannerHeight = hat != null ? 7.5f : 2.5f;
                    }
                    break;
                }
            }
        }

        // V2 (build 151): while simulating the build's renderers are off (the sandbox draws copies): neon drew nothing.
        private static bool Drawable(MeshFilter f) =>
            f.sharedMesh != null && f.TryGetComponent<MeshRenderer>(out var r) && (r.enabled || Sandbox.Running) && f.gameObject.layer != 11 && f.gameObject.layer != 2
            && f.GetComponent<TMP_Text>() == null;

        /// <summary>What a plastic finish goes on: the polycarbonate pieces, else the plates.</summary>
        public static List<GameObject> FinishTargets(IEnumerable<GameObject> parts) {
            string Id(GameObject p) => p != null && p.TryGetComponent<SavedObject>(out var s) && s.id != null ? s.id : "";
            var list = parts.Where(p => Id(p).StartsWith("POLY")).ToList();
            if (list.Count == 0) list = parts.Where(p => Id(p).StartsWith("PLTE") || Id(p).StartsWith("BSPT")).ToList();
            return list;
        }

        private void AddOverlay(GameObject part, MeshFilter source, Material material, bool finish) {
            var go = new GameObject("Overlay " + part.name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            var count = source.sharedMesh.subMeshCount;
            renderer.sharedMaterials = Enumerable.Repeat(material, Mathf.Max(1, count)).ToArray();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (finish) Cosmetics.FitFinish(renderer, source.sharedMesh, source.transform.lossyScale);
            overlays.Add(new Overlay { part = part, source = source.transform, self = go.transform, sourceRenderer = source.GetComponent<Renderer>(), renderer = renderer });
        }

        // A name plate panel over each face of a license plate (its two biggest sides), with its text.
        private void PlateOn(GameObject plate, Cosmetics.Item item) {
            var filter = plate.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return;
            var b = filter.sharedMesh.bounds;
            var scale = plate.transform.lossyScale;
            var size = Vector3.Scale(b.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            var thin = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
            int wide = thin == 0 ? (size.y >= size.z ? 1 : 2) : thin == 1 ? (size.x >= size.z ? 0 : 2) : (size.x >= size.y ? 0 : 1);
            var tall = 3 - thin - wide;
            var axis = new[] { Vector3.right, Vector3.up, Vector3.forward };
            var text = plate.TryGetComponent<LicensePlate>(out var lp) && lp.Text.Length > 0 ? lp.Text : plateName;
            var anchor = new GameObject("Plate anchor");
            anchor.transform.SetParent(transform, false);
            // V2 (build 154): the style takes the plate's place: the two panels are the plate's full size and meet in its
            // middle (one solid plate of its thickness), and the VEX plate under them is hidden (shadows only, so the
            // overlay logic that watches its renderer still sees it as shown).
            var own = plate.GetComponentsInChildren<Renderer>().Where(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly).ToList();
            foreach (var r in own) {
                hidden.Add((r, r.shadowCastingMode));
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
            overlays.Add(new Overlay { part = plate, source = plate.transform, self = anchor.transform, sourceRenderer = plate.GetComponent<Renderer>(), scaled = false, hide = own });
            foreach (var side in new[] { 1f, -1f }) {
                var panel = NamePlate.Make(item, text, size[wide], size[tall], size[thin] / 2f + 0.03f);
                panel.transform.SetParent(anchor.transform, false);
                var centre = Vector3.Scale(b.center, scale);
                panel.transform.localPosition = centre + axis[thin] * side * (size[thin] / 2f + 0.03f);
                panel.transform.localRotation = Quaternion.LookRotation(-axis[thin] * side, axis[tall]);
            }
        }

        private Transform Flat(string name, Mesh mesh, Material material) {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        private void LateUpdate() {
            if (anchor == null) {
                Destroy(gameObject);
                return;
            }
            Vector3 position;
            Quaternion rotation;
            if (Sandbox.Simulated(anchor)) {
                position = Sandbox.SimPoint(anchor, anchorStart);
                var forward = Sandbox.SimDirection(anchor, anchorStartRot * Vector3.forward);
                var up = Sandbox.SimDirection(anchor, anchorStartRot * Vector3.up);
                rotation = Quaternion.LookRotation(forward, up);
            }
            else {
                position = anchor.transform.position;
                rotation = anchor.transform.rotation;
            }
            var turn = rotation * Quaternion.Inverse(anchorStartRot);   // how the robot turned since it was measured
            var start = anchorStartRot;
            Vector3 At(Vector3 local) => position + turn * (start * local);
            var heading = turn * Vector3.forward;
            heading.y = 0f;
            var yaw = heading.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(heading) : Quaternion.identity;
            var floor = At(bottomLocal).y + 0.12f;
            var middle = At(centerLocal);
            var t = Time.time;

            if (hat != null) {
                hat.SetPositionAndRotation(At(topLocal) + Vector3.up * (2.2f + Mathf.Sin(t * 2f) * 0.5f), yaw * Quaternion.AngleAxis(t * 20f, Vector3.up));
                // the gear turns about its axle (z), propeller blades about the stalk (y)
                if (spin != null) spin.localRotation = spinsOnZ ? Quaternion.AngleAxis(t * 90f, Vector3.forward) : Quaternion.AngleAxis(t * 720f, Vector3.up);
            }
            if (aura != null) {
                var r = Radius * (1f + Mathf.Sin(t * 2.5f) * 0.04f);
                aura.SetPositionAndRotation(new Vector3(middle.x, floor, middle.z), yaw * Quaternion.AngleAxis(t * 30f, Vector3.up));
                aura.localScale = new Vector3(r, 1f, r);
                if (aura2 != null) {
                    aura2.SetPositionAndRotation(new Vector3(middle.x, floor + 0.02f, middle.z), yaw * Quaternion.AngleAxis(-t * 45f, Vector3.up));
                    var r2 = Radius * 0.82f * (1f + Mathf.Sin(t * 3.5f + 1f) * 0.05f);
                    aura2.localScale = new Vector3(r2, 1f, r2);
                }
            }
            if (glow != null) {
                glow.SetPositionAndRotation(new Vector3(middle.x, floor - 0.05f, middle.z), yaw);
                glow.localScale = new Vector3(footprint.x * 0.75f + 3f, 1f, footprint.y * 0.75f + 3f);
            }
            foreach (var o in overlays) {
                if (o.part == null || o.source == null) continue;
                var simulated = Sandbox.Simulated(o.part);
                if (simulated && o.hide != null && (o.hiddenCopies == null || o.hiddenCopies.Any(c => c == null))) {
                    o.hiddenCopies = o.hide.SelectMany(Sandbox.CopiesOf).ToList();
                    foreach (var c in o.hiddenCopies) c.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                }
                if (simulated) {
                    var at = Sandbox.SimPoint(o.part, o.source.position);
                    var f = Sandbox.SimDirection(o.part, o.source.forward);
                    var u = Sandbox.SimDirection(o.part, o.source.up);
                    o.self.SetPositionAndRotation(at, Quaternion.LookRotation(f, u));
                }
                else o.self.SetPositionAndRotation(o.source.position, o.source.rotation);
                if (o.scaled) o.self.localScale = o.source.lossyScale;
                // in the build, a part hidden (dragged, culled, deleted) hides what's drawn over it
                var shown = simulated || (o.sourceRenderer == null || (o.sourceRenderer.enabled && !o.sourceRenderer.forceRenderingOff)) && o.part.activeInHierarchy;
                if (o.self.gameObject.activeSelf != shown) o.self.gameObject.SetActive(shown);
            }
            if (banner != null) {
                var top = At(topLocal) + Vector3.up * (bannerHeight + Mathf.Sin(t * 1.6f) * 0.2f);
                var cam = Camera.main;
                var look = faceDirection ?? (cam != null ? top - cam.transform.position : heading);
                look.y = 0f;
                banner.SetPositionAndRotation(top, look.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(look) : yaw);
            }
            if (trail != null) trail.SetPositionAndRotation(new Vector3(middle.x, floor + 0.05f, middle.z), Quaternion.LookRotation(Vector3.up, heading.sqrMagnitude > 1e-6f ? heading : Vector3.forward));
        }

        // A flat ring round +y (radius 1, `width` wide): u round it, v across it.
        private static Mesh ring;
        private static Mesh Ring(float radius, float width, int sides) {
            if (ring != null) return ring;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (var i = 0; i <= sides; i++) {
                var a = i * Mathf.PI * 2f / sides;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(d * (radius - width));
                v.Add(d * (radius + width));
                uv.Add(new Vector2(i / (float)sides, 0f));
                uv.Add(new Vector2(i / (float)sides, 1f));
            }
            for (var i = 0; i < sides; i++) {
                var b = i * 2;
                t.AddRange(new[] { b, b + 1, b + 2, b + 2, b + 1, b + 3 });
            }
            ring = new Mesh { name = "Aura ring" };
            ring.SetVertices(v);
            ring.SetUVs(0, uv);
            ring.SetTriangles(t, 0);
            ring.RecalculateBounds();
            return ring;
        }

        // A flat disc of radius 0.5 (scaled to the footprint): v from the middle (0) to the edge (1).
        private static Mesh disc;
        private static Mesh Disc(int sides, int rings) {
            if (disc != null) return disc;
            var v = new List<Vector3> { Vector3.zero };
            var uv = new List<Vector2> { Vector2.zero };
            var t = new List<int>();
            for (var k = 1; k <= rings; k++)
                for (var i = 0; i < sides; i++) {
                    var a = i * Mathf.PI * 2f / sides;
                    var r = k / (float)rings;
                    v.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * 0.5f);
                    uv.Add(new Vector2(i / (float)sides, r));
                }
            int At(int k, int i) => k == 0 ? 0 : 1 + (k - 1) * sides + (i % sides);
            for (var i = 0; i < sides; i++) t.AddRange(new[] { 0, At(1, i + 1), At(1, i) });
            for (var k = 1; k < rings; k++)
                for (var i = 0; i < sides; i++)
                    t.AddRange(new[] { At(k, i), At(k, i + 1), At(k + 1, i), At(k + 1, i), At(k, i + 1), At(k + 1, i + 1) });
            disc = new Mesh { name = "Underglow" };
            disc.SetVertices(v);
            disc.SetUVs(0, uv);
            disc.SetTriangles(t, 0);
            disc.RecalculateBounds();
            return disc;
        }

        // ------------------------------------------------------------------ the player's own robot

        /// <summary>Shows the player's loadout on their robot in games and Simulate, and clears every rig outside them.</summary>
        private class Driver : MonoBehaviour {
            private float next;
            private string shown;

            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
            private static void Install() {
                var go = new GameObject("Cosmetics Driver") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(go);
                go.AddComponent<Driver>();
            }

            private void Update() {
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 0.5f;
                var wanted = (SkillsGame.Active || Sandbox.Running) && !ReplayViewer.Active;
                if (!wanted) {
                    foreach (var robot in rigs.Keys.Where(k => k != OnlineScreen.PreviewRig).ToList()) Clear(robot);   // (not the Locker's)
                    shown = null;
                    return;
                }
                var me = Sandbox.RobotOf != null ? Sandbox.LocalRobot : 0;
                var parts = Mine(me).ToList();
                var loadout = Cosmetics.Loadout;
                rigs.TryGetValue(me, out var rig);
                var key = loadout + "|" + parts.Count;
                if (rig != null && shown == key) return;
                shown = key;
                if (string.IsNullOrEmpty(loadout)) {
                    Clear(me);
                    return;
                }
                Show(me, parts, loadout, OnlineServices.Name);
            }

            private static IEnumerable<GameObject> Mine(int me) =>
                PartsManager.FindLoadedObjects().Where(p => p != null && p.activeInHierarchy && !p.IsDeleted() && !(p.TryGetComponent<SavedObject>(out var so) && so.id != null && SkillsGame.IsGameElement(so.id))
                                                           && (!p.TryGetComponent<NetPart>(out var tag) || tag.robot == me));
        }
    }
}
