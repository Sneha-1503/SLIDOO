#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using Slidoo;
using TMPro;

public static class SlidooInteractionSetup
{
    [InitializeOnLoadMethod]
    private static void Schedule() => EditorApplication.delayCall += Apply;

    [MenuItem("Slidoo/Update UI Interactions")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var splash in Object.FindObjectsByType<SplashScreenUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RegisterFullObjectHierarchyUndo(splash.gameObject, "Add loading bar");
            splash.EnsureLoadingBar();
            var splashSettings = new SerializedObject(splash);
            var duration = splashSettings.FindProperty("duration");
            var hold = splashSettings.FindProperty("completedHoldDuration");
            var timingUpdated = splashSettings.FindProperty("timingUpdated");
            if (!timingUpdated.boolValue && duration.floatValue <= 2f)
            {
                duration.floatValue = 5f;
                hold.floatValue = 1f;
            }
            timingUpdated.boolValue = true;
            splashSettings.ApplyModifiedProperties();
            EditorUtility.SetDirty(splash);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(splash.gameObject.scene);
        }
        foreach (var settings in Object.FindObjectsByType<SettingsPopupUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RegisterFullObjectHierarchyUndo(settings.gameObject, "Fix toggle input");
            settings.ConfigureInputs();
            EditorUtility.SetDirty(settings);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(settings.gameObject.scene);
        }
        SetupGameplaySettings();
        foreach (var gameplay in Object.FindObjectsByType<GameplayUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            gameplay.BindAdditionalHud();
            var hudData = new SerializedObject(gameplay);
            var configured = hudData.FindProperty("levelLabelConfigured");
            if (!configured.boolValue)
            {
                var label = hudData.FindProperty("levelNumberText").objectReferenceValue as TMP_Text;
                if (label != null)
                {
                    Undo.RecordObject(label, "Show gameplay level number");
                    Undo.RecordObject(label.rectTransform, "Fit gameplay level label");
                    label.text = "Level 1";
                    label.alignment = TextAlignmentOptions.Center;
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 18; label.fontSizeMax = 72;
                    label.raycastTarget = false;
                    var rect = label.rectTransform;
                    rect.anchorMin = new Vector2(.16f, .25f);
                    rect.anchorMax = new Vector2(.84f, .75f);
                    rect.offsetMin = rect.offsetMax = Vector2.zero;
                    hudData.FindProperty("levelNumberFormat").stringValue = "Level {0}";
                    configured.boolValue = true;
                    hudData.ApplyModifiedProperties();
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameplay.gameObject.scene);
                }
            }
            EditorUtility.SetDirty(gameplay);
            var area = gameplay.transform.Find("BoardArea");
            if (area == null) continue;
            var layout = area.GetComponent<PuzzleBoardLayout>();
            if (layout == null) layout = Undo.AddComponent<PuzzleBoardLayout>(area.gameObject);
            layout.Refresh();
        }
        foreach (var button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (button.GetComponent<ModeButtonUI>() == null && button.GetComponent<LevelButtonUI>() == null) continue;
            if (button.GetComponent<ButtonPressFeedback>() == null)
                Undo.AddComponent<ButtonPressFeedback>(button.gameObject);
        }
    }
    public static void SetupGameplaySettings()
    {
        foreach (var manager in Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var managerData = new SerializedObject(manager);
            var target = managerData.FindProperty("gameplaySettingsPopup");
            if (target.objectReferenceValue != null) continue;
            var source = managerData.FindProperty("settingsPopup").objectReferenceValue as GameObject;
            if (source == null) continue;
            var popup = Object.Instantiate(source, source.transform.parent);
            popup.name = "[ Popup_GameplaySettings ]";
            Undo.RegisterCreatedObjectUndo(popup, "Create gameplay settings");
            popup.SetActive(false);
            var ui = popup.GetComponent<SettingsPopupUI>();
            var data = new SerializedObject(ui);
            data.FindProperty("gameplaySettings").boolValue = true;
            var music = (Toggle)data.FindProperty("musicToggle").objectReferenceValue;
            var sound = (Toggle)data.FindProperty("soundToggle").objectReferenceValue;
            var panel = (RectTransform)music.transform.parent;
            panel.sizeDelta = new Vector2(620, 720);
            var panelImage = panel.GetComponent<Image>();
            panelImage.sprite = null;
            panelImage.color = new Color(.26f, .12f, .05f, 1);
            Position(sound.transform, 150, 150, 130, 65);
            Position(music.transform, 150, 40, 130, 65);
            Position(panel.Find("Lbl_Sound"), -120, 150, 240, 60);
            Position(panel.Find("Lbl_Music"), -120, 40, 240, 60);
            var vibration = Object.Instantiate(music, panel);
            vibration.name = "Toggle_Vibration";
            Position(vibration.transform, 150, -70, 130, 65);
            var label = Object.Instantiate(panel.Find("Lbl_Music").gameObject, panel);
            label.name = "Lbl_Vibration";
            label.GetComponent<TMP_Text>().text = "Vibration";
            Position(label.transform, -120, -70, 240, 60);
            var controls = new GameObject("Btn_Control", typeof(RectTransform), typeof(Image), typeof(Button));
            controls.transform.SetParent(panel, false);
            Position(controls.transform, 0, -210, 410, 75);
            controls.GetComponent<Image>().color = new Color(.85f, .46f, .1f, 1);
            controls.GetComponent<Button>().targetGraphic = controls.GetComponent<Image>();
            var controlLabel = Object.Instantiate(label, controls.transform);
            controlLabel.name = "Label";
            Position(controlLabel.transform, 0, 0, 390, 65);
            var text = controlLabel.GetComponent<TMP_Text>();
            text.text = "Controls";
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            data.FindProperty("vibrationToggle").objectReferenceValue = vibration;
            data.FindProperty("controlButton").objectReferenceValue = controls.GetComponent<Button>();
            data.ApplyModifiedProperties();
            ui.ConfigureInputs();
            target.objectReferenceValue = popup;
            managerData.ApplyModifiedProperties();
            EditorUtility.SetDirty(ui);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        }
    }

    private static void Position(Transform item, float x, float y, float width, float height)
    {
        if (item == null) return;
        var rect = (RectTransform)item;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }
}
#endif
