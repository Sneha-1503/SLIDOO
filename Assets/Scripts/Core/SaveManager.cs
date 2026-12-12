using System;
using UnityEngine;

namespace Slidoo
{
	public class SaveManager : MonoBehaviour
	{
		[SerializeField]
		private EconomyConfig economyConfig = new EconomyConfig();

		[SerializeField]
		private ChallengeConfig challengeConfig = new ChallengeConfig();

		private float nextDayCheck;

		private const string GUEST_SAVE_KEY = "SLIDOO_SAVE_v1";

		private const string ACTIVE_ACCOUNT_KEY = "SLIDOO_ACTIVE_ACCOUNT_v1";

		private const string GUEST_CLAIM_KEY = "SLIDOO_GUEST_CLAIM_v1";

		public static SaveManager Instance { get; private set; }

		public EconomyConfig EconomyConfig => economyConfig;

		public ChallengeConfig ChallengeConfig => challengeConfig;

		public static string Today
		{
			get
			{
				if (!(Instance != null) || !(Instance.Calendar != null))
				{
					return "1970-01-01";
				}
				return Instance.Calendar.Day;
			}
		}

		public ServerCalendar Calendar { get; private set; }

		public bool DailyRewardsReady
		{
			get
			{
				if (Calendar != null)
				{
					return Calendar.Ready;
				}
				return false;
			}
		}

		public string ActiveAccountId { get; private set; } = "";

		private string SAVE_KEY
		{
			get
			{
				if (!string.IsNullOrEmpty(ActiveAccountId))
				{
					return "SLIDOO_SAVE_v1_account_" + ActiveAccountId;
				}
				return "SLIDOO_SAVE_v1";
			}
		}

		public GameSaveData Data { get; private set; }

		public bool IsPristine => PlayerPrefs.GetString(SAVE_KEY + "_pristine", "") == ExportJson();

		public event Action OnDataSaved;

		public void RecordDailyPlay()
		{
			Calendar?.RecordPlay();
		}

		public void ServerDateVerified()
		{
			bool isPristine = IsPristine;
			RefreshDaily();
			if (isPristine)
			{
				MarkPristine();
			}
			NotifySaved();
		}

		private void Awake()
		{
			if (Instance != null)
			{
				UnityEngine.Object.Destroy(base.gameObject);
				return;
			}
			Instance = this;
			ActiveAccountId = PlayerPrefs.GetString("SLIDOO_ACTIVE_ACCOUNT_v1", "");
			bool num = !PlayerPrefs.HasKey(SAVE_KEY);
			LoadData();
			Calendar = GetComponent<ServerCalendar>();
			if (Calendar == null)
			{
				Calendar = base.gameObject.AddComponent<ServerCalendar>();
			}
			RefreshDaily();
			if (num)
			{
				MarkPristine();
			}
			if (GetComponent<CloudSaveSync>() == null)
			{
				base.gameObject.AddComponent<CloudSaveSync>();
			}
		}

		public void LoadData()
		{
			if (PlayerPrefs.HasKey(SAVE_KEY))
			{
				try
				{
					string json = PlayerPrefs.GetString(SAVE_KEY);
					Data = new GameSaveData();
					JsonUtility.FromJsonOverwrite(json, Data);
					return;
				}
				catch
				{
					Debug.LogWarning("[SaveManager] Corrupt save – resetting.");
					Data = new GameSaveData();
					return;
				}
			}
			Data = new GameSaveData();
		}

		public void BindAuthenticatedAccount(string uid)
		{
			if (string.IsNullOrWhiteSpace(uid) || uid == ActiveAccountId)
			{
				return;
			}
			Calendar?.ClearPendingPlay();
			SaveData();
			bool flag = string.IsNullOrEmpty(ActiveAccountId);
			string text = (flag ? JsonUtility.ToJson(Data) : null);
			string key = "SLIDOO_SAVE_v1_account_" + uid;
			bool num = !PlayerPrefs.HasKey(key);
			bool flag2 = IsPristine;
			if (num)
			{
				bool flag3 = flag && !PlayerPrefs.HasKey("SLIDOO_GUEST_CLAIM_v1");
				PlayerPrefs.SetString(key, flag3 ? text : JsonUtility.ToJson(new GameSaveData()));
				if (flag3)
				{
					PlayerPrefs.SetString("SLIDOO_GUEST_CLAIM_v1", uid);
				}
				if (!flag3)
				{
					flag2 = true;
				}
			}
			ActiveAccountId = uid;
			PlayerPrefs.SetString("SLIDOO_ACTIVE_ACCOUNT_v1", uid);
			PlayerPrefs.Save();
			LoadData();
			RefreshDaily();
			if (num && flag2)
			{
				MarkPristine();
			}
			NotifySaved();
		}

