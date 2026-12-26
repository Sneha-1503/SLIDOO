using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	[ExecuteAlways]
	public class MainMenuUI : MonoBehaviour
	{
		[SerializeField]
		private Button playButton;

		[SerializeField]
		private Button settingsButton;

		[SerializeField]
		private Button debugUnlockButton;

		[SerializeField]
		private TMP_Text versionText;

        [Header("Tablet menu layout")]
        [SerializeField, Range(.6f, .85f)] private float tabletMinAspect = .60f;
        [SerializeField, Range(0f, .12f)] private float tabletSidePadding = .055f;
        [SerializeField, Range(0f, 50f)] private float tabletGap = 24f;
        [SerializeField, Range(.8f, 1.4f)] private float tabletWorldHeight = 1.18f;

        [SerializeField, Range(1f, 1.5f)] private float tabletIconAspect = 1.3f;
        [SerializeField, Range(0f, 50f)] private float tabletPlayLift = 18f;

        [System.Serializable]
        private class TabletAdjustment
        {
            public Vector2 offset;
            [Range(.5f, 1.5f)] public float size = 1f;
        }

        [Header("Tablet only - position and size")]
        [SerializeField] private TabletAdjustment tabletPlay = new TabletAdjustment();
        [SerializeField] private Vector2 tabletPlaySize = new Vector2(520, 170);
        [SerializeField, Range(.2f,.45f)] private float tabletPlayHeight = .35f;
        [SerializeField] private TabletAdjustment tabletCollection = new TabletAdjustment();
        [SerializeField] private TabletAdjustment tabletChallenges = new TabletAdjustment();
        [SerializeField] private TabletAdjustment tabletShop = new TabletAdjustment();
        [SerializeField] private TabletAdjustment tabletDailySpin = new TabletAdjustment();
        [SerializeField] private TabletAdjustment tabletDailyStreak = new TabletAdjustment();
        [SerializeField] private TabletAdjustment tabletWorld = new TabletAdjustment();
        [SerializeField] private TabletAdjustment tabletLeaderboard = new TabletAdjustment();

        private TabletAdjustment Adjustment(int index) => index switch
        {
            0 => tabletCollection, 1 => tabletChallenges, 2 => tabletShop,
            3 => tabletDailySpin, 4 => tabletDailyStreak, 5 => tabletWorld,
            _ => tabletLeaderboard
        };

        // These are the existing scene wrappers. Leave their button animations untouched.
        private static readonly string[] MenuItems = {
            "Collection Layout", "Challenges Layout", "Shop Layout", "Daily Spin Layout",
            "Daily Streak Layout", "World Entry", "Leaderboard Layout"
        };
        private struct MenuSlot
        {
            public RectTransform rect;
            public Vector2 phonePosition, phoneSize;
        }
        [System.NonSerialized] private MenuSlot[] slots;
        [System.NonSerialized] private MenuSlot playSlot;
#if UNITY_EDITOR
        private DrivenRectTransformTracker preview;
        private bool saving;
        private void OnEnable()
        {
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += BeforeSave;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaved += AfterSave;
            UnityEditor.EditorApplication.playModeStateChanged += ModeChanged;
            saving = false;
        }

        private void BeforeSave(UnityEngine.SceneManagement.Scene scene, string path)
        {
            if (scene != gameObject.scene || Application.IsPlaying(gameObject)) return;
            saving = true;
            RestorePhone();
        }

        private void AfterSave(UnityEngine.SceneManagement.Scene scene)
        {
            if (scene != gameObject.scene) return;
            saving = false;
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        }

        private void ModeChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingEditMode ||
                state == UnityEditor.PlayModeStateChange.ExitingPlayMode) RestorePhone();
        }
#endif
        private Canvas menuCanvas;
        private MainMenuProfileUI tabletProfile;
        private Texture previewAvatar;

        private void ShowTabletAvatar()
        {
            if (!tabletProfile) tabletProfile = GetComponentInChildren<MainMenuProfileUI>(true);
            if (!tabletProfile || !tabletProfile.avatar || tabletProfile.avatar.texture ||
                (Application.IsPlaying(gameObject) && SaveManager.Instance != null && SaveManager.Instance.Data != null) ||
                !tabletProfile.profilePopup) return;
            // The live profile takes over as soon as the save is loaded.
            var presets = tabletProfile.profilePopup.avatarPresets;
            if (presets == null || presets.Length == 0 || !presets[0]) return;
            previewAvatar = presets[0];
            tabletProfile.avatar.texture = previewAvatar;
        }


        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= BeforeSave;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaved -= AfterSave;
            UnityEditor.EditorApplication.playModeStateChanged -= ModeChanged;
