using System.Collections;
using UnityEngine;

namespace Slidoo
{
	public class UIManager : MonoBehaviour
	{
		[Header("── Screens ──────────────────────────")]
		[SerializeField]
		private GameObject splashScreen;

		[SerializeField]
		private GameObject mainMenuScreen;

		[SerializeField]
		private GameObject modeSelectScreen;

		[SerializeField]
		private GameObject levelSelectScreen;

		[SerializeField]
		private GameObject gameplayScreen;

		[Header("── Popups ──────────────────────────")]
		[SerializeField]
		private GameObject winPopup;

		[SerializeField]
		private GameObject pausePopup;

		[SerializeField]
		private GameObject settingsPopup;

		[SerializeField]
		private GameObject gameplaySettingsPopup;

		[SerializeField]
		private EconomyPopupUI economyPopup;

		[SerializeField]
		private EconomyPopupUI spinPopup;

		[SerializeField]
		private CollectionPopupUI collectionPopup;

		[SerializeField]
		private ChallengeHubUI challengeHub;

		[SerializeField]
		private DailyStreakPopupUI dailyStreakPopup;

		private bool resumeAfterCollection;

		private bool resumeAfterEconomy;

		private bool returnToGameplaySettings;

		private bool resumeAfterGameplaySettings;

		[SerializeField]
		private GameObject controlSettingsPopup;

		[SerializeField]
		private GameObject quitPopup;

		[SerializeField]
		private PlayerProfileUI profilePopup;

		[Header("── Splash ──────────────────────────")]
		[SerializeField]
		private float splashDuration = 2f;

		public static UIManager Instance { get; private set; }

		public UIScreen CurrentScreen { get; private set; }

		public bool CloseProfileOnBack()
		{
			if (profilePopup == null || !profilePopup.gameObject.activeSelf)
			{
				return false;
			}
			if (profilePopup.CloseLogout())
			{
				return true;
			}
			if (profilePopup.CloseAchievements())
			{
				return true;
			}
			if (profilePopup.CloseLeaderboard())
			{
				return true;
			}
			profilePopup.Close();
			return true;
		}

		private void Awake()
		{
			if (Instance != null)
			{
				Object.Destroy(base.gameObject);
				return;
			}
			Instance = this;
			ValidateReferences();
		}

		private void Start()
		{
			if (splashScreen == null)
			{
				SplashScreenUI splashScreenUI = Object.FindFirstObjectByType<SplashScreenUI>(FindObjectsInactive.Include);
				if (splashScreenUI != null)
				{
					splashScreen = splashScreenUI.gameObject;
				}
			}
			ShowScreen(UIScreen.Splash);
			SplashScreenUI splashScreenUI2 = ((splashScreen != null) ? splashScreen.GetComponent<SplashScreenUI>() : null);
			if (splashScreenUI2 != null)
			{
				splashScreenUI2.enabled = true;
				splashScreenUI2.BeginLoading();
			}
			else
			{
				StartCoroutine(SplashTimer());
			}
		}

		private IEnumerator SplashTimer()
		{
			yield return new WaitForSecondsRealtime(splashDuration);
			if (mainMenuScreen != null)
			{
				ShowScreen(UIScreen.MainMenu);
			}
			else
			{
				Debug.LogError("[UIManager] mainMenuScreen is NULL! Run 'Slidoo → Build Scene' from the menu bar first.");
			}
		}

		public void ShowLevelSelect(GameMode mode)
		{
			levelSelectScreen.GetComponent<LevelSelectUI>().ShowForMode(mode);
		}

		public void ShowScreen(UIScreen screen)
		{
			if (screen == UIScreen.MainMenu && mainMenuScreen != null)
			{
				GoogleLoginButton.ShowStartupPrompt(mainMenuScreen.transform);
			}
			if (screen != UIScreen.Gameplay && ChallengeRuntime.Instance != null)
			{
				ChallengeRuntime.Instance.Exit();
			}
			SetActive(splashScreen, screen == UIScreen.Splash);
			SetActive(mainMenuScreen, screen == UIScreen.MainMenu);
			SetActive(modeSelectScreen, screen == UIScreen.ModeSelect);
			SetActive(levelSelectScreen, screen == UIScreen.LevelSelect);
			SetActive(gameplayScreen, screen == UIScreen.Gameplay);
			CurrentScreen = screen;
			HideAllPopups();
		}

