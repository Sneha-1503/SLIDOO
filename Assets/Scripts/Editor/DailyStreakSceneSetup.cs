#if UNITY_EDITOR
using System;
using System.Linq;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static class DailyStreakSceneSetup
{
    [InitializeOnLoadMethod]
    private static void Schedule()
    {
        EditorApplication.delayCall+=Setup;
        EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=Setup;};
    }
    [MenuItem("Slidoo/Setup Daily Streak and HUD")]
    public static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        foreach(var manager in Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(!manager.gameObject.scene.IsValid())continue;
            var data=new SerializedObject(manager);
            var home=data.FindProperty("mainMenuScreen").objectReferenceValue as GameObject;
            var settings=data.FindProperty("settingsPopup").objectReferenceValue as GameObject;
            if(home==null || settings==null)continue;
            bool changed=false;
            var children=home.GetComponentsInChildren<Transform>(true);
            foreach (var child in children)
            {
                if (child.GetComponent<Button>() == null || child.GetComponent<SafeAreaHudAnchor>() != null) continue;
                string name = child.name.Replace("_", "").Replace(" ", "").ToLowerInvariant();
                Vector2 position;
                if (child.GetComponent<CollectionEntryButton>() != null || name.Contains("collection")) position = new Vector2(.17f, .16f);
                else if (child.GetComponent<ChallengeEntryButton>() != null || name.Contains("challenge")) position = new Vector2(.83f, .16f);
                else if (name.Contains("spin")) position = new Vector2(.83f, 0);
                else if (name.Contains("shop")) position = new Vector2(.5f, .08f);
                else continue;
                var anchor = Undo.AddComponent<SafeAreaHudAnchor>(child.gameObject);
                var layout = new SerializedObject(anchor);
                layout.FindProperty("position").vector2Value = position;
                layout.FindProperty("pivot").vector2Value = new Vector2(.5f, 0);
                layout.FindProperty("inset").vector2Value = new Vector2(0, 20);
                var image = child.GetComponent<Image>();
                var reference = image != null && image.sprite != null ? image.sprite.rect.size : new Vector2(400, 250);
                layout.FindProperty("referenceSize").vector2Value = reference;
                layout.FindProperty("widthFraction").floatValue = .32f;
                layout.FindProperty("heightFraction").floatValue = .14f;
                layout.ApplyModifiedPropertiesWithoutUndo();
                anchor.Refresh(); changed = true;
            }
            var coin=children.FirstOrDefault(t=>t.name.Equals("coin_hud",StringComparison.OrdinalIgnoreCase));
            var streak=children.FirstOrDefault(t=>t.name.ToLowerInvariant().Contains("dailystreek") || t.name.ToLowerInvariant().Contains("dailystreak"));
            if(coin!=null && coin.GetComponent<SafeAreaHudAnchor>()==null)
            {
                Undo.AddComponent<SafeAreaHudAnchor>(coin.gameObject);changed=true;
                var label=coin.GetComponentInChildren<TMP_Text>(true);
                if(label!=null){Undo.RecordObject(label,"Numeric coin balance");label.text="0";}
            }
            if(streak!=null)
            {
                if(streak.GetComponent<DailyStreakEntryButton>()==null){Undo.AddComponent<DailyStreakEntryButton>(streak.gameObject);changed=true;}
                var button=streak.GetComponent<Button>();var image=streak.GetComponent<Image>();
                if(image!=null){button.targetGraphic=image;image.raycastTarget=true;}
                if(streak.GetComponent<SafeAreaHudAnchor>()==null)
                {
                    var anchor=Undo.AddComponent<SafeAreaHudAnchor>(streak.gameObject);var layout=new SerializedObject(anchor);
                    layout.FindProperty("position").vector2Value=new Vector2(.17f,0);
                    layout.FindProperty("pivot").vector2Value=new Vector2(.5f,0);
                    layout.FindProperty("inset").vector2Value=new Vector2(0,20);
                    layout.FindProperty("referenceSize").vector2Value=new Vector2(400,250);
                    layout.FindProperty("widthFraction").floatValue=.36f;layout.FindProperty("heightFraction").floatValue=.14f;
                    layout.ApplyModifiedPropertiesWithoutUndo();anchor.Refresh();changed=true;
                }
            }
            if(data.FindProperty("dailyStreakPopup").objectReferenceValue==null)
            {
                var root=Rect("[ Popup_DailyStreak ]",settings.transform.parent,0,0,0,0);
                root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
                root.gameObject.SetActive(false);root.gameObject.AddComponent<Image>().color=new Color(0,0,0,.75f);
                Undo.RegisterCreatedObjectUndo(root.gameObject,"Add daily streak popup");
                var panel=Rect("Panel",root,0,0,900,1420);panel.gameObject.AddComponent<Image>().color=new Color(.18f,.075f,.025f);
                Text("Title",panel,0,630,700,70,"Daily Streak",44);
                Text("Subtitle",panel,0,550,800,65,"Play every day - 7 days of rewards",29);
                var close=Button("Close",panel,385,630,80,65,"X");
                var cards=new Image[7];var labels=new TMP_Text[7];
                for(int i=0;i<7;i++)
                {
                    var card=Rect("Day_"+(i+1),panel,0,425-i*130,790,105);cards[i]=card.gameObject.AddComponent<Image>();
                    cards[i].color=new Color(.3f,.14f,.05f);labels[i]=Text("Reward",card,0,0,760,85,"Day "+(i+1),32);
                }
                var status=Text("Status",panel,0,-480,800,110,"",28);
                var play=Button("Play",panel,0,-610,650,85,"Play a puzzle");
                var popup=root.gameObject.AddComponent<DailyStreakPopupUI>();
                Set(popup,"panel",panel);Set(popup,"closeButton",close);Set(popup,"playButton",play);Set(popup,"status",status);
                var popupData=new SerializedObject(popup);var cardArray=popupData.FindProperty("dayCards");var labelArray=popupData.FindProperty("dayLabels");
                cardArray.arraySize=labelArray.arraySize=7;
                for(int i=0;i<7;i++){cardArray.GetArrayElementAtIndex(i).objectReferenceValue=cards[i];labelArray.GetArrayElementAtIndex(i).objectReferenceValue=labels[i];}
                popupData.ApplyModifiedPropertiesWithoutUndo();Set(manager,"dailyStreakPopup",popup);changed=true;
            }
            if(changed){EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);Debug.Log("[SLIDOO] Daily streak and safe-area HUD installed. Save scene.");}
        }
    }
    private static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(w,h);return rect;
    }
    private static TMP_Text Text(string name,Transform parent,float x,float y,float w,float h,string value,float size)
    {
        var label=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();label.font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        label.fontSize=size;label.text=value;label.alignment=TextAlignmentOptions.Center;label.color=Color.white;label.raycastTarget=false;return label;
    }
    private static Button Button(string name,Transform parent,float x,float y,float w,float h,string label)
    {
        var rect=Rect(name,parent,x,y,w,h);var image=rect.gameObject.AddComponent<Image>();image.color=new Color(.75f,.38f,.06f);
        var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;Text("Label",rect,0,0,w-15,h-10,label,30);return button;
    }
    private static void Set(Object target,string field,Object value)
    {var data=new SerializedObject(target);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(target);}
}
#endif
