using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Protobot.Transformations;
using DG.Tweening;
using System;
using Protobot.StateSystems;

namespace Protobot {
    public class MovementManager : MonoBehaviour {
        [SerializeField] private ObjectLink objectLink;
        public GameObject MovingObj => objectLink.obj;

        private Pivot movementPivot;

        private Tween movementTween;

        private bool displaceContinous = false;

        public Action OnStartMoving;
        public Action OnFinishMoving;

        List<GameObject> movingObjs;

        // V2: joints and grounded parts (Motion.Linkage): what the pivot carries is the moved body only, the bodies on
        // joints to it follow, and a grounded part refuses to move (a part on a joint to one only turns about it).
        private Motion.Linkage.Plan plan;
        private bool refused;

        /// <summary>V2: how the next displacement was asked for (the Transform tool's arrows or rings).</summary>
        public Motion.Linkage.MoveKind NextKind { get; set; } = Motion.Linkage.MoveKind.Any;

        // V2 (build 204, #43): View > Keep parts above the floor (Tools/FloorStop): what moves stops on it.
        private Tools.FloorStop.Load floorLoad;
        private Vector3 floorFrom;
        private bool lifts;   // on joints not everything turns as one: lifted once all of it has followed
        /// <summary>V2: the next move stops at the floor even when it isn't a plain move or turn (placing on the grid).</summary>
        public bool NextStopsAtFloor { get; set; }
        /// <summary>V2: the next move is along one arrow: it stops on that line.</summary>
        public bool NextAlongLine { get; set; }

        private void StartFloor() {
            lifts = false;
            floorLoad = Tools.FloorStop.Holds && MovingObj != null ? new Tools.FloorStop.Load(movingObjs, MovingObj.transform.position, MovingObj.transform.rotation) : null;
            if (floorLoad != null) floorFrom = MovingObj.transform.position;
        }

        private Displacement AboveFloor(Displacement wanted, Motion.Linkage.MoveKind kind, bool line) {
            var turn = wanted.rotation != null ? wanted.rotation.Orientation : MovingObj.transform.rotation;
            if (plan != null && plan.constrained) return OnJointAboveFloor(wanted, kind);
            if (plan != null && kind != Motion.Linkage.MoveKind.Translate) {
                lifts = true;
                return wanted;
            }
            var to = wanted.translation.Position;
            var stop = Tools.FloorStop.Stop(floorLoad, floorFrom, to, turn, line);
            return stop == to ? wanted : new Displacement(stop, turn);
        }

        // On a joint to a grounded part it can't be lifted: it turns as far as the floor lets it.
        private Displacement OnJointAboveFloor(Displacement wanted, Motion.Linkage.MoveKind kind) {
            if (movementPivot.IsEmpty) FormPivot(PivotObjs());
            var pivot = movementPivot.transform;
            var (fromPosition, fromTurn) = (pivot.position, pivot.rotation);
            var floor = Mathf.Min(Tools.FloorStop.Height, floorLoad.LowNow()) - 1e-3f;
            var (to, toTurn) = (wanted.translation.Position, wanted.rotation.Orientation);
            Displacement At(float share) {
                var d = plan.Constrain(new Displacement(Vector3.Lerp(fromPosition, to, share), Quaternion.Slerp(fromTurn, toTurn, share)), kind);
                pivot.SetPositionAndRotation(d.translation.Position, d.rotation.Orientation);
                plan.Follow();
                return d;
            }
            var got = At(1f);
            if (floorLoad.LowNow() >= floor) return got;
            float low = 0f, high = 1f;
            for (var i = 0; i < 7; i++) {
                var middle = (low + high) / 2f;
                At(middle);
                if (floorLoad.LowNow() >= floor) low = middle;
                else high = middle;
            }
            return At(low);
        }

        private void FollowPlan() {
            plan.Follow();
            if (!lifts || floorLoad == null) return;
            var under = Tools.FloorStop.Height - floorLoad.LowNow();
            if (under <= 1e-4f) return;
            movementPivot.transform.position += Vector3.up * under;
            plan.Follow();
        }

        private bool StartPlan() {
            plan = Motion.Linkage.MakePlan(MovingObj, movingObjs);
            if (plan != null && plan.refusal != null) {
                Interface.Interface.Say(plan.refusal, false);
                Audio.Sounds.Play(Audio.Sounds.Error);
                plan = null;
                return false;
            }
            return true;
        }

        private List<GameObject> PivotObjs() => plan != null ? plan.PivotObjects(movingObjs) : movingObjs;

        private void LateUpdate() {
            if (plan != null && !movementPivot.IsEmpty)
                FollowPlan();
        }


