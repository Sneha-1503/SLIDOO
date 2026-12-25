#if UNITY_EDITOR
using Slidoo;
using System.Linq;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
internal static class ChallengePanelUpgrade
{
    static ChallengePanelUpgrade()
    {
        EditorApplication.delayCall += Apply;
        EditorSceneManager.sceneOpened += (_, mode) => EditorApplication.delayCall += Apply;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Apply;
        };
    }

    static bool InstallIcons(SerializedObject hub, bool weekly)
    {
        var prefix = weekly ? "weekly" : "daily";
        var page = hub.FindProperty(prefix + "Page").objectReferenceValue as GameObject;
        var cards = hub.FindProperty(prefix + "Cards");
        if (!page || page.GetComponent<MissionIconSet>() || cards.arraySize == 0) return false;
        var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/challenges/MissionIcons.png")
            .OfType<Sprite>().ToDictionary(s => s.name);
        var definitions = weekly ? ChallengeRules.Weekly : ChallengeRules.Daily;
        var names = weekly
            ? new[] { "PuzzleMedal", "WingedShoe", "Slider", "MemoryCrown", "FinishShoe", "Stars", "CrownedPuzzle", "Calendar", "PuzzleMedal", "FinishShoe" }
            : new[] { "CrownedPuzzle", "Stopwatch", "Slider", "PuzzleMedal", "MemoryCards", "Stars", "PuzzleMedal", "Pictures", "WingedShoe", "Marathon" };
        if (names.Any(n => !sprites.ContainsKey(n))) return false;
        var rows = new Transform[cards.arraySize];
        for (int i = 0; i < rows.Length; i++)
        {
            var card = cards.GetArrayElementAtIndex(i).FindPropertyRelative("card").objectReferenceValue as Image;
            if (!card || !card.transform.Find("Progress Text") || !card.transform.Find("Objective")) return false;
            rows[i] = card.transform;
        }
        Undo.RegisterFullObjectHierarchyUndo(page, "Add mission icons");
        var icons = Undo.AddComponent<MissionIconSet>(page);
        icons.missions = new MissionIconSet.Entry[Mathf.Min(names.Length, definitions.Length)];
        for (int i = 0; i < icons.missions.Length; i++)
            icons.missions[i] = new MissionIconSet.Entry { mission = definitions[i].name, sprite = sprites[names[i]] };
        icons.slots = new Image[rows.Length];
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            var existing = row.Find("Mission Icon");
            if (existing)
            {
                icons.slots[i] = existing.GetComponent<Image>();
                continue;
            }
            var go = new GameObject("Mission Icon", typeof(RectTransform), typeof(Image));
            go.layer = row.gameObject.layer;
            go.transform.SetParent(row, false);
            var image = icons.slots[i] = go.GetComponent<Image>();
            image.sprite = icons.missions[i % icons.missions.Length].sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = new Vector2(146, 146);
            image.rectTransform.anchoredPosition = new Vector2(-302, 0);
            Undo.RegisterCreatedObjectUndo(go, "Create mission icon");
            foreach (var child in new[] { "Progress Text", "Objective", "Progress Track" })
            {
                var rect = row.Find(child) as RectTransform;
                if (!rect) continue;
                rect.anchoredPosition = new Vector2(-9, rect.anchoredPosition.y);
                rect.sizeDelta = new Vector2(411, rect.sizeDelta.y);
            }
        }
        EditorUtility.SetDirty(icons);
        return true;
    }

    [MenuItem("Slidoo/Upgrade Challenges Panel")]
    static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        foreach (var hub in Object.FindObjectsByType<ChallengeHubUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var scene = hub.gameObject.scene;
            if (!scene.isLoaded || EditorSceneManager.IsPreviewScene(scene)) continue;
            bool changed = hub.NeedsCardDesign;
            if (changed)
            {
                Undo.RegisterFullObjectHierarchyUndo(hub.gameObject, "Redesign Challenges");
                hub.InstallCardDesign();
            }
            var data = new SerializedObject(hub);
            changed |= InstallIcons(data, false);
            changed |= InstallIcons(data, true);
            if (!changed) continue;
            EditorUtility.SetDirty(hub);
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
#endif