		public string ExportJson()
		{
			return JsonUtility.ToJson(Data);
		}

		public void SwitchToGuest()
		{
			if (!string.IsNullOrEmpty(ActiveAccountId))
			{
				Calendar?.ClearPendingPlay();
				SaveData();
				GetComponent<CloudSaveSync>()?.Disconnect();
				ActiveAccountId = "";
				PlayerPrefs.DeleteKey("SLIDOO_ACTIVE_ACCOUNT_v1");
				PlayerPrefs.Save();
				bool num = !PlayerPrefs.HasKey(SAVE_KEY);
				LoadData();
				RefreshDaily();
				if (num)
				{
					MarkPristine();
				}
				NotifySaved();
			}
		}

		private void MarkPristine()
		{
			PlayerPrefs.SetString(SAVE_KEY + "_pristine", ExportJson());
			PlayerPrefs.Save();
		}

		public bool RestoreCloudJson(string json)
		{
			try
			{
				GameSaveData gameSaveData = JsonUtility.FromJson<GameSaveData>(json);
				if (gameSaveData == null || gameSaveData.modes == null || gameSaveData.modes.Length != 4 || gameSaveData.economy == null || gameSaveData.challenges == null || gameSaveData.coins < 0)
				{
					return false;
				}
				ModeSave[] modes = gameSaveData.modes;
				foreach (ModeSave modeSave in modes)
				{
					if (modeSave == null || modeSave.levels == null || modeSave.levels.Length != 30)
					{
						return false;
					}
					LevelSave[] levels = modeSave.levels;
					foreach (LevelSave levelSave in levels)
					{
						if (levelSave == null || levelSave.stars < 0 || levelSave.stars > 3)
						{
							return false;
						}
					}
				}
				EconomyRules.Initialize(gameSaveData, economyConfig, Today, DailyRewardsReady);
				if (DailyRewardsReady)
				{
					ChallengeRules.Refresh(gameSaveData, Today);
				}
				PlayerPrefs.SetString(SAVE_KEY + "_before_cloud", ExportJson());
				PlayerPrefs.SetString(SAVE_KEY, JsonUtility.ToJson(gameSaveData));
				PlayerPrefs.Save();
				Data = gameSaveData;
				NotifySaved();
				return true;
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[CloudSave] Restore rejected: " + ex.Message);
				return false;
			}
		}

		private void Update()
		{
			if (!(Time.unscaledTime < nextDayCheck))
			{
				nextDayCheck = Time.unscaledTime + 30f;
				RefreshDaily();
			}
		}

		private void OnApplicationFocus(bool focused)
		{
			if (focused && Data != null)
			{
				RefreshDaily();
			}
		}

		public void RefreshDaily()
		{
			if (Data == null)
			{
				return;
			}
			if (!DailyRewardsReady)
			{
				if (Data.economy == null || Data.economy.version == 0 || !Data.economy.welcomeClaimed)
				{
					Transact(delegate(GameSaveData save)
					{
						EconomyRules.Initialize(save, economyConfig, Today, verifiedDay: false);
						return true;
					});
				}
				return;
			}
			string week = ChallengeRules.Monday(Today);
			if (string.CompareOrdinal(Data.economy.day, Today) > 0 || string.CompareOrdinal(Data.challenges.day, Today) > 0 || string.CompareOrdinal(Data.challenges.week, week) > 0 || string.CompareOrdinal(Data.challenges.streakDay, Today) > 0)
			{
				Transact(delegate(GameSaveData save)
				{
					if (string.CompareOrdinal(save.economy.day, Today) > 0)
					{
						save.economy.day = Today;
						save.economy.loginClaimed = true;
					}
					if (string.CompareOrdinal(save.challenges.day, Today) > 0)
					{
						save.challenges.day = Today;
					}
					if (string.CompareOrdinal(save.challenges.week, week) > 0)
					{
						save.challenges.week = week;
					}
					if (string.CompareOrdinal(save.challenges.streakDay, Today) > 0)
					{
						save.challenges.streakDay = Today;
					}
					return true;
				});
			}
			EconomyState economy = Data.economy;
			if (economy == null || economy.version <= 0 || !economy.welcomeClaimed || !economy.loginClaimed || string.CompareOrdinal(Today, economy.day) > 0 || Data.challenges == null || Data.challenges.dailyIds.Length != 3 || string.CompareOrdinal(Today, Data.challenges.day) > 0)
			{
				Transact(delegate(GameSaveData save)
				{
					EconomyRules.Initialize(save, economyConfig, Today);
					ChallengeRules.Refresh(save, Today);
					return true;
				});
			}
		}

