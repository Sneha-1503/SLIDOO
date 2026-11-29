using System.Collections;
using UnityEngine;

namespace Slidoo
{
    public enum UIScreen { Splash, MainMenu, ModeSelect, LevelSelect, Gameplay }

    /// <summary>
    /// Single-scene screen manager. Activates/deactivates panels.
    /// All references assigned by SlidooSceneBuilder or manually in Inspector.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("── Screens ──────────────────────────")]
        [SerializeField] private GameObject splashScreen;
        [SerializeField] private GameObject mainMenuScreen;
        [SerializeField] private GameObject modeSelectScreen;
        [SerializeField] private GameObject levelSelectScreen;
        [SerializeField] private GameObject gameplayScreen;

        [Header("── Popups ──────────────────────────")]
        [SerializeField] private GameObject winPopup;
        [SerializeField] private GameObject pausePopup;
        [SerializeField] private GameObject settingsPopup;
        [SerializeField] private GameObject gameplaySettingsPopup;
        [SerializeField] private EconomyPopupUI economyPopup;
        [SerializeField] private EconomyPopupUI spinPopup;
        [SerializeField] private CollectionPopupUI collectionPopup;
        [SerializeField] private ChallengeHubUI challengeHub;
        [SerializeField] private DailyStreakPopupUI dailyStreakPopup;
        private bool resumeAfterCollection;
        private bool resumeAfterEconomy;
        private bool returnToGameplaySettings;
        private bool resumeAfterGameplaySettings;
        [SerializeField] private GameObject controlSettingsPopup;
        [SerializeField] private GameObject quitPopup;

        [Header("── Splash ──────────────────────────")]
        [SerializeField] private float splashDuration = 2f;

        public UIScreen CurrentScreen { get; private set; }

        // ─────────────────────────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;

