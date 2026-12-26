using UnityEngine;
using UnityEngine.InputSystem;

namespace Slidoo
{
	public class BackButtonHandler : MonoBehaviour
	{
		[SerializeField]
		private QuitPopupUI quitPopup;

		private void Update()
		{
			if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
			{
				HandleBackPress();
			}
		}

		private void HandleBackPress()
		{
			if (LeagueUI.CloseOnBack() || WorldMetaUI.CloseOnBack()) return;
			UIManager instance = UIManager.Instance;
			if (instance == null || instance.CloseFirstRunPopup() || instance.CloseProfileOnBack() || instance.CloseDailyStreakOnBack() || instance.CloseChallengesOnBack())
			{
				return;
			}
			if (ChallengeRuntime.Instance != null && ChallengeRuntime.Instance.Active && !GameManager.Instance.IsPlaying)
			{
				ChallengeRuntime.Instance.ReturnToHub();
			}
			else
			{
				if (instance.CloseCollectionOnBack() || instance.CloseEconomyOnBack() || instance.CloseGameplaySettingsOnBack())
				{
					return;
				}
				switch (instance.CurrentScreen)
				{
				case UIScreen.MainMenu:
					if (quitPopup != null)
					{
						quitPopup.Show();
					}
					break;
				case UIScreen.ModeSelect:
					AudioManager.Instance?.PlayButtonClick();
					instance.ShowScreen(UIScreen.MainMenu);
					break;
				case UIScreen.LevelSelect:
					AudioManager.Instance?.PlayButtonClick();
					instance.ShowScreen(UIScreen.ModeSelect);
					break;
				case UIScreen.Gameplay:
					if (GameManager.Instance != null && GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused)
					{
						GameManager.Instance.PauseGame();
						instance.ShowPausePopup();
					}
					break;
				case UIScreen.Splash:
					break;
				}
			}
		}
	}
}
