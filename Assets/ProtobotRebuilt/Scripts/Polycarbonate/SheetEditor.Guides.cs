using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Protobot.Custom;
using Protobot.Interface;
using Protobot.Motion;
using Protobot.Tools;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Polycarb {
    // V2 (build 203, #44, a player's ask): fitting plastic to a whole part. "Add a part" shows a part's full model with the
    // plastic: picked in the build (one or several, kept as they stand to each other), from the parts list, or the ones
    // touching the piece being edited, right where they are on the robot. Drag it over the sheet (it catches the sketch's
    // points, centres and lines by its own holes, corners and sides), lift or sink it, turn it; the outline of what of it is
    // inside the plastic shows as you go (PartOverlap), and "Cut where they overlap" makes it ordinary cut lines, with a
    // clearance if you like (CurveFit: circles are circles, corners lines).
    public partial class SheetEditor {
        private readonly Dictionary<string, GuideModel> guideModels = new();   // by part and changes
        private readonly Dictionary<int, GameObject> guideSources = new();     // the part in the build a guide was made from
        private int selectedGuide;
        private bool showGuides = true;
        private float clearance;
        private bool cutWhole;        // the part's whole outline, not only what's inside the plastic
        private bool keepOpenings;    // plastic stays inside the part's own openings
        private float turnStep = 90f;

        private GameObject buildPiece;               // the piece being edited, as it stands in the build
        private List<GameObject> besidePiece = new();   // parts touching it, or selected when the editor was opened
        private bool besideIsSelection, selectedWithPiece;

        private GuidePart SelectedGuide => sketch.guides.FirstOrDefault(g => g.id == selectedGuide);

        private static readonly float[] Clearances = { 0f, 1f / 64f, 1f / 32f, 1f / 16f };

        // ------------------------------------------------------------------ where the sheet is in the build

        // The sheet's frame in the build: height 0 = the plastic's underside.
        private SketchPlane FramePlane {
            get {
                if (inPlace) return new SketchPlane { origin = plane.origin + plane.n * PieceGap, u = plane.u, v = plane.v, n = plane.n };
                if (buildPiece == null) return default;
                var t = buildPiece.transform;
                var center = pieceCenter;
                return new SketchPlane { u = t.right, v = t.forward, n = t.up, origin = t.position - t.up * (madeThickness / 2f) - t.right * center.x - t.forward * center.y };
            }
        }

        private Vector2 pieceCenter;     // the middle of the outline the piece in the build was made from
        private float madeThickness;
        private bool FrameKnown => inPlace || buildPiece != null;

        // The piece in the build this sketch is of: the one clicked, or the only copy there is.
        private void FindBuildPiece(GameObject piece) {
            var selected = new List<GameObject>();
            if (SelectTool.SelectedPart != null) selected.Add(SelectTool.SelectedPart);
            selected.AddRange(MultiSelect.Extra);
            if (editing != null) {
                if (piece == null) piece = selected.FirstOrDefault(p => p.TryGetComponent(out SavedObject s) && s.id == editing.Id);
                if (piece == null) {
                    var copies = PartsManager.FindLoadedObjects().Where(p => !p.IsDeleted() && p.TryGetComponent(out SavedObject s) && s.id == editing.Id).ToList();
                    if (copies.Count == 1) piece = copies[0];
                }
                buildPiece = piece;
                madeThickness = thickness;
                regions = Regions.Of(sketch);
                pieceCenter = OutlineCenter(out _);
            }
            selectedWithPiece = buildPiece != null && selected.Contains(buildPiece);
            selected.RemoveAll(p => p == null || p == buildPiece || p.IsDeleted());
            besideIsSelection = selected.Count > 0;
            besidePiece = besideIsSelection ? selected : buildPiece != null ? Touching() : new List<GameObject>();
        }

        // The parts against the piece (within 1/16"), biggest first, screws and nuts last.
        private List<GameObject> Touching() {
            var found = new List<(GameObject part, float size)>();
            var frame = FramePlane;
            var loops = regions != null ? regions.Outline(ChosenFaces()).Where(l => Regions.SignedArea(l) > 0f).ToList() : new List<List<Vector2>>();
            if (loops.Count == 0) return new List<GameObject>();
            var min = loops.SelectMany(l => l).Aggregate(Vector2.Min) - Vector2.one * 0.0625f;
            var max = loops.SelectMany(l => l).Aggregate(Vector2.Max) + Vector2.one * 0.0625f;
            var bent = PartBend.SavedBends(buildPiece).Count > 0;
            foreach (var part in PartsManager.FindLoadedObjects()) {
                if (part == null || part == buildPiece || part.IsDeleted() || !part.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                var (position, rotation) = ToSheet(part, frame, bent);
                var box = filter.sharedMesh.bounds;
                Vector3 low = Vector3.one * 1e9f, high = -low;
                for (var i = 0; i < 8; i++) {
                    var corner = Vector3.Scale(box.min + Vector3.Scale(box.size, new Vector3(i & 1, i >> 1 & 1, i >> 2)), part.transform.lossyScale);
                    var p = position + rotation * corner;
                    low = Vector3.Min(low, p);
                    high = Vector3.Max(high, p);
                }
                if (low.y > madeThickness + 0.0625f || high.y < -0.0625f || low.x > max.x || high.x < min.x || low.z > max.y || high.z < min.y) continue;
                var id = part.TryGetComponent(out SavedObject saved) ? saved.id ?? "" : "";
                var fastener = id.StartsWith("SCRW") || id.StartsWith("NUT") || id.StartsWith("FSTN") || id.StartsWith("WSHR") || id.StartsWith("VXHARDWARE");
                found.Add((part, fastener ? -1f : (high - low).magnitude));
            }
            return found.OrderByDescending(f => f.size).Take(24).Select(f => f.part).ToList();
        }

        // A part's place in the sheet's space. On a bent piece the sheet is flat: the part keeps its place on the stretch of
        // plastic it's on.
        private (Vector3 position, Quaternion rotation) ToSheet(GameObject part, SketchPlane frame, bool bent) {
            var t = part.transform;
            if (bent && buildPiece != null && !inPlace) {
                var bends = PartBend.SavedBends(buildPiece);
                var none = new List<PartBend.Bend>();
                var middle = part.TryGetComponent(out Renderer renderer) ? renderer.bounds.center : t.position;
                var s = PartBend.Along(buildPiece, middle, bends);
                var (at, turn) = PartBend.CenterAt(buildPiece, s, bends);
                var (flatAt, flatTurn) = PartBend.CenterAt(buildPiece, s, none);
                var back = flatTurn * Quaternion.Inverse(turn);
                var local = back * (PartBend.ToLocal(buildPiece, t.position) - at) + flatAt;
                var spin = back * Quaternion.Inverse(buildPiece.transform.rotation) * t.rotation;
                return (local + new Vector3(pieceCenter.x, madeThickness / 2f, pieceCenter.y), spin);
            }
            var flat = frame.To2(t.position);
            return (new Vector3(flat.x, frame.Height(t.position), flat.y), Quaternion.Inverse(frame.Rotation) * t.rotation);
        }

        // ------------------------------------------------------------------ the models

        private GuideModel ModelOf(GuidePart guide) {
            var key = guide.part + "|" + guide.state;
            if (guideModels.TryGetValue(key, out var model)) return model;
            model = GuideModel.Make(guide.part, guide.state);
            guideModels[key] = model;
            return model;
        }

        private static Vector3 MiddleOf(GuidePart guide, GuideModel model) => guide.position + guide.rotation * model.bounds.center;

        // How low and how high it reaches (inches over the plastic's underside).
        private static (float low, float high) Reach(GuidePart guide, GuideModel model) {
            var middle = MiddleOf(guide, model).y;
            var e = model.bounds.extents;
            // The box turned: exact for parts square to the sheet, and the corners decide otherwise.
            var square = new[] { Vector3.right * e.x, Vector3.up * e.y, Vector3.forward * e.z }.Select(a => Mathf.Abs((guide.rotation * a).y)).ToArray();
            if (Mathf.Min(square.Sum() - square.Max(), 1f) < 1e-3f || square.Count(s => s > 1e-3f) <= 1) return (middle - square.Sum(), middle + square.Sum());
            float low = float.MaxValue, high = float.MinValue;
            foreach (var v in model.solid.vertices) {
                var y = (guide.rotation * v).y;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }
            return (guide.position.y + low, guide.position.y + high);
        }

        // ------------------------------------------------------------------ adding parts

        private void AddGuides(IList<GameObject> parts) {
            var made = new List<(GuidePart guide, GuideModel model, GameObject source)>();
            var frame = FramePlane;
            var bent = buildPiece != null && !inPlace && PartBend.SavedBends(buildPiece).Count > 0;
            foreach (var part in parts) {
                if (part == null || !part.TryGetComponent(out SavedObject saved) || string.IsNullOrEmpty(saved.id)) continue;
                var guide = new GuidePart { part = saved.id, state = saved.state, name = PartLabels.Short(part) };
                var key = guide.part + "|" + guide.state;
                if (!guideModels.TryGetValue(key, out var model) || model == null) guideModels[key] = model = GuideModel.Of(part, isolatedOff.Contains);
                if (model == null) continue;
                if (FrameKnown) (guide.position, guide.rotation) = ToSheet(part, frame, bent);
                else (guide.position, guide.rotation) = (part.transform.position, part.transform.rotation);
                if (FrameKnown && sketch.guides.Any(g => g.part == guide.part && Vector3.Distance(g.position, guide.position) < 1e-3f && Quaternion.Angle(g.rotation, guide.rotation) < 0.5f)) continue;
                made.Add((guide, model, part));
            }
            if (made.Count == 0) {
                Interface.Interface.Say(parts.Count > 0 && FrameKnown ? "That part is shown already" : "That can't be shown here: pick a part with a model of its own", false);
                return;
            }
            if (!FrameKnown) {
                // Nowhere of its own on a new sheet: the first one through the middle of the plastic, holes facing you, the
                // others as they stand to it.
                var (first, model, _) = made[0];
                var (position, rotation) = (first.position, first.rotation);
                Settle(first, model);
                foreach (var (guide, _, _) in made.Skip(1)) {
                    var back = first.rotation * Quaternion.Inverse(rotation);
                    guide.position = first.position + back * (guide.position - position);
                    guide.rotation = back * guide.rotation;
                }
            }
            AddMade(made);
        }

        private void AddGuide(string id, string name) {
            var guide = new GuidePart { part = id, state = "", name = name };
            var model = ModelOf(guide);
            if (model == null) {
                Interface.Interface.Say("That part has no model to show here", false);
                return;
            }
            Settle(guide, model);
            AddMade(new List<(GuidePart, GuideModel, GameObject)> { (guide, model, null) });
        }

        private void AddMade(List<(GuidePart guide, GuideModel model, GameObject source)> made) {
            Remember();
            var first = sketch.guides.Count == 0;
            foreach (var (guide, _, source) in made) {
                guide.id = sketch.nextId++;
                sketch.guides.Add(guide);
                if (source != null) guideSources[guide.id] = source;
            }
            selectedGuide = made[0].guide.id;
            showGuides = true;
            Audio.Sounds.Play(Audio.Sounds.Pickup);
            if (tool != Tool.Part) SetTool(Tool.Part);
            // The first one shows the view in 3D, so it's seen going through the plastic.
            if (first && !inPlace) {
                LookAtGuides();
                SetTurned(true);
            }
            version++;
            BuildSide();
        }

        // Through the plastic, its holes facing you, at the middle of what's drawn.
        private void Settle(GuidePart guide, GuideModel model) {
            guide.rotation = Quaternion.FromToRotation(model.MainAxis(), Vector3.up);
            var at = SheetSize / 2f;
            var areas = PieceAreas();
            if (areas.Count > 0) {
                var points = areas.SelectMany(a => a.polygon).ToList();
                at = (points.Aggregate(Vector2.Min) + points.Aggregate(Vector2.Max)) / 2f;
            }
            guide.position = new Vector3(at.x, thickness / 2f, at.y) - guide.rotation * model.bounds.center;
        }

        private void LookAtGuides() {
            var points = sketch.points.Where(p => p.id != sketch.origin).Select(p => p.p).ToList();
            foreach (var guide in sketch.guides) {
                var model = ModelOf(guide);
                if (model == null) continue;
                var middle = MiddleOf(guide, model);
                var r = model.bounds.extents.magnitude * 0.8f;
                points.Add(new Vector2(middle.x - r, middle.z - r));
                points.Add(new Vector2(middle.x + r, middle.z + r));
            }
            if (points.Count == 0) return;
            var min = points.Aggregate(Vector2.Min);
            var max = points.Aggregate(Vector2.Max);
            var rect = canvasRect.rect;
            var size = max - min + Vector2.one;
            zoom = Mathf.Clamp(Mathf.Min(rect.width / size.x, rect.height / size.y), 4f, 400f);
            pan = rect.size / 2f - (min + max) / 2f * zoom;
        }

        private void RemoveGuide(GuidePart guide) {
            Remember();
            sketch.guides.Remove(guide);
            if (selectedGuide == guide.id) selectedGuide = sketch.guides.Count > 0 ? sketch.guides[^1].id : 0;
            if (sketch.guides.Count == 0 && Turned) SetTurned(false);
            version++;
            BuildSide();
        }

        // Pick from the build: the robot alone on screen, click parts, then Add.
        private bool pickingParts;
        private readonly List<GameObject> pickedParts = new();
        private Button pickDone;

        private void StartPartPick() {
            if (PartsManager.FindLoadedObjects().Count == 0) {
                Interface.Interface.Say("There are no parts in the build yet: use the parts list", false);
                return;
            }
            pickedParts.Clear();
            if (onlyThisPart) SetOnlyThisPart(false);
            StartFacePick();
            pickingParts = true;
            pickBanner.GetComponentInChildren<TextMeshProUGUI>().text = "Click the parts to show with the plastic (click again to leave one out)\nTurn and pan the view with the scene's buttons; the wheel zooms";
            pickBanner.sizeDelta = new Vector2(880f, 64f);
            pickBanner.GetComponentInChildren<TextMeshProUGUI>().rectTransform.Fill(14, 6, 190, 6);
            pickDone = Ui.Button(pickBanner, "Add", "Add", FinishPartPick, true, 8f);
            ((RectTransform)pickDone.transform).Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(160f, 40f));
            ShowPicked();
        }

        private void FinishPartPick() {
            if (pickedParts.Count == 0) {
                Interface.Interface.Say("Click a part first", false);
                return;
            }
            var parts = pickedParts.ToList();
            EndPartPick();
            AddGuides(parts);
        }

        private void EndPartPick() {
            EndFacePick();
            if (!inPlace) RestoreScene();
        }

        private void StopPartPick() {
            if (!pickingParts) return;
            pickingParts = false;
            pickedParts.Clear();
            Highlights.Clear("guide pick");
            Highlights.Clear("guide hover");
        }

        // The panel's way in, for someone who has never used it: what fits plastic to the robot, in words.
        private void BuildFitBlock() {
            Dialog.Heading(side, "Fit it to the robot");
            var add = Ui.Button(side, "Add a part", "Add a part", () => SetTool(Tool.Part), false, 6f, Theme.FontSmall);
            add.Size(-1, 30f);
            Wrapped("Shows a whole part with the plastic, to cut its hole.", Theme.TextFaint);
            var on = Ui.Button(side, "Sketch on a part", "Sketch on a part", StartFacePick, false, 6f, Theme.FontSmall);
            on.Size(-1, 30f);
            Wrapped("Draws the piece right on the robot, from its edges and holes.", Theme.TextFaint);
        }

        // Opened with the piece and other parts selected together: they're shown with it at once.
        private void ShowPartsAtStart() {
            selectedGuide = sketch.guides.Count > 0 ? sketch.guides[0].id : 0;
            if (!besideIsSelection || buildPiece == null || !selectedWithPiece) return;
            AddGuides(besidePiece);
        }

        private void ShowPicked() {
            Highlights.Set("guide pick", pickedParts, Theme.Accent, true);
            pickDone.GetComponentInChildren<TextMeshProUGUI>().text = pickedParts.Count == 0 ? "Add" : pickedParts.Count == 1 ? "Add this part" : "Add " + pickedParts.Count + " parts";
        }

        private void UpdatePartPick() {
            pickShapes.Clear();
            pickLabel.text = "";
            SceneCamera();
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) {
                EndPartPick();
                return;
            }
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) {
                FinishPartPick();
                return;
            }
            var mouse = MouseInput.Position;
            if (RectTransformUtility.RectangleContainsScreenPoint(pickBanner, mouse)) return;
            GameObject part = null;
            if (Physics.Raycast(Overlay.ViewCamera.ScreenPointToRay(mouse), out var hit, Mathf.Infinity, LayerMask.GetMask("Default"))) part = FeaturePicker.PartOf(hit.collider.gameObject);
            if (part == buildPiece) part = null;
            Highlights.Set("guide hover", part != null && !pickedParts.Contains(part) ? new[] { part } : new GameObject[0], Theme.AccentHover);
            if (part == null) return;
            PickText(hit.point, PartLabels.Short(part), Theme.Text);
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            TogglePicked(part);
        }

        private void TogglePicked(GameObject part) {
            if (!pickedParts.Remove(part)) pickedParts.Add(part);
            Audio.Sounds.Play(Audio.Sounds.Tick);
            ShowPicked();
        }

        // The parts list in menus, as the parts panel has it.
        private void OpenGuideList(RectTransform anchor) {
            var root = new CatalogNode { name = "Show a part", children = new List<CatalogNode>() };
            foreach (var section in PartsCatalog.Sections) {
                if (section == "Charms") continue;
                var nodes = PartsCatalog.Nodes.Where(n => n.section == section && (n.IsGroup || Showable(n))).ToList();
                if (nodes.Count > 0) root.children.Add(new CatalogNode { name = section, section = section, children = nodes });
            }
            PartsFlyout.Toggle(root, anchor, node => {
                PartsFlyout.Close();
                if (!Showable(node)) {
                    Interface.Interface.Say("That one is made in the build: pick it there", false);
                    return;
                }
                AddGuide(IdOf(node), PartLabels.Short(node.name));
            });
        }

        private static bool Showable(CatalogNode n) => n.customId != null || n.action == null && n.typeId != null;

        // The id a placed part of this tile would have (sizes the tile leaves open: the type's first).
        private static string IdOf(CatalogNode node) {
            if (node.customId != null) return node.customId;
            var generator = PartsCatalog.Type(node.typeId)?.GetComponent<PartGenerator>();
            if (generator == null) return node.typeId;
            string p1 = null, p2 = null;
            if (generator.UsesParams) p1 = node.p1 ?? generator.param1.value;
            if (generator.UsesTwoParams) p2 = node.p2 ?? (generator is AluminumPartGenerator ? "10" : generator.param2.value);
            return node.typeId + (string.IsNullOrEmpty(p1) ? "" : "-" + p1) + (string.IsNullOrEmpty(p2) ? "" : "-" + p2);
        }

        // ------------------------------------------------------------------ what's inside the plastic

        private class GuideCut {
            public string key;
            public List<List<Vector2>> loops = new();      // at the sheet's 0, 0; clearance included
            public List<List<FitCurve>> curves = new();
            public List<List<Vector2>> drawn = new();
            public Task<GuideCut> making;
        }
        private readonly Dictionary<int, GuideCut> guideCuts = new();

        private string CutKey(GuidePart g) => g.part + g.state + g.rotation.ToString("F5") + g.position.y.ToString("F4") + "|" + thickness + "|" + clearance + cutWhole + keepOpenings;

        // Sheet x, y and height as x, y, z.
        private static readonly Matrix4x4 Laid = new(new Vector4(1, 0, 0, 0), new Vector4(0, 0, 1, 0), new Vector4(0, 1, 0, 0), new Vector4(0, 0, 0, 1));

        private static GuideCut MakeCut(string key, PartOverlap.Solid solid, Matrix4x4 pose, float thickness, float clearance, bool whole, bool openings) {
            var loops = whole ? PartOverlap.Between(solid, pose, -1e4f, 1e4f) : PartOverlap.Between(solid, pose, 0f, thickness);
            if (!openings) {
                loops = loops.Where(l => Regions.SignedArea(l) > 0f).ToList();
                if (loops.Count > 1) loops = PartOverlap.Union(loops.Select(l => new List<List<Vector2>> { l }).ToList()).Where(l => Regions.SignedArea(l) > 0f).ToList();
            }
            // (Grown from the fitted outline: the same shape with far fewer corners.)
            var curves = loops.Select(l => CurveFit.Closed(l)).ToList();
            if (clearance > 1e-5f) {
                loops = PartOverlap.Grow(curves.Select(Points).ToList(), clearance);
                if (!openings) loops = loops.Where(l => Regions.SignedArea(l) > 0f).ToList();
                curves = loops.Select(l => CurveFit.Closed(l)).ToList();
            }
            return new GuideCut { key = key, loops = loops, curves = curves, drawn = curves.Select(Points).ToList() };
        }

        // An outline's corners from its curves.
        private static List<Vector2> Points(List<FitCurve> curves) {
            var list = new List<Vector2>();
            foreach (var c in curves) {
                var points = c.Points();
                if (c.kind == EntityKind.Circle) {
                    if (points.Count > 1 && Vector2.Distance(points[0], points[^1]) < 1e-5f) points.RemoveAt(points.Count - 1);
                    return points;
                }
                // Each on from where the last ended.
                if (list.Count > 0 && Vector2.Distance(points[0], list[^1]) > Vector2.Distance(points[^1], list[^1])) points.Reverse();
                else if (list.Count == 0 && curves.Count > 1) {
                    var next = curves[1].Points();
                    if (Mathf.Min(Vector2.Distance(points[0], next[0]), Vector2.Distance(points[0], next[^1])) < Mathf.Min(Vector2.Distance(points[^1], next[0]), Vector2.Distance(points[^1], next[^1]))) points.Reverse();
                }
                if (list.Count > 0) points.RemoveAt(0);
                list.AddRange(points);
            }
            if (list.Count > 1 && Vector2.Distance(list[0], list[^1]) < 1e-4f) list.RemoveAt(list.Count - 1);
            return list;
        }

        // Worked out beside the drawing (a big model takes a moment); moving over the sheet only slides the result.
        private void UpdateGuideCuts(bool wait = false) {
            foreach (var guide in sketch.guides) {
                var model = ModelOf(guide);
                if (model == null) continue;
                if (!guideCuts.TryGetValue(guide.id, out var cut)) guideCuts[guide.id] = cut = new GuideCut();
                var key = CutKey(guide);
                if (cut.making != null && (cut.making.IsCompleted || wait)) {
                    try {
                        var made = cut.making.Result;
                        guideCuts[guide.id] = cut = made;
                        if (tool == Tool.Part) UpdateCutText();
                    }
                    catch (System.Exception e) {
                        Debug.LogException(e);
                        cut.making = null;
                        cut.key = key;
                    }
                }
                if (cut.key == key || cut.making != null) continue;
                var pose = Laid * Matrix4x4.TRS(new Vector3(0f, guide.position.y, 0f), guide.rotation, Vector3.one);
                var (solid, t, by, whole, openings) = (model.solid, thickness, clearance, cutWhole, keepOpenings);
                if (wait) {
                    guideCuts[guide.id] = MakeCut(key, solid, pose, t, by, whole, openings);
                    UpdateCutText();
                }
                else cut.making = Task.Run(() => MakeCut(key, solid, pose, t, by, whole, openings));
            }
        }

        private static List<Vector2> Shifted(List<Vector2> loop, GuidePart guide) => loop.Select(p => p + new Vector2(guide.position.x, guide.position.z)).ToList();

        // The areas the piece is made of now: the ones chosen, else the outer ones drawn.
        private List<Regions.Face> PieceAreas() {
            var chosen = ChosenFaces();
            if (chosen.Count > 0 || regions == null) return chosen;
            var areas = regions.Areas.ToList();
            return areas.Where(a => !areas.Any(b => b != a && Geometry.MeshSlicer.Contains(b.polygon, InsidePoint(a)))).ToList();
        }

        // Whether an outline reaches the plastic (seen square on).
        private bool Reaches(List<Vector2> loop, List<List<Vector2>> plastic) {
            if (loop.Any(p => plastic.Any(o => Geometry.MeshSlicer.Contains(o, p))) || plastic.Any(o => o.Any(p => Geometry.MeshSlicer.Contains(loop, p)))) return true;
            foreach (var (a, b) in PartOverlap.Sides(loop))
                foreach (var outline in plastic)
                    foreach (var (c, d) in PartOverlap.Sides(outline))
                        if (SegmentCross(a, b, c, d, out _)) return true;
            return false;
        }

        private List<List<Vector2>> PlasticOutline() {
            var areas = PieceAreas();
            if (areas.Count > 0) return areas.Select(a => a.polygon).ToList();
            var size = SheetSize;
            return new List<List<Vector2>> { new() { Vector2.zero, new Vector2(size.x, 0f), size, new Vector2(0f, size.y) } };
        }

        private void CutOverlap() {
            if (sketch.guides.Count == 0) {
                Interface.Interface.Say("Add a part first: its shape is what gets cut", false);
                return;
            }
            UpdateGuideCuts(true);
            var plastic = PlasticOutline();
            // (Sketching on the robot with nothing drawn there's no sheet: every overlap counts.)
            bool Counts(List<Vector2> loop) => inPlace && PieceAreas().Count == 0 || Reaches(loop, plastic);
            var cuts = sketch.guides.Where(g => guideCuts.TryGetValue(g.id, out var c) && c.loops.Count > 0).Select(g => (guide: g, cut: guideCuts[g.id])).ToList();
            List<List<FitCurve>> curves;
            if (cuts.Count <= 1) curves = cuts.SelectMany(c => c.cut.curves.Select(l => l.Select(k => Moved(k, c.guide)).ToList())).ToList();
            else {
                var loops = PartOverlap.Union(cuts.Select(c => c.cut.loops.Select(l => Shifted(l, c.guide)).ToList()).ToList());
                if (!keepOpenings) loops = loops.Where(l => Regions.SignedArea(l) > 0f).ToList();
                curves = loops.Select(l => CurveFit.Closed(l)).ToList();
            }
            curves = curves.Where(c => Counts(Points(c))).ToList();
            if (curves.Count == 0) {
                Interface.Interface.Say("Nothing overlaps: move the part over the plastic, or raise or lower it until it goes through", false);
                return;
            }
            var before = PieceAreas().Select(a => (a.polygon, a.holes.Select(h => h.polygon).ToList())).ToList();
            Remember();
            var added = AddCurves(curves);
            if (added == 0) {
                undo.RemoveAt(undo.Count - 1);
                Interface.Interface.Say("That's cut already", false);
                return;
            }
            sketchChanged = true;
            regions = Regions.Of(sketch);
            // The piece is what it was, less the cuts.
            if (before.Count > 0) {
                var outlines = curves.Select(Points).ToList();
                sketch.chosen.Clear();
                foreach (var area in regions.Areas) {
                    var p = InsidePoint(area);
                    if (PartOverlap.Winding(outlines, p) > 0) continue;
                    if (before.Any(b => Geometry.MeshSlicer.Contains(b.polygon, p) && !b.Item2.Any(h => Geometry.MeshSlicer.Contains(h, p)))) sketch.chosen.Add(p);
                }
            }
            Audio.Sounds.Play(Audio.Sounds.Saw);
            Changed();
        }

        private static FitCurve Moved(FitCurve c, GuidePart guide) {
            var by = new Vector2(guide.position.x, guide.position.z);
            c.a += by;
            c.b += by;
            c.center += by;
            return c;
        }

        // Outlines as ordinary cut lines, arcs and circles; ones there already aren't doubled.
        private int AddCurves(List<List<FitCurve>> outlines) {
            var added = 0;
            var had = sketch.entities.Where(e => !e.construction).ToList();
            foreach (var outline in outlines) {
                var ends = new List<(Vector2 p, int id)>();
                int At(Vector2 p) {
                    foreach (var (q, id) in ends)
                        if (Vector2.Distance(p, q) < 2e-4f) return id;
                    var made = sketch.AddPoint(p).id;
                    ends.Add((p, made));
                    return made;
                }
                foreach (var c in outline) {
                    switch (c.kind) {
                        case EntityKind.Circle:
                            if (had.Any(e => e.kind == EntityKind.Circle && Vector2.Distance(sketch.P(e.a), c.center) < 1e-3f && Mathf.Abs(e.radius - c.radius) < 1e-3f)) continue;
                            sketch.Add(EntityKind.Circle, sketch.AddPoint(c.center).id, radius: c.radius);
                            break;
                        case EntityKind.Arc:
                            if (had.Any(e => e.kind == EntityKind.Arc && Vector2.Distance(sketch.P(e.b), c.a) < 1e-3f && Vector2.Distance(sketch.P(e.c), c.b) < 1e-3f && Mathf.Abs(e.radius - c.radius) < 1e-3f)) continue;
                            sketch.Add(EntityKind.Arc, sketch.AddPoint(c.center).id, At(c.a), At(c.b), radius: c.radius);
                            break;
                        default:
                            if (had.Any(e => e.kind == EntityKind.Line && (Vector2.Distance(sketch.P(e.a), c.a) < 1e-3f && Vector2.Distance(sketch.P(e.b), c.b) < 1e-3f
                                                                           || Vector2.Distance(sketch.P(e.a), c.b) < 1e-3f && Vector2.Distance(sketch.P(e.b), c.a) < 1e-3f))) continue;
                            sketch.Add(EntityKind.Line, At(c.a), At(c.b));
                            break;
                    }
                    added++;
                }
            }
            return added;
        }

        // ------------------------------------------------------------------ the mouse

        private enum GuideDrag { None, Body, X, Y, Height }
        private GuideDrag guideDrag;
        private Vector2 guideFrom;           // the mouse when it was taken (canvas)
        private Vector2 guideFromSheet;      // on the sheet, at the height it was taken
        private Vector3 guideStart;
        private bool guideMoved;
        private int hoverGuide;
        private GuideDrag hoverHandle;
        private (Vector2 at, string name)? guideSnap;

        private const float HandleLength = 74f;

        // A point at a height over the plastic's underside. (In the turned view the sketch lies on the plastic's top.)
        private Vector2 OnCanvas(Vector2 inches, float height) => ToCanvas(inches, inPlace ? height : height - thickness);

        // The handles' ends on the canvas: along the sheet's x and y, and up out of it (when the view shows that way).
        private bool Handles(out Vector2 middle, out Vector2 x, out Vector2 y, out Vector2 up, out bool showUp) {
            middle = x = y = up = default;
            showUp = false;
            var guide = SelectedGuide;
            var model = guide != null ? ModelOf(guide) : null;
            if (model == null) return false;
            var c = MiddleOf(guide, model);
            middle = OnCanvas(new Vector2(c.x, c.z), c.y);
            var length = HandleLength / Mathf.Max(zoom, 0.01f);
            x = OnCanvas(new Vector2(c.x + length, c.z), c.y);
            y = OnCanvas(new Vector2(c.x, c.z + length), c.y);
            up = OnCanvas(new Vector2(c.x, c.z), c.y + length);
            showUp = Vector2.Distance(up, middle) > 16f;
            return true;
        }

        private GuideDrag HandleAt(Vector2 mouse) {
            if (!Handles(out var middle, out var x, out var y, out var up, out var showUp)) return GuideDrag.None;
            var best = 9f;
            var found = GuideDrag.None;
            void Try(Vector2 tip, GuideDrag kind) {
                var d = Overlay.DistanceToSegment(mouse, Vector2.Lerp(middle, tip, 0.25f), tip);
                if (d >= best) return;
                best = d;
                found = kind;
            }
            if (showUp) Try(up, GuideDrag.Height);
            Try(x, GuideDrag.X);
            Try(y, GuideDrag.Y);
            return found;
        }

        // The line of sight at a canvas point, in the sheet's space.
        private Ray SheetRay(Vector2 canvas) {
            if (inPlace) {
                var screen = RectTransformUtility.WorldToScreenPoint(null, canvasRect.TransformPoint(canvas));
                var ray = Overlay.ViewCamera.ScreenPointToRay(screen);
                var frame = FramePlane;
                var turn = Quaternion.Inverse(frame.Rotation);
                return new Ray(turn * (ray.origin - frame.origin), turn * ray.direction);
            }
            ViewAxes(out _, out _, out var forward);
            var p = ToSketch(canvas);
            return new Ray(new Vector3(p.x, thickness, p.y) - forward * 200f, forward);
        }

        private GuidePart GuideAt(Vector2 canvas, out float height) {
            height = 0f;
            var ray = SheetRay(canvas);
            GuidePart found = null;
            var nearest = float.MaxValue;
            foreach (var guide in sketch.guides) {
                var model = ModelOf(guide);
                if (model == null) continue;
                var back = Quaternion.Inverse(guide.rotation);
                if (!model.Hit(new Ray(back * (ray.origin - guide.position), back * ray.direction), out var d) || d >= nearest) continue;
                nearest = d;
                found = guide;
                height = ray.GetPoint(d).y;
            }
            return found;
        }

        // The sheet point under the mouse at a height.
        private Vector2 SheetAt(Vector2 canvas, float height) {
            var ray = SheetRay(canvas);
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return ToSketch(canvas);
            var p = ray.GetPoint((height - ray.origin.y) / ray.direction.y);
            return new Vector2(p.x, p.z);
        }

        private float guideDragHeight;

        private void HandleGuide(Mouse mouse, Vector2 canvasMouse) {
            var ctrl = Keyboard.current != null && (Keyboard.current.ctrlKey.isPressed || Keyboard.current.leftCommandKey.isPressed);
            if (guideDrag != GuideDrag.None) {
                if (mouse.leftButton.isPressed) DragGuide(canvasMouse, ctrl);
                else EndGuideDrag();
                return;
            }
            hoverHandle = HandleAt(canvasMouse);
            var under = hoverHandle == GuideDrag.None ? GuideAt(canvasMouse, out guideDragHeight) : null;
            hoverGuide = under?.id ?? 0;
            if (!mouse.leftButton.wasPressedThisFrame) return;
            PressGuide(canvasMouse, under);
        }

        private void PressGuide(Vector2 canvasMouse, GuidePart under) {
            if (hoverHandle == GuideDrag.None && under == null) return;
            if (under != null && under.id != selectedGuide) {
                selectedGuide = under.id;
                BuildSide();
            }
            var guide = SelectedGuide;
            if (guide == null) return;
            guideDrag = hoverHandle != GuideDrag.None ? hoverHandle : GuideDrag.Body;
            if (guideDrag != GuideDrag.Body) guideDragHeight = MiddleOf(guide, ModelOf(guide)).y;
            guideFrom = canvasMouse;
            guideFromSheet = SheetAt(canvasMouse, guideDragHeight);
            guideStart = guide.position;
            guideMoved = false;
        }

        private void DragGuide(Vector2 canvasMouse, bool grid) {
            var guide = SelectedGuide;
            if (guide == null) {
                guideDrag = GuideDrag.None;
                return;
            }
            if (!guideMoved) {
                if (Vector2.Distance(canvasMouse, guideFrom) < 3f) return;
                Remember();
                guideMoved = true;
            }
            guideSnap = null;
            var to = guideStart;
            const float step = 1f / 16f;
            if (guideDrag == GuideDrag.Body) {
                var by = SheetAt(canvasMouse, guideDragHeight) - guideFromSheet;
                to += new Vector3(by.x, 0f, by.y);
            }
            else {
                Handles(out _, out _, out _, out _, out _);
                var model = ModelOf(guide);
                var c = MiddleOf(guide, model);
                Vector2 a = OnCanvas(new Vector2(c.x, c.z), c.y);
                var way = guideDrag == GuideDrag.X ? Vector3.right : guideDrag == GuideDrag.Y ? Vector3.forward : Vector3.up;
                var q = c + way;
                var along = OnCanvas(new Vector2(q.x, q.z), q.y) - a;
                var t = Vector2.Dot(canvasMouse - guideFrom, along) / Mathf.Max(along.sqrMagnitude, 1e-4f);
                to += way * t;
            }
            if (guideDrag == GuideDrag.Height) {
                var model = ModelOf(guide);
                var (low, high) = Reach(guide, model);
                to.y = SnapHeight(to.y, guide.position.y - low, high - guide.position.y, grid);
            }
            else if (grid) {
                if (guideDrag != GuideDrag.Y) to.x = guideStart.x + Mathf.Round((to.x - guideStart.x) / step) * step;
                if (guideDrag != GuideDrag.X) to.z = guideStart.z + Mathf.Round((to.z - guideStart.z) / step) * step;
            }
            else to = SnapGuide(guide, to, guideDrag != GuideDrag.Y, guideDrag != GuideDrag.X);
            guide.position = to;
        }

        // Its underside or top catches the plastic's two faces; else 1/16" steps while Ctrl is held.
        private float SnapHeight(float y, float below, float above, bool grid) {
            var reach = 7f / Mathf.Max(zoom, 0.01f);
            foreach (var face in new[] { thickness, 0f })
                foreach (var part in new[] { -below, above })
                    if (Mathf.Abs(y + part - face) < reach) return face - part;
            return grid ? Mathf.Round((y - below - thickness) * 16f) / 16f + below + thickness : y;
        }

        private void EndGuideDrag() {
            guideDrag = GuideDrag.None;
            guideSnap = null;
            if (!guideMoved) return;
            Audio.Sounds.Play(Audio.Sounds.Tick);
            BuildSide();
        }

        // Its own points to line up with (sheet inches from its place): its middle, the middles of its holes that face you,
        // and the corners and round middles of what's inside the plastic.
        private List<(Vector2 p, string name)> GuidePoints(GuidePart guide) {
            var model = ModelOf(guide);
            var list = new List<(Vector2, string)>();
            if (model == null) return list;
            foreach (var (center, axis) in model.holes) {
                if (Mathf.Abs((guide.rotation * axis).y) < 0.9f) continue;
                var p = guide.rotation * center;
                if (!list.Any(q => Vector2.Distance(q.Item1, new Vector2(p.x, p.z)) < 1e-3f)) list.Add((new Vector2(p.x, p.z), "Hole"));
            }
            var middle = guide.rotation * model.bounds.center;
            list.Add((new Vector2(middle.x, middle.z), "Middle"));
            if (guideCuts.TryGetValue(guide.id, out var cut))
                foreach (var curve in cut.curves.SelectMany(c => c).Take(80)) {
                    if (curve.kind != EntityKind.Line) list.Add((curve.center, "Centre"));
                    if (curve.kind == EntityKind.Line) list.Add((curve.a, "Corner"));
                }
            return list;
        }

        private Vector3 SnapGuide(GuidePart guide, Vector3 to, bool x, bool y) {
            var near = 9f / Mathf.Max(zoom, 0.01f);
            var at = new Vector2(to.x, to.z);
            var own = GuidePoints(guide);
            var targets = sketch.points.Select(p => p.p).ToList();
            targets.AddRange(sketch.entities.Where(e => e.kind == EntityKind.Line).Select(e => (sketch.P(e.a) + sketch.P(e.b)) / 2f));
            // The other parts' holes and middles too.
            foreach (var other in sketch.guides)
                if (other != guide) targets.AddRange(GuidePoints(other).Where(p => p.name != "Corner").Select(p => p.p + new Vector2(other.position.x, other.position.z)));
            if (x && y) {
                // A point of it on a point of the sketch.
                var best = near;
                Vector2 by = default;
                foreach (var (p, name) in own)
                    foreach (var t in targets) {
                        var d = t - (at + p);
                        if (d.magnitude >= best) continue;
                        best = d.magnitude;
                        by = d;
                        guideSnap = (t, name);
                    }
                if (guideSnap != null) return new Vector3(at.x + by.x, to.y, at.y + by.y);
            }
            // Its sides, middle and holes in line with points and level or upright lines.
            var xs = own.Select(p => p.p.x).ToList();
            var ys = own.Select(p => p.p.y).ToList();
            if (guideCuts.TryGetValue(guide.id, out var cut) && cut.loops.Count > 0) {
                var all = cut.loops.SelectMany(l => l).ToList();
                xs.Add(all.Min(p => p.x));
                xs.Add(all.Max(p => p.x));
                ys.Add(all.Min(p => p.y));
                ys.Add(all.Max(p => p.y));
            }
            near *= 0.7f;
            float Nearest(List<float> mine, float place, IEnumerable<float> lines) {
                var best = near;
                var by = 0f;
                foreach (var line in lines)
                    foreach (var m in mine)
                        if (Mathf.Abs(line - place - m) < best) {
                            best = Mathf.Abs(line - place - m);
                            by = line - place - m;
                        }
                return by;
            }
            if (x) at.x += Nearest(xs, at.x, targets.Select(t => t.x));
            if (y) at.y += Nearest(ys, at.y, targets.Select(t => t.y));
            return new Vector3(at.x, to.y, at.y);
        }

        // Turned about its own middle, by the sheet's x or y or upright.
        private void TurnGuide(Vector3 axis, float degrees) {
            var guide = SelectedGuide;
            var model = guide != null ? ModelOf(guide) : null;
            if (model == null) return;
            Remember();
            var middle = MiddleOf(guide, model);
            guide.rotation = (Quaternion.AngleAxis(degrees, axis) * guide.rotation).normalized;
            guide.position = middle - guide.rotation * model.bounds.center;
            Audio.Sounds.Play(Audio.Sounds.Tick);
            BuildSide();
        }

        private void PlaceGuide(System.Func<Vector3, float, float, Vector3> where) {
            var guide = SelectedGuide;
            var model = guide != null ? ModelOf(guide) : null;
            if (model == null) return;
            Remember();
            var (low, high) = Reach(guide, model);
            guide.position = where(guide.position, low, high);
            BuildSide();
        }

        // ------------------------------------------------------------------ drawing

        private static readonly Color CutInk = new(1f, 0.55f, 0.2f, 1f);

        private void DrawGuides(Vector2 canvasMouse, bool inside) {
            foreach (var guide in sketch.guides) {
                if (!guideCuts.TryGetValue(guide.id, out var cut)) continue;
                foreach (var loop in cut.drawn) {
                    var line = Shifted(loop, guide).Select(p => OnCanvas(p, thickness)).ToList();
                    var outer = Regions.SignedArea(loop) > 0f;
                    if (outer && line.Count < 1500) {
                        var xy = new List<double>();
                        foreach (var p in loop) { xy.Add(p.x); xy.Add(p.y); }
                        shapes.Triangles(line, Geometry.Earcut.Triangulate(xy, new List<int>()), new Color(CutInk.r, CutInk.g, CutInk.b, 0.22f));
                    }
                    shapes.Polyline(line, CutInk, 2.2f, true);
                }
            }
            if (guideSnap.HasValue) {
                var c = OnCanvas(guideSnap.Value.at, guideDragHeight);
                shapes.Ring(c, 7f, Theme.Warning, 1.8f, 20);
                Label(c + new Vector2(0f, -20f), guideSnap.Value.name, Theme.Warning, false);
            }
            if (!Handles(out var middle, out var x, out var y, out var up, out var showUp)) return;
            void Arrow2(Vector2 tip, Color color, GuideDrag kind) {
                if (Vector2.Distance(tip, middle) < 8f) return;
                var on = hoverHandle == kind && guideDrag == GuideDrag.None || guideDrag == kind;
                if (on) color = Color.Lerp(color, Color.white, 0.45f);
                shapes.Line(middle, tip, new Color(0f, 0f, 0f, 0.45f), on ? 7f : 6f);
                shapes.Line(middle, tip, color, on ? 4f : 3f);
                var way = (middle - tip).normalized;
                var n = new Vector2(-way.y, way.x) * 6.5f;
                shapes.Triangle(tip - way * 12f, tip + n, tip - n, color);
            }
            Arrow2(x, Theme.AxisX, GuideDrag.X);
            Arrow2(y, Theme.AxisY, GuideDrag.Y);
            if (showUp) Arrow2(up, Theme.AxisZ, GuideDrag.Height);
            shapes.Disc(middle, 5f, new Color(0f, 0f, 0f, 0.5f), 16);
            shapes.Disc(middle, 3.5f, Color.white, 16);
            if (guideDrag == GuideDrag.None || !guideMoved) return;
            var guide2 = SelectedGuide;
            var (low, _) = Reach(guide2, ModelOf(guide2));
            var words = guideDrag == GuideDrag.Height ? HeightWords(low) : Inch.Format(guide2.position.x - guideStart.x) + ", " + Inch.Format(guide2.position.z - guideStart.z);
            Label(middle + new Vector2(0f, -26f), words, Theme.Dimension, true);
        }

        private string HeightWords(float low) {
            var above = low - thickness;
            return Mathf.Abs(above) < 0.003f ? "On the plastic" : above > 0f ? Inch.Format(above) + " above it" : Inch.Format(-above) + " into it";
        }

        // ------------------------------------------------------------------ the panel

        private TextMeshProUGUI cutText;

        private void BuildGuideSide() {
            var row = Ui.Rect("Add", side);
            Ui.Row(row, 6f);
            row.Size(-1, 34f);
            var pick = Ui.Button(row, "From the build", "Pick in the build", StartPartPick, sketch.guides.Count == 0 && besidePiece.Count == 0, 6f, Theme.FontSmall);
            pick.Size(-1, 34f, 1f);
            Ui.Tip(pick, "Pick in the build", null, FrameKnown ? "Click one or more parts of the robot: they show with the plastic right where they are." : "Click one or more parts of the robot. They come in as they stand to each other; then line them up on the sheet.");
            Button list = null;
            list = Ui.Button(row, "From the list", "Parts list", () => OpenGuideList((RectTransform)list.transform), false, 6f, Theme.FontSmall);
            list.Size(-1, 34f, 1f);
            Ui.Tip(list, "Parts list", null, "Any part, without putting it in the build.");

            // The parts it touches on the robot (or the ones selected with it).
            var beside = besidePiece.Where(p => p != null && !p.IsDeleted() && !guideSources.Any(s => s.Value == p && sketch.guides.Any(g => g.id == s.Key))).ToList();
            if (beside.Count > 0) {
                Dialog.Heading(side, besideIsSelection ? "Selected in the build" : "Touching this piece");
                foreach (var part in beside.Take(6)) {
                    var line = Dialog.Row(side, "", 28f, 0f);
                    Ui.Text(line, "Name", PartLabels.Short(part), Theme.FontSmall, Theme.Text).Size(-1, 28f, 1f);
                    var one = part;
                    Ui.Button(line, "Show", "Show", () => AddGuides(new[] { one }), false, 5f, Theme.FontSmall).Size(74f, 26f);
                }
                if (beside.Count > 1) {
                    var all = Ui.Button(side, "Show all", "Show all " + beside.Count, () => AddGuides(beside), false, 5f, Theme.FontSmall);
                    all.Size(-1, 28f);
                }
            }
            if (sketch.guides.Count == 0) return;

            if (!inPlace)
                ToolOptions.Segmented(side, new[] { "Flat view", "3D view" }, Turned ? 1 : 0, i => SetTurned(i == 1));
            Dialog.Heading(side, sketch.guides.Count == 1 ? "Part shown" : "Parts shown");
            foreach (var guide in sketch.guides.ToList()) {
                var one = guide;
                var line = Ui.Rect("Part " + guide.id, side);
                Ui.Row(line, 4f);
                line.Size(-1, 30f);
                var name = Ui.Button(line, "Name", guide.name, () => {
                    selectedGuide = one.id;
                    BuildSide();
                }, guide.id == selectedGuide, 5f, Theme.FontSmall);
                name.Size(-1, 30f, 1f);
                var remove = Ui.Button(line, "Remove", "×", () => RemoveGuide(one), false, 5f, Theme.FontBody);
                remove.Size(30f, 30f);
                Ui.Tip(remove, "Remove", "Del", "Stops showing it (the cuts made stay).");
            }
            var selected = SelectedGuide;
            var model = selected != null ? ModelOf(selected) : null;
            if (model == null && selected != null) Wrapped("This part isn't in this version of Protobot, so it can't be shown.", Theme.Warning);
            if (model != null) {
                var middle = MiddleOf(selected, model);
                var (low, high) = Reach(selected, model);
                NumberField("X (its middle)", middle.x, v => PlaceGuide((p, _, _) => p + Vector3.right * (v - middle.x)));
                NumberField("Y (its middle)", middle.z, v => PlaceGuide((p, _, _) => p + Vector3.forward * (v - middle.z)));
                NumberField("Height", Mathf.Abs(low - thickness) < 5e-4f ? 0f : low - thickness, v => PlaceGuide((p, l, _) => p + Vector3.up * (thickness + v - l)));
                Wrapped("Height: 0 rests on the plastic, less than 0 goes into it.", Theme.TextFaint);
                var quick = Ui.Rect("Quick", side);
                Ui.Row(quick, 4f);
                quick.Size(-1, 30f);
                Ui.Button(quick, "On top", "On top", () => PlaceGuide((p, l, _) => p + Vector3.up * (thickness - l)), false, 5f, Theme.FontSmall).Size(-1, 30f, 1f);
                Ui.Button(quick, "Through", "Through", () => PlaceGuide((p, l, h) => p + Vector3.up * (thickness / 2f - (l + h) / 2f)), false, 5f, Theme.FontSmall).Size(-1, 30f, 1f);
                Ui.Button(quick, "Under", "Under", () => PlaceGuide((p, _, h) => p + Vector3.down * h), false, 5f, Theme.FontSmall).Size(-1, 30f, 1f);
                var turn = Dialog.Row(side, "Turn", 32f, 44f);
                var angle = Ui.Field(turn, "Angle", turnStep.ToString("0.##", CultureInfo.InvariantCulture), text => {
                    if (float.TryParse(text.Replace("°", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && Mathf.Abs(v) > 0f) turnStep = v;
                    else Interface.Interface.Say("Type an angle, like 90 or 45", false);
                    BuildSide();
                }, Theme.FontBody, TextAlignmentOptions.Center);
                angle.Size(62f, 30f);
                Ui.Text(turn, "Unit", "°", Theme.FontSmall, Theme.TextFaint).Size(8f, 30f);
                foreach (var (label, axis, color, help) in new[] { ("X", Vector3.right, Theme.AxisX, "the sheet's X (the red arrow)"), ("Y", Vector3.forward, Theme.AxisY, "the sheet's Y (the green arrow)"), ("Flat", Vector3.up, Theme.AxisZ, "where it lies, flat on the sheet") }) {
                    var button = Ui.Button(turn, label, label, () => TurnGuide(axis, turnStep), false, 5f, Theme.FontSmall);
                    button.GetComponentInChildren<TextMeshProUGUI>().color = color;
                    button.Size(-1, 30f, 1f);
                    Ui.Tip(button, "Turn it " + turnStep.ToString("0.##", CultureInfo.InvariantCulture) + "°", null, label == "Flat" ? "Turns it " + help + "." : "Turns it about " + help + ".");
                }
            }

            Dialog.Heading(side, "Cut the hole");
            ToolOptions.Segmented(side, new[] { "Where it's inside", "Whole outline" }, cutWhole ? 1 : 0, i => {
                cutWhole = i == 1;
                BuildSide();
            });
            Wrapped(cutWhole ? "Its whole shape seen from above, so it can slide in from the top." : "Exactly what's inside the plastic at this height.", Theme.TextFaint);
            Ui.Text(side, "Gap", "Clearance all round (inches)", Theme.FontSmall, Theme.TextDim).Size(-1, 20f);
            ToolOptions.Segmented(side, new[] { "0", "1/64", "1/32", "1/16" }, System.Array.FindIndex(Clearances, c => Mathf.Abs(c - clearance) < 1e-4f), i => {
                clearance = Clearances[i];
                BuildSide();
            });
            ToolOptions.Switch(side, "Leave plastic in its openings", keepOpenings, on => keepOpenings = on);
            cutText = Ui.Text(side, "Cuts", "", Theme.FontSmall, Theme.Text);
            cutText.textWrappingMode = TextWrappingModes.Normal;
            cutText.Size(-1, 36f);
            UpdateCutText();
            var make = Ui.Button(side, "Cut", "Cut where they overlap", CutOverlap, true, 6f);
            make.Size(-1, 36f);
            Ui.Tip(make, "Cut where they overlap", "Enter", "The orange outline becomes ordinary cut lines you can still change.");
        }

        private void UpdateCutText() {
            if (cutText == null) return;
            var curves = sketch.guides.Where(g => guideCuts.ContainsKey(g.id)).SelectMany(g => guideCuts[g.id].curves).ToList();
            var working = sketch.guides.Any(g => ModelOf(g) != null && (!guideCuts.TryGetValue(g.id, out var c) || c.key != CutKey(g)));
            string text;
            if (curves.Count == 0) text = working ? "Working out the shape…" : "Nothing of it is inside the plastic: lower or raise it.";
            else {
                var points = guideCuts.Where(c => sketch.guides.Any(g => g.id == c.Key)).SelectMany(c => c.Value.loops).SelectMany(l => l).ToList();
                var round = curves.Count == 1 && curves[0].Count == 1 && curves[0][0].kind == EntityKind.Circle;
                var size = points.Aggregate(Vector2.Max) - points.Aggregate(Vector2.Min);
                text = round ? "Cuts a " + Inch.Format(curves[0][0].radius * 2f) + " round hole"
                    : sketch.guides.Count > 1 ? "Cuts " + curves.Count + (curves.Count == 1 ? " outline" : " outlines")
                    : curves.Sum(c => c.Count) > 40 ? "Cuts a hole with " + curves.Sum(c => c.Count) + " small edges" + (cutWhole ? "" : " (Whole outline can be simpler)")
                    : "Cuts " + (curves.Count == 1 ? "one outline" : curves.Count + " outlines") + ", " + Inch.Format(size.x) + " × " + Inch.Format(size.y);
            }
            if (cutText.text != text) cutText.text = text;
            cutText.color = curves.Count == 0 && !working ? Theme.Warning : Theme.Text;
        }
    }
}
