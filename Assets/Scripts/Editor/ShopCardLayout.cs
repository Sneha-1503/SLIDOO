using System.Linq;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
internal static class ShopCardLayout
{
    static ShopCardLayout()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += Install;
        EditorSceneManager.sceneOpened += (scene, mode) => EditorApplication.delayCall += Install;
    }

    static readonly string[] Boards = { "Classic", "Mossy Rocks", "Autumn Leaves", "Candy Pop", "Race Day", "Galaxy", "Coral Reef", "Seashells" };
    static readonly string[] Skies = { "Default", "Beach", "Summer", "Race Valley", "Alien Planet", "Candy Castle", "Autumn", "Spring" };
    static Sprite Art(string name) => AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/" + name + ".png")
        .OfType<Sprite>().OrderByDescending(s => s.rect.width * s.rect.height).FirstOrDefault();

    static void Place(Transform t, float x, float y, float w, float h)
    {
        var r = (RectTransform)t;
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f;
        r.anchoredPosition = new Vector2(x,y);
        r.sizeDelta = new Vector2(w,h);
        r.localScale = Vector3.one;
    }

    static T Add<T>(Transform parent, string name) where T : Graphic
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(T));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var g = go.GetComponent<T>();
        g.raycastTarget = false;
        Undo.RegisterCreatedObjectUndo(go, "Style cosmetics");
        return g;
    }

    static void Label(TMP_Text t, TMP_FontAsset font, int size, string value)
    {
        t.font = font;
        t.fontSharedMaterial = font.material;
        t.fontStyle = FontStyles.Bold;
        t.color = new Color32(77,32,10,255);
        t.alignment = TextAlignmentOptions.Center;
        t.margin = Vector4.zero;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true;
        t.fontSizeMin = 22;
        t.fontSize = t.fontSizeMax = size;
        t.raycastTarget = false;
        t.text = value;
    }

    [MenuItem("Slidoo/Shop/Upgrade cosmetic cards")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity") return;
        var save = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<SaveManager>(true)).FirstOrDefault();
        if (!save) return;
        foreach (var shop in scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<EconomyPopupUI>(true)))
        {
            var root = shop.transform.Find("Panel/Cosmetics/CosmeticCards");
            if (!root || root.Find("BoardsScroll/Content/Card_0/StyleName")) continue;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset");
            var coin = Art("Glossy Golden Star Coin");
            var cream = Art("Leaderboard/Cream");
            var gold = Art("Leaderboard/Gold");
            if (!font || !coin || !cream || !gold) continue;
            var config = save.EconomyConfig;
            var defaults = new EconomyConfig();
            Undo.RecordObject(save, "Update shop catalog");
            if (config.framePrices.SequenceEqual(new[]{5000,10000,15000,15000,15000,15000,15000}))
                config.framePrices = defaults.framePrices;
            if (config.backgroundPrices.SequenceEqual(new[]{7500,15000,15000,15000,15000,15000,15000}))
                config.backgroundPrices = defaults.backgroundPrices;
            EditorUtility.SetDirty(save);
            Undo.RegisterFullObjectHierarchyUndo(root.parent.gameObject,"Style cosmetics");
            Place(root.parent,0,0,900,1200);
            Place(root,0,0,900,1200);
            var back = root.parent.Find("Back");
            Place(back,0,-544,490,96);
            Place(back.Find("Label"),30,0,298,68);
            Label(back.Find("Label").GetComponent<TMP_Text>(),font,39,"Power-ups");
            Place(back.Find("Image"),-112,0,72,72);
            foreach (bool boards in new[]{true,false})
            {
                string prefix = boards ? "Boards" : "Backgrounds";
                var tab = root.Find(prefix+"Tab");
                Place(tab,boards ? -201 : 201,449,382,100);
                tab.GetComponent<Image>().sprite = boards ? gold : cream;
                tab.GetComponent<Image>().preserveAspect = false;
                Place(tab.Find("Label"),0,0,342,80);
                Label(tab.Find("Label").GetComponent<TMP_Text>(),font,44,prefix);
                var viewport = root.Find(prefix+"Scroll");
                Place(viewport,0,-47,810,858);
                var grid = viewport.Find("Content").GetComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(390,411);
                grid.padding = new RectOffset(6,6,8,8);
                grid.spacing = new Vector2(18,18);
                var names = boards ? Boards : Skies;
                var prices = boards ? config.framePrices : config.backgroundPrices;
                for (int i=0; i<grid.transform.childCount; i++)
                {
                    var card = grid.transform.GetChild(i);
                    var button = card.GetComponentInChildren<Button>(true);
                    if (!button || i>prices.Length) continue;
                    var title = Add<TextMeshProUGUI>(card,"StyleName");
                    Place(title.transform,0,163,345,52);
                    Label(title,font,36,i<names.Length ? names[i] : prefix+" "+i);
                    var preview = card.Find("Preview");
                    Place(preview,0,21,330,230);
                    preview.GetComponent<Image>().preserveAspect = true;
                    Place(button.transform,0,-144,301,89);
                    var label = button.GetComponentInChildren<TMP_Text>(true);
                    Label(label,font,37,i==0 ? "Equip" : prices[i-1].ToString("N0",System.Globalization.CultureInfo.InvariantCulture));
                    Place(label.transform,i==0 ? 0 : 25,0,i==0 ? 245 : 118,60);
                    var icon = Add<Image>(button.transform,"PriceCoin");
                    icon.sprite = coin;
                    icon.preserveAspect = true;
                    Place(icon.transform,-58,0,42,42);
                    icon.gameObject.SetActive(i>0);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
