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
			public string code;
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

			public long lp, stars, moves, millis, achieved;

			public static int Compare(RankingEntry a, RankingEntry b)
			{
				int c = b.lp.CompareTo(a.lp);
				if (c == 0) c = b.stars.CompareTo(a.stars);
				if (c == 0) c = a.moves.CompareTo(b.moves);
				if (c == 0) c = a.millis.CompareTo(b.millis);
				if (c == 0) c = a.achieved.CompareTo(b.achieved);
				return c;
			}

			public int avatar;

			public bool mine;
			public string status;
			public string id;
		}

		public TMP_InputField nameInput;

		public TMP_Text accountEmail;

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
#if UNITY_EDITOR
        [HideInInspector] public bool woodenBadgesInstalled;
#endif

		public Image[] achievementFills;

		public ScrollRect achievementsScroll;

		public Color achievementEarnedColor = new Color(0.83f, 0.95f, 0.66f);

		public Color achievementLockedColor = new Color(0.94f, 0.88f, 0.75f);

		public GameObject leaderboardPopup;

		public TMP_Text leaderboardStats;

		public TMP_Text onlineStatus;

		public GameObject rankingsPopup;
		[SerializeField] private GameObject profileContent, leaderboardContent;
		private bool rankingsFromHome;

		public void OpenRankingsFromHome()
		{
			if (!rankingsPopup || !leaderboardPopup || !profileContent || !leaderboardContent) return;
			Open(null);
			rankingsFromHome = true;
			profileContent.SetActive(false);
			leaderboardContent.SetActive(false);
			leaderboardPopup.SetActive(true);
			OpenOnlineLeaderboard();
		}
		public Button globalTab, friendsTab, weeklyTab;
		public TMP_Text rankingsHint;
		private enum Board { Global, Friends, Weekly, League }
		private Board board;
		private LeaderboardView rankingsView;

		private Texture RankingAvatar(int index)
		{
			if (avatarPresets == null || avatarPresets.Length == 0) return null;
			return avatarPresets[index >= 0 && index < avatarPresets.Length ? index : 0];
		}
		[Header("Friends")]
		public GameObject friendPanel;
		public TMP_InputField friendInput;
		public TMP_Text friendCode, friendStatus, contactInfo;
		public Button manageFriends, closeFriends, copyCode, shareCode, sendCode, reloadFriends;
		public Button previousContact, nextContact, acceptContact, rejectContact, removeContact, cancelContact;

		private RankingEntry[] contacts = Array.Empty<RankingEntry>();
		private int contactIndex;
		private RankingsReply personalBoard;
		private string socialAction, ownCode, lastFriendChange;

		[Header("Editable profile popup prefabs (optional overrides)")]
		[SerializeField] private PlayerStatsPanel statsPrefab;
		[SerializeField] private FriendManagerPanel friendsPrefab;
		private PlayerStatsPanel statsPanel;
		private FriendManagerPanel friendsPanel;

		// Scene instances take priority so Inspector overrides survive entering Play mode.
		private void InstallProfilePanels()
		{
			if (leaderboardPopup && leaderboardContent)
			{
				statsPanel = leaderboardPopup.GetComponentInChildren<PlayerStatsPanel>(true);
				if (!statsPanel)
				{
					var source = statsPrefab ? statsPrefab : Resources.Load<GameObject>("ProfilePanels/Your Stats")?.GetComponent<PlayerStatsPanel>();
					if (source) statsPanel = Instantiate(source, leaderboardPopup.transform, false);
				}
				if (statsPanel)
				{
					if (leaderboardContent != statsPanel.gameObject)
					{
						statsPanel.transform.SetSiblingIndex(leaderboardContent.transform.GetSiblingIndex());
						leaderboardContent.SetActive(false);
						leaderboardContent = statsPanel.gameObject;
					}
					leaderboardBackButton = statsPanel.back;
					onlineLeaderboardButton = statsPanel.rankings;
				}
			}
			if (!friendPanel) return;
			friendsPanel = friendPanel.GetComponentInChildren<FriendManagerPanel>(true);
			if (!friendsPanel)
			{
				var source = friendsPrefab ? friendsPrefab : Resources.Load<GameObject>("ProfilePanels/Friends")?.GetComponent<FriendManagerPanel>();
				if (source) friendsPanel = Instantiate(source, friendPanel.transform, false);
			}
			if (!friendsPanel) return;
			var old = friendPanel.transform.Find("Frame");
			if (old && old != friendsPanel.transform) old.gameObject.SetActive(false);
			friendInput = friendsPanel.input;
			friendCode = friendsPanel.code;
			friendStatus = friendsPanel.status;
			contactInfo = friendsPanel.contact;
			copyCode = friendsPanel.copy;
			shareCode = friendsPanel.share;
			sendCode = friendsPanel.send;
			previousContact = friendsPanel.previous;
			nextContact = friendsPanel.next;
			acceptContact = friendsPanel.accept;
			rejectContact = friendsPanel.reject;
			removeContact = friendsPanel.remove;
			cancelContact = friendsPanel.cancel;
			reloadFriends = friendsPanel.refresh;
			closeFriends = friendsPanel.back;
		}

		private void BindFriends()
		{
			if (!friendPanel) return;
			manageFriends.onClick.AddListener(() => {
				friendPanel.SetActive(true);
				friendInput.text = "";
				friendStatus.text = "Enter a 10-character code to send a request.";
				ShowContact(0);
			});
			closeFriends.onClick.AddListener(() => friendPanel.SetActive(false));
			copyCode.onClick.AddListener(() => {
				GUIUtility.systemCopyBuffer = ownCode;
				friendStatus.text = "Friend code copied.";
			});
			shareCode.onClick.AddListener(() => {
				try {
					using var api = new AndroidJavaClass("com.slidoo.auth.SlidooLeaderboard");
					api.CallStatic("shareCode", ownCode);
				} catch (Exception) { friendStatus.text = "Sharing unavailable. Copy your code instead."; }
			});
			sendCode.onClick.AddListener(() => {
				string code = friendInput.text.Trim().ToUpperInvariant();
				if (code.Length != 10) { friendStatus.text = "Enter a 10-character code."; return; }
				Social("code", code);
			});
			reloadFriends.onClick.AddListener(() => Social("list"));
			previousContact.onClick.AddListener(() => ShowContact(contactIndex - 1));
			nextContact.onClick.AddListener(() => ShowContact(contactIndex + 1));
			acceptContact.onClick.AddListener(() => ActOnContact("accept"));
			rejectContact.onClick.AddListener(() => ActOnContact("reject"));
			removeContact.onClick.AddListener(() => ActOnContact("remove"));
			cancelContact.onClick.AddListener(() => ActOnContact("cancel"));
			contactInfo.richText = false;
		}

		private void ActOnContact(string action)
		{
			if (contactIndex < contacts.Length) Social(action, contacts[contactIndex].id);
		}

		private void ShowContact(int index)
		{
			int count = contacts.Length;
			contactIndex = count == 0 ? 0 : (index + count) % count;
			var entry = count == 0 ? null : contacts[contactIndex];
			string state = entry?.status;
			string title = state == "incoming" ? "Request from" : state == "sent" ? "Sent to" : "Friend";
			if (friendsPanel)
				friendsPanel.DisplayContact(contactIndex, count, title,
					entry == null ? "" : PlayerProfileRules.CleanName(entry.name),
					entry == null ? null : RankingAvatar(entry.avatar));
			else contactInfo.text = entry == null ? "No friends or requests yet" :
				$"{contactIndex + 1} / {count}   {title}\n{PlayerProfileRules.CleanName(entry.name)}";
			previousContact.interactable = nextContact.interactable = count > 1;
			acceptContact.gameObject.SetActive(state == "incoming");
			rejectContact.gameObject.SetActive(state == "incoming");
			removeContact.gameObject.SetActive(state == "accepted");
			cancelContact.gameObject.SetActive(state == "sent");
		}

		private void Social(string action, string value = "")
		{
			if (rankingsRequest != null || account != SaveManager.Instance.ActiveAccountId) return;
			socialAction = action;
			rankingsRequest = Guid.NewGuid().ToString("N");
			rankingsDeadline = Time.unscaledTime + 20f;
			rankingsRefreshButton.interactable = false;
			rankingsMessage.text = "Updating friends...";
			if (friendPanel.activeSelf)
			{
				friendStatus.text = rankingsMessage.text;
				if (rankingsView) rankingsMessage.text = "";
			}
			try {
				using var api = new AndroidJavaClass("com.slidoo.auth.SlidooLeaderboard");
				api.CallStatic("social", gameObject.name, rankingsRequest, account, action, value);
			} catch (Exception) { FinishRankings("Friends unavailable. Try again."); }
		}

		private void ReceiveSocial(RankingsReply reply)
		{
			string action = socialAction;
			socialAction = null;
			rankingsRequest = null;
			if (reply.state == "CONTACTS")
			{
				ownCode = friendCode.text = reply.code;
				contacts = reply.rows ?? Array.Empty<RankingEntry>();
				Array.Sort(contacts, (a,b) => {
					int order = (a.status == "incoming" ? 0 : 1).CompareTo(b.status == "incoming" ? 0 : 1);
					return order != 0 ? order : string.CompareOrdinal(a.id,b.id);
				});
				ShowContact(0);
				int pending = 0;
				var rows = new System.Collections.Generic.List<RankingEntry>(personalBoard.rows);
				personalBoard.rank = 1;
				var mine = rows.Find(e => e.mine);
				if (mine == null) { FinishRankings("Refresh your rankings."); return; }
				foreach (var entry in contacts)
				{
					if (entry.status == "incoming") pending++;
					if (entry.status != "accepted" || entry.achieved == 0) continue;
					rows.Add(entry);
					if (RankingEntry.Compare(entry, mine) < 0) personalBoard.rank++;
				}
				rows.Sort(RankingEntry.Compare);
				manageFriends.gameObject.SetActive(true);
				friendStatus.text = lastFriendChange ?? (pending + " incoming requests");
				lastFriendChange = null;
				RenderRankings(personalBoard, rows.ToArray());
				return;
			}
			string message = reply.state switch {
				"DONE" => action == "accept" ? "Friend added." : action == "remove" ? "Friend removed." :
					action == "reject" ? "Request rejected." : action == "cancel" ? "Request cancelled." : "Request sent.",
				"SELF" => "That's your own code.",
				"INVALID" => "Code not found.",
				"EXISTS" => "Already friends or request pending.",
				"STALE" => "Request changed. Refresh and try again.",
				"PERMISSION_DENIED" => "Check Google sign-in and Firestore rules.",
				_ => "Friends unavailable. Try refreshing."
			};
			FinishRankings(message);
			if (friendPanel.activeSelf) friendStatus.text = message;
			if (reply.state == "DONE" && board == Board.Friends)
			{
				lastFriendChange = message;
				friendInput.text = "";
				Social("list");
			}
		}

		private void SwitchBoard(Board next)
		{
			board = next;
			if (!rankingsView) rankingsView = rankingsPopup.GetComponentInChildren<LeaderboardView>(true);
			if (rankingsView)
				rankingsView.Select((int)next, RankingAvatar(SaveManager.Instance?.Data?.profile?.avatarIndex ?? -1));
			lastFriendChange = null;
			rankingsRequest = null;
			canJoin = false;
			if (globalTab) globalTab.interactable = next != Board.Global;
			if (friendsTab) friendsTab.interactable = next != Board.Friends;
			if (weeklyTab) weeklyTab.interactable = next != Board.Weekly;
			socialAction = null;
			if (friendPanel) friendPanel.SetActive(false);
			if (manageFriends) manageFriends.gameObject.SetActive(false);
			if (rankingsHint) rankingsHint.gameObject.SetActive(!rankingsView && next != Board.Friends);
			if (rankingsHint) rankingsHint.text = next == Board.Weekly ? "Best LP per puzzle since Monday (UTC)" : "Top 15 by LP - Tap [+] to add friends";
			ClearRankings();
			if (LeagueUI.Instance) LeagueUI.Instance.Select(next == Board.League);
			if (next != Board.League) LoadRankings(false);
		}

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
			InstallProfilePanels();
			if (friendPanel) friendPanel.SetActive(false);
			if (rankingsPopup) rankingsPopup.SetActive(false);
			if (leaderboardPopup) leaderboardPopup.SetActive(false);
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
			BindFriends();
			globalTab?.onClick.AddListener(() => SwitchBoard(Board.Global));
			friendsTab?.onClick.AddListener(() => SwitchBoard(Board.Friends));
			weeklyTab?.onClick.AddListener(() => SwitchBoard(Board.Weekly));
			if (LeagueUI.Instance) LeagueUI.Instance.tab.onClick.AddListener(() => SwitchBoard(Board.League));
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
			if (accountEmail != null)
			{
				string email = GetAccountEmail(account);
				accountEmail.richText = false;
				accountEmail.text = email;
				accountEmail.gameObject.SetActive(email.Length > 0);
			}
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
							var progress = achievementProgressLabels[j];
							var amount = progress.transform.parent.Find("RewardCoins")?.GetComponent<TMP_Text>();
							if (amount) amount.text = "+" + achievement2.RewardCoins;
							progress.text = flag ? "Unlocked" : $"{num5} / {achievement2.target}";
							if (!amount && flag) progress.text = $"+{achievement2.RewardCoins} coins";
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
				leaderboardScore.text = $"{LeaderboardPoints.Total(gameSaveData).lp} LP";
			}
			if (statsPanel)
			{
				statsPanel.Display(gameSaveData, nameInput.text, avatar.texture ? avatar.texture : RankingAvatar(selectedAvatar));
			}
			else if (leaderboardStats != null)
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
				if (!statsPanel && onlineStatus != null)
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

		private static string GetAccountEmail(string activeAccountId)
		{
			if (string.IsNullOrEmpty(activeAccountId)) return "";
			string text = PlayerPrefs.GetString("SLIDOO_EMAIL_" + activeAccountId, "");
#if UNITY_ANDROID && !UNITY_EDITOR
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
#endif
			return text.Trim();
		}

		public void OpenLogout()
		{
			if (logoutPopup == null || string.IsNullOrEmpty(SaveManager.Instance?.ActiveAccountId)) return;
			string text = GetAccountEmail(SaveManager.Instance.ActiveAccountId);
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
			if (friendPanel && friendPanel.activeSelf) { friendPanel.SetActive(false); return true; }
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
				SwitchBoard(Board.Global);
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
			if (friendPanel) friendPanel.SetActive(false);
			socialAction = null;
			rankingsPopup.SetActive(value: false);
			if (rankingsFromHome)
			{
				rankingsFromHome = false;
				leaderboardPopup.SetActive(false);
				if (gameObject.activeSelf) Close();
				profileContent.SetActive(true);
				leaderboardContent.SetActive(true);
			}
			return true;
		}

        [Header("Leaderboard preview")]
        [Tooltip("Show labelled local examples for guests or empty Global and Weekly boards.")]
        public bool showSampleRankings = true;
        private static readonly string[] SampleNames = {
            "MangoFox", "PandaJoy", "SunnyBee", "BluePeak", "PixelPaws",
            "CocoBear", "StarFinch", "MintOwl", "RubyRay", "PuzzlePop",
            "LunaCat", "KiwiKid", "MapleSky", "PeachBud", "LittleLeo"
        };
        private static readonly int[] LifetimeSample = {
            10840, 10150, 9870, 9240, 8610, 8090, 7350, 6980, 6040, 5710, 4950, 4260, 3520, 2840, 1980
        };
        private static readonly int[] WeeklySample = {
            1740, 1520, 1430, 1290, 1100, 970, 860, 750, 690, 540, 430, 380, 260, 180, 90
        };

        // These display-only rows have no Firebase ID, invite callback or personal standing.
        internal void AddSampleRows(bool weekly, bool editPreview = false)
        {
            var scores = weekly ? WeeklySample : LifetimeSample;
            var parent = rankingsScroll.content;
            for (int i = 0; i < scores.Length; i++)
            {
                int player = weekly ? (i * 7 + 3) % SampleNames.Length : i;
                var copy = Instantiate(rankingsRowTemplate, parent);
                copy.name = "Sample " + (i + 1);
                if (editPreview) copy.gameObject.hideFlags = HideFlags.DontSave;
                if (copy.TryGetComponent<LeaderboardRow>(out var row))
                    row.Bind(i + 1, SampleNames[player], scores[i], RankingAvatar(player % 6), false, null);
                else copy.text = $"#{i + 1}   {SampleNames[player]}   {scores[i]} LP";
                copy.gameObject.SetActive(true);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
        }

        private bool ShowSamples(string caption)
        {
            if (!showSampleRankings || board == Board.Friends || !rankingsScroll || !rankingsRowTemplate) return false;
            ClearRankings();
            AddSampleRows(board == Board.Weekly);
            rankingsScroll.StopMovement();
            rankingsScroll.verticalNormalizedPosition = 1f;
            rankingsMessage.text = "Sample rankings  /  " + caption;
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
			if (instance == null || string.IsNullOrEmpty(instance.ActiveAccountId) || Application.isEditor)
            {
                if (!ShowSamples(Application.isEditor ? (board == Board.Weekly ? "Weekly" : "All time") : "Sign in for live scores"))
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
			string week = instance.VerifiedWeek;
			var score = LeaderboardPoints.Total(instance.Data);
			if (board == Board.Weekly && week.Length == 0)
			{
				FinishRankings("Waiting for server time. Tap Refresh.");
				return;
			}
			var weeklyScore = LeaderboardPoints.Total(instance.Data, week);
			rankingsRequest = Guid.NewGuid().ToString("N");
			rankingsDeadline = Time.unscaledTime + 20f;
			rankingsRefreshButton.interactable = false;
			rankingsMessage.text = (join ? "Joining leaderboard..." : "Loading rankings...");
			try
			{
				using AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.slidoo.auth.SlidooLeaderboard");
				androidJavaClass.CallStatic("load", base.gameObject.name, rankingsRequest, instance.ActiveAccountId, text, score.Values(), num, join, board.ToString(), LeaderboardPoints.MondayMillis(week), weeklyScore.Values());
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
			if (socialAction != null) { ReceiveSocial(rankingsReply); return; }
			if (rankingsReply.state != "ok")
			{
				FinishRankings((rankingsReply.state == "UNAUTHENTICATED") ? "Sign in with Google and try again." : "Rankings unavailable. Try again.");
				return;
			}
			if (board == Board.Friends && rankingsReply.joined && friendPanel)
			{
				personalBoard = rankingsReply;
				rankingsRequest = null;
				Social("list");
				return;
			}
			RenderRankings(rankingsReply, rankingsReply.rows ?? Array.Empty<RankingEntry>());
		}

		private void RenderRankings(RankingsReply rankingsReply, RankingEntry[] array)
		{
			ClearRankings();
			int num = 0;
			int num2 = 0;
			RankingEntry previous = null;
			foreach (RankingEntry rankingEntry in array)
			{
				if (rankingEntry != null)
				{
					num++;
					if (previous == null || RankingEntry.Compare(previous, rankingEntry) != 0)
					{
						num2 = num;
					}
					previous = rankingEntry;
					TMP_Text tMP_Text = UnityEngine.Object.Instantiate(rankingsRowTemplate, rankingsScroll.content);
					if (tMP_Text.TryGetComponent<LeaderboardRow>(out var card))
					{
						string uid = rankingEntry.id;
						UnityEngine.Events.UnityAction invite = null;
						if (board != Board.Friends && rankingsReply.joined && !rankingEntry.mine && !string.IsNullOrEmpty(uid))
							invite = () => Social("invite", uid);
						card.Bind(num2, PlayerProfileRules.CleanName(rankingEntry.name), rankingEntry.lp,
							RankingAvatar(rankingEntry.avatar), rankingEntry.mine, invite);
						tMP_Text.gameObject.SetActive(true);
						continue;
					}
					tMP_Text.richText = false;
					RawImage componentInChildren = tMP_Text.GetComponentInChildren<RawImage>(includeInactive: true);
					if (componentInChildren != null)
					{
						componentInChildren.texture = ((rankingEntry.avatar >= 0 && rankingEntry.avatar < avatarPresets.Length) ? avatarPresets[rankingEntry.avatar] : null);
						componentInChildren.enabled = componentInChildren.texture != null;
					}
					string text = PlayerProfileRules.CleanName(rankingEntry.name);
					tMP_Text.text = string.Format("#{0}   {1}{2}   ·   {3} LP", num2, text, rankingEntry.mine ? " (You)" : "", rankingEntry.lp);
					if (board != Board.Friends && rankingsReply.joined && !rankingEntry.mine && !string.IsNullOrEmpty(rankingEntry.id))
					{
						string id = rankingEntry.id;
						tMP_Text.text += "  [+]";
						Button row = tMP_Text.GetComponent<Button>();
						if (row != null) row.onClick.AddListener(() => Social("invite", id));
					}
					tMP_Text.gameObject.SetActive(value: true);
				}
			}
			rankingsScroll.StopMovement();
			LayoutRebuilder.ForceRebuildLayoutImmediate(rankingsScroll.content);
			rankingsScroll.verticalNormalizedPosition = 1f;
			if (rankingsView) rankingsView.Show(rankingsReply.rank, rankingsReply.best, rankingsReply.joined);
			canJoin = !rankingsReply.joined;
			rankingsActionLabel.text = (canJoin ? "Join Rankings" : "Refresh");
            if (array.Length == 0 && board != Board.Friends && showSampleRankings)
            {
                FinishRankings("");
                ShowSamples(canJoin ? "Join to compete" : "No scores yet");
                return;
            }
			if (canJoin)
			{
				FinishRankings("Join to share your name, avatar, lifetime and weekly LP.");
			}
			else if (board == Board.Weekly && rankingsReply.best == 0)
			{
				FinishRankings("Solve a puzzle this week to rank.");
			}
			else if (rankingsReply.rank > 0)
			{
				if (rankingsView)
					FinishRankings(board == Board.Weekly ? "Top 15   /   Resets Monday (UTC)" :
						board == Board.Friends ? "" : "Top 15   /   All time");
				else FinishRankings($"Your Rank: #{rankingsReply.rank}  ·  {rankingsReply.best} LP");
			}
			else
			{
				FinishRankings($"Rank unavailable  ·  {rankingsReply.best} LP");
			}
		}

		private void FinishRankings(string message)
		{
			rankingsRequest = null;
			if (socialAction != null && friendPanel && friendPanel.activeSelf) friendStatus.text = message;
			socialAction = null;
			rankingsMessage.text = message;
			if (rankingsView && manageFriends && manageFriends.gameObject.activeSelf && board == Board.Friends)
				rankingsMessage.text = "";
			rankingsRefreshButton.interactable = true;
		}

		private void ClearRankings()
		{
			for (int i = rankingsScroll.content.childCount - 1; i >= 0; --i)
            {
                var item = rankingsScroll.content.GetChild(i);
				if (item != rankingsRowTemplate.transform)
				{
					item.gameObject.SetActive(value: false);
					if (Application.isPlaying) UnityEngine.Object.Destroy(item.gameObject);
                    else UnityEngine.Object.DestroyImmediate(item.gameObject);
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
				status.text = "Enter a name with 1â€“24 characters";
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
