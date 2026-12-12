#if UNITY_EDITOR
using System.Linq;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class DailySpinWalletSetup
{
    public static void ApplyToSavedScene()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        Install();
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Daily Spin scene save failed");
    }
    [InitializeOnLoadMethod] static void Schedule() => EditorApplication.delayCall += Install;
    [MenuItem("Slidoo/Setup Daily Spin Coin HUD")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/Glossy Golden Star Coin.png")
            .OfType<Sprite>().OrderByDescending(s=>s.rect.width*s.rect.height).FirstOrDefault();
        if(sprite==null)return;
        foreach(var popup in Object.FindObjectsByType<EconomyPopupUI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(!popup.gameObject.scene.IsValid())continue;
            var data=new SerializedObject(popup);
            if(!data.FindProperty("spinOnly").boolValue)continue;
            var label=data.FindProperty("balanceText").objectReferenceValue as TMP_Text;
            if(label==null || label.transform.parent.name=="Coin Balance HUD")continue;
            Undo.RegisterFullObjectHierarchyUndo(popup.gameObject,"Add daily spin coin image");
            var old=label.rectTransform;
            var row=new GameObject("Coin Balance HUD",typeof(RectTransform),typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            row.SetParent(old.parent,false);row.SetSiblingIndex(old.GetSiblingIndex());
            row.anchorMin=old.anchorMin;row.anchorMax=old.anchorMax;row.pivot=old.pivot;
            row.sizeDelta=old.sizeDelta;row.anchoredPosition=old.anchoredPosition;row.localScale=old.localScale;
            var layout=row.GetComponent<HorizontalLayoutGroup>();layout.childAlignment=TextAnchor.MiddleCenter;
            layout.spacing=10;layout.childControlWidth=layout.childControlHeight=true;
            layout.childForceExpandWidth=layout.childForceExpandHeight=false;
            var icon=new GameObject("Coin Icon",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(LayoutElement));
            icon.transform.SetParent(row,false);
            var image=icon.GetComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;
            var sizing=icon.GetComponent<LayoutElement>();sizing.preferredWidth=sizing.preferredHeight=50;sizing.minWidth=sizing.minHeight=50;
            old.SetParent(row,false);old.localScale=Vector3.one;
            label.text="0";label.textWrappingMode=TextWrappingModes.NoWrap;label.raycastTarget=false;
            label.alignment=TextAlignmentOptions.MidlineLeft;
            var width=label.GetComponent<LayoutElement>();if(width!=null)width.ignoreLayout=false;
            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
            EditorSceneManager.MarkSceneDirty(popup.gameObject.scene);
        }
    }
}
#endif
