#if UNITY_EDITOR
using System.Linq;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// One-time scene migration. All generated objects remain editable in the Hierarchy.
public static class ChallengeCardLayoutSetup
{
    const string Art = "Assets/UI/Sprites/challenges/";
    static readonly Color Brown = new Color(.24f,.10f,.035f);
    static TMP_FontAsset font;
    [InitializeOnLoadMethod] static void Schedule() => EditorApplication.delayCall += Install;
    [MenuItem("Slidoo/Update Editable Challenge Cards")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach(var hub in Object.FindObjectsByType<ChallengeHubUI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(!hub.gameObject.scene.IsValid())continue;
            var data = new SerializedObject(hub);
            var panel=(RectTransform)data.FindProperty("panel").objectReferenceValue;
            if(panel==null)continue;
            if(data.FindProperty("cardLayoutInstalled").boolValue)
            {
                if(data.FindProperty("cardLayoutVersion").intValue<2)
                {
                    foreach(var rect in panel.GetComponentsInChildren<RectTransform>(true))
                    {
                        if(rect.name=="Reward Coin" || rect.name=="Reward Amount")rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,-45);
                        if(rect.name=="Progress Track")rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,-55);
                    }
                    var streak=(TMP_Text)data.FindProperty("streak").objectReferenceValue;
                    if(streak!=null)streak.rectTransform.anchoredPosition=new Vector2(0,-630);
                    data.FindProperty("cardLayoutVersion").intValue=2;data.ApplyModifiedProperties();EditorSceneManager.MarkSceneDirty(hub.gameObject.scene);
                }
                continue;
            }
            Undo.RegisterFullObjectHierarchyUndo(hub.gameObject,"Organize challenge popup");
            font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            var oldChildren=panel.Cast<Transform>().ToArray();
            var archive=Rect("Previous Layout (Inactive)",panel,0,0,1000,1540);
            foreach(var child in oldChildren)child.SetParent(archive,false);
            archive.gameObject.SetActive(false);
            panel.sizeDelta=new Vector2(1000,1540);
            panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.one*.5f;
            panel.anchoredPosition=Vector2.zero;
            var bg=panel.GetComponent<Image>();if(bg==null)bg=panel.gameObject.AddComponent<Image>();
            bg.sprite=Sprite(Art+"ChatGPT Image Nov 29, 2026, 05_52_40 PM-1.png");bg.color=Color.white;bg.type=UnityEngine.UI.Image.Type.Simple;bg.preserveAspect=false;
            Set(data,"closeButton",Button("Close",panel,405,650,95,95,"",Sprite(Art+"ChatGPT Image Nov 29, 2026, 05_52_52 PM-9.png")));
            var wallet=Text("Wallet",panel,0,532,340,48,"0",32);Set(data,"wallet",wallet);
            Image("Coin",panel,-190,532,44,44,Sprite("Assets/UI/Sprites/Glossy Golden Star Coin.png"));
            string[] tabFields={"modesTab","dailyTab","weeklyTab"};
            string[] tabFiles={"05_52_42 PM-2","05_52_43 PM-3","05_52_45 PM-4"};
            for(int i=0;i<3;i++)
            {
                var tab=Button(tabFields[i],panel,-280+i*280,452,270,90,"",Sprite(Art+"ChatGPT Image Nov 29, 2026, "+tabFiles[i]+".png"));
                var line=tab.gameObject.AddComponent<Outline>();line.effectColor=new Color(1,.65f,.02f);line.effectDistance=new Vector2(4,-4);line.enabled=i==0;
                Set(data,tabFields[i],tab);
            }
            var modes=Rect("Play Cards",panel,0,0,1000,1540);
            Set(data,"modesPage",modes.gameObject);
            string[] difficulties={"05_52_47 PM-5","05_52_49 PM-6","05_52_50 PM-7","05_52_51 PM-8"};
            var buttons=new Button[4];
            for(int i=0;i<4;i++)buttons[i]=Button("Difficulty "+ModeConfig.ModeNames[i],modes,-315+i*210,343,200,90,"",Sprite(Art+"ChatGPT Image Nov 29, 2026, "+difficulties[i]+".png"));
            Array(data,"difficultyButtons",buttons);
            string[] titles={"Time Rush","Move Master","Memory Master","Puzzle Marathon"};
            string[] icons={"Assets/UI/Sprites/Gameplay/ChatGPT Image Nov 18, 2026, 10_17_53 PM-2.png","Assets/UI/Sprites/Gameplay/ChatGPT Image Nov 18, 2026, 10_17_51 PM-1.png","Assets/UI/Sprites/Boosters/btn_preview.png","Assets/UI/Sprites/Home/Glossy Trophy Challenges Badge-4.png"};
            var launches=new Button[4];var labels=new TMP_Text[4];var rewards=new TMP_Text[4];
            var coin=Sprite("Assets/UI/Sprites/Glossy Golden Star Coin.png");
            for(int i=0;i<4;i++)
            {
                var card=Rect(titles[i]+" Card",modes,0,175-i*218,840,202);
                Background(card,Sprite(Art+"strip.png"));
                Image("Illustration",card,-324,0,155,i<2?90:135,Sprite(icons[i]));
                var title=Text("Title",card,-35,53,420,52,titles[i],38);title.fontStyle=FontStyles.Bold;title.alignment=TextAlignmentOptions.MidlineLeft;
                labels[i]=Text("Details",card,-35,-1,420,64,i==3?"5 rounds  |  3 lives":"4 x 4  |  120s",29);labels[i].alignment=TextAlignmentOptions.MidlineLeft;
                Image("Reward Coin",card,-225,-45,36,36,coin);
                rewards[i]=Text("Reward Amount",card,-125,-45,150,42,i==3?"90":"10",30);rewards[i].alignment=TextAlignmentOptions.MidlineLeft;
                launches[i]=Button("Play",card,302,0,165,85,"Play",Sprite(Art+"Glossy Cream Leaf Plaque.png"));
            }
            Array(data,"launchButtons",launches);Array(data,"launchLabels",labels);Array(data,"rewardLabels",rewards);
            Set(data,"helpButton",Button("How To Play",modes,0,-627,360,64,"How to play",Sprite(Art+"Glossy Cream Leaf Plaque.png")));
            BuildMissions(data,panel,false);BuildMissions(data,panel,true);
            var help=Rect("How To Play",panel,0,-60,850,1100);Background(help,Sprite("Assets/UI/Sprites/Common/Rounded Beige Panel with Brown Border.png"));
            Text("Heading",help,0,450,700,70,"HOW TO PLAY",42).fontStyle=FontStyles.Bold;
            Text("Rules",help,0,15,710,750,
                "<b>Time Rush</b>\nSolve before the timer ends.\n\n<b>Move Master</b>\nSolve within the move limit.\n\n<b>Memory Master</b>\nMemorize the preview; harder tiers hide tiles.\n\n<b>Puzzle Marathon</b>\nClear 5 rounds with 3 lives. Completed rounds pay immediately.\n\nFree entry. Three paid repeats per type daily.\nDrag uses Tap; Swap and Fix are disabled.\nTimers continue while paused or away.\nMemory preview cannot be purchased.\nQuitting ends the current run.",30);
            Set(data,"helpCloseButton",Button("Got It",help,0,-450,330,80,"Got it",Sprite(Art+"Glossy Cream Leaf Plaque.png")));
            Set(data,"helpPage",help.gameObject);help.gameObject.SetActive(false);
            data.FindProperty("cardLayoutInstalled").boolValue=true;data.FindProperty("cardLayoutVersion").intValue=2;data.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(hub.gameObject.scene);
            Debug.Log("[SLIDOO] Editable challenge cards installed. Save the scene to retain the layout.");
        }
    }
    static void BuildMissions(SerializedObject data,RectTransform panel,bool weekly)
    {
        string prefix=weekly?"weekly":"daily";
        var page=Rect(weekly?"Weekly Missions":"Daily Missions",panel,0,0,1000,1540);Set(data,prefix+"Page",page.gameObject);
        Text("Reset",page,0,347,800,54,weekly?"5 missions  |  Resets Monday":"3 missions  |  Resets at midnight",30);
        var viewport=Rect("Scroll",page,0,-180,840,960);viewport.gameObject.AddComponent<RectMask2D>();
        var surface=viewport.gameObject.AddComponent<Image>();surface.color=new Color(1,1,1,.001f);
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;scroll.decelerationRate=.12f;
        int count=weekly?5:3;float height=count*215+300;
        var content=Rect("Content",viewport,0,0,840,height);content.anchorMin=content.anchorMax=new Vector2(.5f,1);content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;
        scroll.content=content;scroll.viewport=viewport;
        var rows=new TMP_Text[count];var bars=new RectTransform[count];
        for(int i=0;i<count;i++)
        {
            var card=Rect("Mission "+(i+1),content,0,-105-i*215,820,195);card.anchorMin=card.anchorMax=new Vector2(.5f,1);
            Background(card,Sprite(Art+"strip.png"));
            Image("Reward Icon",card,-340,10,64,64,Sprite("Assets/UI/Sprites/Glossy Golden Star Coin.png"));
            rows[i]=Text("Progress Text",card,32,15,640,136,"Mission\nComplete puzzles\n0 / 3",31);rows[i].alignment=TextAlignmentOptions.MidlineLeft;
            var track=Rect("Progress Track",card,32,-55,635,15);Background(track,null).color=new Color(.65f,.42f,.20f,.25f);
            bars[i]=Rect("Fill",track,0,0,0,0);bars[i].anchorMin=Vector2.zero;bars[i].anchorMax=new Vector2(0,1);bars[i].offsetMin=bars[i].offsetMax=Vector2.zero;
            Background(bars[i],null).color=new Color(.27f,.63f,.12f);
        }
        var chest=Rect("Treasure",content,0,-count*215-125,820,240);chest.anchorMin=chest.anchorMax=new Vector2(.5f,1);Background(chest,Sprite(Art+"strip.png"));
        Image("Treasure Image",chest,-300,0,150,150,Sprite("Assets/UI/Sprites/Common/coin_stack.png"));
        Set(data,prefix+"Chest",Text("Reward",chest,95,0,530,195,weekly?"WEEKLY TREASURE\n80 coins + 2 power-ups":"DAILY TREASURE\n20 coins + 1 power-up",32));
        Array(data,prefix+"Rows",rows);Array(data,prefix+"Progress",bars);
        if(!weekly){var streak=Text("Streak",page,0,-630,780,45,"Play today to grow your streak",26);Set(data,"streak",streak);}
        page.gameObject.SetActive(false);
    }
    static Sprite Sprite(string path)=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderByDescending(s=>s.rect.width*s.rect.height).FirstOrDefault();
    static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
    }
    static Image Background(RectTransform r,Sprite sprite){var image=r.gameObject.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=false;return image;}
    static void Image(string name,Transform parent,float x,float y,float w,float h,Sprite sprite){var image=Background(Rect(name,parent,x,y,w,h),sprite);image.preserveAspect=true;}
    static TMP_Text Text(string name,Transform parent,float x,float y,float w,float h,string value,float size)
    {
        var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=size;t.text=value;t.color=Brown;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;t.overflowMode=TextOverflowModes.Ellipsis;return t;
    }
    static Button Button(string name,Transform parent,float x,float y,float w,float h,string value,Sprite sprite)
    {
        var r=Rect(name,parent,x,y,w,h);var image=Background(r,sprite);image.raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;
        if(!string.IsNullOrEmpty(value)){var t=Text("Label",r,0,0,w-24,h-12,value,32);t.fontStyle=FontStyles.Bold;}
        r.gameObject.AddComponent<ButtonPressFeedback>();return b;
    }
    static void Set(SerializedObject d,string field,Object value)=>d.FindProperty(field).objectReferenceValue=value;
    static void Array<T>(SerializedObject d,string field,T[] values) where T:Object{var a=d.FindProperty(field);a.arraySize=values.Length;for(int i=0;i<values.Length;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=values[i];}
}
#endif
