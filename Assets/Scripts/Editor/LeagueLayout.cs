using System.Linq;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static class LeagueLayout
{
    static TMP_FontAsset font;
    static Sprite Art(string path) => AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/"+path+".png")
        .OfType<Sprite>().OrderByDescending(s=>s.rect.width*s.rect.height).First();
    static RectTransform Node(Transform p,string name)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.gameObject.layer=p.gameObject.layer;
        r.SetParent(p,false);
        return r;
    }
    static void Fill(RectTransform r,float inset=0,float top=0,float bottom=0)
    {
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
        r.offsetMin=new Vector2(inset,bottom);r.offsetMax=new Vector2(-inset,-top);
    }
    static void At(Transform t,float x,float y,float w,float h)
    {
        var r=(RectTransform)t;
        r.anchorMin=r.anchorMax=Vector2.up;
        r.pivot=Vector2.one*.5f;
        r.sizeDelta=new Vector2(w,h);
        r.anchoredPosition=new Vector2(x+w*.5f,-y-h*.5f);
        r.localScale=Vector3.one;
    }
    static Image Pic(Transform p,string n,Sprite sp,float x,float y,float w,float h,bool fit=false)
    {
        var t=Node(p,n);At(t,x,y,w,h);
        var img=t.gameObject.AddComponent<Image>();
        img.raycastTarget=false;img.sprite=sp;img.preserveAspect=fit;
        return img;
    }
    static TMP_Text Text(Transform p,string n,string value,float x,float y,float w,float h,int size)
    {
        var r=Node(p,n);At(r,x,y,w,h);
        var t=r.gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font;t.fontSharedMaterial=font.material;t.fontStyle=FontStyles.Bold;
        t.fontSize=t.fontSizeMax=size;t.fontSizeMin=21;t.enableAutoSizing=true;
        t.textWrappingMode=TextWrappingModes.NoWrap;t.alignment=TextAlignmentOptions.Center;
        t.text=value;t.color=new Color32(75,31,12,255);t.raycastTarget=false;
        return t;
    }
    static Button Btn(Transform p,string n,string value,float x,float y,float w,float h,string bg="Gold",int size=36)
    {
        var pic=Pic(p,n,Art("Leaderboard/"+bg),x,y,w,h);
        pic.raycastTarget=true;
        var b=pic.gameObject.AddComponent<Button>();b.targetGraphic=pic;
        var colors=b.colors;colors.disabledColor=new Color32(255,202,83,255);
        colors.pressedColor=new Color32(255,185,84,255);b.colors=colors;
        var label=Text(pic.transform,"Label",value,0,0,w,h,size);
        Fill(label.rectTransform,9,5,7);
        return b;
    }
    static RectTransform Modal(Transform root,string n,int height,out Button close)
    {
        var shade=Pic(root,n,null,0,0,1,1);Fill(shade.rectTransform);
        shade.raycastTarget=true;shade.color=new Color(0.08f,0.03f,0,.67f);
        var panel=Pic(shade.transform,"Panel",Art("Common/Glossy Floral Wooden Game Panel"),0,0,980,height);
        var r=panel.rectTransform;r.anchorMin=r.anchorMax=Vector2.one*.5f;r.anchoredPosition=Vector2.zero;
        r.gameObject.AddComponent<SocialPanelFit>();
        var x=Pic(r,"Close",Object.FindFirstObjectByType<PlayerProfileUI>(FindObjectsInactive.Include).rankingsBackButton.image.sprite,838,43,105,105,true);
        x.raycastTarget=true;close=x.gameObject.AddComponent<Button>();close.targetGraphic=x;
        return r;
    }

    [MenuItem("Slidoo/Leaderboard/Install league panels")]
    public static void Install()
    {
        if(Application.isPlaying) return;
        var profile=Object.FindFirstObjectByType<PlayerProfileUI>(FindObjectsInactive.Include);
        if(!profile || !profile.rankingsPopup || profile.transform.parent.Find("League Hub"))return;
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset");
        var root=Node(profile.transform.parent,"League Hub");Fill(root);
        var ui=root.gameObject.AddComponent<LeagueUI>();ui.profile=profile;
        var panel=profile.rankingsPopup.transform.Find("Panel");
        var badges=AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/Common/AchievementBadges.png").OfType<Sprite>();
        ui.badges=new[]{Art("Leaderboard/Third"),Art("Leaderboard/Second"),Art("Leaderboard/First"),
            Art("streak/Puzzle Pro_ Interlocking Gold and Green-3"),badges.First(s=>s.name=="Trophy"),Art("streak/Slidoo legend crown badge-5")};
        ui.tab=Btn(panel,"Tab_League","League",0,0,196,91,"Cream",36);
        var tabs=new[]{profile.globalTab,profile.friendsTab,profile.weeklyTab,ui.tab};
        for(int i=0;i<4;i++)
        {
            var b=tabs[i];At(b.transform,78+209*i,186,197,95);
            b.image.sprite=Art("Leaderboard/Cream");b.image.preserveAspect=false;
            var label=b.GetComponentInChildren<TMP_Text>(true);
            label.gameObject.SetActive(false);
            var text=Text(b.transform,"Tab Title",new[]{"Global","Friends","Weekly","League"}[i],9,7,179,77,39);
            var c=b.colors;c.disabledColor=new Color32(255,192,60,255);b.colors=c;
        }
        ui.regular=new[]{profile.rankingsMessage.gameObject,profile.rankingsScroll.gameObject,
            panel.Find("Your Standing").gameObject,profile.rankingsRefreshButton.gameObject};
        var page=Node(panel,"League");Fill(page);ui.page=page.gameObject;
        ui.badge=Pic(page,"League Badge",ui.badges[0],100,284,106,106,true);
        ui.title=Text(page,"League Name","Bronze League",218,283,650,61,47);
        ui.countdown=Text(page,"Countdown","Ends in 6d 12h 30m 00s",218,342,650,46,32);
        var viewport=Node(page,"Group Scroll");Fill(viewport,102,399,343);
        viewport.gameObject.AddComponent<Image>().color=new Color(1,.8f,.45f,.12f);
        viewport.gameObject.AddComponent<RectMask2D>();
        ui.scroll=viewport.gameObject.AddComponent<ScrollRect>();ui.scroll.viewport=viewport;
        ui.scroll.horizontal=false;ui.scroll.scrollSensitivity=42;ui.scroll.movementType=ScrollRect.MovementType.Clamped;
        var content=Node(viewport,"Content");ui.scroll.content=content;
        content.anchorMin=Vector2.up;content.anchorMax=Vector2.one;content.sizeDelta=Vector2.zero;
        content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;
        var group=content.gameObject.AddComponent<VerticalLayoutGroup>();
        group.childControlWidth=group.childControlHeight=true;group.childForceExpandHeight=false;var regularLayout=profile.rankingsScroll.content.GetComponent<VerticalLayoutGroup>();
        group.spacing=regularLayout.spacing;group.padding=regularLayout.padding;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        var row=Object.Instantiate(profile.rankingsRowTemplate.gameObject,content,false);
        row.SetActive(false);row.name="League Row Template";ui.template=row.GetComponent<LeaderboardRow>();
        ui.notice=Text(viewport,"Status","Solve a puzzle to join a group.",0,0,728,120,37);
        ui.notice.rectTransform.anchorMin=ui.notice.rectTransform.anchorMax=Vector2.one*.5f;
        ui.notice.rectTransform.anchoredPosition=Vector2.zero;ui.notice.textWrappingMode=TextWrappingModes.Normal;
        var foot=Node(page,"Standing");
        foot.anchorMin=foot.anchorMax=new Vector2(.5f,0);foot.sizeDelta=new Vector2(980,350);foot.anchoredPosition=new Vector2(0,175);
        Pic(foot,"My Rank",Art("Leaderboard/Gold"),104,8,772,128);
        ui.standing=Text(foot,"Rank","Unranked",140,15,700,59,44);
        ui.progress=Text(foot,"Progress","3 different levels unlock rewards",120,71,740,51,31);
        ui.refresh=Btn(foot,"Refresh","Refresh",109,153,240,93,"Cream",34);
        ui.rewards=Btn(foot,"View Rewards","Rewards",366,153,240,93);
        ui.pending=Btn(foot,"Weekly Result","Result",623,153,240,93,"Self");
        var actions=Node(foot,"Actions");At(actions,92,149,796,99);
        foreach (var b in new[]{ui.refresh,ui.rewards,ui.pending}) b.transform.SetParent(actions,false);
        var line=actions.gameObject.AddComponent<HorizontalLayoutGroup>();
        line.childAlignment=TextAnchor.MiddleCenter;
        line.childControlWidth=line.childControlHeight=line.childForceExpandHeight=line.childForceExpandWidth=false;
        line.spacing=17;
        ui.pending.gameObject.SetActive(false);
        page.gameObject.SetActive(false);
        var stats=profile.leaderboardPopup.GetComponentInChildren<PlayerStatsPanel>(true);
        At(stats.rankings.transform,109,1163,370,108);
        var rankingsLabel=stats.rankings.GetComponentInChildren<TMP_Text>(true);
        Fill(rankingsLabel.rectTransform,16,8,8);
        rankingsLabel.text="Rankings";
        PrefabUtility.RecordPrefabInstancePropertyModifications(rankingsLabel);
        PrefabUtility.RecordPrefabInstancePropertyModifications(rankingsLabel.rectTransform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(stats.rankings.transform);
        ui.stats=Btn(stats.transform,"League Stats","League Stats",500,1163,370,108);
        var info=Modal(root,"League Rewards",1450,out ui.closeInfo);
        ui.info=info.parent.gameObject;
        Text(info,"Heading","Weekly Rewards",130,103,720,91,70);
        ui.infoBadge=Pic(info,"Badge",ui.badges[0],408,193,164,154,true);
        ui.previous=Btn(info,"Previous","<",175,219,114,98,"Gold",57);
        ui.next=Btn(info,"Next",">",691,219,114,98,"Gold",57);
        ui.rewardTitle=Text(info,"Tier","Bronze League",100,346,780,81,60);
        Text(info,"Eligibility","Finish 3 different levels by Monday 00:00 UTC",96,428,788,53,32);
        var ranks=new[]{"1st","2nd","3rd","4 - 5","6 - 10","11 - 20","21 - 25","26 - 30"};
        var bonuses=new[]{"1 Swap, 2 Hints, 2 Undo","2 Hints, 2 Undo","1 Hint, 2 Undo","1 Hint","1 Undo","","",""};
        ui.amounts=new TMP_Text[8];
        for(int i=0;i<8;i++){
            var strip=Pic(info,"Rank "+ranks[i],Art("Leaderboard/"+(i==0?"Gold":i==1?"Silver":i==2?"Bronze":"Cream")),102,497+i*87,776,79);
            Text(strip.transform,"Placement",ranks[i],14,6,163,64,37);
            Pic(strip.transform,"Coin",Art("Glossy Golden Star Coin"),190,12,54,54,true);
            ui.amounts[i]=Text(strip.transform,"Amount",ui.prizes[i].ToString(),251,5,106,65,39);
            Text(strip.transform,"Bonus",bonuses[i],366,7,390,62,30);
        }
        ui.history=Text(info,"League History","Sign in to see your stats.",129,1196,722,127,32);
        ui.info.SetActive(false);
        var result=Modal(root,"Weekly Result",1190,out ui.dismiss);
        ui.result=result.parent.gameObject;
        ui.resultTitle=Text(result,"Headline","Promoted!",99,95,782,127,88);
        ui.resultBadge=Pic(result,"Badge",ui.badges[1],310,234,360,340,true);
        ui.transition=Text(result,"Movement","Bronze  to  Silver",90,575,800,85,59);
        ui.placement=Text(result,"Placement","Rank #1    •    2,450 LP",104,662,772,68,43);
        Pic(result,"Reward Plate",Art("Leaderboard/Cream"),124,750,732,176);
        ui.coin=Pic(result,"Coin",Art("Glossy Golden Star Coin"),210,769,85,85,true);
        ui.payout=Text(result,"Coins","+150 coins",298,764,444,88,62);
        ui.extras=Text(result,"Power-ups","1 Swap  +  2 Hints  +  2 Undo",160,853,660,58,37);
        ui.claim=Btn(result,"Claim","Claim",225,951,530,122,"Gold",60);
        ui.claimLabel=ui.claim.GetComponentInChildren<TMP_Text>();
        foreach(var badge in new[]{ui.badge,ui.resultBadge,ui.infoBadge})
        {
            var emblem=Pic(badge.transform,"Emblem",Art("streak/Golden star wooden milestone badge-1"),0,0,1,1,true);
            var er=emblem.rectTransform;
            er.anchorMin=new Vector2(.24f,.29f);er.anchorMax=new Vector2(.76f,.81f);
            er.offsetMin=er.offsetMax=Vector2.zero;
        }
        ui.result.SetActive(false);
        EditorSceneManager.MarkSceneDirty(profile.gameObject.scene);
    }
}