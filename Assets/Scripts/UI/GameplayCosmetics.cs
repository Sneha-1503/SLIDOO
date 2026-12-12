using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class GameplayCosmetics : MonoBehaviour
	{
		[SerializeField]
		private Image boardFrame;

		[SerializeField]
		private Image background;

		[SerializeField]
		private Sprite[] frames;

		[SerializeField]
		private Sprite[] backgrounds;

		[SerializeField]
		private Sprite defaultFrame;

		[SerializeField]
		private Sprite defaultBackground;

		[Tooltip("Use the background Image's scene-assigned sprite as the default when gameplay first loads.")]
		[SerializeField]
		private bool useSceneBackgroundAsDefault = true;

		private void Awake()
		{
			if (useSceneBackgroundAsDefault && background != null && background.sprite != null)
			{
				defaultBackground = background.sprite;
			}
		}

		private void OnEnable()
		{
			if (!(SaveManager.Instance == null))
			{
				SaveManager.Instance.OnDataSaved += Apply;
				Apply();
			}
		}

		private void OnDisable()
		{
			if (SaveManager.Instance != null)
			{
				SaveManager.Instance.OnDataSaved -= Apply;
			}
		}

		private void Apply()
		{
			EconomyState economy = SaveManager.Instance.Data.economy;
			if (boardFrame != null)
			{
				boardFrame.sprite = ((economy.equippedFrame >= 0 && economy.equippedFrame < frames.Length) ? frames[economy.equippedFrame] : defaultFrame);
			}
			if (background != null)
			{
				background.sprite = ((backgrounds != null && economy.equippedBackground >= 0 && economy.equippedBackground < backgrounds.Length && backgrounds[economy.equippedBackground] != null) ? backgrounds[economy.equippedBackground] : defaultBackground);
			}
		}
	}
}