		public void ShowWinPopup(int stars, int moves, float time, bool newModeUnlocked)
		{
			SetActive(winPopup, active: true);
			if (winPopup != null)
			{
				winPopup.GetComponent<WinPopupUI>().Populate(stars, moves, time, newModeUnlocked);
			}
		}

		public void ShowGameplaySettings()
		{
			if (!(gameplaySettingsPopup == null))
			{
				resumeAfterGameplaySettings = GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused;
				GameManager.Instance.PauseGame();
				SetActive(gameplaySettingsPopup, active: true);
			}
		}

		public void HideGameplaySettings()
		{
			SetActive(gameplaySettingsPopup, active: false);
			if (resumeAfterGameplaySettings)
			{
				GameManager.Instance.ResumeGame();
			}
			resumeAfterGameplaySettings = false;
		}

		public void ShowGameplayControls()
		{
			returnToGameplaySettings = true;
			SetActive(gameplaySettingsPopup, active: false);
			ShowControlSettings();
		}

		public bool CloseGameplaySettingsOnBack()
		{
			if (returnToGameplaySettings)
			{
				HideControlSettings();
				return true;
			}
			if (gameplaySettingsPopup != null && gameplaySettingsPopup.activeSelf)
			{
				HideGameplaySettings();
				return true;
			}
			return false;
		}

		public void ShowDailyStreak()
		{
			if (!(dailyStreakPopup == null))
			{
				HideAllPopups();
				dailyStreakPopup.gameObject.SetActive(value: true);
				dailyStreakPopup.transform.SetAsLastSibling();
			}
		}

		public void HideDailyStreak()
		{
			if (dailyStreakPopup != null)
			{
				dailyStreakPopup.gameObject.SetActive(value: false);
			}
		}

		public bool CloseDailyStreakOnBack()
		{
			if (dailyStreakPopup == null || !dailyStreakPopup.gameObject.activeSelf)
			{
				return false;
			}
			HideDailyStreak();
			return true;
		}

		public void ShowChallenges()
		{
			if (challengeHub == null)
			{
				Debug.LogError("Run Slidoo > Setup Challenges.");
				return;
			}
			HideAllPopups();
			challengeHub.gameObject.SetActive(value: true);
			challengeHub.transform.SetAsLastSibling();
		}

		public void HideChallenges()
		{
			if (challengeHub != null)
			{
				challengeHub.gameObject.SetActive(value: false);
			}
		}

		public bool CloseChallengesOnBack()
		{
			if (challengeHub == null || !challengeHub.gameObject.activeSelf)
			{
				return false;
			}
			HideChallenges();
			return true;
		}

		public void ShowCollection()
		{
			if (!(collectionPopup == null) && !collectionPopup.gameObject.activeSelf)
			{
				HideEconomy();
				resumeAfterCollection = CurrentScreen == UIScreen.Gameplay && GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused;
				if (resumeAfterCollection)
				{
					GameManager.Instance.PauseGame();
				}
				collectionPopup.gameObject.SetActive(value: true);
				collectionPopup.transform.SetAsLastSibling();
			}
		}

		public void HideCollection()
		{
			if (collectionPopup != null)
			{
				collectionPopup.gameObject.SetActive(value: false);
			}
			if (resumeAfterCollection)
			{
				GameManager.Instance.ResumeGame();
			}
			resumeAfterCollection = false;
		}

		public bool CloseCollectionOnBack()
		{
			if (collectionPopup == null || !collectionPopup.gameObject.activeSelf)
			{
				return false;
			}
			HideCollection();
			return true;
		}

		public void ShowEconomy(string message = "")
		{
			OpenEconomyPopup(economyPopup, message);
		}

		public void ShowDailySpin()
		{
			OpenEconomyPopup(spinPopup, "");
		}