        private void Start() { 
            OnStartMoving += () => {
                ObjectElement.AddObjectElements(GetMovingConnectedObjs());
            };

            OnFinishMoving += () => {
                StateSystem.AddEmptyState();
                // V2 (build 187): the parts the move started with (a rotate ring's angle box can stay open while
                // another part is clicked: the selection, and so GetMovingConnectedObjs, has moved on by then)
                var parts = movingObjs != null ? movingObjs.FindAll(o => o != null) : GetMovingConnectedObjs();
                ObjectElement.AddObjectElements(parts);
            };

            movementPivot = Pivot.Create("Movement Pivot");
        }

        private void Update() {
            if (!movementPivot.IsEmpty && movementTween != null && !movementTween.active && !displaceContinous) {
                // V2: empty the pivot first, so a part removed meanwhile (the saw swaps the cut part) can't make this
                // throw every frame
                if (plan != null) FollowPlan();  // V2
                movementPivot.SetEmpty();
                if (MovingObj != null)
                    OnFinishMoving?.Invoke();
                plan = null;  // V2
            }
        }

        public List<GameObject> GetMovingConnectedObjs() {
            // V2 (build 168): several parts picked with Shift+click: just those move
            // V2 (build 189): with the shafts that turn in the group and what is on them (GetMovingGroup)
            return Tools.MultiSelect.Picked(MovingObj) ?? MovingObj.GetMovingGroup(true) ?? new List<GameObject>(); // V2: none once the part is gone
        }

        public void FormPivot(List<GameObject> objs) {
            movementPivot.SetEmpty();
            movementPivot.transform.position = MovingObj.transform.position;
            movementPivot.transform.rotation = MovingObj.transform.rotation;
            
            movementPivot.AddObjects(objs);
        }

        /// <summary>V2 (build 187): ends a continuous move now (an open angle box closing), as one undo step.</summary>
        public void FinishNow() {
            displaceContinous = false;
            refused = false;
            if (movementPivot == null || movementPivot.IsEmpty) return;
            movementTween?.Kill(true);
            if (plan != null) FollowPlan();
            movementPivot.SetEmpty();
            if (MovingObj != null || movingObjs != null) OnFinishMoving?.Invoke();
            plan = null;
        }

        public void StopContinuous() {
            displaceContinous = false;
            refused = false;  // V2
        }

        /// <summary>
        /// Prepares movementmanager by setting up all pivots and actions for the displacements to be running every frame
        /// </summary>
        /// <param name="value"></param>
        public void StartContinuous() {
            displaceContinous = true;

            if (displaceContinous) {
                movingObjs = GetMovingConnectedObjs();
                // V2: a grounded part doesn't move at all.
                refused = !StartPlan();
                if (refused) return;
                StartFloor();

                FormPivot(PivotObjs());
                OnStartMoving?.Invoke();
            }
        }

        public void DisplaceTo(Displacement displacement, float duration = 0.25f) {
            var kind = NextKind;  // V2
            NextKind = Motion.Linkage.MoveKind.Any;
            var (stops, line) = (NextStopsAtFloor || kind != Motion.Linkage.MoveKind.Any, NextAlongLine);   // V2 (#43)
            NextStopsAtFloor = NextAlongLine = false;
            if (displaceContinous && refused) return;  // V2
            if (!displaceContinous) {
                movingObjs = GetMovingConnectedObjs();
                if (!StartPlan()) return;  // V2
                StartFloor();
                OnStartMoving?.Invoke();
            }

            // V2: on a joint to a grounded part, the move becomes the turn about the joint that gets closest (at once,
            // so the chain stays together).
            if (floorLoad != null && stops) displacement = AboveFloor(displacement, kind, line);   // V2 (#43)
            else if (plan != null && plan.constrained) displacement = plan.Constrain(displacement, kind);
            if (plan != null && plan.constrained) duration = 0f;

            if (!displaceContinous) {
                if (floorLoad == null || movementPivot.IsEmpty) FormPivot(PivotObjs());
            }
            else {
                // V2: while an arrow or ring is dragged the parts are where the mouse says at once (a new 0.25 s
                // tween every frame left them trailing behind the mouse).
                movementTween?.Kill();
                movementPivot.transform.position = displacement.translation.Position;
                if (displacement.rotation != null) movementPivot.transform.localRotation = displacement.rotation.Orientation;
                duration = 0f;
            }
            movementTween = displacement.Displace(movementPivot.gameObject, duration);
        }

        public void MoveTo(Vector3 position, bool alongLine = false) {
            NextAlongLine = alongLine;  // V2
            NextKind = Motion.Linkage.MoveKind.Translate;  // V2
            var displacement = new Displacement(position, MovingObj.transform.rotation);
            DisplaceTo(displacement);
        }

        public void RotateTo(Quaternion rotation) {
            NextKind = Motion.Linkage.MoveKind.Rotate;  // V2
            var displacement = new Displacement(MovingObj.transform.position, rotation);
            DisplaceTo(displacement);
        }
    }
}