using UnityEngine;

namespace Slidoo
{
	[ExecuteAlways]
	[RequireComponent(typeof(RectTransform))]
	public class SafeAreaHudAnchor : MonoBehaviour
	{
		[SerializeField]
		private Vector2 position = new Vector2(0f, 1f);

		[SerializeField]
		private Vector2 pivot = new Vector2(0f, 1f);

		[SerializeField]
		private Vector2 inset = new Vector2(24f, -24f);

		[SerializeField]
		private Vector2 referenceSize = new Vector2(307f, 92f);

		[SerializeField]
		[Range(0.01f, 1f)]
		private float widthFraction = 0.28f;

		[SerializeField]
		[Range(0.01f, 1f)]
		private float heightFraction = 0.07f;

		[SerializeField]
		private bool applyLayout = true;

		[Tooltip("For top-aligned HUDs, opt in to the device safe area. Leave off to match the parent layout in Edit and Play Mode.")]
		[SerializeField] private bool respectTopSafeArea;

		private void OnEnable()
		{
			Refresh();
		}

		private void LateUpdate()
		{
			Refresh();
		}

		public void Refresh()
		{
			if (!applyLayout)
			{
				return;
			}
			RectTransform rectTransform = (RectTransform)base.transform;
			RectTransform rectTransform2 = rectTransform.parent as RectTransform;
			Canvas componentInParent = GetComponentInParent<Canvas>();
			if (rectTransform2 == null || componentInParent == null || referenceSize.x <= 0f || referenceSize.y <= 0f)
			{
				return;
			}
			Camera cam = ((componentInParent.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : componentInParent.rootCanvas.worldCamera);
			Rect rect = rectTransform2.rect;
			Vector2 localPoint = rect.min;
			Vector2 localPoint2 = rect.max;
			bool topAligned = Mathf.Approximately(position.y, 1f) && Mathf.Approximately(pivot.y, 1f);
			if (Application.isPlaying && (!topAligned || respectTopSafeArea))
			{
				Rect safeArea = Screen.safeArea;
				if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform2, safeArea.min, cam, out localPoint) || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform2, safeArea.max, cam, out localPoint2))
				{
					return;
				}
				localPoint = Vector2.Max(localPoint, rect.min);
				localPoint2 = Vector2.Min(localPoint2, rect.max);
			}
			Vector2 a = localPoint2 - localPoint;
			if (!(a.x <= 0f) && !(a.y <= 0f))
			{
				float num = Mathf.Min(a.x * widthFraction / referenceSize.x, a.y * heightFraction / referenceSize.y);
				Vector2 sizeDelta = referenceSize * num;
				Vector2 vector = localPoint + Vector2.Scale(a, position) + inset;
				vector.x = Mathf.Clamp(vector.x, localPoint.x + sizeDelta.x * pivot.x, localPoint2.x - sizeDelta.x * (1f - pivot.x));
				vector.y = Mathf.Clamp(vector.y, localPoint.y + sizeDelta.y * pivot.y, localPoint2.y - sizeDelta.y * (1f - pivot.y));
				Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 0.5f));
				rectTransform.anchorMin = anchorMin;
				rectTransform.pivot = pivot;
				rectTransform.sizeDelta = sizeDelta;
				rectTransform.localScale = Vector3.one;
				rectTransform.anchoredPosition = vector - rect.center;
			}
		}
	}
}
