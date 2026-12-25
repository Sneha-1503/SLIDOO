using System.Linq;
using Slidoo;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using static RewardPopupSetup;

[InitializeOnLoad]
static class ChallengeResultSetup
{
    static ChallengeResultSetup()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += Upgrade;
        EditorSceneManager.sceneOpened += (_, __) => EditorApplication.delayCall += Upgrade;
    }

    static void Place(Transform t, float x, float y, float width, float height)
    {
        var r = (RectTransform)t;
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f;
        r.sizeDelta = new Vector2(width,height);
        r.anchoredPosition = new Vector2(x,y);
        r.localScale = Vector3.one;
    }

    static TMP_Text Label(Transform parent,string name,float x,float y,float width,float height,int size)
    {
        var label = Node(parent,name,x,y,width,height).gameObject.AddComponent<TextMeshProUGUI>();
        Style(label,size);
        return label;
    }

    static TMP_Text Stat(Transform panel,string name,float x,Sprite plate)
    {
        var bg = Pic(Node(panel,name,x,16,320,135),plate);
        bg.preserveAspect = false;
        var title = Label(bg.transform,"Heading",0,31,288,45,32);
        title.text = name;
        title.color = new Color32(138,68,25,255);
        return Label(bg.transform,"Value",0,-20,283,65,49);
    }

    static void Skin(Image image,Sprite sprite)
    {
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.color = Color.white;
        image.sprite = sprite;
        image.raycastTarget = true;
    }

    [MenuItem("Slidoo/Upgrade Challenge Result")]
    public static void Upgrade()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity") return;
        var runtime = Object.FindObjectsByType<ChallengeRuntime>(FindObjectsInactive.Include,FindObjectsSortMode.None)
            .FirstOrDefault(r=>r.gameObject.scene==scene);
        if (!runtime) return;
        var data = new SerializedObject(runtime);
        T Get<T>(string key) where T : Object => data.FindProperty(key).objectReferenceValue as T;
        var root = Get<GameObject>("resultPopup");
        var panel = Get<RectTransform>("resultPanel");
        var title = Get<TMP_Text>("resultTitle");
        var details = Get<TMP_Text>("resultDetails");
        var action = Get<Button>("actionButton");
        var menu = Get<Button>("menuButton");
        var next = Get<TMP_Text>("actionLabel");
        if (!root || !panel || panel.GetComponent<ChallengeResultView>() || !title || !details || !action || !menu || !next) return;
        var badges = AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/Common/AchievementBadges.png")
            .OfType<Sprite>().ToDictionary(s=>s.name);
        if (!badges.ContainsKey("Trophy")) return;
        Undo.RegisterFullObjectHierarchyUndo(root,"Style challenge result");
        var rect = (RectTransform)root.transform;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var shade = root.GetComponent<Image>();
        shade.sprite = null;
        shade.color = new Color(.08f,.03f,.01f,.56f);
        Place(panel,0,0,960,1290);
        Skin(panel.GetComponent<Image>(), Art("profile/ChatGPT Image Dec 7, 2026, 08_48_57 PM-1"));
        var view = Undo.AddComponent<ChallengeResultView>(panel.gameObject);
        view.gold = Art("Leaderboard/Gold");
        view.cream = Art("Leaderboard/Cream");
        view.trophy = badges["Trophy"];
        view.stopwatch = badges["Stopwatch"];
        view.puzzle = badges["Move"];
        view.memory = badges["Memory"];
        view.flag = badges["Finish"];
        view.warning = badges["Lightning"];
        var header = Pic(Node(panel,"Wooden sign",0,515,850,212), Art("Leaderboard/Header"));
        header.preserveAspect = false;
        header.transform.SetAsFirstSibling();
        Place(title.transform,0,523,608,100);
        Style(title,68,true);
        title.characterSpacing = 0;
        title.text = "Challenge complete!";
        var outline = title.GetComponent<Outline>() ?? Undo.AddComponent<Outline>(title.gameObject);
        outline.effectColor = new Color32(70,22,3,255);
        outline.effectDistance = new Vector2(3,-4);
        view.rays = Node(panel,"Rays",0,313,440,440);
        view.rays.SetAsFirstSibling();
        var light = view.rays.gameObject.AddComponent<RewardLight>();
        light.color = new Color(1,.65f,.025f,.88f);
        light.raycastTarget = false;
        view.badge = Pic(Node(panel,"Medal",0,316,238,226),view.trophy);
        view.challenge = Label(panel,"Challenge",0,148,735,71,51);
        view.moves = Stat(panel,"Moves",-173,view.cream);
        view.time = Stat(panel,"Time",173,view.cream);
        view.rewardPlate = Pic(Node(panel,"Reward",0,-139,520,114),view.gold);
        view.rewardPlate.preserveAspect = false;
        var group = view.rewardPlate.gameObject.AddComponent<HorizontalLayoutGroup>();
        group.childControlHeight = group.childControlWidth = false;
        group.childForceExpandHeight = group.childForceExpandWidth = false;
        group.childAlignment = TextAnchor.MiddleCenter;
        group.padding.bottom = 7;
        group.spacing = 12;
        view.coin = Pic(Node(group.transform,"Coin",0,0,76,76),Art("Glossy Golden Star Coin")).gameObject;
        view.reward = Label(group.transform,"Amount",0,0,260,74,47);
        Place(details.transform,0,-238,730,66);
        Style(details,34);
        view.details = details;
        view.primary = (RectTransform)action.transform;
        Place(action.transform,0,-354,557,128);
        Skin(action.image,Art("Leaderboard/Self"));
        Place(next.transform,0,5,474,89);
        Style(next,52);
        next.text = "Play again";
        Place(menu.transform,0,-486,452,103);
        Skin(menu.image,Art("Leaderboard/Action"));
        var menuLabel = menu.GetComponentInChildren<TMP_Text>(true);
        Place(menuLabel.transform,0,3,400,78);
        Style(menuLabel,42);
        menuLabel.text = "Challenges";
        view.Display(true,ChallengeKind.TimeRush,"Time Rush",0,24,48.6f,10,null);
        Undo.AddComponent<SocialPanelFit>(panel.gameObject);
        foreach(var component in panel.GetComponentsInChildren<Component>(true))
            if (component && PrefabUtility.IsPartOfPrefabInstance(component))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        EditorUtility.SetDirty(view);
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
