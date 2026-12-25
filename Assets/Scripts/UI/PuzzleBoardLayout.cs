using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	[ExecuteAlways]
	public class PuzzleBoardLayout : MonoBehaviour
	{
		[SerializeField]
		private RectTransform frame;

		[SerializeField]
		private RectTransform board;

		[SerializeField]
		private RectTransform boardBase;

		[SerializeField]
		[Range(0.5f, 0.95f)]
		private float boardFraction = 0.79f;

		[SerializeField]
		[Min(0f)]
		private float outerPadding = 12f;

		[SerializeField]
		private Vector2 boardOffset;

		[Header("Available screen area")]
		[SerializeField]
		[Range(0f, 0.4f)]
		private float topReservedFraction = 0.25f;

		[SerializeField]
		[Range(0f, 0.4f)]
		private float bottomReservedFraction = 0.12f;

		[SerializeField]
		[Range(0f, 0.15f)]
		private float sideMarginFraction = 0.025f;

		[Header("Gameplay HUD spacing")]
		[SerializeField]
		private bool reserveHudSpace = true;

		[SerializeField]
		[Range(0.28f, 0.4f)]
		private float hudTopReserve = 0.34f;

		[SerializeField]
		[Range(0.18f, 0.3f)]
		private float hudBottomReserve = 0.23f;

		[Header("Tablet layout")]
		[SerializeField]
		private bool expandBoardOnTablets = true;

		[SerializeField]
		[Range(0.6f, 0.9f)]
		private float tabletAspectThreshold = 0.65f;

		[SerializeField]
		[Range(0.2f, 0.34f)]
		private float tabletTopReserve = 0.265f;

		[SerializeField]
		[Range(0.8f, 0.91f)]
		private float tabletLevelHeight = 0.855f;

		[SerializeField]
		[Range(0.5f, 1f)]
		private float levelBannerScale = 0.85f;

		[SerializeField]
		[Range(0f, 0.04f)]
		private float levelBannerRaise = 0.018f;

		private void OnEnable()
		{
			layoutDirty = true;
			Refresh();
		}

		private Vector2 lastLayoutSize;
		private bool layoutDirty = true;

		private void OnValidate() => layoutDirty = true;

		private void LateUpdate()
		{
			if (!transform.parent) return;
			Vector2 size = ((RectTransform)transform.parent).rect.size;
			if (Application.isPlaying && !layoutDirty && size == lastLayoutSize) return;
			lastLayoutSize = size;
			layoutDirty = false;
			Refresh();
		}

		public void Refresh()
		{
			if (frame == null)
			{
				frame = base.transform.Find("BoardFrame") as RectTransform;
			}
			if (board == null)
			{
				board = base.transform.Find("BoardContainer") as RectTransform;
			}
			if (frame == null || board == null)
			{
				return;
			}
			if (boardBase == null)
			{
				boardBase = base.transform.Find("base") as RectTransform;
			}
			if (boardBase != null)
			{
				if (boardBase.parent == board.parent && boardBase.GetSiblingIndex() > board.GetSiblingIndex())
				{
					boardBase.SetSiblingIndex(board.GetSiblingIndex());
				}
				Graphic component = boardBase.GetComponent<Graphic>();
				if (component != null)
				{
					component.raycastTarget = false;
				}
			}
			RectTransform obj = (RectTransform)base.transform;
			float num = (reserveHudSpace ? Mathf.Max(bottomReservedFraction, hudBottomReserve) : bottomReservedFraction);
			float num2 = (reserveHudSpace ? Mathf.Max(topReservedFraction, hudTopReserve) : topReservedFraction);
			RectTransform rectTransform = base.transform.parent as RectTransform;
			bool flag = expandBoardOnTablets && rectTransform != null && rectTransform.rect.height > 0f && rectTransform.rect.width / rectTransform.rect.height >= tabletAspectThreshold;
			if (flag && reserveHudSpace)
			{
				num2 = Mathf.Max(topReservedFraction, tabletTopReserve);
			}
			obj.anchorMin = new Vector2(sideMarginFraction, num);
			obj.anchorMax = new Vector2(1f - sideMarginFraction, 1f - num2);
			obj.offsetMin = Vector2.zero;
			obj.offsetMax = Vector2.zero;
			Rect rect = obj.rect;
			float num3 = Mathf.Max(0f, Mathf.Min(rect.width, rect.height) - outerPadding * 2f);
			SetSquare(frame, num3, Vector2.zero);
			SetSquare(board, num3 * boardFraction, boardOffset * num3);
			Image component2 = frame.GetComponent<Image>();
			if (component2 != null)
			{
				component2.preserveAspect = true;
			}
			if (reserveHudSpace)
			{
				LayoutHud(num2, num, flag);
			}
		}

		private void LayoutHud(float top, float bottom, bool tablet)
		{
			RectTransform rectTransform = base.transform.parent as RectTransform;
			if (rectTransform == null)
			{
				return;
			}
			RectTransform[] componentsInChildren = rectTransform.GetComponentsInChildren<RectTransform>(includeInactive: true);
			foreach (RectTransform rectTransform2 in componentsInChildren)
			{
				bool flag = false;
				float num;
				float num2;
				if (rectTransform2.name == "level_no")
				{
					num = (tablet ? tabletLevelHeight : (1f - top + 0.045f)) + levelBannerRaise;
					num2 = 0.06f;
					rectTransform2.localScale = Vector3.one * levelBannerScale;
				}
				else if (rectTransform2.name == "ChallengeStatus")
				{
					num = bottom - 0.035f;
					num2 = 0.055f;
					flag = true;
				}
				else
				{
					if (!(rectTransform2.name == "PowerupStatus"))
					{
						continue;
					}
					num = bottom - 0.095f;
					num2 = 0.05f;
					flag = true;
				}
				rectTransform2.position = rectTransform.TransformPoint(new Vector3(rectTransform.rect.center.x, rectTransform.rect.yMin + rectTransform.rect.height * num, 0f));
				if (flag)
				{
					rectTransform2.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rectTransform.rect.width * 0.86f);
					rectTransform2.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rectTransform.rect.height * num2);
					TMP_Text component = rectTransform2.GetComponent<TMP_Text>();
					if (!(component == null))
					{
						component.alignment = TextAlignmentOptions.Center;
						component.textWrappingMode = TextWrappingModes.Normal;
						component.enableAutoSizing = true;
						component.fontSizeMin = 16f;
						component.fontSizeMax = 30f;
						component.overflowMode = TextOverflowModes.Ellipsis;
						component.raycastTarget = false;
					}
				}
			}
		}

		private static void SetSquare(RectTransform rect, float size, Vector2 offset)
		{
			Vector2 anchorMin = (rect.anchorMax = new Vector2(0.5f, 0.5f));
			rect.anchorMin = anchorMin;
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.sizeDelta = new Vector2(size, size);
			rect.anchoredPosition = offset;
		}
	}
}
