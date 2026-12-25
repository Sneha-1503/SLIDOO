using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public class LanguageSelectorUI : MonoBehaviour
    {
        [InspectorName("Open Language Button")]
        [SerializeField] private Button nextLanguageButton;
        [SerializeField] private TMP_Text selectedLanguageText;
        [SerializeField] private GameObject languagePanel;
        [SerializeField] private RectTransform panelContent;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button backdropButton;
        [SerializeField] private bool fitPanelToScreen = true;
        private void Awake()
        {
            nextLanguageButton.onClick.AddListener(OpenPanel);
            if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);
            if (backdropButton != null) backdropButton.onClick.AddListener(ClosePanel);
        }
        private void OnEnable() { GameLanguage.Changed += Refresh; Refresh(); }
        private void OnDisable() { GameLanguage.Changed -= Refresh; ClosePanel(); }
        private void OnDestroy()
        {
            if (nextLanguageButton != null) nextLanguageButton.onClick.RemoveListener(OpenPanel);
            if (closeButton != null) closeButton.onClick.RemoveListener(ClosePanel);
            if (backdropButton != null) backdropButton.onClick.RemoveListener(ClosePanel);
        }
        public void OpenPanel()
        {
            if (languagePanel == null) return;
            languagePanel.SetActive(true);
            languagePanel.transform.SetAsLastSibling();
            FitPanel();
        }
        public void ClosePanel() { if (languagePanel != null) languagePanel.SetActive(false); }
        private void LateUpdate()
        {
            if (languagePanel != null && languagePanel.activeSelf) FitPanel();
        }
        private void FitPanel()
        {
            if (!fitPanelToScreen || panelContent == null || languagePanel == null) return;
            Vector2 available = ((RectTransform)languagePanel.transform).rect.size;
            if (available.x <= 0 || available.y <= 0) return;
            float scale = Mathf.Min(1f, Mathf.Min(available.x * 0.92f / Mathf.Max(1f, panelContent.rect.width),
                available.y * 0.92f / Mathf.Max(1f, panelContent.rect.height)));
            panelContent.localScale = Vector3.one * scale;
        }
        private void Refresh()
        {
            if (selectedLanguageText != null)
                selectedLanguageText.text = "Language";
        }
    }
}
