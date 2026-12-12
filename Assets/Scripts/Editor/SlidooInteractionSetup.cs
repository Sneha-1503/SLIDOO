using System;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SlidooInteractionSetup
{
	[InitializeOnLoadMethod]
	private static void Schedule()
	{
		EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Combine(EditorApplication.delayCall, new EditorApplication.CallbackFunction(Apply));
	}

	[MenuItem("Slidoo/Apply Amber Level Tiles")]
	public static void ApplyAmberTiles()
	{
		if (EditorApplication.isPlayingOrWillChangePlaymode)
		{
			return;
		}
		Sprite sprite = null;
		UnityEngine.Object[] array = AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/LevelSelect/Glossy golden amber rounded tile.png");
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] is Sprite sprite2 && (sprite == null || sprite2.rect.width * sprite2.rect.height > sprite.rect.width * sprite.rect.height))
			{
				sprite = sprite2;
			}
		}
		if (sprite == null)
		{
			Debug.LogWarning("Amber tile sprite is not imported as a Sprite.");
			return;
		}
		LevelButtonUI[] array2 = UnityEngine.Object.FindObjectsByType<LevelButtonUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (LevelButtonUI levelButtonUI in array2)
		{
			if (!levelButtonUI.gameObject.scene.IsValid())
			{
				continue;
			}
			SerializedObject serializedObject = new SerializedObject(levelButtonUI);
			if (serializedObject.FindProperty("amberStyleInstalled").boolValue)
			{
				continue;
			}
			Undo.RegisterFullObjectHierarchyUndo(levelButtonUI.gameObject, "Apply amber tile style");
			Image image = serializedObject.FindProperty("buttonBg").objectReferenceValue as Image;
			if (image != null)
			{
				image.sprite = sprite;
				image.type = Image.Type.Simple;
				image.preserveAspect = true;
				EditorUtility.SetDirty(image);
			}
			Image[] componentsInChildren = levelButtonUI.GetComponentsInChildren<Image>(includeInactive: true);
			foreach (Image image2 in componentsInChildren)
			{
				if (image2.name == "Bg_Locked" || image2.name == "Bg_Unlocked")
				{
					image2.sprite = sprite;
					image2.type = Image.Type.Simple;
					image2.preserveAspect = true;
					EditorUtility.SetDirty(image2);
				}
			}
			Button button = serializedObject.FindProperty("button").objectReferenceValue as Button;
			if (button != null && button.GetComponent<ButtonPressFeedback>() == null)
			{
				Undo.AddComponent<ButtonPressFeedback>(button.gameObject);
			}
			serializedObject.FindProperty("amberStyleInstalled").boolValue = true;
			serializedObject.ApplyModifiedProperties();
			EditorSceneManager.MarkSceneDirty(levelButtonUI.gameObject.scene);
		}
	}

	[MenuItem("Slidoo/Update UI Interactions")]
	public static void Apply()
	{
		if (EditorApplication.isPlayingOrWillChangePlaymode)
		{
			return;
		}
		ApplyAmberTiles();
		SplashScreenUI[] array = UnityEngine.Object.FindObjectsByType<SplashScreenUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (SplashScreenUI obj in array)
		{
			Undo.RegisterFullObjectHierarchyUndo(obj.gameObject, "Add loading bar");
			obj.EnsureLoadingBar();
			SerializedObject serializedObject = new SerializedObject(obj);
			SerializedProperty serializedProperty = serializedObject.FindProperty("duration");
			SerializedProperty serializedProperty2 = serializedObject.FindProperty("completedHoldDuration");
			SerializedProperty serializedProperty3 = serializedObject.FindProperty("timingUpdated");
			if (!serializedProperty3.boolValue && serializedProperty.floatValue <= 2f)
			{
				serializedProperty.floatValue = 5f;
				serializedProperty2.floatValue = 1f;
			}
			serializedProperty3.boolValue = true;
			serializedObject.ApplyModifiedProperties();
			EditorUtility.SetDirty(obj);
			EditorSceneManager.MarkSceneDirty(obj.gameObject.scene);
		}
		SettingsPopupUI[] array2 = UnityEngine.Object.FindObjectsByType<SettingsPopupUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (SettingsPopupUI obj2 in array2)
		{
			Undo.RegisterFullObjectHierarchyUndo(obj2.gameObject, "Fix toggle input");
			obj2.ConfigureInputs();
			EditorUtility.SetDirty(obj2);
			EditorSceneManager.MarkSceneDirty(obj2.gameObject.scene);
		}
		SetupGameplaySettings();
		GameplayUI[] array3 = UnityEngine.Object.FindObjectsByType<GameplayUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (GameplayUI gameplayUI in array3)
		{
			gameplayUI.BindAdditionalHud();
			SerializedObject serializedObject2 = new SerializedObject(gameplayUI);
			SerializedProperty serializedProperty4 = serializedObject2.FindProperty("levelLabelConfigured");
			if (!serializedProperty4.boolValue)
			{
				TMP_Text tMP_Text = serializedObject2.FindProperty("levelNumberText").objectReferenceValue as TMP_Text;
				if (tMP_Text != null)
				{
					Undo.RecordObject(tMP_Text, "Show gameplay level number");
					Undo.RecordObject(tMP_Text.rectTransform, "Fit gameplay level label");
					tMP_Text.text = "Level 1";
					tMP_Text.alignment = TextAlignmentOptions.Center;
					tMP_Text.textWrappingMode = TextWrappingModes.NoWrap;
					tMP_Text.enableAutoSizing = true;
					tMP_Text.fontSizeMin = 18f;
					tMP_Text.fontSizeMax = 72f;
					tMP_Text.raycastTarget = false;
					RectTransform rectTransform = tMP_Text.rectTransform;
					rectTransform.anchorMin = new Vector2(0.16f, 0.25f);
					rectTransform.anchorMax = new Vector2(0.84f, 0.75f);
					Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
					rectTransform.offsetMin = offsetMin;
					serializedObject2.FindProperty("levelNumberFormat").stringValue = "Level {0}";
					serializedProperty4.boolValue = true;
					serializedObject2.ApplyModifiedProperties();
					EditorSceneManager.MarkSceneDirty(gameplayUI.gameObject.scene);
				}
			}
			EditorUtility.SetDirty(gameplayUI);
			Transform transform = gameplayUI.transform.Find("BoardArea");
			if (!(transform == null))
			{
				PuzzleBoardLayout puzzleBoardLayout = transform.GetComponent<PuzzleBoardLayout>();
				if (puzzleBoardLayout == null)
				{
					puzzleBoardLayout = Undo.AddComponent<PuzzleBoardLayout>(transform.gameObject);
				}
				puzzleBoardLayout.Refresh();
			}
		}
		Button[] array4 = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (Button button in array4)
		{
			if ((!(button.GetComponent<ModeButtonUI>() == null) || !(button.GetComponent<LevelButtonUI>() == null)) && button.GetComponent<ButtonPressFeedback>() == null)
			{
				Undo.AddComponent<ButtonPressFeedback>(button.gameObject);
			}
		}
	}

	public static void SetupGameplaySettings()
	{
		UIManager[] array = UnityEngine.Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (UIManager uIManager in array)
		{
			SerializedObject serializedObject = new SerializedObject(uIManager);
			SerializedProperty serializedProperty = serializedObject.FindProperty("gameplaySettingsPopup");
			if (!(serializedProperty.objectReferenceValue != null))
			{
				GameObject gameObject = serializedObject.FindProperty("settingsPopup").objectReferenceValue as GameObject;
				if (!(gameObject == null))
				{
					GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, gameObject.transform.parent);
					gameObject2.name = "[ Popup_GameplaySettings ]";
					Undo.RegisterCreatedObjectUndo(gameObject2, "Create gameplay settings");
					gameObject2.SetActive(value: false);
					SettingsPopupUI component = gameObject2.GetComponent<SettingsPopupUI>();
					SerializedObject serializedObject2 = new SerializedObject(component);
					serializedObject2.FindProperty("gameplaySettings").boolValue = true;
					Toggle toggle = (Toggle)serializedObject2.FindProperty("musicToggle").objectReferenceValue;
					Toggle obj = (Toggle)serializedObject2.FindProperty("soundToggle").objectReferenceValue;
					RectTransform rectTransform = (RectTransform)toggle.transform.parent;
					rectTransform.sizeDelta = new Vector2(620f, 720f);
					Image component2 = rectTransform.GetComponent<Image>();
					component2.sprite = null;
					component2.color = new Color(0.26f, 0.12f, 0.05f, 1f);
					Position(obj.transform, 150f, 150f, 130f, 65f);
					Position(toggle.transform, 150f, 40f, 130f, 65f);
					Position(rectTransform.Find("Lbl_Sound"), -120f, 150f, 240f, 60f);
					Position(rectTransform.Find("Lbl_Music"), -120f, 40f, 240f, 60f);
					Toggle toggle2 = UnityEngine.Object.Instantiate(toggle, rectTransform);
					toggle2.name = "Toggle_Vibration";
					Position(toggle2.transform, 150f, -70f, 130f, 65f);
					GameObject gameObject3 = UnityEngine.Object.Instantiate(rectTransform.Find("Lbl_Music").gameObject, rectTransform);
					gameObject3.name = "Lbl_Vibration";
					gameObject3.GetComponent<TMP_Text>().text = "Vibration";
					Position(gameObject3.transform, -120f, -70f, 240f, 60f);
					GameObject gameObject4 = new GameObject("Btn_Control", typeof(RectTransform), typeof(Image), typeof(Button));
					gameObject4.transform.SetParent(rectTransform, worldPositionStays: false);
					Position(gameObject4.transform, 0f, -210f, 410f, 75f);
					gameObject4.GetComponent<Image>().color = new Color(0.85f, 0.46f, 0.1f, 1f);
					gameObject4.GetComponent<Button>().targetGraphic = gameObject4.GetComponent<Image>();
					GameObject gameObject5 = UnityEngine.Object.Instantiate(gameObject3, gameObject4.transform);
					gameObject5.name = "Label";
					Position(gameObject5.transform, 0f, 0f, 390f, 65f);
					TMP_Text component3 = gameObject5.GetComponent<TMP_Text>();
					component3.text = "Controls";
					component3.alignment = TextAlignmentOptions.Center;
					component3.raycastTarget = false;
					serializedObject2.FindProperty("vibrationToggle").objectReferenceValue = toggle2;
					serializedObject2.FindProperty("controlButton").objectReferenceValue = gameObject4.GetComponent<Button>();
					serializedObject2.ApplyModifiedProperties();
					component.ConfigureInputs();
					serializedProperty.objectReferenceValue = gameObject2;
					serializedObject.ApplyModifiedProperties();
					EditorUtility.SetDirty(component);
					EditorSceneManager.MarkSceneDirty(uIManager.gameObject.scene);
				}
			}
		}
	}

	private static void Position(Transform item, float x, float y, float width, float height)
	{
		if (!(item == null))
		{
			RectTransform obj = (RectTransform)item;
			Vector2 anchorMin = (obj.anchorMax = new Vector2(0.5f, 0.5f));
			obj.anchorMin = anchorMin;
			obj.anchoredPosition = new Vector2(x, y);
			obj.sizeDelta = new Vector2(width, height);
		}
	}
}
