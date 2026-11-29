using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public class EconomyPopupUI : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private RectTransform wheel;
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private TMP_Text allowanceText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button spinButton;
        [SerializeField] private TMP_Text spinLabel;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button cosmeticsButton;
        [SerializeField] private Button backButton;
        [SerializeField] private GameObject rewardsPage;
        [SerializeField] private GameObject cosmeticsPage;
        [SerializeField] private Button[] buyPowerupButtons;
        [SerializeField] private TMP_Text[] buyPowerupLabels;
        [SerializeField] private Button[] frameButtons;
        [SerializeField] private TMP_Text[] frameLabels;
        [SerializeField] private Button[] backgroundButtons;
        [SerializeField] private TMP_Text[] backgroundLabels;
        [SerializeField, Min(.1f)] private float spinDuration = 2.8f;
        [SerializeField] private bool fitToScreen = true;
        [SerializeField] private bool spinOnly;
        private bool spinning;
        private static readonly string[] Rewards = { "100 coins", "2 Undo", "3 Preview", "1 Hint", "1 Undo + 1 Preview + 1 Hint" };
        private static readonly string[] FrameNames = { "Classic", "Bamboo", "Flowers", "Candy" };
        private static readonly string[] BackgroundNames = { "Default", "Beach", "Snow" };

        private void Start()
        {
            ConfigureMessageText();
            closeButton.onClick.AddListener(() => UIManager.Instance.HideEconomy());
            if (spinOnly)
            {
                spinButton.onClick.AddListener(Spin);
                return;
            }
            cosmeticsButton.onClick.AddListener(() => { rewardsPage.SetActive(false); cosmeticsPage.SetActive(true); });
            backButton.onClick.AddListener(() => { cosmeticsPage.SetActive(false); rewardsPage.SetActive(true); });
            for (int i = 0; i < buyPowerupButtons.Length; i++)
            {
                var type = (Powerup)i;
                buyPowerupButtons[i].onClick.AddListener(() => Buy(type));
            }
            for (int i = 0; i < frameButtons.Length; i++)
            {
                int index = i - 1;
                frameButtons[i].onClick.AddListener(() => Equip(true, index));
            }
            for (int i = 0; i < backgroundButtons.Length; i++)
            {
                int index = i - 1;
                backgroundButtons[i].onClick.AddListener(() => Equip(false, index));
            }
        }

        private void ConfigureMessageText()
        {
            if (messageText == null) return;
            messageText.textWrappingMode = TextWrappingModes.Normal;
            messageText.overflowMode = TextOverflowModes.Overflow;
            var rect = messageText.rectTransform;
            if (rect != null && rect.rect.width > 700f) rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 700f);
        }

        private void OnEnable()
        {
            if (!spinOnly)
            {
                cosmeticsButton.interactable = true;
                rewardsPage.SetActive(true);
                cosmeticsPage.SetActive(false);
            }
            SaveManager.Instance.RefreshDaily();
            SaveManager.Instance.OnDataSaved += Refresh;
            Refresh();
            Fit();
        }

        private void OnDisable()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.OnDataSaved -= Refresh;
            StopAllCoroutines();
            spinning = false;
        }

        private void LateUpdate()
        {
            Fit();
            if (!spinning && spinButton != null)
            {
                bool available = !SaveManager.Instance.Data.economy.spinClaimed;
                spinButton.interactable = available;
            }
        }

        private void Fit()
        {
            if (!fitToScreen || panel == null) return;
            var bounds = ((RectTransform)transform).rect;
            float scale = Mathf.Min(bounds.width * .94f / panel.rect.width, bounds.height * .94f / panel.rect.height);
            panel.localScale = Vector3.one * Mathf.Max(.01f, scale);
        }

        public void SetMessage(string value)
        {
            if (!string.IsNullOrEmpty(value)) messageText.text = value;
        }

        private void Refresh()
        {
            var save = SaveManager.Instance;
            var state = save.Data.economy;
            balanceText.text = $"Coins  {save.Data.coins}";
            if (spinOnly)
            {
                RefreshSpin();
                return;
            }
            messageText.text = "Choose powerups, board frames or backgrounds.";
            allowanceText.text = $"Today: {Mathf.Max(0, save.EconomyConfig.dailyFreeUndo - state.freeUndoUsed)} free Undo, "
                + $"{Mathf.Max(0, save.EconomyConfig.dailyFreePreview - state.freePreviewUsed)} free Preview\n"
                + $"Saved: {state.undoStock} Undo, {state.previewStock} Preview, {state.hintStock} Hint";
            for (int i = 0; i < buyPowerupButtons.Length; i++)
            {
                var type = (Powerup)i;
                int price = save.EconomyConfig.Price(type);
                buyPowerupLabels[i].text = $"Buy 1 {type}   {price} coins";
                buyPowerupButtons[i].interactable = save.Data.coins >= price && price > 0;
            }
            for (int i = 0; i < frameLabels.Length; i++)
                frameLabels[i].text = ItemLabel(FrameNames[i], i - 1, state.equippedFrame,
                    state.ownedFrames, save.EconomyConfig.framePrices);
            for (int i = 0; i < backgroundLabels.Length; i++)
                backgroundLabels[i].text = ItemLabel(BackgroundNames[i], i - 1, state.equippedBackground,
                    state.ownedBackgrounds, save.EconomyConfig.backgroundPrices);
        }

        private void RefreshSpin()
        {
            var state = SaveManager.Instance.Data.economy;
            spinButton.interactable = !spinning && !state.spinClaimed;
            spinLabel.text = state.spinClaimed ? "Come back tomorrow" : "Free daily spin";
            if (!spinning)
            {
                messageText.text = state.spinClaimed && state.lastSpin >= 0
                    ? "Today's reward: " + Rewards[state.lastSpin]
                    : "One free spin daily. Every segment has equal chance by default.";
                if (state.spinClaimed) wheel.localEulerAngles = new Vector3(0, 0, 36 + state.lastSpin * 72);
            }
        }

        private static string ItemLabel(string name, int index, int equipped, bool[] owned, int[] prices)
        {
            if (index == equipped) return name + " - Equipped";
            if (index < 0 || owned[index]) return name + " - Equip";
            return name + " - " + prices[index] + " coins";
        }

        private void Buy(Powerup type)
        {
            bool bought = SaveManager.Instance.BuyPowerup(type);
            messageText.text = bought ? type + " added. Close this window to use it." : "Not enough coins.";
        }

        private void Equip(bool frame, int index)
        {
            bool equipped = SaveManager.Instance.BuyOrEquipCosmetic(frame, index);
            messageText.text = equipped ? "Equipped." : "Not enough coins.";
        }

        private void Spin()
        {
            if (spinning) return;
            // Persist the outcome before animation; closing the app cannot reroll it.
            spinning = true;
            int reward = SaveManager.Instance.SpinWheel();
            if (reward < 0) { spinning = false; Refresh(); return; }
            StartCoroutine(AnimateSpin(reward));
        }

        private IEnumerator AnimateSpin(int reward)
        {
            spinButton.interactable = false;

            float start = wheel.localEulerAngles.z;
            float target = start + 1080 + Mathf.Repeat(36 + reward * 72 - start, 360);
            float elapsed = 0;
            while (elapsed < spinDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / spinDuration);
                float eased = 1 - Mathf.Pow(1 - t, 3);
                wheel.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(start, target, eased));
                yield return null;
            }
            spinning = false;
            Refresh();
            messageText.text = "You won " + Rewards[reward] + "!";
        }
    }
}
