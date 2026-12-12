#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Slidoo;

public static class GoogleLoginSetup
{
    [InitializeOnLoadMethod]
    private static void Schedule() => EditorApplication.delayCall += InstallEditablePopup;

    [MenuItem("Slidoo/Setup Editable Login Popup")]
    public static void InstallEditablePopup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var manager in Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(!manager.gameObject.scene.IsValid())continue;
            var data=new SerializedObject(manager);
            var home=data.FindProperty("mainMenuScreen").objectReferenceValue as GameObject;
            if(home==null || home.transform.Find("GoogleSignInPrompt")!=null)continue;
            var popup=GoogleLoginButton.CreateEditablePrompt(home.transform);
            Undo.RegisterCreatedObjectUndo(popup,"Create editable login popup");
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(home.scene);
            Debug.Log("Editable login popup added under Main Menu/GoogleSignInPrompt. Enable it to edit, then save the scene.",popup);
        }
    }
    [MenuItem("Slidoo/Add Google Login To Selected UI")]
    public static void AddLogin()
    {
        var parent=Selection.activeTransform;
        if(parent==null || parent.GetComponentInParent<Canvas>()==null)
        { Debug.LogWarning("Select the panel where the Google login button should appear.");return; }
        var go=new GameObject("GoogleLogin",typeof(RectTransform),typeof(Image),typeof(Button));
        Undo.RegisterCreatedObjectUndo(go,"Add Google login button");go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform;rect.sizeDelta=new Vector2(600,90);
        go.GetComponent<Image>().color=new Color(.95f,.95f,.95f);
        var labelGo=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));labelGo.transform.SetParent(go.transform,false);
        var label=labelGo.GetComponent<TextMeshProUGUI>();label.text="Sign in with Google";label.fontSize=30;label.color=Color.black;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;
        label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;label.rectTransform.offsetMin=new Vector2(15,5);label.rectTransform.offsetMax=new Vector2(-15,-5);
        go.AddComponent<GoogleLoginButton>();Selection.activeGameObject=go;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
    }
}
#endif
