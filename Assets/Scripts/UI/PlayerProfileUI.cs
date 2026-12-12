using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Scripting;
using UnityEngine.UI;

namespace Slidoo
{
	public class PlayerProfileUI : MonoBehaviour
	{
		[Serializable]
		private class RankingsReply
		{
			public string request;

			public string state;

			public bool joined;

			public long best;

			public long rank;

			public RankingEntry[] rows;
		}

		[Serializable]
		private class RankingEntry
		{
			public string name;

			public long stars;

			public int avatar;

			public bool mine;
		}

		public TMP_InputField nameInput;

		public TMP_Text status;

		public TMP_Text initials;

		public RawImage avatar;

		public Button saveButton;

		public Button closeButton;

		[Header("Sign out")]
		public Button signOutButton;

		[Header("Sign out")]
		public Button logoutConfirmButton;

		[Header("Sign out")]
		public Button logoutCancelButton;

		public GameObject logoutPopup;

		public TMP_Text logoutMessage;

		[Header("Progress")]
		public TMP_Text achievementCount;

		[Header("Progress")]
		public TMP_Text streakCount;

		[Header("Progress")]
		public TMP_Text leaderboardScore;

		public Button leaderboardButton;

		public Button leaderboardBackButton;

		public Button onlineLeaderboardButton;

		[Header("Achievement popup")]
		public Button achievementsButton;

		[Header("Achievement popup")]
		public Button streakButton;

		[Header("Achievement popup")]
		public Button achievementsCloseButton;

		public GameObject achievementsPopup;

		public TMP_Text achievementsSummary;

		public TMP_Text[] achievementProgressLabels;

		public Image[] achievementCards;

		public Image[] achievementFills;

		public ScrollRect achievementsScroll;

		public Color achievementEarnedColor = new Color(0.83f, 0.95f, 0.66f);

		public Color achievementLockedColor = new Color(0.94f, 0.88f, 0.75f);

		public GameObject leaderboardPopup;

		public TMP_Text leaderboardStats;

		public TMP_Text onlineStatus;

		public GameObject rankingsPopup;

		public Button rankingsBackButton;

		public Button rankingsRefreshButton;

		public TMP_Text rankingsMessage;

		public TMP_Text rankingsActionLabel;

		public ScrollRect rankingsScroll;

		public TMP_Text rankingsRowTemplate;

		public Button[] avatarButtons;

		public Texture2D[] avatarPresets;

		public bool allowGoogleAvatar;

		public ScrollRect avatarScroll;

		[HideInInspector]
		public int avatarLayoutVersion;

		private int selectedAvatar;

		private string account;

		private PlayGamesConfig progressConfig;

		private string rankingsRequest;

		private float rankingsDeadline;

		private bool canJoin;

		private Texture2D photoTexture;

		private UnityWebRequest photoRequest;

		private GameObject returnTo;

		private void Awake()
		{
			saveButton.onClick.AddListener(Save);
			closeButton.onClick.AddListener(Close);
			signOutButton?.onClick.AddListener(OpenLogout);
			logoutConfirmButton?.onClick.AddListener(ConfirmLogout);
			logoutCancelButton?.onClick.AddListener(delegate
			{
				CloseLogout();
			});
			leaderboardButton?.onClick.AddListener(OpenLeaderboard);
			achievementsButton?.onClick.AddListener(OpenAchievements);
			achievementsCloseButton?.onClick.AddListener(delegate
			{
				CloseAchievements();
			});
			streakButton?.onClick.AddListener(delegate
			{
				UIManager.Instance.ShowDailyStreak();
			});
			leaderboardBackButton?.onClick.AddListener(delegate
			{
				CloseLeaderboard();
			});
			onlineLeaderboardButton?.onClick.AddListener(OpenOnlineLeaderboard);
			rankingsBackButton?.onClick.AddListener(delegate
			{
				CloseRankings();
			});
			rankingsRefreshButton?.onClick.AddListener(delegate
			{
				LoadRankings(canJoin);
			});
			progressConfig = Resources.Load<PlayGamesConfig>("PlayGamesConfig");
			nameInput.characterLimit = 96;
			nameInput.textComponent.richText = false;
			for (int num = 0; num < avatarButtons.Length; num++)
			{
				int index = num - 1;
				avatarButtons[num].onClick.AddListener(delegate
				{
					selectedAvatar = index;
					RefreshAvatar();
				});
			}
			if (avatarButtons.Length != 0)
			{
				avatarButtons[0].gameObject.SetActive(allowGoogleAvatar);
			}
		}

