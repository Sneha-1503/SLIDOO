using UnityEngine;

namespace Slidoo
{
    /// <summary>
    /// Persists all game progress and settings via PlayerPrefs (JSON).
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        [SerializeField] private EconomyConfig economyConfig = new EconomyConfig();
        public EconomyConfig EconomyConfig => economyConfig;
        [SerializeField] private ChallengeConfig challengeConfig = new ChallengeConfig();
        public ChallengeConfig ChallengeConfig => challengeConfig;
        private float nextDayCheck;
        public static string Today => System.DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        private const string SAVE_KEY = "SLIDOO_SAVE_v1";

        public GameSaveData Data { get; private set; }
        public event System.Action OnDataSaved;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            LoadData();
            RefreshDaily();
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
                }
                catch
                {
                    Debug.LogWarning("[SaveManager] Corrupt save – resetting.");
                    Data = new GameSaveData();
                }
            }
            else
            {
                Data = new GameSaveData();
            }
        }

        private void Update()
        {
            if (Time.unscaledTime < nextDayCheck) return;
            nextDayCheck = Time.unscaledTime + 30;
            RefreshDaily();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused && Data != null) RefreshDaily();
        }

        public void RefreshDaily()
        {
            if (Data == null) return;
            var state = Data.economy;
            if (state != null && state.version > 0 && state.welcomeClaimed && state.loginClaimed
                && string.CompareOrdinal(Today, state.day) <= 0
                && Data.challenges != null && Data.challenges.dailyIds.Length == 3
                && string.CompareOrdinal(Today, Data.challenges.day) <= 0) return;
            Transact(save => { EconomyRules.Initialize(save, economyConfig, Today); ChallengeRules.Refresh(save, Today); return true; });
        }

        public bool Transact(System.Func<GameSaveData, bool> change)
        {
            var previous = Data;
            var updated = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(previous));
            if (!change(updated)) return false;
            try
            {
                string json = JsonUtility.ToJson(updated);
                PlayerPrefs.SetString(SAVE_KEY, json);
                PlayerPrefs.Save();
                Data = updated;
            }
            catch (System.Exception exception)
            {
                PlayerPrefs.SetString(SAVE_KEY, JsonUtility.ToJson(previous));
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
            if (ChallengeRuntime.Instance != null && !ChallengeRuntime.Instance.AllowsPowerup(type)) return false;
            bool used = Transact(save => EconomyRules.Consume(save, economyConfig, type));
            if (used && GameManager.Instance != null) GameManager.Instance.MarkPowerupUsed();
            return used;
        }

        public bool BuyPowerup(Powerup type)
        {
            RefreshDaily();
            return Transact(save => EconomyRules.BuyPowerup(save, economyConfig, type));
        }

        public int SpinWheel()
        {
            RefreshDaily();
            int total = 0;
            foreach (int weight in economyConfig.wheelWeights) total += Mathf.Max(0, weight);
            if (total <= 0) return -1;
            int reward = EconomyRules.ChooseSpin(economyConfig, Random.Range(0, total));
            return Transact(save => EconomyRules.Spin(save, reward)) ? reward : -1;
        }

        public bool BuyOrEquipCosmetic(bool frame, int index) =>
            Transact(save => EconomyRules.BuyOrEquip(save, economyConfig, frame, index));

        public bool ClaimVerifiedReward(CoinReward type, string completionId)
        {
            RefreshDaily();
            return Transact(save => EconomyRules.ClaimReward(save, type, completionId));
        }

        private void NotifySaved()
        {
            if (OnDataSaved == null) return;
            foreach (System.Action listener in OnDataSaved.GetInvocationList())
            {
                try { listener(); }
                catch (System.Exception exception) { Debug.LogException(exception); }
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

