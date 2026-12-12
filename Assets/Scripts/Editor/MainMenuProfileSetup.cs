#if UNITY_EDITOR
using System;
using System.Linq;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class MainMenuProfileSetup
{
    [InitializeOnLoadMethod]
    private static void Schedule() => EditorApplication.delayCall += Install;
    [MenuItem("Slidoo/Setup Main Menu Profile Header")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        PlayerProfileSetup.Install();
        foreach (var manager in UnityEngine.Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var data = new SerializedObject(manager);
            var home = data.FindProperty("mainMenuScreen").objectReferenceValue as GameObject;
            var profile = data.FindProperty("profilePopup").objectReferenceValue as PlayerProfileUI;
            if (home == null || profile == null || home.transform.Find("TopBar_Profile") != null) continue;
            var menu = home.GetComponent<MainMenuUI>(); if (menu == null) continue;
            var menuData = new SerializedObject(menu);
            var settings = menuData.FindProperty("settingsButton").objectReferenceValue as Button;
            var coin = home.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.Replace(" ","_").Equals("coin_hud",StringComparison.OrdinalIgnoreCase));
            if (settings == null || coin == null) { Debug.LogWarning("Profile header: main menu coin HUD/settings missing."); continue; }
            var bar = Rect(home.transform,"TopBar_Profile",Vector2.zero,Vector2.one);
            Undo.RegisterCreatedObjectUndo(bar.gameObject,"Create main menu header");
            var safe = bar.gameObject.AddComponent<SafeAreaHudAnchor>();
            var layout = new SerializedObject(safe);
            layout.FindProperty("position").vector2Value = new Vector2(.5f,1);
            layout.FindProperty("pivot").vector2Value = new Vector2(.5f,1);
            layout.FindProperty("inset").vector2Value = new Vector2(0,-24);
            layout.FindProperty("referenceSize").vector2Value = new Vector2(1000,120);
            layout.FindProperty("widthFraction").floatValue = .94f;
            layout.FindProperty("heightFraction").floatValue = .075f;
            layout.ApplyModifiedProperties(); safe.Refresh();
            Move(coin,bar,new Vector2(.55f,.16f),new Vector2(.86f,.84f));
            Move(settings.transform,bar,new Vector2(.89f,.05f),new Vector2(1,.95f));
            var settingsImage=settings.GetComponent<Image>(); if(settingsImage!=null) { Undo.RecordObject(settingsImage,"Preserve settings aspect"); settingsImage.preserveAspect=true; }
            var root=Rect(bar,"ProfileButton",new Vector2(0,.02f),new Vector2(.48f,.98f));
            root.gameObject.AddComponent<Image>().color=new Color(.3f,.13f,.04f,.85f);
            var ui=root.gameObject.AddComponent<MainMenuProfileUI>(); ui.profilePopup=profile;
            ui.openButton=root.gameObject.AddComponent<Button>();
            var avatarBox=Rect(root,"AvatarBox",new Vector2(.02f,.05f),new Vector2(.25f,.95f));
            var picture=Rect(avatarBox,"Avatar",Vector2.zero,Vector2.one);
            var fit=picture.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1;
            ui.avatar=picture.gameObject.AddComponent<RawImage>();ui.avatar.raycastTarget=false;
            ui.initials=Label(picture,"Initials","G",Vector2.zero,Vector2.one);
            ui.playerName=Label(root,"PlayerName","Guest",new Vector2(.28f,.08f),new Vector2(.96f,.92f));
            ui.playerName.alignment=TextAlignmentOptions.MidlineLeft;ui.playerName.overflowMode=TextOverflowModes.Ellipsis;
            ui.playerName.textWrappingMode=TextWrappingModes.NoWrap;
            var settingsPopup=data.FindProperty("settingsPopup").objectReferenceValue as GameObject;
            var links=settingsPopup!=null?settingsPopup.GetComponent<ProfileSettingsLinks>():null;
            if(links!=null && links.profileButton!=null)
            {
                Undo.RecordObject(links.profileButton.gameObject,"Hide old settings profile entry");links.profileButton.gameObject.SetActive(false);
                Undo.RecordObject(links,"Move profile entry to main menu");links.profileButton=null;EditorUtility.SetDirty(links);
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(home.scene);
            Debug.Log("Main-menu profile header added; edit TopBar_Profile and its Safe Area Hud Anchor. Existing layouts will not be rebuilt.",bar);
        }
    }
    private static void Move(Transform item,Transform parent,Vector2 min,Vector2 max)
    {
        var anchor=item.GetComponent<SafeAreaHudAnchor>();
        if(anchor!=null) { var fields=new SerializedObject(anchor);fields.FindProperty("applyLayout").boolValue=false;fields.ApplyModifiedProperties(); }
        Undo.SetTransformParent(item,parent,"Move main menu HUD");Undo.RecordObject(item,"Align header item");
        var rect=(RectTransform)item;rect.anchorMin=min;rect.anchorMax=max;rect.pivot=new Vector2(.5f,.5f);
        rect.offsetMin=rect.offsetMax=Vector2.zero;rect.localScale=Vector3.one;rect.localRotation=Quaternion.identity;
    }
    private static RectTransform Rect(Transform parent,string name,Vector2 min,Vector2 max)
    {
        var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform;rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;
    }
    private static TMP_Text Label(Transform parent,string name,string value,Vector2 min,Vector2 max)
    {
        var text=Rect(parent,name,min,max).gameObject.AddComponent<TextMeshProUGUI>();
        text.text=value;text.color=Color.white;text.richText=false;text.alignment=TextAlignmentOptions.Center;
        text.enableAutoSizing=true;text.fontSizeMin=20;text.fontSizeMax=42;text.raycastTarget=false;return text;
    }
}
#endif