		public void Open(GameObject settings)
		{
			returnTo = settings;
			if (returnTo != null)
			{
				returnTo.SetActive(value: false);
			}
			base.transform.SetAsLastSibling();
			base.gameObject.SetActive(value: true);
		}

		public void Close()
		{
			base.gameObject.SetActive(value: false);
			if (returnTo != null)
			{
				returnTo.SetActive(value: true);
			}
			returnTo = null;
		}

		private void OnEnable()
		{
			if (!(SaveManager.Instance == null))
			{
				SaveManager.Instance.OnDataSaved += AccountChanged;
				LoadProfile();
			}
		}

		private void AccountChanged()
		{
			if (SaveManager.Instance.ActiveAccountId != account)
			{
				CloseRankings();
				LoadProfile();
			}
			else
			{
				RefreshProgress();
			}
		}

		private void LoadProfile()
		{
			StopPhoto();
			account = SaveManager.Instance.ActiveAccountId;
			PlayerProfileData playerProfileData = SaveManager.Instance.Data.profile ?? new PlayerProfileData();
			string input = (string.IsNullOrEmpty(account) ? "Guest" : PlayerPrefs.GetString("SLIDOO_NAME_" + account, "Player"));
			nameInput.text = (string.IsNullOrEmpty(playerProfileData.customName) ? PlayerProfileRules.CleanName(input) : playerProfileData.customName);
			if (string.IsNullOrWhiteSpace(nameInput.text))
			{
				nameInput.text = "Player";
			}
			selectedAvatar = ResolveAvatarIndex(playerProfileData.avatarIndex);
			if (avatarScroll != null)
			{
				Canvas.ForceUpdateCanvases();
				LayoutRebuilder.ForceRebuildLayoutImmediate(avatarScroll.content);
				avatarScroll.horizontalNormalizedPosition = 0f;
			}
			status.text = "";
			RefreshAvatar();
			RefreshProgress();
			string text = PlayerPrefs.GetString("SLIDOO_PHOTO_" + account, "");
			if (allowGoogleAvatar && Uri.TryCreate(text, UriKind.Absolute, out var result) && result.Scheme == "https")
			{
				StartCoroutine(LoadPhoto(text, account));
			}
		}

		public int ResolveAvatarIndex(int index)
		{
			if (index >= 0 && index < avatarPresets.Length)
			{
				return index;
			}
			if (allowGoogleAvatar || avatarPresets.Length == 0)
			{
				return -1;
			}
			return 0;
		}

