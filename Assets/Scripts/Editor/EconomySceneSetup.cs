using System;
using System.IO;
using System.Linq;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class EconomySceneSetup
{
	private static readonly Color Brown = new Color(0.19f, 0.075f, 0.025f, 1f);

	private static readonly Color Gold = new Color(0.8f, 0.4f, 0.075f, 1f);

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

	[MenuItem("Slidoo/Setup Currency and Powerups")]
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
			SerializedProperty serializedProperty = serializedObject.FindProperty("economyPopup");
			GameObject gameObject = Get<GameObject>(uIManager, "gameplayScreen");
			if (gameObject != null)
			{
				SetupBottomBar(gameObject.GetComponent<GameplayUI>());
			}
			if (serializedProperty.objectReferenceValue != null && gameObject != null)
			{
				BindCoinEntry(gameObject.transform);
			}
			if (serializedProperty.objectReferenceValue != null)
			{
				RestoreOriginalShop((EconomyPopupUI)serializedProperty.objectReferenceValue);
				SeparateSpin(uIManager, (EconomyPopupUI)serializedProperty.objectReferenceValue);
				ExtendShop((EconomyPopupUI)serializedProperty.objectReferenceValue);
				SetupCosmeticCards((EconomyPopupUI)serializedProperty.objectReferenceValue, gameObject);
				continue;
			}
			GameObject gameObject2 = Get<GameObject>(uIManager, "settingsPopup");
			if (gameObject2 == null)
			{
				continue;
			}
			EconomyPopupUI shop = (EconomyPopupUI)(serializedProperty.objectReferenceValue = BuildPopup(gameObject2.transform.parent));
			serializedObject.ApplyModifiedProperties();
			GameObject gameObject3 = Get<GameObject>(uIManager, "mainMenuScreen");
			GameObject gameObject4 = Get<GameObject>(uIManager, "modeSelectScreen");
			GameObject gameObject5 = Get<GameObject>(uIManager, "gameplayScreen");
			if (gameObject3 != null)
			{
				AddEntry(gameObject3.transform, 0.5f, 0.12f);
			}
			if (gameObject4 != null)
			{
				AddEntry(gameObject4.transform, 0.8f, 0.94f);
			}
			if (gameObject5 != null)
			{
				if (!BindCoinEntry(gameObject5.transform))
				{
					AddEntry(gameObject5.transform, 0.85f, 0.84f);
				}
				SetupGameplay(gameObject5.GetComponent<GameplayUI>());
				SetupCosmetics(gameObject5);
			}
			GameObject gameObject6 = Get<GameObject>(uIManager, "winPopup");
			if (gameObject6 != null)
			{
				WinPopupUI component = gameObject6.GetComponent<WinPopupUI>();
				Transform transform = gameObject6.transform.Find("Panel");
				if (component != null && transform != null)
				{
					Set(component, "coinsRewardText", Text("CoinsReward", transform, 0f, -115f, 400f, 50f, "+0 coins", 30f));
				}
			}
			BoardManager boardManager = UnityEngine.Object.FindFirstObjectByType<BoardManager>(FindObjectsInactive.Include);
			if (boardManager != null)
			{
				Set(boardManager, "hintOutline", SpriteAt("Generated/Tutorial/hint_tile_outline"));
			}
			SeparateSpin(uIManager, shop);
			ExtendShop(shop);
			if (gameObject5 != null)
			{
				SetupBottomBar(gameObject5.GetComponent<GameplayUI>());
			}
			EditorSceneManager.MarkSceneDirty(uIManager.gameObject.scene);
			Debug.Log("[SLIDOO] Currency UI installed. Save the open scene. Prices and daily allowances are editable on SaveManager.");
		}
	}

	[MenuItem("Slidoo/Setup Shop Cosmetic Cards")]
	public static void SetupShopCards()
	{
		if (EditorApplication.isPlayingOrWillChangePlaymode)
		{
			return;
		}
		UIManager[] array = UnityEngine.Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (UIManager target in array)
		{
			EconomyPopupUI economyPopupUI = Get<EconomyPopupUI>(target, "economyPopup");
			if (economyPopupUI != null)
			{
				SetupCosmeticCards(economyPopupUI, Get<GameObject>(target, "gameplayScreen"));
			}
		}
	}

	private static void SetupCosmeticCards(EconomyPopupUI shop, GameObject gameplay)
	{
		Sprite sprite = SpriteAt("Glossy Golden Star Coin");
		if (sprite != null && Get<Sprite>(shop, "cosmeticCoinSprite") != sprite)
		{
			Set(shop, "cosmeticCoinSprite", sprite);
			EditorSceneManager.MarkSceneDirty(shop.gameObject.scene);
		}
		SyncCosmeticCatalog(shop, gameplay);
		GameObject gameObject = Get<GameObject>(shop, "cosmeticsPage");
		if (gameObject == null || gameObject.transform.Find("CosmeticCards") != null)
		{
			return;
		}
		Button button = Get<Button>(shop, "backButton");
		GameplayCosmetics cosmetics = ((gameplay != null) ? gameplay.GetComponent<GameplayCosmetics>() : null);
		foreach (Transform item in gameObject.transform)
		{
			if (button == null || item != button.transform)
			{
				Undo.RecordObject(item.gameObject, "Hide old cosmetics layout");
				item.gameObject.SetActive(value: false);
			}
		}
		RectTransform rectTransform = Rect("CosmeticCards", gameObject.transform, 0f, 0f, 900f, 1100f);
		Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Create cosmetic card tabs");
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
		rectTransform.offsetMin = offsetMin;
		Button button2 = Button("BoardsTab", rectTransform, -200f, 440f, 360f, 70f, "Boards");
		Button button3 = Button("BackgroundsTab", rectTransform, 200f, 440f, 360f, 70f, "Backgrounds");
		GameObject gameObject2 = BuildCosmeticGrid(rectTransform, shop, cosmetics, frames: true);
		GameObject gameObject3 = BuildCosmeticGrid(rectTransform, shop, cosmetics, frames: false);
		UnityEventTools.AddBoolPersistentListener(button2.onClick, gameObject2.SetActive, argument: true);
		UnityEventTools.AddBoolPersistentListener(button2.onClick, gameObject3.SetActive, argument: false);
		UnityEventTools.AddBoolPersistentListener(button3.onClick, gameObject3.SetActive, argument: true);
		UnityEventTools.AddBoolPersistentListener(button3.onClick, gameObject2.SetActive, argument: false);
		gameObject2.SetActive(value: true);
		gameObject3.SetActive(value: false);
		if (button != null)
		{
			button.transform.SetAsLastSibling();
		}
		EditorSceneManager.MarkSceneDirty(gameObject.scene);
	}

	private static void SyncCosmeticCatalog(EconomyPopupUI shop, GameObject gameplay)
	{
		GameObject gameObject = Get<GameObject>(shop, "cosmeticsPage");
		GameplayCosmetics gameplayCosmetics = ((gameplay != null) ? gameplay.GetComponent<GameplayCosmetics>() : null);
		if (gameObject == null || gameplayCosmetics == null)
		{
			return;
		}
		string[] array = CosmeticPaths("Assets/UI/Sprites/frame and bg/frames", new string[3] { "Cartoon Rock and Moss Frame", "Autumn Leaf Frame with Transparent Center", "Colorful Candy Cookie Game Frame" });
		string[] array2 = CosmeticPaths("Assets/UI/Sprites/frame and bg/bg", new string[2] { "beach", "summer" });
		if (array.Length == 0 || array2.Length == 0)
		{
			return;
		}
		string text = string.Join("|", array.Concat(array2));
		SerializedObject serializedObject = new SerializedObject(shop);
		if (serializedObject.FindProperty("cosmeticCatalogSignature").stringValue == text)
		{
			return;
		}
		Sprite[] array3 = array.Select(LoadCosmeticSprite).ToArray();
		Sprite[] array4 = array2.Select(LoadCosmeticSprite).ToArray();
		if (array3.Any((Sprite x) => x == null) || array4.Any((Sprite x) => x == null))
		{
			Debug.LogError("Shop catalog: an image could not be imported as a sprite.");
			return;
		}
		SetArray(gameplayCosmetics, "frames", array3);
		SetArray(gameplayCosmetics, "backgrounds", array4);
		bool[] array5 = new bool[2] { true, false };
		foreach (bool flag in array5)
		{
			string text2 = (flag ? "frameButtons" : "backgroundButtons");
			string name = (flag ? "frameLabels" : "backgroundLabels");
			string[] array6 = (flag ? array : array2);
			serializedObject.Update();
			SerializedProperty serializedProperty = serializedObject.FindProperty(text2);
			Button[] array7 = new Button[array6.Length + 1];
			TMP_Text[] array8 = new TMP_Text[array7.Length];
			for (int num2 = 0; num2 < array7.Length; num2++)
			{
				array7[num2] = ((num2 < serializedProperty.arraySize) ? (serializedProperty.GetArrayElementAtIndex(num2).objectReferenceValue as Button) : null);
				if (array7[num2] == null)
				{
					array7[num2] = Button((flag ? "Frame_" : "Background_") + num2, gameObject.transform, 0f, 0f, 340f, 95f, "");
				}
				array8[num2] = array7[num2].GetComponentInChildren<TMP_Text>(includeInactive: true);
			}
			SetArray(shop, text2, array7);
			SetArray(shop, name, array8);
			serializedObject.Update();
			SerializedProperty serializedProperty2 = serializedObject.FindProperty(flag ? "FrameNames" : "BackgroundNames");
			serializedProperty2.arraySize = array7.Length;
			serializedProperty2.GetArrayElementAtIndex(0).stringValue = (flag ? "Classic" : "Default");
			for (int num3 = 0; num3 < array6.Length; num3++)
			{
				serializedProperty2.GetArrayElementAtIndex(num3 + 1).stringValue = Path.GetFileNameWithoutExtension(array6[num3]);
			}
			serializedObject.ApplyModifiedPropertiesWithoutUndo();
			SaveManager[] array9 = UnityEngine.Object.FindObjectsByType<SaveManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			foreach (SaveManager saveManager in array9)
			{
				SerializedObject serializedObject2 = new SerializedObject(saveManager);
				SerializedProperty serializedProperty3 = serializedObject2.FindProperty("economyConfig").FindPropertyRelative(flag ? "framePrices" : "backgroundPrices");
				int arraySize = serializedProperty3.arraySize;
				serializedProperty3.arraySize = Math.Max(arraySize, array6.Length);
				for (int num5 = arraySize; num5 < array6.Length; num5++)
				{
					serializedProperty3.GetArrayElementAtIndex(num5).intValue = (flag ? 15000 : 15000);
				}
				serializedObject2.ApplyModifiedPropertiesWithoutUndo();
				EditorUtility.SetDirty(saveManager);
			}
		}
		Transform transform = gameObject.transform.Find("CosmeticCards");
		if (transform != null)
		{
			Undo.RecordObject(transform.gameObject, "Archive old catalog view");
			transform.name = "PreviousCosmeticCards";
			transform.gameObject.SetActive(value: false);
		}
		serializedObject.Update();
		serializedObject.FindProperty("cosmeticCatalogSignature").stringValue = text;
		serializedObject.ApplyModifiedPropertiesWithoutUndo();
		EditorUtility.SetDirty(shop);
		EditorSceneManager.MarkSceneDirty(gameObject.scene);
	}

	private static string[] CosmeticPaths(string folder, string[] first)
	{
		if (!AssetDatabase.IsValidFolder(folder))
		{
			return new string[0];
		}
		return AssetDatabase.FindAssets("t:Texture2D", new string[1] { folder }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(delegate(string path)
		{
			int num = Array.IndexOf(first, Path.GetFileNameWithoutExtension(path));
			return (num >= 0) ? num : first.Length;
		})
			.ThenBy((string path) => path, StringComparer.Ordinal)
			.ToArray();
	}

	private static Sprite LoadCosmeticSprite(string path)
	{
		TextureImporter textureImporter = AssetImporter.GetAtPath(path) as TextureImporter;
		if (textureImporter != null && textureImporter.textureType != TextureImporterType.Sprite)
		{
			textureImporter.textureType = TextureImporterType.Sprite;
			textureImporter.spriteImportMode = SpriteImportMode.Single;
			textureImporter.SaveAndReimport();
		}
		return (from s in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
			orderby s.rect.width * s.rect.height descending
			select s).FirstOrDefault();
	}

	private static GameObject BuildCosmeticGrid(Transform parent, EconomyPopupUI shop, GameplayCosmetics cosmetics, bool frames)
	{
		RectTransform rectTransform = Rect(frames ? "BoardsScroll" : "BackgroundsScroll", parent, 0f, -10f, 800f, 780f);
		rectTransform.gameObject.AddComponent<Image>().color = new Color(1f, 0.9f, 0.7f, 0.12f);
		rectTransform.gameObject.AddComponent<RectMask2D>();
		RectTransform rectTransform2 = Rect("Content", rectTransform, 0f, 0f, 800f, 0f);
		rectTransform2.anchorMin = new Vector2(0f, 1f);
		rectTransform2.anchorMax = new Vector2(1f, 1f);
		rectTransform2.pivot = new Vector2(0.5f, 1f);
		rectTransform2.sizeDelta = Vector2.zero;
		GridLayoutGroup gridLayoutGroup = rectTransform2.gameObject.AddComponent<GridLayoutGroup>();
		gridLayoutGroup.cellSize = new Vector2(370f, 430f);
		gridLayoutGroup.spacing = new Vector2(20f, 20f);
		gridLayoutGroup.padding = new RectOffset(20, 20, 20, 20);
		gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
		gridLayoutGroup.constraintCount = 2;
		rectTransform2.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		ScrollRect scrollRect = rectTransform.gameObject.AddComponent<ScrollRect>();
		scrollRect.viewport = rectTransform;
		scrollRect.content = rectTransform2;
		scrollRect.horizontal = false;
		scrollRect.vertical = true;
		scrollRect.movementType = ScrollRect.MovementType.Clamped;
		scrollRect.scrollSensitivity = 35f;
		SerializedObject serializedObject = new SerializedObject(shop);
		SerializedProperty serializedProperty = serializedObject.FindProperty(frames ? "frameButtons" : "backgroundButtons");
		SerializedProperty serializedProperty2 = serializedObject.FindProperty(frames ? "frameLabels" : "backgroundLabels");
		SerializedObject serializedObject2 = ((cosmetics != null) ? new SerializedObject(cosmetics) : null);
		for (int i = 0; i < serializedProperty.arraySize; i++)
		{
			Button button = serializedProperty.GetArrayElementAtIndex(i).objectReferenceValue as Button;
			if (button == null)
			{
				continue;
			}
			RectTransform rectTransform3 = Rect("Card_" + i, rectTransform2, 0f, 0f, 370f, 430f);
			rectTransform3.gameObject.AddComponent<Image>().color = new Color(0.46f, 0.22f, 0.07f);
			Sprite sprite = null;
			if (serializedObject2 != null)
			{
				if (i == 0)
				{
					sprite = serializedObject2.FindProperty(frames ? "defaultFrame" : "defaultBackground").objectReferenceValue as Sprite;
				}
				else
				{
					SerializedProperty serializedProperty3 = serializedObject2.FindProperty(frames ? "frames" : "backgrounds");
					if (i - 1 < serializedProperty3.arraySize)
					{
						sprite = serializedProperty3.GetArrayElementAtIndex(i - 1).objectReferenceValue as Sprite;
					}
				}
			}
			Image image = Rect("Preview", rectTransform3, 0f, 45f, 330f, 300f).gameObject.AddComponent<Image>();
			image.sprite = sprite;
			image.preserveAspect = true;
			image.raycastTarget = false;
			image.enabled = sprite != null;
			if (sprite == null)
			{
				Text("MissingPreview", rectTransform3, 0f, 45f, 300f, 100f, "Preview unavailable", 25f);
			}
			Undo.SetTransformParent(button.transform, rectTransform3, "Move cosmetic purchase button");
			Undo.RecordObject(button.gameObject, "Show purchase button");
			button.gameObject.SetActive(value: true);
			RectTransform obj = (RectTransform)button.transform;
			Undo.RecordObject(obj, "Fit card action");
			Vector2 vector = (obj.pivot = new Vector2(0.5f, 0.5f));
			Vector2 anchorMin = (obj.anchorMax = vector);
			obj.anchorMin = anchorMin;
			obj.anchoredPosition = new Vector2(0f, -155f);
			obj.sizeDelta = new Vector2(340f, 95f);
			obj.localScale = Vector3.one;
			TMP_Text tMP_Text = serializedProperty2.GetArrayElementAtIndex(i).objectReferenceValue as TMP_Text;
			foreach (Transform item in button.transform)
			{
				if (tMP_Text == null || item != tMP_Text.transform)
				{
					Undo.RecordObject(item.gameObject, "Hide legacy thumbnail");
					item.gameObject.SetActive(value: false);
				}
			}
			if (tMP_Text != null)
			{
				Undo.RecordObject(tMP_Text.rectTransform, "Fit price label");
				Undo.RecordObject(tMP_Text, "Fit price text");
				tMP_Text.rectTransform.anchorMin = Vector2.zero;
				tMP_Text.rectTransform.anchorMax = Vector2.one;
				tMP_Text.rectTransform.offsetMin = new Vector2(12f, 8f);
				tMP_Text.rectTransform.offsetMax = new Vector2(-12f, -8f);
				tMP_Text.enableAutoSizing = true;
				tMP_Text.fontSizeMin = 20f;
				tMP_Text.fontSizeMax = 28f;
				tMP_Text.textWrappingMode = TextWrappingModes.Normal;
				tMP_Text.alignment = TextAlignmentOptions.Center;
			}
		}
		return rectTransform.gameObject;
	}

	private static void SetupBottomBar(GameplayUI ui)
	{
		if (ui == null)
		{
			return;
		}
		SerializedObject serializedObject = new SerializedObject(ui);
		SerializedProperty serializedProperty = serializedObject.FindProperty("levelNumberFormat");
		if (serializedProperty.stringValue == "{0}")
		{
			serializedProperty.stringValue = "Level {0}";
			serializedObject.ApplyModifiedProperties();
		}
		RawImage rawImage = Get<RawImage>(ui, "previewImage");
		GameObject gameObject = Get<GameObject>(ui, "previewPanel");
		if (rawImage != null && gameObject != null && gameObject.transform.IsChildOf(rawImage.transform))
		{
			Set(ui, "previewPanel", rawImage.gameObject);
		}
		if (rawImage != null)
		{
			Graphic[] componentsInChildren = rawImage.GetComponentsInChildren<Graphic>(includeInactive: true);
			foreach (Graphic obj in componentsInChildren)
			{
				Undo.RecordObject(obj, "Preview input");
				obj.raycastTarget = false;
			}
		}
		string[] array = new string[5] { "undo", "preview", "hint", "swap", "fix" };
		foreach (string name in array)
		{
			Transform transform = ui.GetComponentsInChildren<Transform>(includeInactive: true).FirstOrDefault((Transform t) => t.name.Equals("btn_" + name, StringComparison.OrdinalIgnoreCase));
			if (transform == null)
			{
				continue;
			}
			if (name == "preview")
			{
				PreviewHoldButton previewHoldButton = transform.GetComponent<PreviewHoldButton>();
				if (previewHoldButton == null)
				{
					previewHoldButton = Undo.AddComponent<PreviewHoldButton>(transform.gameObject);
				}
				Set(ui, "previewButton", previewHoldButton);
			}
			else
			{
				Button button = transform.GetComponent<Button>();
				if (button == null)
				{
					button = Undo.AddComponent<Button>(transform.gameObject);
				}
				button.targetGraphic = transform.GetComponent<Image>();
				Set(ui, name + "Button", button);
			}
			Image component = transform.GetComponent<Image>();
			if (component != null)
			{
				component.raycastTarget = true;
			}
			Transform transform2 = transform.Find("CountBadge");
			if (transform2 == null)
			{
				Transform transform3 = transform.Find("Uses");
				if (transform3 != null)
				{
					Undo.RecordObject(transform3.gameObject, "Replace old count");
					transform3.gameObject.SetActive(value: false);
				}
				RectTransform rectTransform = Rect("CountBadge", transform, 0f, 0f, 0f, 0f);
				Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Add powerup badge");
				rectTransform.anchorMin = new Vector2(0.72f, 0.72f);
				rectTransform.anchorMax = new Vector2(1.12f, 1.12f);
				Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
				rectTransform.offsetMin = offsetMin;
				Sprite builtinExtraResource = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
				Image image = rectTransform.gameObject.AddComponent<Image>();
				image.sprite = builtinExtraResource;
				image.color = new Color(0.95f, 0.9f, 0.67f);
				image.raycastTarget = false;
				RectTransform rectTransform2 = Rect("Green", rectTransform, 0f, 0f, 0f, 0f);
				rectTransform2.anchorMin = new Vector2(0.09f, 0.09f);
				rectTransform2.anchorMax = new Vector2(0.91f, 0.91f);
				Image image2 = rectTransform2.gameObject.AddComponent<Image>();
				image2.sprite = builtinExtraResource;
				image2.color = new Color(0.2f, 0.4f, 0.08f);
				image2.raycastTarget = false;
				TMP_Text tMP_Text = Text("Count", rectTransform2, 0f, 0f, 0f, 0f, "0", 36f);
				tMP_Text.rectTransform.anchorMin = Vector2.zero;
				tMP_Text.rectTransform.anchorMax = Vector2.one;
				tMP_Text.enableAutoSizing = true;
				tMP_Text.fontSizeMin = 8f;
				tMP_Text.fontSizeMax = 48f;
				tMP_Text.fontStyle = FontStyles.Bold;
				transform2 = rectTransform;
			}
			Set(ui, name + "CountText", transform2.GetComponentInChildren<TMP_Text>(includeInactive: true));
		}
		EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
	}

	private static void RestoreOriginalShop(EconomyPopupUI shop)
	{
		GameObject gameObject = Get<GameObject>(shop, "cosmeticsPage");
		if (gameObject == null)
		{
			return;
		}
		Transform transform = gameObject.transform.Find("ShopScroll");
		if (transform == null)
		{
			return;
		}
		Undo.SetCurrentGroupName("Restore original shop layout");
		SerializedObject serializedObject = new SerializedObject(shop);
		string[] array = new string[2] { "frameButtons", "backgroundButtons" };
		foreach (string text in array)
		{
			SerializedProperty serializedProperty = serializedObject.FindProperty(text);
			bool flag = text == "frameButtons";
			for (int j = 0; j < serializedProperty.arraySize; j++)
			{
				Button button = serializedProperty.GetArrayElementAtIndex(j).objectReferenceValue as Button;
				if (!(button == null))
				{
					float y = (flag ? (355 - 110 * j) : (-155 - 95 * j));
					RectTransform obj = (RectTransform)button.transform;
					Undo.SetTransformParent(obj, gameObject.transform, "Restore shop row");
					Undo.RecordObject(obj, "Restore row bounds");
					Vector2 vector = (obj.pivot = new Vector2(0.5f, 0.5f));
					Vector2 anchorMin = (obj.anchorMax = vector);
					obj.anchorMin = anchorMin;
					obj.anchoredPosition = new Vector2(70f, y);
					obj.sizeDelta = new Vector2(610f, flag ? 80 : 75);
					TMP_Text componentInChildren = button.GetComponentInChildren<TMP_Text>(includeInactive: true);
					if (componentInChildren != null)
					{
						Undo.RecordObject(componentInChildren.rectTransform, "Restore label bounds");
						RectTransform rectTransform = componentInChildren.rectTransform;
						anchorMin = (componentInChildren.rectTransform.anchorMax = new Vector2(0.5f, 0.5f));
						rectTransform.anchorMin = anchorMin;
						componentInChildren.rectTransform.anchoredPosition = Vector2.zero;
						componentInChildren.rectTransform.sizeDelta = new Vector2(600f, flag ? 72 : 67);
					}
				}
			}
		}
		Image[] array2 = (from x in gameObject.GetComponentsInChildren<Image>(includeInactive: true)
			where x.name == "Preview"
			select x).ToArray();
		for (int num = 0; num < array2.Length; num++)
		{
			RectTransform rectTransform2 = array2[num].rectTransform;
			Undo.SetTransformParent(rectTransform2, gameObject.transform, "Restore original preview");
			Undo.RecordObject(rectTransform2, "Restore preview bounds");
			Vector2 vector = (rectTransform2.pivot = new Vector2(0.5f, 0.5f));
			Vector2 anchorMin = (rectTransform2.anchorMax = vector);
			rectTransform2.anchorMin = anchorMin;
			rectTransform2.anchoredPosition = new Vector2(-330f, (num < 4) ? (355 - 110 * num) : (-155 - 95 * (num - 4)));
			rectTransform2.sizeDelta = new Vector2(90f, (num < 4) ? 90 : 80);
		}
		foreach (TMP_Text item in from x in gameObject.GetComponentsInChildren<TMP_Text>(includeInactive: true)
			where x.name == "FramesTitle" || x.name == "BackgroundTitle"
			select x)
		{
			Undo.SetTransformParent(item.transform, gameObject.transform, "Restore section title");
			Undo.RecordObject(item.rectTransform, "Restore title bounds");
			RectTransform rectTransform3 = item.rectTransform;
			Vector2 anchorMin = (item.rectTransform.anchorMax = new Vector2(0.5f, 0.5f));
			rectTransform3.anchorMin = anchorMin;
			item.rectTransform.anchoredPosition = new Vector2(0f, (item.name == "FramesTitle") ? 445 : (-70));
			item.rectTransform.sizeDelta = new Vector2(700f, 45f);
		}
		Undo.RecordObject(transform.gameObject, "Disable failed shop layout");
		transform.gameObject.SetActive(value: false);
		Undo.RecordObject(transform.gameObject, "Archive failed shop layout");
		transform.name = "ShopScroll_Reverted";
		EditorSceneManager.MarkSceneDirty(gameObject.scene);
	}

	private static void ExtendShop(EconomyPopupUI shop)
	{
		SerializedProperty serializedProperty = new SerializedObject(shop).FindProperty("buyPowerupButtons");
		if (serializedProperty.arraySize >= 5)
		{
			return;
		}
		Transform transform = Get<GameObject>(shop, "rewardsPage").transform;
		Button[] array = new Button[5];
		TMP_Text[] array2 = new TMP_Text[5];
		for (int i = 0; i < 5; i++)
		{
			int num = i;
			object obj;
			if (i >= serializedProperty.arraySize)
			{
				Powerup powerup = (Powerup)i;
				obj = Button("Buy_" + powerup, transform, 0f, 0f, 700f, 90f, "");
			}
			else
			{
				obj = serializedProperty.GetArrayElementAtIndex(i).objectReferenceValue as Button;
			}
			array[num] = (Button)obj;
			RectTransform obj2 = (RectTransform)array[i].transform;
			Undo.RecordObject(obj2, "Arrange five powerups");
			obj2.anchoredPosition = new Vector2(0f, 270 - 130 * i);
			obj2.sizeDelta = new Vector2(700f, 90f);
			array2[i] = array[i].GetComponentInChildren<TMP_Text>();
		}
		SetArray(shop, "buyPowerupButtons", array);
		SetArray(shop, "buyPowerupLabels", array2);
		EditorSceneManager.MarkSceneDirty(shop.gameObject.scene);
	}

	private static void SeparateSpin(UIManager manager, EconomyPopupUI shop)
	{
		if (Get<EconomyPopupUI>(manager, "spinPopup") != null)
		{
			return;
		}
		RectTransform rectTransform = Rect("[ Popup_DailySpin ]", shop.transform.parent, 0f, 0f, 0f, 0f);
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
		rectTransform.offsetMin = offsetMin;
		rectTransform.gameObject.SetActive(value: false);
		rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
		Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Separate daily spin");
		RectTransform rectTransform2 = Rect("Panel", rectTransform, 0f, 0f, 900f, 1100f);
		rectTransform2.gameObject.AddComponent<Image>().color = Brown;
		Text("Title", rectTransform2, 0f, 465f, 700f, 65f, "Daily Spin", 44f);
		TMP_Text value = Text("Balance", rectTransform2, 0f, 390f, 700f, 55f, "", 34f);
		Button value2 = Button("Close", rectTransform2, 385f, 465f, 80f, 65f, "X");
		TMP_Text value3 = Text("Message", rectTransform2, 0f, -400f, 780f, 130f, "One free spin daily", 28f);
		RectTransform rectTransform3 = Get<RectTransform>(shop, "wheel");
		Button button = Get<Button>(shop, "spinButton");
		TMP_Text value4 = Get<TMP_Text>(shop, "spinLabel");
		RectTransform rectTransform4 = rectTransform3.parent.Find("Pointer") as RectTransform;
		Undo.SetTransformParent(rectTransform3, rectTransform2, "Move wheel to daily spin");
		rectTransform3.anchoredPosition = new Vector2(0f, 80f);
		Undo.SetTransformParent(button.transform, rectTransform2, "Move spin button");
		((RectTransform)button.transform).anchoredPosition = new Vector2(0f, -240f);
		if (rectTransform4 != null)
		{
			Undo.SetTransformParent(rectTransform4, rectTransform2, "Move spin pointer");
			rectTransform4.anchoredPosition = new Vector2(0f, 325f);
		}
		EconomyPopupUI economyPopupUI = rectTransform.gameObject.AddComponent<EconomyPopupUI>();
		SerializedObject serializedObject = new SerializedObject(economyPopupUI);
		serializedObject.FindProperty("spinOnly").boolValue = true;
		serializedObject.ApplyModifiedPropertiesWithoutUndo();
		Set(economyPopupUI, "panel", rectTransform2);
		Set(economyPopupUI, "wheel", rectTransform3);
		Set(economyPopupUI, "balanceText", value);
		Set(economyPopupUI, "messageText", value3);
		Set(economyPopupUI, "spinButton", button);
		Set(economyPopupUI, "spinLabel", value4);
		Set(economyPopupUI, "closeButton", value2);
		Set(manager, "spinPopup", economyPopupUI);
		Set(shop, "wheel", null);
		Set(shop, "spinButton", null);
		Set(shop, "spinLabel", null);
		Undo.RecordObject(shop.gameObject, "Rename shop");
		shop.name = "[ Popup_Shop ]";
		TMP_Text tMP_Text = shop.transform.Find("Panel/Title")?.GetComponent<TMP_Text>();
		if (tMP_Text != null)
		{
			Undo.RecordObject(tMP_Text, "Shop title");
			tMP_Text.text = "Shop";
		}
		TMP_Text componentInChildren = Get<Button>(shop, "backButton").GetComponentInChildren<TMP_Text>();
		Undo.RecordObject(componentInChildren, "Shop navigation label");
		componentInChildren.text = "Powerups";
		SerializedProperty serializedProperty = new SerializedObject(shop).FindProperty("buyPowerupButtons");
		for (int i = 0; i < serializedProperty.arraySize; i++)
		{
			RectTransform obj = (RectTransform)((Button)serializedProperty.GetArrayElementAtIndex(i).objectReferenceValue).transform;
			Undo.RecordObject(obj, "Arrange shop powerups");
			obj.anchoredPosition = new Vector2(0f, 220 - 180 * i);
			obj.sizeDelta = new Vector2(700f, 110f);
		}
		string[] array = new string[3] { "mainMenuScreen", "modeSelectScreen", "gameplayScreen" };
		foreach (string text in array)
		{
			GameObject gameObject = Get<GameObject>(manager, text);
			if (gameObject == null)
			{
				continue;
			}
			Transform transform = gameObject.transform.Find("Btn_ShopAndSpin");
			if (transform != null)
			{
				Undo.RecordObject(transform.gameObject, "Rename shop entry");
				transform.name = "Btn_Shop";
				TMP_Text tMP_Text2 = transform.Find("Label")?.GetComponent<TMP_Text>();
				if (tMP_Text2 != null)
				{
					Undo.RecordObject(tMP_Text2, "Shop label");
					tMP_Text2.text = "Shop";
				}
			}
			if (!(text == "gameplayScreen"))
			{
				Button button2 = Button("Btn_DailySpin", gameObject.transform, 0f, 0f, 240f, 75f, "Daily Spin");
				RectTransform obj2 = (RectTransform)button2.transform;
				offsetMin = (obj2.anchorMax = ((text == "mainMenuScreen") ? new Vector2(0.8f, 0.12f) : new Vector2(0.5f, 0.94f)));
				obj2.anchorMin = offsetMin;
				Undo.RegisterCreatedObjectUndo(button2.gameObject, "Add daily spin entry");
				SerializedObject serializedObject2 = new SerializedObject(button2.gameObject.AddComponent<EconomyEntryButton>());
				serializedObject2.FindProperty("opensSpin").boolValue = true;
				serializedObject2.ApplyModifiedPropertiesWithoutUndo();
			}
		}
		EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
		Debug.Log("[SLIDOO] Shop and Daily Spin separated. Save the open scene to keep the editable UI changes.");
	}

	private static void SetupGameplay(GameplayUI ui)
	{
		if (ui == null)
		{
			return;
		}
		Button button = FindOrCreatePowerup(ui.transform, "Btn_Undo", 0.22f, "Undo", "Boosters/btn_undo");
		Button button2 = FindOrCreatePowerup(ui.transform, "Btn_Hint", 0.78f, "Hint", "Boosters/btn_hint");
		Set(ui, "undoButton", button);
		Set(ui, "hintButton", button2);
		Set(ui, "undoCountText", Text("Uses", button.transform, 0f, -62f, 160f, 38f, "2", 26f));
		Set(ui, "hintCountText", Text("Uses", button2.transform, 0f, -62f, 160f, 38f, "0", 26f));
		PreviewHoldButton previewHoldButton = Get<PreviewHoldButton>(ui, "previewButton");
		if (previewHoldButton != null)
		{
			Set(ui, "previewCountText", Text("Uses", previewHoldButton.transform, 0f, -62f, 160f, 38f, "2", 26f));
			TMP_Text tMP_Text = previewHoldButton.transform.Find("Label")?.GetComponent<TMP_Text>();
			if (tMP_Text != null)
			{
				tMP_Text.raycastTarget = false;
			}
		}
		TMP_Text tMP_Text2 = Text("PowerupStatus", ui.transform, 0f, 0f, 840f, 50f, "", 26f);
		RectTransform rectTransform = tMP_Text2.rectTransform;
		Vector2 anchorMin = (tMP_Text2.rectTransform.anchorMax = new Vector2(0.5f, 0.12f));
		rectTransform.anchorMin = anchorMin;
		Set(ui, "powerupStatus", tMP_Text2);
	}

	private static Button FindOrCreatePowerup(Transform parent, string name, float x, string label, string spritePath)
	{
		Transform transform = parent.GetComponentsInChildren<Transform>(includeInactive: true).FirstOrDefault((Transform item) => item.name.Equals(name, StringComparison.OrdinalIgnoreCase));
		Button button;
		if (transform != null)
		{
			button = transform.GetComponent<Button>();
			if (button == null)
			{
				button = Undo.AddComponent<Button>(transform.gameObject);
			}
			Image component = transform.GetComponent<Image>();
			if (component != null)
			{
				component.raycastTarget = true;
				button.targetGraphic = component;
			}
		}
		else
		{
			button = Button(name, parent, 0f, 0f, 160f, 95f, label);
			RectTransform obj = (RectTransform)button.transform;
			Vector2 anchorMin = (obj.anchorMax = new Vector2(x, 0.055f));
			obj.anchorMin = anchorMin;
			Sprite sprite = SpriteAt(spritePath);
			if (sprite != null)
			{
				button.GetComponent<Image>().sprite = sprite;
				button.GetComponent<Image>().color = Color.white;
				button.GetComponentInChildren<TMP_Text>().text = "";
			}
		}
		return button;
	}

	private static void AddEntry(Transform parent, float x, float y)
	{
		Button button = Button("Btn_ShopAndSpin", parent, 0f, 0f, 240f, 75f, "Shop");
		RectTransform obj = (RectTransform)button.transform;
		Vector2 anchorMin = (obj.anchorMax = new Vector2(x, y));
		obj.anchorMin = anchorMin;
		Set(button.gameObject.AddComponent<EconomyEntryButton>(), "balanceText", Text("Balance", button.transform, 0f, -57f, 240f, 35f, "0 coins", 24f));
	}

	private static bool BindCoinEntry(Transform gameplay)
	{
		Transform transform = gameplay.GetComponentsInChildren<Transform>(includeInactive: true).FirstOrDefault((Transform item) => item.name.Equals("coin hud", StringComparison.OrdinalIgnoreCase));
		if (transform == null)
		{
			return false;
		}
		bool flag = false;
		if (transform.GetComponent<EconomyEntryButton>() == null)
		{
			EconomyEntryButton economyEntryButton = Undo.AddComponent<EconomyEntryButton>(transform.gameObject);
			Image component = transform.GetComponent<Image>();
			if (component != null)
			{
				Undo.RecordObject(component, "Enable coin HUD shop button");
				component.raycastTarget = true;
				economyEntryButton.GetComponent<Button>().targetGraphic = component;
			}
			flag = true;
		}
		Transform transform2 = gameplay.Find("Btn_ShopAndSpin");
		if (transform2 != null && transform2.gameObject.activeSelf && transform2.GetComponent<EconomyEntryButton>() != null)
		{
			Undo.RecordObject(transform2.gameObject, "Use coin HUD for shop");
			transform2.gameObject.SetActive(value: false);
			flag = true;
		}
		if (flag)
		{
			EditorSceneManager.MarkSceneDirty(gameplay.gameObject.scene);
		}
		return true;
	}

	private static void SetupCosmetics(GameObject gameplay)
	{
		Image image = gameplay.transform.Find("BoardArea/BoardFrame")?.GetComponent<Image>();
		Image image2 = gameplay.transform.Find("Bg")?.GetComponent<Image>();
		GameplayCosmetics gameplayCosmetics = gameplay.GetComponent<GameplayCosmetics>();
		if (gameplayCosmetics == null)
		{
			gameplayCosmetics = gameplay.AddComponent<GameplayCosmetics>();
		}
		Set(gameplayCosmetics, "boardFrame", image);
		Set(gameplayCosmetics, "background", image2);
		Set(gameplayCosmetics, "defaultFrame", (image != null) ? image.sprite : null);
		Set(gameplayCosmetics, "defaultBackground", (image2 != null) ? image2.sprite : null);
		SetArray(gameplayCosmetics, "frames", new Sprite[3]
		{
			SpriteAt("Generated/Frames/bamboo"),
			SpriteAt("Generated/Frames/flowers"),
			SpriteAt("Generated/Frames/candy")
		});
		SetArray(gameplayCosmetics, "backgrounds", new Sprite[2]
		{
			SpriteAt("Generated/Backgrounds/beach"),
			SpriteAt("Generated/Backgrounds/snow")
		});
	}

	private static EconomyPopupUI BuildPopup(Transform parent)
	{
		RectTransform rectTransform = Rect("[ Popup_Economy ]", parent, 0f, 0f, 0f, 0f);
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
		rectTransform.offsetMin = offsetMin;
		rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
		rectTransform.gameObject.SetActive(value: false);
		Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Add economy popup");
		RectTransform rectTransform2 = Rect("Panel", rectTransform, 0f, 0f, 900f, 1340f);
		rectTransform2.gameObject.AddComponent<Image>().color = Brown;
		Text("Title", rectTransform2, 0f, 610f, 700f, 65f, "Shop & Daily Spin", 44f);
		TMP_Text value = Text("Balance", rectTransform2, 0f, 535f, 700f, 55f, "", 34f);
		Button value2 = Button("Close", rectTransform2, 385f, 605f, 80f, 65f, "X");
		RectTransform rectTransform3 = Rect("Rewards", rectTransform2, 0f, 0f, 900f, 1100f);
		RectTransform rectTransform4 = Rect("Cosmetics", rectTransform2, 0f, 0f, 900f, 1100f);
		TMP_Text value3 = Text("Allowance", rectTransform3, 0f, 445f, 820f, 85f, "", 25f);
		RectTransform rectTransform5 = Rect("Wheel", rectTransform3, 0f, 140f, 470f, 470f);
		Sprite builtinExtraResource = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
		string[] array = new string[5] { "100\ncoins", "2\nUndo", "3\nPreview", "1\nHint", "Combo\n1 each" };
		Color[] array2 = new Color[5]
		{
			new Color(0.95f, 0.65f, 0.1f),
			new Color(0.3f, 0.65f, 0.2f),
			new Color(0.1f, 0.55f, 0.7f),
			new Color(0.65f, 0.3f, 0.65f),
			new Color(0.9f, 0.4f, 0.15f)
		};
		for (int i = 0; i < 5; i++)
		{
			RectTransform rectTransform6 = Rect("Segment_" + i, rectTransform5, 0f, 0f, 470f, 470f);
			rectTransform6.localEulerAngles = new Vector3(0f, 0f, -72 * i);
			Image image = rectTransform6.gameObject.AddComponent<Image>();
			image.sprite = builtinExtraResource;
			image.type = Image.Type.Filled;
			image.fillMethod = Image.FillMethod.Radial360;
			image.fillOrigin = 2;
			image.fillClockwise = true;
			image.fillAmount = 0.2f;
			image.color = array2[i];
			image.raycastTarget = false;
			float f = (float)(36 + 72 * i) * (MathF.PI / 180f);
			Text("Reward_" + i, rectTransform5, Mathf.Sin(f) * 145f, Mathf.Cos(f) * 145f, 140f, 75f, array[i], 27f);
		}
		Image image2 = Rect("Pointer", rectTransform3, 0f, 385f, 55f, 75f).gameObject.AddComponent<Image>();
		image2.sprite = SpriteAt("Generated/Wheel/pointer");
		image2.preserveAspect = true;
		image2.raycastTarget = false;
		Button button = Button("Spin", rectTransform3, 0f, -160f, 620f, 65f, "Free daily spin");
		TMP_Text value4 = Text("Message", rectTransform2, 0f, -555f, 800f, 80f, "", 26f);
		Button[] array3 = new Button[3];
		TMP_Text[] array4 = new TMP_Text[3];
		for (int j = 0; j < 3; j++)
		{
			int num = j;
			Powerup powerup = (Powerup)j;
			array3[num] = Button("Buy_" + powerup, rectTransform3, 0f, -255 - 80 * j, 700f, 65f, "");
			array4[j] = array3[j].GetComponentInChildren<TMP_Text>();
		}
		Button value5 = Button("Cosmetics", rectTransform3, 0f, -490f, 700f, 60f, "Frames & Backgrounds");
		Button value6 = Button("Back", rectTransform4, 0f, -470f, 700f, 65f, "Powerups & Spin");
		Button[] array5 = new Button[4];
		TMP_Text[] array6 = new TMP_Text[4];
		Text("FramesTitle", rectTransform4, 0f, 445f, 700f, 50f, "Board Frames", 32f);
		string[] array7 = new string[4] { "Gameplay/board_frame", "Generated/Frames/bamboo", "Generated/Frames/flowers", "Generated/Frames/candy" };
		for (int k = 0; k < 4; k++)
		{
			float y = 355 - 110 * k;
			array5[k] = Button("Frame_" + k, rectTransform4, 70f, y, 610f, 80f, "");
			array6[k] = array5[k].GetComponentInChildren<TMP_Text>();
			Thumbnail(rectTransform4, array7[k], -330f, y, 90f, 90f);
		}
		Text("BackgroundTitle", rectTransform4, 0f, -70f, 700f, 45f, "Backgrounds", 32f);
		string[] array8 = new string[3] { "Common/bg", "Generated/Backgrounds/beach", "Generated/Backgrounds/snow" };
		Button[] array9 = new Button[3];
		TMP_Text[] array10 = new TMP_Text[3];
		for (int l = 0; l < 3; l++)
		{
			float y2 = -155 - 95 * l;
			array9[l] = Button("Background_" + l, rectTransform4, 70f, y2, 610f, 75f, "");
			array10[l] = array9[l].GetComponentInChildren<TMP_Text>();
			Thumbnail(rectTransform4, array8[l], -330f, y2, 90f, 80f);
		}
		rectTransform4.gameObject.SetActive(value: false);
		EconomyPopupUI economyPopupUI = rectTransform.gameObject.AddComponent<EconomyPopupUI>();
		Set(economyPopupUI, "panel", rectTransform2);
		Set(economyPopupUI, "wheel", rectTransform5);
		Set(economyPopupUI, "balanceText", value);
		Set(economyPopupUI, "allowanceText", value3);
		Set(economyPopupUI, "messageText", value4);
		Set(economyPopupUI, "spinButton", button);
		Set(economyPopupUI, "spinLabel", button.GetComponentInChildren<TMP_Text>());
		Set(economyPopupUI, "closeButton", value2);
		Set(economyPopupUI, "cosmeticsButton", value5);
		Set(economyPopupUI, "backButton", value6);
		Set(economyPopupUI, "rewardsPage", rectTransform3.gameObject);
		Set(economyPopupUI, "cosmeticsPage", rectTransform4.gameObject);
		SetArray(economyPopupUI, "buyPowerupButtons", array3);
		SetArray(economyPopupUI, "buyPowerupLabels", array4);
		SetArray(economyPopupUI, "frameButtons", array5);
		SetArray(economyPopupUI, "frameLabels", array6);
		SetArray(economyPopupUI, "backgroundButtons", array9);
		SetArray(economyPopupUI, "backgroundLabels", array10);
		return economyPopupUI;
	}

	private static void Thumbnail(Transform parent, string path, float x, float y, float w, float h)
	{
		Image image = Rect("Preview", parent, x, y, w, h).gameObject.AddComponent<Image>();
		image.sprite = SpriteAt(path);
		image.preserveAspect = true;
		image.raycastTarget = false;
	}

	private static Sprite SpriteAt(string path)
	{
		return (from sprite in AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/" + path + ".png").OfType<Sprite>()
			orderby sprite.rect.width * sprite.rect.height descending
			select sprite).FirstOrDefault();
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
		image.color = Gold;
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		Text("Label", rectTransform, 0f, 0f, w - 12f, h - 8f, label, 28f);
		return button;
	}

	private static T Get<T>(UnityEngine.Object target, string name) where T : UnityEngine.Object
	{
		return new SerializedObject(target).FindProperty(name).objectReferenceValue as T;
	}

	private static void Set(UnityEngine.Object target, string name, UnityEngine.Object value)
	{
		SerializedObject serializedObject = new SerializedObject(target);
		serializedObject.FindProperty(name).objectReferenceValue = value;
		serializedObject.ApplyModifiedPropertiesWithoutUndo();
		EditorUtility.SetDirty(target);
	}

	private static void SetArray<T>(UnityEngine.Object target, string name, T[] values) where T : UnityEngine.Object
	{
		SerializedObject serializedObject = new SerializedObject(target);
		SerializedProperty serializedProperty = serializedObject.FindProperty(name);
		serializedProperty.arraySize = values.Length;
		for (int i = 0; i < values.Length; i++)
		{
			serializedProperty.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
		}
		serializedObject.ApplyModifiedPropertiesWithoutUndo();
		EditorUtility.SetDirty(target);
	}
}
