using System;
using System.Collections.Generic;
using System.Linq;
using Protobot.Builds;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Interface {
    // V2 (build 100): the build as it was at a step of its timeline, for the history playback and the build
    // instructions: stand-in copies of the parts (each renderer's mesh and materials under a root, no colliders or
    // scripts) posed as the timeline says, while the real parts' renderers are off; nothing in the build moves.
    // Steps: the timeline's entries for the parts still in the build, grouped by undo step (a part placed with its screws
    // and nuts is one step; from the file, by time; parts from before the timeline, one each).
    public sealed class StandIns : IDisposable {
        public readonly Dictionary<int, GameObject> roots = new();
        private readonly List<Renderer> hidden = new();
        private readonly Transform holder;

        /// <summary>The parts in the build now, by their lasting ids.</summary>
        public static Dictionary<int, GameObject> LiveParts() {
            var parts = new Dictionary<int, GameObject>();
            foreach (var saved in UnityEngine.Object.FindObjectsByType<SavedObject>(FindObjectsSortMode.None))
                if (saved.gameObject.activeInHierarchy && !saved.gameObject.IsDeleted()) parts[Timeline.IdOf(saved)] = saved.gameObject;
            return parts;
        }

        /// <summary>The timeline as steps (see above); `moves`: moves and changes are steps too (else only placings).</summary>
        public static List<List<Timeline.Entry>> Steps(Dictionary<int, GameObject> parts, bool moves = true) {
            var inForce = Timeline.Entries.Where(e => (e.step < 0 || e.step <= StateSystem.curIndex) && e.kind != Timeline.Kind.Delete && parts.ContainsKey(e.uid)
                                                      && (moves || e.kind == Timeline.Kind.Place)).ToList();
            // Parts from before the timeline (no recorded order): put in an order to build them (AssemblyOrder).
            // V2 (build 171): moves left out: a part is shown where it ended up (its last entry), not where it was first
            // dropped (a part placed and then dragged into place floated off the robot on every page).
            if (!moves) {
                var last = new Dictionary<int, Timeline.Entry>();
                foreach (var e in Timeline.Entries)
                    if ((e.step < 0 || e.step <= StateSystem.curIndex) && e.kind != Timeline.Kind.Delete && parts.ContainsKey(e.uid)) last[e.uid] = e;
                inForce = inForce.Select(e => last.TryGetValue(e.uid, out var end) && end != e
                    ? new Timeline.Entry { time = e.time, kind = e.kind, uid = e.uid, partId = e.partId, position = end.position, euler = end.euler,
                                           state = e.state, colors = e.colors, step = e.step, by = e.by }
                    : e).ToList();
            }
            var steps = AssemblyOrder.Steps(inForce.Where(e => e.time <= 0).ToList(), parts);
            foreach (var entry in inForce.Where(e => e.time > 0)) {
                var last = steps.Count > 0 ? steps[^1] : null;
                var together = last != null && entry.time > 0 && last[0].time > 0
                               && (entry.step >= 0 ? last[0].step == entry.step : last[0].step < 0 && last[0].time == entry.time);
                if (together) last.Add(entry);
                else steps.Add(new List<Timeline.Entry> { entry });
            }
            return steps;
        }

        /// <summary>Where each part is after the first `count` steps (missing: not placed yet).</summary>
        public static Dictionary<int, (Vector3 position, Quaternion rotation)> PosesAfter(List<List<Timeline.Entry>> steps, int count) {
            var poses = new Dictionary<int, (Vector3, Quaternion)>();
            for (var i = 0; i < count && i < steps.Count; i++)
                foreach (var e in steps[i]) poses[e.uid] = (e.position, Quaternion.Euler(e.euler));
            return poses;
        }

        public StandIns(Dictionary<int, GameObject> parts, Transform parent) {
            holder = new GameObject("Stand-ins").transform;
            holder.SetParent(parent, false);
            foreach (var (uid, part) in parts) {
                var root = new GameObject(part.name).transform;
                root.SetParent(holder, false);
                root.SetPositionAndRotation(part.transform.position, part.transform.rotation);
                foreach (var renderer in part.GetComponentsInChildren<Renderer>()) {
                    if (!renderer.enabled || renderer is not MeshRenderer || !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                    var copy = new GameObject(renderer.name);
                    copy.transform.SetParent(root, false);
                    copy.transform.localPosition = part.transform.InverseTransformPoint(renderer.transform.position);
                    copy.transform.localRotation = Quaternion.Inverse(part.transform.rotation) * renderer.transform.rotation;
                    var scale = renderer.transform.lossyScale;
                    var whole = part.transform.lossyScale;
                    copy.transform.localScale = new Vector3(scale.x / Mathf.Max(whole.x, 1e-6f), scale.y / Mathf.Max(whole.y, 1e-6f), scale.z / Mathf.Max(whole.z, 1e-6f));
                    copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    copy.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                    renderer.enabled = false;
                    hidden.Add(renderer);
                }
                roots[uid] = root.gameObject;
            }
        }

        /// <summary>Each stand-in where `poses` says, the others hidden.</summary>
        public void Pose(Dictionary<int, (Vector3 position, Quaternion rotation)> poses) {
            foreach (var (uid, root) in roots) {
                var placed = poses.TryGetValue(uid, out var pose);
                if (root.activeSelf != placed) root.SetActive(placed);
                if (placed) {
                    root.transform.SetPositionAndRotation(pose.position, pose.rotation);
                    root.transform.localScale = Vector3.one;
                }
            }
        }

        /// <summary>The box round the stand-ins shown.</summary>
        public Bounds? ShownBounds() {
            Bounds? box = null;
            foreach (var root in roots.Values)
                if (root.activeSelf)
                    foreach (var r in root.GetComponentsInChildren<Renderer>()) {
                        if (box == null) box = r.bounds;
                        else {
                            var b = box.Value;
                            b.Encapsulate(r.bounds);
                            box = b;
                        }
                    }
            return box;
        }

        public void Dispose() {
            foreach (var renderer in hidden) if (renderer != null) renderer.enabled = true;
            hidden.Clear();
            // V2 (build 171): hidden at once: Destroy waits for the frame's end, and a drawing or another tab rendered in
            // between showed these copies (exploded, or at an instructions page's step) on top of the real parts.
            if (holder != null) {
                holder.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(holder.gameObject);
            }
        }
    }
}
