using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot {
    // The inserts in a high strength gear's or wheel's middle hole, shown for what goes through it.
    // V2: a silver square insert on a 1/8" (normal) shaft, VEX's bronze round-bore adapter on a screw (a screw joint: it spins),
    // nothing on a high strength shaft. They sit flush in the hole (they used to stand 0.05" out of each face, and
    // placing on a shaft left that gap); the plastic inserts are gone. VEX-CAD wheels, gears and sprockets get one
    // too (Dynamics.Attach adds it to their middle hole), with the original's metal insert.
    // V2 (build 192, the owner's ask): the plastic inserts are back. Four kinds (Motion.Inserts): plastic square (the
    // original's plastic insert, what VEX's plastic gears and wheels come with: shown by default, empty hole or not),
    // plastic round, metal square (the silver insert) and metal round (the bronze adapter). Nothing shows while a high
    // strength shaft goes through (no insert fits round one); a screw through it shows the round one of its material.
    [RequireComponent(typeof(HoleCollider))]
    public class HoleInsert : MonoBehaviour {
        private HoleCollider holeCol;

        [SerializeField] private GameObject metalInsertPrefab;
        [SerializeField] private GameObject plasticInsertPrefab;

        private GameObject metalInserts;
        private GameObject brassInserts;
        private GameObject plasticInserts;
        private GameObject plasticRound;

        private static Material brass;

        private static GameObject defaultMetal, defaultPlastic;

        // The original's inserts, from a part type that has them (for inserts added to VEX-CAD parts).
        private static void FindDefaults() {
            if ((defaultMetal != null && defaultPlastic != null) || PartsManager.partTypes == null) return;
            foreach (var type in PartsManager.partTypes) {
                if (type == null) continue;
                var insert = type.GetComponentInChildren<HoleInsert>(true);
                if (insert == null) continue;
                if (defaultMetal == null && insert.metalInsertPrefab != null) defaultMetal = insert.metalInsertPrefab;
                if (defaultPlastic == null && insert.plasticInsertPrefab != null) defaultPlastic = insert.plasticInsertPrefab;
                if (defaultMetal != null && defaultPlastic != null) break;
            }
        }

        private void Start() {
            holeCol = GetComponent<HoleCollider>();
            if (metalInsertPrefab == null || plasticInsertPrefab == null) FindDefaults();
            if (metalInsertPrefab == null) metalInsertPrefab = defaultMetal;
            if (plasticInsertPrefab == null) plasticInsertPrefab = defaultPlastic;
            if (metalInsertPrefab == null) {
                enabled = false;
                return;
            }
            // V2 (#49): a copy of a part (a cut's two pieces, a duplicate) came with the inserts its original had, which
            // nothing hid or moved any more: they hovered where the hole had been.
            foreach (var left in transform.Cast<Transform>().Where(t => Groups.Contains(t.name)).ToList()) DestroyImmediate(left.gameObject);
            metalInserts = InstantiateInserts(metalInsertPrefab, "Metal Inserts");
            brassInserts = BronzeAdapter();
            if (plasticInsertPrefab != null) {
                plasticInserts = InstantiateInserts(plasticInsertPrefab, "Plastic Inserts", true);
                plasticRound = PlasticRound();
                plasticOwn = plasticInsertPrefab.GetComponentInChildren<MeshRenderer>(true)?.sharedMaterial;
            }

            holeCol.OnSetDetector += Show;
            // A screw or shaft can be through it already (it went on before this started).
            Show(holeCol.detectors != null && holeCol.detectors.Count > 0 ? holeCol.detectors[0] : null);
        }

        private static readonly string[] Groups = { "Metal Inserts", "Brass Inserts", "Plastic Inserts", "Plastic Round Inserts" };

        // V2 (#49): what cuts have left of the hole along its axis (from its middle). False when a cut goes through the
        // hole itself: an insert needs all of it.
        private bool HoleLeft(GameObject part, out float from, out float to) {
            to = holeCol.holeData.depth / 2f;
            from = -to;
            if (part == null || !part.TryGetComponent(out SavedObject saved) || string.IsNullOrEmpty(saved.state) || !saved.state.Contains("cut:")) return true;
            var middle = part.transform.InverseTransformPoint(transform.position);
            Vector3 Dir(Vector3 local) => part.transform.InverseTransformDirection(transform.TransformDirection(local)).normalized;
            Vector3 axis = Dir(Vector3.forward), right = Dir(Vector3.right), up = Dir(Vector3.up);
            const float Half = AdapterSide / 2f;
            foreach (var entry in saved.state.Split(';')) {
                if (!Tools.PartCutting.TryParse(entry, out var point, out var normal)) continue;
                normal = normal.normalized;
                var d = Vector3.Dot(middle - point, normal);   // how far inside the kept side the middle is
                var across = Half * (Mathf.Abs(Vector3.Dot(right, normal)) + Mathf.Abs(Vector3.Dot(up, normal)));
                var along = Vector3.Dot(axis, normal);
                if (Mathf.Abs(along) < 0.05f) {
                    if (d < across) return false;
                    continue;
                }
                // The hole's walls all inside: d + z * along >= across.
                var end = (across - d) / along;
                if (along > 0f) from = Mathf.Max(from, end); else to = Mathf.Min(to, end);
            }
            return to - from > 0.06f;
        }

        // V2 (#49): the pieces at the ends of what's left of the hole (no change on a part that isn't cut).
        private readonly Dictionary<Transform, (Vector3 position, Vector3 scale)> built = new();
        private void Fit(GameObject inserts, float from, float to) {
            if (inserts == null) return;
            var half = holeCol.holeData.depth / 2f;
            var length = to - from;
            var pieces = inserts.transform.Cast<Transform>().ToList();
            foreach (var piece in pieces) if (!built.ContainsKey(piece)) built[piece] = (piece.localPosition, piece.localScale);
            var axis = pieces[0].parent.InverseTransformDirection(transform.forward);
            var unit = pieces[0].parent.InverseTransformVector(transform.forward).magnitude;   // the hole's own scale
            foreach (var piece in pieces) {
                var (position, scale) = built[piece];
                var whole = length > half * 2f - 0.001f;
                var side = pieces.Count == 1 ? 0f : piece == pieces[0] ? 1f : -1f;
                var room = side == 0f ? length : length / Mathf.Max(half * 2f, 0.001f);
                piece.localPosition = whole ? position : side == 0f ? position + axis * ((from + to) / 2f * unit)
                    : position + axis * ((side > 0f ? to - half : from + half) * unit);
                var shorter = whole ? 1f : side == 0f ? Mathf.Min(1f, (room - 0.01f) / Mathf.Max(Mathf.Min(AdapterLength, half * 2f) - 0.01f, 0.01f))
                    : Mathf.Min(1f, room);
                piece.localScale = new Vector3(scale.x, scale.y, scale.z * shorter);
            }
        }

        private Material plasticOwn;
        private string shownState;

        private void Show(HoleDetector detector) {
            if (detector == null && holeCol.detectors != null && holeCol.detectors.Count > 0) detector = holeCol.detectors[0];
            var through = detector != null ? detector.transform.parent : null;
            var gone = Gone;
            var part = holeCol.holeData != null ? holeCol.holeData.part : null;
            var round = Motion.Inserts.IsRound(part);
            var metal = Motion.Inserts.IsMetal(part) || plasticInserts == null;
            var screw = through != null && through.GetComponent<Screw>() != null;
            var normalShaft = through != null && through.name.Contains("Normal Shaft");
            // A high strength shaft (or anything else that fills the hole) leaves no room for an insert.
            var show = !gone && (through == null || screw || normalShaft) && !Motion.Inserts.IsNone(part);
            // V2 (#49): not in a hole a cut went through, and at the ends of what's left of one cut shorter.
            shownState = StateOf(part);
            float from = 0f, to = 0f;
            if (show && !HoleLeft(part, out from, out to)) show = false;
            else if (show) foreach (var inserts in new[] { metalInserts, brassInserts, plasticInserts, plasticRound }) Fit(inserts, from, to);
            if (plasticOwn != null) {   // V2 (#51): in its color
                var plastic = Motion.Inserts.InColor(plasticOwn, part);
                foreach (var inserts in new[] { plasticInserts, plasticRound })
                    foreach (var drawn in inserts.GetComponentsInChildren<MeshRenderer>(true))
                        if (drawn.sharedMaterial != plastic) drawn.sharedMaterial = plastic;
            }
            if (screw) round = true;   // a screw is an axle: it turns in the round one
            metalInserts.SetActive(show && metal && !round);
            if (brassInserts != null) brassInserts.SetActive(show && metal && round);
            if (plasticInserts != null) plasticInserts.SetActive(show && !metal && !round);
            if (plasticRound != null) plasticRound.SetActive(show && !metal && round);
            shownGone = gone;
            shownVersion = Motion.Dynamics.Version;
        }

        private static string StateOf(GameObject part) => part != null && part.TryGetComponent(out SavedObject saved) ? saved.state : null;

        private long shownVersion = -1;

        /// <summary>V2 (build 168): shows the insert again (its kind changed).</summary>
        public void Refresh() { if (metalInserts != null) Show(null); }

        // V2: the inserts go with their part: deleted, they hide (and come back with an undo).
        private bool shownGone;
        private bool Gone => holeCol != null && holeCol.holeData != null && holeCol.holeData.part != null && holeCol.holeData.part.IsDeleted();

        // The inserts are drawn as part of the part: on its layer (hidden with it while it's dragged or deleted).
        private int shownLayer = -1;

        private void LateUpdate() {
            if (metalInserts == null) return;
            var part = holeCol.holeData != null ? holeCol.holeData.part : null;
            if (Gone != shownGone || Motion.Dynamics.Version != shownVersion || !ReferenceEquals(StateOf(part), shownState)) Show(null);   // undo/redo of the kind too
            if (part == null || part.layer == shownLayer) return;
            shownLayer = part.layer;
            foreach (var child in GetComponentsInChildren<Transform>(true))
                if (child != transform && child.GetComponent<HoleCollider>() == null) child.gameObject.layer = shownLayer;
        }

        // VEX's #8 round bore adapter (276-8034, "High Strength Shaft Adapter (#8 Round Bore, 1/2" Long)"): sintered
        // bronze with a round bore an 8-32 screw turns in (0.165"), 1/2" long, or the hole's depth when that's shorter
        // (flush: it adds no space). One piece through the middle, its real 1/4" square outside.
        private const float AdapterSide = 0.245f, AdapterBore = 0.165f, AdapterLength = 0.5f;
        private static readonly Dictionary<int, Mesh> adapters = new();

        private static Mesh Adapter(float length, float bore = AdapterBore) {
            var key = Mathf.RoundToInt(length * 1000f) * 1000 + Mathf.RoundToInt(bore * 1000f);
            if (adapters.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            const int Sides = 32;
            var half = AdapterSide / 2f;
            var radius = bore / 2f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) {
                var i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                triangles.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });   // clockwise seen from outside (Unity's front)
            }
            Vector2 Outer(float angle) {
                var d = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                return d * (half / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)));
            }
            Vector2 Inner(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            var z = length / 2f;
            for (var k = 0; k < Sides; k++) {
                var a0 = k * Mathf.PI * 2f / Sides;
                var a1 = (k + 1) * Mathf.PI * 2f / Sides;
                Vector2 o0 = Outer(a0), o1 = Outer(a1), i0 = Inner(a0), i1 = Inner(a1);
                Quad(new Vector3(o0.x, o0.y, -z), new Vector3(o0.x, o0.y, z), new Vector3(o1.x, o1.y, z), new Vector3(o1.x, o1.y, -z));   // outside
                Quad(new Vector3(i1.x, i1.y, -z), new Vector3(i1.x, i1.y, z), new Vector3(i0.x, i0.y, z), new Vector3(i0.x, i0.y, -z));   // bore
                Quad(new Vector3(i0.x, i0.y, z), new Vector3(i1.x, i1.y, z), new Vector3(o1.x, o1.y, z), new Vector3(o0.x, o0.y, z));     // ends
                Quad(new Vector3(o0.x, o0.y, -z), new Vector3(o1.x, o1.y, -z), new Vector3(i1.x, i1.y, -z), new Vector3(i0.x, i0.y, -z));
            }
            mesh = new Mesh { name = "Bronze Adapter 276-8034" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            adapters[key] = mesh;
            return mesh;
        }

        // The adapter in the hole, centred, as long as the hole is deep (at most 1/2").
        private GameObject BronzeAdapter() {
            if (metalInsertPrefab == null) return null;
            if (brass == null) {
                var silver = metalInsertPrefab.GetComponentInChildren<MeshRenderer>().sharedMaterial;
                brass = new Material(silver) { name = "Sintered Bronze" };
                var color = new Color(0.44f, 0.32f, 0.17f);   // the app shows a color about twice its value
                brass.color = color;
                if (brass.HasProperty("_BaseColor")) brass.SetColor("_BaseColor", color);
                if (brass.HasProperty("_Smoothness")) brass.SetFloat("_Smoothness", 0.35f);
                // Sintered (porous, matte): mostly its own color, not mirror-dark like the steel it's copied from.
                if (brass.HasProperty("_Metallic")) brass.SetFloat("_Metallic", 0.25f);
            }
            var inserts = new GameObject("Brass Inserts");
            inserts.transform.SetParent(transform, false);
            var piece = new GameObject("Bronze Adapter");
            piece.transform.SetParent(inserts.transform, false);
            // Square to the hole (its square sides along the hole's), and full size whatever the hole's scale.
            var scale = transform.lossyScale;
            piece.transform.localScale = new Vector3(1f / Mathf.Max(scale.x, 1e-4f), 1f / Mathf.Max(scale.y, 1e-4f), 1f / Mathf.Max(scale.z, 1e-4f));
            // A hair short of each face, so its ends don't flicker against the hub's faces.
            var length = Mathf.Min(AdapterLength, holeCol.holeData.depth > 0f ? holeCol.holeData.depth : AdapterLength) - 0.01f;
            piece.AddComponent<MeshFilter>().sharedMesh = Adapter(length);
            piece.AddComponent<MeshRenderer>().sharedMaterial = brass;
            inserts.SetActive(false);
            return inserts;
        }

        // V2 (build 192): the plastic round insert: white plastic, 1/4" square outside, a round bore a 1/8" square shaft
        // turns in (0.18": its corners are 0.177" apart), as long as the hole is deep (at most 1/2").
        private const float PlasticBore = 0.182f;
        private GameObject PlasticRound() {
            var inserts = new GameObject("Plastic Round Inserts");
            inserts.transform.SetParent(transform, false);
            var piece = new GameObject("Plastic Round Insert");
            piece.transform.SetParent(inserts.transform, false);
            var scale = transform.lossyScale;
            piece.transform.localScale = new Vector3(1f / Mathf.Max(scale.x, 1e-4f), 1f / Mathf.Max(scale.y, 1e-4f), 1f / Mathf.Max(scale.z, 1e-4f));
            var length = Mathf.Min(AdapterLength, holeCol.holeData.depth > 0f ? holeCol.holeData.depth : AdapterLength) - 0.01f;
            piece.AddComponent<MeshFilter>().sharedMesh = Adapter(length, PlasticBore);
            var plastic = plasticInsertPrefab.GetComponentInChildren<MeshRenderer>(true);
            piece.AddComponent<MeshRenderer>().sharedMaterial = plastic != null ? plastic.sharedMaterial : null;
            inserts.SetActive(false);
            return inserts;
        }

        private GameObject InstantiateInserts(GameObject insertPrefab, string insertName, bool rimOnFace = false) {
            GameObject inserts = new GameObject(insertName);
            inserts.transform.SetParent(transform);
            inserts.transform.localPosition = Vector3.zero;

            Vector3 holeDir = holeCol.holeData.forward;
            float holeDepth = holeCol.holeData.depth / 2;
            // V2: flush with the hole's faces: the insert's outer end on the face, the rest inside the hole.
            var filter = insertPrefab.GetComponentInChildren<MeshFilter>(true);
            var outer = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds.min.z * filter.transform.lossyScale.z : -0.1f;
            // V2 (build 193, a player's report): the plastic insert's rim (its outer 0.05") sits on the hub's face, as VEX's
            // does and the original placed it; flush, the rim was buried in the wheel.
            if (rimOnFace) outer += 0.05f;

            var posInsert = Instantiate(insertPrefab, inserts.transform);
            posInsert.SetActive(true);
            Vector3 pos = holeDir * (holeDepth + outer);
            posInsert.transform.localPosition = pos;
            posInsert.transform.forward = -holeDir;

            var negInsert = Instantiate(insertPrefab, inserts.transform);
            negInsert.SetActive(true);
            pos = -holeDir * (holeDepth + outer);
            negInsert.transform.localPosition = pos;
            negInsert.transform.forward = holeDir;

            // V2: the plastic insert's prefab carries a hole collider of its own: copies are only drawn.
            foreach (var hole in inserts.GetComponentsInChildren<HoleCollider>(true)) DestroyImmediate(hole.gameObject);
            foreach (var col in inserts.GetComponentsInChildren<Collider>(true)) DestroyImmediate(col);

            inserts.SetActive(false);

            return inserts;
        }
    }
}
