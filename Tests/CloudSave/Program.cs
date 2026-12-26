using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using Slidoo;
using UnityEngine;

class Program
{
    static int checks;
    static void Check(bool value, string description) { if (!value) throw new Exception(description); checks++; }
    static void Set(object target, string field, object value) => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    static void Call(object target, string method) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    static SaveManager Fresh()
    {
        typeof(SaveManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
        var save = new SaveManager(); Call(save, "Awake"); return save;
    }
    static string Reply(string uid, string request, string state, long revision, string payload)
        => JsonSerializer.Serialize(new { uid, request, state, revision, payload });
    static void Main()
    {
        PlayerPrefs.Values.Clear();
        Check(!PlayerProfileRules.ValidName("   \n"), "Empty profile name rejected");
        Check(PlayerProfileRules.CleanName("  Sneha   Sharma\n ") == "Sneha Sharma", "Name whitespace normalized");
        Check(PlayerProfileRules.ValidName(new string('a', 24)) && !PlayerProfileRules.ValidName(new string('a', 25)), "Name limit enforced");
        var lpData = new GameSaveData();
        LeaderboardPoints.Level(lpData,3,29,3,25,45.125f,25,false,"2026-11-23");
        var copied = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(lpData));
        Check(LeaderboardPoints.Total(copied).lp == 200 && LeaderboardPoints.Total(copied,"2026-11-23").millis == 45125, "LP save round trip");
        Check(LeaderboardPoints.Total(copied,"2026-11-30").lp == 0, "Previous week excluded after reload");
        var save = Fresh();
        Check(save.IsPristine, "Fresh installation is eligible for cloud restore");
        save.BindAuthenticatedAccount("alice");
        Check(save.IsPristine, "Fresh guest migration remains eligible for restore");
        save.Transact(s => { s.coins = 727; s.modes[0].levels[0].stars = 3; return true; });
        Check(save.Data.coins == 777, "First puzzle grants 50 coins at save time");
        Check(!save.IsPristine, "Local progress is authoritative after changes");
        save.Transact(s => { s.profile.customName = "Sneha"; s.profile.avatarIndex = 2; return true; });
        save.BindAuthenticatedAccount("bob");
        Check(string.IsNullOrEmpty(save.Data.profile.customName), "Profile name does not leak between accounts");
        Check(save.Data.coins != 777 && save.Data.modes[0].levels[0].stars == 0, "Accounts do not share currency or stars");
        save.BindAuthenticatedAccount("alice");
        Check(save.Data.coins == 777, "Account switch preserves original profile");
        Check(save.Data.profile.customName == "Sneha" && save.Data.profile.avatarIndex == 2, "Profile name and avatar survive switching");
        save = Fresh();
        Check(save.ActiveAccountId == "alice" && save.Data.coins == 777, "Offline restart retains account cache");

        var sync = new CloudSaveSync(); Set(sync, "saves", save); sync.Authenticate("alice");
        string local = save.ExportJson();
        var remoteData = JsonUtility.FromJson<GameSaveData>(local); remoteData.coins = 500;
        string remote = JsonUtility.ToJson(remoteData);
        Check(remote.Contains("Sneha"), "Cloud snapshot includes edited profile");
        Set(sync, "sent", local); Set(sync, "request", "first");
        sync.OnCloudSaveResult(Reply("alice", "first", "conflict", 5, remote));
        Check(save.Data.coins == 777, "Genuine conflict keeps device currency");
        Check(PlayerPrefs.GetString("SLIDOO_CLOUD_v1_alice_previous_remote") == remote, "Competing remote save is backed up");
        Set(sync, "request", "ack");
        sync.OnCloudSaveResult(Reply("alice", "ack", "synced", 6, local));
        save.Transact(s => { s.coins = 700; return true; });
        Set(sync, "request", "stale");
        sync.OnCloudSaveResult(Reply("bob", "stale", "conflict", 10, remote));
        sync.OnCloudSaveResult(Reply("alice", "old-request", "conflict", 10, remote));
        Check(save.Data.coins == 700, "Other-account and outdated callbacks ignored");
        Set(sync, "sent", save.ExportJson()); Set(sync, "request", "ack2");
        sync.OnCloudSaveResult(Reply("alice", "ack2", "synced", 7, save.ExportJson()));
        Set(sync, "request", "pull");
        sync.OnCloudSaveResult(Reply("alice", "pull", "conflict", 8, remote));
        Check(save.Data.coins == 500, "Unchanged device restores newer cloud save without adding currencies");
        Check(PlayerPrefs.GetString("SLIDOO_SAVE_v1_account_alice_before_cloud").Contains("700"), "Local recovery snapshot retained");
        Check(!save.RestoreCloudJson("{\"modes\":null}") && save.Data.coins == 500, "Malformed cloud payload cannot replace progress");
        UIManager.Instance.CurrentScreen = UIScreen.Gameplay;
        Set(sync, "request", "during-play");
        sync.OnCloudSaveResult(Reply("alice", "during-play", "conflict", 9, local));
        Check(save.Data.coins == 500, "Cloud restore deferred during active puzzle");
        UIManager.Instance.CurrentScreen = UIScreen.MainMenu;
        WorldMetaUI.Instance = new WorldMetaUI();
        Set(sync, "request", "during-world");
        sync.OnCloudSaveResult(Reply("alice", "during-world", "conflict", 9, local));
        Check(save.Data.coins == 500, "Cloud restore deferred during world task");
        WorldMetaUI.Instance = null;
        Check(save.Data.worldMeta.completedLevelIds.Length == 1, "Accepted cloud save backfills meta stars");
        var legacyPayload = JsonUtility.FromJson<GameSaveData>(save.ExportJson());
        legacyPayload.worldMeta = null;
        string canonical = SaveManager.NormalizeWorldSnapshot(JsonUtility.ToJson(legacyPayload));
        Check(JsonUtility.FromJson<GameSaveData>(canonical).worldMeta.completedLevelIds.Length == 1, "Old cloud baseline normalized without fake conflict");
        sync.Disconnect();
        save.SwitchToGuest();
        Check(string.IsNullOrEmpty(save.ActiveAccountId) && !PlayerPrefs.HasKey("SLIDOO_ACTIVE_ACCOUNT_v1"), "Sign out clears the remembered account");
        Check(save.Data.coins != 500 && string.IsNullOrEmpty(save.Data.profile.customName), "Sign out loads the separate guest profile");
        string guest = save.ExportJson();
        UIManager.Instance.CurrentScreen = UIScreen.MainMenu;
        sync.OnCloudSaveResult(Reply("alice", "during-play", "conflict", 9, local));
        Check(save.ExportJson() == guest, "Pending account callbacks cannot overwrite guest progress after logout");
        save = Fresh();
        Check(string.IsNullOrEmpty(save.ActiveAccountId) && save.ExportJson() == guest, "Restart after logout stays in guest mode");
        save.Transact(s => { s.coins = 222; s.profile.customName = "GuestName"; return true; });
        save.BindAuthenticatedAccount("alice");
        Check(save.Data.coins == 500 && save.Data.profile.customName == "Sneha" && save.Data.profile.avatarIndex == 2, "Signing back in restores the account without guest data overwriting it");
        save.SwitchToGuest();
        // Current account policy deliberately starts a fresh guest on logout.
        Check(save.Data.coins != 222 && string.IsNullOrEmpty(save.Data.profile.customName), "Logout does not reopen the previous guest profile");
        guest = save.ExportJson();
        save.SwitchToGuest();
        Check(save.ExportJson() == guest, "Repeated guest logout is harmless");
        int before=save.Data.coins;
        save.RefreshDaily();
        Check(save.Data.coins==before && !save.DailyRewardsReady,"Offline refresh cannot grant daily coins");
        Check(save.SpinWheel()==-1,"Offline unverified spin rejected");
        save.Calendar.Ready=true;save.Calendar.Day="2026-12-11";
        save.RefreshDaily();
        Check(save.Data.coins==before+save.EconomyConfig.dailyLoginCoins,"Verified day grants daily login once");
        int verifiedCoins=save.Data.coins;
        save.RefreshDaily();save.RefreshDaily();
        Check(save.Data.coins==verifiedCoins,"Repeated same-day refresh does not duplicate reward");
        save.Data.economy.freeUndoUsed=2;
        save.Calendar.Ready=false;save.Calendar.Day="2099-01-01";save.RefreshDaily();
        Check(save.Data.economy.day=="2026-12-11" && save.Data.economy.freeUndoUsed==2,"Unverified future date cannot reset quotas");
        save.Calendar.Ready=true;save.Calendar.Day="2026-12-12";save.RefreshDaily();
        Check(save.Data.economy.freeUndoUsed==0 && save.Data.coins==verifiedCoins+save.EconomyConfig.dailyLoginCoins,"New verified day resets once");
        save.Data.economy.day="2099-01-01";save.Data.economy.freeUndoUsed=2;
        int preserved=save.Data.coins;save.RefreshDaily();
        Check(save.Data.economy.day=="2026-12-12" && save.Data.economy.freeUndoUsed==2 && save.Data.coins==preserved,"Legacy future dates recover without extra rewards");
        PlayerPrefs.Values.Clear();
        save = Fresh();
        int start = save.Data.coins;
        save.Transact(s => { s.modes[0].levels[0].stars = 1; return false; });
        Check(save.Data.coins == start && save.Data.rewardedAchievements.Count == 0, "Rejected changes pay nothing");
        var old = JsonUtility.FromJson<GameSaveData>(save.ExportJson());
        old.rewardedAchievements = null;
        old.challenges.bestStreakDays = 7;
        Check(save.RestoreCloudJson(JsonUtility.ToJson(old)) && save.Data.coins == start + 150, "Legacy streak earns once on restore");
        save = Fresh();
        Check(save.Data.coins == start + 150, "Reopening preserves paid keys");
        save.Transact(s => {
            foreach (var mode in s.modes) foreach (var level in mode.levels) level.stars = 3;
            s.challenges.bestStreakDays = 30;
            s.challenges.firstWins = new bool[13];
            for (int i = 0; i < 13; i += 4) s.challenges.firstWins[i] = true;
            return true;
        });
        Check(save.Data.coins == start + 2350 && save.Data.rewardedAchievements.Count == 14, "All 14 rewards stack exactly once");
        save.SaveData();
        Check(save.RestoreCloudJson(save.ExportJson()) && Fresh().Data.coins == start + 2350, "Save and cloud round trip cannot duplicate payouts");
        var grants = new LeagueGrants { coins=150, swap=1, hint=2, undo=2 };
        var wallet = save.Data.coins;
        int hints = save.Data.economy.hintStock;
        Check(save.Transact(grants.Apply) && save.Data.coins == wallet + 150 && save.Data.economy.hintStock == hints+2, "League payout");
        save = Fresh();
        Check(!save.Transact(grants.Apply) && save.Data.coins == wallet+150, "Claim replay after restart");
        grants.coins += 100;
        Check(save.Transact(grants.Apply) && save.Data.coins == wallet+250 && save.Data.economy.hintStock == hints+2, "Only new grants added");
        Check(!save.Transact(new LeagueGrants { coins=150 }.Apply), "Ignore stale league response");
        Console.WriteLine($"Passed {checks} account/cloud-save checks (in-memory PlayerPrefs and JSON adapters; no Firebase network).");
    }
}

