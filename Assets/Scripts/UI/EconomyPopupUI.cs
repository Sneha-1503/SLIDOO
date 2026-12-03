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
        [SerializeField] private Sprite cosmeticCoinSprite;
        [SerializeField, Min(.1f)] private float spinDuration = 2.8f;
        [SerializeField] private bool fitToScreen = true;
        [SerializeField] private bool spinOnly;
        private bool spinning;
        private Coroutine messageRoutine;
        private SaveManager subscribedSave;
        private static readonly string[] Rewards = { "100 coins", "2 Undo", "3 Preview", "1 Hint", "1 Undo + 1 Preview + 1 Hint" };
        [SerializeField] private string[] FrameNames = { "Classic", "Bamboo", "Flowers", "Candy" };
        [SerializeField] private string[] BackgroundNames = { "Default", "Beach", "Snow" };
        [SerializeField, HideInInspector] private string cosmeticCatalogSignature;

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
            Fit();
            StartCoroutine(InitializeWhenSaveReady());
        }

        private IEnumerator InitializeWhenSaveReady()
        {
            while (SaveManager.Instance == null || SaveManager.Instance.Data == null)
                yield return null;
            subscribedSave = SaveManager.Instance;
            subscribedSave.RefreshDaily();
            subscribedSave.OnDataSaved += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (subscribedSave != null) subscribedSave.OnDataSaved -= Refresh;
            subscribedSave = null;
            StopAllCoroutines();
            messageRoutine = null;
            spinning = false;
        }

        private void LateUpdate()
        {
            Fit();
            if (!spinning && spinButton != null && subscribedSave != null)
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
            // Opening a popup passes an empty optional shop message. Keep the spin status.
            if (spinOnly)
            {
                if (messageRoutine != null) { StopCoroutine(messageRoutine); messageRoutine = null; }
                if (SaveManager.Instance != null && SaveManager.Instance.Data != null) RefreshSpin();
                return;
            }
            ShowTimedMessage(value);
        }

        private void ShowTimedMessage(string value)
        {
            if (messageText == null) return;
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageText.text = value ?? string.Empty;
            if (!string.IsNullOrEmpty(value)) messageRoutine = StartCoroutine(ClearMessageAfterDelay());
        }

        private IEnumerator ClearMessageAfterDelay()
        {
            yield return new WaitForSecondsRealtime(3f);
            if (messageText != null) messageText.text = string.Empty;
            messageRoutine = null;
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
                RefreshCosmeticLabel(frameLabels[i], i - 1, save.EconomyConfig.framePrices, state.ownedFrames, state.equippedFrame);
            for (int i = 0; i < backgroundLabels.Length; i++)
                RefreshCosmeticLabel(backgroundLabels[i], i - 1, save.EconomyConfig.backgroundPrices, state.ownedBackgrounds, state.equippedBackground);
        }

        private void RefreshSpin()
        {
            if (messageRoutine != null) { StopCoroutine(messageRoutine); messageRoutine = null; }
            if (messageText != null) { messageText.gameObject.SetActive(true); messageText.enabled = true; }
            var state = SaveManager.Instance.Data.economy;
            spinButton.interactable = !spinning && !state.spinClaimed;
            spinLabel.text = state.spinClaimed ? "Come back tomorrow" : "Free daily spin";
            if (!spinning)
            {
                messageText.text = state.spinClaimed && state.lastSpin >= 0
                    ? "Today's reward: " + Rewards[state.lastSpin]
                    : "One free spin daily";
                if (state.spinClaimed) wheel.localEulerAngles = new Vector3(0, 0, 36 + state.lastSpin * 72);
            }
        }

        private void RefreshCosmeticLabel(TMP_Text label, int index, int[] prices, bool[] owned, int equipped)
        {
            if (label == null) return;
            bool purchased = index < 0 || (index < owned.Length && owned[index]);
            label.text = index == equipped ? "Equipped" : purchased ? "Equip" : prices[index].ToString();
            var parent = label.transform.parent;
            var icon = parent.Find("PriceCoin")?.GetComponent<Image>();
            if (icon == null && cosmeticCoinSprite != null)
            {
                var go = new GameObject("PriceCoin", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false); icon = go.GetComponent<Image>();
                var rect = icon.rectTransform; rect.anchorMin = new Vector2(.04f,.2f); rect.anchorMax = new Vector2(.21f,.8f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                icon.preserveAspect = true; icon.raycastTarget = false;
            }
            if (icon != null) { icon.sprite = cosmeticCoinSprite; icon.gameObject.SetActive(!purchased && cosmeticCoinSprite != null); }
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(12,8); label.rectTransform.offsetMax = new Vector2(-12,-8);
            label.alignment = TextAlignmentOptions.Center;
            if (!purchased && icon != null && cosmeticCoinSprite != null)
            {
                // Centre the icon and rendered price together, with a consistent small gap.
                Canvas.ForceUpdateCanvases();
                label.ForceMeshUpdate();
                float availableWidth = ((RectTransform)parent).rect.width - 24f;
                float availableHeight = ((RectTransform)parent).rect.height - 16f;
                float iconSize = Mathf.Min(availableHeight * .65f, 40f);
                float gap = iconSize * .2f;
                float textWidth = Mathf.Min(label.GetPreferredValues(label.text).x, Mathf.Max(1f, availableWidth - iconSize - gap));
                float combinedWidth = iconSize + gap + textWidth;
                var coinRect = icon.rectTransform;
                coinRect.anchorMin = coinRect.anchorMax = coinRect.pivot = new Vector2(.5f,.5f);
                coinRect.sizeDelta = new Vector2(iconSize, iconSize);
                coinRect.anchoredPosition = new Vector2(-combinedWidth * .5f + iconSize * .5f, 0);
                var textRect = label.rectTransform;
                textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(.5f,.5f);
                textRect.sizeDelta = new Vector2(textWidth, availableHeight);
                textRect.anchoredPosition = new Vector2((iconSize + gap) * .5f, 0);
            }
        }

        private void Buy(Powerup type)
        {
            bool bought = SaveManager.Instance.BuyPowerup(type);
            ShowTimedMessage(bought ? type + " added. Close this window to use it." : "Not enough coins.");
        }

        private void Equip(bool frame, int index)
        {
            var owned = frame ? SaveManager.Instance.Data.economy.ownedFrames : SaveManager.Instance.Data.economy.ownedBackgrounds;
            bool purchasing = index >= 0 && !owned[index];
            bool equipped = SaveManager.Instance.BuyOrEquipCosmetic(frame, index);
            Refresh();
            ShowTimedMessage(equipped ? (purchasing ? "Purchased. Tap Equip to use it." : "Equipped.") : "Not enough coins.");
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
