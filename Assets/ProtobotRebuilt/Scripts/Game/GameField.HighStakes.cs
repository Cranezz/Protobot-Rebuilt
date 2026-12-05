using System.Collections.Generic;
using System.Linq;
using Protobot.Motion;
using UnityEngine;

namespace Protobot.Game {
    // V2 (build 141, issue #11): the High Stakes field (V5RC 2024-25, game manual v4.0), from VEX's official field CAD.
    //
    // Same field frame as Override (+X toward the blue Alliance Station, +Y away from the audience); the model is turned
    // -90° about up so its red Alliance Wall Stake is at -X and the High Stake (on the Ladder's audience-side post) at -Y.
    // Fixed: the perimeter, the Ladder (36" diamond, rungs ~18/32/46" up), two Alliance Wall Stakes (on the red and blue
    // walls, 2 Rings each, their own color only), two Neutral Wall Stakes (on the far and audience walls, 6 Rings) and the
    // High Stake (1 Ring). Pieces: 48 Rings (24 red, 24 blue) and 5 Mobile Goals (6 Rings each). A match starts as the
    // model is laid out; Robot Skills (RSC3, the manual's skills field figure) is laid out here from its spots.
    public partial class GameField {
        public bool HighStakes => definition != null && definition.HighStakes;

        /// <summary>|X| of the Starting Lines' ladder-side edges (SG1: the robot touches or breaks that plane).</summary>
        public const float StartLine = 57.5f;
        /// <summary>The Corners: triangles of this leg along each wall.</summary>
        public const float CornerLeg = 12f;
        public const float PerimeterTop = 12.3f;

        public enum StakeKind { Mobile, Alliance, Neutral, High }

        /// <summary>A fixed stake (wall stakes, the High Stake), in the field frame.</summary>
        public class Stake {
            public StakeKind kind;
            public PieceColor alliance = PieceColor.Yellow;   // an Alliance Wall Stake's color
            public Vector2 position;
            public float bottom, top;
            public string name;
            public int Capacity => kind == StakeKind.High ? 1 : kind == StakeKind.Alliance ? 2 : 6;
        }

        public readonly List<Stake> stakes = new();
        private readonly List<Collider> ladder = new();
        public IReadOnlyList<Collider> Ladder => ladder;
        private readonly List<Transform> hsRings = new();   // drawn Rings (leaf meshes)
        private readonly List<Transform> hsGoals = new();   // drawn Mobile Goal assemblies
        private Transform redStock, blueStock;

        private static bool IsRing(Transform t) => t.name.StartsWith("276-8868-001_") && t.GetComponent<MeshFilter>() != null;
        private static bool IsGoal(Transform t) => t.name.StartsWith("276-8868-200");
        private static bool IsHardware(string name) => name.StartsWith("NNY") || name.StartsWith("SBT") || name.StartsWith("THF") || name.StartsWith("276-8868-206");

        private void ReadHighStakes() {
            foreach (var t in display.GetComponentsInChildren<Transform>(true)) {
                if (IsRing(t)) hsRings.Add(t);
                else if (IsGoal(t)) hsGoals.Add(t);
            }
            foreach (var t in collision.GetComponentsInChildren<Transform>(true)) {
                StakeKind? kind = t.name.StartsWith("276-8868-302") ? StakeKind.Alliance : t.name.StartsWith("276-8868-304") ? StakeKind.Neutral
                    : t.name.StartsWith("276-8868-058") ? StakeKind.High : null;
                if (kind == null) continue;
                var b = MeshBounds(t);
                var stake = new Stake {
                    kind = kind.Value, position = ToField(b.center), bottom = HeightOf(b.min), top = HeightOf(b.max) + 0.1f, name = t.name,
                    alliance = t.name.Contains("_Red") ? PieceColor.Red : t.name.Contains("_Blue") ? PieceColor.Blue : PieceColor.Yellow,
                };
                if (stake.kind == StakeKind.High) stake.bottom = HeightOf(b.min) + 0.2f;
                stakes.Add(stake);
            }
        }

        public static string StakeName(StakeKind kind, PieceColor alliance, Vector2 at) => kind switch {
            StakeKind.Alliance => (alliance == PieceColor.Red ? "Red" : "Blue") + " Alliance Wall Stake",
            StakeKind.Neutral => (at.y < 0f ? "Near" : "Far") + " Neutral Wall Stake",
            StakeKind.High => "High Stake",
            _ => "Mobile Goal",
        };

