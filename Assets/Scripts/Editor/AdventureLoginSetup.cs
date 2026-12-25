using System.Linq;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class AdventureLoginSetup
{
    const string Folder = "Assets/UI/Sprites/challenges/login/Adventure Login ";

    [InitializeOnLoadMethod]
    static void ScheduleUpgrade()
    {
        EditorApplication.delayCall += () => Apply(false);
    }

    [MenuItem("Slidoo/Apply Adventure Login Design")]
    static void ApplyFromMenu() => Apply(true);

    static void Apply(bool explicitRequest)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity") return;
        var entrance = Object.FindObjectsByType<LoginPanelEntrance>(FindObjectsInactive.Include,
            FindObjectsSortMode.None).FirstOrDefault(x => x.gameObject.scene == scene);
        if (!entrance) return;
        var panel = entrance.transform.Find("Panel") as RectTransform;
        if (!panel) return;
        var image = panel.GetComponent<Image>();
        if (!explicitRequest && (panel.GetComponent<ProfilePanelFit>() ||
            AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(image.sprite)) != "6a21e8e7079626b40928f1817f8fb1fe")) return;

        var board = Load("Board", "LoginBoard");
        var google = Load("Buttons", "GoogleButton");
        var guest = Load("Buttons", "GuestButton");
        if (!board || !google || !guest)
        {
            Debug.LogError("Adventure login sprites missing. Check the Login Board and Buttons sprite imports.");
            return;
        }
        bool save = !explicitRequest && !scene.isDirty;
        Undo.RegisterFullObjectHierarchyUndo(panel.gameObject, "Apply Adventure Login Design");
        SetRect(panel, 0, 0, 1101, 1429);
        image.sprite = board;
        image.preserveAspect = true;
        var fit = panel.GetComponent<ProfilePanelFit>() ?? Undo.AddComponent<ProfilePanelFit>(panel.gameObject);
        var settings = new SerializedObject(fit);
        settings.FindProperty("maxWidth").floatValue = .955f;
        settings.FindProperty("maxHeight").floatValue = .91f;
        settings.ApplyModifiedProperties();
        Label(panel.Find("Title"), -6, -5, 690, 90, 78);
        Label(panel.Find("Status"), -6, -69, 693, 53, 32);
        ButtonArt(panel.Find("Btn_GoogleSignIn"), google, -184, 706, 158, false);
        ButtonArt(panel.Find("Btn_Guest"), guest, -357, 680, 152, true);
        EditorSceneManager.MarkSceneDirty(scene);
        if (save) EditorSceneManager.SaveScene(scene);
        Debug.Log("Adventure login board and buttons linked.", panel);
    }

    static Sprite Load(string sheet, string name) => AssetDatabase.LoadAllAssetsAtPath(Folder + sheet + ".png")
        .OfType<Sprite>().FirstOrDefault(s => s.name == name);

    static void SetRect(Transform target, float x, float y, float w, float h)
    {
        var rect = (RectTransform)target;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
    }

    static void Label(Transform target, float x, float y, float w, float h, float size)
    {
        SetRect(target, x, y, w, h);
        var text = target.GetComponent<TMP_Text>();
        text.enableAutoSizing = true;
        text.fontSizeMin = 18;
        text.fontSizeMax = size;
        text.raycastTarget = false;
    }

    static void ButtonArt(Transform target, Sprite sprite, float y, float w, float h, bool white)
    {
        SetRect(target, -6, y, w, h);
        var image = target.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        var label = target.Find("Label");
        Label(label, .0625f * w, .03f * h, .715f * w, .74f * h, 53);
        if (white) label.GetComponent<TMP_Text>().color = Color.white;
    }
}
