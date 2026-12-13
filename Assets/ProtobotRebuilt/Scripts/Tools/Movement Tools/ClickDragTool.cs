using UnityEngine;
using UnityEngine.EventSystems;

namespace Protobot.Tools {
    public abstract class ClickDragTool : MonoBehaviour, IEndDragHandler, IDragHandler, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler {
        // V2: an arrow or ring follows the mouse from the first pixel (the event system waited for a 10 px drag, then
        // the part jumped the whole way at once).
        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public MovementManager movementManager;
        public GameObject refObj => movementManager.MovingObj;

        /// <summary>V2 (build 187): true while the tool keeps the move going between presses (a rotate ring whose
        /// angle box is still open after the mouse let go): the next press carries on instead of starting a new one.</summary>
        protected virtual bool KeepsMove => false;

        public abstract void OnPointerDown();
        public void OnPointerDown(PointerEventData eventData) {
            RotateRing.CloseOpen(this);   // V2 (build 187): another ring's open angle box is done
            var carryOn = KeepsMove;
            OnPointerDown();
            if (!carryOn) movementManager.StartContinuous();
        }

        public abstract void OnDrag();
        public void OnDrag(PointerEventData eventData) => OnDrag();

        public abstract void OnEndDrag();
        public void OnEndDrag(PointerEventData eventData) => OnEndDrag();

        public abstract void OnPointerUp();
        public void OnPointerUp(PointerEventData eventData) {
            OnPointerUp();
            if (!KeepsMove) movementManager.StopContinuous();   // V2 (build 187)
        }
    }
}