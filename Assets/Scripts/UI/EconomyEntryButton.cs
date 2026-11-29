using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    [RequireComponent(typeof(Button))]
    public class EconomyEntryButton : MonoBehaviour
    {
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private bool opensSpin;
        private void Start() => GetComponent<Button>().onClick.AddListener(() =>
        {
            if (opensSpin) UIManager.Instance.ShowDailySpin();
            else UIManager.Instance.ShowEconomy();
        });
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
        private void Refresh()
        {
            if (balanceText != null) balanceText.text = HudNumber.Format(SaveManager.Instance.Data.coins);
        }
    }
}
