using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public class PlayGamesButtons : MonoBehaviour
    {
        public Button leaderboardsButton, achievementsButton;
        public TMP_Text statusLabel;
        private PlayGamesService service;
        private void Awake()
        {
            leaderboardsButton?.onClick.AddListener(ShowLeaderboards);
            achievementsButton?.onClick.AddListener(ShowAchievements);
        }
        private void OnEnable()
        {
            service = PlayGamesService.Ensure();
            service.StatusChanged += UpdateStatus;
            UpdateStatus(service.Status);
        }
        private void OnDisable() { if (service != null) service.StatusChanged -= UpdateStatus; }
        public void ShowLeaderboards() => PlayGamesService.Ensure().ShowLeaderboards();
        public void ShowAchievements() => PlayGamesService.Ensure().ShowAchievements();
        private void UpdateStatus(string text) { if (statusLabel != null) statusLabel.text = text; }
    }
}
