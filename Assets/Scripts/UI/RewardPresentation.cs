using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public sealed class RewardPresentation : MonoBehaviour
    {
        [System.Serializable]
        public class Prize
        {
            public RectTransform tile;
            public Image icon;
            public TMP_Text amount, source;
        }

        public Button close;
        public RectTransform chest, rays;
        public RectTransform[] glints;
        public Sprite coins, unlock, hint;
        public Prize[] prizes;
        [Range(0, 45)] public float raySpeed = 12;
        [Range(0, .2f)] public float stagger = .09f;

        void Awake() => close.onClick.AddListener(Dismiss);
        void Dismiss()
        {
            if (UIManager.Instance) UIManager.Instance.HideReward();
        }

        public void Present(string message)
        {
            string[] lines = message.Split('\n');
            for (int i = 0; i < prizes.Length; i++)
            {
                var prize = prizes[i];
                prize.tile.gameObject.SetActive(i < lines.Length);
                if (i >= lines.Length) continue;
                var line = lines[i].Trim();
                int plus = line.LastIndexOf('+');
                var parts = plus >= 0 ? line.Substring(plus + 1).Split(' ') : null;
                if (parts != null && parts.Length == 2 && int.TryParse(parts[0], out int count)
                    && (parts[1] == "coins" || parts[1] == "Hint"))
                {
                    prize.icon.sprite = parts[1] == "coins" ? coins : hint;
                    prize.amount.text = "×" + count;
                    prize.source.text = line.Substring(0, plus).Trim();
                }
                else
                {
                    const string suffix = " mode unlocked!";
                    bool mode = line.EndsWith(suffix, System.StringComparison.Ordinal);
                    prize.icon.sprite = unlock;
                    prize.amount.text = mode ? line.Substring(0, line.Length - suffix.Length) : "Bonus";
                    prize.source.text = mode ? "Mode unlocked!" : line;
                }
            }
        }

        static float Pop(float t)
        {
            float u = 1 - Mathf.Clamp01(t);
            return 1 + u * u * (2.5f - 3.5f * u);
        }

        public void Sample(float seconds, float entrance, float exit, bool still)
        {
            float t = still ? 1 : seconds / entrance;
            float rise = Pop((t - .08f) / .83f);
            chest.localScale = Vector3.one * rise;
            chest.localRotation = Quaternion.Euler(0, 0, still ? 0 : Mathf.Sin(seconds * 15) * (1 - Mathf.Clamp01(t)) * 14);
            rays.localRotation = Quaternion.Euler(0, 0, still ? 0 : seconds * raySpeed);
            for (int i = 0; i < glints.Length; i++)
            {
                float pulse = still ? 1 : .68f + .32f * Mathf.Cos(seconds * 6 + i * 2.4f);
                glints[i].localScale = Vector3.one * (rise * pulse);
            }
            for (int i = 0; i < prizes.Length; i++)
            {
                float p = still ? 1 : Pop((seconds - entrance * .55f - i * stagger) / .29f);
                prizes[i].tile.localScale = Vector3.one * (p * (1 - .12f * exit));
            }
        }
    }
}
