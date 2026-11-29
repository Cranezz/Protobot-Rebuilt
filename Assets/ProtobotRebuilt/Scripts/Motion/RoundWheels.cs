using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 110): unpowered omni wheels (tracking wheels, idlers) in the simulation are 48-sided shapes on a
    // frictionless tread, spun each step to roll with the floor (Sandbox.Roll). The floor pushed on whichever flat they
    // stood on, square to it: up to 3.75° off vertical, and with no friction to answer it that sideways part moved the
    // robot; the robot moving spun the wheel onto its next flat, and a team's robot with two rigid tracking wheels turned
    // itself round ~5°/s standing still. A real wheel is round: the floor pushes straight up through its axle. Here the
    // floor contacts of those wheels (any contact within 10° of vertical) are made exactly vertical (PhysX contact
    // modification). Sandbox registers them after it knows which wheels a gear train drives; forgotten when it stops.
    public static class RoundWheels {
        private static readonly HashSet<int> Wheels = new();
        private static bool hooked;
        private static readonly float NearVertical = Mathf.Cos(10f * Mathf.Deg2Rad);

        public static int Count => Wheels.Count;

        public static void Register(Collider collider) {
            collider.hasModifiableContacts = true;
            Wheels.Add(collider.GetInstanceID());
            if (!hooked) {
                Physics.ContactModifyEvent += Modify;
                Physics.ContactModifyEventCCD += Modify;
                hooked = true;
            }
        }

        public static void Clear() {
            Wheels.Clear();
            if (hooked) {
                Physics.ContactModifyEvent -= Modify;
                Physics.ContactModifyEventCCD -= Modify;
                hooked = false;
            }
        }

        // Runs on the physics thread: only reads the set (filled before the simulation starts).
        private static void Modify(PhysicsScene scene, NativeArray<ModifiableContactPair> pairs) {
            for (var p = 0; p < pairs.Length; p++) {
                var pair = pairs[p];
                if (!Wheels.Contains(pair.colliderInstanceID) && !Wheels.Contains(pair.otherColliderInstanceID)) continue;
                var changed = false;
                for (var i = 0; i < pair.contactCount; i++) {
                    var n = pair.GetNormal(i);
                    if (Mathf.Abs(n.y) < NearVertical) continue;
                    pair.SetNormal(i, n.y > 0f ? Vector3.up : Vector3.down);
                    changed = true;
                }
                if (changed) pairs[p] = pair;
            }
        }
    }
}
