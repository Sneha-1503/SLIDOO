using System;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class PlayerProfileSetup
{
	[MenuItem("Slidoo/Setup Editable Profile and Settings")]
	public static void Install()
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
			PlayerProfileUI playerProfileUI = serializedObject.FindProperty("profilePopup").objectReferenceValue as PlayerProfileUI;
			if (playerProfileUI != null)
			{
				InstallProgress(playerProfileUI);
				InstallRankings(playerProfileUI);
				InstallAvatars(playerProfileUI);
				InstallAchievementPopup(playerProfileUI);
				InstallLogout(playerProfileUI);
			}
			GameObject gameObject = serializedObject.FindProperty("settingsPopup").objectReferenceValue as GameObject;
			if (gameObject == null || gameObject.GetComponent<ProfileSettingsLinks>() != null)
			{
				continue;
			}
			SettingsPopupUI component = gameObject.GetComponent<SettingsPopupUI>();
			if (!(component == null))
			{
				SerializedObject serializedObject2 = new SerializedObject(component);
				Toggle toggle = serializedObject2.FindProperty("soundToggle").objectReferenceValue as Toggle;
				Toggle toggle2 = serializedObject2.FindProperty("musicToggle").objectReferenceValue as Toggle;
				if (!(toggle == null) && !(toggle2 == null))
				{
					RectTransform rectTransform = (RectTransform)toggle2.transform.parent;
					Undo.RecordObject(rectTransform, "Extend editable settings");
					rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, Mathf.Max(940f, rectTransform.sizeDelta.y));
					Position(toggle.transform, 150f, 220f, 130f, 65f);
					Position(toggle2.transform, 150f, 110f, 130f, 65f);
					Position(rectTransform.Find("Lbl_Sound"), -120f, 220f, 240f, 65f);
					Position(rectTransform.Find("Lbl_Music"), -120f, 110f, 240f, 65f);
					Toggle toggle3 = UnityEngine.Object.Instantiate(toggle2, rectTransform);
					toggle3.name = "Toggle_Vibration";
					Undo.RegisterCreatedObjectUndo(toggle3.gameObject, "Add vibration setting");
					Position(toggle3.transform, 150f, 0f, 130f, 65f);
					Position(Label(rectTransform, "Lbl_Vibration", "Vibration", 0.05f, 0.38f, 0.55f, 0.46f).transform, -120f, 0f, 240f, 65f);
					serializedObject2.FindProperty("vibrationToggle").objectReferenceValue = toggle3;
					serializedObject2.ApplyModifiedProperties();
					component.ConfigureInputs();
					PlayerProfileUI playerProfileUI2 = CreateProfile(gameObject.transform.parent);
					serializedObject.FindProperty("profilePopup").objectReferenceValue = playerProfileUI2;
					serializedObject.ApplyModifiedProperties();
					ProfileSettingsLinks profileSettingsLinks = Undo.AddComponent<ProfileSettingsLinks>(gameObject);
					profileSettingsLinks.profilePopup = playerProfileUI2;
					profileSettingsLinks.profileButton = Button(rectTransform, "Btn_Profile", "Player Profile", 0.15f, 0.27f, 0.85f, 0.36f);
					profileSettingsLinks.privacyButton = Button(rectTransform, "Btn_Privacy", "Privacy Policy", 0.15f, 0.15f, 0.85f, 0.24f);
					profileSettingsLinks.message = Label(rectTransform, "PrivacyMessage", "", 0.08f, 0.04f, 0.92f, 0.13f);
					EditorUtility.SetDirty(profileSettingsLinks);
					EditorUtility.SetDirty(component);
					EditorSceneManager.MarkSceneDirty(gameObject.scene);
					Debug.Log("Editable profile/settings added. Save the scene; future setup runs preserve your layout.", gameObject);
				}
			}
		}
	}

	private static PlayerProfileUI CreateProfile(Transform parent)
	{
		RectTransform rectTransform = Node(parent, "[ Popup_Profile ]", 0f, 0f, 1f, 1f);
		rectTransform.gameObject.SetActive(value: false);
		rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
		Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Create editable profile");
		PlayerProfileUI playerProfileUI = rectTransform.gameObject.AddComponent<PlayerProfileUI>();
		RectTransform rectTransform2 = Node(rectTransform, "Panel", 0.08f, 0.08f, 0.92f, 0.92f);
		rectTransform2.gameObject.AddComponent<Image>().color = new Color(1f, 0.92f, 0.74f);
		Label(rectTransform2, "Title", "Player Profile", 0.08f, 0.88f, 0.92f, 0.96f);
		RectTransform rectTransform3 = Node(rectTransform2, "Avatar", 0.32f, 0.65f, 0.68f, 0.85f);
		AspectRatioFitter aspectRatioFitter = rectTransform3.gameObject.AddComponent<AspectRatioFitter>();
		aspectRatioFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
		aspectRatioFitter.aspectRatio = 1f;
		UnityEngine.Object.DestroyImmediate(aspectRatioFitter);
		RectTransform rectTransform4 = Node(rectTransform3, "Picture", 0f, 0f, 1f, 1f);
		AspectRatioFitter aspectRatioFitter2 = rectTransform4.gameObject.AddComponent<AspectRatioFitter>();
		aspectRatioFitter2.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
		aspectRatioFitter2.aspectRatio = 1f;
		playerProfileUI.avatar = rectTransform4.gameObject.AddComponent<RawImage>();
		playerProfileUI.avatar.raycastTarget = false;
		playerProfileUI.initials = Label(rectTransform4, "Initials", "P", 0f, 0f, 1f, 1f);
		Label(rectTransform2, "NameLabel", "Name (1–24 characters)", 0.08f, 0.58f, 0.92f, 0.64f);
		RectTransform rectTransform5 = Node(rectTransform2, "NameInput", 0.1f, 0.51f, 0.9f, 0.58f);
		rectTransform5.gameObject.AddComponent<Image>().color = Color.white;
		playerProfileUI.nameInput = rectTransform5.gameObject.AddComponent<TMP_InputField>();
		RectTransform rectTransform6 = Node(rectTransform5, "Text Area", 0.04f, 0.06f, 0.96f, 0.94f);
		rectTransform6.gameObject.AddComponent<RectMask2D>();
		playerProfileUI.nameInput.textViewport = rectTransform6;
		playerProfileUI.nameInput.textComponent = Label(rectTransform6, "Text", "", 0f, 0f, 1f, 1f);
		playerProfileUI.nameInput.placeholder = Label(rectTransform6, "Placeholder", "Your name", 0f, 0f, 1f, 1f);
		playerProfileUI.nameInput.lineType = TMP_InputField.LineType.SingleLine;
		playerProfileUI.accountEmail = Label(rectTransform2, "AccountEmail", "player@example.com", 0.1f, 0.466f, 0.9f, 0.508f);
		playerProfileUI.accountEmail.fontSizeMax = 32;
		playerProfileUI.accountEmail.fontSizeMin = 12;
		playerProfileUI.accountEmail.enableAutoSizing = true;
		playerProfileUI.accountEmail.raycastTarget = false;
		Label(rectTransform2, "AvatarLabel", "Choose avatar", 0.08f, 0.42f, 0.92f, 0.464f);
		playerProfileUI.avatarPresets = new Texture2D[4];
		playerProfileUI.avatarButtons = new Button[5];
		for (int i = 0; i < 5; i++)
		{
			float num = 0.06f + (float)i * 0.18f;
			Button button = Button(rectTransform2, "Avatar_" + i, (i == 0) ? "Google" : "", num, 0.3f, num + 0.16f, 0.41f);
			Outline outline = button.gameObject.AddComponent<Outline>();
			outline.effectColor = new Color(0.25f, 0.65f, 0.1f);
			outline.effectDistance = new Vector2(4f, 4f);
			playerProfileUI.avatarButtons[i] = button;
			if (i > 0)
			{
				playerProfileUI.avatarPresets[i - 1] = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/Puzzles/puzzle_{i:D2}.png");
				RawImage rawImage = Node(button.transform, "Picture", 0.08f, 0.08f, 0.92f, 0.92f).gameObject.AddComponent<RawImage>();
				rawImage.texture = playerProfileUI.avatarPresets[i - 1];
				rawImage.raycastTarget = false;
				AspectRatioFitter aspectRatioFitter3 = rawImage.gameObject.AddComponent<AspectRatioFitter>();
				aspectRatioFitter3.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
				aspectRatioFitter3.aspectRatio = 1f;
			}
		}
		playerProfileUI.status = Label(rectTransform2, "Status", "", 0.06f, 0.12f, 0.94f, 0.18f);
		playerProfileUI.closeButton = Button(rectTransform2, "Close", "Cancel", 0.08f, 0.03f, 0.46f, 0.11f);
		playerProfileUI.saveButton = Button(rectTransform2, "Save", "Save", 0.54f, 0.03f, 0.92f, 0.11f);
		InstallProgress(playerProfileUI);
		InstallRankings(playerProfileUI);
		InstallAvatars(playerProfileUI);
		InstallAchievementPopup(playerProfileUI);
		InstallLogout(playerProfileUI);
		return playerProfileUI;
	}

	private static void InstallLogout(PlayerProfileUI ui)
	{
		if (!(ui.logoutPopup != null))
		{
			Transform transform = ui.transform.Find("Panel");
			if (!(transform == null))
			{
				Undo.RecordObject(ui, "Wire editable sign out dialog");
				ui.signOutButton = Button(transform, "Btn_SignOut", "Sign Out", 0.3f, 0.012f, 0.7f, 0.08f);
				Undo.RegisterCreatedObjectUndo(ui.signOutButton.gameObject, "Add profile sign out");
				RectTransform rectTransform = Node(ui.transform, "LogoutPopup", 0f, 0f, 1f, 1f);
				Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Add logout confirmation");
				rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
				RectTransform rectTransform2 = Node(rectTransform, "Panel", 0.1f, 0.3f, 0.9f, 0.7f);
				rectTransform2.gameObject.AddComponent<Image>().color = new Color(1f, 0.92f, 0.74f);
				Label(rectTransform2, "Title", "Sign Out?", 0.06f, 0.76f, 0.94f, 0.95f);
				ui.logoutMessage = Label(rectTransform2, "Message", "Sign out of this account?\nYour progress stays saved on this device.\nYou can sign in again later.", 0.07f, 0.31f, 0.93f, 0.74f);
				ui.logoutCancelButton = Button(rectTransform2, "Cancel", "Cancel", 0.06f, 0.07f, 0.47f, 0.26f);
				ui.logoutConfirmButton = Button(rectTransform2, "Confirm", "Sign Out", 0.53f, 0.07f, 0.94f, 0.26f);
				ui.logoutPopup = rectTransform.gameObject;
				rectTransform.gameObject.SetActive(value: false);
				EditorUtility.SetDirty(ui);
				EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
			}
		}
	}

	internal static void InstallAchievementPopup(PlayerProfileUI ui)
	{
		bool childControlWidth;
		if (ui.achievementsPopup != null)
		{
			VerticalLayoutGroup component = ui.achievementsScroll.content.GetComponent<VerticalLayoutGroup>();
			if (component != null && !component.childControlWidth)
			{
				Undo.RecordObject(component, "Fit achievement cards to scroll viewport");
				childControlWidth = (component.childControlHeight = true);
				component.childControlWidth = childControlWidth;
				component.childForceExpandWidth = true;
				EditorUtility.SetDirty(component);
				EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
			}
			return;
		}
		Transform transform = ui.transform.Find("Panel/Progress");
		PlayGamesConfig playGamesConfig = Resources.Load<PlayGamesConfig>("PlayGamesConfig");
		if (transform == null || playGamesConfig == null)
		{
			return;
		}
		Undo.RecordObject(ui, "Wire profile achievement and streak buttons");
		if (!ui.achievementsButton)
		{
			ui.achievementsButton = Button(transform, "Btn_Achievements", "", 0f, 0f, 0.36f, 1f);
			ui.achievementsButton.GetComponent<Image>().color = Color.clear;
			Undo.RegisterCreatedObjectUndo(ui.achievementsButton.gameObject, "Add achievement button");
		}
		if (!ui.streakButton)
		{
			ui.streakButton = Button(transform, "Btn_DailyStreak", "", 0.36f, 0f, 0.68f, 1f);
			ui.streakButton.GetComponent<Image>().color = Color.clear;
			Undo.RegisterCreatedObjectUndo(ui.streakButton.gameObject, "Add streak button");
		}
		RectTransform rectTransform = Node(ui.transform, "AchievementsPopup", 0f, 0f, 1f, 1f);
		Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Add editable achievement popup");
		rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
		RectTransform rectTransform2 = Node(rectTransform, "Panel", 0.06f, 0.06f, 0.94f, 0.94f);
		rectTransform2.gameObject.AddComponent<Image>().color = new Color(1f, 0.92f, 0.74f);
		Label(rectTransform2, "Title", "Achievements", 0.06f, 0.9f, 0.8f, 0.98f);
		ui.achievementsCloseButton = Button(rectTransform2, "Close", "X", 0.84f, 0.91f, 0.96f, 0.98f);
		ui.achievementsSummary = Label(rectTransform2, "Summary", "0 / 14 unlocked", 0.06f, 0.83f, 0.94f, 0.9f);
		RectTransform rectTransform3 = Node(rectTransform2, "AchievementsScroll", 0.05f, 0.04f, 0.95f, 0.82f);
		rectTransform3.gameObject.AddComponent<Image>().color = new Color(1f, 0.88f, 0.66f);
		rectTransform3.gameObject.AddComponent<RectMask2D>();
		ScrollRect scrollRect = rectTransform3.gameObject.AddComponent<ScrollRect>();
		scrollRect.viewport = rectTransform3;
		scrollRect.horizontal = false;
		scrollRect.vertical = true;
		scrollRect.movementType = ScrollRect.MovementType.Clamped;
		scrollRect.scrollSensitivity = 45f;
		RectTransform rectTransform4 = Node(rectTransform3, "Content", 0f, 1f, 1f, 1f);
		rectTransform4.pivot = new Vector2(0.5f, 1f);
		scrollRect.content = rectTransform4;
		VerticalLayoutGroup verticalLayoutGroup = rectTransform4.gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.padding = new RectOffset(12, 12, 12, 12);
		verticalLayoutGroup.spacing = 14f;
		childControlWidth = (verticalLayoutGroup.childControlHeight = true);
		verticalLayoutGroup.childControlWidth = childControlWidth;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		rectTransform4.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		int num = playGamesConfig.achievements.Length;
		ui.achievementCards = new Image[num];
		ui.achievementProgressLabels = new TMP_Text[num];
		ui.achievementFills = new Image[num];
		for (int i = 0; i < num; i++)
		{
			PlayGamesConfig.Achievement achievement = playGamesConfig.achievements[i];
			if (achievement != null)
			{
				RectTransform rectTransform5 = Node(rectTransform4, "Achievement_" + i, 0f, 0f, 1f, 1f);
				ui.achievementCards[i] = rectTransform5.gameObject.AddComponent<Image>();
				ui.achievementCards[i].color = ui.achievementLockedColor;
				rectTransform5.gameObject.AddComponent<LayoutElement>().preferredHeight = 180f;
				Label(rectTransform5, "Name", achievement.name, 0.04f, 0.68f, 0.96f, 0.97f);
				Label(rectTransform5, "Requirement", AchievementRequirement(achievement), 0.04f, 0.38f, 0.96f, 0.68f);
				ui.achievementProgressLabels[i] = Label(rectTransform5, "Progress", $"0 / {achievement.target}", 0.04f, 0.13f, 0.96f, 0.38f);
				RectTransform rectTransform6 = Node(rectTransform5, "ProgressTrack", 0.06f, 0.06f, 0.94f, 0.12f);
				rectTransform6.gameObject.AddComponent<Image>().color = new Color(0.42f, 0.28f, 0.12f);
				Image image = Node(rectTransform6, "Fill", 0f, 0f, 0f, 1f).gameObject.AddComponent<Image>();
				image.color = new Color(0.3f, 0.7f, 0.15f);
				image.raycastTarget = false;
				ui.achievementFills[i] = image;
			}
		}
		ui.achievementsScroll = scrollRect;
		ui.achievementsPopup = rectTransform.gameObject;
		rectTransform.gameObject.SetActive(value: false);
		EditorUtility.SetDirty(ui);
		EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
	}

	private static string AchievementRequirement(PlayGamesConfig.Achievement entry)
	{
		return entry.metric switch
		{
			PlayGamesMetric.CompletedLevels => $"Complete {entry.target} distinct levels", 
			PlayGamesMetric.Stars => $"Earn {entry.target} total stars", 
			PlayGamesMetric.ColoredImages => $"Fully color {entry.target} images across all four modes", 
			PlayGamesMetric.BestStreak => $"Reach a {entry.target}-day streak", 
			PlayGamesMetric.TimeRushWin => "Win a Time Rush challenge", 
			PlayGamesMetric.MoveMasterWin => "Win a Move Master challenge", 
			PlayGamesMetric.MemoryMasterWin => "Win a Memory Master challenge", 
			PlayGamesMetric.MarathonWin => "Complete all five marathon rounds", 
			_ => $"Reach {entry.target}", 
		};
	}

	private static void InstallAvatars(PlayerProfileUI ui)
	{
		if (ui.avatarScroll != null)
		{
			FitAvatarPicker(ui);
			return;
		}
		Transform transform = ui.transform.Find("Panel");
		if (transform == null)
		{
			return;
		}
		string[] array = AssetDatabase.FindAssets("t:Texture2D", new string[1] { "Assets/UI/Sprites/Avtar" });
		Array.Sort(array, (string a, string b) => string.CompareOrdinal(AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b)));
		if (array.Length == 0)
		{
			return;
		}
		Undo.RecordObject(ui, "Update editable avatar picker");
		Button[] avatarButtons = ui.avatarButtons;
		foreach (Button button in avatarButtons)
		{
			if (button != null)
			{
				Undo.DestroyObjectImmediate(button.gameObject);
			}
		}
		RectTransform rectTransform = Node(transform, "AvatarScroll", 0.06f, 0.3f, 0.94f, 0.41f);
		Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Create editable avatar scroll");
		rectTransform.gameObject.AddComponent<Image>().color = new Color(1f, 0.85f, 0.55f, 0.25f);
		rectTransform.gameObject.AddComponent<RectMask2D>();
		ScrollRect scrollRect = rectTransform.gameObject.AddComponent<ScrollRect>();
		scrollRect.viewport = rectTransform;
		scrollRect.horizontal = true;
		scrollRect.vertical = false;
		scrollRect.movementType = ScrollRect.MovementType.Clamped;
		scrollRect.inertia = true;
		scrollRect.decelerationRate = 0.135f;
		scrollRect.scrollSensitivity = 45f;
		RectTransform rectTransform2 = Node(rectTransform, "Content", 0f, 0f, 0f, 1f);
		rectTransform2.pivot = new Vector2(0f, 0.5f);
		scrollRect.content = rectTransform2;
		HorizontalLayoutGroup horizontalLayoutGroup = rectTransform2.gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.padding = new RectOffset(8, 8, 8, 8);
		horizontalLayoutGroup.spacing = 14f;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleLeft;
		bool childControlWidth = (horizontalLayoutGroup.childControlHeight = true);
		horizontalLayoutGroup.childControlWidth = childControlWidth;
		childControlWidth = (horizontalLayoutGroup.childForceExpandHeight = false);
		horizontalLayoutGroup.childForceExpandWidth = childControlWidth;
		rectTransform2.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
		ui.avatarPresets = new Texture2D[array.Length];
		ui.avatarButtons = new Button[array.Length + 1];
		ui.allowGoogleAvatar = false;
		for (int num2 = 0; num2 <= array.Length; num2++)
		{
			Button button2 = Button(rectTransform2, "Avatar_" + num2, (num2 == 0) ? "Google" : "", 0f, 0f, 1f, 1f);
			LayoutElement layoutElement = button2.gameObject.AddComponent<LayoutElement>();
			float minWidth = (layoutElement.preferredWidth = 132f);
			layoutElement.minWidth = minWidth;
			layoutElement.minHeight = 64f;
			layoutElement.preferredHeight = 132f;
			Outline outline = button2.gameObject.AddComponent<Outline>();
			outline.effectColor = new Color(0.25f, 0.65f, 0.1f);
			outline.effectDistance = new Vector2(4f, 4f);
			outline.enabled = num2 == 1;
			ui.avatarButtons[num2] = button2;
			if (num2 == 0)
			{
				button2.gameObject.SetActive(value: false);
				continue;
			}
			Texture2D texture2D = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(array[num2 - 1]));
			ui.avatarPresets[num2 - 1] = texture2D;
			RawImage rawImage = Node(Node(button2.transform, "PictureArea", 0.05f, 0.05f, 0.95f, 0.95f), "Picture", 0f, 0f, 1f, 1f).gameObject.AddComponent<RawImage>();
			rawImage.texture = texture2D;
			rawImage.raycastTarget = false;
			AspectRatioFitter aspectRatioFitter = rawImage.gameObject.AddComponent<AspectRatioFitter>();
			aspectRatioFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
			aspectRatioFitter.aspectRatio = ((texture2D != null) ? ((float)texture2D.width / (float)texture2D.height) : 1f);
		}
		ui.avatarScroll = scrollRect;
		FitAvatarPicker(ui);
		EditorUtility.SetDirty(ui);
		EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
		Debug.Log("Profile updated with six preset avatars and editable horizontal scroll. Save the scene.", ui);
	}

	private static void FitAvatarPicker(PlayerProfileUI ui)
	{
		if (ui.avatarLayoutVersion >= 1)
		{
			return;
		}
		RectTransform rectTransform = ui.transform.Find("Panel") as RectTransform;
		RectTransform rectTransform2 = rectTransform.Find("AvatarLabel") as RectTransform;
		RectTransform rectTransform3 = rectTransform.Find("Progress") as RectTransform;
		Canvas.ForceUpdateCanvases();
		if (rectTransform2 != null && rectTransform3 != null && rectTransform.rect.height > 0f)
		{
			float y = rectTransform.InverseTransformPoint(rectTransform2.TransformPoint(new Vector3(0f, rectTransform2.rect.yMin))).y;
			float y2 = rectTransform.InverseTransformPoint(rectTransform3.TransformPoint(new Vector3(0f, rectTransform3.rect.yMax))).y;
			RectTransform obj = (RectTransform)ui.avatarScroll.transform;
			Undo.RecordObject(obj, "Fit avatar picker between label and progress");
			obj.anchorMin = new Vector2(0.06f, (y2 - rectTransform.rect.yMin) / rectTransform.rect.height + 0.012f);
			obj.anchorMax = new Vector2(0.94f, (y - rectTransform.rect.yMin) / rectTransform.rect.height - 0.012f);
			Vector2 offsetMin = (obj.offsetMax = Vector2.zero);
			obj.offsetMin = offsetMin;
		}
		Button[] avatarButtons = ui.avatarButtons;
		for (int i = 0; i < avatarButtons.Length; i++)
		{
			LayoutElement component = avatarButtons[i].GetComponent<LayoutElement>();
			if (!(component == null))
			{
				Undo.RecordObject(component, "Size avatar cards");
				float minWidth = (component.preferredWidth = 200f);
				component.minWidth = minWidth;
				component.preferredHeight = 200f;
			}
		}
		ui.avatarLayoutVersion = 1;
		EditorUtility.SetDirty(ui);
		EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
	}

	private static void InstallRankings(PlayerProfileUI ui)
	{
		if (!(ui.leaderboardPopup == null) && !(ui.rankingsPopup != null))
		{
			Undo.RecordObject(ui, "Wire Firebase rankings");
			RectTransform rectTransform = Node(ui.leaderboardPopup.transform, "FirebaseRankings", 0f, 0f, 1f, 1f);
			Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Add editable Firebase rankings");
			rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
			RectTransform rectTransform2 = Node(rectTransform, "Panel", 0.08f, 0.09f, 0.92f, 0.91f);
			rectTransform2.gameObject.AddComponent<Image>().color = new Color(1f, 0.92f, 0.74f);
			Label(rectTransform2, "Title", "Leaderboard Points · Top 15", 0.06f, 0.88f, 0.94f, 0.97f);
			ui.rankingsMessage = Label(rectTransform2, "Message", "", 0.06f, 0.75f, 0.94f, 0.87f);
			RectTransform rectTransform3 = Node(rectTransform2, "RankingsScroll", 0.06f, 0.17f, 0.94f, 0.74f);
			rectTransform3.gameObject.AddComponent<Image>().color = new Color(0.98f, 0.84f, 0.59f);
			rectTransform3.gameObject.AddComponent<RectMask2D>();
			ui.rankingsScroll = rectTransform3.gameObject.AddComponent<ScrollRect>();
			ui.rankingsScroll.viewport = rectTransform3;
			ui.rankingsScroll.horizontal = false;
			ui.rankingsScroll.movementType = ScrollRect.MovementType.Clamped;
			ui.rankingsScroll.scrollSensitivity = 65f;
			RectTransform rectTransform4 = Node(rectTransform3, "Content", 0f, 1f, 1f, 1f);
			rectTransform4.pivot = new Vector2(0.5f, 1f);
			ui.rankingsScroll.content = rectTransform4;
			VerticalLayoutGroup verticalLayoutGroup = rectTransform4.gameObject.AddComponent<VerticalLayoutGroup>();
			verticalLayoutGroup.padding = new RectOffset(10, 10, 10, 10);
			verticalLayoutGroup.spacing = 5f;
			verticalLayoutGroup.childControlWidth = true;
			verticalLayoutGroup.childControlHeight = true;
			verticalLayoutGroup.childForceExpandHeight = false;
			rectTransform4.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			TMP_Text tMP_Text = Label(rectTransform4, "RankRowTemplate", "#1   Player   ·   100 LP", 0f, 0f, 1f, 1f);
			tMP_Text.alignment = TextAlignmentOptions.MidlineLeft;
			tMP_Text.textWrappingMode = TextWrappingModes.NoWrap;
			tMP_Text.overflowMode = TextOverflowModes.Ellipsis;
			tMP_Text.margin = new Vector4(68f, 0f, 8f, 0f);
			tMP_Text.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
			RawImage rawImage = Node(tMP_Text.transform, "Avatar", 0f, 0.05f, 0f, 0.95f).gameObject.AddComponent<RawImage>();
			rawImage.rectTransform.offsetMin = new Vector2(4f, 0f);
			rawImage.rectTransform.offsetMax = new Vector2(60f, 0f);
			rawImage.raycastTarget = false;
			ui.rankingsRowTemplate = tMP_Text;
			tMP_Text.gameObject.SetActive(value: false);
			ui.rankingsBackButton = Button(rectTransform2, "Btn_Back", "Back", 0.06f, 0.04f, 0.42f, 0.14f);
			ui.rankingsRefreshButton = Button(rectTransform2, "Btn_RankingsAction", "Refresh", 0.46f, 0.04f, 0.94f, 0.14f);
			ui.rankingsActionLabel = ui.rankingsRefreshButton.GetComponentInChildren<TMP_Text>();
			ui.rankingsPopup = rectTransform.gameObject;
			rectTransform.gameObject.SetActive(value: false);
			EditorUtility.SetDirty(ui);
			EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
		}
	}

	private static void InstallProgress(PlayerProfileUI ui)
	{
		if (ui.leaderboardPopup != null)
		{
			return;
		}
		Transform transform = ui.transform.Find("Panel");
		if (transform == null)
		{
			return;
		}
		Undo.RecordObject(ui, "Wire profile progress");
		string[] array = new string[3] { "IDLabel", "PlayerID", "CopyID" };
		foreach (string n in array)
		{
			Transform transform2 = transform.Find(n);
			if (transform2 != null)
			{
				Undo.DestroyObjectImmediate(transform2.gameObject);
			}
		}
		RectTransform rectTransform = Node(transform, "Progress", 0.08f, 0.184f, 0.92f, 0.292f);
		Undo.RegisterCreatedObjectUndo(rectTransform.gameObject, "Add profile progress");
		Label(rectTransform, "AchievementLabel", "Achievements", 0f, 0.52f, 0.36f, 1f);
		ui.achievementCount = Label(rectTransform, "AchievementCount", "0/14", 0f, 0f, 0.36f, 0.52f);
		Label(rectTransform, "StreakLabel", "Daily Streak", 0.36f, 0.52f, 0.68f, 1f);
		ui.streakCount = Label(rectTransform, "StreakCount", "0 days", 0.36f, 0f, 0.68f, 0.52f);
		ui.leaderboardButton = Button(rectTransform, "Btn_Leaderboard", "Leaderboard", 0.69f, 0f, 1f, 1f);
		ui.leaderboardButton.GetComponentInChildren<TMP_Text>().rectTransform.anchorMin = new Vector2(0.04f, 0.46f);
		ui.leaderboardScore = Label(ui.leaderboardButton.transform, "Score", "0 LP", 0.04f, 0.02f, 0.96f, 0.46f);
		RectTransform rectTransform2 = Node(ui.transform, "LeaderboardPopup", 0f, 0f, 1f, 1f);
		Undo.RegisterCreatedObjectUndo(rectTransform2.gameObject, "Add leaderboard popup");
		rectTransform2.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
		RectTransform rectTransform3 = Node(rectTransform2, "Panel", 0.1f, 0.24f, 0.9f, 0.76f);
		rectTransform3.gameObject.AddComponent<Image>().color = new Color(1f, 0.92f, 0.74f);
		Label(rectTransform3, "Title", "Leaderboard", 0.08f, 0.79f, 0.92f, 0.96f);
		Label(rectTransform3, "ScoresTitle", "Your scores", 0.08f, 0.68f, 0.92f, 0.79f);
		ui.leaderboardStats = Label(rectTransform3, "Scores", "", 0.08f, 0.36f, 0.92f, 0.68f);
		ui.onlineStatus = Label(rectTransform3, "OnlineStatus", "", 0.08f, 0.21f, 0.92f, 0.35f);
		ui.leaderboardBackButton = Button(rectTransform3, "Btn_Back", "Back", 0.08f, 0.05f, 0.45f, 0.19f);
		ui.onlineLeaderboardButton = Button(rectTransform3, "Btn_Online", "Online Rankings", 0.48f, 0.05f, 0.92f, 0.19f);
		ui.leaderboardPopup = rectTransform2.gameObject;
		rectTransform2.gameObject.SetActive(value: false);
		EditorUtility.SetDirty(ui);
		EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
	}

	private static RectTransform Node(Transform parent, string name, float x, float y, float right, float top)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		RectTransform obj = (RectTransform)gameObject.transform;
		obj.anchorMin = new Vector2(x, y);
		obj.anchorMax = new Vector2(right, top);
		Vector2 offsetMin = (obj.offsetMax = Vector2.zero);
		obj.offsetMin = offsetMin;
		return obj;
	}

	private static TMP_Text Label(Transform parent, string name, string text, float x, float y, float right, float top)
	{
		TextMeshProUGUI textMeshProUGUI = Node(parent, name, x, y, right, top).gameObject.AddComponent<TextMeshProUGUI>();
		textMeshProUGUI.text = text;
		textMeshProUGUI.color = new Color(0.25f, 0.12f, 0.04f);
		textMeshProUGUI.alignment = TextAlignmentOptions.Center;
		textMeshProUGUI.enableAutoSizing = true;
		textMeshProUGUI.fontSizeMin = 16f;
		textMeshProUGUI.fontSizeMax = 38f;
		textMeshProUGUI.raycastTarget = false;
		textMeshProUGUI.richText = false;
		return textMeshProUGUI;
	}

	private static Button Button(Transform parent, string name, string text, float x, float y, float right, float top)
	{
		RectTransform rectTransform = Node(parent, name, x, y, right, top);
		rectTransform.gameObject.AddComponent<Image>().color = new Color(1f, 0.67f, 0.18f);
		Button result = rectTransform.gameObject.AddComponent<Button>();
		Label(rectTransform, "Label", text, 0.04f, 0.04f, 0.96f, 0.96f);
		return result;
	}

	private static void Position(Transform target, float x, float y, float width, float height)
	{
		if (target is RectTransform rectTransform)
		{
			Undo.RecordObject(rectTransform, "Arrange settings once");
			Vector2 vector = (rectTransform.pivot = new Vector2(0.5f, 0.5f));
			Vector2 anchorMin = (rectTransform.anchorMax = vector);
			rectTransform.anchorMin = anchorMin;
			rectTransform.anchoredPosition = new Vector2(x, y);
			rectTransform.sizeDelta = new Vector2(width, height);
		}
	}
}
