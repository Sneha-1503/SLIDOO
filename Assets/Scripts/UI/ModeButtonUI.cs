using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class ModeButtonUI : MonoBehaviour
	{
		[Header("Unlocked state")]
		[SerializeField]
		private GameObject unlockedGroup;

		[SerializeField]
		private TMP_Text modeNameText;

		[SerializeField]
		private TMP_Text progressText;

		[SerializeField]
		private TMP_Text starsText;

		[Header("Locked state")]
		[SerializeField]
		private GameObject lockedGroup;

		[SerializeField]
		private TMP_Text lockHintText;

		[Header("Shared")]
		[SerializeField]
		private Button button;

		[SerializeField]
		private Image buttonBg;

		[SerializeField]
		private Color unlockedColor = Color.white;

		[SerializeField]
		private Color lockedColor = new Color(0.5f, 0.5f, 0.5f, 1f);

		private GameMode _mode;

		public void Setup(GameMode mode, ModeSave save)
		{
			_mode = mode;
			Image image = button.GetComponent<Image>();
			if (image == null)
			{
				image = button.gameObject.AddComponent<Image>();
				image.color = Color.clear;
			}
			image.raycastTarget = true;
			button.targetGraphic = image;
			bool flag = !save.modeUnlocked;
			unlockedGroup.SetActive(!flag);
			lockedGroup.SetActive(flag);
			button.interactable = !flag;
			if (buttonBg != null)
			{
				buttonBg.color = (flag ? lockedColor : unlockedColor);
			}
			if (!flag)
			{
				modeNameText.text = ModeConfig.ModeNames[(int)mode];
				int num = save.CompletedCount();
				progressText.text = $"{num} / {30}";
				starsText.text = $"{save.TotalStars()} / {90}";
				starsText.enableAutoSizing = true;
				starsText.fontSizeMin = 10f;
				starsText.textWrappingMode = TextWrappingModes.NoWrap;
				starsText.overflowMode = TextOverflowModes.Overflow;
			}
			button.onClick.RemoveAllListeners();
			button.onClick.AddListener(OnClicked);
		}

		private void OnClicked()
		{
			AudioManager.Instance.PlayButtonClick();
			UIManager.Instance.ShowLevelSelect(_mode);
		}
	}
}
