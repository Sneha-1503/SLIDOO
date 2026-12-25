using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public class LanguageOptionUI : MonoBehaviour
    {
        [SerializeField] private string languageCode = "en";
        [SerializeField] private Button button;
        [SerializeField] private GameObject selectedMarker;
        [SerializeField] private LanguageSelectorUI selector;

        private void Awake() { button.onClick.AddListener(Select); }
        private void OnEnable() { GameLanguage.Changed += Refresh; Refresh(); }
        private void OnDisable() { GameLanguage.Changed -= Refresh; }
        private void OnDestroy() { if (button != null) button.onClick.RemoveListener(Select); }
        public void Select()
        {
            GameLanguage.Select(languageCode);
            if (selector != null) selector.ClosePanel();
        }
        private void Refresh()
        {
            if (selectedMarker != null) selectedMarker.SetActive(GameLanguage.Code == languageCode);
        }
    }
}
