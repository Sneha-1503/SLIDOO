using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class EconomyPopupUI : MonoBehaviour
	{
		[SerializeField]
		private RectTransform panel;

		[SerializeField]
		private RectTransform wheel;

		[SerializeField]
		private TMP_Text balanceText;

		[SerializeField]
		private TMP_Text allowanceText;

		[SerializeField]
		private TMP_Text messageText;

		[SerializeField]
		private Button spinButton;

		[SerializeField]
		private TMP_Text spinLabel;

		[SerializeField]
		private Button closeButton;

		[SerializeField]
		private Button cosmeticsButton;

		[SerializeField]
		private Button backButton;

		[SerializeField]
		private GameObject rewardsPage;

		[SerializeField]
		private GameObject cosmeticsPage;

		[SerializeField]
		private Button[] buyPowerupButtons;

		[SerializeField]
		private TMP_Text[] buyPowerupLabels;

		[SerializeField]
		private Button[] frameButtons;

		[SerializeField]
		private TMP_Text[] frameLabels;

		[SerializeField]
		private Button[] backgroundButtons;

		[SerializeField]
		private TMP_Text[] backgroundLabels;

		[SerializeField]
		private Sprite cosmeticCoinSprite;

		[SerializeField]
		[Min(0.1f)]
		private float spinDuration = 2.8f;

		[SerializeField]
		private bool fitToScreen = true;

		[SerializeField]
		private bool spinOnly;

		private bool spinning;
		public bool IsSpinning => spinning;

		private Coroutine messageRoutine;

		private SaveManager subscribedSave;

		private static readonly string[] Rewards = EconomyRules.SpinRewards;

		[SerializeField]
		private string[] FrameNames = new string[4] { "Classic", "Bamboo", "Flowers", "Candy" };

		[SerializeField]
		private string[] BackgroundNames = new string[3] { "Default", "Beach", "Snow" };

		[SerializeField]
		[HideInInspector]
		private string cosmeticCatalogSignature;

		private void BindCosmeticTabs()
		{
			var root = cosmeticsPage.transform.Find("CosmeticCards");
			if (!root || !root.Find("BoardsScroll/Content/Card_0/StyleName")) return;
			var boards = root.Find("BoardsTab").GetComponent<Button>();
			var backgrounds = root.Find("BackgroundsTab").GetComponent<Button>();
			var selected = boards.image.sprite;
			var normal = backgrounds.image.sprite;
			void SelectTab(bool showBoards)
			{
				boards.image.sprite = showBoards ? selected : normal;
				backgrounds.image.sprite = showBoards ? normal : selected;
			}
			boards.onClick.AddListener(() => SelectTab(true));
			backgrounds.onClick.AddListener(() => SelectTab(false));
			SelectTab(root.Find("BoardsScroll").gameObject.activeSelf);
		}

		private void Start()
		{
			ConfigureMessageText();
			closeButton.onClick.AddListener(delegate
			{
				UIManager.Instance.HideEconomy();
			});
			if (spinOnly)
			{
				spinButton.onClick.AddListener(Spin);
				return;
			}
			BindCosmeticTabs();
			cosmeticsButton.onClick.AddListener(delegate
			{
				rewardsPage.SetActive(value: false);
				cosmeticsPage.SetActive(value: true);
			});
			backButton.onClick.AddListener(delegate
			{
				cosmeticsPage.SetActive(value: false);
				rewardsPage.SetActive(value: true);
			});
			for (int num = 0; num < buyPowerupButtons.Length; num++)
			{
				Powerup type = (Powerup)num;
				buyPowerupButtons[num].onClick.AddListener(delegate
				{
					Buy(type);
				});
			}
			for (int num2 = 0; num2 < frameButtons.Length; num2++)
			{
				int index = num2 - 1;
				frameButtons[num2].onClick.AddListener(delegate
				{
					Equip(frame: true, index);
				});
			}
			for (int num3 = 0; num3 < backgroundButtons.Length; num3++)
			{
				int index2 = num3 - 1;
				backgroundButtons[num3].onClick.AddListener(delegate
				{
					Equip(frame: false, index2);
				});
			}
		}

		private void ConfigureMessageText()
		{
			if (!(messageText == null))
			{
				messageText.textWrappingMode = TextWrappingModes.Normal;
				messageText.overflowMode = TextOverflowModes.Overflow;
				RectTransform rectTransform = messageText.rectTransform;
				if (rectTransform != null && rectTransform.rect.width > 700f)
				{
					rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 700f);
				}
			}
		}

		private void OnEnable()
		{
			if (!spinOnly)
			{
				cosmeticsButton.interactable = true;
				rewardsPage.SetActive(value: true);
				cosmeticsPage.SetActive(value: false);
			}
			Fit();
			StartCoroutine(InitializeWhenSaveReady());
		}

		private IEnumerator InitializeWhenSaveReady()
		{
			while (SaveManager.Instance == null || SaveManager.Instance.Data == null)
			{
				yield return null;
			}
			subscribedSave = SaveManager.Instance;
			subscribedSave.RefreshDaily();
			subscribedSave.OnDataSaved += Refresh;
			Refresh();
		}

		private void OnDisable()
		{
			if (subscribedSave != null)
			{
				subscribedSave.OnDataSaved -= Refresh;
			}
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
				bool interactable = SaveManager.Instance.DailyRewardsReady && !SaveManager.Instance.Data.economy.spinClaimed;
				spinButton.interactable = interactable;
				if (spinOnly && !SaveManager.Instance.DailyRewardsReady)
				{
					spinLabel.text = "Connect to verify";
					messageText.text = "Connect to the internet to verify your daily spin.";
				}
			}
		}

		private void Fit()
		{
			if (fitToScreen && !(panel == null))
			{
				Rect rect = ((RectTransform)base.transform).rect;
				float b = Mathf.Min(rect.width * 0.94f / panel.rect.width, rect.height * 0.94f / panel.rect.height);
				panel.localScale = Vector3.one * Mathf.Max(0.01f, b);
			}
		}

		public void SetMessage(string value)
		{
			if (spinOnly)
			{
				if (messageRoutine != null)
				{
					StopCoroutine(messageRoutine);
					messageRoutine = null;
				}
				if (SaveManager.Instance != null && SaveManager.Instance.Data != null)
				{
					RefreshSpin();
				}
			}
			else
			{
				ShowTimedMessage(value);
			}
		}

		private void ShowTimedMessage(string value)
		{
			if (!(messageText == null))
			{
				if (messageRoutine != null)
				{
					StopCoroutine(messageRoutine);
				}
				messageText.text = value ?? string.Empty;
				if (!string.IsNullOrEmpty(value))
				{
					messageRoutine = StartCoroutine(ClearMessageAfterDelay());
				}
			}
		}

		private IEnumerator ClearMessageAfterDelay()
		{
			yield return new WaitForSecondsRealtime(3f);
			if (messageText != null)
			{
				messageText.text = string.Empty;
			}
			messageRoutine = null;
		}

		private void Refresh()
		{
			SaveManager instance = SaveManager.Instance;
			EconomyState economy = instance.Data.economy;
			balanceText.text = HudNumber.Format(instance.Data.coins);
			if (spinOnly)
			{
				RefreshSpin();
				return;
			}
			messageText.text = "Choose powerups, board frames or backgrounds.";
			allowanceText.text = $"Today: {Mathf.Max(0, instance.EconomyConfig.dailyFreeUndo - economy.freeUndoUsed)} free Undo, " + $"{Mathf.Max(0, instance.EconomyConfig.dailyFreePreview - economy.freePreviewUsed)} free Preview\n" + $"Saved: {economy.undoStock} Undo, {economy.previewStock} Preview, {economy.hintStock} Hint";
			for (int i = 0; i < buyPowerupButtons.Length; i++)
			{
				Powerup powerup = (Powerup)i;
				int num = instance.EconomyConfig.Price(powerup);
				buyPowerupLabels[i].text = $"Buy 1 {powerup}   {num} coins";
				buyPowerupButtons[i].interactable = instance.Data.coins >= num && num > 0;
			}
			for (int j = 0; j < frameLabels.Length; j++)
			{
				RefreshCosmeticLabel(frameLabels[j], j - 1, instance.EconomyConfig.framePrices, economy.ownedFrames, economy.equippedFrame);
			}
			for (int k = 0; k < backgroundLabels.Length; k++)
			{
				RefreshCosmeticLabel(backgroundLabels[k], k - 1, instance.EconomyConfig.backgroundPrices, economy.ownedBackgrounds, economy.equippedBackground);
			}
		}

		private void RefreshSpin()
		{
			if (messageRoutine != null)
			{
				StopCoroutine(messageRoutine);
				messageRoutine = null;
			}
			if (messageText != null)
			{
				messageText.gameObject.SetActive(value: true);
				messageText.enabled = true;
			}
			EconomyState economy = SaveManager.Instance.Data.economy;
			spinButton.interactable = SaveManager.Instance.DailyRewardsReady && !spinning && !economy.spinClaimed;
			spinLabel.text = (economy.spinClaimed ? "Come back tomorrow" : "Free daily spin");
			if (!spinning)
			{
				messageText.text = ((economy.spinClaimed && economy.lastSpin >= 0) ? ("Today's reward: " + Rewards[economy.lastSpin]) : "One free spin daily");
				if (economy.spinClaimed)
				{
					wheel.localEulerAngles = new Vector3(0f, 0f, 36 + economy.lastSpin * 72);
				}
			}
		}

		private void RefreshCosmeticLabel(TMP_Text label, int index, int[] prices, bool[] owned, int equipped)
		{
			if (!(label == null))
			{
				bool flag = index < 0 || (index < owned.Length && owned[index]);
				label.text = ((index == equipped) ? "Equipped" : (flag ? "Equip" : prices[index].ToString("N0", System.Globalization.CultureInfo.InvariantCulture)));
				Transform parent = label.transform.parent;
				if (parent.parent.Find("StyleName"))
				{
					var button = parent.GetComponent<Button>();
					button.interactable = index != equipped;
					var colors = button.colors;
					colors.disabledColor = new Color32(145, 255, 130, 255);
					button.colors = colors;
					label.color = index == equipped ? new Color32(25, 66, 19, 255) : new Color32(77, 32, 10, 255);
				}
				Image image = parent.Find("PriceCoin")?.GetComponent<Image>();
				if (image == null && cosmeticCoinSprite != null)
				{
					GameObject obj = new GameObject("PriceCoin", typeof(RectTransform), typeof(Image));
					obj.transform.SetParent(parent, worldPositionStays: false);
					image = obj.GetComponent<Image>();
					RectTransform rectTransform = image.rectTransform;
					rectTransform.anchorMin = new Vector2(0.04f, 0.2f);
					rectTransform.anchorMax = new Vector2(0.21f, 0.8f);
					Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
					rectTransform.offsetMin = offsetMin;
					image.preserveAspect = true;
					image.raycastTarget = false;
				}
				if (image != null)
				{
					image.sprite = cosmeticCoinSprite;
					image.gameObject.SetActive(!flag && cosmeticCoinSprite != null);
				}
				label.rectTransform.anchorMin = Vector2.zero;
				label.rectTransform.anchorMax = Vector2.one;
				label.rectTransform.offsetMin = new Vector2(12f, 8f);
				label.rectTransform.offsetMax = new Vector2(-12f, -8f);
				label.alignment = TextAlignmentOptions.Center;
				if (!flag && image != null && cosmeticCoinSprite != null)
				{
					// Measure the price without rebuilding every open canvas.
					float num = ((RectTransform)parent).rect.width - 24f;
					float num2 = ((RectTransform)parent).rect.height - 16f;
					float num3 = Mathf.Min(num2 * 0.65f, 40f);
					float num4 = num3 * 0.2f;
					float num5 = Mathf.Min(Mathf.Ceil(label.GetPreferredValues(label.text).x) + 2f, Mathf.Max(1f, num - num3 - num4));
					float num6 = num3 + num4 + num5;
					RectTransform rectTransform2 = image.rectTransform;
					Vector2 vector = (rectTransform2.pivot = new Vector2(0.5f, 0.5f));
					Vector2 offsetMin = (rectTransform2.anchorMax = vector);
					rectTransform2.anchorMin = offsetMin;
					rectTransform2.sizeDelta = new Vector2(num3, num3);
					rectTransform2.anchoredPosition = new Vector2((0f - num6) * 0.5f + num3 * 0.5f, 0f);
					RectTransform rectTransform3 = label.rectTransform;
					vector = (rectTransform3.pivot = new Vector2(0.5f, 0.5f));
					offsetMin = (rectTransform3.anchorMax = vector);
					rectTransform3.anchorMin = offsetMin;
					rectTransform3.sizeDelta = new Vector2(num5, num2);
					rectTransform3.anchoredPosition = new Vector2((num3 + num4) * 0.5f, 0f);
				}
			}
		}

		private void Buy(Powerup type)
		{
			bool flag = SaveManager.Instance.BuyPowerup(type);
			ShowTimedMessage(flag ? (type.ToString() + " added. Close this window to use it.") : "Not enough coins.");
		}

		private void Equip(bool frame, int index)
		{
			bool[] array = (frame ? SaveManager.Instance.Data.economy.ownedFrames : SaveManager.Instance.Data.economy.ownedBackgrounds);
			bool flag = index >= 0 && !array[index];
			bool flag2 = SaveManager.Instance.BuyOrEquipCosmetic(frame, index);
			Refresh();
			ShowTimedMessage((!flag2) ? "Not enough coins." : (flag ? "Purchased. Tap Equip to use it." : "Equipped."));
		}

		private void Spin()
		{
			if (!spinning)
			{
				spinning = true;
				int num = SaveManager.Instance.SpinWheel();
				if (num < 0)
				{
					spinning = false;
					Refresh();
				}
				else
				{
					StartCoroutine(AnimateSpin(num));
				}
			}
		}

		private IEnumerator AnimateSpin(int reward)
		{
			spinButton.interactable = false;
			float start = wheel.localEulerAngles.z;
			float target = start + 1080f + Mathf.Repeat((float)(36 + reward * 72) - start, 360f);
			float elapsed = 0f;
			while (elapsed < spinDuration)
			{
				elapsed += Time.unscaledDeltaTime;
				float num = Mathf.Clamp01(elapsed / spinDuration);
				float t = 1f - Mathf.Pow(1f - num, 3f);
				wheel.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(start, target, t));
				yield return null;
			}
			spinning = false;
			Refresh();
			messageText.text = "You won " + Rewards[reward] + "!";
		}
	}
}
