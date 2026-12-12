using System;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class AudioManager : MonoBehaviour
	{
		[Header("Audio Sources")]
		[SerializeField]
		private AudioSource sfxSource;

		[SerializeField]
		private AudioSource musicSource;

		[Header("SFX Clips")]
		[SerializeField]
		private AudioClip tileSlideClip;

		[SerializeField]
		private AudioClip winClip;

		[SerializeField]
		private AudioClip buttonClickClip;

		[SerializeField]
		private AudioClip unlockClip;

		[SerializeField]
		private AudioClip errorClip;

		[Tooltip("Cheerful victory jingle override; empty uses the built-in melody.")]
		[SerializeField]
		private AudioClip victoryJingle;

		[SerializeField]
		private bool useVictoryJingle = true;

		[Header("Music")]
		[SerializeField]
		private AudioClip backgroundMusic;

		public static AudioManager Instance { get; private set; }

		private void Awake()
		{
			if (Instance != null)
			{
				UnityEngine.Object.Destroy(base.gameObject);
			}
			else
			{
				Instance = this;
			}
		}

		private void Start()
		{
			if (buttonClickClip == null)
			{
				buttonClickClip = MakeTone("Soft Button Click", 0.045f, 1250f, 780f, 0.22f);
			}
			if (tileSlideClip == null)
			{
				tileSlideClip = MakeTone("Soft Tile Move", 0.11f, 520f, 260f, 0.18f);
			}
			if (errorClip == null)
			{
				errorClip = MakeTone("Invalid Tile Tap", 0.16f, 240f, 110f, 0.22f);
			}
			if (victoryJingle == null)
			{
				victoryJingle = MakeVictoryJingle();
			}
			ApplySettings();
			if (backgroundMusic != null)
			{
				musicSource.clip = backgroundMusic;
				musicSource.loop = true;
				musicSource.Play();
			}
			Button[] array = UnityEngine.Object.FindObjectsOfType<Button>(includeInactive: true);
			for (int i = 0; i < array.Length; i++)
			{
				array[i].onClick.AddListener(PlayButtonClick);
			}
		}

		private static AudioClip MakeTone(string name, float duration, float fromHz, float toHz, float volume)
		{
			int num = Mathf.CeilToInt(22050f * duration);
			float[] array = new float[num];
			float num2 = 0f;
			for (int i = 0; i < num; i++)
			{
				float num3 = (float)i / 22050f / duration;
				num2 += MathF.PI * 2f * Mathf.Lerp(fromHz, toHz, num3) / 22050f;
				float num4 = Mathf.Pow(1f - num3, 3f);
				array[i] = Mathf.Sin(num2) * num4 * volume;
			}
			AudioClip audioClip = AudioClip.Create(name, num, 1, 22050, stream: false);
			audioClip.SetData(array, 0);
			return audioClip;
		}

		private static AudioClip MakeVictoryJingle()
		{
			float[] array = new float[66150];
			float[] array2 = new float[6] { 523.25f, 659.25f, 783.99f, 1046.5f, 987.77f, 1046.5f };
			float[] array3 = new float[6] { 0f, 0.16f, 0.32f, 0.52f, 0.76f, 0.94f };
			for (int i = 0; i < array2.Length + 3; i++)
			{
				float num = ((i < array2.Length) ? array2[i] : (new float[3] { 261.63f, 329.63f, 392f })[i - array2.Length]);
				float num2 = ((i < array2.Length) ? array3[i] : 0.94f);
				float num3 = ((i < array2.Length - 1) ? 0.65f : 1.8f);
				for (int j = 0; j < (int)(num3 * 22050f); j++)
				{
					int num4 = (int)(num2 * 22050f) + j;
					if (num4 >= array.Length)
					{
						break;
					}
					float num5 = (float)j / 22050f;
					float num6 = Mathf.Min(1f, num5 / 0.008f) * Mathf.Exp(-4f * num5 / num3) * Mathf.Clamp01((num3 - num5) / 0.08f);
					float num7 = MathF.PI * 2f * num * num5;
					array[num4] += (Mathf.Sin(num7) + 0.22f * Mathf.Sin(num7 * 2f) + 0.08f * Mathf.Sin(num7 * 3f)) * num6 * 0.14f;
				}
			}
			AudioClip audioClip = AudioClip.Create("SLIDOO Cheerful Victory", array.Length, 1, 22050, stream: false);
			audioClip.SetData(array, 0);
			return audioClip;
		}

		public void ApplySettings()
		{
			GameSaveData data = SaveManager.Instance.Data;
			sfxSource.mute = !data.soundEnabled;
			musicSource.mute = !data.musicEnabled;
		}

		public void SetSoundEnabled(bool on)
		{
			SaveManager.Instance.Data.soundEnabled = on;
			sfxSource.mute = !on;
			SaveManager.Instance.SaveData();
		}

		public void SetMusicEnabled(bool on)
		{
			SaveManager.Instance.Data.musicEnabled = on;
			musicSource.mute = !on;
			SaveManager.Instance.SaveData();
		}

		public void PlayTileSlide()
		{
			Play(tileSlideClip);
		}

		public void PlayWin()
		{
			Play(useVictoryJingle ? victoryJingle : winClip);
		}

		public void PlayButtonClick()
		{
			Play(buttonClickClip);
		}

		public void PlayUnlock()
		{
			Play(unlockClip);
		}

		public void PlayError()
		{
			Play(errorClip);
		}

		private void Play(AudioClip clip)
		{
			if (clip != null)
			{
				sfxSource.PlayOneShot(clip);
			}
		}
	}
}
