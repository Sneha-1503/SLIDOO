using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class CollectionPopupUI : MonoBehaviour
	{
		[SerializeField]
		private RectTransform panel;

		[SerializeField]
		private Button closeButton;

		[SerializeField]
		private TMP_Text summary;

		[SerializeField]
		private TMP_Text coloredProgress;

		[SerializeField]
		private TMP_Text lockedProgress;

		[SerializeField]
		private CollectionCardUI[] cards;

		[SerializeField]
		private bool fitToScreen = true;

		private void Start()
		{
			RepairProgressHud();
			closeButton.onClick.AddListener(delegate
			{
				UIManager.Instance.HideCollection();
			});
		}

		private void RepairProgressHud()
		{
			if (panel == null)
			{
				return;
			}
			TMP_Text tMP_Text = panel.Find("ColoredProgress")?.GetComponent<TMP_Text>();
			TMP_Text tMP_Text2 = panel.Find("LockedProgress")?.GetComponent<TMP_Text>();
			if (tMP_Text != null)
			{
				coloredProgress = tMP_Text;
			}
			if (tMP_Text2 != null)
			{
				lockedProgress = tMP_Text2;
			}
			TMP_Text tMP_Text3 = panel.Find("coloured/Progress")?.GetComponent<TMP_Text>();
			TMP_Text tMP_Text4 = panel.Find("Unlockedhud/LockedProgress")?.GetComponent<TMP_Text>();
			if (tMP_Text3 != null)
			{
				coloredProgress = tMP_Text3;
			}
			if (tMP_Text4 != null)
			{
				lockedProgress = tMP_Text4;
			}
			if (lockedProgress == null)
			{
				TMP_Text[] componentsInChildren = panel.GetComponentsInChildren<TMP_Text>(includeInactive: true);
				foreach (TMP_Text tMP_Text5 in componentsInChildren)
				{
					if (tMP_Text5 != summary && (tMP_Text5.text == "New Text" || tMP_Text5.name == "New Text"))
					{
						lockedProgress = tMP_Text5;
						tMP_Text5.name = "LockedProgress";
						break;
					}
				}
			}
			SetProgressPosition(coloredProgress, -210f);
			SetProgressPosition(lockedProgress, 210f);
		}

		private static void SetProgressPosition(TMP_Text text, float x)
		{
			if (!(text == null))
			{
				text.rectTransform.anchoredPosition = new Vector2(x, text.rectTransform.anchoredPosition.y);
				text.alignment = TextAlignmentOptions.Center;
				text.enableAutoSizing = false;
				text.fontSize = 30f;
			}
		}

		private void OnEnable()
		{
			if (!(SaveManager.Instance == null))
			{
				RepairProgressHud();
				SaveManager.Instance.OnDataSaved += Refresh;
				Refresh();
			}
		}

		private void OnDisable()
		{
			if (SaveManager.Instance != null)
			{
				SaveManager.Instance.OnDataSaved -= Refresh;
			}
		}

		private void LateUpdate()
		{
			if (fitToScreen && !(panel == null))
			{
				Vector2 size = ((RectTransform)base.transform).rect.size;
				panel.localScale = Vector3.one * Mathf.Min(size.x * 0.94f / panel.rect.width, size.y * 0.94f / panel.rect.height);
			}
		}

		private void Refresh()
		{
			GameSaveData data = SaveManager.Instance.Data;
			int num = 0;
			int num2 = 0;
			for (int i = 0; i < 30; i++)
			{
				int num3 = CollectionProgress.CompletedModes(data, i);
				if (num3 > 0)
				{
					num++;
				}
				if (num3 == 4)
				{
					num2++;
				}
			}
			if (coloredProgress != null && lockedProgress != null)
			{
				coloredProgress.text = $"{num2}/30";
				lockedProgress.text = $"{30 - num}/30";
				if (summary != null && summary != coloredProgress && summary != lockedProgress)
				{
					summary.gameObject.SetActive(value: false);
				}
			}
			else if (summary != null)
			{
				summary.text = $"Colored {num2}/30     Locked {30 - num}/30";
			}
			if (cards == null)
			{
				return;
			}
			CollectionCardUI[] array = cards;
			foreach (CollectionCardUI collectionCardUI in array)
			{
				if (collectionCardUI != null)
				{
					collectionCardUI.Refresh(data);
				}
			}
		}
	}
}
