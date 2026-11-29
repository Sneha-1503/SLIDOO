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
        [SerializeField] private CollectionCardUI[] cards;
        [SerializeField] private bool fitToScreen = true;
        private void Start() => closeButton.onClick.AddListener(() => UIManager.Instance.HideCollection());
        private void OnEnable()
        {
            if (SaveManager.Instance == null) return;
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
            summary.text = $"Unlocked {unlocked}/30     Full color {complete}/30";
            foreach (var card in cards) card.Refresh(save);
        }
    }
}
