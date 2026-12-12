using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slidoo
{
    public sealed class PlayGamesService : MonoBehaviour
    {
        public static PlayGamesService Instance { get; private set; }
        public string Status { get; private set; } = "Play Games is not configured yet";
        public event Action<string> StatusChanged;
        private PlayGamesConfig config;
        private SaveManager saves;
        private string uid, player, request, uiPending;
        private float nextAttempt, started;
        private bool authenticating;
        private Job active;
        private readonly Queue<Job> jobs = new Queue<Job>();
        private sealed class Job { public string operation, id, key; public long value; }
        [Serializable] private class Reply { public string request, state, player; }

        public static PlayGamesService Ensure()
        {
            if (Instance == null)
            {
                var go = new GameObject("SlidooPlayGamesService");
                DontDestroyOnLoad(go); go.AddComponent<PlayGamesService>();
            }
            return Instance;
        }
        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            config = Resources.Load<PlayGamesConfig>("PlayGamesConfig");
        }
        public void BindAccount(string account)
        {
            if (string.IsNullOrEmpty(account) || uid == account) return;
            uid = account; player = null; request = null; active = null;
            jobs.Clear(); authenticating = false; nextAttempt = 0;
        }
        public void ShowLeaderboards() => Open("leaderboards");
        public void Disconnect()
        {
            uid = player = request = uiPending = null;
            active = null;
            jobs.Clear();
            authenticating = false;
        }
        public void ShowAchievements() => Open("achievements");
        private bool Configured => config != null && config.enabledForBuild && long.TryParse(config.applicationId, out var id) && id > 0;
        private void Open(string operation)
        {
            if (!Configured) { SetStatus("Play Games setup is pending"); return; }
            if (string.IsNullOrEmpty(uid)) { SetStatus("Sign in with Google first"); return; }
#if UNITY_ANDROID && !UNITY_EDITOR
            uiPending = operation; nextAttempt = 0;
#else
            SetStatus("Leaderboards and achievements open in the Android app");
#endif
        }
        private void Update()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            saves = SaveManager.Instance;
            if (!Configured || saves == null || string.IsNullOrEmpty(uid) || saves.ActiveAccountId != uid) return;
            if (request != null)
            {
                if (Time.unscaledTime - started < 45) return;
                request = null; active = null; authenticating = false; jobs.Clear();
                nextAttempt = Time.unscaledTime + 60; SetStatus("Play Games will retry when online");
            }
            if (Time.unscaledTime < nextAttempt || Application.internetReachability == NetworkReachability.NotReachable) return;
            // Do not show platform sign-in or social screens over an active puzzle.
            if (UIManager.Instance == null || UIManager.Instance.CurrentScreen == UIScreen.Gameplay) return;
            if (string.IsNullOrEmpty(player)) { Authenticate(); return; }
            if (uiPending != null)
            {
                active = new Job { operation = uiPending, id = "" }; uiPending = null; Send(); return;
            }
            if (jobs.Count == 0) Collect();
            if (jobs.Count == 0) { nextAttempt = Time.unscaledTime + 30; return; }
            active = jobs.Dequeue(); Send();
#endif
        }
        private void Collect()
        {
            string prefix = "SLIDOO_PGS_v1_" + uid + "_" + player + "_";
            foreach (var board in config.leaderboards)
            {
                if (board == null || string.IsNullOrWhiteSpace(board.id)) continue;
                long value = PlayGamesProgress.Read(saves.Data, board.metric);
                long.TryParse(PlayerPrefs.GetString(prefix + board.id, "0"), out var sent);
                if (value > sent) jobs.Enqueue(new Job { operation = "score", id = board.id, value = value, key = prefix + board.id });
            }
            foreach (var achievement in config.achievements)
            {
                if (achievement == null || string.IsNullOrWhiteSpace(achievement.id) || achievement.target <= 0) continue;
                if (!PlayerPrefs.HasKey(prefix + achievement.id) && PlayGamesProgress.Read(saves.Data, achievement.metric) >= achievement.target)
                    jobs.Enqueue(new Job { operation = "unlock", id = achievement.id, value = 1, key = prefix + achievement.id });
            }
        }
        private void Authenticate()
        {
            request = Guid.NewGuid().ToString("N"); started = Time.unscaledTime; authenticating = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using (var bridge = new AndroidJavaClass("com.slidoo.auth.SlidooPlayGames")) bridge.CallStatic("authenticate", gameObject.name, request); }
            catch (Exception) { Fail("Play Games unavailable; check Android configuration"); }
#endif
        }
        private void Send()
        {
            request = Guid.NewGuid().ToString("N"); started = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using (var bridge = new AndroidJavaClass("com.slidoo.auth.SlidooPlayGames")) bridge.CallStatic("perform", gameObject.name, request, player, active.operation, active.id, active.value); }
            catch (Exception) { Fail("Play Games will retry when online"); }
#endif
        }
        [UnityEngine.Scripting.Preserve]
        public void OnPlayGamesResult(string json)
        {
            Reply reply;
            try { reply = JsonUtility.FromJson<Reply>(json); } catch (Exception) { return; }
            if (reply == null || request == null || reply.request != request || SaveManager.Instance?.ActiveAccountId != uid) return;
            request = null;
            if (authenticating)
            {
                authenticating = false;
                if (reply.state != "authenticated" || string.IsNullOrEmpty(reply.player))
                { Fail("Connect your Play Games profile in Google Play Games settings, then try again"); return; }
                // Never submit a different local account's progress to this device's previously linked PGS profile.
                string binding = "SLIDOO_PGS_BIND_" + reply.player;
                if (PlayerPrefs.HasKey(binding) && PlayerPrefs.GetString(binding) != uid)
                { Fail("Choose the Play Games profile linked to this game account"); return; }
                PlayerPrefs.SetString(binding, uid); PlayerPrefs.Save();
                player = reply.player; nextAttempt = 0; SetStatus("Play Games connected"); return;
            }
            if (reply.state != "ok" || reply.player != player)
            { player = null; Fail("Play Games could not sync; retry pending"); return; }
            if (active != null && !string.IsNullOrEmpty(active.key))
            { PlayerPrefs.SetString(active.key, active.value.ToString(System.Globalization.CultureInfo.InvariantCulture)); PlayerPrefs.Save(); }
            active = null; nextAttempt = Time.unscaledTime + .5f; SetStatus("Play Games updated");
        }
        private void Fail(string message)
        {
            request = null; active = null; jobs.Clear(); authenticating = false; uiPending = null;
            nextAttempt = Time.unscaledTime + 60; SetStatus(message);
        }
        private void SetStatus(string message) { Status = message; StatusChanged?.Invoke(message); }
        private void OnApplicationFocus(bool focus)
        {
            if (focus && request == null) { player = null; jobs.Clear(); nextAttempt = 0; }
        }
    }
}
