using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    [RequireComponent(typeof(Button))]
    public sealed class WorldEntryButton : MonoBehaviour
    {
        public TMP_Text label;
        public bool showProgress;
        bool bound;
        public void Bind()
        {
            if (!bound) { GetComponent<Button>().onClick.AddListener(WorldMetaUI.Open); bound = true; }
            RefreshLabel();
        }
        void OnEnable() { if (Application.isPlaying) { Bind(); GameLanguage.Changed += RefreshLabel; } }
        void OnDisable() { GameLanguage.Changed -= RefreshLabel; }
        void RefreshLabel()
        {
            if (label == null) return;
            label.text = LanguageCatalog.Translate("World", GameLanguage.Code);
            if (!showProgress || SaveManager.Instance == null) return;
            var data = SaveManager.Instance.Data; WorldMetaRules.Normalize(data);
            int pending = WorldMetaRules.Pending(data);
            label.text += "  " + WorldMetaRules.Count(data) + "/120";
            if (pending > 0) label.text += "  ·  " + LanguageCatalog.Translate("Rewards ready", GameLanguage.Code) + ": " + pending;
        }
    }
}