		private void RefreshProgress()
		{
			GameSaveData gameSaveData = SaveManager.Instance?.Data;
			if (gameSaveData == null)
			{
				return;
			}
			if (signOutButton != null)
			{
				signOutButton.interactable = !string.IsNullOrEmpty(SaveManager.Instance.ActiveAccountId);
			}
			int num = 0;
			int num2 = 0;
			if (progressConfig?.achievements != null)
			{
				PlayGamesConfig.Achievement[] achievements = progressConfig.achievements;
				foreach (PlayGamesConfig.Achievement achievement in achievements)
				{
					if (achievement != null && achievement.target > 0)
					{
						num2++;
						if (PlayGamesProgress.Read(gameSaveData, achievement.metric) >= achievement.target)
						{
							num++;
						}
					}
				}
			}
			int num3 = 0;
			ChallengeSave challenges = gameSaveData.challenges;
			if (challenges != null && DateTime.TryParseExact(challenges.streakDay, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result) && result >= DateTime.Today.AddDays(-1.0))
			{
				num3 = Math.Max(challenges.streakLength, challenges.consecutiveStreakDays);
			}
			long num4 = PlayGamesProgress.Read(gameSaveData, PlayGamesMetric.Stars);
			if (achievementCount != null)
			{
				achievementCount.text = $"{num}/{num2}";
			}
			if (achievementsSummary != null)
			{
				achievementsSummary.text = $"{num} / {num2} unlocked";
			}
			if (progressConfig?.achievements != null && achievementProgressLabels != null)
			{
				for (int j = 0; j < Mathf.Min(progressConfig.achievements.Length, achievementProgressLabels.Length); j++)
				{
					PlayGamesConfig.Achievement achievement2 = progressConfig.achievements[j];
					if (achievement2 != null && achievement2.target > 0)
					{
						long num5 = Math.Min(achievement2.target, PlayGamesProgress.Read(gameSaveData, achievement2.metric));
						bool flag = num5 >= achievement2.target;
						if (achievementProgressLabels[j] != null)
						{
							achievementProgressLabels[j].text = (flag ? "Unlocked" : $"{num5} / {achievement2.target}");
						}
						if (achievementCards != null && j < achievementCards.Length && achievementCards[j] != null)
						{
							achievementCards[j].color = (flag ? achievementEarnedColor : achievementLockedColor);
						}
						if (achievementFills != null && j < achievementFills.Length && achievementFills[j] != null)
						{
							achievementFills[j].rectTransform.anchorMax = new Vector2((float)num5 / (float)achievement2.target, 1f);
						}
					}
				}
			}
			if (streakCount != null)
			{
				streakCount.text = string.Format("{0} {1}", num3, (num3 == 1) ? "day" : "days");
			}
			if (leaderboardScore != null)
			{
				leaderboardScore.text = $"{num4} stars";
			}
			if (leaderboardStats != null)
			{
				leaderboardStats.text = $"Total stars: {num4}\nCompleted levels: {PlayGamesProgress.Read(gameSaveData, PlayGamesMetric.CompletedLevels)}\n" + $"Colored images: {PlayGamesProgress.Read(gameSaveData, PlayGamesMetric.ColoredImages)}\nBest streak: {PlayGamesProgress.Read(gameSaveData, PlayGamesMetric.BestStreak)} days";
			}
		}

		private void OpenLeaderboard()
		{
			if (!(leaderboardPopup == null))
			{
				RefreshProgress();
				if (onlineLeaderboardButton != null)
				{
					onlineLeaderboardButton.gameObject.SetActive(rankingsPopup != null);
				}
				if (onlineStatus != null)
				{
					onlineStatus.text = "";
				}
				leaderboardPopup.SetActive(value: true);
			}
		}

		public void OpenAchievements()
		{
			if (!(achievementsPopup == null))
			{
				RefreshProgress();
				achievementsPopup.SetActive(value: true);
				achievementsPopup.transform.SetAsLastSibling();
				if (achievementsScroll != null)
				{
					Canvas.ForceUpdateCanvases();
					LayoutRebuilder.ForceRebuildLayoutImmediate(achievementsScroll.content);
					achievementsScroll.verticalNormalizedPosition = 1f;
				}
			}
		}

		public void OpenLogout()
		{
			if (logoutPopup == null || string.IsNullOrEmpty(SaveManager.Instance?.ActiveAccountId))
			{
				return;
			}
			string activeAccountId = SaveManager.Instance.ActiveAccountId;
			string text = PlayerPrefs.GetString("SLIDOO_EMAIL_" + activeAccountId, "");
			try
			{
				using AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.slidoo.auth.SlidooGoogleAuth");
				string text2 = androidJavaClass.CallStatic<string>("emailForUser", new object[1] { activeAccountId });
				if (!string.IsNullOrWhiteSpace(text2))
				{
					text = text2;
				}
			}
			catch (Exception)
			{
			}
			logoutMessage.richText = false;
			logoutMessage.textWrappingMode = TextWrappingModes.Normal;
			logoutMessage.text = "Sign out of this account?\n" + (string.IsNullOrWhiteSpace(text) ? "" : (text.Trim() + "\n")) + "Your progress stays saved on this device.\nYou can sign in again later.";
			logoutPopup.SetActive(value: true);
			logoutPopup.transform.SetAsLastSibling();
		}

		public bool CloseLogout()
		{
			if (logoutPopup == null || !logoutPopup.activeSelf)
			{
				return false;
			}
			logoutPopup.SetActive(value: false);
			return true;
		}

		private void ConfirmLogout()
		{
			if (SaveManager.Instance == null || SaveManager.Instance.ActiveAccountId != account)
			{
				CloseLogout();
				return;
			}
			if (!GoogleLoginButton.SignOutSession())
			{
				logoutMessage.text = "Could not sign out. Please try again.";
				return;
			}
			returnTo = null;
			CloseLogout();
			UIManager.Instance.ShowScreen(UIScreen.MainMenu);
		}