        private void MakeHighStakesColliders() {
            colliders = new GameObject("Field Colliders") { layer = Sandbox.FieldLayer }.transform;
            colliders.SetParent(transform, false);
            const float Thick = 4f, Height = 12f;
            for (var side = 0; side < 4; side++) {
                var wall = new GameObject("Wall") { layer = Sandbox.FieldLayer };
                wall.transform.SetParent(colliders, false);
                var box = wall.AddComponent<BoxCollider>();
                var horizontal = side < 2;
                var sign = side % 2 == 0 ? -1f : 1f;
                box.center = horizontal ? new Vector3(sign * (Half + Thick / 2f), Height / 2f, 0f) : new Vector3(0f, Height / 2f, sign * (Half + Thick / 2f));
                box.size = horizontal ? new Vector3(Thick, Height, 2f * Half + 2f * Thick) : new Vector3(2f * Half + 2f * Thick, Height, Thick);
                box.sharedMaterial = ElementShapes.Plastic;
            }
            // The Ladder: its own meshes (posts, rungs, feet), fixed. The High Stake's post and cap are a slim stake.
            foreach (var filter in collision.GetComponentsInChildren<MeshFilter>(true)) {
                var parent = filter.transform.parent != null ? filter.transform.parent.name : "";
                if (!parent.StartsWith("276-8868-050") && !parent.StartsWith("276-8868-060") && !parent.StartsWith("276-8868-100")) continue;
                if (IsHardware(filter.name) || filter.name.StartsWith("276-8868-058") || filter.name.StartsWith("276-8868-205") || filter.name.StartsWith("276-4847")) continue;
                if (filter.sharedMesh == null || !filter.sharedMesh.isReadable || filter.sharedMesh.bounds.size.magnitude < 0.4f) continue;
                var go = new GameObject(filter.name) { layer = Sandbox.FieldLayer };
                go.transform.SetParent(colliders, false);
                go.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                go.transform.localScale = filter.transform.lossyScale;
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = filter.sharedMesh;
                mc.sharedMaterial = ElementShapes.Plastic;
                ladder.Add(mc);
            }
            // The stakes: thin upright capsules (their volt caps are flexible: a Ring goes over them).
            foreach (var s in stakes) {
                var go = new GameObject(StakeName(s.kind, s.alliance, s.position)) { layer = Sandbox.FieldLayer };
                go.transform.SetParent(colliders, false);
                go.transform.localPosition = new Vector3(s.position.x, (s.bottom + s.top) / 2f, s.position.y);
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.radius = HighStakesShapes.StakeRadius;
                capsule.height = s.top - s.bottom;
                capsule.sharedMaterial = ElementShapes.Plastic;
                if (s.kind == StakeKind.High) ladder.Add(capsule);
                // A wall stake's Rings rest at the perimeter's top (on its rail and the stake's bracket): a ledge round it.
                if (s.kind == StakeKind.Alliance || s.kind == StakeKind.Neutral) {
                    var ledge = new GameObject("Ledge") { layer = Sandbox.FieldLayer };
                    ledge.transform.SetParent(colliders, false);
                    ledge.transform.localPosition = new Vector3(s.position.x, PerimeterTop - 0.2f, s.position.y);
                    var box = ledge.AddComponent<BoxCollider>();
                    box.size = new Vector3(4.6f, 0.4f, 4.6f);
                    box.sharedMaterial = ElementShapes.Plastic;
                }
            }
        }

        // ------------------------------------------------------------------ layouts