		public bool Transact(Func<GameSaveData, bool> change)
		{
			GameSaveData data = Data;
			GameSaveData gameSaveData = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
			if (!change(gameSaveData))
			{
				return false;
			}
			try
			{
				string value = JsonUtility.ToJson(gameSaveData);
				PlayerPrefs.SetString(SAVE_KEY, value);
				PlayerPrefs.Save();
				Data = gameSaveData;
			}
			catch (Exception exception)
			{
				PlayerPrefs.SetString(SAVE_KEY, JsonUtility.ToJson(data));
				Debug.LogException(exception);
				return false;
			}
			NotifySaved();
			return true;
		}

		public int PowerupCount(Powerup type)
		{
			RefreshDaily();
			return EconomyRules.Available(Data, economyConfig, type);
		}

		public bool ConsumePowerup(Powerup type)
		{
			RefreshDaily();
			if (ChallengeRuntime.Instance != null && !ChallengeRuntime.Instance.AllowsPowerup(type))
			{
				return false;
			}
			bool num = Transact((GameSaveData save) => EconomyRules.Consume(save, economyConfig, type));
			if (num && GameManager.Instance != null)
			{
				GameManager.Instance.MarkPowerupUsed();
			}
			return num;
		}

		public bool BuyPowerup(Powerup type)
		{
			RefreshDaily();
			return Transact((GameSaveData save) => EconomyRules.BuyPowerup(save, economyConfig, type));
		}

		public int SpinWheel()
		{
			if (!DailyRewardsReady)
			{
				return -1;
			}
			RefreshDaily();
			int num = 0;
			int[] wheelWeights = economyConfig.wheelWeights;
			foreach (int b in wheelWeights)
			{
				num += Mathf.Max(0, b);
			}
			if (num <= 0)
			{
				return -1;
			}
			int reward = EconomyRules.ChooseSpin(economyConfig, UnityEngine.Random.Range(0, num));
			if (!Transact((GameSaveData save) => EconomyRules.Spin(save, reward)))
			{
				return -1;
			}
			return reward;
		}

		public bool BuyOrEquipCosmetic(bool frame, int index)
		{
			return Transact((GameSaveData save) => EconomyRules.BuyOrEquip(save, economyConfig, frame, index));
		}

		public bool ClaimVerifiedReward(CoinReward type, string completionId)
		{
			RefreshDaily();
			return Transact((GameSaveData save) => EconomyRules.ClaimReward(save, type, completionId));
		}

		private void NotifySaved()
		{
			if (this.OnDataSaved == null)
			{
				return;
			}
			Delegate[] invocationList = this.OnDataSaved.GetInvocationList();
			for (int i = 0; i < invocationList.Length; i++)
			{
				Action action = (Action)invocationList[i];
				try
				{
					action();
				}
				catch (Exception exception)
				{
					Debug.LogException(exception);
				}
			}
		}

		public void SaveData()
		{
			PlayerPrefs.SetString(SAVE_KEY, JsonUtility.ToJson(Data));
			PlayerPrefs.Save();
			NotifySaved();
		}

		public void ClearData()
		{
			PlayerPrefs.DeleteKey(SAVE_KEY);
			Data = new GameSaveData();
			RefreshDaily();
		}
	}
}