		public bool CloseAchievements()
		{
			if (achievementsPopup == null || !achievementsPopup.activeSelf)
			{
				return false;
			}
			achievementsPopup.SetActive(value: false);
			return true;
		}

		public bool CloseLeaderboard()
		{
			if (CloseRankings())
			{
				return true;
			}
			if (leaderboardPopup == null || !leaderboardPopup.activeSelf)
			{
				return false;
			}
			leaderboardPopup.SetActive(value: false);
			return true;
		}

		private void OpenOnlineLeaderboard()
		{
			if (!(rankingsPopup == null))
			{
				rankingsPopup.SetActive(value: true);
				ClearRankings();
				LoadRankings(join: false);
			}
		}

		private bool CloseRankings()
		{
			if (rankingsPopup == null || !rankingsPopup.activeSelf)
			{
				return false;
			}
			rankingsRequest = null;
			canJoin = false;
			rankingsPopup.SetActive(value: false);
			return true;
		}

		private void LoadRankings(bool join)
		{
			if (rankingsRequest != null)
			{
				return;
			}
			canJoin = false;
			rankingsActionLabel.text = "Refresh";
			SaveManager instance = SaveManager.Instance;
			if (instance == null || string.IsNullOrEmpty(instance.ActiveAccountId))
			{
				rankingsMessage.text = "Sign in with Google to view and join rankings.";
				rankingsRefreshButton.interactable = false;
				return;
			}
			PlayerProfileData profile = instance.Data.profile;
			string text = PlayerProfileRules.CleanName(profile?.customName);
			if (!PlayerProfileRules.ValidName(text))
			{
				text = "Player";
			}
			int num = ResolveAvatarIndex(profile?.avatarIndex ?? (-1));
			rankingsRequest = Guid.NewGuid().ToString("N");
			rankingsDeadline = Time.unscaledTime + 20f;
			rankingsRefreshButton.interactable = false;
			rankingsMessage.text = (join ? "Joining leaderboard..." : "Loading rankings...");
			try
			{
				using AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.slidoo.auth.SlidooLeaderboard");
				androidJavaClass.CallStatic("load", base.gameObject.name, rankingsRequest, instance.ActiveAccountId, text, PlayGamesProgress.Read(instance.Data, PlayGamesMetric.Stars), num, join);
			}
			catch (Exception)
			{
				FinishRankings("Rankings unavailable. Try again.");
			}
		}

		private void Update()
		{
			if (rankingsRequest != null && Time.unscaledTime >= rankingsDeadline)
			{
				FinishRankings("Connection timed out. Try again.");
			}
		}

		[Preserve]
		public void OnLeaderboardResult(string json)
		{
			if (rankingsRequest == null || rankingsPopup == null || !rankingsPopup.activeInHierarchy)
			{
				return;
			}
			RankingsReply rankingsReply;
			try
			{
				rankingsReply = JsonUtility.FromJson<RankingsReply>(json);
			}
			catch (ArgumentException)
			{
				return;
			}
			if (rankingsReply == null || rankingsReply.request != rankingsRequest)
			{
				return;
			}
			if (rankingsReply.state != "ok")
			{
				FinishRankings((rankingsReply.state == "UNAUTHENTICATED") ? "Sign in with Google and try again." : "Rankings unavailable. Try again.");
				return;
			}
			ClearRankings();
			int num = 0;
			int num2 = 0;
			long num3 = -1L;
			RankingEntry[] array = rankingsReply.rows ?? Array.Empty<RankingEntry>();
			foreach (RankingEntry rankingEntry in array)
			{
				if (rankingEntry != null)
				{
					num++;
					if (rankingEntry.stars != num3)
					{
						num2 = num;
					}
					num3 = rankingEntry.stars;
					TMP_Text tMP_Text = UnityEngine.Object.Instantiate(rankingsRowTemplate, rankingsScroll.content);
					tMP_Text.richText = false;
					RawImage componentInChildren = tMP_Text.GetComponentInChildren<RawImage>(includeInactive: true);
					if (componentInChildren != null)
					{
						componentInChildren.texture = ((rankingEntry.avatar >= 0 && rankingEntry.avatar < avatarPresets.Length) ? avatarPresets[rankingEntry.avatar] : null);
						componentInChildren.enabled = componentInChildren.texture != null;
					}
					string text = PlayerProfileRules.CleanName(rankingEntry.name);
					tMP_Text.text = string.Format("#{0}   {1}{2}   ·   {3} stars", num2, text, rankingEntry.mine ? " (You)" : "", rankingEntry.stars);
					tMP_Text.gameObject.SetActive(value: true);
				}
			}
			rankingsScroll.verticalNormalizedPosition = 1f;
			canJoin = !rankingsReply.joined;
			rankingsActionLabel.text = (canJoin ? "Join Rankings" : "Refresh");
			if (canJoin)
			{
				FinishRankings("Join to share your in-game name, preset avatar and stars.");
			}
			else if (rankingsReply.rank > 0)
			{
				FinishRankings($"Your Rank: #{rankingsReply.rank}  ·  {rankingsReply.best} stars");
			}
			else
			{
				FinishRankings($"Rank unavailable  ·  {rankingsReply.best} stars");
			}
		}