        // Robot Skills (the manual's skills field figure, RSC3): 5 Mobile Goals (two by the blue wall with a blue Ring on
        // each), 17 lone red Rings, 6 stacks of a blue Ring on a red one, a blue Ring in each blue-side corner, one red
        // Preload. The rest of the 48 Rings aren't used.
        private static readonly Vector2[] SkillsGoals = {
            new(-46.8f, 23.4f), new(-46.8f, -23.4f), new(58.5f, 23.4f), new(58.5f, -23.4f), new(46.8f, 0f),
        };
        private static readonly Vector2[] SkillsRed = {
            new(-46.8f, 58.5f), new(0f, 58.5f), new(-58.5f, 46.8f), new(-46.8f, 46.8f), new(-23.4f, 46.8f), new(23.4f, 46.8f),
            new(-23.4f, 23.4f), new(23.4f, 23.4f), new(0f, 0f), new(-23.4f, -23.4f), new(23.4f, -23.4f), new(-58.5f, -46.8f),
            new(-46.8f, -46.8f), new(-23.4f, -46.8f), new(23.4f, -46.8f), new(-46.8f, -58.5f), new(0f, -58.5f),
        };
        private static readonly Vector2[] SkillsStacks = {
            new(46.8f, 58.5f), new(46.8f, 46.8f), new(58.5f, 46.8f), new(46.8f, -46.8f), new(58.5f, -46.8f), new(46.8f, -58.5f),
        };
        private static readonly Vector2[] SkillsBlueCorners = { new(66.4f, 66.4f), new(66.4f, -66.4f) };
        private const float GoalRingHeight = 3.7f;   // a Ring resting on a Mobile Goal's base

        private void MoveRing(Transform ring, Vector2 at, float height) {
            var center = MeshBounds(ring).center;
            ring.position += ToWorld(at, height) - center;
        }

        private void LayOutHighStakes(bool skills) {
            var outside = hsRings.Where(r => { var p = ToField(MeshBounds(r).center); return Mathf.Abs(p.x) > Half + 0.3f || Mathf.Abs(p.y) > Half + 0.3f; }).ToList();
            var reds = hsRings.Where(r => r.name.Contains("_Red")).ToList();
            var blues = hsRings.Where(r => r.name.Contains("_Blue")).ToList();
            // A stock Ring of each color (the Preload), kept off the field and hidden.
            redStock = outside.FirstOrDefault(r => r.name.Contains("_Red")) ?? reds.Last();
            blueStock = outside.FirstOrDefault(r => r.name.Contains("_Blue")) ?? blues.Last();
            redStock.gameObject.SetActive(false);
            blueStock.gameObject.SetActive(false);
            if (!skills) {   // a match: as the model has it; the Preloads (outside the field) go
                foreach (var r in outside) r.gameObject.SetActive(false);
                return;
            }
            var freeRed = new Queue<Transform>(reds.Where(r => r != redStock));
            var freeBlue = new Queue<Transform>(blues.Where(r => r != blueStock));
            foreach (var at in SkillsRed) MoveRing(freeRed.Dequeue(), at, 1f);
            foreach (var at in SkillsStacks) {
                MoveRing(freeRed.Dequeue(), at, 1f);
                MoveRing(freeBlue.Dequeue(), at, 3f);
            }
            foreach (var at in SkillsBlueCorners) MoveRing(freeBlue.Dequeue(), at, 1f);
            for (var i = 0; i < hsGoals.Count && i < SkillsGoals.Length; i++) {
                var goal = hsGoals[i];
                var baseMesh = goal.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name.StartsWith("276-8868-201"));
                var from = ToField(MeshBounds(baseMesh != null ? baseMesh.transform : goal).center);
                goal.position += ToWorld(SkillsGoals[i]) - ToWorld(from);
                if (SkillsGoals[i].x > 50f) MoveRing(freeBlue.Dequeue(), SkillsGoals[i], GoalRingHeight);
            }
            for (var i = hsGoals.Count; i < SkillsGoals.Length; i++) Debug.LogWarning("V2: High Stakes has fewer Mobile Goals than the skills layout");
            foreach (var r in freeRed.Concat(freeBlue)) r.gameObject.SetActive(false);
        }

        /// <summary>The Preload's model (a Ring of this color, off the field, hidden).</summary>
        public GameObject StockRing(bool red) => (red ? redStock : blueStock)?.gameObject;

