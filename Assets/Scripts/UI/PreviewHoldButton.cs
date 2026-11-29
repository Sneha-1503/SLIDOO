using UnityEngine;
using UnityEngine.EventSystems;

namespace Slidoo
{
    public class PreviewHoldButton : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public event System.Action OnHoldStart;
        public event System.Action OnHoldEnd;

        private int? heldPointer;
        public void OnPointerDown(PointerEventData e)
        {
            if (heldPointer.HasValue || e.button != PointerEventData.InputButton.Left) return;
            heldPointer = e.pointerId;
            OnHoldStart?.Invoke();
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (heldPointer != e.pointerId) return;
            Release();
        }
        public void OnPointerExit(PointerEventData e)
        {
            if (heldPointer == e.pointerId) Release();
        }
        private void OnDisable() => Release();
        private void Release()
        {
            if (!heldPointer.HasValue) return;
            heldPointer = null;
            OnHoldEnd?.Invoke();
        }

    }
}
