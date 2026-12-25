using Slidoo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Upgrade older scenes in memory. Never save the user's open scene from this hook.
[InitializeOnLoad]
public static class ProfilePanelHierarchy
{
    const string Action = "Add editable Friends and Your Stats";
    static ProfilePanelHierarchy()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += Install;
        EditorSceneManager.sceneOpened += (scene, mode) => EditorApplication.delayCall += Install;
    }

    [MenuItem("Slidoo/Profile/Show editable panels in Hierarchy")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer ||
            PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        var scene = SceneManager.GetActiveScene();
        if (!scene.isLoaded || scene.path != "Assets/Scenes/SampleScene.unity") return;
        foreach (var root in scene.GetRootGameObjects())
        foreach (var ui in root.GetComponentsInChildren<PlayerProfileUI>(true))
        {
            PrepareAchievements(ui);
            if (!ui.leaderboardPopup || !ui.friendPanel) continue;
            var stats = ui.leaderboardPopup.GetComponentInChildren<PlayerStatsPanel>(true);
            var friends = ui.friendPanel.GetComponentInChildren<FriendManagerPanel>(true);
            if (stats && friends) continue;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Action);
            var settings = new SerializedObject(ui);
            if (!stats) Add(ui.leaderboardPopup.transform, "Panel", "Your Stats", settings.FindProperty("statsPrefab"));
            if (!friends) Add(ui.friendPanel.transform, "Frame", "Friends", settings.FindProperty("friendsPrefab"));
            var view = ui.rankingsPopup ? ui.rankingsPopup.GetComponentInChildren<LeaderboardView>(true) : null;
            if (view && view.portrait && !view.portrait.texture && ui.avatarPresets?.Length > 0)
            {
                Undo.RecordObject(view.portrait, Action);
                view.portrait.texture = ui.avatarPresets[0];
                view.portrait.enabled = view.portrait.texture != null;
            }
            Undo.CollapseUndoOperations(group);
            Debug.Log("[SLIDOO] Friends and Your Stats are editable in the scene hierarchy.", ui);
        }
    }

    const string EditAction = "Edit Achievements";

    static void PrepareAchievements(PlayerProfileUI ui)
    {
        if (!ui.achievementsPopup)
        {
            var existing = ui.transform.Find("AchievementsPopup") ?? ui.transform.Find("Achievements");
            if (existing)
            {
                Undo.RecordObject(ui, EditAction);
                ui.achievementsPopup = existing.gameObject;
            }
            else PlayerProfileSetup.InstallAchievementPopup(ui);
        }
        if (!ui.achievementsPopup) return;
        RenameDefault(ui.achievementsPopup, "AchievementsPopup", "Achievements");
        if (ui.achievementCards == null) return;
        AchievementPanelLayout.Apply(ui);
        for (int i = 0; i < ui.achievementCards.Length; i++)
        {
            var card = ui.achievementCards[i];
            if (!card) continue;
            var title = card.transform.Find("Name")?.GetComponent<TMPro.TMP_Text>();
            if (title && !string.IsNullOrWhiteSpace(title.text))
                RenameDefault(card.gameObject, "Achievement_" + i, $"{i + 1:00} - {title.text}");
        }
    }

    static void RenameDefault(GameObject item, string original, string name)
    {
        if (item.name != original) return;
        Undo.RecordObject(item, EditAction);
        item.name = name;
        PrefabUtility.RecordPrefabInstancePropertyModifications(item);
    }

    [MenuItem("Slidoo/Profile/Edit Achievements")]
    public static void EditAchievements()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            return;
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var ui = root.GetComponentInChildren<PlayerProfileUI>(true);
            if (!ui) continue;
            PrepareAchievements(ui);
            if (!ui.achievementsPopup) break;
            var popup = ui.achievementsPopup.transform;
            for (var t = popup; t; t = t.parent)
            {
                if (t.gameObject.activeSelf) continue;
                Undo.RecordObject(t.gameObject, EditAction);
                SessionState.SetBool("Slidoo.Achievements." + t.GetInstanceID(), true);
                t.gameObject.SetActive(true);
            }
            Canvas.ForceUpdateCanvases();
            Selection.activeGameObject = (popup.Find("Panel") ?? popup).gameObject;
            EditorGUIUtility.PingObject(Selection.activeGameObject);
            SceneView.lastActiveSceneView?.FrameSelected();
            return;
        }
        Debug.LogWarning("Open SampleScene with the player profile to edit Achievements.");
    }

    [MenuItem("Slidoo/Profile/Close Achievements Preview")]
    public static void CloseAchievementsPreview()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        foreach (var ui in root.GetComponentsInChildren<PlayerProfileUI>(true))
        {
            if (!ui.achievementsPopup) continue;
            for (var t = ui.achievementsPopup.transform; t; t = t.parent)
            {
                string key = "Slidoo.Achievements." + t.GetInstanceID();
                if (!SessionState.GetBool(key, false)) continue;
                SessionState.EraseBool(key);
                Undo.RecordObject(t.gameObject, "Close Achievements Preview");
                t.gameObject.SetActive(false);
            }
        }
    }

    static void Add(Transform parent, string oldName, string panelName, SerializedProperty custom)
    {
        var source = custom.objectReferenceValue as Component;
        var prefab = source ? source.gameObject :
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/ProfilePanels/" + panelName + ".prefab");
        if (!prefab) return;
        var panel = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        Undo.RegisterCreatedObjectUndo(panel, Action);
        var previous = parent.Find(oldName);
        if (!previous || previous == panel.transform) return;
        panel.transform.SetSiblingIndex(previous.GetSiblingIndex());
        Undo.RecordObject(previous.gameObject, Action);
        previous.gameObject.SetActive(false);
    }
}
