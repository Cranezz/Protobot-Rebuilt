using System.Collections.Generic;
using System.Reflection;
using Protobot.Transformations;
using UnityEngine;

namespace Protobot {
    // V2 (Clawbot): a V5 Battery held over a V5 Battery Clip (from the parts list, pasted, or moved) goes into the clip,
    // centred between the clips in line with it that it reaches (Motion/BatteryClip). Its BatteryHold then links it to them.
    public class BatteryPlaceDisplacement : PlaceDisplacement {
        private MouseCast mouseCast;
        public override bool ModifyRotation => true;

        public static void AddTo(Placement placement, List<PlaceDisplacement> list) {
            var displacement = placement.gameObject.AddComponent<BatteryPlaceDisplacement>();
            foreach (var other in list)
                if (other is HolePlaceDisplacement hole)
                    displacement.mouseCast = typeof(HolePlaceDisplacement).GetField("mouseCast", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(hole) as MouseCast;
            list.Insert(0, displacement);
        }

        public override bool TryGetDisplacement(PlacementData placementData, out Displacement displacement) {
            displacement = null;
            if (mouseCast == null || mouseCast.gameObject == null) return false;
            GameObject self = null;
            Mesh mesh = null;
            if (placementData is PartPlacementData part && part.partGenerator != null) {
                if (!Motion.BatteryClip.IsBattery(part.partGenerator.GetId())) return false;
                try { mesh = part.partGenerator.GetMesh(); }
                catch { return false; }
            }
            else if (placementData.TryParse(out GameObjectPlacementData moving) && moving.GetGameObject() != null && moving.GetGameObject().TryGetComponent(out SavedObject saved)) {
                if (!Motion.BatteryClip.IsBattery(saved.id)) return false;
                self = moving.GetGameObject();
                mesh = self.GetComponent<MeshFilter>()?.sharedMesh;
            }
            if (mesh == null) return false;
            var target = mouseCast.gameObject.GetComponentInParent<SavedObject>();
            if (target == null || target.gameObject == self || !Motion.BatteryClip.IsClip(target.id)) return false;
            var turn = Placement.Instance != null ? Placement.Instance.FreeTurn : Quaternion.identity;
            var (position, rotation) = Motion.BatteryClip.Seat(target.gameObject, mesh, turn, self);
            displacement = new Displacement(position, rotation);
            return true;
        }
    }
}
