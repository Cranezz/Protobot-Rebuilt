using System.Collections.Generic;
using System.Linq;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Tools {
    // V2 (build 204, #43, a player's ask): the floor as a hard stop while building. View > Keep parts above the floor (off
    // at first, remembered): what's moved, turned, typed, placed or pasted can't go under the floor: its lowest point (the
    // mesh's, of everything moving together) stops on it. Dragged along an arrow it stops along that arrow; a turn that
    // would dip under lifts the parts just enough to rest on it. Parts already under it stay till they're moved. The floor is
    // the grid's plane, which is also the tiles' top of the field shown (Game/BuildField); a sample robot's field
    // (BuildField.Forced) goes under the robot instead, so nothing is held then. A part lined up with another one (a screw in
    // a hole, the Move tool, Flush, Swing) keeps its place: pulled off its hole it would only look fastened.
    // "Set on the floor" drops (or lifts) the robot, or what's selected, onto it.
    public static class FloorStop {
        private const string Key = "V2.KeepAboveFloor";
        public const float Height = 0f;
        // (meshes meet the floor a hair off after turns: not worth a move)
        private const float Slack = 1e-4f;

        public static bool On {
            get => PlayerPrefs.GetInt(Key, 0) == 1;
            set => PlayerPrefs.SetInt(Key, value ? 1 : 0);
        }

        /// <summary>Whether it holds parts now.</summary>
        public static bool Holds => On && Game.BuildField.Forced == null && !Motion.Sandbox.Running;

        // The parts' own meshes with where they are in the moving frame (its position and turn taken out).
        public class Load {
            private readonly List<(Vector3[] vertices, Bounds box, Matrix4x4 local, Transform at)> pieces = new();
            private Quaternion lastTurn;
            private float lastLow = float.NaN;
            public bool Empty => pieces.Count == 0;

            public Load(IEnumerable<GameObject> parts, Vector3 position, Quaternion rotation) {
                var frame = Matrix4x4.TRS(position, rotation, Vector3.one).inverse;
                var seen = new HashSet<MeshRenderer>();
                var read = new Dictionary<Mesh, Vector3[]>();
                foreach (var part in parts) {
                    if (part == null) continue;
                    foreach (var renderer in part.GetComponentsInChildren<MeshRenderer>()) {
                        if (!renderer.enabled || !seen.Add(renderer) || renderer.GetComponent<HoleCollider>() != null || renderer.GetComponent<HoleFace>() != null) continue;
                        if (!renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                        var mesh = filter.sharedMesh;
                        if (!read.TryGetValue(mesh, out var vertices)) read[mesh] = vertices = mesh.isReadable ? mesh.vertices : null;
                        pieces.Add((vertices, mesh.bounds, frame * renderer.transform.localToWorldMatrix, renderer.transform));
                    }
                }
            }

            public Load(Mesh mesh) {
                if (mesh != null) pieces.Add((mesh.isReadable ? mesh.vertices : null, mesh.bounds, Matrix4x4.identity, null));
            }

            /// <summary>How far under the frame's own point the lowest vertex is, turned this way (up is +).</summary>
            public float Low(Quaternion rotation) {
                if (!float.IsNaN(lastLow) && Quaternion.Angle(rotation, lastTurn) < 1e-4f) return lastLow;
                var turn = Matrix4x4.Rotate(rotation);
                lastTurn = rotation;
                return lastLow = Lowest(turn, false);
            }

            /// <summary>The lowest point of the parts as they stand now (on joints they don't move as one).</summary>
            public float LowNow() => Lowest(Matrix4x4.identity, true);

            private float Lowest(Matrix4x4 turn, bool now) {
                // The boxes first: only the pieces that could hold the lowest point have their vertices looked at.
                var order = pieces.Where(p => !now || p.at != null).Select(p => (piece: p, row: (now ? p.at.localToWorldMatrix : turn * p.local).GetRow(1))).Select(p => (p.piece, p.row, low: BoxLow(p.piece.box, p.row))).OrderBy(p => p.low).ToList();
                var best = float.MaxValue;
                foreach (var (piece, row, low) in order) {
                    if (low >= best) break;
                    if (piece.vertices == null) {
                        best = low;
                        continue;
                    }
                    foreach (var v in piece.vertices) {
                        var y = row.x * v.x + row.y * v.y + row.z * v.z + row.w;
                        if (y < best) best = y;
                    }
                }
                return best;
            }

            private static float BoxLow(Bounds box, Vector4 row) {
                var c = box.center;
                var e = box.extents;
                return row.x * c.x + row.y * c.y + row.z * c.z + row.w - Mathf.Abs(row.x) * e.x - Mathf.Abs(row.y) * e.y - Mathf.Abs(row.z) * e.z;
            }
        }

        /// <summary>Where the moving frame may go: <paramref name="to"/>, or as far as the floor lets it.
        /// <paramref name="along"/>: moved along the line between them, so it stops on the line; else it's lifted straight up.</summary>
        public static Vector3 Stop(Load load, Vector3 from, Vector3 to, Quaternion rotation, bool along) {
            if (load == null || load.Empty) return to;
            var low = load.Low(rotation);
            var under = Height - (to.y + low);
            if (under <= Slack) return to;
            var way = to - from;
            // (from above the floor, down the arrow: back along it to where it touches)
            if (along && way.y < -1e-5f && from.y + low >= Height - Slack) return from + way * Mathf.Clamp01((Height - low - from.y) / way.y);
            return to + Vector3.up * under;
        }

        // ------------------------------------------------------------------ Set on the floor

        /// <summary>The robot (or what's selected, with what it's fastened to) straight up or down until its lowest point is
        /// on the floor: one undo step. Shared builds send it as any other move.</summary>
        public static void SetOnFloor(bool selection) {
            if (Motion.Sandbox.Running || Game.SkillsGame.Active) {
                Interface.Interface.Say("Stop the simulation first", false);
                return;
            }
            if (Interface.HistoryView.IsOpen) {
                Interface.Interface.Say("Close the build history first", false);
                return;
            }
            List<GameObject> parts;
            if (selection) {
                var part = SelectTool.SelectedPart;
                if (part == null || part.IsDeleted()) {
                    Interface.Interface.Say("Select a part first", false);
                    return;
                }
                parts = MultiSelect.Picked(part) ?? part.GetMovingGroup(true) ?? new List<GameObject> { part };
            }
            else parts = PartsManager.FindLoadedObjects();
            parts = parts.Where(p => p != null && !p.IsDeleted()).Distinct().ToList();
            var load = new Load(parts, Vector3.zero, Quaternion.identity);
            if (parts.Count == 0 || load.Empty) {
                Interface.Interface.Say("There's nothing in the build yet", false);
                return;
            }
            var move = Height - load.Low(Quaternion.identity);
            if (Mathf.Abs(move) < Slack) {
                Interface.Interface.Say(selection ? "It's on the floor already" : "The robot is on the floor already", false);
                return;
            }
            if (parts.Any(Motion.Linkage.IsGrounded) && selection) {
                Interface.Interface.Say("Part of it is grounded (fixed in place): unground it to move it", false);
                return;
            }
            // (a part carried by another one moved with it already)
            var all = new HashSet<Transform>(parts.Select(p => p.transform));
            var tops = parts.Where(p => p.transform.parent == null || !p.GetComponentsInParent<Transform>(true).Skip(1).Any(all.Contains)).ToList();
            var before = parts.Select(o => (IElement)new ObjectElement(o)).ToList();
            foreach (var part in tops) part.transform.position += Vector3.up * move;
            Physics.SyncTransforms();
            StateSystem.AddElements(before);
            StateSystem.AddState(new State(parts.Select(o => (IElement)new ObjectElement(o)).ToList()));
            TransformGizmo.MarkDirty();
            Audio.Sounds.Play(Audio.Sounds.Release);
        }
    }
}
