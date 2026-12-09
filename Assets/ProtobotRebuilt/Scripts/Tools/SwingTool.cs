using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Tools {
    /// <summary>
    /// V2 (build 173, a player's ask: drive funnels on 3-4-5 hole triangles): a part screwed on at one hole swings about
    /// that screw until another of its holes lands on a hole you click (right-click a part > Swing onto a hole). The
    /// part's hole whose distance from the screw matches the clicked hole's is used, so it lines up exactly; when none
    /// does, it swings the nearest one toward it and a red line shows how far off it is. One undo step.
    /// The pivot is found by itself (the one screw holding the part to something else), else you click it first.
    /// </summary>
    public class SwingTool : MonoBehaviour {
        public static SwingTool Instance { get; private set; }

        /// <summary>How close the part's hole has to come to the clicked one to count as lined up (inches).</summary>
        public const float Fits = 0.02f;

        private GameObject part;
        private List<GameObject> moving;
        private HoleCollider pivot;
        private bool blocked;

        // After a swing that couldn't line up: the line from where the hole went to where it was meant to go.
        private Vector3 missFrom, missTo;
        private float missUntil;

        public static void Begin(GameObject part) {
            if (part == null) return;
            if (Instance != null) Instance.End();
            if (!PartDrilling.Holes(part).Any()) {
                Interface.Interface.Say("This part has no holes to swing onto a hole", false);
                return;
            }
            Instance = new GameObject("Swing Tool").AddComponent<SwingTool>();
            Instance.part = part;
            Instance.moving = MultiSelect.Active ? MultiSelect.Picked(part) : new List<GameObject> { part };
            if (!Instance.moving.Contains(part)) Instance.moving.Add(part);
            Instance.pivot = FindPivot(part, Instance.moving);
            Motion.ToolBlock.Push();
            Instance.blocked = true;
        }

        public void End() {
            if (blocked) Motion.ToolBlock.Pop();
            blocked = false;
            if (Instance == this) Instance = null;
            Destroy(gameObject);
        }

        private void OnDestroy() {
            if (blocked) Motion.ToolBlock.Pop();
            if (Instance == this) Instance = null;
        }

        /// <summary>The one hole of the part with a screw (or shaft) that also goes through something that isn't moving.
        /// Null when there's none or several (then the player clicks it).</summary>
        public static HoleCollider FindPivot(GameObject part, List<GameObject> moving) {
            var found = new List<HoleCollider>();
            foreach (var hole in PartDrilling.Holes(part)) {
                if (hole.detectors == null) continue;
                foreach (var detector in hole.detectors) {
                    if (detector == null) continue;
                    if (detector.holes.Any(h => h != null && h.transform.parent != null && !moving.Contains(h.transform.parent.gameObject))) {
                        // holes on one line count once
                        if (!found.Any(f => Mathf.Abs(Vector3.Dot(f.transform.forward, hole.transform.forward)) > 0.99f
                                            && Vector3.Cross(f.transform.forward, hole.transform.position - f.transform.position).magnitude < 0.05f))
                            found.Add(hole);
                        break;
                    }
                }
            }
            return found.Count == 1 ? found[0] : null;
        }

        /// <summary>What a swing onto <paramref name="target"/> does: the part's hole that lands on it, the turn about
        /// the pivot's axis (degrees), and how far off it ends up (0 = lined up).</summary>
        public struct Plan {
            public bool ok;
            public string problem;
            public HoleCollider hole;
            public float angle, miss;
            public Vector3 axisPoint, axis, landsAt;
        }

        public static Plan PlanFor(GameObject part, HoleCollider pivot, HoleCollider target) {
            var plan = new Plan();
            var p = pivot.transform.position;
            var a = pivot.transform.forward.normalized;
            plan.axisPoint = p;
            plan.axis = a;
            if (Mathf.Abs(Vector3.Dot(target.transform.forward, a)) < Mathf.Cos(10f * Mathf.Deg2Rad)) {
                plan.problem = "That hole faces another way: pick one facing the same way as the screw";
                return plan;
            }
            var t = target.transform.position - p;
            var tRadial = t - a * Vector3.Dot(t, a);
            if (tRadial.magnitude < 0.05f) {
                plan.problem = "That hole is on the screw's own line";
                return plan;
            }
            var best = float.MaxValue;
            foreach (var hole in PartDrilling.Holes(part)) {
                if (hole == pivot || !hole.gameObject.activeInHierarchy) continue;
                if (Mathf.Abs(Vector3.Dot(hole.transform.forward, a)) < 0.99f) continue;   // not across the same way
                var h = hole.transform.position - p;
                var hRadial = h - a * Vector3.Dot(h, a);
                if (hRadial.magnitude < 0.05f) continue;                                    // on the pivot's line
                var off = Mathf.Abs(hRadial.magnitude - tRadial.magnitude);
                var angle = Vector3.SignedAngle(hRadial, tRadial, a);
                var score = off + Mathf.Abs(angle) * 0.0001f;                               // the smaller turn when two fit
                if (score >= best) continue;
                best = score;
                plan.ok = true;
                plan.hole = hole;
                plan.angle = angle;
                plan.miss = off;
                plan.landsAt = p + Quaternion.AngleAxis(angle, a) * h;
            }
            if (!plan.ok) plan.problem = "This part has no other hole across the same way as its screw";
            return plan;
        }

        private void Update() {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (part == null) { End(); return; }

            Overlay.Begin();
            if (Time.time < missUntil) {
                Overlay.Line(missFrom, missTo, Theme.Danger, 2.5f);
                if (Overlay.ToScreen(missTo, out var at))
                    Overlay.Text(at + new Vector2(10f, -10f), Inch.Format(Vector3.Distance(missFrom, missTo)) + " off", Theme.Danger);
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame || MouseInput.RightButton.wasPressedThisFrame) {
                End();
                return;
            }

            var hole = HoleUnderMouse(pivot == null ? null : moving);
            if (pivot == null) {
                Overlay.MouseText("Click the hole it turns on (where it's screwed on)", Color.white);
                if (hole != null && hole.transform.parent == part.transform && Overlay.ToScreen(hole.transform.position, out var ringAt))
                    Overlay.Ring(ringAt, 10f, Theme.Accent, 2f);
                if (MouseInput.LeftButton.wasPressedThisFrame && !MouseInput.overUI) {
                    if (hole != null && hole.transform.parent == part.transform) pivot = hole;
                    else Interface.Interface.Say("Click a hole of the " + PartLabels.Short(part) + ": the one it turns on", false);
                }
                return;
            }

            if (Overlay.ToScreen(pivot.transform.position, out var pivotAt)) Overlay.Ring(pivotAt, 8f, Theme.Accent, 2f);
            if (hole == null || moving.Contains(hole.transform.parent != null ? hole.transform.parent.gameObject : null)) {
                if (Time.time >= missUntil) Overlay.MouseText("Click the hole it should swing onto (Esc: stop)", Color.white);
                return;
            }
            var plan = PlanFor(part, pivot, hole);
            if (!plan.ok) {
                Overlay.MouseText(plan.problem, Theme.Warning);
                if (MouseInput.LeftButton.wasPressedThisFrame && !MouseInput.overUI) Interface.Interface.Say(plan.problem, false);
                return;
            }
            var fits = plan.miss <= Fits;
            var color = fits ? Theme.Success : Theme.Warning;
            Overlay.Line(plan.hole.transform.position, plan.landsAt, new Color(color.r, color.g, color.b, 0.5f), 1.5f);
            Overlay.Line(plan.landsAt, hole.transform.position, color, 2f);
            if (Overlay.ToScreen(hole.transform.position, out var targetAt)) Overlay.Ring(targetAt, 10f, color, 2f);
            Overlay.MouseText(fits ? "Swings " + Mathf.Abs(plan.angle).ToString("0.#") + "° and lines up"
                                   : "No hole lines up: the nearest is " + Inch.Format(plan.miss) + " off (click to swing it there anyway)", color);
            if (MouseInput.LeftButton.wasPressedThisFrame && !MouseInput.overUI) {
                Apply(plan);
                if (!fits) {
                    missFrom = plan.landsAt;
                    missTo = hole.transform.position;
                    missUntil = Time.time + 4f;
                    Interface.Interface.Say("No hole of the " + PartLabels.Short(part) + " reaches it: the nearest is " + Inch.Format(plan.miss) + " off", false);
                    // stay a moment to show the red line, then stop
                    StartCoroutine(EndLater(4f));
                } else End();
            }
        }

        private System.Collections.IEnumerator EndLater(float seconds) {
            var until = Time.time + seconds;
            enabledClicks = false;
            while (Time.time < until) yield return null;
            End();
        }

        private bool enabledClicks = true;

        /// <summary>Swings the moving parts about the pivot's axis, as one undo step.</summary>
        public void Apply(Plan plan) {
            if (!enabledClicks) return;
            var turn = Quaternion.AngleAxis(plan.angle, plan.axis);
            var before = moving.Where(o => o != null).Select(o => (IElement)new ObjectElement(o)).ToList();
            foreach (var o in moving) {
                if (o == null) continue;
                var t = o.transform;
                t.SetPositionAndRotation(plan.axisPoint + turn * (t.position - plan.axisPoint), turn * t.rotation);
            }
            Physics.SyncTransforms();
            StateSystem.AddElements(before);
            StateSystem.AddState(new State(moving.Where(o => o != null).Select(o => (IElement)new ObjectElement(o)).ToList()));
        }

        private static HoleCollider HoleUnderMouse(List<GameObject> skip) {
            var camera = Camera.main;
            if (camera == null || !MouseInput.withinScreen || MouseInput.overUI) return null;
            var hits = Physics.RaycastAll(camera.ScreenPointToRay(MouseInput.Position), Mathf.Infinity,
                                          1 << HoleCollider.HOLE_COLLISIONS_LAYER, QueryTriggerInteraction.Collide);
            HoleCollider best = null;
            var bestDistance = float.MaxValue;
            foreach (var hit in hits) {
                var hole = hit.collider.GetComponent<HoleCollider>();
                if (hole == null || hit.distance >= bestDistance) continue;
                if (skip != null && hole.transform.parent != null && skip.Contains(hole.transform.parent.gameObject)) continue;
                best = hole;
                bestDistance = hit.distance;
            }
            return best;
        }
    }
}
