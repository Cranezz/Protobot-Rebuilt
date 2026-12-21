using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Protobot.Motion {
    // V2 (build 195, issue #35): a robot's own bars slide past each other without friction in the simulation. A lift's arm
    // folds down flush along its tower with no gap modelled between them; the few hundredths of an inch the solver's
    // joints give pressed the two together, and with friction that locked the lift at the bottom with its motors
    // stalled. Real bars have a little play and rub lightly. The floor, the field, game pieces and other robots keep their
    // friction (PhysX contact modification, as FlexGrip and RoundWheels do); wheels aren't registered.
    public static class SlickParts {
        private static readonly Dictionary<int, int> Parts = new();   // collider -> its robot
        private static bool hooked;

        public static int Count => Parts.Count;

        public static void Register(Collider collider, int robot) {
            collider.hasModifiableContacts = true;
            Parts[collider.GetInstanceID()] = robot;
            if (hooked) return;
            Physics.ContactModifyEvent += Modify;
            Physics.ContactModifyEventCCD += Modify;
            hooked = true;
        }

        public static void Clear() {
            Parts.Clear();
            if (!hooked) return;
            Physics.ContactModifyEvent -= Modify;
            Physics.ContactModifyEventCCD -= Modify;
            hooked = false;
        }

        // Runs on the physics thread: only reads the table (filled before the simulation starts).
        private static void Modify(PhysicsScene scene, NativeArray<ModifiableContactPair> pairs) {
            for (var p = 0; p < pairs.Length; p++) {
                var pair = pairs[p];
                if (!Parts.TryGetValue(pair.colliderInstanceID, out var a) || !Parts.TryGetValue(pair.otherColliderInstanceID, out var b) || a != b) continue;
                for (var i = 0; i < pair.contactCount; i++) {
                    pair.SetStaticFriction(i, 0f);
                    pair.SetDynamicFriction(i, 0f);
                }
                pairs[p] = pair;
            }
        }
    }
}
