using TMPro;
using UnityEngine;

namespace Slidoo
{
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedLabel : MonoBehaviour
    {
        [Tooltip("English source text. Leave blank to use the TextMeshPro text authored in the scene.")]
        [TextArea]
        [SerializeField] private string sourceText;
        private TMP_Text label;
        private string lastOutput;

        private void Awake()
        {
            label = GetComponent<TMP_Text>();
            if (string.IsNullOrEmpty(sourceText)) sourceText = label.text;
        }
        private void OnEnable() { GameLanguage.Changed += Refresh; Refresh(); }
        private void OnDisable() { GameLanguage.Changed -= Refresh; }
        private void LateUpdate()
        {
            // Gameplay may update counts after localization; retain the new English source.
            if (label.text != lastOutput) { sourceText = label.text; Refresh(); }
        }
        private void Refresh()
        {
            if (label == null) return;
            if (lastOutput != null && label.text != lastOutput) sourceText = label.text;
            lastOutput = LanguageCatalog.Translate(sourceText, GameLanguage.Code);
            label.text = lastOutput;
        }
    }
}
