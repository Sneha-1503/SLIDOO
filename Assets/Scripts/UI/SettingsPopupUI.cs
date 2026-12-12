using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class SettingsPopupUI : MonoBehaviour
	{
		[SerializeField]
		private Toggle soundToggle;

		[SerializeField]
		private Toggle musicToggle;

		[SerializeField]
		private Button closeButton;

		[Header("Gameplay settings")]
		[SerializeField]
		private bool gameplaySettings;

		[SerializeField]
		private Toggle vibrationToggle;

		[SerializeField]
		private Button controlButton;

		[Header("ON / OFF button appearance")]
		[SerializeField]
		private Sprite onSprite;

		[SerializeField]
		private Sprite offSprite;

		[SerializeField]
		[Range(0.8f, 1f)]
		private float pressScale = 0.9f;

		[SerializeField]
		[Min(0.01f)]
		private float animationDuration = 0.18f;

		private Coroutine soundAnimation;

		private Coroutine musicAnimation;

		private Vector3 soundScale;

		private Vector3 musicScale;

		private void Awake()
		{
			ConfigureInputs();
			soundScale = soundToggle.transform.localScale;
			musicScale = musicToggle.transform.localScale;
		}

		public void ConfigureInputs()
		{
			ConfigureToggle(soundToggle);
			ConfigureToggle(musicToggle);
			ConfigureToggle(vibrationToggle);
		}

		private void ConfigureToggle(Toggle toggle)
		{
			if (!(toggle == null))
			{
				Image image = toggle.GetComponent<Image>();
				if (image == null)
				{
					image = toggle.gameObject.AddComponent<Image>();
				}
				image.color = Color.white;
				image.preserveAspect = true;
				image.raycastTarget = true;
				image.sprite = (toggle.isOn ? onSprite : offSprite);
				Transform transform = toggle.transform.Find("Background");
				if (transform != null)
				{
					transform.gameObject.SetActive(value: false);
				}
				toggle.graphic = null;
				toggle.targetGraphic = image;
				toggle.transition = Selectable.Transition.None;
				toggle.interactable = true;
			}
		}

		private void SetStateImage(Toggle toggle)
		{
			toggle.GetComponent<Image>().sprite = (toggle.isOn ? onSprite : offSprite);
		}

		private IEnumerator AnimateState(Toggle toggle, Vector3 scale)
		{
			SetStateImage(toggle);
			float elapsed = 0f;
			while (elapsed < animationDuration)
			{
				float t = Mathf.Sin(MathF.PI * elapsed / animationDuration);
				toggle.transform.localScale = scale * Mathf.Lerp(1f, pressScale, t);
				elapsed += Time.unscaledDeltaTime;
				yield return null;
			}
			toggle.transform.localScale = scale;
		}

		private void OnDisable()
		{
			StopAllCoroutines();
			soundAnimation = (musicAnimation = null);
			soundToggle.transform.localScale = soundScale;
			musicToggle.transform.localScale = musicScale;
		}

		private void OnEnable()
		{
			if (!(SaveManager.Instance == null))
			{
				GameSaveData data = SaveManager.Instance.Data;
				soundToggle.SetIsOnWithoutNotify(data.soundEnabled);
				musicToggle.SetIsOnWithoutNotify(data.musicEnabled);
				SetStateImage(soundToggle);
				SetStateImage(musicToggle);
				if (vibrationToggle != null)
				{
					vibrationToggle.SetIsOnWithoutNotify(data.vibrationEnabled);
					SetStateImage(vibrationToggle);
				}
			}
		}

		private void Start()
		{
			soundToggle.onValueChanged.AddListener(OnSoundToggle);
			musicToggle.onValueChanged.AddListener(OnMusicToggle);
			closeButton.onClick.AddListener(OnClose);
			if (vibrationToggle != null)
			{
				vibrationToggle.onValueChanged.AddListener(delegate(bool on)
				{
					SaveManager.Instance.Data.vibrationEnabled = on;
					SaveManager.Instance.SaveData();
					SetStateImage(vibrationToggle);
				});
			}
			if (controlButton != null)
			{
				controlButton.onClick.AddListener(delegate
				{
					UIManager.Instance.ShowGameplayControls();
				});
			}
		}

		private void OnSoundToggle(bool on)
		{
			AudioManager.Instance.SetSoundEnabled(on);
			if (soundAnimation != null)
			{
				StopCoroutine(soundAnimation);
			}
			soundAnimation = StartCoroutine(AnimateState(soundToggle, soundScale));
		}

		private void OnMusicToggle(bool on)
		{
			AudioManager.Instance.SetMusicEnabled(on);
			if (musicAnimation != null)
			{
				StopCoroutine(musicAnimation);
			}
			musicAnimation = StartCoroutine(AnimateState(musicToggle, musicScale));
		}

		private void OnClose()
		{
			AudioManager.Instance.PlayButtonClick();
			if (gameplaySettings)
			{
				UIManager.Instance.HideGameplaySettings();
			}
			else
			{
				UIManager.Instance.HideSettingsPopup();
			}
		}
	}
}
