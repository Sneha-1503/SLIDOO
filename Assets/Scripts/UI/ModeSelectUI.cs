using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	[ExecuteAlways]
	public class ModeSelectUI : MonoBehaviour
	{
		private struct RectState
		{
			public RectTransform rect;

			public Vector2 min;

			public Vector2 max;

			public Vector2 pivot;

			public Vector2 size;

			public Vector2 position;

			public Vector3 scale;

			public RectState(RectTransform r)
			{
				rect = r;
				min = r.anchorMin;
				max = r.anchorMax;
				pivot = r.pivot;
				size = r.sizeDelta;
				position = r.anchoredPosition;
				scale = r.localScale;
			}

			public void Restore()
			{
				if (!(rect == null))
				{
					rect.anchorMin = min;
					rect.anchorMax = max;
					rect.pivot = pivot;
					rect.sizeDelta = size;
					rect.anchoredPosition = position;
					rect.localScale = scale;
				}
			}
		}

		[SerializeField]
		private ModeButtonUI[] modeButtons;

		[SerializeField]
		private Button backButton;

		[Header("Layout control")]
		[Tooltip("Enable to arrange and resize the header/cards automatically. Disable to edit their RectTransforms manually in both Scene and Play mode.")]
		[SerializeField]
		private bool automaticLayout;

		[Tooltip("Fit the title and all mode cards on screen, without scrolling.")]
		[SerializeField]
		private bool fitAllCardsWithoutScroll = true;

		[SerializeField]
		[Range(0.6f, 0.9f)]
		private float tabletAspectThreshold = 0.65f;

		[Header("Tablet banner")]
		[SerializeField]
		[Range(0.76f, 0.9f)]
		private float tabletBannerHeight = 0.82f;

		[SerializeField]
		[Range(0.5f, 0.95f)]
		private float tabletBannerWidth = 0.8f;

		[SerializeField]
		[Range(0.06f, 0.16f)]
		private float tabletBannerMaxHeight = 0.12f;

		[SerializeField]
		[Range(1f, 1.5f)]
		private float tabletBannerSizeBoost = 1.25f;

		[SerializeField]
		[Range(0f, 0.05f)]
		private float tabletBannerRaise = 0.025f;

		private RectState[] phoneLayout;

		private bool tabletLayoutApplied;

		[Header("Responsive layout")]
		[SerializeField]
		[Range(0.1f, 0.4f)]
		private float topSpace = 0.22f;

		[SerializeField]
		[Range(0f, 0.15f)]
		private float bottomSpace = 0.04f;

		[SerializeField]
		[Range(0.5f, 1f)]
		private float widthFraction = 0.9f;

		[SerializeField]
		[Range(0f, 0.05f)]
		private float gapFraction = 0.012f;

		[SerializeField]
		private Vector2 cardReferenceSize = new Vector2(900f, 355f);

		[SerializeField]
		private Vector2 headerReferenceSize = new Vector2(1000f, 300f);

		[SerializeField]
		private RectTransform listViewport;

		[SerializeField]
		private RectTransform listContent;

		[SerializeField]
		private RectTransform titleImage;

		private void OnEnable()
		{
			ApplyLayout();
			if (Application.isPlaying)
			{
				RefreshButtons();
			}
		}

		private void LateUpdate()
		{
			ApplyLayout();
		}

		private void ApplyLayout()
		{
			if (modeButtons == null || modeButtons.Length == 0)
			{
				return;
			}
			if (phoneLayout == null)
			{
				List<RectTransform> list = new List<RectTransform>();
				if (listViewport != null)
				{
					list.Add(listViewport);
				}
				if (listContent != null)
				{
					list.Add(listContent);
				}
				if (titleImage != null)
				{
					list.Add(titleImage);
				}
				ModeButtonUI[] array = modeButtons;
				foreach (ModeButtonUI modeButtonUI in array)
				{
					if (modeButtonUI != null)
					{
						list.Add((RectTransform)modeButtonUI.transform);
					}
				}
				phoneLayout = list.ConvertAll((RectTransform r) => new RectState(r)).ToArray();
			}
			Rect rect = ((RectTransform)base.transform).rect;
			RectState[] array2;
			if (!fitAllCardsWithoutScroll || !(rect.height > 0f) || !(rect.width / rect.height >= tabletAspectThreshold))
			{
				if (tabletLayoutApplied)
				{
					array2 = phoneLayout;
					foreach (RectState rectState in array2)
					{
						rectState.Restore();
					}
				}
				tabletLayoutApplied = false;
				if (listViewport != null)
				{
					ScrollRect component = listViewport.GetComponent<ScrollRect>();
					if (component != null)
					{
						component.enabled = true;
					}
					RectMask2D component2 = listViewport.GetComponent<RectMask2D>();
					if (component2 != null)
					{
						component2.enabled = true;
					}
				}
				return;
			}
			tabletLayoutApplied = true;
			Vector2 anchorMin;
			if (listViewport == null)
			{
				titleImage = base.transform.Find("Header") as RectTransform;
				GameObject gameObject = new GameObject("ModeList", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
				gameObject.transform.SetParent(base.transform, worldPositionStays: false);
				listViewport = (RectTransform)gameObject.transform;
				gameObject.GetComponent<Image>().color = Color.clear;
				GameObject gameObject2 = new GameObject("Content", typeof(RectTransform));
				gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
				listContent = (RectTransform)gameObject2.transform;
				RectTransform rectTransform = listContent;
				anchorMin = (listContent.anchorMax = new Vector2(0.5f, 1f));
				rectTransform.anchorMin = anchorMin;
				listContent.pivot = new Vector2(0.5f, 1f);
				if (titleImage != null)
				{
					titleImage.SetParent(listContent, worldPositionStays: false);
				}
				ModeButtonUI[] array = modeButtons;
				foreach (ModeButtonUI modeButtonUI2 in array)
				{
					if (modeButtonUI2 != null)
					{
						modeButtonUI2.transform.SetParent(listContent, worldPositionStays: false);
					}
				}
				ScrollRect component3 = gameObject.GetComponent<ScrollRect>();
				component3.viewport = listViewport;
				component3.content = listContent;
				component3.horizontal = false;
				component3.scrollSensitivity = 45f;
				component3.movementType = ScrollRect.MovementType.Clamped;
			}
			listViewport.anchorMin = new Vector2(0f, bottomSpace);
			float num = tabletBannerHeight + tabletBannerRaise - tabletBannerMaxHeight * tabletBannerSizeBoost * 0.5f;
			listViewport.anchorMax = new Vector2(1f, Mathf.Min(1f - topSpace, num - 0.02f));
			RectTransform rectTransform2 = listViewport;
			anchorMin = (listViewport.offsetMax = Vector2.zero);
			rectTransform2.offsetMin = anchorMin;
			if (listContent == null)
			{
				listContent = listViewport.Find("Content") as RectTransform;
			}
			if (listContent == null)
			{
				return;
			}
			ScrollRect component4 = listViewport.GetComponent<ScrollRect>();
			if (component4 != null)
			{
				if (fitAllCardsWithoutScroll)
				{
					component4.StopMovement();
					component4.velocity = Vector2.zero;
				}
				component4.enabled = !fitAllCardsWithoutScroll;
			}
			RectMask2D component5 = listViewport.GetComponent<RectMask2D>();
			if (component5 != null)
			{
				component5.enabled = !fitAllCardsWithoutScroll;
			}
			array2 = phoneLayout;
			for (int i = 0; i < array2.Length; i++)
			{
				RectState rectState2 = array2[i];
				ModeButtonUI[] array = modeButtons;
				foreach (ModeButtonUI modeButtonUI3 in array)
				{
					if (modeButtonUI3 != null && rectState2.rect == modeButtonUI3.transform)
					{
						rectState2.Restore();
					}
				}
			}
			listContent.anchorMin = Vector2.zero;
			listContent.anchorMax = Vector2.one;
			RectTransform rectTransform3 = listContent;
			anchorMin = (listContent.offsetMax = Vector2.zero);
			rectTransform3.offsetMin = anchorMin;
			listContent.localScale = Vector3.one;
			if (titleImage != null)
			{
				Image component6 = titleImage.GetComponent<Image>();
				float num3 = ((component6 != null && component6.sprite != null) ? (component6.sprite.rect.width / component6.sprite.rect.height) : (headerReferenceSize.x / Mathf.Max(1f, headerReferenceSize.y)));
				float num4 = Mathf.Min(rect.width * Mathf.Min(0.94f, tabletBannerWidth * tabletBannerSizeBoost), rect.height * tabletBannerMaxHeight * tabletBannerSizeBoost * num3);
				titleImage.localScale = Vector3.one;
				titleImage.pivot = new Vector2(0.5f, 0.5f);
				titleImage.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, num4);
				titleImage.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, num4 / num3);
				titleImage.position = base.transform.TransformPoint(new Vector3(rect.center.x, rect.yMin + rect.height * (tabletBannerHeight + tabletBannerRaise), 0f));
				if (component6 != null)
				{
					component6.preserveAspect = true;
				}
			}
			Bounds[] array3 = new Bounds[modeButtons.Length];
			float num5 = 1f;
			float num6 = 1f;
			for (int num7 = 0; num7 < modeButtons.Length; num7++)
			{
				if (!(modeButtons[num7] == null))
				{
					RectTransform rectTransform4 = (RectTransform)modeButtons[num7].transform;
					array3[num7] = RectTransformUtility.CalculateRelativeRectTransformBounds(rectTransform4, rectTransform4);
					num5 = Mathf.Max(num5, array3[num7].size.x);
					num6 = Mathf.Max(num6, array3[num7].size.y);
				}
			}
			float num8 = Mathf.Max(num5, num6) * Mathf.Max(0.025f, gapFraction);
			int num9 = Mathf.CeilToInt((float)modeButtons.Length / 2f);
			float b = Mathf.Min(listContent.rect.width * Mathf.Min(0.98f, widthFraction * 1.08f) / (2f * num5 + num8), listContent.rect.height * 0.99f / ((float)num9 * num6 + (float)(num9 - 1) * num8));
			b = Mathf.Max(0.001f, b);
			float num10 = ((float)num9 * num6 + (float)(num9 - 1) * num8) * b;
			for (int num11 = 0; num11 < modeButtons.Length; num11++)
			{
				if (!(modeButtons[num11] == null))
				{
					RectTransform obj = (RectTransform)modeButtons[num11].transform;
					obj.localScale = Vector3.one * b;
					Vector3 vector2 = new Vector3(listContent.rect.center.x + ((float)(num11 % 2) - 0.5f) * (num5 + num8) * b, listContent.rect.center.y + num10 * 0.5f - ((float)(num11 / 2) * (num6 + num8) + num6 * 0.5f) * b, 0f);
					obj.position = listContent.TransformPoint(vector2 - array3[num11].center * b);
				}
			}
		}

		private static void Position(RectTransform rect, Vector2 size, float top)
		{
			Vector2 anchorMin = (rect.anchorMax = new Vector2(0.5f, 1f));
			rect.anchorMin = anchorMin;
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.sizeDelta = size;
			rect.anchoredPosition = new Vector2(0f, top - size.y * 0.5f);
		}

		private void Start()
		{
			if (Application.isPlaying)
			{
				backButton.onClick.AddListener(delegate
				{
					AudioManager.Instance.PlayButtonClick();
					UIManager.Instance.ShowScreen(UIScreen.MainMenu);
				});
			}
		}

		private void RefreshButtons()
		{
			if (!(SaveManager.Instance == null) && SaveManager.Instance.Data != null)
			{
				GameSaveData data = SaveManager.Instance.Data;
				for (int i = 0; i < 4; i++)
				{
					GameMode mode = (GameMode)i;
					ModeSave save = data.modes[i];
					modeButtons[i].Setup(mode, save);
				}
			}
		}
	}
}
