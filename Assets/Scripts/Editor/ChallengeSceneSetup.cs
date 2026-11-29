#if UNITY_EDITOR
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ChallengeSceneSetup
{
    [InitializeOnLoadMethod]
    private static void Schedule()
    {
        EditorApplication.delayCall+=Setup;
        EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=Setup;};
    }
    [MenuItem("Slidoo/Setup Challenges")]
    public static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        foreach(var manager in Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(!manager.gameObject.scene.IsValid())continue;
            var data=new SerializedObject(manager);
            if(data.FindProperty("challengeHub").objectReferenceValue!=null)continue;
            var settings=data.FindProperty("settingsPopup").objectReferenceValue as GameObject;
            var home=data.FindProperty("mainMenuScreen").objectReferenceValue as GameObject;
            var gameplay=data.FindProperty("gameplayScreen").objectReferenceValue as GameObject;
            if(settings==null || home==null || gameplay==null)continue;
            var root=Root("[ Popup_Challenges ]",settings.transform.parent);
            var panel=Rect("Panel",root,0,0,1000,1540);Background(panel,new Color(.17f,.07f,.025f));
            Text("Title",panel,0,690,800,75,"Challenges",46);
            var close=Button("Close",panel,435,690,80,65,"X");
            var wallet=Text("Wallet",panel,0,620,900,50,"",30);
            var modesTab=Button("ModesTab",panel,-300,540,280,65,"Play");
            var dailyTab=Button("DailyTab",panel,0,540,280,65,"Daily missions");
            var weeklyTab=Button("WeeklyTab",panel,300,540,280,65,"Weekly missions");
            var modes=Rect("Modes",panel,0,0,950,1000);var daily=Rect("Daily",panel,0,0,950,1000);var weekly=Rect("Weekly",panel,0,0,950,1000);
            var difficulty=new Button[4];for(int i=0;i<4;i++)difficulty[i]=Button("Difficulty_"+i,modes,-345+i*230,440,215,65,ModeConfig.ModeNames[i]);
            var launch=new Button[4];var labels=new TMP_Text[4];
            for(int i=0;i<4;i++){launch[i]=Button("Launch_"+(ChallengeKind)i,modes,0,290-i*215,880,185,"");labels[i]=launch[i].GetComponentInChildren<TMP_Text>();labels[i].fontSize=28;}
            Text("Rules",modes,0,-625,900,170,"Free entry. First rewards per difficulty. 3 paid repeats per type/day.\nChallenges use adjacent slides/taps; Drag becomes Tap. Swap/Fix disabled.\nTimed challenges keep counting during pause/background.\nMemory preview cannot be purchased. Quitting ends the current run.",24);
            var dailyRows=new TMP_Text[3];for(int i=0;i<3;i++)dailyRows[i]=Text("Mission_"+i,daily,0,365-i*195,880,150,"",30);
            var dailyChest=Text("Chest",daily,0,-260,880,150,"",29);
            var streak=Text("Streak",daily,0,-530,880,210,"",27);
            var weeklyRows=new TMP_Text[5];for(int i=0;i<5;i++)weeklyRows[i]=Text("Mission_"+i,weekly,0,390-i*165,880,130,"",29);
            var weeklyChest=Text("Chest",weekly,0,-540,880,210,"",28);
            daily.gameObject.SetActive(false);weekly.gameObject.SetActive(false);
            var hub=root.gameObject.AddComponent<ChallengeHubUI>();
            Set(hub,"panel",panel);Set(hub,"closeButton",close);Set(hub,"modesTab",modesTab);Set(hub,"dailyTab",dailyTab);Set(hub,"weeklyTab",weeklyTab);
            Set(hub,"modesPage",modes.gameObject);Set(hub,"dailyPage",daily.gameObject);Set(hub,"weeklyPage",weekly.gameObject);
            Set(hub,"wallet",wallet);Set(hub,"dailyChest",dailyChest);Set(hub,"weeklyChest",weeklyChest);Set(hub,"streak",streak);
            Array(hub,"difficultyButtons",difficulty);Array(hub,"launchButtons",launch);Array(hub,"launchLabels",labels);Array(hub,"dailyRows",dailyRows);Array(hub,"weeklyRows",weeklyRows);
            Set(manager,"challengeHub",hub);
            var result=Root("[ Popup_ChallengeResult ]",settings.transform.parent);
            var resultPanel=Rect("Panel",result,0,0,900,800);Background(resultPanel,new Color(.17f,.07f,.025f));
            var title=Text("Title",resultPanel,0,290,820,90,"Challenge result",42);
            var details=Text("Details",resultPanel,0,60,810,300,"",32);
            var action=Button("Continue",resultPanel,0,-180,700,80,"Continue");
            var menu=Button("Menu",resultPanel,0,-290,700,80,"Challenges");
            var status=Text("ChallengeStatus",gameplay.transform,0,0,860,85,"",28);
            status.rectTransform.anchorMin=status.rectTransform.anchorMax=new Vector2(.5f,.17f);
            var runtime=manager.gameObject.GetComponent<ChallengeRuntime>();if(runtime==null)runtime=Undo.AddComponent<ChallengeRuntime>(manager.gameObject);
            Set(runtime,"gameplay",gameplay.GetComponent<GameplayUI>());Set(runtime,"resultPopup",result.gameObject);Set(runtime,"resultPanel",resultPanel);
            Set(runtime,"resultTitle",title);Set(runtime,"resultDetails",details);Set(runtime,"actionButton",action);Set(runtime,"actionLabel",action.GetComponentInChildren<TMP_Text>());Set(runtime,"menuButton",menu);Set(runtime,"status",status);
            var entry=Button("Btn_Challenges",home.transform,0,0,320,85,"Challenges");
            var entryRect=(RectTransform)entry.transform;entryRect.anchorMin=entryRect.anchorMax=new Vector2(.5f,.23f);
            entry.gameObject.AddComponent<ChallengeEntryButton>();Undo.RegisterCreatedObjectUndo(entry.gameObject,"Add challenge entry");
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            Debug.Log("[SLIDOO] Challenges installed. Save scene. ChallengeConfig on SaveManager is editable.");
        }
    }
    private static RectTransform Root(string name,Transform parent)
    {
        var root=Rect(name,parent,0,0,0,0);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        root.gameObject.SetActive(false);Background(root,new Color(0,0,0,.75f));Undo.RegisterCreatedObjectUndo(root.gameObject,"Add challenge popup");return root;
    }
    private static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(w,h);return rect;
    }
    private static void Background(RectTransform rect,Color color)=>rect.gameObject.AddComponent<Image>().color=color;
    private static TMP_Text Text(string name,Transform parent,float x,float y,float w,float h,string value,float size)
    {
        var label=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();label.font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        label.fontSize=size;label.text=value;label.alignment=TextAlignmentOptions.Center;label.color=Color.white;label.raycastTarget=false;return label;
    }
    private static Button Button(string name,Transform parent,float x,float y,float w,float h,string text)
    {
        var rect=Rect(name,parent,x,y,w,h);Background(rect,new Color(.64f,.32f,.06f));var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=rect.GetComponent<Image>();Text("Label",rect,0,0,w-24,h-12,text,29);return button;
    }
    private static void Set(Object target,string field,Object value)
    {var data=new SerializedObject(target);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(target);}
    private static void Array<T>(Object target,string field,T[] values) where T:Object
    {var data=new SerializedObject(target);var array=data.FindProperty(field);array.arraySize=values.Length;for(int i=0;i<values.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=values[i];data.ApplyModifiedPropertiesWithoutUndo();}
}
#endif
