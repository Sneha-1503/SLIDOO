using System.Linq;
using Slidoo;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
static class RewardPopupSetup
{
    static RewardPopupSetup()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += Install;
        EditorSceneManager.sceneOpened += (_, __) => EditorApplication.delayCall += Install;
    }

    internal static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var r = (RectTransform)go.transform;
        r.SetParent(parent,false);
        r.sizeDelta = new Vector2(w,h);
        r.anchoredPosition = new Vector2(x,y);
        Undo.RegisterCreatedObjectUndo(go,"Add reward art");
        return r;
    }

    internal static Sprite Art(string path) => AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/"+path+".png")
        .OfType<Sprite>().OrderByDescending(s=>s.rect.width*s.rect.height).First();

    internal static Image Pic(RectTransform rect, Sprite sprite)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        image.preserveAspect = true;
        return image;
    }

    internal static void Style(TMP_Text text, int size, bool white = false)
    {
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset");
        text.fontSharedMaterial = text.font.material;
        text.fontSizeMax = text.fontSize = size;
        text.fontSizeMin = 20;
        text.enableAutoSizing = true;
        text.color = white ? new Color32(255,249,213,255) : new Color32(76,28,6,255);
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.margin = Vector4.zero;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
    }

    [MenuItem("Slidoo/Upgrade Reward Popup")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity") return;
        var manager = Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(m=>m.gameObject.scene==scene);
        if (!manager) return;
        var data = new SerializedObject(manager);
        var root = data.FindProperty("rewardPopup").objectReferenceValue as GameObject;
        if (!root || root.GetComponent<RewardPresentation>()) return;
        var panel = root.transform.Find("Panel") as RectTransform;
        var text = data.FindProperty("rewardDetails").objectReferenceValue as TMP_Text;
        var atlas = AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/Common/RewardsAtlas.png")
            .OfType<Sprite>().ToDictionary(s=>s.name);
        if (!panel || !text || atlas.Count != 3) return;
        Undo.RegisterFullObjectHierarchyUndo(root,"Upgrade reward popup");
        var view = Undo.AddComponent<RewardPresentation>(root);
        var rect = (RectTransform)root.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var curtain = root.GetComponent<Image>();
        curtain.sprite = null;
        curtain.color = new Color(.08f,.03f,.01f,.56f);
        curtain.raycastTarget = true;
        var group = root.GetComponent<CanvasGroup>();
        group.interactable = group.blocksRaycasts = true;
        panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one*.5f;
        panel.sizeDelta = new Vector2(910,1110);
        panel.anchoredPosition = Vector2.zero;
        var frame = panel.GetComponent<Image>();
        frame.sprite = atlas["Frame"];
        frame.preserveAspect = false;
        frame.color = Color.white;
        frame.type = Image.Type.Simple;
        Undo.AddComponent<SocialPanelFit>(panel.gameObject);
        view.rays = Node(panel,"Sunburst",0,112,532,532);
        var rays = view.rays.gameObject.AddComponent<RewardLight>();
        rays.raycastTarget = false;
        rays.color = new Color(1,.66f,.03f,.88f);
        view.chest = Node(panel,"Treasure Chest",0,120,265,280);
        Pic(view.chest,atlas["Chest"]);
        view.glints = new RectTransform[8];
        for (int i=0;i<8;i++)
        {
            float size = i%3==0 ? 54 : 31;
            var glint = view.glints[i] = Node(panel,"Sparkle "+(i+1),(i%2==0?-1:1)*(156+33*(i%3)),205-i*30,size,size);
            var light = glint.gameObject.AddComponent<RewardLight>();
            light.sparkle = true;
            light.raycastTarget = false;
            light.color = i%3==0 ? new Color(1,.69f,.02f) : Color.white;
        }
        var sign = Node(panel,"Caption",0,-54,424,77);
        Pic(sign,Art("Leaderboard/Gold")).preserveAspect = false;
        Undo.SetTransformParent(text.transform,sign,"Move reward label");
        var tr = text.rectTransform;
        tr.anchorMin = tr.anchorMax = tr.pivot = Vector2.one*.5f;
        tr.sizeDelta = new Vector2(393,70);
        tr.localScale = Vector3.one;
        tr.anchoredPosition = Vector2.up*3;
        text.gameObject.SetActive(true);
        Style(text,43);
        text.text = "You Received";
        var row = Node(panel,"Rewards",0,-273,682,212);
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        layout.spacing = 14;
        view.coins = Art("Common/coin_stack");
        view.unlock = Art("streak/Slidoo legend crown badge-5");
        view.hint = Art("Boosters/btn_hint");
        view.prizes = new RewardPresentation.Prize[3];
        for (int i=0;i<3;i++)
        {
            var tile = Node(row,"Prize "+(i+1),0,0,205,212);
            Pic(tile,atlas["Tile"]).preserveAspect = false;
            var icon = Pic(Node(tile,"Icon",0,30,137,121),view.coins);
            var amount = Node(tile,"Amount",0,-60,128,45).gameObject.AddComponent<TextMeshProUGUI>();
            Style(amount,38,true);
            var source = Node(tile,"Source",0,142,207,49).gameObject.AddComponent<TextMeshProUGUI>();
            Style(source,30);
            view.prizes[i] = new RewardPresentation.Prize {tile=tile,icon=icon,amount=amount,source=source};
        }
        var close = Pic(Node(panel,"Close",376,321,110,110),Art("challenges/ChatGPT Image Nov 29, 2026, 05_52_52 PM-9"));
        close.raycastTarget = true;
        view.close = close.gameObject.AddComponent<Button>();
        view.close.targetGraphic = close;
        view.Present("Daily login   +10 coins");
        EditorUtility.SetDirty(view);
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