#endif
            RestorePhone();
        }

        private void RestorePhone()
        {
            if (previewAvatar && tabletProfile && tabletProfile.avatar && tabletProfile.avatar.texture == previewAvatar
                && !Application.IsPlaying(gameObject))
                tabletProfile.avatar.texture = null;
            previewAvatar = null;
            if (slots == null) return;
#if UNITY_EDITOR
            preview.Clear();
#endif
            if (playSlot.rect)
            {
                playSlot.rect.sizeDelta = playSlot.phoneSize;
                playSlot.rect.anchoredPosition = playSlot.phonePosition;
            }
            foreach (var slot in slots)
            {
                if (!slot.rect) continue;
                slot.rect.sizeDelta = slot.phoneSize;
                slot.rect.anchoredPosition = slot.phonePosition;
            }
            slots = null;
        }

        private void LateUpdate()
        {
#if UNITY_EDITOR
            if (saving || (!Application.IsPlaying(gameObject) &&
                (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ||
                 UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(gameObject.scene)))) return;
#endif
            var root = (RectTransform)transform;
            var bounds = root.rect;
            if (!playButton || bounds.height <= 0 || bounds.width < bounds.height * tabletMinAspect)
            {
                RestorePhone();
                return;
            }
            if (slots == null)
            {
                var items = new MenuSlot[MenuItems.Length];
                for (int i = 0; i < items.Length; i++)
                {
                    var item = root.Find(MenuItems[i]) as RectTransform;
                    if (!item) return;
                    items[i] = new MenuSlot { rect = item, phonePosition = item.anchoredPosition, phoneSize = item.sizeDelta };
                }
                var buttonRect = (RectTransform)playButton.transform;
                playSlot = new MenuSlot { rect = buttonRect, phonePosition = buttonRect.anchoredPosition, phoneSize = buttonRect.sizeDelta };
                slots = items;
#if UNITY_EDITOR
                if (!Application.IsPlaying(gameObject))
                {
                    const DrivenTransformProperties driven = DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.SizeDelta;
                    preview.Add(this, buttonRect, driven);
                    foreach (var slot in slots) preview.Add(this, slot.rect, driven);
                }
#endif
            }

            ShowTabletAvatar();
            if (!menuCanvas) menuCanvas = GetComponentInParent<Canvas>();
            if (!menuCanvas) return;
            var canvas = menuCanvas.rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var safe = Application.IsPlaying(gameObject) ? Screen.safeArea : canvas.pixelRect;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, safe.min, camera, out var min) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, safe.max, camera, out var max)) return;
            min = Vector2.Max(min, bounds.min);
            max = Vector2.Min(max, bounds.max);
            // Ignore the transient press animation when measuring the bottom of Play.
            var play = playSlot.rect;
            play.sizeDelta = tabletPlaySize * tabletPlay.size;
            var playCenter = new Vector2(bounds.center.x, bounds.yMin + bounds.height * tabletPlayHeight - 97f + tabletPlayLift);
            var playAnchor = bounds.min + Vector2.Scale(bounds.size, play.anchorMin);
            play.anchoredPosition = playCenter + tabletPlay.offset - playAnchor
                + Vector2.Scale(play.pivot - Vector2.one * .5f, play.sizeDelta);
            float playBottom = play.localPosition.y + play.rect.yMin;
            float space = Mathf.Min(playBottom, max.y) - min.y;
            float width = (max.x - min.x) * (1 - 2 * tabletSidePadding);
            if (space <= 0 || width <= 0) return;
            float gap = Mathf.Min(tabletGap, space * .045f);
            float side = Mathf.Min((space - 3 * gap) / (1 + Mathf.Max(1, tabletWorldHeight)),
                                   (width - 3 * gap) / (4 * tabletIconAspect), 210f);
            if (side <= 0) return;
            float center = (min.x + max.x) * .5f;
            float span = width - side * tabletIconAspect;
            float bottom = min.y + gap + side * .5f;
            float upper = (min.y + side + gap + min.y + space) * .5f;
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                float x = center + span * (i < 4 ? i / 3f - .5f : (i - 5) * .5f);
                float y = i < 4 ? bottom : upper;
                var size = new Vector2(side * tabletIconAspect, side);
                if (i == 5) size = new Vector2(341.0655f / 253.3901f, 1f) * (side * tabletWorldHeight);
                var adjustment = Adjustment(i);
                size *= adjustment.size;
                var item = slot.rect;
                item.sizeDelta = size;
                var pivotOffset = Vector2.Scale(item.pivot - Vector2.one * .5f, size);
                var anchor = bounds.min + Vector2.Scale(bounds.size, item.anchorMin);
                item.anchoredPosition = new Vector2(x, y) + pivotOffset - anchor + adjustment.offset;
            }
        }

		private void Start()
		{
			if (!Application.IsPlaying(gameObject)) return;
			playButton.onClick.AddListener(OnPlay);
			settingsButton.onClick.AddListener(OnSettings);
			if (debugUnlockButton != null)
			{
				debugUnlockButton.onClick.AddListener(OnDebugUnlock);
			}
			if (versionText != null)
			{
				versionText.text = "v" + Application.version;
			}
		}

		private void OnPlay()
		{
			AudioManager.Instance.PlayButtonClick();
			UIManager.Instance.ShowScreen(UIScreen.ModeSelect);
		}

		private void OnSettings()
		{
			AudioManager.Instance.PlayButtonClick();
			UIManager.Instance.ShowSettingsPopup();
		}

		private void OnDebugUnlock()
		{
			GameManager.Instance.DEBUG_UnlockAll();
			Debug.Log("DEBUG: Everything unlocked!");
		}
	}
}