		private void OpenEconomyPopup(EconomyPopupUI popup, string message)
		{
			if (popup == null)
			{
				Debug.LogError("Economy UI is missing. Run Slidoo > Setup Currency and Powerups.");
				return;
			}
			if (popup.gameObject.activeSelf)
			{
				popup.SetMessage(message);
				return;
			}
			HideEconomy();
			resumeAfterEconomy = CurrentScreen == UIScreen.Gameplay && GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused;
			if (resumeAfterEconomy)
			{
				GameManager.Instance.PauseGame();
			}
			popup.gameObject.SetActive(value: true);
			popup.transform.SetAsLastSibling();
			popup.SetMessage(message);
		}

		public void HideEconomy()
		{
			if (economyPopup != null)
			{
				economyPopup.gameObject.SetActive(value: false);
			}
			if (spinPopup != null)
			{
				spinPopup.gameObject.SetActive(value: false);
			}
			if (resumeAfterEconomy)
			{
				GameManager.Instance.ResumeGame();
			}
			resumeAfterEconomy = false;
		}

		public bool CloseEconomyOnBack()
		{
			bool num = economyPopup != null && economyPopup.gameObject.activeSelf;
			bool flag = spinPopup != null && spinPopup.gameObject.activeSelf;
			if (!num && !flag)
			{
				return false;
			}
			HideEconomy();
			return true;
		}

		public void ShowPausePopup()
		{
			SetActive(pausePopup, active: true);
		}

		public void ShowSettingsPopup()
		{
			SetActive(settingsPopup, active: true);
		}

		public void ShowControlSettings()
		{
			SetActive(controlSettingsPopup, active: true);
		}

		public void ShowQuitPopup()
		{
			SetActive(quitPopup, active: true);
		}

		public void HideWinPopup()
		{
			SetActive(winPopup, active: false);
		}

		public void HidePausePopup()
		{
			SetActive(pausePopup, active: false);
		}

		public void HideSettingsPopup()
		{
			SetActive(settingsPopup, active: false);
		}

		public void HideControlSettings()
		{
			SetActive(controlSettingsPopup, active: false);
			if (returnToGameplaySettings)
			{
				returnToGameplaySettings = false;
				SetActive(gameplaySettingsPopup, active: true);
			}
		}

		public void HideQuitPopup()
		{
			SetActive(quitPopup, active: false);
		}

		public void HideAllPopups()
		{
			if (profilePopup != null)
			{
				profilePopup.gameObject.SetActive(value: false);
			}
			HideDailyStreak();
			HideChallenges();
			HideCollection();
			HideEconomy();
			returnToGameplaySettings = false;
			HideGameplaySettings();
			SetActive(winPopup, active: false);
			SetActive(pausePopup, active: false);
			SetActive(settingsPopup, active: false);
			SetActive(controlSettingsPopup, active: false);
			SetActive(quitPopup, active: false);
		}

		private static void SetActive(GameObject go, bool active)
		{
			if (go != null)
			{
				go.SetActive(active);
			}
		}

		private void ValidateReferences()
		{
			Check(splashScreen, "splashScreen");
			Check(mainMenuScreen, "mainMenuScreen");
			Check(modeSelectScreen, "modeSelectScreen");
			Check(levelSelectScreen, "levelSelectScreen");
			Check(gameplayScreen, "gameplayScreen");
			Check(winPopup, "winPopup");
			Check(pausePopup, "pausePopup");
			Check(settingsPopup, "settingsPopup");
			Check(controlSettingsPopup, "controlSettingsPopup");
			Check(quitPopup, "quitPopup");
		}

		private static void Check(GameObject go, string name)
		{
			if (go == null)
			{
				Debug.LogWarning("[UIManager] '" + name + "' is not assigned! Run Slidoo → Build Scene to auto-wire all references.");
			}
		}
	}
}

namespace Slidoo
{
	public enum UIScreen
	{
		Splash,
		MainMenu,
		ModeSelect,
		LevelSelect,
		Gameplay
	}
}
