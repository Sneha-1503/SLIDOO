#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Slidoo;

public class PlayGamesSetup : IPreprocessBuildWithReport
{
    private const string ConfigPath = "Assets/Resources/PlayGamesConfig.asset";
    private const string PrefabPath = "Assets/Prefabs/PlayGamesButtons.prefab";
    private const string XmlPath = "Assets/Plugins/Android/SlidooPlayGames.androidlib/res/values/games-ids.xml";
    public int callbackOrder => 0;

    [InitializeOnLoadMethod]
    private static void Schedule() => EditorApplication.delayCall += CreateAssets;

    [MenuItem("Slidoo/Play Games/Open Configuration")]
    public static void OpenConfig() { CreateAssets(); Selection.activeObject = AssetDatabase.LoadAssetAtPath<PlayGamesConfig>(ConfigPath); }

    private static void CreateAssets()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (AssetDatabase.LoadAssetAtPath<PlayGamesConfig>(ConfigPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<PlayGamesConfig>(), ConfigPath);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        var root = new GameObject("PlayGamesButtons", typeof(RectTransform));
        var rect = (RectTransform)root.transform; rect.sizeDelta = new Vector2(640, 150);
        var ui = root.AddComponent<PlayGamesButtons>();
        ui.leaderboardsButton = Button(root.transform, "Leaderboards", .02f, .49f);
        ui.achievementsButton = Button(root.transform, "Achievements", .51f, .98f);
        ui.statusLabel = Label(root.transform, "Status", "", new Vector2(.02f, 0), new Vector2(.98f, .35f));
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
    }

    [MenuItem("Slidoo/Play Games/Add Buttons To Selected UI")]
    public static void AddButtons()
    {
        var parent = Selection.activeTransform;
        if (parent == null || parent.GetComponentInParent<Canvas>() == null)
        { Debug.LogWarning("Select a UI panel in the Hierarchy first."); return; }
        CreateAssets();
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), parent);
        Undo.RegisterCreatedObjectUndo(instance, "Add Play Games buttons");
        Selection.activeGameObject = instance;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(parent.gameObject.scene);
    }
    private static Button Button(Transform parent, string name, float left, float right)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = new Vector2(left, .4f); rect.anchorMax = new Vector2(right, 1); rect.offsetMin = rect.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = new Color(1, .65f, .15f);
        Label(go.transform, "Label", name, Vector2.zero, Vector2.one);
        return go.GetComponent<Button>();
    }
    private static TMP_Text Label(Transform parent, string name, string text, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
        var label = go.GetComponent<TextMeshProUGUI>(); label.text = text; label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true; label.fontSizeMin = 16; label.fontSizeMax = 32;
        label.color = new Color(.24f, .1f, .02f); label.raycastTarget = false;
        label.rectTransform.anchorMin = min; label.rectTransform.anchorMax = max;
        label.rectTransform.offsetMin = new Vector2(8, 2); label.rectTransform.offsetMax = new Vector2(-8, -2);
        return label;
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android) return;
        CreateAssets();
        var config = AssetDatabase.LoadAssetAtPath<PlayGamesConfig>(ConfigPath);
        string id = "0";
        if (config != null && config.enabledForBuild)
        {
            if (!long.TryParse(config.applicationId, out var number) || number <= 0)
                throw new BuildFailedException("Play Games: enter the numeric project ID in Slidoo > Play Games > Open Configuration.");
            id = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var ids = new HashSet<string>();
            foreach (var board in config.leaderboards)
                if (board == null || string.IsNullOrWhiteSpace(board.id) || !ids.Add(board.id))
                    throw new BuildFailedException("Play Games: every leaderboard needs its own real Console ID.");
            foreach (var achievement in config.achievements)
                if (achievement == null || achievement.target <= 0 || string.IsNullOrWhiteSpace(achievement.id) || !ids.Add(achievement.id))
                    throw new BuildFailedException("Play Games: check achievement IDs and targets in the configuration.");
        }
        string xml = "<resources><string name=\"slidoo_games_app_id\" translatable=\"false\">" + id + "</string></resources>\n";
        if (!File.Exists(XmlPath) || File.ReadAllText(XmlPath) != xml)
        { File.WriteAllText(XmlPath, xml); AssetDatabase.ImportAsset(XmlPath); }
    }
}
#endif