		private void FinishRankings(string message)
		{
			rankingsRequest = null;
			rankingsMessage.text = message;
			rankingsRefreshButton.interactable = true;
		}

		private void ClearRankings()
		{
			foreach (Transform item in rankingsScroll.content)
			{
				if (item != rankingsRowTemplate.transform)
				{
					item.gameObject.SetActive(value: false);
					UnityEngine.Object.Destroy(item.gameObject);
				}
			}
		}

		private IEnumerator LoadPhoto(string url, string owner)
		{
			photoRequest = UnityWebRequestTexture.GetTexture(url);
			photoRequest.timeout = 10;
			yield return photoRequest.SendWebRequest();
			if (owner == account && photoRequest.result == UnityWebRequest.Result.Success)
			{
				photoTexture = DownloadHandlerTexture.GetContent(photoRequest);
				RefreshAvatar();
			}
			photoRequest.Dispose();
			photoRequest = null;
		}

		private void RefreshAvatar()
		{
			avatar.texture = ((selectedAvatar >= 0 && selectedAvatar < avatarPresets.Length) ? avatarPresets[selectedAvatar] : photoTexture);
			avatar.color = ((avatar.texture == null) ? new Color(0.92f, 0.66f, 0.25f) : Color.white);
			initials.gameObject.SetActive(avatar.texture == null);
			string text = PlayerProfileRules.CleanName(nameInput.text);
			initials.text = ((text.Length > 0) ? StringInfo.GetNextTextElement(text).ToUpperInvariant() : "P");
			for (int i = 0; i < avatarButtons.Length; i++)
			{
				Outline component = avatarButtons[i].GetComponent<Outline>();
				if (component != null)
				{
					component.enabled = i - 1 == selectedAvatar;
				}
			}
		}

		private void Save()
		{
			if (SaveManager.Instance == null || SaveManager.Instance.ActiveAccountId != account)
			{
				status.text = "Account changed. Reopen your profile.";
				return;
			}
			string name = PlayerProfileRules.CleanName(nameInput.text);
			if (!PlayerProfileRules.ValidName(name))
			{
				status.text = "Enter a name with 1–24 characters";
				return;
			}
			bool flag = SaveManager.Instance.Transact(delegate(GameSaveData data)
			{
				if (data.profile == null)
				{
					data.profile = new PlayerProfileData();
				}
				data.profile.customName = name;
				data.profile.avatarIndex = selectedAvatar;
				return true;
			});
			status.text = (flag ? "Profile saved" : "Could not save. Please try again.");
			if (flag)
			{
				nameInput.text = name;
				RefreshAvatar();
			}
		}

		private void OnDisable()
		{
			CloseLogout();
			CloseAchievements();
			if (SaveManager.Instance != null)
			{
				SaveManager.Instance.OnDataSaved -= AccountChanged;
			}
			CloseRankings();
			CloseLeaderboard();
			StopPhoto();
		}

		private void StopPhoto()
		{
			StopAllCoroutines();
			if (photoRequest != null)
			{
				photoRequest.Abort();
				photoRequest.Dispose();
				photoRequest = null;
			}
			if (photoTexture != null)
			{
				UnityEngine.Object.Destroy(photoTexture);
			}
			photoTexture = null;
		}
	}
}
