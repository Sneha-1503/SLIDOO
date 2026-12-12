using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class ControlSettingsPopupUI : MonoBehaviour
	{
		[SerializeField]
		private Button swipeButton;

		[SerializeField]
		private Button tapButton;

		[SerializeField]
		private Button dragButton;

		[SerializeField]
		private Button closeButton;

		[Header("Editable control indicators")]
		[SerializeField]
		private Image[] indicatorCircles = new Image[3];

		[SerializeField]
		private GameObject[] indicatorTicks = new GameObject[3];

		[SerializeField]
		private Sprite circleSprite;

		[SerializeField]
		private Sprite selectedCheckSprite;

		[SerializeField]
		private Color selectedColor = new Color(0.2f, 0.7f, 0.2f, 1f);

		[SerializeField]
		private Color unselectedColor = new Color(0.38f, 0.17f, 0.07f, 1f);

		[SerializeField]
		private Color tickColor = Color.white;

		private void Awake()
		{
			EnsureIndicators();
		}

		public void EnsureIndicators()
		{
			Button[] array = new Button[3] { swipeButton, tapButton, dragButton };
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i] == null)
				{
					continue;
				}
				if (indicatorCircles[i] == null)
				{
					Transform transform = array[i].transform.Find("SelectionTick");
					if (transform != null)
					{
						indicatorCircles[i] = transform.GetComponent<Image>();
					}
					else
					{
						GameObject gameObject = new GameObject("SelectionTick", typeof(RectTransform), typeof(Image));
						gameObject.transform.SetParent(array[i].transform, worldPositionStays: false);
						RectTransform obj = (RectTransform)gameObject.transform;
						Vector2 anchorMin = (obj.anchorMax = new Vector2(1f, 0.5f));
						obj.anchorMin = anchorMin;
						obj.sizeDelta = new Vector2(46f, 46f);
						obj.anchoredPosition = new Vector2(-35f, 0f);
						indicatorCircles[i] = gameObject.GetComponent<Image>();
					}
				}
				if (indicatorTicks[i] == null)
				{
					Transform transform2 = indicatorCircles[i].transform.Find("Mark");
					if (transform2 != null)
					{
						indicatorTicks[i] = transform2.gameObject;
						continue;
					}
					GameObject gameObject2 = new GameObject("Mark", typeof(RectTransform));
					RectTransform obj2 = (RectTransform)gameObject2.transform;
					obj2.SetParent(indicatorCircles[i].transform, worldPositionStays: false);
					obj2.anchorMin = Vector2.zero;
					obj2.anchorMax = Vector2.one;
					obj2.sizeDelta = Vector2.zero;
					AddTickStroke(obj2, new Vector2(-10f, -2f), new Vector2(8f, 20f), 40f);
					AddTickStroke(obj2, new Vector2(5f, 2f), new Vector2(8f, 32f), -40f);
					indicatorTicks[i] = gameObject2;
				}
			}
			RefreshHighlight();
		}

		private static void AddTickStroke(RectTransform parent, Vector2 position, Vector2 size, float angle)
		{
			GameObject obj = new GameObject("Stroke", typeof(RectTransform), typeof(Image));
			RectTransform obj2 = (RectTransform)obj.transform;
			obj2.SetParent(parent, worldPositionStays: false);
			obj2.sizeDelta = size;
			obj2.anchoredPosition = position;
			obj2.localRotation = Quaternion.Euler(0f, 0f, angle);
			obj.GetComponent<Image>().raycastTarget = false;
		}

		private void OnEnable()
		{
			RefreshHighlight();
		}

		private void Start()
		{
			swipeButton.onClick.AddListener(delegate
			{
				SelectControl(ControlType.Swipe);
			});
			tapButton.onClick.AddListener(delegate
			{
				SelectControl(ControlType.Tap);
			});
			dragButton.onClick.AddListener(delegate
			{
				SelectControl(ControlType.Drag);
			});
			closeButton.onClick.AddListener(OnClose);
		}

		private void SelectControl(ControlType type)
		{
			AudioManager.Instance.PlayButtonClick();
			SaveManager.Instance.Data.controlType = (int)type;
			SaveManager.Instance.SaveData();
			RefreshHighlight();
		}

		private void RefreshHighlight()
		{
			int num = ((SaveManager.Instance != null && SaveManager.Instance.Data != null) ? SaveManager.Instance.Data.controlType : 0);
			for (int i = 0; i < indicatorCircles.Length; i++)
			{
				if (!(indicatorCircles[i] == null) && !(indicatorTicks[i] == null))
				{
					bool flag = i == num && selectedCheckSprite != null;
					indicatorCircles[i].sprite = (flag ? selectedCheckSprite : circleSprite);
					indicatorCircles[i].preserveAspect = true;
					indicatorCircles[i].raycastTarget = false;
					indicatorCircles[i].color = (flag ? Color.white : ((i == num) ? selectedColor : unselectedColor));
					indicatorTicks[i].SetActive(i == num && !flag);
					Image[] componentsInChildren = indicatorTicks[i].GetComponentsInChildren<Image>(includeInactive: true);
					for (int j = 0; j < componentsInChildren.Length; j++)
					{
						componentsInChildren[j].color = tickColor;
					}
				}
			}
		}

		private void OnClose()
		{
			AudioManager.Instance.PlayButtonClick();
			UIManager.Instance.HideControlSettings();
		}
	}
}
