using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	[ExecuteAlways]
	public class LevelButtonUI : MonoBehaviour
	{
		[SerializeField]
		private Button button;

		[SerializeField]
		private TMP_Text levelNumberText;

		[SerializeField]
		private Image[] starImages;

		[SerializeField]
		private Color starFilledColor = Color.yellow;

		[SerializeField]
		private Color starEmptyColor = new Color(0.3f, 0.3f, 0.3f, 1f);

		[SerializeField]
		private Image lockIcon;

		[SerializeField]
		private Image buttonBg;

		[SerializeField]
		private Color unlockedColor = Color.white;

		[SerializeField]
		private Color lockedColor = new Color(0.5f, 0.5f, 0.5f, 1f);

		[SerializeField]
		[HideInInspector]
		private bool honeywoodStyleInstalled;

		[SerializeField]
		[HideInInspector]
		private bool amberStyleInstalled;

		private int _levelIndex;

		private GameMode _mode;

		private static TMP_FontAsset numberFont;

		private static Material numberMaterial;

		private void OnEnable()
		{
			ApplyTileStyle();
		}

		public void ApplyTileStyle()
		{
			if (levelNumberText == null)
			{
				return;
			}
			if (numberFont == null)
			{
				numberFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Bangers SDF");
				if (numberFont != null)
				{
					numberFont.TryAddCharacters("0123456789");
				}
			}
			if (numberMaterial == null)
			{
				numberMaterial = Resources.Load<Material>("Level Number Brown Outline");
			}
			if (numberFont == null || numberFont.material == null)
			{
				return;
			}
			levelNumberText.font = numberFont;
			levelNumberText.fontSharedMaterial = ((numberMaterial != null && numberMaterial.mainTexture == numberFont.atlasTexture) ? numberMaterial : numberFont.material);
			levelNumberText.overflowMode = TextOverflowModes.Overflow;
			levelNumberText.color = Color.white;
			levelNumberText.fontStyle = FontStyles.Normal;
			levelNumberText.alignment = TextAlignmentOptions.Center;
			levelNumberText.fontSize = 112f;
			levelNumberText.enableAutoSizing = true;
			levelNumberText.fontSizeMin = 24f;
			levelNumberText.fontSizeMax = 112f;
			Place(levelNumberText.rectTransform, 0.12f, 0.49f, 0.88f, 0.92f);
			for (int i = 0; i < starImages.Length; i++)
			{
				if (!(starImages[i] == null))
				{
					float num = 0.16f + (float)i * 0.235f;
					Place(starImages[i].rectTransform, num, 0.21f, num + 0.21f, 0.42f);
					starImages[i].preserveAspect = true;
				}
			}
			if (lockIcon != null)
			{
				Place(lockIcon.rectTransform, 0.36f, 0.17f, 0.64f, 0.45f);
			}
		}

		private static void Place(RectTransform rect, float left, float bottom, float right, float top)
		{
			rect.anchorMin = new Vector2(left, bottom);
			rect.anchorMax = new Vector2(right, top);
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
		}

		public void Setup(int levelIndex, GameMode mode, LevelSave save)
		{
			Image image = button.GetComponent<Image>();
			if (image == null)
			{
				image = button.gameObject.AddComponent<Image>();
				image.color = Color.clear;
			}
			image.raycastTarget = true;
			button.targetGraphic = ((buttonBg != null) ? buttonBg : image);
			_levelIndex = levelIndex;
			_mode = mode;
			bool flag = !save.unlocked;
			button.interactable = !flag;
			if (buttonBg != null)
			{
				buttonBg.color = (flag ? lockedColor : unlockedColor);
			}
			if (lockIcon != null)
			{
				lockIcon.gameObject.SetActive(flag);
			}
			levelNumberText.text = (levelIndex + 1).ToString();
			for (int i = 0; i < starImages.Length; i++)
			{
				if (starImages[i] != null)
				{
					starImages[i].gameObject.SetActive(!flag || lockIcon == null);
					starImages[i].color = ((i < save.stars) ? starFilledColor : starEmptyColor);
				}
			}
			button.onClick.RemoveAllListeners();
			button.onClick.AddListener(OnClicked);
		}

		private void OnClicked()
		{
			AudioManager.Instance.PlayButtonClick();
			LevelController.Instance.LoadLevel(_mode, _levelIndex);
		}
	}
}
