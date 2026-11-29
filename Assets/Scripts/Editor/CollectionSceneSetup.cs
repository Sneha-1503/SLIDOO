#if UNITY_EDITOR
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class CollectionSceneSetup
{
    [InitializeOnLoadMethod]
    private static void Schedule()
    {
        EditorApplication.delayCall += Setup;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Setup;
        };
    }

    [MenuItem("Slidoo/Setup Image Collection")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var manager in Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!manager.gameObject.scene.IsValid()) continue;
            var data = new SerializedObject(manager);
            if (data.FindProperty("collectionPopup").objectReferenceValue != null) continue;
            var settings = data.FindProperty("settingsPopup").objectReferenceValue as GameObject;
            var home = data.FindProperty("mainMenuScreen").objectReferenceValue as GameObject;
            if (settings == null || home == null) continue;
            var shader = Shader.Find("Slidoo/CollectionColor");
            if (shader == null) { Debug.LogError("Collection shader has not imported yet. Run Setup Image Collection again."); continue; }
            const string materialPath = "Assets/Shaders/CollectionColor.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, materialPath); }
            var root = Rect("[ Popup_Collection ]", settings.transform.parent, 0, 0, 0, 0);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            root.gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Add image collection");
            root.gameObject.AddComponent<Image>().color = new Color(0,0,0,.75f);
            var panel = Rect("Panel", root, 0, 0, 960, 1500);
            panel.gameObject.AddComponent<Image>().color = new Color(.19f,.075f,.025f);
            Text("Title", panel, 0, 675, 740, 70, "Image Collection", 44);
            var close = Button("Close", panel, 410, 675, 75, 65, "X");
            var summary = Text("Progress", panel, 0, 600, 850, 55, "", 30);
            var colored = Text("ColoredProgress", panel, -210, 600, 260, 55, "0/30", 30);
            var lockedProgress = Text("LockedProgress", panel, 210, 600, 260, 55, "0/30", 30);
            Text("Legend", panel, 0, 520, 850, 90, "Top: Easy | Medium     Bottom: Hard | Master\nSolve each image in all four modes to restore its color.", 25);
            var viewport = Rect("Scroll", panel, 0, -120, 900, 1150);
            viewport.gameObject.AddComponent<Image>().color = new Color(.28f,.13f,.04f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", viewport, 0, 0, 900, 3460);
            content.anchorMin = content.anchorMax = new Vector2(.5f,1); content.pivot = new Vector2(.5f,1);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(270,320); grid.spacing = new Vector2(20,20);
            grid.padding = new RectOffset(25,25,20,20);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 3;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 35;
            var cards = new CollectionCardUI[30];
            for (int i = 0; i < 30; i++)
            {
                var card = Rect($"Image_{i+1:D2}", content, 0, 0, 270, 320);
                card.gameObject.AddComponent<Image>().color = new Color(.6f,.32f,.08f);
                var picture = Rect("Picture", card, 0, 20, 250, 250).gameObject.AddComponent<RawImage>();
                picture.raycastTarget = false;
                var label = Text("Caption", card, 0, -130, 260, 45, $"Image {i+1}   0/4", 25);
                var locked = Text("Locked", card, 0, 20, 240, 70, "LOCKED", 30);
                var ui = card.gameObject.AddComponent<CollectionCardUI>();
                var serialized = new SerializedObject(ui); serialized.FindProperty("levelIndex").intValue = i; serialized.ApplyModifiedPropertiesWithoutUndo();
                Set(ui,"picture",picture); Set(ui,"caption",label); Set(ui,"lockedOverlay",locked.gameObject); Set(ui,"collectionMaterial",material);
                cards[i] = ui;
            }
            var popup = root.gameObject.AddComponent<CollectionPopupUI>();
            Set(popup,"panel",panel); Set(popup,"closeButton",close); Set(popup,"summary",summary);
            Set(popup,"coloredProgress",colored); Set(popup,"lockedProgress",lockedProgress);
            var popupData = new SerializedObject(popup); var array = popupData.FindProperty("cards"); array.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            popupData.ApplyModifiedPropertiesWithoutUndo(); Set(manager,"collectionPopup",popup);
            var entry = Button("Btn_Collection", home.transform, 0, 0, 240, 75, "Collection");
            var entryRect = (RectTransform)entry.transform; entryRect.anchorMin = entryRect.anchorMax = new Vector2(.2f,.12f);
            entry.gameObject.AddComponent<CollectionEntryButton>(); Undo.RegisterCreatedObjectUndo(entry.gameObject,"Add collection entry");
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            Debug.Log("[SLIDOO] Editable image collection installed. Save the open scene.");
        }
    }
    private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f); rect.sizeDelta=new Vector2(w,h); rect.anchoredPosition=new Vector2(x,y); return rect;
    }
    private static TMP_Text Text(string name,Transform parent,float x,float y,float w,float h,string value,float size)
    {
        var label=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        label.font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF"); label.text=value; label.fontSize=size;
        label.alignment=TextAlignmentOptions.Center; label.color=Color.white; label.raycastTarget=false; return label;
    }
    private static Button Button(string name,Transform parent,float x,float y,float w,float h,string label)
    {
        var rect=Rect(name,parent,x,y,w,h); var image=rect.gameObject.AddComponent<Image>(); image.color=new Color(.8f,.4f,.075f);
        var button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=image; Text("Label",rect,0,0,w-10,h-8,label,28); return button;
    }
    private static void Set(Object target,string field,Object value)
    {
        var data=new SerializedObject(target); data.FindProperty(field).objectReferenceValue=value; data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target);
    }
}
#endif
