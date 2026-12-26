using System;
using UnityEngine;

namespace Slidoo
{
    /// <summary>Android account backup. Sync only at the home screen, never replace an active puzzle.</summary>
    public sealed class CloudSaveSync : MonoBehaviour
    {
        [SerializeField, Min(10)] private float syncInterval = 30;
        public bool ReadyForLeague(string account) => !string.IsNullOrEmpty(uid) && uid == account && initialSyncComplete && deferred == null;
        private bool initialSyncComplete;
        public string Status { get; private set; } = "Sign in to back up progress";
        private SaveManager saves;
        private string uid, request, sent, baseline;
        private long revision;
        private float nextSync, started;
        private bool inFlight;
        private Reply deferred;
        private string Key => "SLIDOO_CLOUD_v1_" + uid;
        [Serializable] private class Metadata { public long revision; public string baseline; }
        [Serializable] private class Reply
        {
            public string uid, request, state, payload;
            public long revision;
        }

        private void Awake() { saves = GetComponent<SaveManager>(); }

        public void Authenticate(string accountId)
        {
            if (string.IsNullOrEmpty(accountId)) return;
            if (uid == accountId) return;
            initialSyncComplete = false;
            uid = accountId; request = null; inFlight = false; deferred = null;
            revision = 0; baseline = "";
            try
            {
                var metadata = JsonUtility.FromJson<Metadata>(PlayerPrefs.GetString(Key, "{}"));
                if (metadata != null) { revision = metadata.revision; baseline = metadata.baseline ?? ""; }
            }
            catch (Exception) { /* Unknown baseline must not discard device progress. */ }
            nextSync = 0;
        }

        private bool AtHome => UIManager.Instance != null && UIManager.Instance.CurrentScreen == UIScreen.MainMenu && WorldMetaUI.Instance == null;
        public void Disconnect()
        {
            initialSyncComplete = false;
            uid = request = sent = baseline = null;
            deferred = null;
            inFlight = false;
            revision = 0;
            Status = "Sign in to back up progress";
        }
        private void Update()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (string.IsNullOrEmpty(uid) || saves == null || saves.ActiveAccountId != uid || !AtHome) return;
            if (deferred != null) { var reply = deferred; deferred = null; Apply(reply); }
            if (inFlight && Time.unscaledTime - started > 45)
            { inFlight = false; request = null; nextSync = Time.unscaledTime + 30; Status = "Saved on device; cloud retry pending"; }
            if (inFlight || Time.unscaledTime < nextSync || Application.internetReachability == NetworkReachability.NotReachable) return;
            Sync();
#endif
        }

        private void Sync()
        {
            sent = saves.ExportJson();
            if (System.Text.Encoding.UTF8.GetByteCount(sent) >= 690000)
            { Status = "Save exceeds cloud size limit"; nextSync = Time.unscaledTime + 300; return; }
            request = Guid.NewGuid().ToString("N");
            inFlight = true; started = Time.unscaledTime; Status = "Backing up progress...";
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.slidoo.auth.SlidooCloudSave"))
                    bridge.CallStatic("sync", gameObject.name, uid, request, revision, sent);
            }
            catch (Exception e)
            { inFlight = false; nextSync = Time.unscaledTime + 60; Status = "Cloud save unavailable"; Debug.LogWarning("[CloudSave] " + e.Message); }
#endif
        }

        [UnityEngine.Scripting.Preserve]
        public void OnCloudSaveResult(string json)
        {
            Reply reply;
            try { reply = JsonUtility.FromJson<Reply>(json); }
            catch (Exception) { return; }
            if (reply == null || reply.uid != uid || reply.request != request || saves.ActiveAccountId != uid) return;
            inFlight = false;
            if (!AtHome) { deferred = reply; nextSync = float.PositiveInfinity; return; }
            Apply(reply);
        }

        private void Apply(Reply reply)
        {
            request = null;
            nextSync = Time.unscaledTime + syncInterval;
            if (reply.state == "synced")
            {
                Remember(reply.revision, sent);
                Status = "Progress backed up";
                return;
            }
            if (reply.state == "conflict")
            {
                string local = saves.ExportJson();
                // No new device changes: pull newer cloud progress. Genuine conflicts: device wins.
                bool restore = CloudSavePolicy.ShouldRestore(local, SaveManager.NormalizeWorldSnapshot(baseline), saves.IsPristine, reply.payload);
                if (restore)
                {
                    if (!saves.RestoreCloudJson(reply.payload))
                    { Status = "Cloud save could not be restored"; nextSync = Time.unscaledTime + 300; return; }
                    Remember(reply.revision, saves.ExportJson());
                    Status = "Cloud progress restored";
                }
                else
                {
                    // Back up the competing cloud copy before the user's device-wins policy is applied.
                    PlayerPrefs.SetString(Key + "_previous_remote", reply.payload ?? "");
                    PlayerPrefs.Save();
                    revision = reply.revision;
                    Status = "Updating cloud with this device's progress";
                }
                nextSync = Time.unscaledTime + 2;
                return;
            }
            Status = reply.state == "PERMISSION_DENIED" ? "Publish Firestore rules to enable cloud saves" : "Saved on device; cloud retry pending";
            nextSync = Time.unscaledTime + 60;
            Debug.LogWarning("[CloudSave] " + reply.state + ": " + Status);
        }

        private void Remember(long value, string json)
        {
            initialSyncComplete = true;
            revision = value; baseline = json;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new Metadata { revision = revision, baseline = baseline }));
            PlayerPrefs.Save();
        }
    }
}
