using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public class CollectionPopupUI : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text summary;
        [SerializeField] private TMP_Text coloredProgress;
        [SerializeField] private TMP_Text lockedProgress;
        [SerializeField] private CollectionCardUI[] cards;
        [SerializeField] private bool fitToScreen = true;
        private void Start()
        {
            RepairProgressHud();
            closeButton.onClick.AddListener(() => UIManager.Instance.HideCollection());
        }
        private void RepairProgressHud()
        {
            if (panel == null) return;
            var sceneColored = panel.Find("ColoredProgress")?.GetComponent<TMP_Text>();
            var sceneLocked = panel.Find("LockedProgress")?.GetComponent<TMP_Text>();
            if (sceneColored != null) coloredProgress = sceneColored;
            if (sceneLocked != null) lockedProgress = sceneLocked;
            // Support the older editable hierarchy used by the current scene.
            var oldColored = panel.Find("coloured/Progress")?.GetComponent<TMP_Text>();
            var oldLocked = panel.Find("Unlockedhud/LockedProgress")?.GetComponent<TMP_Text>();
            if (oldColored != null) coloredProgress = oldColored;
            if (oldLocked != null) lockedProgress = oldLocked;
            // Older popup versions created the second HUD as an unnamed TMP object.
            if (lockedProgress == null)
            {
                foreach (var text in panel.GetComponentsInChildren<TMP_Text>(true))
                    if (text != summary && (text.text == "New Text" || text.name == "New Text")) { lockedProgress = text; text.name = "LockedProgress"; break; }
            }
            SetProgressPosition(coloredProgress, -210f);
            SetProgressPosition(lockedProgress, 210f);
        }
        private static void SetProgressPosition(TMP_Text text, float x)
        {
            if (text == null) return;
            text.rectTransform.anchoredPosition = new Vector2(x, text.rectTransform.anchoredPosition.y);
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = false;
            text.fontSize = 30f;
        }
        private void OnEnable()
        {
            if (SaveManager.Instance == null) return;
            RepairProgressHud();
            SaveManager.Instance.OnDataSaved += Refresh;
            Refresh();
        }
        private void OnDisable()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.OnDataSaved -= Refresh;
        }
        private void LateUpdate()
        {
            if (!fitToScreen || panel == null) return;
            var size = ((RectTransform)transform).rect.size;
            panel.localScale = Vector3.one * Mathf.Min(size.x * .94f / panel.rect.width, size.y * .94f / panel.rect.height);
        }
        private void Refresh()
        {
            var save = SaveManager.Instance.Data;
            int unlocked = 0, complete = 0;
            for (int i = 0; i < ModeConfig.LevelsPerMode; i++)
            {
                int count = CollectionProgress.CompletedModes(save, i);
                if (count > 0) unlocked++;
                if (count == 4) complete++;
            }
            if (coloredProgress != null && lockedProgress != null)
            {
                coloredProgress.text = $"{complete}/30";
                lockedProgress.text = $"{30 - unlocked}/30";
                if (summary != null && summary != coloredProgress && summary != lockedProgress) summary.gameObject.SetActive(false);
            }
            else if (summary != null)
                summary.text = $"Colored {complete}/30     Locked {30 - unlocked}/30";
            if (cards != null) foreach (var card in cards) if (card != null) card.Refresh(save);
        }
    }
}
