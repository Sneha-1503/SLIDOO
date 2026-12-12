using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Slidoo
{
    [DisallowMultipleComponent]
    public sealed class ServerCalendar : MonoBehaviour
    {
        [SerializeField] private string firebaseProjectId = "slidoo-36f2e";
        private readonly TrustedDayClock clock = new TrustedDayClock();
        private bool inFlight;
        private double nextCheck;
        private int generation;
        private string pendingPlayAccount;
        private SaveManager saves;
        private const string LastDayKey = "SLIDOO_VERIFIED_SERVER_DAY_v1";
        private string lastDay;
        public bool Ready => clock.TryDay(Time.realtimeSinceStartupAsDouble, out _);
        public string Day => Ready ? clock.LastDay : lastDay ?? "1970-01-01";
        public string Status { get; private set; } = "Connect to verify daily rewards";
        [Serializable] private class QueryReply { public string readTime; }
        [Serializable] private class ReplyList { public QueryReply[] items; }
        private void Awake()
        {
            saves = GetComponent<SaveManager>();
            lastDay = PlayerPrefs.GetString(LastDayKey, "1970-01-01");
        }
        private void Update()
        {
            if (!inFlight && Time.realtimeSinceStartupAsDouble >= nextCheck) StartCoroutine(Verify());
        }
        private void OnApplicationPause(bool paused) { ResetVerification(); }
        private void OnApplicationFocus(bool focused) { ResetVerification(); }
        private void ResetVerification()
        {
            clock.Invalidate(); generation++; inFlight=false; nextCheck=0;
            Status="Connect to verify daily rewards";
        }
        public void RecordPlay()
        {
            if (saves == null) return;
            // Queue only this session's play; never backdate a reward using an offline device date.
            pendingPlayAccount=saves.ActiveAccountId;
            if (Ready) GrantPendingPlay();
        }
        public void ClearPendingPlay() => pendingPlayAccount=null;
        private void GrantPendingPlay()
        {
            if (!Ready || pendingPlayAccount==null) return;
            string account=pendingPlayAccount;pendingPlayAccount=null;
            if(account!=saves.ActiveAccountId)return;
            saves.Transact(data=>ChallengeRules.RecordPlay(data,saves.ChallengeConfig,clock.LastDay));
        }
        private IEnumerator Verify()
        {
            inFlight=true;int token=++generation;
            nextCheck=Time.realtimeSinceStartupAsDouble+60;
            if(Application.internetReachability==NetworkReachability.NotReachable)
            {inFlight=false;Status="Connect to verify daily rewards";yield break;}
            Status="Checking server date...";
            // Firestore emits readTime even for an empty result. This collection holds NO player data.
            string url="https://firestore.googleapis.com/v1/projects/"+firebaseProjectId+"/databases/(default)/documents:runQuery";
            using(var request=new UnityWebRequest(url,"POST"))
            {
                request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes("{\"structuredQuery\":{\"from\":[{\"collectionId\":\"serverClock\"}],\"limit\":1}}"));
                request.downloadHandler=new DownloadHandlerBuffer();request.timeout=15;
                request.SetRequestHeader("Content-Type","application/json");
                yield return request.SendWebRequest();
                if(token!=generation)yield break;
                inFlight=false;
                if(request.result!=UnityWebRequest.Result.Success)
                {
                    Status="Connect to verify daily rewards";
                    if(request.responseCode==403)Debug.LogWarning("[ServerCalendar] Publish the serverClock block from firestore.rules to enable trusted daily dates.");
                    yield break;
                }
                ReplyList response=null;
                try { response=JsonUtility.FromJson<ReplyList>("{\"items\":"+request.downloadHandler.text+"}"); }
                catch(Exception) { /* Fail closed on malformed replies. */ }
                if(response?.items==null || response.items.Length==0 ||
                    !clock.Accept(response.items[response.items.Length-1].readTime,Time.realtimeSinceStartupAsDouble))
                {Status="Server date unavailable. Please try again.";yield break;}
                lastDay=clock.LastDay;PlayerPrefs.SetString(LastDayKey,lastDay);PlayerPrefs.Save();
                Status="Daily reset: 00:00 UTC";
                nextCheck=Time.realtimeSinceStartupAsDouble+600;
                saves.ServerDateVerified();GrantPendingPlay();
            }
        }
    }
}
