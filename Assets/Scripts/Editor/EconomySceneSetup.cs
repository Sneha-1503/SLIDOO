#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Slidoo;
using Object = UnityEngine.Object;

public static class EconomySceneSetup
{
    private static readonly Color Brown = new Color(.19f, .075f, .025f, 1);
    private static readonly Color Gold = new Color(.8f, .4f, .075f, 1);

    [InitializeOnLoadMethod]
    private static void Schedule()
    {
        EditorApplication.delayCall += Setup;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Setup;
        };
    }

    [MenuItem("Slidoo/Setup Currency and Powerups")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var manager in Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!manager.gameObject.scene.IsValid()) continue;
            var serialized = new SerializedObject(manager);
            var slot = serialized.FindProperty("economyPopup");
            var gameplayHud = Get<GameObject>(manager, "gameplayScreen");
            if (gameplayHud != null) SetupBottomBar(gameplayHud.GetComponent<GameplayUI>());
            if (slot.objectReferenceValue != null && gameplayHud != null)
                BindCoinEntry(gameplayHud.transform);
            if (slot.objectReferenceValue != null)
            {
                RestoreOriginalShop((EconomyPopupUI)slot.objectReferenceValue);
                SeparateSpin(manager, (EconomyPopupUI)slot.objectReferenceValue);
                ExtendShop((EconomyPopupUI)slot.objectReferenceValue);
                SetupCosmeticCards((EconomyPopupUI)slot.objectReferenceValue, gameplayHud);
                continue;
            }
            var settings = Get<GameObject>(manager, "settingsPopup");
            if (settings == null) continue;
            var popup = BuildPopup(settings.transform.parent);
            slot.objectReferenceValue = popup;
            serialized.ApplyModifiedProperties();
            var home = Get<GameObject>(manager, "mainMenuScreen");
            var modes = Get<GameObject>(manager, "modeSelectScreen");
            var gameplay = Get<GameObject>(manager, "gameplayScreen");
            if (home != null) AddEntry(home.transform, .5f, .12f);
            if (modes != null) AddEntry(modes.transform, .8f, .94f);
            if (gameplay != null)
            {
                if (!BindCoinEntry(gameplay.transform)) AddEntry(gameplay.transform, .85f, .84f);
                SetupGameplay(gameplay.GetComponent<GameplayUI>());
                SetupCosmetics(gameplay);
            }
            var win = Get<GameObject>(manager, "winPopup");
            if (win != null)
            {
                var ui = win.GetComponent<WinPopupUI>();
                var panel = win.transform.Find("Panel");
                if (ui != null && panel != null)
                    Set(ui, "coinsRewardText", Text("CoinsReward", panel, 0, -115, 400, 50, "+0 coins", 30));
            }
            var board = Object.FindFirstObjectByType<BoardManager>(FindObjectsInactive.Include);
            if (board != null) Set(board, "hintOutline", SpriteAt("Generated/Tutorial/hint_tile_outline"));
            SeparateSpin(manager, popup);
            ExtendShop(popup);
            if (gameplay != null) SetupBottomBar(gameplay.GetComponent<GameplayUI>());
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            Debug.Log("[SLIDOO] Currency UI installed. Save the open scene. Prices and daily allowances are editable on SaveManager.");
        }
    }

    [MenuItem("Slidoo/Setup Shop Cosmetic Cards")]
    public static void SetupShopCards()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var manager in Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var shop = Get<EconomyPopupUI>(manager, "economyPopup");
            if (shop != null) SetupCosmeticCards(shop, Get<GameObject>(manager, "gameplayScreen"));
        }
    }

    private static void SetupCosmeticCards(EconomyPopupUI shop, GameObject gameplay)
    {
        var coin = SpriteAt("Glossy Golden Star Coin");
        if (coin != null && Get<Sprite>(shop, "cosmeticCoinSprite") != coin)
        {
            Set(shop, "cosmeticCoinSprite", coin);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(shop.gameObject.scene);
        }
        SyncCosmeticCatalog(shop, gameplay);
        var page = Get<GameObject>(shop, "cosmeticsPage");
        if (page == null || page.transform.Find("CosmeticCards") != null) return;
        var back = Get<Button>(shop, "backButton");
        var cosmetics = gameplay != null ? gameplay.GetComponent<GameplayCosmetics>() : null;
        // Preserve the old artwork/layout for Undo; only the new cosmetics view is visible.
        foreach (Transform child in page.transform)
            if (back == null || child != back.transform)
            { Undo.RecordObject(child.gameObject, "Hide old cosmetics layout"); child.gameObject.SetActive(false); }
        var root = Rect("CosmeticCards", page.transform, 0, 0, 900, 1100);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Create cosmetic card tabs");
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
        var boardsTab = Button("BoardsTab", root, -200, 440, 360, 70, "Boards");
        var backgroundsTab = Button("BackgroundsTab", root, 200, 440, 360, 70, "Backgrounds");
        var boards = BuildCosmeticGrid(root, shop, cosmetics, true);
        var backgrounds = BuildCosmeticGrid(root, shop, cosmetics, false);
        UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(boardsTab.onClick, boards.SetActive, true);
        UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(boardsTab.onClick, backgrounds.SetActive, false);
        UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(backgroundsTab.onClick, backgrounds.SetActive, true);
        UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(backgroundsTab.onClick, boards.SetActive, false);
        boards.SetActive(true); backgrounds.SetActive(false);
        if (back != null) back.transform.SetAsLastSibling();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(page.scene);
    }

    private static void SyncCosmeticCatalog(EconomyPopupUI shop, GameObject gameplay)
    {
        const string folder = "Assets/UI/Sprites/frame and bg/";
        var page = Get<GameObject>(shop, "cosmeticsPage");
        var cosmetics = gameplay != null ? gameplay.GetComponent<GameplayCosmetics>() : null;
        if (page == null || cosmetics == null) return;
        var framePaths = CosmeticPaths(folder + "frames", new[] { "Cartoon Rock and Moss Frame", "Autumn Leaf Frame with Transparent Center", "Colorful Candy Cookie Game Frame" });
        var bgPaths = CosmeticPaths(folder + "bg", new[] { "beach", "summer" });
        if (framePaths.Length == 0 || bgPaths.Length == 0) return;
        string signature = string.Join("|", framePaths.Concat(bgPaths));
        var data = new SerializedObject(shop);
        if (data.FindProperty("cosmeticCatalogSignature").stringValue == signature) return;
        var frames = framePaths.Select(LoadCosmeticSprite).ToArray();
        var backgrounds = bgPaths.Select(LoadCosmeticSprite).ToArray();
        if (frames.Any(x => x == null) || backgrounds.Any(x => x == null))
        { Debug.LogError("Shop catalog: an image could not be imported as a sprite."); return; }
        SetArray(cosmetics, "frames", frames); SetArray(cosmetics, "backgrounds", backgrounds);
        foreach (bool isFrame in new[] { true, false })
        {
            string buttonField = isFrame ? "frameButtons" : "backgroundButtons";
            string labelField = isFrame ? "frameLabels" : "backgroundLabels";
            var paths = isFrame ? framePaths : bgPaths;
            data.Update();
            var old = data.FindProperty(buttonField);
            var buttons = new Button[paths.Length + 1]; var labels = new TMP_Text[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i] = i < old.arraySize ? old.GetArrayElementAtIndex(i).objectReferenceValue as Button : null;
                if (buttons[i] == null) buttons[i] = Button((isFrame ? "Frame_" : "Background_") + i, page.transform, 0, 0, 340, 95, "");
                labels[i] = buttons[i].GetComponentInChildren<TMP_Text>(true);
            }
            SetArray(shop, buttonField, buttons); SetArray(shop, labelField, labels);
            data.Update(); var names = data.FindProperty(isFrame ? "FrameNames" : "BackgroundNames"); names.arraySize = buttons.Length;
            names.GetArrayElementAtIndex(0).stringValue = isFrame ? "Classic" : "Default";
            for (int i = 0; i < paths.Length; i++) names.GetArrayElementAtIndex(i + 1).stringValue = System.IO.Path.GetFileNameWithoutExtension(paths[i]);
            data.ApplyModifiedPropertiesWithoutUndo();
            foreach (var save in Object.FindObjectsByType<SaveManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var saveData = new SerializedObject(save);
                var prices = saveData.FindProperty("economyConfig").FindPropertyRelative(isFrame ? "framePrices" : "backgroundPrices");
                int previous = prices.arraySize; prices.arraySize = Math.Max(previous, paths.Length);
                for (int i = previous; i < paths.Length; i++) prices.GetArrayElementAtIndex(i).intValue = isFrame ? 15000 : 15000;
                saveData.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(save);
            }
        }
        var oldCards = page.transform.Find("CosmeticCards");
        if (oldCards != null) { Undo.RecordObject(oldCards.gameObject,"Archive old catalog view"); oldCards.name = "PreviousCosmeticCards"; oldCards.gameObject.SetActive(false); }
        data.Update(); data.FindProperty("cosmeticCatalogSignature").stringValue = signature; data.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(shop);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(page.scene);
    }

    private static string[] CosmeticPaths(string folder, string[] first)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return new string[0];
        return AssetDatabase.FindAssets("t:Texture2D", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => { int index = Array.IndexOf(first, System.IO.Path.GetFileNameWithoutExtension(path)); return index < 0 ? first.Length : index; })
            .ThenBy(path => path, StringComparer.Ordinal).ToArray();
    }

    private static Sprite LoadCosmeticSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        { importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.SaveAndReimport(); }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderByDescending(s => s.rect.width * s.rect.height).FirstOrDefault();
    }

    private static GameObject BuildCosmeticGrid(Transform parent, EconomyPopupUI shop, GameplayCosmetics cosmetics, bool frames)
    {
        var viewport = Rect(frames ? "BoardsScroll" : "BackgroundsScroll", parent, 0, -10, 800, 780);
        viewport.gameObject.AddComponent<Image>().color = new Color(1, .9f, .7f, .12f);
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect("Content", viewport, 0, 0, 800, 0);
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1); content.sizeDelta = Vector2.zero;
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(370, 430); grid.spacing = new Vector2(20, 20); grid.padding = new RectOffset(20,20,20,20);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2;
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = content;
        scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 35;
        var data = new SerializedObject(shop);
        var buttons = data.FindProperty(frames ? "frameButtons" : "backgroundButtons");
        var labels = data.FindProperty(frames ? "frameLabels" : "backgroundLabels");
        var cosmeticData = cosmetics != null ? new SerializedObject(cosmetics) : null;
        for (int i = 0; i < buttons.arraySize; i++)
        {
            var button = buttons.GetArrayElementAtIndex(i).objectReferenceValue as Button;
            if (button == null) continue;
            var card = Rect("Card_" + i, content, 0, 0, 370, 430);
            card.gameObject.AddComponent<Image>().color = new Color(.46f, .22f, .07f);
            Sprite sprite = null;
            if (cosmeticData != null)
            {
                if (i == 0) sprite = cosmeticData.FindProperty(frames ? "defaultFrame" : "defaultBackground").objectReferenceValue as Sprite;
                else { var sprites = cosmeticData.FindProperty(frames ? "frames" : "backgrounds"); if (i - 1 < sprites.arraySize) sprite = sprites.GetArrayElementAtIndex(i - 1).objectReferenceValue as Sprite; }
            }
            var preview = Rect("Preview", card, 0, 45, 330, 300).gameObject.AddComponent<Image>();
            preview.sprite = sprite; preview.preserveAspect = true; preview.raycastTarget = false; preview.enabled = sprite != null;
            if (sprite == null) Text("MissingPreview", card, 0, 45, 300, 100, "Preview unavailable", 25);
            Undo.SetTransformParent(button.transform, card, "Move cosmetic purchase button");
            Undo.RecordObject(button.gameObject, "Show purchase button"); button.gameObject.SetActive(true);
            var rect = (RectTransform)button.transform; Undo.RecordObject(rect, "Fit card action");
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f); rect.anchoredPosition = new Vector2(0,-155); rect.sizeDelta = new Vector2(340,95); rect.localScale = Vector3.one;
            var label = labels.GetArrayElementAtIndex(i).objectReferenceValue as TMP_Text;
            foreach (Transform child in button.transform) if (label == null || child != label.transform) { Undo.RecordObject(child.gameObject,"Hide legacy thumbnail"); child.gameObject.SetActive(false); }
            if (label != null)
            {
                Undo.RecordObject(label.rectTransform,"Fit price label"); Undo.RecordObject(label,"Fit price text");
                label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(12,8); label.rectTransform.offsetMax = new Vector2(-12,-8);
                label.enableAutoSizing = true; label.fontSizeMin = 20; label.fontSizeMax = 28;
                label.textWrappingMode = TextWrappingModes.Normal; label.alignment = TextAlignmentOptions.Center;
            }
        }
        return viewport.gameObject;
    }

    private static void SetupBottomBar(GameplayUI ui)
    {
        if (ui == null) return;
        var data = new SerializedObject(ui);
        var format = data.FindProperty("levelNumberFormat");
        if (format.stringValue == "{0}") { format.stringValue = "Level {0}"; data.ApplyModifiedProperties(); }
        var previewImage = Get<RawImage>(ui, "previewImage");
        var previewPanel = Get<GameObject>(ui, "previewPanel");
        if (previewImage != null && previewPanel != null && previewPanel.transform.IsChildOf(previewImage.transform))
            Set(ui, "previewPanel", previewImage.gameObject);
        if (previewImage != null)
            foreach (var image in previewImage.GetComponentsInChildren<Graphic>(true))
            { Undo.RecordObject(image, "Preview input"); image.raycastTarget = false; }
        string[] names = { "undo", "preview", "hint", "swap", "fix" };
        foreach (string name in names)
        {
            var target = ui.GetComponentsInChildren<Transform>(true).FirstOrDefault(t =>
                t.name.Equals("btn_" + name, StringComparison.OrdinalIgnoreCase));
            if (target == null) continue;
            if (name == "preview")
            {
                var hold = target.GetComponent<PreviewHoldButton>();
                if (hold == null) hold = Undo.AddComponent<PreviewHoldButton>(target.gameObject);
                Set(ui, "previewButton", hold);
            }
            else
            {
                var button = target.GetComponent<Button>();
                if (button == null) button = Undo.AddComponent<Button>(target.gameObject);
                button.targetGraphic = target.GetComponent<Image>();
                Set(ui, name + "Button", button);
            }
            var graphic = target.GetComponent<Image>();
            if (graphic != null) graphic.raycastTarget = true;
            var badge = target.Find("CountBadge");
            if (badge == null)
            {
                var old = target.Find("Uses");
                if (old != null) { Undo.RecordObject(old.gameObject, "Replace old count"); old.gameObject.SetActive(false); }
                var rect = Rect("CountBadge", target, 0, 0, 0, 0);
                Undo.RegisterCreatedObjectUndo(rect.gameObject, "Add powerup badge");
                rect.anchorMin = new Vector2(.72f, .72f); rect.anchorMax = new Vector2(1.12f, 1.12f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
                var border = rect.gameObject.AddComponent<Image>();
                border.sprite = circle; border.color = new Color(.95f, .9f, .67f); border.raycastTarget = false;
                var inner = Rect("Green", rect, 0, 0, 0, 0);
                inner.anchorMin = new Vector2(.09f, .09f); inner.anchorMax = new Vector2(.91f, .91f);
                var green = inner.gameObject.AddComponent<Image>();
                green.sprite = circle; green.color = new Color(.2f, .4f, .08f); green.raycastTarget = false;
                var count = Text("Count", inner, 0, 0, 0, 0, "0", 36);
                count.rectTransform.anchorMin = Vector2.zero; count.rectTransform.anchorMax = Vector2.one;
                count.enableAutoSizing = true; count.fontSizeMin = 8; count.fontSizeMax = 48;
                count.fontStyle = FontStyles.Bold;
                badge = rect;
            }
            Set(ui, name + "CountText", badge.GetComponentInChildren<TMP_Text>(true));
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
    }

    private static void RestoreOriginalShop(EconomyPopupUI shop)
    {
        var page = Get<GameObject>(shop, "cosmeticsPage");
        if (page == null) return;
        var scroll = page.transform.Find("ShopScroll");
        if (scroll == null) return;
        Undo.SetCurrentGroupName("Restore original shop layout");
        var data = new SerializedObject(shop);
        foreach (var field in new[] { "frameButtons", "backgroundButtons" })
        {
            var buttons = data.FindProperty(field);
            bool frame = field == "frameButtons";
            for (int i = 0; i < buttons.arraySize; i++)
            {
                var button = buttons.GetArrayElementAtIndex(i).objectReferenceValue as Button;
                if (button == null) continue;
                float y = frame ? 355 - 110 * i : -155 - 95 * i;
                var rect = (RectTransform)button.transform;
                Undo.SetTransformParent(rect, page.transform, "Restore shop row");
                Undo.RecordObject(rect, "Restore row bounds");
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
                rect.anchoredPosition = new Vector2(70, y);
                rect.sizeDelta = new Vector2(610, frame ? 80 : 75);
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    Undo.RecordObject(label.rectTransform, "Restore label bounds");
                    label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f,.5f);
                    label.rectTransform.anchoredPosition = Vector2.zero;
                    label.rectTransform.sizeDelta = new Vector2(600, frame ? 72 : 67);
                }
            }
        }
        // These are the original seven previews that the failed migration nested under a row.
        var previews = page.GetComponentsInChildren<Image>(true).Where(x => x.name == "Preview").ToArray();
        for (int i = 0; i < previews.Length; i++)
        {
            var rect = previews[i].rectTransform;
            Undo.SetTransformParent(rect, page.transform, "Restore original preview");
            Undo.RecordObject(rect, "Restore preview bounds");
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            rect.anchoredPosition = new Vector2(-330, i < 4 ? 355 - 110 * i : -155 - 95 * (i - 4));
            rect.sizeDelta = new Vector2(90, i < 4 ? 90 : 80);
        }
        foreach (var title in page.GetComponentsInChildren<TMP_Text>(true).Where(x => x.name == "FramesTitle" || x.name == "BackgroundTitle"))
        {
            Undo.SetTransformParent(title.transform, page.transform, "Restore section title");
            Undo.RecordObject(title.rectTransform, "Restore title bounds");
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(.5f,.5f);
            title.rectTransform.anchoredPosition = new Vector2(0, title.name == "FramesTitle" ? 445 : -70);
            title.rectTransform.sizeDelta = new Vector2(700, 45);
        }
        // Keep the failed generated objects recoverable, but remove them from the visible layout.
        Undo.RecordObject(scroll.gameObject, "Disable failed shop layout");
        scroll.gameObject.SetActive(false);
        Undo.RecordObject(scroll.gameObject, "Archive failed shop layout");
        scroll.name = "ShopScroll_Reverted";
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(page.scene);
    }

    private static void ExtendShop(EconomyPopupUI shop)
    {
        var data = new SerializedObject(shop);
        var existing = data.FindProperty("buyPowerupButtons");
        if (existing.arraySize >= 5) return;
        var parent = Get<GameObject>(shop, "rewardsPage").transform;
        var buttons = new Button[5]; var labels = new TMP_Text[5];
        for (int i = 0; i < 5; i++)
        {
            buttons[i] = i < existing.arraySize ? existing.GetArrayElementAtIndex(i).objectReferenceValue as Button
                : Button("Buy_" + (Powerup)i, parent, 0, 0, 700, 90, "");
            var rect = (RectTransform)buttons[i].transform;
            Undo.RecordObject(rect, "Arrange five powerups");
            rect.anchoredPosition = new Vector2(0, 270 - 130 * i); rect.sizeDelta = new Vector2(700, 90);
            labels[i] = buttons[i].GetComponentInChildren<TMP_Text>();
        }
        SetArray(shop, "buyPowerupButtons", buttons); SetArray(shop, "buyPowerupLabels", labels);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(shop.gameObject.scene);
    }

    // One-time migration: move the existing wheel into its own editable popup.
    // Subsequent script reloads leave the user's positions and styling alone.
    private static void SeparateSpin(UIManager manager, EconomyPopupUI shop)
    {
        if (Get<EconomyPopupUI>(manager, "spinPopup") != null) return;
        var root = Rect("[ Popup_DailySpin ]", shop.transform.parent, 0, 0, 0, 0);
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        root.gameObject.SetActive(false);
        root.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .7f);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Separate daily spin");
        var panel = Rect("Panel", root, 0, 0, 900, 1100);
        panel.gameObject.AddComponent<Image>().color = Brown;
        Text("Title", panel, 0, 465, 700, 65, "Daily Spin", 44);
        var balance = Text("Balance", panel, 0, 390, 700, 55, "", 34);
        var close = Button("Close", panel, 385, 465, 80, 65, "X");
        var message = Text("Message", panel, 0, -400, 780, 130, "One free spin daily", 28);
        var wheel = Get<RectTransform>(shop, "wheel");
        var spinButton = Get<Button>(shop, "spinButton");
        var spinLabel = Get<TMP_Text>(shop, "spinLabel");
        var pointer = wheel.parent.Find("Pointer") as RectTransform;
        Undo.SetTransformParent(wheel, panel, "Move wheel to daily spin");
        wheel.anchoredPosition = new Vector2(0, 80);
        Undo.SetTransformParent(spinButton.transform, panel, "Move spin button");
        ((RectTransform)spinButton.transform).anchoredPosition = new Vector2(0, -240);
        if (pointer != null)
        {
            Undo.SetTransformParent(pointer, panel, "Move spin pointer");
            pointer.anchoredPosition = new Vector2(0, 325);
        }
        var spin = root.gameObject.AddComponent<EconomyPopupUI>();
        var serialized = new SerializedObject(spin);
        serialized.FindProperty("spinOnly").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Set(spin, "panel", panel); Set(spin, "wheel", wheel);
        Set(spin, "balanceText", balance); Set(spin, "messageText", message);
        Set(spin, "spinButton", spinButton); Set(spin, "spinLabel", spinLabel);
        Set(spin, "closeButton", close);
        Set(manager, "spinPopup", spin);
        Set(shop, "wheel", null); Set(shop, "spinButton", null); Set(shop, "spinLabel", null);
        Undo.RecordObject(shop.gameObject, "Rename shop");
        shop.name = "[ Popup_Shop ]";
        var title = shop.transform.Find("Panel/Title")?.GetComponent<TMP_Text>();
        if (title != null) { Undo.RecordObject(title, "Shop title"); title.text = "Shop"; }
        var back = Get<Button>(shop, "backButton").GetComponentInChildren<TMP_Text>();
        Undo.RecordObject(back, "Shop navigation label"); back.text = "Powerups";
        var buttons = new SerializedObject(shop).FindProperty("buyPowerupButtons");
        for (int i = 0; i < buttons.arraySize; i++)
        {
            var rect = (RectTransform)((Button)buttons.GetArrayElementAtIndex(i).objectReferenceValue).transform;
            Undo.RecordObject(rect, "Arrange shop powerups");
            rect.anchoredPosition = new Vector2(0, 220 - 180 * i);
            rect.sizeDelta = new Vector2(700, 110);
        }
        foreach (string screenField in new[] { "mainMenuScreen", "modeSelectScreen", "gameplayScreen" })
        {
            var screen = Get<GameObject>(manager, screenField);
            if (screen == null) continue;
            var oldEntry = screen.transform.Find("Btn_ShopAndSpin");
            if (oldEntry != null)
            {
                Undo.RecordObject(oldEntry.gameObject, "Rename shop entry"); oldEntry.name = "Btn_Shop";
                var label = oldEntry.Find("Label")?.GetComponent<TMP_Text>();
                if (label != null) { Undo.RecordObject(label, "Shop label"); label.text = "Shop"; }
            }
            if (screenField == "gameplayScreen") continue;
            var button = Button("Btn_DailySpin", screen.transform, 0, 0, 240, 75, "Daily Spin");
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = screenField == "mainMenuScreen"
                ? new Vector2(.8f, .12f) : new Vector2(.5f, .94f);
            Undo.RegisterCreatedObjectUndo(button.gameObject, "Add daily spin entry");
            var entry = button.gameObject.AddComponent<EconomyEntryButton>();
            var entryData = new SerializedObject(entry);
            entryData.FindProperty("opensSpin").boolValue = true;
            entryData.ApplyModifiedPropertiesWithoutUndo();
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Debug.Log("[SLIDOO] Shop and Daily Spin separated. Save the open scene to keep the editable UI changes.");
    }

    private static void SetupGameplay(GameplayUI ui)
    {
        if (ui == null) return;
        var undo = FindOrCreatePowerup(ui.transform, "Btn_Undo", .22f, "Undo", "Boosters/btn_undo");
        var hint = FindOrCreatePowerup(ui.transform, "Btn_Hint", .78f, "Hint", "Boosters/btn_hint");
        Set(ui, "undoButton", undo);
        Set(ui, "hintButton", hint);
        Set(ui, "undoCountText", Text("Uses", undo.transform, 0, -62, 160, 38, "2", 26));
        Set(ui, "hintCountText", Text("Uses", hint.transform, 0, -62, 160, 38, "0", 26));
        var preview = Get<PreviewHoldButton>(ui, "previewButton");
        if (preview != null)
        {
            Set(ui, "previewCountText", Text("Uses", preview.transform, 0, -62, 160, 38, "2", 26));
            var label = preview.transform.Find("Label")?.GetComponent<TMP_Text>();
            if (label != null) label.raycastTarget = false;
        }
        var status = Text("PowerupStatus", ui.transform, 0, 0, 840, 50, "", 26);
        status.rectTransform.anchorMin = status.rectTransform.anchorMax = new Vector2(.5f, .12f);
        Set(ui, "powerupStatus", status);
    }

    private static Button FindOrCreatePowerup(Transform parent, string name, float x, string label, string spritePath)
    {
        var existing = parent.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(item => item.name.Equals(name, StringComparison.OrdinalIgnoreCase));
        Button button;
        if (existing != null)
        {
            button = existing.GetComponent<Button>();
            if (button == null) button = Undo.AddComponent<Button>(existing.gameObject);
            var image = existing.GetComponent<Image>();
            if (image != null) { image.raycastTarget = true; button.targetGraphic = image; }
        }
        else
        {
            button = Button(name, parent, 0, 0, 160, 95, label);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(x, .055f);
            var sprite = SpriteAt(spritePath);
            if (sprite != null)
            {
                button.GetComponent<Image>().sprite = sprite;
                button.GetComponent<Image>().color = Color.white;
                button.GetComponentInChildren<TMP_Text>().text = "";
            }
        }
        return button;
    }

    private static void AddEntry(Transform parent, float x, float y)
    {
        var button = Button("Btn_ShopAndSpin", parent, 0, 0, 240, 75, "Shop");
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(x, y);
        var entry = button.gameObject.AddComponent<EconomyEntryButton>();
        Set(entry, "balanceText", Text("Balance", button.transform, 0, -57, 240, 35, "0 coins", 24));
    }

    private static bool BindCoinEntry(Transform gameplay)
    {
        var hud = gameplay.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(item => item.name.Equals("coin hud", StringComparison.OrdinalIgnoreCase));
        if (hud == null) return false;
        bool changed = false;
        if (hud.GetComponent<EconomyEntryButton>() == null)
        {
            var entry = Undo.AddComponent<EconomyEntryButton>(hud.gameObject);
            var image = hud.GetComponent<Image>();
            if (image != null)
            {
                Undo.RecordObject(image, "Enable coin HUD shop button");
                image.raycastTarget = true;
                entry.GetComponent<Button>().targetGraphic = image;
            }
            changed = true;
        }
        var duplicate = gameplay.Find("Btn_ShopAndSpin");
        if (duplicate != null && duplicate.gameObject.activeSelf && duplicate.GetComponent<EconomyEntryButton>() != null)
        {
            Undo.RecordObject(duplicate.gameObject, "Use coin HUD for shop");
            duplicate.gameObject.SetActive(false);
            changed = true;
        }
        if (changed) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameplay.gameObject.scene);
        return true;
    }

    private static void SetupCosmetics(GameObject gameplay)
    {
        var frame = gameplay.transform.Find("BoardArea/BoardFrame")?.GetComponent<Image>();
        var bg = gameplay.transform.Find("Bg")?.GetComponent<Image>();
        var cosmetics = gameplay.GetComponent<GameplayCosmetics>();
        if (cosmetics == null) cosmetics = gameplay.AddComponent<GameplayCosmetics>();
        Set(cosmetics, "boardFrame", frame);
        Set(cosmetics, "background", bg);
        Set(cosmetics, "defaultFrame", frame != null ? frame.sprite : null);
        Set(cosmetics, "defaultBackground", bg != null ? bg.sprite : null);
        SetArray(cosmetics, "frames", new[] { SpriteAt("Generated/Frames/bamboo"), SpriteAt("Generated/Frames/flowers"), SpriteAt("Generated/Frames/candy") });
        SetArray(cosmetics, "backgrounds", new[] { SpriteAt("Generated/Backgrounds/beach"), SpriteAt("Generated/Backgrounds/snow") });
    }

    private static EconomyPopupUI BuildPopup(Transform parent)
    {
        var root = Rect("[ Popup_Economy ]", parent, 0, 0, 0, 0);
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        var dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0, 0, 0, .7f);
        root.gameObject.SetActive(false);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Add economy popup");
        var panel = Rect("Panel", root, 0, 0, 900, 1340);
        panel.gameObject.AddComponent<Image>().color = Brown;
        Text("Title", panel, 0, 610, 700, 65, "Shop & Daily Spin", 44);
        var balance = Text("Balance", panel, 0, 535, 700, 55, "", 34);
        var close = Button("Close", panel, 385, 605, 80, 65, "X");
        var rewards = Rect("Rewards", panel, 0, 0, 900, 1100);
        var cosmetics = Rect("Cosmetics", panel, 0, 0, 900, 1100);
        var allowance = Text("Allowance", rewards, 0, 445, 820, 85, "", 25);
        var wheel = Rect("Wheel", rewards, 0, 140, 470, 470);
        var circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        string[] rewardLabels = { "100\ncoins", "2\nUndo", "3\nPreview", "1\nHint", "Combo\n1 each" };
        Color[] colors = { new Color(.95f,.65f,.1f), new Color(.3f,.65f,.2f), new Color(.1f,.55f,.7f), new Color(.65f,.3f,.65f), new Color(.9f,.4f,.15f) };
        for (int i = 0; i < 5; i++)
        {
            var sector = Rect("Segment_" + i, wheel, 0, 0, 470, 470);
            sector.localEulerAngles = new Vector3(0, 0, -72 * i);
            var image = sector.gameObject.AddComponent<Image>();
            image.sprite = circle;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillOrigin = (int)Image.Origin360.Top;
            image.fillClockwise = true;
            image.fillAmount = .2f;
            image.color = colors[i];
            image.raycastTarget = false;
            float angle = (36 + 72 * i) * Mathf.Deg2Rad;
            Text("Reward_" + i, wheel, Mathf.Sin(angle) * 145, Mathf.Cos(angle) * 145, 140, 75, rewardLabels[i], 27);
        }
        var pointer = Rect("Pointer", rewards, 0, 385, 55, 75);
        var pointerImage = pointer.gameObject.AddComponent<Image>();
        pointerImage.sprite = SpriteAt("Generated/Wheel/pointer");
        pointerImage.preserveAspect = true;
        pointerImage.raycastTarget = false;
        var spin = Button("Spin", rewards, 0, -160, 620, 65, "Free daily spin");
        var message = Text("Message", panel, 0, -555, 800, 80, "", 26);
        var powerButtons = new Button[3];
        var powerLabels = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            powerButtons[i] = Button("Buy_" + (Powerup)i, rewards, 0, -255 - 80 * i, 700, 65, "");
            powerLabels[i] = powerButtons[i].GetComponentInChildren<TMP_Text>();
        }
        var openCosmetics = Button("Cosmetics", rewards, 0, -490, 700, 60, "Frames & Backgrounds");
        var back = Button("Back", cosmetics, 0, -470, 700, 65, "Powerups & Spin");
        var frameButtons = new Button[4];
        var frameLabels = new TMP_Text[4];
        Text("FramesTitle", cosmetics, 0, 445, 700, 50, "Board Frames", 32);
        string[] framePaths = { "Gameplay/board_frame", "Generated/Frames/bamboo", "Generated/Frames/flowers", "Generated/Frames/candy" };
        for (int i = 0; i < 4; i++)
        {
            float y = 355 - 110 * i;
            frameButtons[i] = Button("Frame_" + i, cosmetics, 70, y, 610, 80, "");
            frameLabels[i] = frameButtons[i].GetComponentInChildren<TMP_Text>();
            Thumbnail(cosmetics, framePaths[i], -330, y, 90, 90);
        }
        Text("BackgroundTitle", cosmetics, 0, -70, 700, 45, "Backgrounds", 32);
        string[] bgPaths = { "Common/bg", "Generated/Backgrounds/beach", "Generated/Backgrounds/snow" };
        var bgButtons = new Button[3];
        var bgLabels = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            float y = -155 - 95 * i;
            bgButtons[i] = Button("Background_" + i, cosmetics, 70, y, 610, 75, "");
            bgLabels[i] = bgButtons[i].GetComponentInChildren<TMP_Text>();
            Thumbnail(cosmetics, bgPaths[i], -330, y, 90, 80);
        }
        cosmetics.gameObject.SetActive(false);
        var ui = root.gameObject.AddComponent<EconomyPopupUI>();
        Set(ui, "panel", panel); Set(ui, "wheel", wheel);
        Set(ui, "balanceText", balance); Set(ui, "allowanceText", allowance); Set(ui, "messageText", message);
        Set(ui, "spinButton", spin); Set(ui, "spinLabel", spin.GetComponentInChildren<TMP_Text>());
        Set(ui, "closeButton", close); Set(ui, "cosmeticsButton", openCosmetics); Set(ui, "backButton", back);
        Set(ui, "rewardsPage", rewards.gameObject); Set(ui, "cosmeticsPage", cosmetics.gameObject);
        SetArray(ui, "buyPowerupButtons", powerButtons); SetArray(ui, "buyPowerupLabels", powerLabels);
        SetArray(ui, "frameButtons", frameButtons); SetArray(ui, "frameLabels", frameLabels);
        SetArray(ui, "backgroundButtons", bgButtons); SetArray(ui, "backgroundLabels", bgLabels);
        return ui;
    }

    private static void Thumbnail(Transform parent, string path, float x, float y, float w, float h)
    {
        var image = Rect("Preview", parent, x, y, w, h).gameObject.AddComponent<Image>();
        image.sprite = SpriteAt(path);
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private static Sprite SpriteAt(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/" + path + ".png")
            .OfType<Sprite>().OrderByDescending(sprite => sprite.rect.width * sprite.rect.height).FirstOrDefault();
    }

    private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    private static TMP_Text Text(string name, Transform parent, float x, float y, float w, float h, string value, float size)
    {
        var rect = Rect(name, parent, x, y, w, h);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        text.text = value;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static Button Button(string name, Transform parent, float x, float y, float w, float h, string label)
    {
        var rect = Rect(name, parent, x, y, w, h);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = Gold;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Text("Label", rect, 0, 0, w - 12, h - 8, label, 28);
        return button;
    }

    private static T Get<T>(Object target, string name) where T : Object =>
        new SerializedObject(target).FindProperty(name).objectReferenceValue as T;

    private static void Set(Object target, string name, Object value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(name).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void SetArray<T>(Object target, string name, T[] values) where T : Object
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(name);
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }
}
#endif
