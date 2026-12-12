#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Slidoo;
public static class RecoverySetup
{
    public static void RestoreScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[]{"Assets/UI/Sprites/Avtar", "Assets/UI/Sprites/streak", "Assets/UI/Sprites/LevelSelect"}))
        {
            var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(path)) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            { importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.SaveAndReimport(); }
        }
        foreach(var events in UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var old = events.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var input = events.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            if (input == null) input = events.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            input.AssignDefaultActions();
        }
        SlidooInteractionSetup.Apply();
        EconomySceneSetup.Setup();
        EconomySceneSetup.SetupShopCards();
        foreach(var save in UnityEngine.Object.FindObjectsByType<SaveManager>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var data = new SerializedObject(save);
            foreach(var field in new[]{"framePrices","backgroundPrices"})
            {
                var prices=data.FindProperty("economyConfig").FindPropertyRelative(field);
                for(int i=0;i<prices.arraySize;i++)
                {
                    var value=prices.GetArrayElementAtIndex(i);
                    if(value.intValue==500 || value.intValue==750 || value.intValue==1000 || value.intValue==1500) value.intValue*=10;
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        DailyStreakSceneSetup.Setup();
        GoogleLoginSetup.InstallEditablePopup();
        foreach (var profile in UnityEngine.Object.FindObjectsByType<PlayerProfileUI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            int available = AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/UI/Sprites/Avtar"}).Length;
            if(profile.avatarScroll != null && profile.avatarPresets.Length != available)
            {
                profile.avatarScroll.name = "PreviousAvatarScroll";
                profile.avatarScroll.gameObject.SetActive(false);
                profile.avatarScroll = null;
                profile.avatarButtons = new UnityEngine.UI.Button[0];
                profile.avatarLayoutVersion = 0;
            }
        }
        PlayerProfileSetup.Install();
        MainMenuProfileSetup.Install();
        ChallengeCardLayoutSetup.Install();
        EditorApplication.ExecuteMenuItem("Slidoo/Setup Daily Spin Coin HUD");
        foreach (var link in UnityEngine.Object.FindObjectsByType<ProfileSettingsLinks>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            link.privacyPolicyUrl = "https://www.gauravgo.com/privacy_policy";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        int missing = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach(var t in root.GetComponentsInChildren<Transform>(true)) missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
        File.WriteAllText("RecoveryEvidence/scene-check.txt", "Scene restored. Missing scripts: " + missing);
        if (missing != 0) throw new Exception("Recovered scene contains missing scripts: " + missing);
        Debug.Log("SLIDOO recovery scene saved and validated.");
    }
}
#endif