// Headless adapters; the production SaveManager and sync state machine above are compiled unchanged.
namespace UnityEngine
{
    public class ScriptableObject { }
    public class CreateAssetMenuAttribute : Attribute { public string menuName; }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    public class HideInInspector : Attribute { }
    public class RangeAttribute : Attribute { public RangeAttribute(int min, int max) { } }
    public static class Resources { public static T Load<T>(string name) where T : new() => new T(); }
    public class Object { public static void Destroy(object obj) { } }
    public class SerializeField : Attribute { }
    public class MinAttribute : Attribute { public MinAttribute(float value) { } }
    public class GameObject { public string name = "Test"; public T AddComponent<T>() where T : new() => new T(); }
    public class MonoBehaviour { public GameObject gameObject = new GameObject(); public T GetComponent<T>() where T : class => null; public void Destroy(object obj) { } }
    public static class Time { public static float unscaledTime; }
    public static class Debug { public static void LogWarning(object o) { } public static void LogException(Exception e) => throw e; }
    public static class Random { public static int Range(int a, int b) => a; }
    public static class Mathf { public static int Max(int a, int b) => Math.Max(a,b); public static float Clamp01(float v) => Math.Clamp(v,0,1); public static int RoundToInt(float v) => (int)Math.Round(v); }
    public static class PlayerPrefs
    {
        public static Dictionary<string,string> Values = new Dictionary<string,string>();
        public static bool HasKey(string key) => Values.ContainsKey(key);
        public static string GetString(string key, string fallback = "") => Values.TryGetValue(key, out var value) ? value : fallback;
        public static void SetString(string key, string value) => Values[key] = value;
        public static void DeleteKey(string key) => Values.Remove(key);
        public static void Save() { }
    }
    public static class JsonUtility
    {
        static JsonSerializerOptions options = new JsonSerializerOptions { IncludeFields = true };
        public static string ToJson(object obj) => JsonSerializer.Serialize(obj, obj.GetType(), options);
        public static T FromJson<T>(string json) => JsonSerializer.Deserialize<T>(json, options);
        public static void FromJsonOverwrite(string json, object obj)
        { var data = JsonSerializer.Deserialize(json, obj.GetType(), options); foreach (var f in obj.GetType().GetFields()) f.SetValue(obj, f.GetValue(data)); }
    }
}
namespace UnityEngine.Scripting { public class PreserveAttribute : Attribute { } }
namespace Slidoo
{
    // Network boundary is unavailable in these offline persistence tests.
    public class ServerCalendar
    {
        public bool Ready { get; set; }
        public string Day { get; set; } = "1970-01-01";
        public void RecordPlay() { }
        public void ClearPendingPlay() { }
    }
    public enum UIScreen { MainMenu, Gameplay }
    public class UIManager { public static UIManager Instance = new UIManager(); public UIScreen CurrentScreen; }
    public class WorldMetaUI { public static WorldMetaUI Instance; }
    public class GameManager { public static GameManager Instance; public void MarkPowerupUsed() { } }
    public class ChallengeRuntime { public static ChallengeRuntime Instance; public bool AllowsPowerup(Powerup p) => true; }
}
