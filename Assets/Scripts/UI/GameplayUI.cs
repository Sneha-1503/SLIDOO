using System;
using System.Collections;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class GameplayUI : MonoBehaviour
	{
		[Header("Additional HUD")]
		[SerializeField]
		private TMP_Text levelNumberText;

		[SerializeField]
		private TMP_Text coinsCountText;

		[SerializeField]
		private Button settingsButton;

		[SerializeField]
		private string levelNumberFormat = "Level {0}";

		[SerializeField]
		[HideInInspector]
		private bool levelLabelConfigured;

		[Header("Powerups")]
		[SerializeField]
		private Button undoButton;

		[SerializeField]
		private Button hintButton;

		[SerializeField]
		private TMP_Text powerupStatus;

		[SerializeField]
		private TMP_Text undoCountText;

		[SerializeField]
		private TMP_Text previewCountText;

		[SerializeField]
		private TMP_Text hintCountText;

		[SerializeField]
		private Button swapButton;

		[SerializeField]
		private Button fixButton;

		[SerializeField]
		private TMP_Text swapCountText;

		[SerializeField]
		private TMP_Text fixCountText;

		[SerializeField]
		[Min(0.1f)]
		private float minimumPreviewSeconds = 2f;

		private float previewShownAt;

		private Coroutine previewCloseRoutine;

		[Header("HUD")]
		[SerializeField]
		private TMP_Text moveCountText;

		[SerializeField]
		private TMP_Text timerText;

		[SerializeField]
		private Button pauseButton;

		[Tooltip("Optional text format, for example Moves    {0}. Leave empty to preserve the scene text and replace its last number.")]
		[SerializeField]
		private string moveCountFormat = "";

		private string resolvedMoveFormat;

		[Header("Preview")]
		[SerializeField]
		private PreviewHoldButton previewButton;

		[SerializeField]
		private RawImage previewImage;

		[SerializeField]
		private GameObject previewPanel;

		public void BindAdditionalHud()
		{
			Transform[] componentsInChildren = GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform in componentsInChildren)
			{
				if (coinsCountText == null && transform.name == "coins_count")
				{
					coinsCountText = transform.GetComponent<TMP_Text>();
				}
				if (levelNumberText == null && transform.name == "level_no")
				{
					levelNumberText = transform.GetComponentInChildren<TMP_Text>(includeInactive: true);
				}
				if (settingsButton == null && transform.name.Equals("setting", StringComparison.OrdinalIgnoreCase))
				{
					settingsButton = transform.GetComponent<Button>();
					if (settingsButton == null)
					{
						settingsButton = transform.gameObject.AddComponent<Button>();
					}
					Image component = transform.GetComponent<Image>();
					if (component != null)
					{
						component.raycastTarget = true;
						settingsButton.targetGraphic = component;
					}
				}
			}
		}

		private void RefreshAdditionalHud()
		{
			RefreshPowerupCounts();
			if (levelNumberText != null && GameManager.Instance != null &&
				(!ChallengeRuntime.Instance || !ChallengeRuntime.Instance.Active))
			{
				string text = ((string.IsNullOrWhiteSpace(levelNumberFormat) || !levelNumberFormat.Contains("{0}") || levelNumberFormat == "{0}") ? "Level {0}" : levelNumberFormat);
				levelNumberText.text = text.Replace("{0}", (GameManager.Instance.CurrentLevelIndex + 1).ToString());
			}
			if (coinsCountText != null && SaveManager.Instance != null)
			{
				coinsCountText.text = HudNumber.Format(SaveManager.Instance.Data.coins);
			}
		}

		private void RefreshPowerupCounts()
		{
			SaveManager instance = SaveManager.Instance;
			if (!(instance == null))
			{
				if (undoCountText != null)
				{
					undoCountText.text = instance.PowerupCount(Powerup.Undo).ToString();
				}
				if (previewCountText != null)
				{
					previewCountText.text = instance.PowerupCount(Powerup.Preview).ToString();
				}
				if (swapCountText != null)
				{
					swapCountText.text = instance.PowerupCount(Powerup.Swap).ToString();
				}
				if (fixCountText != null)
				{
					fixCountText.text = instance.PowerupCount(Powerup.Fix).ToString();
				}
				if (hintCountText != null)
				{
					hintCountText.text = instance.PowerupCount(Powerup.Hint).ToString();
				}
			}
		}

		private void UseUndo()
		{
			if (PowerupAllowed(Powerup.Undo))
			{
				if (!BoardManager.Instance.CanUndo)
				{
					SetPowerupStatus("Make a move before using Undo.");
				}
				else if (!BoardManager.Instance.TryUndo())
				{
					OpenPowerupShop(Powerup.Undo);
				}
				else
				{
					SetPowerupStatus("Move undone.");
				}
			}
		}

		private void UseHint()
		{
			if (PowerupAllowed(Powerup.Hint) && BoardManager.Instance.CanHint)
			{
				if (!BoardManager.Instance.TryHint())
				{
					OpenPowerupShop(Powerup.Hint);
				}
				else
				{
					SetPowerupStatus("Highlighted tile and destination.");
				}
			}
		}

		private void SelectPowerup(Powerup type)
		{
			if (PowerupAllowed(type) && BoardManager.Instance.CanInteract)
			{
				if (SaveManager.Instance.PowerupCount(type) <= 0)
				{
					OpenPowerupShop(type);
					return;
				}
				BoardManager.Instance.SelectPowerup(type);
				SetPowerupStatus((type == Powerup.Swap) ? "Tap two tiles to swap. Tap Swap again to cancel." : "Tap a misplaced tile to put it in place. Tap Fix again to cancel.");
			}
		}

		private void BindPreview()
		{
			if (previewButton == null)
			{
				Transform[] componentsInChildren = GetComponentsInChildren<Transform>(includeInactive: true);
				foreach (Transform transform in componentsInChildren)
				{
					if (transform.name.Equals("Btn_Preview", StringComparison.OrdinalIgnoreCase))
					{
						previewButton = transform.GetComponent<PreviewHoldButton>();
						if (previewButton == null)
						{
							previewButton = transform.gameObject.AddComponent<PreviewHoldButton>();
						}
						break;
					}
				}
			}
			if (previewImage != null)
			{
				if (previewPanel == null || previewPanel.transform.IsChildOf(previewImage.transform))
				{
					previewPanel = previewImage.gameObject;
				}
				Graphic[] componentsInChildren2 = previewPanel.GetComponentsInChildren<Graphic>(includeInactive: true);
				for (int i = 0; i < componentsInChildren2.Length; i++)
				{
					componentsInChildren2[i].raycastTarget = false;
				}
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
			if (previewCloseRoutine != null)
			{
				StopCoroutine(previewCloseRoutine);
			}
			previewCloseRoutine = null;
			if (previewPanel != null)
			{
				previewPanel.SetActive(value: false);
			}
		}

		private void EndPreview()
		{
			if (!(previewPanel == null) && previewPanel.activeSelf)
			{
				if (previewCloseRoutine != null)
				{
					StopCoroutine(previewCloseRoutine);
				}
				previewCloseRoutine = StartCoroutine(ClosePreviewAfterMinimum());
			}
		}

		private IEnumerator ClosePreviewAfterMinimum()
		{
			float num = minimumPreviewSeconds - (Time.unscaledTime - previewShownAt);
			if (num > 0f)
			{
				yield return new WaitForSecondsRealtime(num);
			}
			previewCloseRoutine = null;
			if (previewPanel != null)
			{
				previewPanel.SetActive(value: false);
			}
		}

		private void BeginPreview()
		{
			if (!PowerupAllowed(Powerup.Preview) || !BoardManager.Instance.CanInteract || previewPanel == null || previewImage == null)
			{
				return;
			}
			if (previewImage.texture == null)
			{
				SetPowerupStatus("Preview image is still loading.");
			}
			else if (previewPanel.activeSelf)
			{
				if (previewCloseRoutine != null)
				{
					StopCoroutine(previewCloseRoutine);
				}
				previewCloseRoutine = null;
			}
			else if (!SaveManager.Instance.ConsumePowerup(Powerup.Preview))
			{
				OpenPowerupShop(Powerup.Preview);
			}
			else
			{
				BoardManager.Instance.CancelPowerup();
				previewShownAt = Time.unscaledTime;
				previewImage.gameObject.SetActive(value: true);
				previewPanel.SetActive(value: true);
				SetPowerupStatus("");
			}
		}

		private void OpenPowerupShop(Powerup type)
		{
			HidePreview();
			BoardManager.Instance.CancelPowerup();
			UIManager.Instance.ShowEconomy("No " + type.ToString() + " uses left. Buy a use below.");
		}

		private void SetPowerupStatus(string value)
		{
			if (powerupStatus != null)
			{
				powerupStatus.text = value;
			}
		}

		private void Awake()
		{
			BindAdditionalHud();
			BindPreview();
			resolvedMoveFormat = moveCountFormat;
			if (string.IsNullOrEmpty(resolvedMoveFormat))
			{
				string text = moveCountText.text;
				MatchCollection matchCollection = Regex.Matches(text, "\\d+");
				if (matchCollection.Count > 0)
				{
					Match match = matchCollection[matchCollection.Count - 1];
					resolvedMoveFormat = text.Substring(0, match.Index) + "{0}" + text.Substring(match.Index + match.Length);
				}
				else
				{
					resolvedMoveFormat = text + " {0}";
				}
			}
		}

		private void OnEnable()
		{
			if (SaveManager.Instance != null)
			{
				SaveManager.Instance.OnDataSaved += RefreshAdditionalHud;
			}
			RefreshAdditionalHud();
			if (!(GameManager.Instance == null))
			{
				GameManager.Instance.OnMoveCountChanged += RefreshMoves;
				GameManager.Instance.OnTimeChanged += RefreshNormalTimer;
				GameManager.Instance.OnLevelWon += OnWin;
			}
		}

		private void OnDisable()
		{
			HidePreview();
			if (SaveManager.Instance != null)
			{
				SaveManager.Instance.OnDataSaved -= RefreshAdditionalHud;
			}
			if (!(GameManager.Instance == null))
			{
				GameManager.Instance.OnMoveCountChanged -= RefreshMoves;
				GameManager.Instance.OnTimeChanged -= RefreshNormalTimer;
				GameManager.Instance.OnLevelWon -= OnWin;
			}
		}

		private void Start()
		{
			pauseButton.onClick.AddListener(OnPause);
			if (settingsButton != null)
			{
				settingsButton.onClick.AddListener(delegate
				{
					UIManager.Instance.ShowGameplaySettings();
				});
			}
			HidePreview();
			if (swapButton != null)
			{
				swapButton.onClick.AddListener(delegate
				{
					SelectPowerup(Powerup.Swap);
				});
			}
			if (fixButton != null)
			{
				fixButton.onClick.AddListener(delegate
				{
					SelectPowerup(Powerup.Fix);
				});
			}
			if (undoButton != null)
			{
				undoButton.onClick.AddListener(UseUndo);
			}
			if (hintButton != null)
			{
				hintButton.onClick.AddListener(UseHint);
			}
		}

		private bool PowerupAllowed(Powerup type)
		{
			if (ChallengeRuntime.Instance == null || ChallengeRuntime.Instance.AllowsPowerup(type))
			{
				return true;
			}
			SetPowerupStatus(type.ToString() + " is disabled for this challenge.");
			return false;
		}

		public void ShowChallengeReference(bool show)
		{
			HidePreview();
			if (show && previewPanel != null)
			{
				previewImage.gameObject.SetActive(value: true);
				previewPanel.SetActive(value: true);
			}
		}

		public void ShowChallengeHud(string title, float seconds)
		{
			if (levelNumberText != null)
			{
				levelNumberText.text = title;
			}
			RefreshTimer(seconds);
		}

		public void SetPreviewTexture(Texture2D tex)
		{
			previewImage.texture = tex;
		}

		public void ResetUI()
		{
			displayedSecond = -1;
			RefreshAdditionalHud();
			SetPowerupStatus("");
			RefreshMoves(0);
			RefreshTimer(0f);
			HidePreview();
		}

		private void RefreshMoves(int moves)
		{
			moveCountText.text = resolvedMoveFormat.Replace("{0}", HudNumber.Format(moves));
		}

		private int displayedSecond = -1;

		private void RefreshNormalTimer(float time)
		{
			if (!ChallengeRuntime.Instance || !ChallengeRuntime.Instance.Active) RefreshTimer(time);
		}

		private void RefreshTimer(float time)
		{
			if (displayedSecond == (int)time) return;
			displayedSecond = (int)time;
			int num = (int)(time / 60f);
			int num2 = (int)(time % 60f);
			timerText.text = $"{num:D2}:{num2:D2}";
		}

		private void OnPause()
		{
			if (!(ChallengeRuntime.Instance != null) || !ChallengeRuntime.Instance.Preparing)
			{
				AudioManager.Instance.PlayButtonClick();
				GameManager.Instance.PauseGame();
				UIManager.Instance.ShowPausePopup();
			}
		}

		private void OnWin(int stars, int moves, float time, bool newMode)
		{
			UIManager.Instance.ShowWinPopup(stars, moves, time, newMode);
		}
	}
}
