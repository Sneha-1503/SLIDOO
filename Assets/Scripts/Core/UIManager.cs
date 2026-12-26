using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class UIManager : MonoBehaviour
	{
		[Header("Reward notification")]
		[SerializeField] private GameObject rewardPopup;
		[SerializeField] private TMPro.TMP_Text rewardDetails;
		[SerializeField, Min(1f)] private float rewardSeconds = 3.5f;
		[SerializeField] private CanvasGroup rewardFade;
		[SerializeField] private RectTransform rewardIcon;
		[SerializeField, Range(.2f, .7f)] private float rewardEntrance = .46f;
		[SerializeField, Range(0f, 160f)] private float rewardTravel = 70f;
		private RewardPresentation presentation;
		private Vector2 rewardOrigin;
		private Vector3 rewardScale, iconScale;
		private Quaternion iconRotation;
		private float rewardStart;
		private bool animatingReward;
		private float rewardUntil;
		private int rewardSession;

		private void LateUpdate()
		{
			var saves = SaveManager.Instance;
			if (!rewardPopup || !rewardDetails || !saves) return;
			if (rewardSession != saves.RewardSession)
			{
				rewardSession = saves.RewardSession;
				HideReward();
			}
			if (rewardPopup.activeSelf)
			{
				if (Time.unscaledTime < rewardUntil)
				{
					AnimateReward();
					return;
				}
				HideReward();
			}
			var queue = saves.PendingRewards;
			if (queue.Count == 0 || CurrentScreen == UIScreen.Splash || (LeagueUI.Instance && LeagueUI.Instance.result.activeSelf) ||
				(spinPopup && spinPopup.IsSpinning) || (tutorialPopup && tutorialPopup.activeSelf) ||
				(ratePopup && ratePopup.activeSelf)) return;
			if (CurrentScreen == UIScreen.MainMenu && mainMenuScreen)
			{
				var login = mainMenuScreen.transform.Find("GoogleSignInPrompt");
				if (login && login.gameObject.activeInHierarchy) return;
			}
			string message = queue.Dequeue();
			for (int i = 1; i < 3 && queue.Count > 0; i++)
				message += "\n" + queue.Dequeue();
			ShowRewards(message);
		}

		private void ShowRewards(string message)
		{
			if (animatingReward) HideReward();
			var panel = (RectTransform)rewardPopup.transform;
			rewardOrigin = panel.anchoredPosition;
			rewardScale = panel.localScale;
			if (rewardIcon)
			{
				iconScale = rewardIcon.localScale;
				iconRotation = rewardIcon.localRotation;
			}
			animatingReward = true;
			rewardStart = Time.unscaledTime;
			presentation = rewardPopup.GetComponent<RewardPresentation>();
            if (presentation) presentation.Present(message);
            else rewardDetails.text = message;
			rewardUntil = rewardStart + Mathf.Max(1f, rewardSeconds);
			rewardPopup.transform.SetAsLastSibling();
			rewardPopup.SetActive(true);
			AnimateReward();
		}

		private void AnimateReward()
		{
			if (!animatingReward) return;
			bool still = SaveManager.Instance && SaveManager.Instance.Data?.worldMeta?.reducedMotion == true;
            if (presentation)
            {
                float elapsed = Time.unscaledTime - rewardStart;
                float duration = Mathf.Max(.1f, rewardEntrance);
                float fade = still ? 0 : Mathf.SmoothStep(0, 1, 1 - (rewardUntil - Time.unscaledTime) / .26f);
                if (rewardFade) rewardFade.alpha = still ? 1 : Mathf.SmoothStep(0, 1, elapsed / duration * 2.5f) * (1 - fade);
                presentation.Sample(elapsed, duration, fade, still);
                return;
            }
            if (still) return;
			float t = Mathf.Clamp01((Time.unscaledTime - rewardStart) / Mathf.Max(.1f, rewardEntrance));
			float exit = Mathf.SmoothStep(0, 1, 1 - (rewardUntil - Time.unscaledTime) / .26f);
			float u = 1 - t;
			float pop = 1 + u * u * (2.1f - 3.1f * u);
			var panel = (RectTransform)rewardPopup.transform;
			panel.anchoredPosition = rewardOrigin + Vector2.up * (rewardTravel * (1 - pop + exit * .55f));
			panel.localScale = rewardScale * (.76f + .24f * pop - .08f * exit);
			if (rewardFade) rewardFade.alpha = Mathf.SmoothStep(0, 1, t * 2.5f) * (1 - exit);
			if (rewardIcon)
			{
				float bounce = Mathf.Sin(t * Mathf.PI);
				rewardIcon.localScale = iconScale * (t + .73f * bounce);
				rewardIcon.localRotation = iconRotation * Quaternion.Euler(0, 0, -35 * u + 14 * bounce);
			}
		}

		internal void HideReward()
		{
			rewardPopup.SetActive(false);
			if (!animatingReward) return;
			animatingReward = false;
			((RectTransform)rewardPopup.transform).anchoredPosition = rewardOrigin;
			rewardPopup.transform.localScale = rewardScale;
			if (rewardFade) rewardFade.alpha = 1;
			if (rewardIcon) { rewardIcon.localScale = iconScale; rewardIcon.localRotation = iconRotation; }
		}

#if UNITY_EDITOR
		[ContextMenu("Test/Reward Popup")]
		private void PreviewRewards()
		{
			if (Application.isPlaying && rewardPopup && rewardDetails && SaveManager.Instance)
			{
				rewardSession = SaveManager.Instance.RewardSession;
				ShowRewards("Daily login   +10 coins\nDaily treasure   +20 coins\nTreasure   +1 Hint");
			}
		}
#endif

		[Header("First level tutorial")]
		[SerializeField] private GameObject tutorialPopup, swipeGuide, tapGuide, dragGuide, boosterGuide;
		[SerializeField] private Button tutorialNext, tutorialSkip, tutorialPlay;

		[Header("Rate Us")]
		[SerializeField] private GameObject ratePopup;
		[SerializeField] private Button rateNow, rateLater, rateDecline;
		[SerializeField, Min(1)] private int ratingThreshold = 5;
		[SerializeField, Min(1)] private int remindAfterLevels = 3;
		[SerializeField] private string storeUrl = "https://play.google.com/store/apps/details?id=com.GauravGo.Slidoo";

		private const string TutorialDone = "Slidoo.TutorialDone";
		private const string NextRating = "Slidoo.NextRating";

#if UNITY_EDITOR
		private bool previewingPopup;

		[ContextMenu("Test/First Level Tutorial")]
		private void PreviewTutorial() => PreviewPopup(tutorialPopup);

		[ContextMenu("Test/Rate Us")]
		private void PreviewRating() => PreviewPopup(ratePopup);

		private void PreviewPopup(GameObject popup)
		{
			if (!Application.isPlaying || Instance != this || CurrentScreen != UIScreen.MainMenu || !popup)
			{
				Debug.LogWarning("Open the main menu in Play Mode and select the scene UIManager to preview this popup.");
				return;
			}
			previewingPopup = true;
			SetActive(tutorialPopup, false);
			SetActive(ratePopup, false);
			if (popup == tutorialPopup)
				SetGuidePage(false);
			popup.transform.SetAsLastSibling();
			popup.SetActive(true);
		}
#endif

		private void BindFirstRunButtons()
		{
			if (tutorialPopup)
			{
				tutorialNext.onClick.AddListener(() => SetGuidePage(true));
				tutorialSkip.onClick.AddListener(FinishTutorial);
				tutorialPlay.onClick.AddListener(FinishTutorial);
                var practice = tutorialPopup.GetComponentInChildren<TutorialPractice>(true);
                if (practice) practice.back.onClick.AddListener(() => SetGuidePage(false));
			}
			if (ratePopup)
			{
				rateNow.onClick.AddListener(() => {
#if UNITY_EDITOR
					if (previewingPopup)
					{
						Debug.Log("Rate Now preview: " + storeUrl);
						DismissRating(false);
						return;
					}
#endif
					DismissRating(false);
					Application.OpenURL(storeUrl);
				});
				rateLater.onClick.AddListener(() => DismissRating(true));
				rateDecline.onClick.AddListener(() => DismissRating(false));
			}
		}

		private static int CompletedLevels()
		{
			int total = 0;
			foreach (var mode in SaveManager.Instance.Data.modes)
				total += mode.CompletedCount();
			return total;
		}

		public void ShowFirstLevelTutorial()
		{
			if (!tutorialPopup || PlayerPrefs.HasKey(TutorialDone) || CompletedLevels() != 0 ||
				CurrentScreen != UIScreen.Gameplay || !GameManager.Instance.IsPlaying || GameManager.Instance.IsPaused)
				return;
			GameManager.Instance.PauseGame();
			SetGuidePage(false);
			tutorialPopup.transform.SetAsLastSibling();
			tutorialPopup.SetActive(true);
		}

		private void SetGuidePage(bool boosters)
		{
			var control = (ControlType)SaveManager.Instance.Data.controlType;
			swipeGuide.SetActive(!boosters && control == ControlType.Swipe);
			tapGuide.SetActive(!boosters && control == ControlType.Tap);
			dragGuide.SetActive(!boosters && control == ControlType.Drag);
			boosterGuide.SetActive(boosters);
			tutorialNext.gameObject.SetActive(!boosters);
			tutorialSkip.gameObject.SetActive(!boosters);
			tutorialPlay.gameObject.SetActive(boosters);
            var practice = tutorialPopup.GetComponentInChildren<TutorialPractice>(true);
            if (practice)
            {
                var guide = control == ControlType.Drag ? dragGuide : control == ControlType.Tap ? tapGuide : swipeGuide;
                practice.Page(control, boosters, guide, SaveManager.Instance.Data.worldMeta?.reducedMotion == true);
            }
		}

		private void FinishTutorial()
		{
			tutorialPopup.SetActive(false);
#if UNITY_EDITOR
			if (previewingPopup)
			{
				previewingPopup = false;
				return;
			}
#endif
			PlayerPrefs.SetInt(TutorialDone, 1);
			PlayerPrefs.Save();
			GameManager.Instance.ResumeGame();
		}

		private void CheckRatingPrompt()
		{
			if (!ratePopup || CompletedLevels() < PlayerPrefs.GetInt(NextRating, ratingThreshold))
				return;
			ratePopup.transform.SetAsLastSibling();
			ratePopup.SetActive(true);
		}

		private void DismissRating(bool later)
		{
			ratePopup.SetActive(false);
#if UNITY_EDITOR
			if (previewingPopup)
			{
				previewingPopup = false;
				return;
			}
#endif
			PlayerPrefs.SetInt(NextRating, later ? CompletedLevels() + remindAfterLevels : int.MaxValue);
			PlayerPrefs.Save();
		}

		public bool CloseFirstRunPopup()
		{
			if (tutorialPopup && tutorialPopup.activeSelf)
				FinishTutorial();
			else if (ratePopup && ratePopup.activeSelf)
				DismissRating(true);
			else
				return false;
			return true;
		}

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

		public bool LoginPromptOpen => mainMenuScreen &&
			mainMenuScreen.transform.Find("GoogleSignInPrompt") is Transform prompt && prompt.gameObject.activeInHierarchy;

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
			BindFirstRunButtons();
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
			WorldMetaUI.CloseIfOpen();
#if UNITY_EDITOR
			previewingPopup = false;
#endif
			SetActive(tutorialPopup, false);
			SetActive(ratePopup, false);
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
				CheckRatingPrompt();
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
