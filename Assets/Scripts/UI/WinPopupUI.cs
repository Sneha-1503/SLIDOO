using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class WinPopupUI : MonoBehaviour
	{
		[Header("Victory celebration")]
		[SerializeField]
		private bool showConfetti = true;

		[SerializeField]
		[Range(10f, 120f)]
		private int confettiCount = 70;

		[SerializeField]
		[Range(1f, 10f)]
		private float confettiDuration = 3.5f;

		[Tooltip("Optional overrides. Empty uses the supplied WinConfetti assets.")]
		[SerializeField]
		private Sprite[] confettiSprites;

		[Header("Star display")]
		[SerializeField]
		private Image[] starImages;

		[SerializeField]
		private Sprite starFilled;

		[SerializeField]
		private Sprite starEmpty;

		[SerializeField]
		private Color earnedStarColor = Color.white;

		[SerializeField]
		private Color emptyStarColor = new Color(0.3f, 0.3f, 0.3f, 1f);

		[SerializeField]
		private TMP_Text coinsRewardText;

		[Header("Stats")]
		[SerializeField]
		private TMP_Text movesText;

		[SerializeField]
		private TMP_Text timeText;

		[SerializeField]
		private TMP_Text bestMovesText;

		[SerializeField]
		private TMP_Text bestTimeText;

		[Header("Mode unlock banner")]
		[SerializeField]
		private GameObject unlockBanner;

		[SerializeField]
		private TMP_Text unlockBannerText;

		[Header("Buttons")]
		[SerializeField]
		private Button nextButton;

		[SerializeField]
		private Button replayButton;

		[SerializeField]
		private Button menuButton;

		[Header("Next Level attention animation")]
		[SerializeField]
		private bool animateNextButton = true;

		[SerializeField]
		[Range(0f, 0.15f)]
		private float nextButtonPulseAmount = 0.065f;

		[SerializeField]
		[Min(1.2f)]
		private float nextButtonPulseInterval = 2.4f;

		private void Start()
		{
			nextButton.onClick.AddListener(OnNext);
			replayButton.onClick.AddListener(OnReplay);
			menuButton.onClick.AddListener(OnMenu);
		}

		public void Populate(int stars, int moves, float time, bool newModeUnlocked)
		{
			GetComponentInChildren<WorldEntryButton>(true)?.Bind();
			if (nextButton != null)
			{
				ButtonPressFeedback buttonPressFeedback = nextButton.GetComponent<ButtonPressFeedback>();
				if (buttonPressFeedback == null)
				{
					buttonPressFeedback = nextButton.gameObject.AddComponent<ButtonPressFeedback>();
				}
				buttonPressFeedback.SetAttentionPulse(animateNextButton, nextButtonPulseAmount, nextButtonPulseInterval);
			}
			for (int i = 0; i < starImages.Length; i++)
			{
				Image image = starImages[i];
				if (!(image == null))
				{
					bool flag = i < stars;
					Sprite sprite = (flag ? starFilled : starEmpty);
					if (sprite != null)
					{
						image.sprite = sprite;
					}
					image.color = (flag ? earnedStarColor : emptyStarColor);
				}
			}
			if (coinsRewardText != null)
			{
				coinsRewardText.text = $"+{GameManager.Instance.LastCoinReward} coins";
			}
			if (movesText != null)
			{
				movesText.text = $"{moves} Moves";
			}
			if (timeText != null)
			{
				timeText.text = FormatTime(time);
			}
			GameManager instance = GameManager.Instance;
			LevelSave levelSave = SaveManager.Instance.Data.modes[(int)instance.CurrentMode].levels[instance.CurrentLevelIndex];
			if (bestMovesText != null)
			{
				bestMovesText.text = $"Best: {levelSave.bestMoves} moves";
			}
			if (bestTimeText != null)
			{
				bestTimeText.text = "Best: " + FormatTime(levelSave.bestTime);
			}
			AudioManager.Instance.PlayWin();
			if (showConfetti)
			{
				WinConfetti.Play(base.transform, confettiSprites, confettiCount, confettiDuration);
			}
			if (!(unlockBanner != null))
			{
				return;
			}
			unlockBanner.SetActive(newModeUnlocked);
			if (newModeUnlocked && unlockBannerText != null)
			{
				int num = (int)(instance.CurrentMode + 1);
				if (num < 4)
				{
					unlockBannerText.text = "\ud83c\udf89 " + ModeConfig.ModeNames[num] + " Mode Unlocked!";
					AudioManager.Instance.PlayUnlock();
				}
			}
		}

		private void OnNext()
		{
			AudioManager.Instance.PlayButtonClick();
			UIManager.Instance.HideWinPopup();
			GameManager instance = GameManager.Instance;
			int num = instance.CurrentLevelIndex + 1;
			ModeSave modeSave = SaveManager.Instance.Data.modes[(int)instance.CurrentMode];
			if (num < 30 && modeSave.levels[num].unlocked)
			{
				LevelController.Instance.LoadLevel(instance.CurrentMode, num);
			}
			else
			{
				UIManager.Instance.ShowScreen(UIScreen.LevelSelect);
			}
		}

		private void OnReplay()
		{
			AudioManager.Instance.PlayButtonClick();
			UIManager.Instance.HideWinPopup();
			LevelController.Instance.RestartCurrentLevel();
		}

		private void OnMenu()
		{
			AudioManager.Instance.PlayButtonClick();
			UIManager.Instance.ShowScreen(UIScreen.LevelSelect);
		}

		private static string FormatTime(float t)
		{
			int num = (int)(t / 60f);
			int num2 = (int)(t % 60f);
			return $"{num:D2}:{num2:D2}";
		}
	}
}
