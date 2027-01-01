using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Protobot.Game {
    // V2 (build 219, #45): one goal, stake or game piece of a game's field by itself, for the practice field in Build
    // (Interface/PracticeField). Only what's asked for is copied out of the light field model: no whole field, no colliders,
    // no part of the build (layer 2: clicks and saved pictures pass it by). It stands on the floor at its own height above
    // the tiles, its near side toward the robot, with the place a mechanism has to get to.
    // Its space: the floor at y = 0, +Z away from the robot; at a wall, z = 0 is the wall's inside.
    public class PracticePiece {
        private const int Layer = 2;
        private const float OnField = GameField.Half + 0.5f;

        public class Kind {
            public string name;
            /// <summary>What its assembly's name starts with in the field model.</summary>
            public string source;
            /// <summary>What the target is called: "Top", "Middle".</summary>
            public string aim = "Top";
            /// <summary>Coming from above is fine (a goal, a stake); a piece has to be met where it is.</summary>
            public bool fromAbove = true;
            public bool wall, stacks;
            /// <summary>The mesh the target is on, when it isn't the whole assembly.</summary>
            public Func<string, bool> on;
            /// <summary>Which way it's turned to the robot: a corner or a side of the Ladder.</summary>
            public bool sideOn, targetFirst;
            /// <summary>Stood up as the games do (a Pin or a Cup): its turn about X.</summary>
            public float? stand;
        }

        private static readonly Kind[] Override = {
            new() { name = "Neutral goal", source = "276-9250-840_Neutral Goal 1", stacks = true },
            new() { name = "Alliance goal", source = "276-9250-840_Red 2", stacks = true },
            new() { name = "Center goal", source = "276-9250-840_Neutral Goal 0", stacks = true },
            new() { name = "Loader, raised", source = "276-9250-830_276-9250-831", wall = true, aim = "Pin", fromAbove = false },
            new() { name = "Toggle", source = "276-9250-120_Red", wall = true, aim = "Middle", fromAbove = false, on = n => n.StartsWith("276-9250-023") },
            new() { name = "Pin, lying", source = "276-9250-80x_Red-Neutral", aim = "Middle", fromAbove = false },
            new() { name = "Pin, standing", source = "276-9250-80x_Red-Neutral", aim = "Middle", fromAbove = false, stand = PinUp },
            new() { name = "Cup", source = "276-9250-81x", aim = "Middle", fromAbove = false, stand = CupUp },
        };
        private static readonly Kind[] HighStakes = {
            new() { name = "Mobile goal", source = "276-8868-200", on = n => n.StartsWith("276-8868-202") },
            new() { name = "Alliance stake", source = "276-8868-302_Red", wall = true, on = n => n.StartsWith("276-8868-302") },
            new() { name = "Neutral stake", source = "276-8868-304", wall = true, on = n => n.StartsWith("276-8868-304") },
            new() { name = "High stake", source = "276-8868-100", targetFirst = true, on = n => n.StartsWith("276-8868-058") },
            new() { name = "Ladder, low rung", source = "276-8868-100", sideOn = true, on = n => n.StartsWith("276-8868-053_BLACK") },
            new() { name = "Ladder, middle rung", source = "276-8868-100", sideOn = true, on = n => n.StartsWith("276-8868-053_GREY") },
            new() { name = "Ladder, high rung", source = "276-8868-100", sideOn = true, on = n => n.StartsWith("276-8868-053") && !n.Contains("_") },
            new() { name = "Ring", source = "276-8868-001_Red", aim = "Middle", fromAbove = false },
        };
        // (as GameField.SetStack stands them: a Cup with its clear half up)
        private const float PinUp = 270f, CupUp = 90f;

        public static Kind[] KindsOf(GameDefinition game) => game.HighStakes ? HighStakes : Override;

        /// <summary>What it's called in this game (RECF calls the Toggles Rollers).</summary>
        public static string NameOf(GameDefinition game, Kind kind) => game.Pinnacle && kind.name == "Toggle" ? "Roller" : kind.name;

        public readonly Kind kind;
        public readonly Transform root;
        /// <summary>Its size without what's under the tiles, in its own space.</summary>
        public Bounds Box { get; private set; }
        /// <summary>Where a mechanism has to get to, in its own space.</summary>
        public Vector3 Target { get; private set; }

        private readonly Transform prefab;
        private readonly Matrix4x4 frame;   // the model's space to the field's (GameField.Create turns it the same way)

        /// <summary>Copies it out of the game's field, null when the model doesn't have it. <paramref name="stack"/>: pieces
        /// already on a goal; <paramref name="turn"/>: turned this far about its middle (not at a wall).</summary>
        public static PracticePiece Make(GameDefinition game, Kind kind, int stack, float turn) {
            var piece = new PracticePiece(game, kind);
            try {
                if (piece.Build(stack, turn)) return piece;
            }
            catch (Exception e) {
                Debug.LogWarning("[PracticePiece] " + e);
            }
            piece.Remove();
            return null;
        }

        /// <summary>Takes it out of the scene. Its meshes and materials are the field model's own: nothing else to free.</summary>
        public void Remove() {
            if (root == null) return;
            root.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(root.gameObject);
        }

        private PracticePiece(GameDefinition game, Kind kind) {
            this.kind = kind;
            prefab = (game.fieldLight != null ? game.fieldLight : game.field).transform;
            frame = Matrix4x4.Rotate(Quaternion.Euler(0f, game.HighStakes ? -90f : 180f, 0f));
            root = new GameObject("Practice Piece").transform;
        }

        private bool Build(int stack, float turn) {
            var source = Find(kind.source);
            if (source == null) return false;
            var at = BoxOf(source, frame);
            var middle = new Vector3(at.center.x, 0f, at.center.z);
            // Which way (on the field) the robot comes from.
            var from = Vector3.back;
            if (kind.wall) {
                var alongX = Mathf.Abs(middle.x) > Mathf.Abs(middle.z);
                var outward = alongX ? new Vector3(Mathf.Sign(middle.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(middle.z));
                from = -outward;
                if (alongX) middle.x = outward.x * GameField.Half;
                else middle.z = outward.z * GameField.Half;
                turn = 0f;
            }
            else if (kind.targetFirst) from = Vector3.ProjectOnPlane(BoxOf(source, frame, kind.on).center - middle, Vector3.up);
            var yaw = 180f - Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg + (kind.sideOn ? 45f : 0f) + turn;
            var place = Matrix4x4.Rotate(Quaternion.Euler(0f, yaw, 0f)) * Matrix4x4.Translate(-middle);
            var copy = Copy(source, place);
            if (kind.stand.HasValue) Stand(copy, kind.stand.Value, 0f, Vector3.zero);
            // A High Stakes wall stake's cap is a piece of its own in the model.
            if (kind.wall && kind.source.StartsWith("276-8868"))
                foreach (var cap in prefab.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("276-8868-205")))
                    if (Vector3.ProjectOnPlane(BoxOf(cap, frame).center - at.center, Vector3.up).magnitude < 2f) Copy(cap, place);

            var pinSpot = kind.name.StartsWith("Loader") ? RaiseLoader(copy) : (Vector3?)null;
            var box = BoxOf(root, Matrix4x4.identity);
            var on = kind.on != null ? Nearest(copy) : box;
            var target = new Vector3(on.center.x, kind.aim == "Top" ? on.max.y : on.center.y, on.center.z);
            if (kind.stacks) {
                Stack(stack, box.max.y);
                target.y = GameField.StackTop(box.max.y, stack);
            }
            if (kind.wall) box.Encapsulate(Wall(Mathf.Max(36f, box.size.x + 8f)));
            Box = box;
            Target = pinSpot ?? target;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            return true;
        }

        // The assembly on the field (Match Loads and Preloads lie outside it), the lowest one (a Ring on the tiles, not on another).
        private Transform Find(string start) {
            Transform best = null;
            var lowest = float.MaxValue;
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true)) {
                if (!t.name.StartsWith(start)) continue;
                var b = BoxOf(t, frame, null, false);
                var outside = Mathf.Abs(b.center.x) > OnField || Mathf.Abs(b.center.z) > OnField;
                var low = b.min.y + (outside && !kind.wall ? 1000f : 0f);
                if (low > lowest - 0.05f) continue;
                lowest = low;
                best = t;
            }
            return best;
        }

        private Transform Copy(Transform source, Matrix4x4 place) {
            var pose = place * frame * source.localToWorldMatrix;
            var copy = UnityEngine.Object.Instantiate(source.gameObject, root, false).transform;
            copy.name = source.name;
            copy.gameObject.SetActive(true);
            copy.SetLocalPositionAndRotation(pose.GetColumn(3), pose.rotation);
            copy.localScale = pose.lossyScale;
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            // The plates it's screwed to are under the tiles, wider than what the robot meets.
            foreach (var f in copy.GetComponentsInChildren<MeshFilter>(true))
                if (f.transform != copy && BoxOf(f.transform, Matrix4x4.identity).max.y < -0.2f) UnityEngine.Object.DestroyImmediate(f.gameObject);
            return copy;
        }

        // Upright, its low end this high, over a point.
        private static void Stand(Transform piece, float turn, float height, Vector3 at) {
            piece.localRotation = Quaternion.Euler(turn, 0f, 0f);
            var b = BoxOf(piece, Matrix4x4.identity);
            piece.localPosition += new Vector3(at.x - b.center.x, height - b.min.y, at.z - b.center.z);
        }

        // Pin, Cup, Pin... as deep in the Goal and each other as on the field.
        private void Stack(int count, float goalTop) {
            var pin = count > 0 ? Find("276-9250-80x_Red-Neutral") : null;
            var cup = count > 1 ? Find("276-9250-81x") : null;
            var low = goalTop - GameField.InGoal;
            for (var i = 0; i < count; i++) {
                var isCup = GameField.IsCup(i);
                var source = isCup ? cup : pin;
                if (source == null) return;
                Stand(Copy(source, Matrix4x4.identity), isCup ? CupUp : PinUp, low, Vector3.zero);
                low += (isCup ? GameField.CupLength : GameField.PinLength) - GameField.Nested;
            }
        }

        // The drive team lifts a Loader's tube and the robot takes the Pin standing under it: everything but the black bracket up.
        private Vector3 RaiseLoader(Transform loader) {
            var tube = BoxOf(loader, Matrix4x4.identity, n => n.StartsWith("276-9250-031"));
            // (the tube is round and its front is its nearest side; the handle's arms go back over the wall)
            var spot = new Vector3(tube.center.x, 0f, tube.min.z + tube.size.x / 2f);
            foreach (Transform t in loader)
                if (!t.name.StartsWith("276-9250-032")) t.position += Vector3.up * GameField.LoaderLift;
            var pin = Find("276-9250-80x_Red-Neutral");
            if (pin != null) Stand(Copy(pin, Matrix4x4.identity), PinUp, 0f, spot);
            return spot + Vector3.up * (GameField.PinLength / 2f);
        }

        // A length of the field's wall, see-through: how near the robot can get.
        private Bounds Wall(float width) {
            var clear = prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).FirstOrDefault(m => m != null && m.name == "Field Clear");
            var box = new Bounds(new Vector3(0f, 6f, 0.25f), new Vector3(width, 12f, 0.5f));
            if (clear == null) return box;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(wall.GetComponent<Collider>());
            wall.name = "Wall";
            wall.transform.SetParent(root, false);
            wall.transform.localPosition = box.center;
            wall.transform.localScale = box.size;
            var renderer = wall.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = clear;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return box;
        }

        // Of the meshes the target is on, the one nearest the robot (the Ladder has four rungs at each height).
        private Bounds Nearest(Transform copy) =>
            copy.GetComponentsInChildren<MeshFilter>(true).Where(f => kind.on(f.name)).Select(f => BoxOf(f.transform, Matrix4x4.identity)).OrderBy(b => b.center.z).First();

        /// <summary>The box round its meshes after <paramref name="to"/>, by their vertices (a turned mesh's own box is bigger).
        /// (Renderer bounds aren't kept for a prefab that isn't in a scene.)</summary>
        private static Bounds BoxOf(Transform t, Matrix4x4 to, Func<string, bool> only = null, bool exact = true) {
            var any = false;
            var box = new Bounds();
            void Add(Vector3 p) {
                if (any) box.Encapsulate(p);
                else { box = new Bounds(p, Vector3.zero); any = true; }
            }
            foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) {
                var mesh = f.sharedMesh;
                if (mesh == null || only != null && !only(f.name)) continue;
                var m = to * f.transform.localToWorldMatrix;
                if (exact && mesh.isReadable)
                    foreach (var v in mesh.vertices) Add(m.MultiplyPoint3x4(v));
                else
                    for (var i = 0; i < 8; i++)
                        Add(m.MultiplyPoint3x4(mesh.bounds.center + Vector3.Scale(mesh.bounds.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))));
            }
            return box;
        }
    }
}
