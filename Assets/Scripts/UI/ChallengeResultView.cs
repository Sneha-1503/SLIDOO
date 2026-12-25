using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public sealed class ChallengeResultView : MonoBehaviour
    {
        public Image badge, rewardPlate;
        public Sprite trophy, stopwatch, puzzle, memory, flag, warning;
        public Sprite gold, cream;
        public RectTransform rays, primary;
        public TMP_Text challenge, moves, time, reward, details;
        public GameObject coin;
        [Range(.15f,.8f)] public float entrance = .42f;
        [Range(0,30)] public float raySpeed = 11;
        private bool celebrate, animate;
        private float start;
        private Vector3 badgeScale, actionScale;
        private Quaternion rayRotation;

        void OnEnable()
        {
            badgeScale = badge.transform.localScale;
            actionScale = primary.localScale;
            rayRotation = rays.localRotation;
            start = Time.unscaledTime;
            animate = Application.isPlaying && SaveManager.Instance?.Data?.worldMeta?.reducedMotion != true;
        }

        void OnDisable()
        {
            if (badge) badge.transform.localScale = badgeScale;
            if (primary) primary.localScale = actionScale;
            if (rays) rays.localRotation = rayRotation;
        }

        public void Display(bool success, ChallengeKind kind, string mode, int lives, int moveCount,
            float elapsed, int earned, string reason)
        {
            celebrate = success;
            bool marathon = kind == ChallengeKind.Marathon;
            challenge.text = marathon ? $"{mode}   |   Lives {lives}/3" : mode;
            moves.text = moveCount.ToString();
            time.text = $"{elapsed:0.0}s";
            badge.sprite = success ? trophy : earned < 0 ? warning : kind switch
            {
                ChallengeKind.TimeRush => stopwatch,
                ChallengeKind.MoveMaster => puzzle,
                ChallengeKind.MemoryMaster => memory,
                _ => flag
            };
            rays.gameObject.SetActive(success);
            rewardPlate.sprite = success ? gold : cream;
            coin.SetActive(success);
            reward.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, success ? 260 : 455);
            reward.text = success ? $"+{earned} coins" : earned < 0 ? "Check device storage" : marathon ? "Previous rewards kept" : "No coins this round";
            if (success)
                details.text = earned == 0 ? "No coins earned this time." : "Includes any mission coins earned.";
            else
                details.text = reason;
        }

        void Update()
        {
            if (!animate) return;
            float age = Time.unscaledTime - start;
            float t = Mathf.Clamp01(age / Mathf.Max(.1f,entrance));
            float u = 1 - t;
            float scale = celebrate ? 1 + u*u*(2.4f-3.4f*u) : Mathf.SmoothStep(.72f,1,t);
            badge.transform.localScale = badgeScale * scale;
            if (celebrate) rays.localRotation = rayRotation * Quaternion.Euler(0,0,age*raySpeed);
            float pulse = Mathf.Clamp01((age - entrance) / .55f);
            primary.localScale = actionScale * (1 + .06f * Mathf.Sin(pulse * Mathf.PI));
            if (!celebrate && pulse >= 1) animate = false;
        }
    }
}
