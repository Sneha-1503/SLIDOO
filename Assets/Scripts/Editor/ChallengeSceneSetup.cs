using System;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ChallengeSceneSetup
{
	[MenuItem("Slidoo/Setup Challenges")]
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
			if (serializedObject.FindProperty("challengeHub").objectReferenceValue != null)
			{
				RepairResultReferences(uIManager.GetComponent<ChallengeRuntime>());
				continue;
			}
			GameObject gameObject = serializedObject.FindProperty("settingsPopup").objectReferenceValue as GameObject;
			GameObject gameObject2 = serializedObject.FindProperty("mainMenuScreen").objectReferenceValue as GameObject;
			GameObject gameObject3 = serializedObject.FindProperty("gameplayScreen").objectReferenceValue as GameObject;
			if (!(gameObject == null) && !(gameObject2 == null) && !(gameObject3 == null))
			{
				RectTransform rectTransform = Root("[ Popup_Challenges ]", gameObject.transform.parent);
				RectTransform rectTransform2 = Rect("Panel", rectTransform, 0f, 0f, 1000f, 1540f);
				Background(rectTransform2, new Color(0.17f, 0.07f, 0.025f));
				Text("Title", rectTransform2, 0f, 690f, 800f, 75f, "Challenges", 46f);
				Button value = Button("Close", rectTransform2, 435f, 690f, 80f, 65f, "X");
				TMP_Text value2 = Text("Wallet", rectTransform2, 0f, 620f, 900f, 50f, "", 30f);
				Button value3 = Button("ModesTab", rectTransform2, -300f, 540f, 280f, 65f, "Play");
				Button value4 = Button("DailyTab", rectTransform2, 0f, 540f, 280f, 65f, "Daily missions");
				Button value5 = Button("WeeklyTab", rectTransform2, 300f, 540f, 280f, 65f, "Weekly missions");
				RectTransform rectTransform3 = Rect("Modes", rectTransform2, 0f, 0f, 950f, 1000f);
				RectTransform rectTransform4 = Rect("Daily", rectTransform2, 0f, 0f, 950f, 1000f);
				RectTransform rectTransform5 = Rect("Weekly", rectTransform2, 0f, 0f, 950f, 1000f);
				Button[] array2 = new Button[4];
				for (int j = 0; j < 4; j++)
				{
					array2[j] = Button("Difficulty_" + j, rectTransform3, -345 + j * 230, 440f, 215f, 65f, ModeConfig.ModeNames[j]);
				}
				Button[] array3 = new Button[4];
				TMP_Text[] array4 = new TMP_Text[4];
				for (int k = 0; k < 4; k++)
				{
					int num = k;
					ChallengeKind challengeKind = (ChallengeKind)k;
					array3[num] = Button("Launch_" + challengeKind, rectTransform3, 0f, 290 - k * 215, 880f, 185f, "");
					array4[k] = array3[k].GetComponentInChildren<TMP_Text>();
					array4[k].fontSize = 28f;
				}
				Text("Rules", rectTransform3, 0f, -625f, 900f, 170f, "Free entry. First rewards per difficulty. 3 paid repeats per type/day.\nChallenges use adjacent slides/taps; Drag becomes Tap. Swap/Fix disabled.\nTimed challenges keep counting during pause/background.\nMemory preview cannot be purchased. Quitting ends the current run.", 24f);
				TMP_Text[] array5 = new TMP_Text[3];
				for (int l = 0; l < 3; l++)
				{
					array5[l] = Text("Mission_" + l, rectTransform4, 0f, 365 - l * 195, 880f, 150f, "", 30f);
				}
				TMP_Text value6 = Text("Chest", rectTransform4, 0f, -260f, 880f, 150f, "", 29f);
				TMP_Text value7 = Text("Streak", rectTransform4, 0f, -530f, 880f, 210f, "", 27f);
				TMP_Text[] array6 = new TMP_Text[5];
				for (int m = 0; m < 5; m++)
				{
					array6[m] = Text("Mission_" + m, rectTransform5, 0f, 390 - m * 165, 880f, 130f, "", 29f);
				}
				TMP_Text value8 = Text("Chest", rectTransform5, 0f, -540f, 880f, 210f, "", 28f);
				rectTransform4.gameObject.SetActive(value: false);
				rectTransform5.gameObject.SetActive(value: false);
				ChallengeHubUI challengeHubUI = rectTransform.gameObject.AddComponent<ChallengeHubUI>();
				Set(challengeHubUI, "panel", rectTransform2);
				Set(challengeHubUI, "closeButton", value);
				Set(challengeHubUI, "modesTab", value3);
				Set(challengeHubUI, "dailyTab", value4);
				Set(challengeHubUI, "weeklyTab", value5);
				Set(challengeHubUI, "modesPage", rectTransform3.gameObject);
				Set(challengeHubUI, "dailyPage", rectTransform4.gameObject);
				Set(challengeHubUI, "weeklyPage", rectTransform5.gameObject);
				Set(challengeHubUI, "wallet", value2);
				Set(challengeHubUI, "dailyChest", value6);
				Set(challengeHubUI, "weeklyChest", value8);
				Set(challengeHubUI, "streak", value7);
				Array(challengeHubUI, "difficultyButtons", array2);
				Array(challengeHubUI, "launchButtons", array3);
				Array(challengeHubUI, "launchLabels", array4);
				Array(challengeHubUI, "dailyRows", array5);
				Array(challengeHubUI, "weeklyRows", array6);
				Set(uIManager, "challengeHub", challengeHubUI);
				RectTransform rectTransform6 = Root("[ Popup_ChallengeResult ]", gameObject.transform.parent);
				RectTransform rectTransform7 = Rect("Panel", rectTransform6, 0f, 0f, 900f, 800f);
				Background(rectTransform7, new Color(0.17f, 0.07f, 0.025f));
				TMP_Text value9 = Text("Title", rectTransform7, 0f, 290f, 820f, 90f, "Challenge result", 42f);
				TMP_Text value10 = Text("Details", rectTransform7, 0f, 60f, 810f, 300f, "", 32f);
				Button button = Button("Continue", rectTransform7, 0f, -180f, 700f, 80f, "Continue");
				Button value11 = Button("Menu", rectTransform7, 0f, -290f, 700f, 80f, "Challenges");
				TMP_Text tMP_Text = Text("ChallengeStatus", gameObject3.transform, 0f, 0f, 860f, 85f, "", 28f);
				RectTransform rectTransform8 = tMP_Text.rectTransform;
				Vector2 anchorMin = (tMP_Text.rectTransform.anchorMax = new Vector2(0.5f, 0.17f));
				rectTransform8.anchorMin = anchorMin;
				ChallengeRuntime challengeRuntime = uIManager.gameObject.GetComponent<ChallengeRuntime>();
				if (challengeRuntime == null)
				{
					challengeRuntime = Undo.AddComponent<ChallengeRuntime>(uIManager.gameObject);
				}
				Set(challengeRuntime, "gameplay", gameObject3.GetComponent<GameplayUI>());
				Set(challengeRuntime, "resultPopup", rectTransform6.gameObject);
				Set(challengeRuntime, "resultPanel", rectTransform7);
				Set(challengeRuntime, "resultTitle", value9);
				Set(challengeRuntime, "resultDetails", value10);
				Set(challengeRuntime, "actionButton", button);
				Set(challengeRuntime, "actionLabel", button.GetComponentInChildren<TMP_Text>());
				Set(challengeRuntime, "menuButton", value11);
				Set(challengeRuntime, "status", tMP_Text);
				Button button2 = Button("Btn_Challenges", gameObject2.transform, 0f, 0f, 320f, 85f, "Challenges");
				RectTransform obj = (RectTransform)button2.transform;
				anchorMin = (obj.anchorMax = new Vector2(0.5f, 0.23f));
				obj.anchorMin = anchorMin;
				button2.gameObject.AddComponent<ChallengeEntryButton>();
				Undo.RegisterCreatedObjectUndo(button2.gameObject, "Add challenge entry");
				EditorSceneManager.MarkSceneDirty(uIManager.gameObject.scene);
				Debug.Log("[SLIDOO] Challenges installed. Save scene. ChallengeConfig on SaveManager is editable.");
			}
		}
	}

	// Repair prefab replacements without rebuilding the authored hub or popup design.
	public static void RepairResultReferences(ChallengeRuntime runtime)
	{
		if (runtime == null) return;
		var serialized = new SerializedObject(runtime);
		var popup = serialized.FindProperty("resultPopup").objectReferenceValue as GameObject;
		var panel = popup != null ? popup.transform.Find("Panel") : null;
		if (panel == null) return;
		Undo.RecordObject(runtime, "Repair challenge result references");
		Bind("resultPanel", panel as RectTransform);
		Bind("resultTitle", panel.Find("Title")?.GetComponent<TMP_Text>());
		Bind("resultDetails", panel.Find("Details")?.GetComponent<TMP_Text>());
		Bind("actionButton", panel.Find("Continue")?.GetComponent<Button>());
		Bind("actionLabel", panel.Find("Continue")?.GetComponentInChildren<TMP_Text>(true));
		Bind("menuButton", panel.Find("Menu")?.GetComponent<Button>());
		if (serialized.ApplyModifiedProperties()) EditorSceneManager.MarkSceneDirty(runtime.gameObject.scene);
		void Bind(string field, UnityEngine.Object value)
		{
			var property = serialized.FindProperty(field);
			if (property.objectReferenceValue == null && value != null) property.objectReferenceValue = value;
		}
	}

	private static RectTransform Root(string name, Transform parent)
	{
		RectTransform rectTransform = Rect(name, parent, 0f, 0f, 0f, 0f);
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
		rectTransform.offsetMin = offsetMin;
		rectTransform.gameObject.SetActive(value: false);
		Background(rectTransform, new Color(0f, 0f, 0f, 0.75f));
		Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Add challenge popup");
		return rectTransform;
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

	private static void Background(RectTransform rect, Color color)
	{
		rect.gameObject.AddComponent<Image>().color = color;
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

	private static Button Button(string name, Transform parent, float x, float y, float w, float h, string text)
	{
		RectTransform rectTransform = Rect(name, parent, x, y, w, h);
		Background(rectTransform, new Color(0.64f, 0.32f, 0.06f));
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = rectTransform.GetComponent<Image>();
		Text("Label", rectTransform, 0f, 0f, w - 24f, h - 12f, text, 29f);
		return button;
	}

	private static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
	{
		SerializedObject serializedObject = new SerializedObject(target);
		serializedObject.FindProperty(field).objectReferenceValue = value;
		serializedObject.ApplyModifiedPropertiesWithoutUndo();
		EditorUtility.SetDirty(target);
	}

	private static void Array<T>(UnityEngine.Object target, string field, T[] values) where T : UnityEngine.Object
	{
		SerializedObject serializedObject = new SerializedObject(target);
		SerializedProperty serializedProperty = serializedObject.FindProperty(field);
		serializedProperty.arraySize = values.Length;
		for (int i = 0; i < values.Length; i++)
		{
			serializedProperty.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
		}
		serializedObject.ApplyModifiedPropertiesWithoutUndo();
	}
}
