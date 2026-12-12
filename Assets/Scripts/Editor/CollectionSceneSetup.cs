using System;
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
		EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Combine(EditorApplication.delayCall, new EditorApplication.CallbackFunction(Setup));
		EditorApplication.playModeStateChanged += delegate(PlayModeStateChange state)
		{
			if (state == PlayModeStateChange.EnteredEditMode)
			{
				EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Combine(EditorApplication.delayCall, new EditorApplication.CallbackFunction(Setup));
			}
		};
	}

	[MenuItem("Slidoo/Setup Image Collection")]
	public static void Setup()
	{
		if (EditorApplication.isPlayingOrWillChangePlaymode)
		{
			return;
		}
		UIManager[] array = UnityEngine.Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (UIManager uIManager in array)
		{
			if (!uIManager.gameObject.scene.IsValid())
			{
				continue;
			}
			SerializedObject serializedObject = new SerializedObject(uIManager);
			if (serializedObject.FindProperty("collectionPopup").objectReferenceValue != null)
			{
				continue;
			}
			GameObject gameObject = serializedObject.FindProperty("settingsPopup").objectReferenceValue as GameObject;
			GameObject gameObject2 = serializedObject.FindProperty("mainMenuScreen").objectReferenceValue as GameObject;
			if (gameObject == null || gameObject2 == null)
			{
				continue;
			}
			Shader shader = Shader.Find("Slidoo/CollectionColor");
			if (shader == null)
			{
				Debug.LogError("Collection shader has not imported yet. Run Setup Image Collection again.");
				continue;
			}
			Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Shaders/CollectionColor.mat");
			if (material == null)
			{
				material = new Material(shader);
				AssetDatabase.CreateAsset(material, "Assets/Shaders/CollectionColor.mat");
			}
			RectTransform rectTransform = Rect("[ Popup_Collection ]", gameObject.transform.parent, 0f, 0f, 0f, 0f);
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = Vector2.one;
			Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
			rectTransform.offsetMin = offsetMin;
			rectTransform.gameObject.SetActive(value: false);
			Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Add image collection");
			rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
			RectTransform rectTransform2 = Rect("Panel", rectTransform, 0f, 0f, 960f, 1500f);
			rectTransform2.gameObject.AddComponent<Image>().color = new Color(0.19f, 0.075f, 0.025f);
			Text("Title", rectTransform2, 0f, 675f, 740f, 70f, "Image Collection", 44f);
			Button value = Button("Close", rectTransform2, 410f, 675f, 75f, 65f, "X");
			TMP_Text value2 = Text("Progress", rectTransform2, 0f, 600f, 850f, 55f, "", 30f);
			TMP_Text value3 = Text("ColoredProgress", rectTransform2, -210f, 600f, 260f, 55f, "0/30", 30f);
			TMP_Text value4 = Text("LockedProgress", rectTransform2, 210f, 600f, 260f, 55f, "0/30", 30f);
			Text("Legend", rectTransform2, 0f, 520f, 850f, 90f, "Top: Easy | Medium     Bottom: Hard | Master\nSolve each image in all four modes to restore its color.", 25f);
			RectTransform rectTransform3 = Rect("Scroll", rectTransform2, 0f, -120f, 900f, 1150f);
			rectTransform3.gameObject.AddComponent<Image>().color = new Color(0.28f, 0.13f, 0.04f);
			rectTransform3.gameObject.AddComponent<RectMask2D>();
			RectTransform rectTransform4 = Rect("Content", rectTransform3, 0f, 0f, 900f, 3460f);
			offsetMin = (rectTransform4.anchorMax = new Vector2(0.5f, 1f));
			rectTransform4.anchorMin = offsetMin;
			rectTransform4.pivot = new Vector2(0.5f, 1f);
			GridLayoutGroup gridLayoutGroup = rectTransform4.gameObject.AddComponent<GridLayoutGroup>();
			gridLayoutGroup.cellSize = new Vector2(270f, 320f);
			gridLayoutGroup.spacing = new Vector2(20f, 20f);
			gridLayoutGroup.padding = new RectOffset(25, 25, 20, 20);
			gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			gridLayoutGroup.constraintCount = 3;
			ScrollRect scrollRect = rectTransform3.gameObject.AddComponent<ScrollRect>();
			scrollRect.viewport = rectTransform3;
			scrollRect.content = rectTransform4;
			scrollRect.horizontal = false;
			scrollRect.vertical = true;
			scrollRect.movementType = ScrollRect.MovementType.Clamped;
			scrollRect.scrollSensitivity = 35f;
			CollectionCardUI[] array2 = new CollectionCardUI[30];
			for (int j = 0; j < 30; j++)
			{
				RectTransform rectTransform5 = Rect($"Image_{j + 1:D2}", rectTransform4, 0f, 0f, 270f, 320f);
				rectTransform5.gameObject.AddComponent<Image>().color = new Color(0.6f, 0.32f, 0.08f);
				RawImage rawImage = Rect("Picture", rectTransform5, 0f, 20f, 250f, 250f).gameObject.AddComponent<RawImage>();
				rawImage.raycastTarget = false;
				TMP_Text value5 = Text("Caption", rectTransform5, 0f, -130f, 260f, 45f, $"Image {j + 1}   0/4", 25f);
				TMP_Text tMP_Text = Text("Locked", rectTransform5, 0f, 20f, 240f, 70f, "LOCKED", 30f);
				CollectionCardUI collectionCardUI = rectTransform5.gameObject.AddComponent<CollectionCardUI>();
				SerializedObject serializedObject2 = new SerializedObject(collectionCardUI);
				serializedObject2.FindProperty("levelIndex").intValue = j;
				serializedObject2.ApplyModifiedPropertiesWithoutUndo();
				Set(collectionCardUI, "picture", rawImage);
				Set(collectionCardUI, "caption", value5);
				Set(collectionCardUI, "lockedOverlay", tMP_Text.gameObject);
				Set(collectionCardUI, "collectionMaterial", material);
				array2[j] = collectionCardUI;
			}
			CollectionPopupUI collectionPopupUI = rectTransform.gameObject.AddComponent<CollectionPopupUI>();
			Set(collectionPopupUI, "panel", rectTransform2);
			Set(collectionPopupUI, "closeButton", value);
			Set(collectionPopupUI, "summary", value2);
			Set(collectionPopupUI, "coloredProgress", value3);
			Set(collectionPopupUI, "lockedProgress", value4);
			SerializedObject serializedObject3 = new SerializedObject(collectionPopupUI);
			SerializedProperty serializedProperty = serializedObject3.FindProperty("cards");
			serializedProperty.arraySize = array2.Length;
			for (int k = 0; k < array2.Length; k++)
			{
				serializedProperty.GetArrayElementAtIndex(k).objectReferenceValue = array2[k];
			}
			serializedObject3.ApplyModifiedPropertiesWithoutUndo();
			Set(uIManager, "collectionPopup", collectionPopupUI);
			Button button = Button("Btn_Collection", gameObject2.transform, 0f, 0f, 240f, 75f, "Collection");
			RectTransform obj = (RectTransform)button.transform;
			offsetMin = (obj.anchorMax = new Vector2(0.2f, 0.12f));
			obj.anchorMin = offsetMin;
			button.gameObject.AddComponent<CollectionEntryButton>();
			Undo.RegisterCreatedObjectUndo(button.gameObject, "Add collection entry");
			EditorSceneManager.MarkSceneDirty(uIManager.gameObject.scene);
			Debug.Log("[SLIDOO] Editable image collection installed. Save the open scene.");
		}
	}

	private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
	{
		RectTransform component = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
		component.SetParent(parent, worldPositionStays: false);
		Vector2 anchorMin = (component.anchorMax = new Vector2(0.5f, 0.5f));
		component.anchorMin = anchorMin;
		component.sizeDelta = new Vector2(w, h);
		component.anchoredPosition = new Vector2(x, y);
		return component;
	}

	private static TMP_Text Text(string name, Transform parent, float x, float y, float w, float h, string value, float size)
	{
		TextMeshProUGUI textMeshProUGUI = Rect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
		textMeshProUGUI.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
		textMeshProUGUI.text = value;
		textMeshProUGUI.fontSize = size;
		textMeshProUGUI.alignment = TextAlignmentOptions.Center;
		textMeshProUGUI.color = Color.white;
		textMeshProUGUI.raycastTarget = false;
		return textMeshProUGUI;
	}

	private static Button Button(string name, Transform parent, float x, float y, float w, float h, string label)
	{
		RectTransform rectTransform = Rect(name, parent, x, y, w, h);
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = new Color(0.8f, 0.4f, 0.075f);
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		Text("Label", rectTransform, 0f, 0f, w - 10f, h - 8f, label, 28f);
		return button;
	}

	private static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
	{
		SerializedObject serializedObject = new SerializedObject(target);
		serializedObject.FindProperty(field).objectReferenceValue = value;
		serializedObject.ApplyModifiedPropertiesWithoutUndo();
		EditorUtility.SetDirty(target);
	}
}
