using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Slidoo
{
	public class PreviewHoldButton : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler, IPointerExitHandler
	{
		private int? heldPointer;

		public event Action OnHoldStart;

		public event Action OnHoldEnd;

		public void OnPointerDown(PointerEventData e)
		{
			if (!heldPointer.HasValue && e.button == PointerEventData.InputButton.Left)
			{
				heldPointer = e.pointerId;
				this.OnHoldStart?.Invoke();
			}
		}

		public void OnPointerUp(PointerEventData e)
		{
			if (heldPointer == e.pointerId)
			{
				Release();
			}
		}

		public void OnPointerExit(PointerEventData e)
		{
			if (heldPointer == e.pointerId)
			{
				Release();
			}
		}

		private void OnDisable()
		{
			Release();
		}

		private void Release()
		{
			if (heldPointer.HasValue)
			{
				heldPointer = null;
				this.OnHoldEnd?.Invoke();
			}
		}
	}
}
