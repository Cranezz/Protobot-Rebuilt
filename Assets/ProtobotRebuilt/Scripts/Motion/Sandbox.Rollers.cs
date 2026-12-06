using System.Collections.Generic;
using UnityEngine;

namespace Protobot.Motion {
    public partial class Sandbox {
        /// <summary>V2 (build 162): the band rollers the last run made (tests): bands made into colliders.</summary>
        public static int RollerBands { get; private set; }

        // V2 (build 162): rubber band rollers: each band's stretched span between its sprockets is a soft capsule on the
        // body of the first sprocket (the shaft turns it), touching game elements only, gripping like an intake flap.
        private void MakeRollers() {
            RollerBands = 0;
            foreach (var roller in BandRoller.All) {
                if (roller == null || !roller.gameObject.activeInHierarchy || roller.gameObject.IsDeleted() || roller.a == null || roller.b == null) continue;
                roller.Refresh(true);
                var plan = roller.Shape;
                if (plan == null || plan.spans.Count == 0) continue;
                if (!bodyOf.TryGetValue(roller.a, out var body) || body.rb == null) continue;
                var holder = new GameObject("Band roller") { layer = FlapLayer }.transform;
                holder.SetParent(body.rb.transform, false);
                var toBody = body.rb.transform.worldToLocalMatrix;
                var radius = Mathf.Max(0.05f, plan.kind.thick * 1.5f + 0.02f);
                foreach (var (from, to) in plan.spans) {
                    var p0 = toBody.MultiplyPoint3x4(from);
                    var p1 = toBody.MultiplyPoint3x4(to);
                    var along = p1 - p0;
                    if (along.magnitude < 0.05f) continue;
                    var piece = new GameObject("Band") { layer = FlapLayer };
                    piece.transform.SetParent(holder, false);
                    piece.transform.localPosition = (p0 + p1) / 2f;
                    piece.transform.localRotation = Quaternion.LookRotation(along.normalized);
                    var capsule = piece.AddComponent<CapsuleCollider>();
                    capsule.direction = 2;
                    capsule.radius = radius;
                    capsule.height = along.magnitude + 2f * radius;
                    capsule.contactOffset = 0.02f;
                    capsule.sharedMaterial = Material(0.9f);
                    FlexGrip.RegisterFlap(capsule);
                    RollerBands++;
                }
                body.rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            }
        }
    }
}