            ValidateReferences();
        }

        private void Start()
        {
            if (splashScreen == null)
            {
                var splash = FindFirstObjectByType<SplashScreenUI>(FindObjectsInactive.Include);
                if (splash != null) splashScreen = splash.gameObject;
            }
            ShowScreen(UIScreen.Splash);
            var loading = splashScreen != null ? splashScreen.GetComponent<SplashScreenUI>() : null;
            if (loading != null)
            {
                loading.enabled = true;
                loading.BeginLoading();
            }
            else
                StartCoroutine(SplashTimer());
        }

        private IEnumerator SplashTimer()
        {
            yield return new WaitForSecondsRealtime(splashDuration);

            if (mainMenuScreen != null)
                ShowScreen(UIScreen.MainMenu);
            else
                Debug.LogError("[UIManager] mainMenuScreen is NULL! " +
                               "Run 'Slidoo → Build Scene' from the menu bar first.");
        }

        // ── Screen switching ─────────────────────────────────────────────────

        public void ShowLevelSelect(GameMode mode)
        {
            levelSelectScreen.GetComponent<LevelSelectUI>().ShowForMode(mode);
        }

        public void ShowScreen(UIScreen screen)
        {
            if (screen != UIScreen.Gameplay && ChallengeRuntime.Instance != null) ChallengeRuntime.Instance.Exit();
            SetActive(splashScreen,       screen == UIScreen.Splash);
            SetActive(mainMenuScreen,     screen == UIScreen.MainMenu);
            SetActive(modeSelectScreen,   screen == UIScreen.ModeSelect);
            SetActive(levelSelectScreen,  screen == UIScreen.LevelSelect);
            SetActive(gameplayScreen,     screen == UIScreen.Gameplay);
            CurrentScreen = screen;
            HideAllPopups();
        }

        // ── Popup helpers ────────────────────────────────────────────────────

        public void ShowWinPopup(int stars, int moves, float time, bool newModeUnlocked)
        {
            SetActive(winPopup, true);
            if (winPopup != null)
                winPopup.GetComponent<WinPopupUI>().Populate(stars, moves, time, newModeUnlocked);
        }
        public void ShowGameplaySettings()
        {
            if (gameplaySettingsPopup == null) return;
            resumeAfterGameplaySettings = GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused;
            GameManager.Instance.PauseGame();
            SetActive(gameplaySettingsPopup, true);
        }

        public void HideGameplaySettings()
        {
            SetActive(gameplaySettingsPopup, false);
            if (resumeAfterGameplaySettings) GameManager.Instance.ResumeGame();
            resumeAfterGameplaySettings = false;
        }

        public void ShowGameplayControls()
        {
            returnToGameplaySettings = true;
            SetActive(gameplaySettingsPopup, false);
            ShowControlSettings();
        }

        public bool CloseGameplaySettingsOnBack()
        {
            if (returnToGameplaySettings) { HideControlSettings(); return true; }
            if (gameplaySettingsPopup != null && gameplaySettingsPopup.activeSelf)
            { HideGameplaySettings(); return true; }
            return false;
        }

        public void ShowDailyStreak()
        {
            if(dailyStreakPopup==null)return;
            HideAllPopups();dailyStreakPopup.gameObject.SetActive(true);dailyStreakPopup.transform.SetAsLastSibling();
        }
        public void HideDailyStreak(){if(dailyStreakPopup!=null)dailyStreakPopup.gameObject.SetActive(false);}
        public bool CloseDailyStreakOnBack()
        {
            if(dailyStreakPopup==null || !dailyStreakPopup.gameObject.activeSelf)return false;
            HideDailyStreak();return true;
        }
        public void ShowChallenges()
        {
            if (challengeHub == null) { Debug.LogError("Run Slidoo > Setup Challenges."); return; }
            HideAllPopups();challengeHub.gameObject.SetActive(true);challengeHub.transform.SetAsLastSibling();
        }
        public void HideChallenges() { if (challengeHub != null) challengeHub.gameObject.SetActive(false); }
        public bool CloseChallengesOnBack()
        {
            if (challengeHub == null || !challengeHub.gameObject.activeSelf) return false;
            HideChallenges();return true;
        }
        public void ShowCollection()
        {
            if (collectionPopup == null || collectionPopup.gameObject.activeSelf) return;
            HideEconomy();
            resumeAfterCollection = CurrentScreen == UIScreen.Gameplay && GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused;
            if (resumeAfterCollection) GameManager.Instance.PauseGame();
            collectionPopup.gameObject.SetActive(true);
            collectionPopup.transform.SetAsLastSibling();
        }
        public void HideCollection()
        {
            if (collectionPopup != null) collectionPopup.gameObject.SetActive(false);
            if (resumeAfterCollection) GameManager.Instance.ResumeGame();
            resumeAfterCollection = false;
        }
        public bool CloseCollectionOnBack()
        {
            if (collectionPopup == null || !collectionPopup.gameObject.activeSelf) return false;
            HideCollection();
            return true;
        }

        public void ShowEconomy(string message = "") => OpenEconomyPopup(economyPopup, message);

        public void ShowDailySpin() => OpenEconomyPopup(spinPopup, "");

        private void OpenEconomyPopup(EconomyPopupUI popup, string message)
        {
            if (popup == null)
            {
                Debug.LogError("Economy UI is missing. Run Slidoo > Setup Currency and Powerups.");
                return;
            }
            if (popup.gameObject.activeSelf) { popup.SetMessage(message); return; }
            HideEconomy();
            resumeAfterEconomy = CurrentScreen == UIScreen.Gameplay &&
                GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused;
            if (resumeAfterEconomy) GameManager.Instance.PauseGame();
            popup.gameObject.SetActive(true);
            popup.transform.SetAsLastSibling();
            popup.SetMessage(message);
        }

        public void HideEconomy()
        {
            if (economyPopup != null) economyPopup.gameObject.SetActive(false);
            if (spinPopup != null) spinPopup.gameObject.SetActive(false);
            if (resumeAfterEconomy) GameManager.Instance.ResumeGame();
            resumeAfterEconomy = false;
        }

        public bool CloseEconomyOnBack()
        {
            bool shopOpen = economyPopup != null && economyPopup.gameObject.activeSelf;
            bool spinOpen = spinPopup != null && spinPopup.gameObject.activeSelf;
            if (!shopOpen && !spinOpen) return false;
            HideEconomy();
            return true;
        }

        public void ShowPausePopup()      => SetActive(pausePopup,          true);
        public void ShowSettingsPopup()   => SetActive(settingsPopup,       true);
        public void ShowControlSettings() => SetActive(controlSettingsPopup,true);
        public void ShowQuitPopup()       => SetActive(quitPopup,           true);

        public void HideWinPopup()        => SetActive(winPopup,            false);
        public void HidePausePopup()      => SetActive(pausePopup,          false);
        public void HideSettingsPopup()   => SetActive(settingsPopup,       false);
        public void HideControlSettings()
        {
            SetActive(controlSettingsPopup, false);
            if (returnToGameplaySettings)
            {
                returnToGameplaySettings = false;
                SetActive(gameplaySettingsPopup, true);
            }
        }
        public void HideQuitPopup()       => SetActive(quitPopup,           false);

        public void HideAllPopups()
        {
            HideDailyStreak();
            HideChallenges();
            HideCollection();
            HideEconomy();
            returnToGameplaySettings = false;
            HideGameplaySettings();
            SetActive(winPopup,            false);
            SetActive(pausePopup,          false);
            SetActive(settingsPopup,       false);
            SetActive(controlSettingsPopup,false);
            SetActive(quitPopup,           false);
        }

        // ── Null-safe helper ─────────────────────────────────────────────────

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null) go.SetActive(active);
        }

        // ── Reference validation (runs in Awake, logs missing refs) ──────────

        private void ValidateReferences()
        {
            Check(splashScreen,        "splashScreen");
            Check(mainMenuScreen,      "mainMenuScreen");
            Check(modeSelectScreen,    "modeSelectScreen");
            Check(levelSelectScreen,   "levelSelectScreen");
            Check(gameplayScreen,      "gameplayScreen");
            Check(winPopup,            "winPopup");
            Check(pausePopup,          "pausePopup");
            Check(settingsPopup,       "settingsPopup");
            Check(controlSettingsPopup,"controlSettingsPopup");
            Check(quitPopup,           "quitPopup");
        }

        private static void Check(GameObject go, string name)
        {
            if (go == null)
                Debug.LogWarning($"[UIManager] '{name}' is not assigned! " +
                                 "Run Slidoo → Build Scene to auto-wire all references.");
        }
    }
}
