using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Scripting;
using TMPro;

namespace Slidoo
{
    [DefaultExecutionOrder(-40)]
    public sealed class LeagueUI : MonoBehaviour
    {
        [Serializable] public class Row
        {
            public string name;
            public int lp, rank, avatar, zone, solved;
            public bool mine;
        }
        [Serializable] public class Result
        {
            public long week;
            public int tier, next, rank, lp, solved, coins, hint, swap, undo;
        }
        [Serializable] public class Reply
        {
            public string request, state;
            public bool joined;
            public long now,end;
            public int tier,highest,best,promotions,podiums;
            public Row[] rows;
            public Result pending;
            public LeagueGrants totals;
        }
        public static LeagueUI Instance { get; private set; }
        public PlayerProfileUI profile;
        public Button tab, refresh, rewards, stats, pending, claim, dismiss, closeInfo, previous, next;
        public GameObject page, info, result;
        public GameObject[] regular;
        public ScrollRect scroll;
        public LeaderboardRow template;
        public Image badge, infoBadge, resultBadge, coin;
        public TMP_Text title, countdown, notice, standing, progress, history;
        public TMP_Text rewardTitle, resultTitle, placement, transition, payout, extras, claimLabel;
        public TMP_Text[] amounts;
        public Sprite[] badges;
        public string[] names = {"Bronze","Silver","Gold","Diamond","Champion","SLIDOO Legend"};
        public Color promotion = new Color32(171,255,148,255), relegation = new Color32(255,165,154,255);
        public Color personal = new Color32(255,221,80,255);
        public Sprite[] confetti;
        // Rows follow the eight brackets shown in the reward panel.
        public int[] prizes = {150,120,100,75,50,30,20,10,200,150,120,100,75,50,30,15,
            250,200,150,125,100,75,50,25,300,250,200,150,125,100,75,40,
            400,300,250,200,150,125,100,50,500,400,300,250,200,150,125,75};
        readonly System.Collections.Generic.List<LeaderboardRow> pool = new System.Collections.Generic.List<LeaderboardRow>(30);
        Reply data;
        string uid, request, action;
        float deadline, nextCheck, nextTick, ends;
        long shown;
        int tier;
        bool viewingStats;
        CloudSaveSync cloud;

        void Awake()
        {
            Instance=this;
            refresh.onClick.AddListener(()=>Fetch("read"));
            rewards.onClick.AddListener(()=>OpenInfo(false));
            stats.onClick.AddListener(()=>OpenInfo(true));
            previous.onClick.AddListener(()=>Tier(tier-1));
            next.onClick.AddListener(()=>Tier(tier+1));
            closeInfo.onClick.AddListener(()=>info.SetActive(false));
            dismiss.onClick.AddListener(()=>result.SetActive(false));
            pending.onClick.AddListener(ShowResult);
            claim.onClick.AddListener(()=>Fetch("claim"));
        }
        void OnDestroy(){ if(Instance==this) Instance=null; }
        public static bool CloseOnBack()
        {
            if(!Instance) return false;
            if(Instance.result.activeSelf) Instance.result.SetActive(false);
            else if(Instance.info.activeSelf) Instance.info.SetActive(false);
            else return false;
            return true;
        }

        public void Select(bool active)
        {
            foreach(var item in regular) item.SetActive(!active);
            tab.interactable=!active;
            page.SetActive(active);
            if(!active) return;
            ResetUser();
            Render(data);
            Fetch("read");
        }

        void ResetUser()
        {
            var id=SaveManager.Instance?.ActiveAccountId ?? "";
            if(uid==id) return;
            uid=id; data=null; request=null; shown=0; ends=0; nextCheck=0;
            info.SetActive(false);result.SetActive(false);
            refresh.interactable=true;
            if(page.activeSelf) Render(null);
        }

        void Update()
        {
            var save=SaveManager.Instance;
            if(!save) return;
            ResetUser();
            float now=Time.realtimeSinceStartup;
            if(request!=null && now>deadline) Fail();
            if(now<nextTick) return;
            nextTick=now+1;
            if(page.activeInHierarchy && ends>0)
            {
                var left=TimeSpan.FromSeconds(Math.Max(0,ends-now));
                countdown.text=$"Ends in {left.Days}d {left.Hours:00}h {left.Minutes:00}m {left.Seconds:00}s";
            }
            if(string.IsNullOrEmpty(uid)||!UIManager.Instance||UIManager.Instance.CurrentScreen!=UIScreen.MainMenu) return;
            if(ends>0 && now>=ends){ ends=0; nextCheck=0; countdown.text="Updating week..."; }
            if(request==null && now>=nextCheck && !result.activeSelf) Fetch(page.activeInHierarchy||info.activeSelf?"read":"check");
            if(data?.pending!=null && data.pending.week>0 && shown!=data.pending.week && !profile.gameObject.activeInHierarchy &&
                !info.activeSelf && !result.activeSelf && !WorldMetaUI.Instance && save.PendingRewards.Count==0)
            {
                foreach(Transform sibling in transform.parent)
                    if(sibling!=transform && sibling.gameObject.activeInHierarchy) return;
                if(UIManager.Instance.LoginPromptOpen) return;
                ShowResult();
            }
        }

