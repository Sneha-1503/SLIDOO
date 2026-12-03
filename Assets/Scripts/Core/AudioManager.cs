using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    /// <summary>
    /// Central audio hub: SFX one-shots + looping background music.
    /// Assign clips in the Inspector. Call Play* methods from anywhere.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource musicSource;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip tileSlideClip;
        [SerializeField] private AudioClip winClip;
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip unlockClip;
        [SerializeField] private AudioClip errorClip;        // tap on non-moveable tile

        [Header("Music")]
        [SerializeField] private AudioClip backgroundMusic;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            if (buttonClickClip == null) buttonClickClip = MakeTone("Soft Button Click", 0.045f, 1250f, 780f, 0.22f);
            if (tileSlideClip == null) tileSlideClip = MakeTone("Soft Tile Move", 0.11f, 520f, 260f, 0.18f);
            ApplySettings();
            if (backgroundMusic != null)
            {
                musicSource.clip = backgroundMusic;
                musicSource.loop = true;
                musicSource.Play();
            }
            foreach (var button in FindObjectsOfType<Button>(true))
                button.onClick.AddListener(PlayButtonClick);
        }

        private static AudioClip MakeTone(string name, float duration, float fromHz, float toHz, float volume)
        {
            const int rate = 22050;
            int count = Mathf.CeilToInt(rate * duration);
            var samples = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float progress = t / duration;
                phase += 2f * Mathf.PI * Mathf.Lerp(fromHz, toHz, progress) / rate;
                float envelope = Mathf.Pow(1f - progress, 3f);
                samples[i] = Mathf.Sin(phase) * envelope * volume;
            }
            var clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // ── Apply saved settings ─────────────────────────────────────────────────
        public void ApplySettings()
        {
            var d = SaveManager.Instance.Data;
            sfxSource.mute   = !d.soundEnabled;
            musicSource.mute = !d.musicEnabled;
        }

        // ── Setters (also persist immediately) ───────────────────────────────────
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

        // ── Play helpers ─────────────────────────────────────────────────────────
        public void PlayTileSlide()   => Play(tileSlideClip);
        public void PlayWin()         => Play(winClip);
        public void PlayButtonClick() => Play(buttonClickClip);
        public void PlayUnlock()      => Play(unlockClip);
        public void PlayError()       => Play(errorClip);

        private void Play(AudioClip clip)
        {
            if (clip != null) sfxSource.PlayOneShot(clip);
        }
    }
}

