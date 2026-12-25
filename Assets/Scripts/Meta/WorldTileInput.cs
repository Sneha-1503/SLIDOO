using UnityEngine;
using UnityEngine.EventSystems;

namespace Slidoo
{
    public sealed class WorldTileInput : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public WorldMetaUI owner;
        public int tile;
        public bool capstone;
        Vector2 start, origin;
        RectTransform rect;
        bool dragging;
        public void OnBeginDrag(PointerEventData e)
        {
            if (owner == null || !owner.CanDrag(tile, capstone)) return;
            start = e.position; rect = (RectTransform)transform; origin = rect.anchoredPosition; dragging = true;
        }
        public void OnDrag(PointerEventData e)
        {
            if (!dragging || !capstone) return;
            Vector2 a, b;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rect.parent, start, e.pressEventCamera, out a);
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rect.parent, e.position, e.pressEventCamera, out b);
            rect.anchoredPosition = origin + b - a;
        }
        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragging = false; rect.anchoredPosition = origin;
            if (owner != null) owner.DragEnd(tile, capstone, start, e.position, e.pressEventCamera);
        }
        void OnDisable() { if (dragging && rect != null) rect.anchoredPosition = origin; dragging = false; }
    }
}
