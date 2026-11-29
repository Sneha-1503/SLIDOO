using UnityEngine;
using System.Collections.Generic;

namespace Slidoo
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Background Music")]
        [SerializeField] private AudioClip bgMusic;
        private AudioSource bgSource;

        [Header("SFX")]
        [SerializeField] private AudioClip tapClip;
        [SerializeField] private AudioClip slideClip;
        [SerializeField] private AudioClip swapClip;
        [SerializeField] private AudioClip dragClip;
        [SerializeField] private AudioClip tilePlaceClip;
        [SerializeField] private AudioClip puzzleCompleteClip;
        [SerializeField] private AudioClip buttonClickClip;

        private Dictionary<string, AudioClip> sfxMap;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Background music setup
            bgSource = gameObject.AddComponent<AudioSource>();
            bgSource.clip = bgMusic;
            bgSource.loop = true;
            bgSource.volume = 0.5f;
            if (bgMusic != null) bgSource.Play();

            sfxMap = new Dictionary<string, AudioClip>()
            {
                {"Tap", tapClip},
                {"Slide", slideClip},
                {"Swap", swapClip},
                {"Drag", dragClip},
                {"TilePlace", tilePlaceClip},
                {"PuzzleComplete", puzzleCompleteClip},
                {"ButtonClick", buttonClickClip}
            };
        }

        public void PlaySFX(string key)
        {
            if (sfxMap.TryGetValue(key, out var clip) && clip != null)
                AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position);
        }

        public void PlaySFX(string key, float volume)
        {
            if (sfxMap.TryGetValue(key, out var clip) && clip != null)
                AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, volume);
        }
    }
}
