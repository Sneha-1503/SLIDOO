using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Slidoo
{
	[RequireComponent(typeof(Button))]
	public class ButtonPressFeedback : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler, IPointerExitHandler
	{
		[SerializeField]
		[Range(0.8f, 1f)]
		private float pressedScale = 0.94f;

		[SerializeField]
		[Min(0.01f)]
		private float responseTime = 0.055f;

		private Vector3 originalScale;

		private Vector3 velocity;

		private bool pressed;

		private Button button;

		private bool attentionPulse;

		private float pulseAmount;

		private float pulseInterval;

		private float pulseElapsed;

		public void SetAttentionPulse(bool enabled, float amount, float interval)
		{
			attentionPulse = enabled;
			pulseAmount = Mathf.Clamp(amount, 0f, 0.15f);
			pulseInterval = Mathf.Max(1.2f, interval);
			pulseElapsed = 0f;
		}

		private void OnEnable()
		{
			originalScale = base.transform.localScale;
			button = GetComponent<Button>();
			pressed = false;
			pulseElapsed = 0f;
		}

		private void Update()
		{
			pulseElapsed += Time.unscaledDeltaTime;
			float num = 1f;
			if (attentionPulse && button.IsInteractable() && pulseElapsed > 0.7f)
			{
				float num2 = (pulseElapsed - 0.7f) % pulseInterval;
				if (num2 < 1f)
				{
					num += pulseAmount * Mathf.Pow(Mathf.Sin(num2 * MathF.PI), 2f);
				}
			}
			Vector3 target = originalScale * (pressed ? pressedScale : num);
			base.transform.localScale = Vector3.SmoothDamp(base.transform.localScale, target, ref velocity, responseTime, float.PositiveInfinity, Time.unscaledDeltaTime);
		}

		public void OnPointerDown(PointerEventData e)
		{
			if (e.button == PointerEventData.InputButton.Left && button.IsInteractable())
			{
				pressed = true;
			}
		}

		public void OnPointerUp(PointerEventData e)
		{
			pressed = false;
		}

		public void OnPointerExit(PointerEventData e)
		{
			pressed = false;
		}

		private void OnDisable()
		{
			base.transform.localScale = originalScale;
			velocity = Vector3.zero;
			pressed = false;
		}
	}
}
