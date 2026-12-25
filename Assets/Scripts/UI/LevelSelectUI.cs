using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class LevelSelectUI : MonoBehaviour
	{
		[SerializeField]
		private Image[] modeHudImages;

		[SerializeField]
		private TMP_Text modeTitleText;

		[SerializeField]
		private TMP_Text levelCountText;

		[SerializeField]
		private LevelButtonUI[] levelButtons;

		[SerializeField]
		private Button backButton;

		[SerializeField]
		private Button controlsButton;

		private GameMode _currentMode;

		private ScrollRect levelScroll;
		[SerializeField, Range(.3f, 1.2f)] private float tileRevealSeconds = .65f;
		private RectTransform revealing;
		private Vector3 originalScale;
		private Quaternion originalRotation;
		private Coroutine revealRoutine;

		public static LevelSelectUI Instance { get; private set; }

		private void Awake()
		{
			if (Instance != null)
			{
				UnityEngine.Object.Destroy(base.gameObject);
				return;
			}
			Instance = this;
			levelScroll = GetComponentInChildren<ScrollRect>(includeInactive: true);
			if (levelScroll != null)
			{
				RectTransform rectTransform = ((levelScroll.viewport != null) ? levelScroll.viewport : ((RectTransform)levelScroll.transform));
				Image image = rectTransform.GetComponent<Image>();
				if (image == null)
				{
					image = rectTransform.gameObject.AddComponent<Image>();
					image.color = Color.clear;
				}
				image.raycastTarget = true;
				levelScroll.horizontal = false;
				levelScroll.vertical = true;
				levelScroll.inertia = true;
				levelScroll.decelerationRate = 0.135f;
				levelScroll.elasticity = 0.12f;
				levelScroll.scrollSensitivity = 45f;
				levelScroll.movementType = ScrollRect.MovementType.Elastic;
			}
		}

		private void Start()
		{
			if (backButton != null)
			{
				backButton.onClick.AddListener(OnBack);
			}
			if (controlsButton != null)
			{
				controlsButton.onClick.AddListener(OnControls);
			}
		}

		public void ShowForMode(GameMode mode)
		{
			StopReveal();
			_currentMode = mode;
			UIManager.Instance.ShowScreen(UIScreen.LevelSelect);
			RefreshButtons();
			if (levelScroll != null)
			{
				Canvas.ForceUpdateCanvases();
				levelScroll.StopMovement();
				levelScroll.verticalNormalizedPosition = 1f;
			}
			var saves = SaveManager.Instance;
			int index = saves.LatestUnlock[(int)mode];
			if (index < 0 || index >= levelButtons.Length || !levelButtons[index]) return;
			saves.LatestUnlock[(int)mode] = -1;
			if (saves.Data.worldMeta?.reducedMotion == true) return;
			revealing = (RectTransform)levelButtons[index].transform;
			originalScale = revealing.localScale;
			originalRotation = revealing.localRotation;
			if (levelScroll && levelScroll.content)
			{
				var viewport = levelScroll.viewport ? levelScroll.viewport : (RectTransform)levelScroll.transform;
				float travel = levelScroll.content.rect.height - viewport.rect.height;
				float y = viewport.InverseTransformPoint(revealing.TransformPoint(revealing.rect.center)).y;
				if (travel > 0 && y - revealing.rect.height * .5f < viewport.rect.yMin)
					levelScroll.verticalNormalizedPosition = Mathf.Clamp01(1 - (viewport.rect.center.y - y) / travel);
			}
			revealRoutine = StartCoroutine(RevealTile());
		}

		private System.Collections.IEnumerator RevealTile()
		{
			float duration = Mathf.Max(.3f, tileRevealSeconds);
			for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
			{
				float t = elapsed / duration;
				float u = 1 - t;
				revealing.localScale = originalScale * (1 + u * u * (1.6f - 2.4f * u));
				revealing.localRotation = originalRotation * Quaternion.Euler(0, 0, -12 * u * Mathf.Cos(3 * Mathf.PI * t));
				yield return null;
			}
			revealRoutine = null;
			StopReveal();
		}

		private void OnDisable() => StopReveal();

		private void StopReveal()
		{
			if (revealRoutine != null) StopCoroutine(revealRoutine);
			revealRoutine = null;
			if (!revealing) return;
			revealing.localScale = originalScale;
			revealing.localRotation = originalRotation;
			revealing = null;
		}

		private void OnEnable()
		{
			RefreshButtons();
		}

		private void RefreshButtons()
		{
			if (SaveManager.Instance == null || SaveManager.Instance.Data == null)
			{
				return;
			}
			ModeSave modeSave = SaveManager.Instance.Data.modes[(int)_currentMode];
			if (modeHudImages != null)
			{
				for (int i = 0; i < modeHudImages.Length; i++)
				{
					if (modeHudImages[i] != null)
					{
						modeHudImages[i].gameObject.SetActive(i == (int)_currentMode);
					}
				}
			}
			if (modeTitleText != null)
			{
				bool flag = modeHudImages != null && (int)_currentMode < modeHudImages.Length && modeHudImages[(int)_currentMode] != null;
				modeTitleText.gameObject.SetActive(!flag);
				modeTitleText.text = ModeConfig.ModeNames[(int)_currentMode];
			}
			if (levelCountText != null)
			{
				int num = Array.FindLastIndex(modeSave.levels, (LevelSave level) => level.unlocked);
				levelCountText.text = $"Level {Mathf.Max(1, num + 1)} / {30}";
			}
			for (int num2 = 0; num2 < 30; num2++)
			{
				if (num2 < levelButtons.Length)
				{
					levelButtons[num2].Setup(num2, _currentMode, modeSave.levels[num2]);
				}
			}
		}

		private void OnBack()
		{
			AudioManager.Instance.PlayButtonClick();
			UIManager.Instance.ShowScreen(UIScreen.ModeSelect);
		}

		private void OnControls()
		{
			AudioManager.Instance.PlayButtonClick();
			UIManager.Instance.ShowControlSettings();
		}
	}
}
