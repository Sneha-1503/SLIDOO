using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace Slidoo
{
    /// <summary>
    /// In-game HUD: move counter, timer, pause button, preview hold-button.
    /// </summary>
    public class GameplayUI : MonoBehaviour
    {
        [Header("Additional HUD")]
        [SerializeField] private TMP_Text levelNumberText;
        [SerializeField] private TMP_Text coinsCountText;
        [SerializeField] private Button settingsButton;
        [SerializeField] private string levelNumberFormat = "Level {0}";
        [SerializeField, HideInInspector] private bool levelLabelConfigured;

        public void BindAdditionalHud()
        {
            foreach (var child in GetComponentsInChildren<Transform>(true))
            {
                if (coinsCountText == null && child.name == "coins_count")
                    coinsCountText = child.GetComponent<TMP_Text>();
                if (levelNumberText == null && child.name == "level_no")
                    levelNumberText = child.GetComponentInChildren<TMP_Text>(true);
                if (settingsButton == null && child.name.Equals("setting", System.StringComparison.OrdinalIgnoreCase))
                {
                    settingsButton = child.GetComponent<Button>();
                    if (settingsButton == null) settingsButton = child.gameObject.AddComponent<Button>();
                    var image = child.GetComponent<Image>();
                    if (image != null)
                    {
                        image.raycastTarget = true;
                        settingsButton.targetGraphic = image;
                    }
                }
            }
        }

        private void RefreshAdditionalHud()
        {
            RefreshPowerupCounts();
            if (levelNumberText != null && GameManager.Instance != null)
            {
                string format = string.IsNullOrWhiteSpace(levelNumberFormat) || !levelNumberFormat.Contains("{0}")
                    || levelNumberFormat == "{0}" ? "Level {0}" : levelNumberFormat;
                levelNumberText.text = format.Replace("{0}", (GameManager.Instance.CurrentLevelIndex + 1).ToString());
            }
            if (coinsCountText != null && SaveManager.Instance != null)
                coinsCountText.text = HudNumber.Format(SaveManager.Instance.Data.coins);
        }

        [Header("Powerups")]
        [SerializeField] private Button undoButton;
        [SerializeField] private Button hintButton;
        [SerializeField] private TMP_Text powerupStatus;
        [SerializeField] private TMP_Text undoCountText;
        [SerializeField] private TMP_Text previewCountText;
        [SerializeField] private TMP_Text hintCountText;

        [SerializeField] private Button swapButton;
        [SerializeField] private Button fixButton;
        [SerializeField] private TMP_Text swapCountText;
        [SerializeField] private TMP_Text fixCountText;

        private void RefreshPowerupCounts()
        {
            var save = SaveManager.Instance;
            if (save == null) return;
            if (undoCountText != null) undoCountText.text = save.PowerupCount(Powerup.Undo).ToString();
            if (previewCountText != null) previewCountText.text = save.PowerupCount(Powerup.Preview).ToString();
            if (swapCountText != null) swapCountText.text = save.PowerupCount(Powerup.Swap).ToString();
            if (fixCountText != null) fixCountText.text = save.PowerupCount(Powerup.Fix).ToString();
            if (hintCountText != null) hintCountText.text = save.PowerupCount(Powerup.Hint).ToString();
        }

        private void UseUndo()
        {
            if (!PowerupAllowed(Powerup.Undo)) return;
            if (!BoardManager.Instance.CanUndo)
            { SetPowerupStatus("Make a move before using Undo."); return; }
            if (!BoardManager.Instance.TryUndo()) OpenPowerupShop(Powerup.Undo);
            else SetPowerupStatus("Move undone.");
        }

        private void UseHint()
        {
            if (!PowerupAllowed(Powerup.Hint)) return;
            if (!BoardManager.Instance.CanHint) return;
            if (!BoardManager.Instance.TryHint()) OpenPowerupShop(Powerup.Hint);
            else SetPowerupStatus("Highlighted tile and destination.");
        }

        private void SelectPowerup(Powerup type)
        {
            if (!PowerupAllowed(type)) return;
            if (!BoardManager.Instance.CanInteract) return;
            if (SaveManager.Instance.PowerupCount(type) <= 0) { OpenPowerupShop(type); return; }
            BoardManager.Instance.SelectPowerup(type);
            SetPowerupStatus(type == Powerup.Swap ? "Tap two tiles to swap. Tap Swap again to cancel."
                : "Tap a misplaced tile to put it in place. Tap Fix again to cancel.");
        }

        [SerializeField, Min(.1f)] private float minimumPreviewSeconds = 2f;
        private float previewShownAt;
        private Coroutine previewCloseRoutine;

        private void BindPreview()
        {
            if (previewButton == null)
            {
                foreach (var child in GetComponentsInChildren<Transform>(true))
                    if (child.name.Equals("Btn_Preview", System.StringComparison.OrdinalIgnoreCase))
                    {
                        previewButton = child.GetComponent<PreviewHoldButton>();
                        if (previewButton == null) previewButton = child.gameObject.AddComponent<PreviewHoldButton>();
                        break;
                    }
            }
            if (previewImage != null)
            {
                // Support both Panel > Image and the manually edited Image > Frame layout.
                if (previewPanel == null || previewPanel.transform.IsChildOf(previewImage.transform))
                    previewPanel = previewImage.gameObject;
                foreach (var graphic in previewPanel.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;
            }
            if (previewButton != null)
            {
                previewButton.OnHoldStart -= BeginPreview;
                previewButton.OnHoldEnd -= EndPreview;
                previewButton.OnHoldStart += BeginPreview;
                previewButton.OnHoldEnd += EndPreview;
            }
            HidePreview();
        }

        private void HidePreview()
        {
            if (previewCloseRoutine != null) StopCoroutine(previewCloseRoutine);
            previewCloseRoutine = null;
            if (previewPanel != null) previewPanel.SetActive(false);
        }

        private void EndPreview()
        {
            if (previewPanel == null || !previewPanel.activeSelf) return;
            if (previewCloseRoutine != null) StopCoroutine(previewCloseRoutine);
            previewCloseRoutine = StartCoroutine(ClosePreviewAfterMinimum());
        }

        private System.Collections.IEnumerator ClosePreviewAfterMinimum()
        {
            float remaining = minimumPreviewSeconds - (Time.unscaledTime - previewShownAt);
            if (remaining > 0) yield return new WaitForSecondsRealtime(remaining);
            previewCloseRoutine = null;
            if (previewPanel != null) previewPanel.SetActive(false);
        }

        private void BeginPreview()
        {
            if (!PowerupAllowed(Powerup.Preview)) return;
            if (!BoardManager.Instance.CanInteract || previewPanel == null || previewImage == null) return;
            if (previewImage.texture == null) { SetPowerupStatus("Preview image is still loading."); return; }
            if (previewPanel.activeSelf)
            {
                if (previewCloseRoutine != null) StopCoroutine(previewCloseRoutine);
                previewCloseRoutine = null;
                return;
            }
            if (!SaveManager.Instance.ConsumePowerup(Powerup.Preview))
            { OpenPowerupShop(Powerup.Preview); return; }
            BoardManager.Instance.CancelPowerup();
            previewShownAt = Time.unscaledTime;
            previewImage.gameObject.SetActive(true);
            previewPanel.SetActive(true);
            SetPowerupStatus("");
        }

        private void OpenPowerupShop(Powerup type)
        {
            HidePreview();
            BoardManager.Instance.CancelPowerup();
            UIManager.Instance.ShowEconomy("No " + type + " uses left. Buy a use below.");
        }

        private void SetPowerupStatus(string value)
        {
            if (powerupStatus != null) powerupStatus.text = value;
        }

        [Header("HUD")]
        [SerializeField] private TMP_Text  moveCountText;
        [SerializeField] private TMP_Text  timerText;
        [SerializeField] private Button    pauseButton;

        [Tooltip("Optional text format, for example Moves    {0}. Leave empty to preserve the scene text and replace its last number.")]
        [SerializeField] private string moveCountFormat = "";
        private string resolvedMoveFormat;

        private void Awake()
        {
            BindAdditionalHud();
            BindPreview();
            resolvedMoveFormat = moveCountFormat;
            if (!string.IsNullOrEmpty(resolvedMoveFormat)) return;
            string sceneText = moveCountText.text;
            var numbers = System.Text.RegularExpressions.Regex.Matches(sceneText, @"\d+");
            if (numbers.Count > 0)
            {
                var number = numbers[numbers.Count - 1];
                resolvedMoveFormat = sceneText.Substring(0, number.Index) + "{0}"
                    + sceneText.Substring(number.Index + number.Length);
            }
            else resolvedMoveFormat = sceneText + " {0}";
        }

        [Header("Preview")]
        [SerializeField] private PreviewHoldButton previewButton;   // custom hold-button
        [SerializeField] private RawImage          previewImage;
        [SerializeField] private GameObject        previewPanel;

        // ─────────────────────────────────────────────────────────────────────────
        private void OnEnable()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.OnDataSaved += RefreshAdditionalHud;
            RefreshAdditionalHud();
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnMoveCountChanged += RefreshMoves;
            GameManager.Instance.OnTimeChanged      += RefreshTimer;
            GameManager.Instance.OnLevelWon         += OnWin;
        }

        private void OnDisable()
        {
            HidePreview();
            if (SaveManager.Instance != null) SaveManager.Instance.OnDataSaved -= RefreshAdditionalHud;
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnMoveCountChanged -= RefreshMoves;
            GameManager.Instance.OnTimeChanged      -= RefreshTimer;
            GameManager.Instance.OnLevelWon         -= OnWin;
        }

        private void Start()
        {
            pauseButton.onClick.AddListener(OnPause);
            if (settingsButton != null) settingsButton.onClick.AddListener(() => UIManager.Instance.ShowGameplaySettings());
            HidePreview();
            if (swapButton != null) swapButton.onClick.AddListener(() => SelectPowerup(Powerup.Swap));
            if (fixButton != null) fixButton.onClick.AddListener(() => SelectPowerup(Powerup.Fix));
            if (undoButton != null) undoButton.onClick.AddListener(UseUndo);
            if (hintButton != null) hintButton.onClick.AddListener(UseHint);


        }

        // ── Public ───────────────────────────────────────────────────────────────

        private bool PowerupAllowed(Powerup type)
        {
            if (ChallengeRuntime.Instance == null || ChallengeRuntime.Instance.AllowsPowerup(type)) return true;
            SetPowerupStatus(type + " is disabled for this challenge.");
            return false;
        }
        public void ShowChallengeReference(bool show)
        {
            HidePreview();
            if (show && previewPanel != null) { previewImage.gameObject.SetActive(true); previewPanel.SetActive(true); }
        }
        public void ShowChallengeHud(string title,float seconds)
        {
            if (levelNumberText != null) levelNumberText.text = title;
            RefreshTimer(seconds);
        }
        public void SetPreviewTexture(Texture2D tex) => previewImage.texture = tex;

        public void ResetUI()
        {
            RefreshAdditionalHud();
            SetPowerupStatus("");
            RefreshMoves(0);
            RefreshTimer(0f);
            HidePreview();
        }

        // ── Callbacks ────────────────────────────────────────────────────────────

        private void RefreshMoves(int moves) =>
            moveCountText.text = resolvedMoveFormat.Replace("{0}", HudNumber.Format(moves));

        private void RefreshTimer(float time)
        {
            int m = (int)(time / 60), s = (int)(time % 60);
            timerText.text = $"{m:D2}:{s:D2}";
        }

        private void OnPause()
        {
            if (ChallengeRuntime.Instance != null && ChallengeRuntime.Instance.Preparing) return;
            AudioManager.Instance.PlayButtonClick();
            GameManager.Instance.PauseGame();
            UIManager.Instance.ShowPausePopup();
        }

        private void OnWin(int stars, int moves, float time, bool newMode) =>
            UIManager.Instance.ShowWinPopup(stars, moves, time, newMode);
    }

    // ─────────────────────────────────────────────────────────────────────────────
}
