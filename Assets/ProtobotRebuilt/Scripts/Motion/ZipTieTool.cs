using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Interface;
using Protobot.StateSystems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Motion {
    // V2 (build 114): putting zip ties on. Pick "Zip tie" in the parts list; then:
    // - click a cable or tubing where it lies on the robot: it's tied to the part under it at once, through the two
    //   holes either side of it (or round the whole member where there are none), as teams do;
    // - or click the things it goes round, one after another (a standoff, screw, shaft, a hole, any edge, a cable), and
    //   press Enter or click the first one again: it's pulled tight round them. One thing alone (a shaft) makes a tie
    //   cinched round it, like a collar.
    // The bar: its size (Auto picks the smaller of VEX's two that goes round), and Tight or Loose (loose: so much strap
    // beyond tight, for a tie holding two things at a distance). Esc lets go of what's picked, then stops. The tool
    // stays on for the next tie.
    // V2 (build 115): Tail "Cut flush" or "Intake flap" (the tail left long, cut to a length: VEX's "attach to rollers
    // or tank tread to assist an intake"). With Intake flap, one click on a shaft, standoff or roller makes a flap
    // tie round it, its head toward where you clicked (click round it for the next ones), and a click on a chain or
    // tank tread puts a flap on a link every so far apart (click it again to take them off).
    public class ZipTieTool : MonoBehaviour {
        private static ZipTieTool active;
        public static bool Active => active != null;

        private readonly List<BandPost> picks = new();
        private static readonly ZipTieUi.Settings settings = new();   // kept for the session
        private static ZipTieKind size => settings.size;           // null: the smallest that fits
        private static bool loose => settings.loose;
        private static float looseBy => settings.looseBy;
        private static float Tail => settings.flap ? settings.flapLength : 0f;
        private RectTransform bar;
        private readonly TiePreview look = new();

        public static void Begin() => Begin(null);

        /// <summary>V2 (build 115): flap true starts it making intake flaps, false plain ties (cut flush).</summary>
        public static void Begin(bool? flap) {
            if (Sandbox.Running) return;
            if (flap.HasValue) settings.flap = flap.Value;
            if (active != null) Destroy(active.gameObject);
            if (Placement.IsPlacing) Placement.Instance.StopPlacing();
            ChainTool.Stop();
            TubeTool.Stop();
            StringTool.Stop();
            ElasticTool.Stop();
            BandRollerTool.Stop();   // V2 (build 162)
            foreach (var manager in FindObjectsByType<SelectionSystem.SelectionManager>(FindObjectsSortMode.None)) manager.ClearCurrent();
            active = Ui.Rect("Zip Tie Tool", Interface.Interface.Root).Fill().gameObject.AddComponent<ZipTieTool>();
            ToolBlock.Push();
            active.Rebuild();
        }

        public static void Stop() {
            if (active == null) return;
            Destroy(active.gameObject);
            active = null;
        }

        private void OnDestroy() {
            look.Dispose();
            if (chainLook != null) Destroy(chainLook);
            ToolBlock.Pop();
            if (active == this) active = null;
        }

        private void Rebuild() {
            if (bar != null) Destroy(bar.gameObject);
            bar = ZipTieUi.Bar(transform, settings, () => { shapeKey = null; Rebuild(); }, Stop);
            if (picks.Count == 0 && settings.flap) Ui.Hint(bar, "Click a shaft or roller", "a flap round it, toward the click", "Click a chain", "flaps along it", "Esc", "done");
            else if (picks.Count == 0) Ui.Hint(bar, "Click a cable", "tie it to the part under it", "Click anything else", "start a tie round it", "Esc", "done");
            else Ui.Hint(bar, "Click", "more things it goes round", "Enter", "tie it", "Backspace", "undo the last", "Esc", "let go");
        }

        // ------------------------------------------------------------------ making one

        private bool Make(List<BandPost> picked, Vector3? head = null) {
            var posts = ZipTie.Order(picked);
            var (shape, kind) = Plan(posts, head);
            if (shape == null || !shape.Valid || kind == null) {
                Interface.Interface.Say(shape?.problem ?? "It can't go round that", false);
                Audio.Sounds.Play(Audio.Sounds.Error);
                return false;
            }
            var type = PartsManager.GetPartType("ZIPT");
            var generator = type.GetComponent<PartGenerator>();
            generator.param1.value = kind.key;
            var obj = generator.Generate(posts[0].Center, Quaternion.identity);
            var tie = obj.GetComponent<ZipTie>();
            tie.Set(posts, kind, loose ? looseBy : 0f, shape.loop.normal, Tail, Tail > 0f ? shape.outward : (Vector3?)null);
            StateSystem.AddElement(new ObjectElement(obj) { existing = false });
            StateSystem.AddState(new State(new List<IElement> { new ObjectElement(obj), new ZipTie.TieElement(tie) }));
            Audio.Sounds.Play(Audio.Sounds.Clack);
            picks.Clear();
            Rebuild();
            return true;
        }

        /// <summary>The loop round these, and the size it takes (the chosen one, or the smallest that fits).</summary>
        private static (ZipTie.TieShape shape, ZipTieKind kind) Plan(List<BandPost> posts, Vector3? head = null) {
            var world = posts.Select(p => (p.Center, p.Axis, p.radius, p.hole)).ToList();
            var slack = loose ? looseBy : 0f;
            var kind = size ?? ZipTieKind.All[^1];
            var near = head.HasValue && posts.Count > 0 ? posts[0].Center + head.Value * (posts[0].radius + 0.25f) : (Vector3?)null;
            var shape = ZipTie.ShapeOf(world, kind, slack, Vector3.up, near, Tail);
            if (size == null && shape.loop != null && shape.loop.Valid) {
                kind = ZipTieKind.Fitting(shape.length, Tail) ?? kind;
                shape = ZipTie.ShapeOf(world, kind, slack, Vector3.up, near, Tail);
            }
            return (shape, kind);
        }

        // ------------------------------------------------------------------ flaps (V2, build 115)

        // A flap round one round thing: the way from its axis to the mouse's ray (where the head goes).
        private static Vector3? FlapWay(BandPost post, Ray ray) {
            if (post == null || post.hole || !post.HasAxis || IsCable(post)) return null;
            var axis = post.Axis.normalized;
            var c = post.Center;
            // the point of the ray nearest the axis line
            var w = ray.origin - c;
            var b = Vector3.Dot(ray.direction, axis);
            var d = Vector3.Dot(ray.direction, w);
            var e = Vector3.Dot(axis, w);
            var den = 1f - b * b;
            var t = den > 1e-5f ? (b * e - d) / den : -d;
            var way = Vector3.ProjectOnPlane(ray.GetPoint(t) - c, axis);
            if (way.sqrMagnitude < 1e-6f) way = Vector3.ProjectOnPlane(-ray.direction, axis);
            return way.sqrMagnitude < 1e-8f ? (Vector3?)null : way.normalized;
        }

        private static ChainLoop ChainAt(Ray ray) {
            var hits = Physics.RaycastAll(ray, Mathf.Infinity, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits) {
                var chain = hit.collider.GetComponentInParent<ChainLoop>();
                if (chain != null && !chain.gameObject.IsDeleted()) return chain;
                var saved = hit.collider.GetComponentInParent<SavedObject>();
                if (saved != null && !saved.gameObject.IsDeleted()) return null;
            }
            return null;
        }

        private static bool SameFlaps(ChainLoop chain) =>
            chain.flapSpacing > 0f && chain.FlapEvery == chain.FlapStep(settings.spacing) && Mathf.Abs(chain.flapLength - settings.flapLength) < 0.01f && chain.flapKind == settings.size;

        private void FlapChain(ChainLoop chain) {
            var before = new ChainLoop.LoopElement(chain);
            var off = SameFlaps(chain);
            chain.SetFlaps(off ? 0f : settings.spacing, settings.flapLength, settings.size);
            if (!off && chain.FlapShape == null) {
                Interface.Interface.Say("No zip tie leaves a " + Inch.Format(settings.flapLength) + " flap round this chain's links: make it shorter", false);
                Audio.Sounds.Play(Audio.Sounds.Error);
                before.Load();
                return;
            }
            StateSystem.AddElement(before);
            StateSystem.AddState(new ChainLoop.LoopElement(chain));
            Audio.Sounds.Play(off ? Audio.Sounds.Tick : Audio.Sounds.Clack);
        }

        // The flaps a click would put on a chain, drawn on its links.
        private static void DrawChainFlaps(ChainLoop chain, Mesh mesh, int every) {
            var links = chain.Links;
            for (var i = 0; i < links.Count; i += every) {
                if ((links.Count - i) * 2 < every || links[i] == null) continue;
                Graphics.DrawMesh(mesh, links[i].localToWorldMatrix, ZipTiePartGenerator.Material, 0);
            }
        }

        private Mesh chainLook;
        private string chainKey;
        private (ZipTie.TieShape shape, ZipTieKind kind) chainShown;

        // ------------------------------------------------------------------ every frame

        private void Update() {
            if (Sandbox.Running) {
                Stop();
                return;
            }
            var keyboard = Keyboard.current;
            if (keyboard != null && !InputEvents.TextInput.IsTyping && !InputEvents.TextInput.ShortcutsPaused) {
                if (keyboard.escapeKey.wasPressedThisFrame) {
                    if (picks.Count > 0) {
                        picks.Clear();
                        Rebuild();
                    }
                    else Stop();
                    return;
                }
                if ((keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) && picks.Count > 0) {
                    Make(new List<BandPost>(picks));
                    return;
                }
                if (keyboard.backspaceKey.wasPressedThisFrame && picks.Count > 0) {
                    picks.RemoveAt(picks.Count - 1);
                    Rebuild();
                }
            }
            var camera = Overlay.ViewCamera;
            if (camera == null) return;
            var ray = camera.ScreenPointToRay(MouseInput.Position);
            var mouse = Mouse.current;
            var clicked = mouse != null && mouse.leftButton.wasPressedThisFrame && !MouseInput.overUI;
            // V2 (build 115): flaps: a chain clicked takes them along it
            if (settings.flap && picks.Count == 0 && !MouseInput.overUI && ChainAt(ray) is ChainLoop chain) {
                if (clicked) FlapChain(chain);
                DrawChain(chain);
                return;
            }
            var hover = !MouseInput.overUI && ThingAt(ray, out var found) ? found : null;
            // a cable clicked first ties itself to what it lies on
            List<BandPost> auto = null;
            if (picks.Count == 0 && hover != null && IsCable(hover)) auto = CableTie(hover);
            // V2 (build 115): a flap round one round thing at once, its head toward the click
            var way = settings.flap && picks.Count == 0 && auto == null ? FlapWay(hover, ray) : null;
            if (way != null) auto = new List<BandPost> { hover };
            if (clicked && hover != null) Click(hover, auto, way);
            Draw(camera, hover, auto, way);
        }

        private void DrawChain(ChainLoop chain) {
            Overlay.Begin();
            look.Hide();
            var off = SameFlaps(chain);
            var every = chain.FlapStep(settings.spacing);
            if (!off) {
                var key = chain.GetInstanceID() + "|" + settings.flapLength + "|" + (settings.size?.key ?? "auto") + "|" + chain.Path?.links;
                if (key != chainKey) {
                    chainKey = key;
                    if (chainLook == null) chainLook = new Mesh { name = "Chain flap preview" };
                    var (halfW, halfH) = chain.FlapSection();
                    var count = chain.Path != null && chain.Path.Valid ? chain.Path.links : 0;
                    chainShown = count > 0 ? ZipTie.LinkFlap(chainLook, chain.Path.length / count / 2f, halfW, halfH, settings.flapLength, settings.size) : (null, null);
                }
                if (chainShown.shape != null) DrawChainFlaps(chain, chainLook, every);
            }
            var links = chain.Path != null && chain.Path.Valid ? chain.Path.links : 0;
            var flaps = 0;
            for (var i = 0; i < links; i += every) if ((links - i) * 2 >= every) flaps++;
            string label;
            if (off) label = "Click: take the flaps off this " + chain.family.name.ToLowerInvariant();
            else if (chainShown.shape == null) label = "No zip tie leaves a " + Inch.Format(settings.flapLength) + " flap round these links: make it shorter";
            else label = "Click: " + flaps + " zip tie flaps on this " + (chain.style != "chain" ? "tread" : chain.family.name.ToLowerInvariant())
                         + ", one every " + every + " link" + (every == 1 ? "" : "s") + " (" + Inch.Format(Mathf.Round(every * chain.family.pitch * 16f) / 16f) + ")"
                         + "\n" + chainShown.kind.name + "s, tails cut to " + Inch.Format(settings.flapLength);
            Overlay.MouseText(label, off || chainShown.shape != null ? Color.white : Theme.Danger);
        }

        private void Click(BandPost post, List<BandPost> auto, Vector3? way = null) {
            if (auto != null) {
                Make(auto, way);
                return;
            }
            var index = BandUi.IndexOf(picks, post);
            if (index == 0) {
                Make(new List<BandPost>(picks));
                return;
            }
            if (index > 0) return;
            picks.Add(post);
            Audio.Sounds.Play(Audio.Sounds.Tick);
            Rebuild();
        }

        private string shapeKey;
        private (ZipTie.TieShape shape, ZipTieKind kind) shown;
        private List<BandPost> ordered = new();

        private void Draw(Camera camera, BandPost hover, List<BandPost> auto, Vector3? way = null) {
            Overlay.Begin();
            foreach (var p in picks) BandUi.Ring(camera, p, Theme.Accent);
            if (hover != null) BandUi.Ring(camera, hover, Color.white);
            List<BandPost> plan;
            if (auto != null) plan = auto;
            else {
                plan = new List<BandPost>(picks);
                if (hover != null && BandUi.IndexOf(picks, hover) < 0) plan.Add(hover);
            }
            if (plan.Count == 0) {
                look.Hide();
                return;
            }
            var key = string.Join(";", plan.Select(p => p.Center.ToString("F3"))) + (size?.key ?? "auto") + loose + looseBy + Tail + (way?.ToString("F2") ?? "");
            if (key != shapeKey) {
                shapeKey = key;
                ordered = ZipTie.Order(plan);
                shown = Plan(ordered, way);
            }
            plan = ordered;
            var (shape, kind) = shown;
            string label;
            if (shape == null || !shape.Valid) {
                look.Hide();
                label = picks.Count == 0 && hover != null ? "Click: start a zip tie round the " + Name(hover) : shape?.problem ?? "";
                Overlay.MouseText(label, picks.Count == 0 ? Color.white : Theme.Danger);
                return;
            }
            look.Show(shape, kind);
            var pairs = PairsOf(plan, shape);
            if (way != null) label = "Click: an intake flap round the " + Name(hover) + ", its tail out this way";
            else if (auto != null)
                label = "Click: tie the " + Name(auto[^1]) + " to the " + (auto[0].part != null ? PartLabels.Short(auto[0].part) : "part") + (auto[0].hole ? " through two holes" : " (round it)");
            else if (hover != null && BandUi.IndexOf(picks, hover) < 0)
                label = (picks.Count == 0 ? "Click: start a zip tie round the " : "Click: add the ") + Name(hover)
                        + (picks.Count > 0 ? "\nEnter: tie it" : plan.Count == 1 ? "\n(alone: cinched round it, like a collar)" : "");
            else label = "Enter or click the first: tie it";
            var what = ZipTie.Describe(kind, shape.length, loose ? looseBy : 0f, pairs, Tail);
            Overlay.MouseText(label + "\n" + what, Color.white);
        }

        private static List<(BandPost a, BandPost b, bool clamp, float most)> PairsOf(List<BandPost> posts, ZipTie.TieShape shape) {
            var list = new List<(BandPost, BandPost, bool, float)>();
            for (var i = 0; i < posts.Count; i++) {
                if (posts.Count == 2 && i == 1) break;
                var a = posts[i];
                var b = posts[(i + 1) % posts.Count];
                if (a.part == null || b.part == null || a.part == b.part || IsCable(a) || IsCable(b)) continue;
                list.Add((a, b, !loose && ZipTie.Touching(a.part, b.part), 0f));
            }
            return list;
        }

        private static string Name(BandPost post) =>
            IsCable(post) ? (post.what == "Tubing" ? "tubing" : post.what ?? "cable")
            : post.what != null && post.what.StartsWith("Through") ? post.what.ToLowerInvariant().Replace("through a hole in the ", "hole in the ")
            : post.what != null && post.what.StartsWith("Round the ") ? post.what.Substring("Round the ".Length).Replace("'s edge", "")
            : post.part != null ? PartLabels.Short(post.part) : "it";

        private static bool IsCable(BandPost post) => post.part != null && post.part.GetComponent<PneumaticTube>() != null;

        // ------------------------------------------------------------------ what's under the mouse

        /// <summary>What a zip tie goes round along a ray: a cable or tubing (at that point), else what a band would
        /// (a hole, a post-like part, a point on an edge). A hole's post carries its depth as its radius.</summary>
        public static bool ThingAt(Ray ray, out BandPost post) {
            post = null;
            var hits = Physics.RaycastAll(ray, Mathf.Infinity, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits) {
                var saved = hit.collider.GetComponentInParent<SavedObject>();
                if (saved == null || saved.gameObject.IsDeleted()) continue;
                var part = SelectAs.Resolve(hit.collider.gameObject) ?? saved.gameObject;
                if (part.GetComponent<ZipTie>() != null || part.GetComponent<ElasticBand>() != null) continue;
                if (part.TryGetComponent(out PneumaticTube tube) && tube.Line.Count > 1) {
                    var (point, along) = ZipTie.OnCable(tube, hit.point, Vector3.forward);
                    post = new BandPost {
                        part = part, local = part.transform.InverseTransformPoint(point), axisLocal = part.transform.InverseTransformDirection(along),
                        radius = CableRadius(tube), what = tube is Wire w ? w.Title : "Tubing",
                    };
                    return true;
                }
                break;
            }
            if (!ElasticTool.PostAt(ray, out post) || post.part == null || post.part.GetComponent<ZipTie>() != null) return false;
            if (post.hole) post.radius = HoleDepth(post.part, post.Center);
            return true;
        }

        public static float CableRadius(PneumaticTube tube) => tube is Wire wire
            ? (wire.kind == WireKind.Smart ? Wire.FlatWidth / 2f + 0.005f : wire.kind == WireKind.Power ? Wire.PowerRadius * 4.4f : 0.075f) : PneumaticTube.Radius;

        // The depth of the part's hole nearest a point.
        private static float HoleDepth(GameObject part, Vector3 at) {
            var best = float.MaxValue;
            var depth = 0.0625f;
            foreach (var hole in part.GetComponentsInChildren<HoleCollider>(true)) {
                var d = (hole.transform.position - at).sqrMagnitude;
                if (d < best) {
                    best = d;
                    depth = Mathf.Clamp(Mathf.Abs(hole.transform.lossyScale.z), 0.02f, 1f);
                }
            }
            return depth;
        }

        /// <summary>A cable tied to the part it lies on: through the two empty holes either side of it (square to it,
        /// nearest), else round the whole member there. The cable is last.</summary>
        public static List<BandPost> CableTie(BandPost cable) {
            var c = cable.Center;
            var along = cable.Axis.normalized;
            var under = Strands.PartAt(c, cable.radius + 0.45f, p => p.GetComponent<PneumaticTube>() != null || p.GetComponent<ZipTie>() != null || p.GetComponent<ElasticBand>() != null);
            if (under == null) return null;
            // two holes either side
            var holes = under.GetComponentsInChildren<HoleCollider>(true).Where(h => h.IsEmpty && (h.transform.position - c).magnitude < 1.3f).ToList();
            (HoleCollider a, HoleCollider b) pair = (null, null);
            var bestScore = float.MaxValue;
            for (var i = 0; i < holes.Count; i++)
                for (var j = i + 1; j < holes.Count; j++) {
                    var h1 = holes[i].transform;
                    var h2 = holes[j].transform;
                    if (Mathf.Abs(Vector3.Dot(h1.forward, h2.forward)) < 0.9f) continue;
                    var face = h1.forward;
                    var across = Vector3.Cross(along, face).normalized;
                    if (across.sqrMagnitude < 0.5f) continue;   // (the cable through the holes' axis: not lying on the face)
                    var s1 = Vector3.Dot(h1.position - c, across);
                    var s2 = Vector3.Dot(h2.position - c, across);
                    if (s1 * s2 >= 0f || Mathf.Abs(s1) < cable.radius || Mathf.Abs(s2) < cable.radius) continue;
                    var offAlong = Mathf.Abs(Vector3.Dot(h1.position - c, along)) + Mathf.Abs(Vector3.Dot(h2.position - c, along));
                    // straight across the cable first (a strap on a slant), then nearest it
                    var slant = Mathf.Abs(Vector3.Dot(h2.position - h1.position, along));
                    var score = slant * 6f + offAlong * 2f + Mathf.Abs(s1) + Mathf.Abs(s2);
                    if (offAlong < 0.6f && score < bestScore) {
                        bestScore = score;
                        pair = (holes[i], holes[j]);
                    }
                }
            var posts = new List<BandPost>();
            if (pair.a != null) {
                // the cable where it passes between the two holes, so the strap goes straight across it
                if (cable.part != null && cable.part.TryGetComponent(out PneumaticTube tube) && tube.Line.Count > 1) {
                    var (point, way) = ZipTie.OnCable(tube, (pair.a.transform.position + pair.b.transform.position) / 2f, along);
                    cable = cable.Copy();
                    cable.local = cable.part.transform.InverseTransformPoint(point);
                    cable.axisLocal = cable.part.transform.InverseTransformDirection(way);
                }
                foreach (var h in new[] { pair.a, pair.b })
                    posts.Add(new BandPost {
                        part = under, local = under.transform.InverseTransformPoint(h.transform.position),
                        axisLocal = under.transform.InverseTransformDirection(h.transform.forward),
                        radius = Mathf.Clamp(Mathf.Abs(h.transform.lossyScale.z), 0.02f, 1f), hole = true, what = "Through a hole in the " + PartLabels.Short(under),
                    });
            }
            else {
                // round the member: its outline where the cable crosses it
                var outline = Section(under, c, along);
                if (outline.Count < 3) return null;
                foreach (var p in outline)
                    posts.Add(new BandPost { part = under, local = under.transform.InverseTransformPoint(p), radius = 0f, what = "Round the " + PartLabels.Short(under) + "'s edge" });
            }
            posts.Add(cable);
            return posts;
        }

        // The part's outline in the plane through `at` square to `along`: the outside corners of its points within a
        // thin slice (at most 8).
        private static List<Vector3> Section(GameObject part, Vector3 at, Vector3 along) {
            var u = Vector3.ProjectOnPlane(Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right, along).normalized;
            var v = Vector3.Cross(along, u);
            var flat = new List<Vector2>();
            foreach (var filter in part.GetComponentsInChildren<MeshFilter>()) {
                if (filter.sharedMesh == null || !filter.sharedMesh.isReadable || filter.GetComponent<HoleCollider>() != null) continue;
                var m = filter.transform.localToWorldMatrix;
                foreach (var vertex in filter.sharedMesh.vertices) {
                    var w = m.MultiplyPoint3x4(vertex);
                    if (Mathf.Abs(Vector3.Dot(w - at, along)) > 0.12f) continue;
                    flat.Add(new Vector2(Vector3.Dot(w - at, u), Vector3.Dot(w - at, v)));
                }
            }
            var hull = Hull(flat);
            while (hull.Count > 8) {
                // drop the corner that changes the outline least
                var drop = 0;
                var least = float.MaxValue;
                for (var i = 0; i < hull.Count; i++) {
                    var a = hull[(i - 1 + hull.Count) % hull.Count];
                    var b = hull[i];
                    var c = hull[(i + 1) % hull.Count];
                    var area = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y));
                    if (area < least) { least = area; drop = i; }
                }
                hull.RemoveAt(drop);
            }
            return hull.Select(p => at + u * p.x + v * p.y).ToList();
        }

        private static List<Vector2> Hull(List<Vector2> points) {
            var p = points.Distinct().OrderBy(q => q.x).ThenBy(q => q.y).ToList();
            if (p.Count < 3) return p;
            float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
            var lower = new List<Vector2>();
            foreach (var q in p) {
                while (lower.Count >= 2 && Cross(lower[^2], lower[^1], q) <= 0f) lower.RemoveAt(lower.Count - 1);
                lower.Add(q);
            }
            var upper = new List<Vector2>();
            for (var i = p.Count - 1; i >= 0; i--) {
                while (upper.Count >= 2 && Cross(upper[^2], upper[^1], p[i]) <= 0f) upper.RemoveAt(upper.Count - 1);
                upper.Add(p[i]);
            }
            lower.RemoveAt(lower.Count - 1);
            upper.RemoveAt(upper.Count - 1);
            return lower.Concat(upper).ToList();
        }
    }

    // The bar: size, tight/loose and the tail (cut flush or an intake flap), used while placing and for a selected tie.
    public static class ZipTieUi {
        public class Settings {
            public ZipTieKind size;          // null: Auto
            public bool loose;
            public float looseBy = 0.5f;
            public bool flap;                // V2 (build 115): the tail left long, an intake flap
            public float flapLength = 1.5f;
            public float spacing = 1.5f;     // flaps on a chain this far apart
        }

        public static RectTransform Bar(Transform parent, Settings s, Action onChange, Action onDone, bool auto = true, bool chains = true) {
            var bar = Ui.Panel(parent, "Zip Tie Bar", Theme.Panel, 10f).rectTransform;
            bar.anchorMin = bar.anchorMax = new Vector2(0f, 1f);
            bar.pivot = new Vector2(0f, 1f);
            bar.anchoredPosition = new Vector2(76f, -(Layout.TopBarBottom + 60f));
            bar.sizeDelta = new Vector2(640f, 0f);
            Ui.Column(bar, 8f, new RectOffset(12, 12, 10, 10));
            bar.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            bar.GetChild(0).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var row = Ui.Rect("Row", bar);
            Ui.Row(row, 12f);
            row.Size(-1, 32f);
            var sizes = (auto ? new[] { "Auto" } : new string[0]).Concat(ZipTieKind.All.Select(k => k.length.ToString("0", CultureInfo.InvariantCulture) + "\"")).ToArray();
            var chosen = s.size == null ? 0 : Array.IndexOf(ZipTieKind.All, s.size) + (auto ? 1 : 0);
            ToolOptions.Segmented(row, sizes, chosen, i => { s.size = auto && i == 0 ? null : ZipTieKind.All[i - (auto ? 1 : 0)]; onChange(); }, 52f);
            Ui.Tip(row.GetChild(row.childCount - 1), "Size", null, "VEX's two zip ties: 4\" (0.100\" wide, 18 lb) for cables and small parts, 11\" (3/16\" wide, 30 lb) for bigger things and long flaps. Auto: the smaller one that goes round (and leaves the flap).");
            ToolOptions.Segmented(row, new[] { "Tight", "Loose" }, s.loose ? 1 : 0, i => { s.loose = i == 1; onChange(); }, 62f);
            Ui.Tip(row.GetChild(row.childCount - 1), "Tight or loose", null, "Tight: pulled tight round what it holds (parts it presses together move as one). Loose: some strap left, to hold two things at a distance (it only stops them going further apart).");
            if (s.loose) Stepper(row, "Slack", s.looseBy, 0.125f, 0.125f, 6f, v => { s.looseBy = v; onChange(); });
            var gap = Ui.Rect("Gap", row);
            gap.Size(-1, 28f, 1f);
            Ui.Button(row, "Done", "Done", onDone, false, 6f).Size(-1, 28f);
            // V2 (build 115): the tail
            var tails = Ui.Rect("Tail", bar);
            Ui.Row(tails, 12f);
            tails.Size(-1, 32f);
            Ui.Text(tails, "Label", "Tail", Theme.FontSmall, Theme.TextDim).Size(30f, 28f);
            ToolOptions.Segmented(tails, new[] { "Cut flush", "Intake flap" }, s.flap ? 1 : 0, i => { s.flap = i == 1; onChange(); }, 92f);
            Ui.Tip(tails.GetChild(tails.childCount - 1), "Tail", null, "Cut flush: the tail trimmed off at the head, as on any tie that holds something. Intake flap: the tail left long and cut to a length, so ties on a roller or a chain brush game pieces in.");
            if (s.flap) {
                Stepper(tails, "Flap", s.flapLength, 0.25f, 0.25f, 9.5f, v => { s.flapLength = v; onChange(); });
                if (chains) Stepper(tails, "On chains every", s.spacing, 0.25f, 0.5f, 6f, v => { s.spacing = v; onChange(); }, 104f);
            }
            var kind = s.size ?? ZipTieKind.All[0];
            var spec = s.size == null ? "VEX zip ties: 4\" (276-1032, 18 lb) or 11\" (275-0125, 30 lb), black nylon" + (s.flap ? "" : ", tails cut flush")
                : "VEX " + kind.name + " (" + kind.sku + ") · " + Inch.Format(kind.width) + " x " + Inch.Format(kind.thick) + " · " + kind.rating.ToString("0", CultureInfo.InvariantCulture) + " lb" + (s.flap ? "" : " · tail cut flush");
            Ui.Text(bar, "Spec", spec, Theme.FontSmall, Theme.TextDim).Size(-1, 18f);
            return bar;
        }

        // A value in inches with − and + (the wheel over it steps it too).
        private static void Stepper(RectTransform row, string label, float value, float step, float min, float max, Action<float> onSet, float labelWidth = 0f) {
            var holder = Ui.Rect(label, row);
            Ui.Row(holder, 4f);
            holder.Size(-1, 28f);
            var text = Ui.Text(holder, "Label", label, Theme.FontSmall, Theme.TextDim);
            text.Size(labelWidth > 0f ? labelWidth : Mathf.Max(34f, label.Length * 7.5f), 28f);
            var minus = Ui.Button(holder, "Less", "−", () => onSet(Mathf.Max(min, value - step)), false, 5f);
            minus.Size(28f, 28f);
            minus.interactable = value > min + 1e-4f;
            Ui.Text(holder, "Value", Inch.Format(value), Theme.FontBody, Theme.Text, Theme.Medium, TMPro.TextAlignmentOptions.Center).Size(50f, 28f);
            var plus = Ui.Button(holder, "More", "+", () => onSet(Mathf.Min(max, value + step)), false, 5f);
            plus.Size(28f, 28f);
            plus.interactable = value < max - 1e-4f;
            holder.gameObject.AddComponent<WheelStep>().step = d => onSet(Mathf.Clamp(value + Mathf.Sign(d) * step, min, max));
        }
    }

    // The tie as it will be, drawn while it's placed.
    public class TiePreview {
        private GameObject go;
        private Mesh mesh;

        public void Show(ZipTie.TieShape shape, ZipTieKind kind) {
            if (shape == null || !shape.Valid) {
                Hide();
                return;
            }
            if (go == null) {
                go = new GameObject("Zip Tie Preview");
                mesh = new Mesh { name = "Zip tie preview" };
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = ZipTiePartGenerator.Material;
            }
            var origin = shape.loop.line[0];
            go.transform.position = origin;
            ZipTie.BuildMesh(mesh, shape, kind, origin);
            go.SetActive(true);
        }

        public void Hide() {
            if (go != null) go.SetActive(false);
        }

        public void Dispose() {
            if (go != null) UnityEngine.Object.Destroy(go);
            if (mesh != null) UnityEngine.Object.Destroy(mesh);
        }
    }

    // A selected zip tie (Transform tool): its bar, to change its size or how tight it is.
    public class ZipTieEditor : MonoBehaviour {
        private static ZipTieEditor instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (instance != null) return;
            instance = new GameObject("Zip Tie Editor").AddComponent<ZipTieEditor>();
        }

        private ZipTie shownFor;
        private string shownKey;
        private RectTransform panel;
        private TMPro.TextMeshProUGUI readout;

        private void Update() {
            var part = Interface.ToolRail.Current == "Transform" && !Placement.IsPlacing && !Sandbox.Running && !ZipTieTool.Active ? Tools.SelectTool.SelectedPart : null;
            var tie = part != null ? part.GetComponent<ZipTie>() : null;
            if (tie != null && tie.gameObject.IsDeleted()) tie = null;
            var key = tie == null ? null : tie.kind.key + tie.slack.ToString("F3") + tie.tail.ToString("F3");
            if (tie != shownFor || key != shownKey) {
                if (panel != null) Destroy(panel.gameObject);
                panel = null;
                shownFor = tie;
                shownKey = key;
                if (tie != null && Interface.Interface.Root != null) {
                    var s = new ZipTieUi.Settings { size = tie.kind, loose = !tie.Tight, looseBy = tie.Tight ? 0.5f : tie.slack, flap = tie.tail > 0.01f, flapLength = tie.tail > 0.01f ? tie.tail : 1.5f };
                    panel = ZipTieUi.Bar(Interface.Interface.Root, s, () => Change(tie, s.size ?? tie.kind, s.loose ? s.looseBy : 0f, s.flap ? s.flapLength : 0f),
                        () => GameObject.Find("Primary Selection Manager")?.GetComponent<SelectionSystem.SelectionManager>()?.ClearCurrent(), false, false);
                    panel.name = "Zip Tie Panel";
                    readout = Ui.Text(panel, "Readout", "", Theme.FontBody, Theme.Text);
                    readout.textWrappingMode = TMPro.TextWrappingModes.Normal;
                    readout.Size(-1, 58f);
                }
            }
            if (readout != null && tie != null) readout.text = tie.Describe();
        }

        private void Change(ZipTie tie, ZipTieKind kind, float slack, float tail) {
            var before = new ZipTie.TieElement(tie);
            var was = (tie.kind, tie.slack, tie.tail);
            tie.Change(kind, slack, tail);
            if (tie.Shape == null || !tie.Shape.Valid) {
                Interface.Interface.Say(tie.Shape?.problem ?? "It can't go round that", false);
                Audio.Sounds.Play(Audio.Sounds.Error);
                tie.Change(was.kind, was.slack, was.tail);
                shownKey = null;   // (the bar shows it as it is again)
                return;
            }
            StateSystem.AddElement(before);
            StateSystem.AddState(new ZipTie.TieElement(tie));
            Audio.Sounds.Play(Audio.Sounds.Tick);
        }

        private void OnDestroy() {
            if (panel != null) Destroy(panel.gameObject);
        }
    }
}
