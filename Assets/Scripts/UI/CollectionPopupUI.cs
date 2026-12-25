using TMPro;
using System.Text.RegularExpressions;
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
		[InspectorName("Unlocked Progress")]
		private TMP_Text lockedProgress;

		[SerializeField]
		private CollectionCardUI[] cards;

		[SerializeField]
		private bool fitToScreen = true;

		private string coloredTextTemplate;
		private string unlockedTextTemplate;
		private static readonly Regex ProgressValue = new Regex(@"\d+\s*/\s*\d+");

		private static void UpdateProgressText(TMP_Text label, ref string template, int count)
		{
			if (label == null) return;
			if (template == null) template = label.text;
			// Preserve the label authored in the Hierarchy; update only its counter.
			label.text = ProgressValue.IsMatch(template)
				? ProgressValue.Replace(template, $"{count}/30", 1)
				: $"{count}/30";
		}

		private void Start()
		{
			closeButton.onClick.AddListener(delegate
			{
				UIManager.Instance.HideCollection();
			});
		}

		private void OnEnable()
		{
			if (!(SaveManager.Instance == null))
			{
				SaveManager.Instance.OnDataSaved += Refresh;
				Refresh();
				if (cards != null) StartCoroutine(LoadPictures());
			}
		}

		// Load in display order without blocking the opening frame on all 30 images.
		private System.Collections.IEnumerator LoadPictures()
		{
			foreach (var card in cards)
				if (card && card.NeedsPicture) yield return card.LoadPicture();
		}

		private void OnDisable()
		{
			StopAllCoroutines();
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
			int unlockedCount = 0;
			int coloredCount = 0;
			for (int i = 0; i < 30; i++)
			{
				int num3 = CollectionProgress.CompletedModes(data, i);
				if (num3 > 0)
				{
					unlockedCount++;
				}
				if (num3 == 4)
				{
					coloredCount++;
				}
			}
			if (coloredProgress != null && lockedProgress != null)
			{
				UpdateProgressText(coloredProgress, ref coloredTextTemplate, coloredCount);
				UpdateProgressText(lockedProgress, ref unlockedTextTemplate, unlockedCount);
				if (summary != null && summary != coloredProgress && summary != lockedProgress)
				{
					summary.gameObject.SetActive(value: false);
				}
			}
			else if (summary != null)
			{
				summary.text = $"Colored {coloredCount}/30     Unlocked {unlockedCount}/30";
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