        void Fetch(string what)
        {
            ResetUser();
            if(request!=null && (action=="claim" || what=="check")) return;
            nextCheck=Time.realtimeSinceStartup+300;
            if(string.IsNullOrEmpty(uid) || Application.isEditor)
            {
                if (Application.isEditor && Application.isPlaying && page.activeInHierarchy && profile.showSampleRankings) { Preview();return; }
                notice.text="Sign in with Google on Android to compete.";
                return;
            }
            if(!cloud) cloud=SaveManager.Instance.GetComponent<CloudSaveSync>();
            if(!cloud || !cloud.ReadyForLeague(uid))
            {
                notice.text="Waiting for cloud sync. Check your connection.";
                nextCheck=Time.realtimeSinceStartup+15;
                return;
            }
            action=what;
            request=Guid.NewGuid().ToString("N");
            deadline=Time.realtimeSinceStartup+42;
            refresh.interactable=false;
            if(what=="claim"){claim.interactable=false;claimLabel.text="Saving...";}
            if(what=="read" && (data?.rows?.Length??0)==0) notice.text="Loading your league...";
#if UNITY_ANDROID && !UNITY_EDITOR
            try {
                using var api=new AndroidJavaClass("com.slidoo.auth.SlidooLeaderboard");
                api.CallStatic("league",gameObject.name,request,uid,what,what=="claim"?data.pending.week:0L);
            } catch(Exception){Fail();}
#else
            Fail();
#endif
        }

#if UNITY_EDITOR
        [ContextMenu("Preview weekly result in Play Mode")]
        void PreviewResult()
        {
            if(!Application.isPlaying) return;
            Present(new Result {tier=2,next=3,coins=200,lp=2320,rank=2,hint=2,undo=2});
            claim.interactable=false;
            claimLabel.text="Preview";
            StartCoroutine(Pop());
            WinConfetti.Play(result.transform,confetti,64,3);
        }
#endif
        void Preview()
        {
            var rows=new Row[30];
            for(int i=0;i<rows.Length;i++)
                rows[i]=new Row{name=i==6?"You":"Player "+(i+1),avatar=i%6,rank=i+1,
                    lp=2450-70*i,zone=i<5?1:i>=25?-1:0,solved=4,mine=i==6};
            Render(new Reply {tier=1,joined=true,rows=rows});
            countdown.text="Editor preview  /  Sample group";
        }

        void Fail()
        {
            request=null;refresh.interactable=true;claim.interactable=true;
            if((data?.rows?.Length??0)>0) progress.text="Offline  •  Showing last standings";
            else notice.text="League offline. Tap Refresh to retry.";
            nextCheck=Time.realtimeSinceStartup+60;
            if(info.activeSelf) history.text="League stats unavailable. Try again later.";
            if(result.activeSelf) claimLabel.text="Retry";
        }

        [Preserve] public void OnLeagueReply(string json)
        {
            if(request==null || !SaveManager.Instance || uid!=SaveManager.Instance.ActiveAccountId) return;
            Reply r;
            try {r=JsonUtility.FromJson<Reply>(json);} catch(Exception){Fail();return;}
            if(r==null || r.request!=request) return;
            if(r.state!="ok" || r.tier<0 || r.tier>=names.Length || r.end<=r.now){ Fail();return; }
            request=null;refresh.interactable=true;
            if(r.totals!=null && cloud && cloud.ReadyForLeague(uid))
            {
                var save=SaveManager.Instance;
                var old=save.Data.leagueGrants;
                if(r.totals.coins>(old?.coins??0) && !save.Transact(r.totals.Apply))
                {
                    Fail();
                    return;
                }
            }
            else if(action=="claim"){Fail();return;}
            ends=Time.realtimeSinceStartup+(r.end-r.now)/1000f;
            if(action=="claim")
            {
                claim.interactable=true;
                if(result.activeSelf) StartCoroutine(Collect());
            }
            if(action=="check" && (page.activeInHierarchy || info.activeSelf)){Fetch("read");return;}
            data=r;
            if(page.activeInHierarchy) Render(r);
            if(info.activeSelf)
            {
                if(viewingStats) Tier(r.tier);
                History();
            }
        }

