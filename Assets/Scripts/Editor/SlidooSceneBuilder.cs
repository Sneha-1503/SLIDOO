using System;
using System.IO;
using System.Reflection;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class SlidooSceneBuilder
{
	private static readonly Color C_DARK = new Color(0.1f, 0.07f, 0.05f, 0.95f);

	private static readonly Color C_POPUP = new Color(0.15f, 0.1f, 0.06f, 0.97f);

	private static readonly Color C_GREEN = new Color(0.22f, 0.7f, 0.3f, 1f);

	private static readonly Color C_RED = new Color(0.8f, 0.22f, 0.22f, 1f);

	private static readonly Color C_YELLOW = new Color(0.95f, 0.78f, 0.1f, 1f);

	private static readonly Color C_BLUE = new Color(0.18f, 0.46f, 0.8f, 1f);

	private static readonly Color C_GREY = new Color(0.45f, 0.45f, 0.45f, 1f);

	private static readonly Color C_GOLD = new Color(1f, 0.84f, 0f, 1f);

	private static readonly Color C_EMPTY = new Color(0.3f, 0.3f, 0.3f, 1f);

	private static readonly Color C_BORDER = new Color(0.9f, 0.75f, 0.4f, 1f);

	private static readonly Color C_CLEAR = new Color(0f, 0f, 0f, 0f);

	private static readonly Color C_DIMMER = new Color(0f, 0f, 0f, 0.6f);

	private static readonly Color C_HUD = new Color(0f, 0f, 0f, 0.35f);

	[MenuItem("Slidoo/Build Scene %#b")]
	public static void BuildScene()
	{
		FixSpriteImportTypes();
		GameObject[] array = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
		foreach (GameObject gameObject in array)
		{
			if (gameObject.transform.parent == null && gameObject.name != "Main Camera")
			{
				UnityEngine.Object.DestroyImmediate(gameObject);
			}
		}
		GameObject parent = Create("[ MANAGERS ]");
		Child("SaveManager", parent).AddComponent<SaveManager>();
		BuildAudioManager(parent);
		Child("ShuffleBag", parent).AddComponent<ShuffleBag>();
		Child("GameManager", parent).AddComponent<GameManager>();
		UIManager obj = Child("UIManager", parent).AddComponent<UIManager>();
		LevelController obj2 = Child("LevelController", parent).AddComponent<LevelController>();
		BoardManager obj3 = Child("BoardManager", parent).AddComponent<BoardManager>();
		BackButtonHandler obj4 = Child("BackButtonHandler", parent).AddComponent<BackButtonHandler>();
		GameObject parent2 = BuildCanvas();
		ImgStretch("[ Background ]", parent2, Sp("Common/bg"), C_DARK);
		GameObject parent3 = PanelStretch("[ SCREENS ]", parent2);
		GameObject value = BuildSplashScreen(parent3);
		GameObject gameObject2 = BuildMainMenuScreen(parent3);
		GameObject gameObject3 = BuildModeSelectScreen(parent3);
		LevelSelectUI lvlUI;
		LevelButtonUI[] lvlBtns;
		GameObject gameObject4 = BuildLevelSelectScreen(parent3, out lvlUI, out lvlBtns);
		GameplayUI gpUI;
		RectTransform boardContainer;
		GameObject gameObject5 = BuildGameplayScreen(parent3, out gpUI, out boardContainer);
		GameObject parent4 = PanelStretch("[ POPUPS ]", parent2);
		WinPopupUI winUI;
		GameObject gameObject6 = BuildWinPopup(parent4, out winUI);
		GameObject gameObject7 = BuildPausePopup(parent4);
		GameObject gameObject8 = BuildSettingsPopup(parent4);
		GameObject gameObject9 = BuildControlSettingsPopup(parent4);
		GameObject gameObject10 = BuildQuitPopup(parent4);
		gameObject2.SetActive(value: false);
		gameObject3.SetActive(value: false);
		gameObject4.SetActive(value: false);
		gameObject5.SetActive(value: false);
		gameObject6.SetActive(value: false);
		gameObject7.SetActive(value: false);
		gameObject8.SetActive(value: false);
		gameObject9.SetActive(value: false);
		gameObject10.SetActive(value: false);
		Set(obj, "splashScreen", value);
		Set(obj, "mainMenuScreen", gameObject2);
		Set(obj, "modeSelectScreen", gameObject3);
		Set(obj, "levelSelectScreen", gameObject4);
		Set(obj, "gameplayScreen", gameObject5);
		Set(obj, "winPopup", gameObject6);
		Set(obj, "pausePopup", gameObject7);
		Set(obj, "settingsPopup", gameObject8);
		Set(obj, "controlSettingsPopup", gameObject9);
		Set(obj, "quitPopup", gameObject10);
		Set(obj2, "gameplayUI", gpUI);
		GameObject orCreateTilePrefab = GetOrCreateTilePrefab();
		Set(obj3, "boardContainer", boardContainer);
		Set(obj3, "tilePrefab", orCreateTilePrefab);
		QuitPopupUI component = gameObject10.GetComponent<QuitPopupUI>();
		Set(obj4, "quitPopup", component);
		SlidooInteractionSetup.SetupGameplaySettings();
		EconomySceneSetup.Setup();
		EditorSceneManager.MarkAllScenesDirty();
		Debug.Log("<color=lime>[SlidooSceneBuilder] ✅ Done! Ctrl+S to save. Assign audio clips in AudioManager.</color>");
	}

	private static GameObject BuildSplashScreen(GameObject parent)
	{
		GameObject gameObject = PanelStretch("[ Screen_Splash ]", parent, Sp("Splash/splash_bg"), C_DARK);
		gameObject.AddComponent<SplashScreenUI>().EnsureLoadingBar();
		ImgRect("Logo", gameObject, 0.5f, 0.6f, 700f, 240f, 0f, 0f, Sp("Splash/logo"), Color.white);
		return gameObject;
	}

	private static GameObject BuildMainMenuScreen(GameObject parent)
	{
		GameObject gameObject = PanelStretch("[ Screen_MainMenu ]", parent, Sp("Home/home_bg"), C_DARK);
		GameObject gameObject2 = Btn("Btn_Settings", gameObject, 1f, 1f, 110f, 110f, -70f, -70f, Sp("Home/btn_settings", "btn_settings_1"), Color.white, "");
		GameObject gameObject3 = Btn("Btn_Play", gameObject, 0.5f, 0.35f, 520f, 170f, 0f, 0f, Sp("Home/btn_play", "btn_play_1"), Color.white, "");
		Btn("Btn_Sound", gameObject, 0f, 0f, 110f, 110f, 70f, 70f, Sp("Home/icon_sound", "icon_sound_1"), Color.white, "");
		GameObject gameObject4 = Btn("Btn_DEBUG_Unlock", gameObject, 1f, 0f, 160f, 50f, -90f, 35f, null, C_RED, "UNLOCK ALL");
		gameObject4.SetActive(value: false);
		MainMenuUI obj = gameObject.AddComponent<MainMenuUI>();
		Set(obj, "playButton", gameObject3.GetComponent<Button>());
		Set(obj, "settingsButton", gameObject2.GetComponent<Button>());
		Set(obj, "debugUnlockButton", gameObject4.GetComponent<Button>());
		return gameObject;
	}

	private static GameObject BuildModeSelectScreen(GameObject parent)
	{
		GameObject gameObject = PanelStretch("[ Screen_ModeSelect ]", parent);
		ImgStretch("Bg", gameObject, Sp("Common/bg"), C_DARK);
		ImgRect("Header", gameObject, 0.5f, 1f, 700f, 130f, 0f, -80f, Sp("ModeSelect/mode_header"), Color.white);
		GameObject gameObject2 = Btn("Btn_Back", gameObject, 0f, 1f, 110f, 110f, 70f, -70f, Sp("ModeSelect/btn_back"), Color.white, "");
		string[] array = new string[4] { "ModeSelect/mode_easy_unlocked", "ModeSelect/mode_medium_unlocked", "ModeSelect/mode_hard_unlocked", "ModeSelect/mode_master_unlocked" };
		string[] array2 = new string[4] { null, "ModeSelect/mode_medium_locked", "ModeSelect/mode_hard_locked", "ModeSelect/mode_master_locked" };
		string[] array3 = new string[4] { "Easy  3×3", "Medium  4×4", "Hard  5×5", "Master  6×6" };
		float[] array4 = new float[4] { -260f, -450f, -640f, -830f };
		ModeButtonUI[] array5 = new ModeButtonUI[4];
		for (int i = 0; i < 4; i++)
		{
			GameObject gameObject3 = PanelRect($"ModeCard_{i}", gameObject, 0.5f, 1f, 940f, 170f, 0f, array4[i]);
			GameObject gameObject4 = PanelStretch("Unlocked", gameObject3);
			ImgStretch("Bg", gameObject4, Sp(array[i]), Color.white);
			TextMeshProUGUI textMeshProUGUI = TMPRect("Text_Name", gameObject4, 0f, 0.5f, 400f, 55f, 60f, 20f, array3[i], 26f, TextAlignmentOptions.Left);
			TextMeshProUGUI textMeshProUGUI2 = TMPRect("Text_Prog", gameObject4, 1f, 0.5f, 180f, 46f, -55f, 20f, "0 / 30", 22f, TextAlignmentOptions.Right);
			TextMeshProUGUI textMeshProUGUI3 = TMPRect("Text_Stars", gameObject4, 1f, 0.5f, 180f, 40f, -55f, -22f, "0 / 90", 18f, TextAlignmentOptions.Right);
			textMeshProUGUI.color = new Color(0.1f, 0.05f, 0f, 1f);
			textMeshProUGUI2.color = textMeshProUGUI.color;
			textMeshProUGUI3.color = C_GOLD;
			GameObject gameObject5 = PanelStretch("Locked", gameObject3);
			if (array2[i] != null)
			{
				ImgStretch("Bg", gameObject5, Sp(array2[i]), Color.white);
			}
			else
			{
				ImgStretch("Bg", gameObject5, null, C_GREY);
			}
			ImgRect("Icon_Lock", gameObject5, 0.5f, 0.5f, 60f, 60f, -160f, 0f, Sp("LevelSelect/icon_lock"), Color.white);
			TextMeshProUGUI textMeshProUGUI4 = TMPRect("Text_Hint", gameObject5, 0.5f, 0.5f, 500f, 55f, 40f, 0f, (i == 0) ? "" : ("Complete 15 " + ModeConfig.ModeNames[i - 1] + " levels to unlock"), 16f, TextAlignmentOptions.Left);
			textMeshProUGUI4.color = Color.white;
			Button button = gameObject3.AddComponent<Button>();
			StyleBtn(button);
			gameObject3.AddComponent<ButtonPressFeedback>();
			ModeButtonUI modeButtonUI = gameObject3.AddComponent<ModeButtonUI>();
			Set(modeButtonUI, "unlockedGroup", gameObject4);
			Set(modeButtonUI, "lockedGroup", gameObject5);
			Set(modeButtonUI, "modeNameText", textMeshProUGUI);
			Set(modeButtonUI, "progressText", textMeshProUGUI2);
			Set(modeButtonUI, "starsText", textMeshProUGUI3);
			Set(modeButtonUI, "lockHintText", textMeshProUGUI4);
			Set(modeButtonUI, "button", button);
			array5[i] = modeButtonUI;
			gameObject4.SetActive(i == 0);
			gameObject5.SetActive(i != 0);
		}
		ModeSelectUI obj = gameObject.AddComponent<ModeSelectUI>();
		Set(obj, "modeButtons", array5);
		Set(obj, "backButton", gameObject2.GetComponent<Button>());
		return gameObject;
	}

	private static GameObject BuildLevelSelectScreen(GameObject parent, out LevelSelectUI lvlUI, out LevelButtonUI[] lvlBtns)
	{
		GameObject gameObject = PanelStretch("[ Screen_LevelSelect ]", parent);
		ImgStretch("Bg", gameObject, Sp("Common/bg"), C_DARK);
		GameObject gameObject2 = Btn("Btn_Back", gameObject, 0f, 1f, 110f, 110f, 70f, -70f, Sp("ModeSelect/btn_back"), Color.white, "");
		GameObject gameObject3 = Btn("Btn_Controls", gameObject, 1f, 1f, 200f, 60f, -115f, -70f, null, C_BLUE, "Controls");
		GameObject gameObject4 = PanelStretchPad("LevelGrid_Scroll", gameObject, 18, 18, 175, 18);
		gameObject4.AddComponent<RectMask2D>();
		GameObject gameObject5 = PanelStretch("LevelGrid_Content", gameObject4);
		GridLayoutGroup gridLayoutGroup = gameObject5.AddComponent<GridLayoutGroup>();
		gridLayoutGroup.cellSize = new Vector2(285f, 285f);
		gridLayoutGroup.spacing = new Vector2(22f, 22f);
		gridLayoutGroup.startCorner = GridLayoutGroup.Corner.UpperLeft;
		gridLayoutGroup.startAxis = GridLayoutGroup.Axis.Horizontal;
		gridLayoutGroup.childAlignment = TextAnchor.UpperCenter;
		gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
		gridLayoutGroup.constraintCount = 3;
		gridLayoutGroup.padding = new RectOffset(10, 10, 10, 10);
		gameObject5.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		ScrollRect scrollRect = gameObject4.AddComponent<ScrollRect>();
		scrollRect.content = gameObject5.GetComponent<RectTransform>();
		scrollRect.viewport = gameObject4.GetComponent<RectTransform>();
		scrollRect.horizontal = false;
		scrollRect.vertical = true;
		scrollRect.movementType = ScrollRect.MovementType.Elastic;
		lvlBtns = new LevelButtonUI[30];
		for (int i = 0; i < 30; i++)
		{
			GameObject gameObject6 = new GameObject($"LevelBtn_{i + 1:D2}");
			gameObject6.transform.SetParent(gameObject5.transform, worldPositionStays: false);
			gameObject6.AddComponent<RectTransform>();
			GameObject gameObject7 = ImgStretch("Bg_Unlocked", gameObject6, Sp("LevelSelect/tile_unlocked"), Color.white);
			ImgStretch("Bg_Locked", gameObject6, Sp("LevelSelect/tile_locked"), Color.white).SetActive(value: false);
			TextMeshProUGUI textMeshProUGUI = TMPRect("Text_Num", gameObject6, 0.5f, 0.5f, 220f, 80f, 0f, 25f, (i + 1).ToString(), 48f, TextAlignmentOptions.Center);
			textMeshProUGUI.color = new Color(0.1f, 0.05f, 0f, 1f);
			textMeshProUGUI.fontStyle = FontStyles.Bold;
			Image[] array = new Image[3];
			float num = 44f;
			float num2 = 50f;
			for (int j = 0; j < 3; j++)
			{
				float ox = (float)(j - 1) * num2;
				GameObject gameObject8 = ImgRect($"Star_{j}", gameObject6, 0.5f, 0f, num, num, ox, 45f, Sp("LevelSelect/icon_star"), C_EMPTY);
				array[j] = gameObject8.GetComponent<Image>();
			}
			GameObject gameObject9 = ImgRect("Icon_Lock", gameObject6, 0.5f, 0.5f, 80f, 80f, 0f, 0f, Sp("LevelSelect/icon_lock"), Color.white);
			gameObject9.SetActive(value: false);
			Button button = gameObject6.AddComponent<Button>();
			StyleBtn(button);
			gameObject6.AddComponent<ButtonPressFeedback>();
			LevelButtonUI levelButtonUI = gameObject6.AddComponent<LevelButtonUI>();
			Set(levelButtonUI, "button", button);
			Set(levelButtonUI, "levelNumberText", textMeshProUGUI);
			Set(levelButtonUI, "starImages", array);
			Set(levelButtonUI, "lockIcon", gameObject9.GetComponent<Image>());
			Set(levelButtonUI, "buttonBg", gameObject7.GetComponent<Image>());
			lvlBtns[i] = levelButtonUI;
		}
		lvlUI = gameObject.AddComponent<LevelSelectUI>();
		ConfigureLevelSelect(lvlUI);
		Set(lvlUI, "levelButtons", lvlBtns);
		Set(lvlUI, "backButton", gameObject2.GetComponent<Button>());
		Set(lvlUI, "controlsButton", gameObject3.GetComponent<Button>());
		return gameObject;
	}

	[InitializeOnLoadMethod]
	private static void UpdateOpenLegacyLevelSelect()
	{
		EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Combine(EditorApplication.delayCall, (EditorApplication.CallbackFunction)delegate
		{
			if (!EditorApplication.isPlayingOrWillChangePlaymode)
			{
				LevelSelectUI levelSelectUI = UnityEngine.Object.FindFirstObjectByType<LevelSelectUI>(FindObjectsInactive.Include);
				if (levelSelectUI != null && levelSelectUI.gameObject.scene.path == "Assets/Scenes/SampleScene.unity" && levelSelectUI.transform.Find("LevelCountBadge") == null)
				{
					UpdateLevelSelect();
				}
			}
		});
	}

	[MenuItem("Slidoo/Update Level Select")]
	private static void UpdateLevelSelect()
	{
		LevelSelectUI levelSelectUI = UnityEngine.Object.FindFirstObjectByType<LevelSelectUI>(FindObjectsInactive.Include);
		if (!(levelSelectUI == null))
		{
			Undo.RegisterFullObjectHierarchyUndo(levelSelectUI.gameObject, "Update Level Select");
			ConfigureLevelSelect(levelSelectUI);
			EditorSceneManager.MarkSceneDirty(levelSelectUI.gameObject.scene);
		}
	}

	private static void ConfigureLevelSelect(LevelSelectUI ui)
	{
		Image[] array = new Image[4];
		GameObject gameObject = ui.gameObject;
		for (int i = 0; i < array.Length; i++)
		{
			string text = ModeConfig.ModeNames[i];
			string text2 = "tab_" + text.ToLowerInvariant();
			Sprite sprite = Sp("LevelSelect/" + text2, text2 + "_0");
			Image image = Array.Find(ui.GetComponentsInChildren<Image>(includeInactive: true), (Image candidate) => candidate.sprite != null && sprite != null && candidate.sprite.texture == sprite.texture);
			if (image == null)
			{
				GameObject gameObject2 = ImgRect("Hud_" + text, gameObject, 0.5f, 1f, 940f, 305f, 0f, -420f, sprite, Color.white);
				Undo.RegisterCreatedObjectUndo(gameObject2, "Add mode HUD");
				image = gameObject2.GetComponent<Image>();
				if (i > 0)
				{
					RectTransform rectTransform = array[0].rectTransform;
					RectTransform rectTransform2 = image.rectTransform;
					rectTransform2.SetParent(rectTransform.parent, worldPositionStays: false);
					rectTransform2.anchorMin = rectTransform.anchorMin;
					rectTransform2.anchorMax = rectTransform.anchorMax;
					rectTransform2.pivot = rectTransform.pivot;
					rectTransform2.sizeDelta = rectTransform.sizeDelta;
					rectTransform2.anchoredPosition3D = rectTransform.anchoredPosition3D;
					rectTransform2.localScale = rectTransform.localScale;
					rectTransform2.localRotation = rectTransform.localRotation;
				}
			}
			array[i] = image;
			image.sprite = sprite;
			image.preserveAspect = true;
			image.gameObject.SetActive(i == 0);
		}
		string[] array2 = new string[2] { "Text_Title", "Banner" };
		foreach (string n in array2)
		{
			Transform transform = ui.transform.Find(n);
			if (transform != null && transform != array[0].transform && !array[0].transform.IsChildOf(transform))
			{
				transform.gameObject.SetActive(value: false);
			}
		}
		RectTransform rectTransform3 = (RectTransform)ui.transform.Find("LevelGrid_Scroll");
		GridLayoutGroup componentInChildren = rectTransform3.GetComponentInChildren<GridLayoutGroup>(includeInactive: true);
		componentInChildren.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
		componentInChildren.constraintCount = 3;
		componentInChildren.cellSize = new Vector2(285f, 285f);
		componentInChildren.spacing = new Vector2(22f, 22f);
		RectTransform obj = (RectTransform)componentInChildren.transform;
		obj.anchorMin = new Vector2(0f, 1f);
		obj.anchorMax = Vector2.one;
		obj.pivot = new Vector2(0.5f, 1f);
		obj.anchoredPosition = Vector2.zero;
		Vector3[] array3 = new Vector3[4];
		array[0].rectTransform.GetWorldCorners(array3);
		RectTransform rectTransform4 = (RectTransform)ui.transform;
		float num2 = rectTransform4.InverseTransformPoint(array3[0]).y - rectTransform4.rect.yMax;
		Transform transform2 = ui.transform.Find("LevelCountBadge");
		if (transform2 == null)
		{
			GameObject gameObject3 = ImgRect("LevelCountBadge", gameObject, 0.5f, 1f, 300f, 85f, 0f, 0f, Sp("LevelSelect/level_banner", "level_banner_29"), Color.white);
			Undo.RegisterCreatedObjectUndo(gameObject3, "Add level counter badge");
			transform2 = gameObject3.transform;
		}
		((RectTransform)transform2).anchoredPosition = new Vector2(0f, num2 - 17f);
		TextMeshProUGUI textMeshProUGUI = transform2.Find("Text_LevelCount")?.GetComponent<TextMeshProUGUI>();
		if (textMeshProUGUI == null)
		{
			textMeshProUGUI = ui.transform.Find("Text_LevelCount")?.GetComponent<TextMeshProUGUI>();
			if (textMeshProUGUI != null)
			{
				textMeshProUGUI.transform.SetParent(transform2, worldPositionStays: false);
			}
			else
			{
				textMeshProUGUI = TMPRect("Text_LevelCount", transform2.gameObject, 0.5f, 0.5f, 245f, 54f, 0f, 0f, "Level 1 / 30", 34f, TextAlignmentOptions.Center);
			}
		}
		RTRect(textMeshProUGUI.rectTransform, 0.5f, 0.5f, 245f, 54f);
		textMeshProUGUI.text = "Level 1 / 30";
		textMeshProUGUI.fontSize = 34f;
		textMeshProUGUI.fontStyle = FontStyles.Bold;
		rectTransform3.offsetMax = new Vector2(rectTransform3.offsetMax.x, num2 - 68f);
		LevelButtonUI[] componentsInChildren = obj.GetComponentsInChildren<LevelButtonUI>(includeInactive: true);
		for (int num = 0; num < componentsInChildren.Length; num++)
		{
			componentsInChildren[num].ApplyTileStyle();
		}
		Set(ui, "modeHudImages", array);
		Set(ui, "modeTitleText", null);
		Set(ui, "levelCountText", textMeshProUGUI);
	}

	private static GameObject BuildGameplayScreen(GameObject parent, out GameplayUI gpUI, out RectTransform boardContainer)
	{
		GameObject gameObject = PanelStretch("[ Screen_Gameplay ]", parent);
		ImgStretch("Bg", gameObject, Sp("Common/bg"), C_DARK);
		GameObject parent2 = TopBar("HUD", gameObject, 130f, C_HUD);
		GameObject gameObject2 = Btn("Btn_Pause", parent2, 0f, 0.5f, 90f, 90f, 55f, 0f, null, C_CLEAR, "⏸");
		TextMeshProUGUI textMeshProUGUI = TMPRect("Text_Moves", parent2, 0.5f, 0.5f, 240f, 55f, -100f, 0f, "Moves: 0", 24f, TextAlignmentOptions.Center);
		TextMeshProUGUI textMeshProUGUI2 = TMPRect("Text_Timer", parent2, 0.5f, 0.5f, 180f, 55f, 110f, 0f, "00:00", 24f, TextAlignmentOptions.Center);
		textMeshProUGUI.color = Color.white;
		textMeshProUGUI.fontStyle = FontStyles.Bold;
		textMeshProUGUI2.color = Color.white;
		textMeshProUGUI2.fontStyle = FontStyles.Bold;
		GameObject gameObject3 = PanelStretchPad("BoardArea", gameObject, 0, 0, 130, 130);
		ImgStretch("BoardFrame", gameObject3, Sp("Gameplay/board_frame"), Color.white);
		GameObject gameObject4 = PanelRect("BoardContainer", gameObject3, 0.5f, 0.5f, 940f, 940f);
		boardContainer = gameObject4.GetComponent<RectTransform>();
		gameObject3.AddComponent<PuzzleBoardLayout>().Refresh();
		GameObject gameObject5 = BotBar("BottomBar", gameObject, 130f, C_HUD);
		GameObject gameObject6 = new GameObject("Btn_Preview");
		gameObject6.transform.SetParent(gameObject5.transform, worldPositionStays: false);
		RectTransform rectTransform = gameObject6.AddComponent<RectTransform>();
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 0.5f));
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.sizeDelta = new Vector2(300f, 90f);
		rectTransform.anchoredPosition = Vector2.zero;
		gameObject6.AddComponent<Image>().color = C_YELLOW;
		PreviewHoldButton value = gameObject6.AddComponent<PreviewHoldButton>();
		TMPRect("Label", gameObject6, 0.5f, 0.5f, 260f, 70f, 0f, 0f, "\ud83d\udc41  Preview", 24f, TextAlignmentOptions.Center).color = new Color(0.1f, 0.05f, 0f, 1f);
		GameObject gameObject7 = PanelStretch("PreviewPanel", gameObject, null, new Color(0f, 0f, 0f, 0.78f));
		GameObject gameObject8 = new GameObject("PreviewImage");
		gameObject8.transform.SetParent(gameObject7.transform, worldPositionStays: false);
		RectTransform rectTransform2 = gameObject8.AddComponent<RectTransform>();
		anchorMin = (rectTransform2.anchorMax = new Vector2(0.5f, 0.5f));
		rectTransform2.anchorMin = anchorMin;
		rectTransform2.pivot = new Vector2(0.5f, 0.5f);
		rectTransform2.sizeDelta = new Vector2(940f, 940f);
		rectTransform2.anchoredPosition = Vector2.zero;
		RawImage rawImage = gameObject8.AddComponent<RawImage>();
		rawImage.color = Color.white;
		gameObject7.SetActive(value: false);
		gpUI = gameObject.AddComponent<GameplayUI>();
		Set(gpUI, "moveCountText", textMeshProUGUI);
		Set(gpUI, "timerText", textMeshProUGUI2);
		Set(gpUI, "pauseButton", gameObject2.GetComponent<Button>());
		Set(gpUI, "previewButton", value);
		Set(gpUI, "previewImage", rawImage);
		Set(gpUI, "previewPanel", gameObject7);
		return gameObject;
	}

	private static GameObject BuildWinPopup(GameObject parent, out WinPopupUI winUI)
	{
		GameObject gameObject = Dimmer("[ Popup_Win ]", parent);
		GameObject parent2 = PanelRect("Panel", gameObject, 0.5f, 0.5f, 720f, 870f, 0f, 0f, Sp("Win/win_panel"), C_POPUP);
		Image[] array = new Image[3];
		float[] array2 = new float[3] { -105f, 0f, 105f };
		for (int i = 0; i < 3; i++)
		{
			GameObject gameObject2 = ImgRect($"Star_{i}", parent2, 0.5f, 1f, 100f, 100f, array2[i], -120f, Sp("LevelSelect/icon_star"), C_GOLD);
			array[i] = gameObject2.GetComponent<Image>();
		}
		TextMeshProUGUI textMeshProUGUI = TMPRect("Text_Moves", parent2, 0.5f, 0.5f, 450f, 60f, 0f, 180f, "0 Moves", 30f, TextAlignmentOptions.Center);
		TextMeshProUGUI textMeshProUGUI2 = TMPRect("Text_Time", parent2, 0.5f, 0.5f, 450f, 50f, 0f, 110f, "00:00", 24f, TextAlignmentOptions.Center);
		TextMeshProUGUI textMeshProUGUI3 = TMPRect("Text_BestMoves", parent2, 0.5f, 0.5f, 350f, 42f, 0f, 50f, "Best: -", 20f, TextAlignmentOptions.Center);
		TextMeshProUGUI textMeshProUGUI4 = TMPRect("Text_BestTime", parent2, 0.5f, 0.5f, 350f, 42f, 0f, 5f, "Best: --:--", 20f, TextAlignmentOptions.Center);
		textMeshProUGUI.color = Color.white;
		textMeshProUGUI2.color = new Color(0.9f, 0.9f, 0.9f, 1f);
		Color color = (textMeshProUGUI4.color = new Color(0.75f, 0.75f, 0.75f, 1f));
		textMeshProUGUI3.color = color;
		GameObject gameObject3 = PanelRect("UnlockBanner", parent2, 0.5f, 0.5f, 560f, 55f, 0f, -55f, null, new Color(0.1f, 0.6f, 0.1f, 0.9f));
		TextMeshProUGUI textMeshProUGUI5 = TMPStretch("Text_Unlock", gameObject3, "\ud83c\udf89 New Mode Unlocked!", 20f, TextAlignmentOptions.Center);
		textMeshProUGUI5.color = Color.white;
		gameObject3.SetActive(value: false);
		GameObject gameObject4 = Btn("Btn_Next", parent2, 0.5f, 0f, 220f, 80f, 115f, 110f, Sp("Win/btn_next"), Color.white, "");
		GameObject gameObject5 = Btn("Btn_Replay", parent2, 0.5f, 0f, 220f, 80f, -115f, 110f, Sp("Win/btn_replay"), Color.white, "");
		GameObject gameObject6 = Btn("Btn_Menu", parent2, 0.5f, 0f, 160f, 60f, 0f, 20f, null, C_GREY, "Menu");
		winUI = gameObject.AddComponent<WinPopupUI>();
		Set(winUI, "starImages", array);
		Set(winUI, "movesText", textMeshProUGUI);
		Set(winUI, "timeText", textMeshProUGUI2);
		Set(winUI, "bestMovesText", textMeshProUGUI3);
		Set(winUI, "bestTimeText", textMeshProUGUI4);
		Set(winUI, "unlockBanner", gameObject3);
		Set(winUI, "unlockBannerText", textMeshProUGUI5);
		Set(winUI, "nextButton", gameObject4.GetComponent<Button>());
		Set(winUI, "replayButton", gameObject5.GetComponent<Button>());
		Set(winUI, "menuButton", gameObject6.GetComponent<Button>());
		return gameObject;
	}

	private static GameObject BuildPausePopup(GameObject parent)
	{
		GameObject gameObject = Dimmer("[ Popup_Pause ]", parent);
		GameObject parent2 = PanelRect("Panel", gameObject, 0.5f, 0.5f, 620f, 650f, 0f, 0f, Sp("Pause/pause_panel"), C_POPUP);
		TMPRect("Text_Title", parent2, 0.5f, 1f, 460f, 70f, 0f, -65f, "PAUSED", 38f, TextAlignmentOptions.Center).color = Color.white;
		GameObject gameObject2 = Btn("Btn_Resume", parent2, 0.5f, 0.5f, 460f, 100f, 0f, 110f, Sp("Pause/btn_resume"), Color.white, "");
		GameObject gameObject3 = Btn("Btn_Restart", parent2, 0.5f, 0.5f, 460f, 100f, 0f, 0f, Sp("Pause/btn_restart"), Color.white, "");
		GameObject gameObject4 = Btn("Btn_Menu", parent2, 0.5f, 0.5f, 460f, 100f, 0f, -110f, Sp("Pause/btn_menu"), Color.white, "");
		PausePopupUI obj = gameObject.AddComponent<PausePopupUI>();
		Set(obj, "resumeButton", gameObject2.GetComponent<Button>());
		Set(obj, "restartButton", gameObject3.GetComponent<Button>());
		Set(obj, "menuButton", gameObject4.GetComponent<Button>());
		return gameObject;
	}

	private static GameObject BuildSettingsPopup(GameObject parent)
	{
		GameObject gameObject = Dimmer("[ Popup_Settings ]", parent);
		GameObject parent2 = PanelRect("Panel", gameObject, 0.5f, 0.5f, 620f, 540f, 0f, 0f, Sp("Settings/settings_panel"), C_POPUP);
		TMPRect("Text_Title", parent2, 0.5f, 1f, 480f, 65f, 0f, -60f, "SETTINGS", 34f, TextAlignmentOptions.Center).color = Color.white;
		TMPRect("Lbl_Sound", parent2, 0.5f, 0.5f, 220f, 50f, -120f, 70f, "Sound", 26f, TextAlignmentOptions.Left).color = Color.white;
		Toggle value = BuildToggle("Toggle_Sound", parent2, 0.5f, 0.5f, 110f, 55f, 100f, 70f);
		TMPRect("Lbl_Music", parent2, 0.5f, 0.5f, 220f, 50f, -120f, -10f, "Music", 26f, TextAlignmentOptions.Left).color = Color.white;
		Toggle value2 = BuildToggle("Toggle_Music", parent2, 0.5f, 0.5f, 110f, 55f, 100f, -10f);
		GameObject gameObject2 = Btn("Btn_Close", parent2, 1f, 1f, 65f, 65f, -40f, -40f, Sp("Settings/btn_close"), Color.white, "");
		SettingsPopupUI settingsPopupUI = gameObject.AddComponent<SettingsPopupUI>();
		Set(settingsPopupUI, "soundToggle", value);
		Set(settingsPopupUI, "musicToggle", value2);
		settingsPopupUI.ConfigureInputs();
		Set(settingsPopupUI, "closeButton", gameObject2.GetComponent<Button>());
		return gameObject;
	}

	private static GameObject BuildControlSettingsPopup(GameObject parent)
	{
		GameObject gameObject = Dimmer("[ Popup_ControlSettings ]", parent);
		GameObject parent2 = PanelRect("Panel", gameObject, 0.5f, 0.5f, 660f, 600f, 0f, 0f, Sp("ControlSettings/controls_panel"), C_POPUP);
		TMPRect("Text_Title", parent2, 0.5f, 1f, 560f, 65f, 0f, -60f, "CONTROL SETTINGS", 28f, TextAlignmentOptions.Center).color = Color.white;
		GameObject gameObject2 = Btn("Btn_Swipe", parent2, 0.5f, 0.5f, 520f, 90f, 0f, 120f, null, C_GREEN, "\ud83d\udc46  Swipe  (default)");
		GameObject gameObject3 = Btn("Btn_Tap", parent2, 0.5f, 0.5f, 520f, 90f, 0f, 10f, null, C_BLUE, "\ud83d\udc47  Tap");
		GameObject gameObject4 = Btn("Btn_Drag", parent2, 0.5f, 0.5f, 520f, 90f, 0f, -100f, null, C_GREY, "✋  Drag");
		GameObject gameObject5 = Btn("Btn_Close", parent2, 1f, 1f, 65f, 65f, -40f, -40f, Sp("Settings/btn_close"), Color.white, "");
		ControlSettingsPopupUI controlSettingsPopupUI = gameObject.AddComponent<ControlSettingsPopupUI>();
		Set(controlSettingsPopupUI, "swipeButton", gameObject2.GetComponent<Button>());
		Set(controlSettingsPopupUI, "tapButton", gameObject3.GetComponent<Button>());
		Set(controlSettingsPopupUI, "dragButton", gameObject4.GetComponent<Button>());
		Set(controlSettingsPopupUI, "closeButton", gameObject5.GetComponent<Button>());
		controlSettingsPopupUI.EnsureIndicators();
		return gameObject;
	}

	private static GameObject BuildQuitPopup(GameObject parent)
	{
		GameObject gameObject = Dimmer("[ Popup_Quit ]", parent);
		GameObject parent2 = PanelRect("Panel", gameObject, 0.5f, 0.5f, 640f, 480f, 0f, 0f, Sp("Quit/quit_panel"), C_POPUP);
		TMPRect("Text_Title", parent2, 0.5f, 1f, 540f, 65f, 0f, -70f, "QUIT GAME?", 34f, TextAlignmentOptions.Center).color = Color.white;
		TMPRect("Text_Sub", parent2, 0.5f, 0.5f, 480f, 50f, 0f, 50f, "Are you sure you want to quit?", 20f, TextAlignmentOptions.Center).color = new Color(0.85f, 0.85f, 0.85f, 1f);
		GameObject gameObject2 = Btn("Btn_Quit", parent2, 0.5f, 0f, 230f, 90f, 125f, 80f, Sp("Quit/btn_quit"), Color.white, "");
		GameObject gameObject3 = Btn("Btn_Cancel", parent2, 0.5f, 0f, 230f, 90f, -125f, 80f, Sp("Quit/btn_cancel"), Color.white, "");
		QuitPopupUI obj = gameObject.AddComponent<QuitPopupUI>();
		Set(obj, "quitButton", gameObject2.GetComponent<Button>());
		Set(obj, "cancelButton", gameObject3.GetComponent<Button>());
		return gameObject;
	}

	private static void BuildAudioManager(GameObject parent)
	{
		GameObject gameObject = Child("AudioManager", parent);
		AudioManager obj = gameObject.AddComponent<AudioManager>();
		AudioSource audioSource = Child("SFX_Source", gameObject).AddComponent<AudioSource>();
		AudioSource audioSource2 = Child("Music_Source", gameObject).AddComponent<AudioSource>();
		audioSource.playOnAwake = false;
		audioSource2.playOnAwake = false;
		audioSource2.loop = true;
		Set(obj, "sfxSource", audioSource);
		Set(obj, "musicSource", audioSource2);
		AudioClip audioClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Background/BG_Music.mp3");
		if (audioClip != null)
		{
			Set(obj, "backgroundMusic", audioClip);
		}
	}

	private static GameObject BuildCanvas()
	{
		GameObject gameObject = new GameObject("[ CANVAS ]");
		Canvas canvas = gameObject.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 0;
		CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
		canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		canvasScaler.referenceResolution = new Vector2(1080f, 1920f);
		canvasScaler.matchWidthOrHeight = 0.5f;
		gameObject.AddComponent<GraphicRaycaster>();
		if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
		{
			GameObject gameObject2 = new GameObject("EventSystem");
			gameObject2.AddComponent<EventSystem>();
			gameObject2.AddComponent<StandaloneInputModule>();
		}
		return gameObject;
	}

	private static GameObject GetOrCreateTilePrefab()
	{
		GameObject gameObject = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tile.prefab");
		if (gameObject != null)
		{
			return gameObject;
		}
		GameObject gameObject2 = new GameObject("Tile");
		RectTransform rectTransform = gameObject2.AddComponent<RectTransform>();
		Vector2 vector = (rectTransform.pivot = new Vector2(0f, 1f));
		Vector2 anchorMin = (rectTransform.anchorMax = vector);
		rectTransform.anchorMin = anchorMin;
		RawImage rawImage = gameObject2.AddComponent<RawImage>();
		rawImage.color = Color.white;
		rawImage.raycastTarget = true;
		Outline outline = gameObject2.AddComponent<Outline>();
		outline.effectColor = C_BORDER;
		outline.effectDistance = new Vector2(2f, 2f);
		gameObject2.AddComponent<Tile>();
		Directory.CreateDirectory("Assets/Prefabs");
		GameObject result = PrefabUtility.SaveAsPrefabAsset(gameObject2, "Assets/Prefabs/Tile.prefab");
		UnityEngine.Object.DestroyImmediate(gameObject2);
		AssetDatabase.Refresh();
		return result;
	}

	private static void RTStretch(RectTransform rt, float l = 0f, float r = 0f, float t = 0f, float b = 0f)
	{
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = new Vector2(l, b);
		rt.offsetMax = new Vector2(0f - r, 0f - t);
	}

	private static void RTRect(RectTransform rt, float ax, float ay, float w, float h, float ox = 0f, float oy = 0f)
	{
		Vector2 anchorMin = (rt.anchorMax = new Vector2(ax, ay));
		rt.anchorMin = anchorMin;
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.sizeDelta = new Vector2(w, h);
		rt.anchoredPosition = new Vector2(ox, oy);
	}

	private static GameObject Create(string name)
	{
		return new GameObject(name);
	}

	private static GameObject Child(string name, GameObject parent)
	{
		GameObject gameObject = Create(name);
		gameObject.transform.SetParent(parent.transform, worldPositionStays: false);
		return gameObject;
	}

	private static GameObject PanelStretch(string name, GameObject parent, Sprite sp = null, Color? col = null)
	{
		GameObject gameObject = Child(name, parent);
		RTStretch(gameObject.AddComponent<RectTransform>());
		if (sp != null || col.HasValue)
		{
			Image image = gameObject.AddComponent<Image>();
			if (sp != null)
			{
				image.sprite = sp;
				image.type = Image.Type.Simple;
			}
			image.color = col ?? Color.white;
			image.raycastTarget = false;
		}
		return gameObject;
	}

	private static GameObject PanelStretchPad(string name, GameObject parent, int l, int r, int t, int b)
	{
		GameObject gameObject = Child(name, parent);
		RTStretch(gameObject.AddComponent<RectTransform>(), l, r, t, b);
		return gameObject;
	}

	private static GameObject PanelRect(string name, GameObject parent, float ax, float ay, float w, float h, float ox = 0f, float oy = 0f, Sprite sp = null, Color? col = null)
	{
		GameObject gameObject = Child(name, parent);
		RTRect(gameObject.AddComponent<RectTransform>(), ax, ay, w, h, ox, oy);
		if (sp != null || col.HasValue)
		{
			Image image = gameObject.AddComponent<Image>();
			if (sp != null)
			{
				image.sprite = sp;
				image.type = Image.Type.Simple;
			}
			image.color = col ?? Color.white;
		}
		return gameObject;
	}

	private static GameObject ImgStretch(string name, GameObject parent, Sprite sp, Color col)
	{
		GameObject gameObject = Child(name, parent);
		RTStretch(gameObject.AddComponent<RectTransform>());
		Image image = gameObject.AddComponent<Image>();
		image.sprite = sp;
		image.color = col;
		image.raycastTarget = false;
		if (sp != null)
		{
			image.type = Image.Type.Simple;
		}
		return gameObject;
	}

	private static GameObject ImgRect(string name, GameObject parent, float ax, float ay, float w, float h, float ox, float oy, Sprite sp, Color col)
	{
		GameObject gameObject = Child(name, parent);
		RTRect(gameObject.AddComponent<RectTransform>(), ax, ay, w, h, ox, oy);
		Image image = gameObject.AddComponent<Image>();
		image.sprite = sp;
		image.color = col;
		image.raycastTarget = false;
		if (sp != null)
		{
			image.type = Image.Type.Simple;
		}
		return gameObject;
	}

	private static GameObject Btn(string name, GameObject parent, float ax, float ay, float w, float h, float ox, float oy, Sprite sp, Color bg, string label)
	{
		GameObject gameObject = Child(name, parent);
		RTRect(gameObject.AddComponent<RectTransform>(), ax, ay, w, h, ox, oy);
		Image image = gameObject.AddComponent<Image>();
		image.sprite = sp;
		image.color = ((sp != null) ? Color.white : bg);
		if (sp != null)
		{
			image.type = Image.Type.Simple;
		}
		StyleBtn(gameObject.AddComponent<Button>());
		if (!string.IsNullOrEmpty(label))
		{
			TMPStretch("Label", gameObject, label, 22f, TextAlignmentOptions.Center).color = ((sp != null) ? Color.white : new Color(0.1f, 0.05f, 0f, 1f));
		}
		return gameObject;
	}

	private static TextMeshProUGUI TMPStretch(string name, GameObject parent, string text, float size, TextAlignmentOptions align)
	{
		GameObject gameObject = Child(name, parent);
		RTStretch(gameObject.AddComponent<RectTransform>());
		TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
		textMeshProUGUI.text = text;
		textMeshProUGUI.fontSize = size;
		textMeshProUGUI.alignment = align;
		textMeshProUGUI.enableWordWrapping = false;
		return textMeshProUGUI;
	}

	private static TextMeshProUGUI TMPRect(string name, GameObject parent, float ax, float ay, float w, float h, float ox, float oy, string text, float size, TextAlignmentOptions align)
	{
		GameObject gameObject = Child(name, parent);
		RTRect(gameObject.AddComponent<RectTransform>(), ax, ay, w, h, ox, oy);
		TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
		textMeshProUGUI.text = text;
		textMeshProUGUI.fontSize = size;
		textMeshProUGUI.alignment = align;
		textMeshProUGUI.enableWordWrapping = false;
		textMeshProUGUI.overflowMode = TextOverflowModes.Ellipsis;
		return textMeshProUGUI;
	}

	private static GameObject Dimmer(string name, GameObject parent)
	{
		GameObject gameObject = Child(name, parent);
		RTStretch(gameObject.AddComponent<RectTransform>());
		Image image = gameObject.AddComponent<Image>();
		image.color = C_DIMMER;
		image.raycastTarget = true;
		return gameObject;
	}

	private static GameObject TopBar(string name, GameObject parent, float h, Color col)
	{
		GameObject gameObject = Child(name, parent);
		RectTransform rectTransform = gameObject.AddComponent<RectTransform>();
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 1f);
		rectTransform.sizeDelta = new Vector2(0f, h);
		rectTransform.anchoredPosition = Vector2.zero;
		gameObject.AddComponent<Image>().color = col;
		return gameObject;
	}

	private static GameObject BotBar(string name, GameObject parent, float h, Color col)
	{
		GameObject gameObject = Child(name, parent);
		RectTransform rectTransform = gameObject.AddComponent<RectTransform>();
		rectTransform.anchorMin = new Vector2(0f, 0f);
		rectTransform.anchorMax = new Vector2(1f, 0f);
		rectTransform.pivot = new Vector2(0.5f, 0f);
		rectTransform.sizeDelta = new Vector2(0f, h);
		rectTransform.anchoredPosition = Vector2.zero;
		gameObject.AddComponent<Image>().color = col;
		return gameObject;
	}

	private static Toggle BuildToggle(string name, GameObject parent, float ax, float ay, float w, float h, float ox, float oy)
	{
		GameObject gameObject = Child(name, parent);
		RTRect(gameObject.AddComponent<RectTransform>(), ax, ay, w, h, ox, oy);
		GameObject gameObject2 = ImgStretch("Background", gameObject, null, new Color(0.2f, 0.2f, 0.2f, 1f));
		GameObject gameObject3 = ImgStretch("Checkmark", gameObject2, Sp("Settings/toggle_on"), Color.white);
		Toggle toggle = gameObject.AddComponent<Toggle>();
		toggle.targetGraphic = gameObject2.GetComponent<Image>();
		toggle.graphic = gameObject3.GetComponent<Image>();
		toggle.isOn = true;
		return toggle;
	}

	private static void StyleBtn(Button b)
	{
		ColorBlock defaultColorBlock = ColorBlock.defaultColorBlock;
		defaultColorBlock.normalColor = Color.white;
		defaultColorBlock.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
		defaultColorBlock.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
		defaultColorBlock.selectedColor = Color.white;
		defaultColorBlock.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
		defaultColorBlock.colorMultiplier = 1f;
		defaultColorBlock.fadeDuration = 0.1f;
		b.colors = defaultColorBlock;
		b.transition = Selectable.Transition.ColorTint;
	}

	[MenuItem("Slidoo/Fix Sprite Import Types")]
	public static void FixSpriteImportTypes()
	{
		string[] array = AssetDatabase.FindAssets("t:Texture2D", new string[1] { "Assets/UI/Sprites" });
		int num = 0;
		string[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			TextureImporter textureImporter = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(array2[i])) as TextureImporter;
			if (!(textureImporter == null) && textureImporter.textureType != TextureImporterType.Sprite)
			{
				textureImporter.textureType = TextureImporterType.Sprite;
				textureImporter.spriteImportMode = SpriteImportMode.Single;
				textureImporter.SaveAndReimport();
				num++;
			}
		}
		AssetDatabase.Refresh();
		Debug.Log($"<color=cyan>[SlidooSceneBuilder] Fixed {num} sprite import types.</color>");
	}

	private static Sprite Sp(string sub, string sliceName = null)
	{
		string text = "Assets/UI/Sprites/" + sub + ".png";
		TextureImporter textureImporter = AssetImporter.GetAtPath(text) as TextureImporter;
		if (textureImporter != null && textureImporter.textureType != TextureImporterType.Sprite)
		{
			textureImporter.textureType = TextureImporterType.Sprite;
			textureImporter.spriteImportMode = SpriteImportMode.Single;
			textureImporter.SaveAndReimport();
		}
		Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(text);
		if (sliceName != null && textureImporter != null && textureImporter.spriteImportMode == SpriteImportMode.Multiple)
		{
			sprite = Array.Find(AssetDatabase.LoadAllAssetsAtPath(text), (UnityEngine.Object asset) => asset is Sprite && asset.name == sliceName) as Sprite;
		}
		if (sprite == null)
		{
			Debug.LogWarning("[Builder] Missing sprite: " + text);
		}
		return sprite;
	}

	private static void Set(object obj, string field, object value)
	{
		FieldInfo field2 = obj.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
		if (field2 != null)
		{
			field2.SetValue(obj, value);
		}
		else
		{
			Debug.LogWarning("[Builder] Field not found: " + obj.GetType().Name + "." + field);
		}
	}
}
