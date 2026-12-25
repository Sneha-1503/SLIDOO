using System.Linq;
using Slidoo;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using static RewardPopupSetup;

[InitializeOnLoad]
static class TutorialSetup
{
    static TutorialSetup()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += Install;
        EditorSceneManager.sceneOpened += (_, __) => EditorApplication.delayCall += Install;
    }

    static void Place(Transform t,float x,float y,float w,float h)
    {
        var r = (RectTransform)t;
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one*.5f;
        r.sizeDelta = new Vector2(w,h);
        r.anchoredPosition = new Vector2(x,y);
        r.localScale = Vector3.one;
    }

    static TMP_Text Label(Transform parent,string name,string text,float x,float y,float w,float h,int size)
    {
        var t = Node(parent,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        Style(t,size);
        t.text = text;
        return t;
    }

    static void Skin(Button button,string name,Sprite sprite,float x,float w)
    {
        Place(button.transform,x,-501,w,122);
        var img = button.image;
        img.sprite = sprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = false;
        img.color = Color.white;
        img.raycastTarget = true;
        var label = button.GetComponentInChildren<TMP_Text>(true);
        label.gameObject.SetActive(true);
        Place(label.transform,0,4,w-42,81);
        Style(label,46);
        label.text = name;
    }

    [MenuItem("Slidoo/Upgrade First Level Tutorial")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity") return;
        var ui = Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include,FindObjectsSortMode.None)
            .FirstOrDefault(m=>m.gameObject.scene==scene);
        if (!ui) return;
        var data = new SerializedObject(ui);
        T Get<T>(string name) where T:Object => data.FindProperty(name).objectReferenceValue as T;
        var root = Get<GameObject>("tutorialPopup");
        if (!root || root.GetComponentInChildren<TutorialPractice>(true)) return;
        var frame = root.transform.Find("Gold Frame");
        var panel = frame.Find("Panel");
        var hand = Art("Common/TutorialHand");
        var puzzle = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Puzzles/puzzle_01.png");
        var cream = Art("Leaderboard/Cream");
        var gold = Art("Leaderboard/Action");
        Undo.RegisterFullObjectHierarchyUndo(root,"Design first level tutorial");
        var bg = root.GetComponent<Image>();
        bg.sprite = null;
        bg.color = new Color(.07f,.03f,.01f,.66f);
        bg.raycastTarget = true;
        var r = (RectTransform)root.transform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        Place(frame,0,0,960,1320);
        frame.GetComponent<Image>().enabled = false;
        Place(panel,0,0,960,1320);
        var wood = panel.GetComponent<Image>();
        wood.sprite = Art("profile/ChatGPT Image Dec 7, 2026, 08_48_57 PM-1");
        wood.type = Image.Type.Simple;
        wood.color = Color.white;
        wood.preserveAspect = false;
        var sign = Pic(Node(panel,"Wooden sign",0,530,842,210),Art("Leaderboard/Header"));
        sign.transform.SetAsFirstSibling();
        var title = panel.Find("Title").GetComponent<TMP_Text>();
        title.gameObject.SetActive(true);
        Place(title.transform,0,540,610,90);
        Style(title,73,true);
        title.characterSpacing = 0;
        title.text = "Slide the tile";
        var outline = title.GetComponent<Outline>() ?? Undo.AddComponent<Outline>(title.gameObject);
        outline.effectColor = new Color32(74,26,5,255);
        outline.effectDistance = new Vector2(3,-4);
        var board = Node(panel,"Practice Board",0,102,564,564);
        var baseImage = board.gameObject.AddComponent<Image>();
        baseImage.color = new Color32(102,48,16,255);
        var v = board.gameObject.AddComponent<TutorialPractice>();
        v.heading = title;
        v.tiles = new RectTransform[9];
        for (int i=0;i<9;i++)
        {
            int col=i%3, row=i/3;
            var tile = v.tiles[i] = Node(board,"Tile "+(i+1),182*(col-1),182*(1-row),179,179);
            var picture = tile.gameObject.AddComponent<RawImage>();
            picture.texture = puzzle;
            picture.uvRect = new Rect(col/3f,(2-row)/3f,1f/3,1f/3);
            picture.raycastTarget = false;
        }
        v.gap = Node(board,"Gap",0,-182,179,179);
        v.tiles[7].anchoredPosition = v.tiles[8].anchoredPosition;
        v.tiles[8].gameObject.SetActive(false);
        v.highlight = Node(board,"Gold outline",182,-182,182,182);
        for(int i=0;i<4;i++)
        {
            var bar=Node(v.highlight,"Edge "+i,i<2?0:i==2?-87:87,i>=2?0:i==0?87:-87,i<2?182:9,i>=2?182:9);
            var border=bar.gameObject.AddComponent<Image>();
            border.raycastTarget=false;
            border.color=new Color32(255,215,9,255);
        }
        v.hand = Node(board,"Guide hand",191,-235,138,138);
        Pic(v.hand,hand);
        var guides = new[] { "swipeGuide","tapGuide","dragGuide" };
        var copy = new[] {
            "Swipe the highlighted tile left.\nComplete the picture to win!",
            "Tap the highlighted tile.\nComplete the picture to win!",
            "Drag the left tile onto the middle tile.\nThe two tiles will swap places."
        };
        for(int i=0;i<3;i++)
        {
            var guide=Get<GameObject>(guides[i]).GetComponent<TMP_Text>();
            Place(guide.transform,0,-316,677,173);
            Style(guide,40);
            guide.text=copy[i];
        }
        var done=Label(panel,"Practice complete","Picture complete!\nTap Next to see your power-ups.",0,-316,765,173,42);
        done.color=new Color32(48,111,18,255);
        v.success=done.gameObject;
        done.gameObject.SetActive(false);
        var tools=Get<GameObject>("boosterGuide").GetComponent<TMP_Text>();
        Place(tools.transform,0,354,759,72);
        Style(tools,37);
        tools.text="Use a power-up when you need help.";
        v.tools=tools.gameObject;
        string[] names={"Undo","Swap","Preview","Hint","Fix"};
        string[] tips={"Take back your last move.","Tap two tiles to swap them.","See the finished picture.","Get a clue for your next move.","Put one tile in its correct spot."};
        for(int i=0;i<names.Length;i++)
        {
            var card=Pic(Node(tools.transform,names[i],0,-114-i*147,746,138),cream);
            card.preserveAspect=false;
            Pic(Node(card.transform,"Icon",-291,0,106,106),Art("Boosters/btn_"+names[i].ToLowerInvariant()));
            Label(card.transform,"Name",names[i],50,28,542,52,41).alignment=TextAlignmentOptions.MidlineLeft;
            Label(card.transform,"Description",tips[i],50,-24,542,50,33).alignment=TextAlignmentOptions.MidlineLeft;
        }
        Skin(Get<Button>("tutorialNext"),"Next",gold,165,360);
        Skin(Get<Button>("tutorialSkip"),"Skip",cream,-198,282);
        Skin(Get<Button>("tutorialPlay"),"Play",Art("Leaderboard/Self"),165,360);
        var back=Object.Instantiate(Get<Button>("tutorialSkip"),panel,false);
        back.name="Back";
        Undo.RegisterCreatedObjectUndo(back.gameObject,"Add tutorial Back button");
        Skin(back,"Back",cream,-198,282);
        back.gameObject.SetActive(false);
        v.back=back;
        Undo.AddComponent<SocialPanelFit>(frame.gameObject);
        EditorUtility.SetDirty(v);
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