        private List<(Vector2 at, float reach)> HighStakesSpots() {
            var spots = new List<(Vector2, float)>();
            foreach (var r in hsRings)
                if (r.gameObject.activeInHierarchy) spots.Add((ToField(MeshBounds(r).center), 3.5f));
            foreach (var g in hsGoals)
                if (g.gameObject.activeInHierarchy) {
                    var baseMesh = g.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name.StartsWith("276-8868-201"));
                    spots.Add((ToField(MeshBounds(baseMesh != null ? baseMesh.transform : g).center), 5.5f));
                }
            foreach (var s in stakes) spots.Add((s.position, s.kind == StakeKind.High ? 6f : 0.5f));
            return spots;
        }

        // ------------------------------------------------------------------ pieces for a run

        /// <summary>The Rings and Mobile Goals on the field as simulation pieces under `root`; the originals hide.</summary>
        public (List<Ring> rings, List<MobileGoal> goals) MakeHighStakesPieces(Transform root) {
            var rings = new List<Ring>();
            var goals = new List<MobileGoal>();
            foreach (var g in hsGoals)
                if (g.gameObject.activeInHierarchy) goals.Add(MakeGoal(g, root));
            foreach (var r in hsRings)
                if (r.gameObject.activeInHierarchy) rings.Add(MakeRing(r, root, r.position, r.rotation));
            return (rings, goals);
        }

        public Ring MakeRing(Transform source, Transform root, Vector3 position, Quaternion rotation, bool hide = true) {
            var go = Copy(source, root, position, rotation, "Ring", hide);
            var ring = go.AddComponent<Ring>();
            var mesh = source.GetComponent<MeshFilter>().sharedMesh;
            var (center, axis) = HighStakesShapes.ThinAxis(mesh);
            ring.centerLocal = center;
            ring.axisLocal = axis;
            ring.color = source.name.Contains("_Red") ? PieceColor.Red : PieceColor.Blue;
            HighStakesShapes.RingShape(go.transform, center, axis, Sandbox.ElementLayer);
            ring.body = ElementShapes.Body(go, HighStakesShapes.RingMass);
            ring.body.centerOfMass = center;
            return ring;
        }

        private MobileGoal MakeGoal(Transform assembly, Transform root) {
            var go = Copy(assembly, root, assembly.position, assembly.rotation, "Mobile Goal", true);
            var goal = go.AddComponent<MobileGoal>();
            Transform baseT = null, stakeT = null, capT = null;
            foreach (var f in assembly.GetComponentsInChildren<MeshFilter>(true)) {
                if (f.name.StartsWith("276-8868-201")) baseT = f.transform;
                else if (f.name.StartsWith("276-8868-202")) stakeT = f.transform;
                else if (f.name.StartsWith("276-8868-205")) capT = f.transform;
            }
            var toGo = go.transform.worldToLocalMatrix;
            foreach (var part in new[] { baseT }.Concat(assembly.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.StartsWith("276-8868-204")).Select(f => f.transform))) {
                if (part == null) continue;
                var mesh = part.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var c = ElementShapes.Convex(go.transform, mesh, toGo * part.localToWorldMatrix, Sandbox.ElementLayer);
                if (part == baseT) goal.baseColliders.Add(c);
            }
            // The stake: from the base's top to the top of its cap, a slim capsule (the cap is flexible).
            var stakeBounds = MeshBounds(stakeT != null ? stakeT : assembly);
            var top = capT != null ? MeshBounds(capT).max.y : stakeBounds.max.y;
            var foot = new Vector3(stakeBounds.center.x, stakeBounds.min.y, stakeBounds.center.z);
            var tip = new Vector3(stakeBounds.center.x, top, stakeBounds.center.z);
            goal.baseLocal = go.transform.InverseTransformPoint(foot);
            goal.topLocal = go.transform.InverseTransformPoint(tip);
            var shape = new GameObject("Stake") { layer = Sandbox.ElementLayer };
            shape.transform.SetParent(go.transform, false);
            shape.transform.localPosition = (goal.baseLocal + goal.topLocal) / 2f;
            shape.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (goal.topLocal - goal.baseLocal).normalized);
            var capsule = shape.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = HighStakesShapes.StakeRadius;
            capsule.height = (goal.topLocal - goal.baseLocal).magnitude;
            capsule.sharedMaterial = ElementShapes.Plastic;
            FlexGrip.RegisterElement(capsule);
            goal.body = ElementShapes.Body(go, HighStakesShapes.GoalMass);
            // Most of its weight is the steel plate in its base.
            if (baseT != null) goal.body.centerOfMass = go.transform.InverseTransformPoint(MeshBounds(baseT).center);
            return goal;
        }

        private void HideHighStakesPieces() {
            foreach (var t in hsRings.Concat(hsGoals))
                if (t.gameObject.activeInHierarchy)
                    foreach (var r in t.GetComponentsInChildren<MeshRenderer>(false)) {
                        if (!r.enabled) continue;
                        r.enabled = false;
                        hiddenDuringRun.Add(r);
                    }
        }
    }
}
