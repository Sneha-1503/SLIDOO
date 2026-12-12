using System;
using System.Linq;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class DailyStreakSceneSetup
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

	[MenuItem("Slidoo/Setup Daily Streak and HUD")]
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
			GameObject gameObject = serializedObject.FindProperty("mainMenuScreen").objectReferenceValue as GameObject;
			GameObject gameObject2 = serializedObject.FindProperty("settingsPopup").objectReferenceValue as GameObject;
			if (gameObject == null || gameObject2 == null)
			{
				continue;
			}
			bool flag = false;
			Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>(includeInactive: true);
			Transform[] array2 = componentsInChildren;
			foreach (Transform transform in array2)
			{
				if (transform.GetComponent<Button>() == null || transform.GetComponent<SafeAreaHudAnchor>() != null)
				{
					continue;
				}
				string text = transform.name.Replace("_", "").Replace(" ", "").ToLowerInvariant();
				Vector2 vector2Value;
				if (transform.GetComponent<CollectionEntryButton>() != null || text.Contains("collection"))
				{
					vector2Value = new Vector2(0.17f, 0.16f);
				}
				else if (transform.GetComponent<ChallengeEntryButton>() != null || text.Contains("challenge"))
				{
					vector2Value = new Vector2(0.83f, 0.16f);
				}
				else if (text.Contains("spin"))
				{
					vector2Value = new Vector2(0.83f, 0f);
				}
				else
				{
					if (!text.Contains("shop"))
					{
						continue;
					}
					vector2Value = new Vector2(0.5f, 0.08f);
				}
				SafeAreaHudAnchor safeAreaHudAnchor = Undo.AddComponent<SafeAreaHudAnchor>(transform.gameObject);
				SerializedObject serializedObject2 = new SerializedObject(safeAreaHudAnchor);
				serializedObject2.FindProperty("position").vector2Value = vector2Value;
				serializedObject2.FindProperty("pivot").vector2Value = new Vector2(0.5f, 0f);
				serializedObject2.FindProperty("inset").vector2Value = new Vector2(0f, 20f);
				Image component = transform.GetComponent<Image>();
				Vector2 vector2Value2 = ((component != null && component.sprite != null) ? component.sprite.rect.size : new Vector2(400f, 250f));
				serializedObject2.FindProperty("referenceSize").vector2Value = vector2Value2;
				serializedObject2.FindProperty("widthFraction").floatValue = 0.32f;
				serializedObject2.FindProperty("heightFraction").floatValue = 0.14f;
				serializedObject2.ApplyModifiedPropertiesWithoutUndo();
				safeAreaHudAnchor.Refresh();
				flag = true;
			}
			Transform transform2 = componentsInChildren.FirstOrDefault((Transform t) => t.name.Equals("coin_hud", StringComparison.OrdinalIgnoreCase));
			Transform transform3 = componentsInChildren.FirstOrDefault((Transform t) => t.name.ToLowerInvariant().Contains("dailystreek") || t.name.ToLowerInvariant().Contains("dailystreak"));
			if (transform2 != null && transform2.GetComponent<SafeAreaHudAnchor>() == null)
			{
				Undo.AddComponent<SafeAreaHudAnchor>(transform2.gameObject);
				flag = true;
				TMP_Text componentInChildren = transform2.GetComponentInChildren<TMP_Text>(includeInactive: true);
				if (componentInChildren != null)
				{
					Undo.RecordObject(componentInChildren, "Numeric coin balance");
					componentInChildren.text = "0";
				}
			}
			if (transform3 != null)
			{
				if (transform3.GetComponent<DailyStreakEntryButton>() == null)
				{
					Undo.AddComponent<DailyStreakEntryButton>(transform3.gameObject);
					flag = true;
				}
				Button component2 = transform3.GetComponent<Button>();
				Image component3 = transform3.GetComponent<Image>();
				if (component3 != null)
				{
					component2.targetGraphic = component3;
					component3.raycastTarget = true;
				}
				if (transform3.GetComponent<SafeAreaHudAnchor>() == null)
				{
					SafeAreaHudAnchor safeAreaHudAnchor2 = Undo.AddComponent<SafeAreaHudAnchor>(transform3.gameObject);
					SerializedObject serializedObject3 = new SerializedObject(safeAreaHudAnchor2);
					serializedObject3.FindProperty("position").vector2Value = new Vector2(0.17f, 0f);
					serializedObject3.FindProperty("pivot").vector2Value = new Vector2(0.5f, 0f);
					serializedObject3.FindProperty("inset").vector2Value = new Vector2(0f, 20f);
					serializedObject3.FindProperty("referenceSize").vector2Value = new Vector2(400f, 250f);
					serializedObject3.FindProperty("widthFraction").floatValue = 0.36f;
					serializedObject3.FindProperty("heightFraction").floatValue = 0.14f;
					serializedObject3.ApplyModifiedPropertiesWithoutUndo();
					safeAreaHudAnchor2.Refresh();
					flag = true;
				}
			}
			if (serializedObject.FindProperty("dailyStreakPopup").objectReferenceValue == null)
			{
				RectTransform rectTransform = Rect("[ Popup_DailyStreak ]", gameObject2.transform.parent, 0f, 0f, 0f, 0f);
				rectTransform.anchorMin = Vector2.zero;
				rectTransform.anchorMax = Vector2.one;
				Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
				rectTransform.offsetMin = offsetMin;
				rectTransform.gameObject.SetActive(value: false);
				rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
				Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Add daily streak popup");
				RectTransform rectTransform2 = Rect("Panel", rectTransform, 0f, 0f, 900f, 1420f);
				rectTransform2.gameObject.AddComponent<Image>().color = new Color(0.18f, 0.075f, 0.025f);
				Text("Title", rectTransform2, 0f, 630f, 700f, 70f, "Daily Streak", 44f);
				Text("Subtitle", rectTransform2, 0f, 550f, 800f, 65f, "Play every day - 7 days of rewards", 29f);
				Button value = Button("Close", rectTransform2, 385f, 630f, 80f, 65f, "X");
				Image[] array3 = new Image[7];
				TMP_Text[] array4 = new TMP_Text[7];
				for (int num = 0; num < 7; num++)
				{
					RectTransform rectTransform3 = Rect("Day_" + (num + 1), rectTransform2, 0f, 425 - num * 130, 790f, 105f);
					array3[num] = rectTransform3.gameObject.AddComponent<Image>();
					array3[num].color = new Color(0.3f, 0.14f, 0.05f);
					array4[num] = Text("Reward", rectTransform3, 0f, 0f, 760f, 85f, "Day " + (num + 1), 32f);
				}
				TMP_Text value2 = Text("Status", rectTransform2, 0f, -480f, 800f, 110f, "", 28f);
				Button value3 = Button("Play", rectTransform2, 0f, -610f, 650f, 85f, "Play a puzzle");
				DailyStreakPopupUI dailyStreakPopupUI = rectTransform.gameObject.AddComponent<DailyStreakPopupUI>();
				Set(dailyStreakPopupUI, "panel", rectTransform2);
				Set(dailyStreakPopupUI, "closeButton", value);
				Set(dailyStreakPopupUI, "playButton", value3);
				Set(dailyStreakPopupUI, "status", value2);
				SerializedObject serializedObject4 = new SerializedObject(dailyStreakPopupUI);
				SerializedProperty serializedProperty = serializedObject4.FindProperty("dayCards");
				SerializedProperty serializedProperty2 = serializedObject4.FindProperty("dayLabels");
				int j = (serializedProperty2.arraySize = 7);
				serializedProperty.arraySize = j;
				for (int num3 = 0; num3 < 7; num3++)
				{
					serializedProperty.GetArrayElementAtIndex(num3).objectReferenceValue = array3[num3];
					serializedProperty2.GetArrayElementAtIndex(num3).objectReferenceValue = array4[num3];
				}
				serializedObject4.ApplyModifiedPropertiesWithoutUndo();
				Set(uIManager, "dailyStreakPopup", dailyStreakPopupUI);
				flag = true;
			}
			DailyStreakPopupUI dailyStreakPopupUI2 = new SerializedObject(uIManager).FindProperty("dailyStreakPopup").objectReferenceValue as DailyStreakPopupUI;
			if (dailyStreakPopupUI2 != null)
			{
				flag |= SetupMilestones(dailyStreakPopupUI2);
			}
			if (flag)
			{
				EditorSceneManager.MarkSceneDirty(uIManager.gameObject.scene);
				Debug.Log("[SLIDOO] Daily streak and safe-area HUD installed. Save scene.");
			}
		}
	}

	private static bool SetupMilestones(DailyStreakPopupUI popup)
	{
		SerializedObject serializedObject = new SerializedObject(popup);
		if (serializedObject.FindProperty("streakHeading").objectReferenceValue != null)
		{
			return SetupFlame(popup);
		}
		RectTransform rectTransform = serializedObject.FindProperty("panel").objectReferenceValue as RectTransform;
		if (rectTransform == null)
		{
			return false;
		}
		string[] source = new string[5] { "Golden star wooden milestone badge-1", "Perfect Month Calendar Badge-2", "Puzzle Pro_ Interlocking Gold and Green-3", "Unstoppable flame milestone badge-4", "Slidoo legend crown badge-5" };
		string[] array = new string[5] { "Perfect Week", "Perfect Month", "Puzzle Pro", "Unstoppable", "SLIDOO Legend" };
		int[] array2 = new int[5] { 7, 30, 90, 180, 365 };
		Sprite[] array3 = source.Select(StreakSprite).ToArray();
		if (array3.Any((Sprite s) => s == null))
		{
			Debug.LogWarning("Streak milestone sprites missing; leaving existing panel intact.");
			return false;
		}
		Button button = serializedObject.FindProperty("closeButton").objectReferenceValue as Button;
		Button button2 = serializedObject.FindProperty("playButton").objectReferenceValue as Button;
		TMP_Text tMP_Text = serializedObject.FindProperty("status").objectReferenceValue as TMP_Text;
		foreach (Transform item in rectTransform)
		{
			if (item != button.transform && item != button2.transform && item != tMP_Text.transform)
			{
				Undo.RecordObject(item.gameObject, "Hide old daily reward view");
				item.gameObject.SetActive(value: false);
			}
		}
		Undo.RecordObject(rectTransform, "Milestone panel size");
		rectTransform.sizeDelta = new Vector2(1000f, 1000f);
		Image component = rectTransform.GetComponent<Image>();
		Sprite sprite = StreakSprite("Rounded Beige Panel with Brown Border");
		if (component != null && sprite != null)
		{
			Undo.RecordObject(component, "Streak panel art");
			component.sprite = sprite;
			component.color = Color.white;
		}
		RectTransform rectTransform2 = Rect("StreakMilestones", rectTransform, 0f, 0f, 1000f, 1000f);
		Undo.RegisterCreatedObjectUndo(rectTransform2.gameObject, "Create milestone view");
		TMP_Text tMP_Text2 = Text("StreakHeading", rectTransform2, 0f, 340f, 800f, 110f, "0 DAY STREAK", 64f);
		tMP_Text2.color = new Color(0.3f, 0.12f, 0.03f);
		Image[] array4 = new Image[5];
		GameObject[] array5 = new GameObject[5];
		for (int num = 0; num < 5; num++)
		{
			float x = -360 + num * 180;
			Image image = Rect("NextMilestone_" + array2[num], rectTransform2, x, 70f, 170f, 195f).gameObject.AddComponent<Image>();
			image.color = new Color(1f, 0.7f, 0.1f, 0.6f);
			image.raycastTarget = false;
			array5[num] = image.gameObject;
			Image image2 = Rect("Badge_" + array2[num], rectTransform2, x, 70f, 160f, 180f).gameObject.AddComponent<Image>();
			image2.sprite = array3[num];
			image2.preserveAspect = true;
			image2.raycastTarget = false;
			array4[num] = image2;
			Text("Milestone_" + array2[num], rectTransform2, x, -65f, 175f, 85f, array[num] + "\n" + array2[num] + " days", 23f).color = new Color(0.3f, 0.12f, 0.03f);
		}
		TMP_Text tMP_Text3 = Text("NextMilestone", rectTransform2, 0f, -170f, 850f, 70f, "Next milestone: Perfect Week", 32f);
		tMP_Text3.color = new Color(0.3f, 0.12f, 0.03f);
		Image image3 = Rect("ProgressTrack", rectTransform2, 0f, -245f, 800f, 34f).gameObject.AddComponent<Image>();
		image3.color = new Color(0.35f, 0.22f, 0.1f);
		Image image4 = Rect("ProgressFill", image3.transform, 0f, 0f, 790f, 24f).gameObject.AddComponent<Image>();
		image4.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
		image4.type = Image.Type.Filled;
		image4.fillMethod = Image.FillMethod.Horizontal;
		image4.fillOrigin = 0;
		image4.color = new Color(0.35f, 0.65f, 0.1f);
		TMP_Text tMP_Text4 = Text("ProgressText", rectTransform2, 0f, -300f, 850f, 55f, "0 / 7 days — 7 days to go!", 29f);
		tMP_Text4.color = new Color(0.3f, 0.12f, 0.03f);
		Undo.RecordObject(button.transform, "Position close");
		((RectTransform)button.transform).anchoredPosition = new Vector2(430f, 420f);
		button.transform.SetAsLastSibling();
		Undo.RecordObject(button2.transform, "Position play");
		((RectTransform)button2.transform).anchoredPosition = new Vector2(0f, -430f);
		button2.transform.SetAsLastSibling();
		Undo.RecordObject(tMP_Text.rectTransform, "Position streak guidance");
		tMP_Text.rectTransform.anchoredPosition = new Vector2(0f, -360f);
		tMP_Text.rectTransform.sizeDelta = new Vector2(850f, 60f);
		tMP_Text.transform.SetAsLastSibling();
		Undo.RecordObject(tMP_Text, "Streak guidance contrast");
		tMP_Text.color = new Color(0.3f, 0.12f, 0.03f);
		tMP_Text.fontSize = 23f;
		Set(popup, "streakHeading", tMP_Text2);
		Set(popup, "nextMilestone", tMP_Text3);
		Set(popup, "milestoneProgress", tMP_Text4);
		Set(popup, "progressFill", image4);
		serializedObject.Update();
		SerializedProperty serializedProperty = serializedObject.FindProperty("milestoneBadges");
		SerializedProperty serializedProperty2 = serializedObject.FindProperty("milestoneHighlights");
		int arraySize = (serializedProperty2.arraySize = 5);
		serializedProperty.arraySize = arraySize;
		for (int num3 = 0; num3 < 5; num3++)
		{
			serializedProperty.GetArrayElementAtIndex(num3).objectReferenceValue = array4[num3];
			serializedProperty2.GetArrayElementAtIndex(num3).objectReferenceValue = array5[num3];
		}
		serializedObject.ApplyModifiedPropertiesWithoutUndo();
		SetupFlame(popup);
		return true;
	}

	private static bool SetupFlame(DailyStreakPopupUI popup)
	{
		SerializedObject serializedObject = new SerializedObject(popup);
		if (serializedObject.FindProperty("streakFlame").objectReferenceValue != null)
		{
			return false;
		}
		RectTransform rectTransform = serializedObject.FindProperty("panel").objectReferenceValue as RectTransform;
		TMP_Text tMP_Text = serializedObject.FindProperty("streakHeading").objectReferenceValue as TMP_Text;
		if (rectTransform == null || tMP_Text == null)
		{
			return false;
		}
		Image image = Rect("StreakFlame", rectTransform, 0f, 400f, 150f, 150f).gameObject.AddComponent<Image>();
		Undo.RegisterCreatedObjectUndo(image.gameObject, "Add streak flame indicator");
		image.sprite = StreakSprite("Broken Ash-Gray Flame Icon-2");
		image.preserveAspect = true;
		image.raycastTarget = false;
		Undo.RecordObject(tMP_Text.rectTransform, "Make room for flame");
		tMP_Text.rectTransform.anchoredPosition = new Vector2(0f, 250f);
		Set(popup, "streakFlame", image);
		Set(popup, "activeFlameSprite", StreakSprite("Bright daily streak flame-1"));
		Set(popup, "brokenFlameSprite", StreakSprite("Broken Ash-Gray Flame Icon-2"));
		return true;
	}

	private static Sprite StreakSprite(string name)
	{
		string text = "Assets/UI/Sprites/streak/" + name + ".png";
		TextureImporter textureImporter = AssetImporter.GetAtPath(text) as TextureImporter;
		if (textureImporter != null && textureImporter.textureType != TextureImporterType.Sprite)
		{
			textureImporter.textureType = TextureImporterType.Sprite;
			textureImporter.spriteImportMode = SpriteImportMode.Single;
			textureImporter.SaveAndReimport();
		}
		return (from s in AssetDatabase.LoadAllAssetsAtPath(text).OfType<Sprite>()
			orderby s.rect.width * s.rect.height descending
			select s).FirstOrDefault();
	}

	private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
	{
		RectTransform component = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
		component.SetParent(parent, worldPositionStays: false);
		Vector2 anchorMin = (component.anchorMax = new Vector2(0.5f, 0.5f));
		component.anchorMin = anchorMin;
		component.anchoredPosition = new Vector2(x, y);
		component.sizeDelta = new Vector2(w, h);
		return component;
	}

	private static TMP_Text Text(string name, Transform parent, float x, float y, float w, float h, string value, float size)
	{
		TextMeshProUGUI textMeshProUGUI = Rect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
		textMeshProUGUI.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
		textMeshProUGUI.fontSize = size;
		textMeshProUGUI.text = value;
		textMeshProUGUI.alignment = TextAlignmentOptions.Center;
		textMeshProUGUI.color = Color.white;
		textMeshProUGUI.raycastTarget = false;
		return textMeshProUGUI;
	}

	private static Button Button(string name, Transform parent, float x, float y, float w, float h, string label)
	{
		RectTransform rectTransform = Rect(name, parent, x, y, w, h);
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = new Color(0.75f, 0.38f, 0.06f);
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		Text("Label", rectTransform, 0f, 0f, w - 15f, h - 10f, label, 30f);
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