        public void Render(Reply r)
        {
            int current=r?.tier??0;
            title.text=names[current]+" League";
            Badge(badge,current);
            countdown.text=r==null?"Monday reset (UTC)":"";
            nextTick=0;
            pending.gameObject.SetActive(r?.pending!=null && r.pending.week>0);
            notice.text=r==null?"Sign in to compete":!r.joined?"Join Global rankings first, then solve a puzzle.":
                "Solve a puzzle this week to join a group.";
            progress.text="3 different levels unlock rewards";
            standing.text="Unranked";
            foreach(var item in pool) item.gameObject.SetActive(false);
            if(r?.rows==null || r.rows.Length==0) return;
            notice.text="";
            int cutoff=0, index=0;
            foreach(var row in r.rows){
                if(index>=30) break;
                if(index==pool.Count) pool.Add(Instantiate(template,scroll.content));
                var card=pool[index++];
                var avatars=profile.avatarPresets;
                var portrait=avatars.Length>0?avatars[Mathf.Clamp(row.avatar,0,avatars.Length-1)]:null;
                card.Bind(row.rank,row.name,row.lp,portrait,row.mine,null);
                card.plate.sprite=card.normal;
                card.plate.color=row.mine?personal:row.zone>0?promotion:row.zone<0?relegation:Color.white;
                card.gameObject.SetActive(true);
                if(row.zone>0) cutoff=row.lp;
                if(!row.mine)continue;
                standing.text=$"#{row.rank}   /   {r.rows.Length}      {row.lp:N0} LP";
                string zone=row.zone>0?"Promotion zone":row.zone<0?"Demotion zone":"Safe zone";
                progress.text=row.solved<3?$"{zone}   •   {row.solved}/3 levels for rewards":
                    (row.zone<=0 && cutoff>0?$"{zone}   •   {Math.Max(0,cutoff-row.lp)} LP to cutoff":zone+"   •   Rewards unlocked");
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.verticalNormalizedPosition=1;
        }

        void OpenInfo(bool fromStats)
        {
            viewingStats=fromStats;
            transform.SetAsLastSibling();
            info.SetActive(true);
            Tier(data?.tier??0);
            History();
            if(fromStats) Fetch("read");
        }
        void History()
        {
            if(data==null){history.text=string.IsNullOrEmpty(uid)?"Sign in with Google to see your stats.":"Waiting for league sync...";return;}
            var mine=Array.Find(data.rows??Array.Empty<Row>(),x=>x.mine);
            history.text=$"{names[data.tier]}   •   This week {(mine==null?"-":"#"+mine.rank)}   •   Best {(data.best>0?"#"+data.best:"-")}\nHighest {names[data.highest]}   •   {data.promotions} promotions   •   {data.podiums} podiums";
        }
        void Badge(Image image,int index)
        {
            image.sprite=badges[index];
            var emblem=image.transform.Find("Emblem");
            if(emblem) emblem.gameObject.SetActive(index<3);
        }
        public void Tier(int value)
        {
            tier=(value+6)%6;
            rewardTitle.text=names[tier]+" League";
            Badge(infoBadge,tier);
            for(int i=0;i<8;i++)amounts[i].text=prizes[tier*8+i].ToString();
        }
        void ShowResult()
        {
            if(data?.pending==null || data.pending.week<=0 || request!=null && action=="claim")return;
            Present(data.pending);
            if(data.pending.coins>0 || data.pending.next>data.pending.tier){
                WinConfetti.Play(result.transform,confetti,64,3);
                AudioManager.Instance?.PlayWin();
            }
            StartCoroutine(Pop());
        }
        public void Present(Result p)
        {
            shown=p.week;
            transform.SetAsLastSibling();
            result.SetActive(true);
            resultTitle.text=p.next>p.tier?"Promoted!":p.next<p.tier?"League Update":"Week Complete!";
            placement.text=$"Rank #{p.rank}    •    {p.lp:N0} LP";
            transition.text=p.next==p.tier?names[p.tier]+" League":names[p.tier]+"  to  "+names[p.next];
            Badge(resultBadge,p.next);
            coin.enabled=p.coins>0;
            payout.text=p.coins>0?"+"+p.coins+" coins":"No prize this week";
            extras.text=p.coins==0?$"{p.solved}/3 different levels completed":p.swap>0?"1 Swap  +  2 Hints  +  2 Undo":
                p.hint==2?"2 Hints  +  2 Undo":p.hint==1 && p.undo==2?"1 Hint  +  2 Undo":p.hint>0?"1 Hint":p.undo>0?"1 Undo":"";
            claimLabel.text=p.coins>0?"Claim":"Continue";
            claim.interactable=true;
        }
        IEnumerator Pop()
        {
            float start=Time.unscaledTime;
            while(Time.unscaledTime-start<.46f){
                float t=(Time.unscaledTime-start)/.46f;
                resultBadge.transform.localScale=Vector3.one*(1+Mathf.Pow(t-1,2)*(2.7f*t-1));
                yield return null;
            }
            resultBadge.transform.localScale=Vector3.one;
        }
        IEnumerator Collect()
        {
            claim.interactable=false;
            claimLabel.text="Saved!";
            var pos=coin.rectTransform.anchoredPosition;
            for(float t=0;t<1;t+=Time.unscaledDeltaTime*2){
                coin.rectTransform.anchoredPosition=pos+Vector2.up*(95*t*t);
                coin.transform.localScale=Vector3.one*(1-t*t);
                yield return null;
            }
            coin.rectTransform.anchoredPosition=pos;
            coin.transform.localScale=Vector3.one;
            result.SetActive(false);
        }
    }
}
