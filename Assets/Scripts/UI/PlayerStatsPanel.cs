using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public sealed class PlayerStatsPanel : MonoBehaviour
    {
        public Button back, rankings;
        public RawImage avatar;
        public TMP_Text player, points, stars, levels, pictures, streak;

        public void Display(GameSaveData data, string displayName, Texture portrait)
        {
            avatar.texture = portrait;
            avatar.enabled = portrait != null;
            player.richText = false;
            player.text = string.IsNullOrWhiteSpace(displayName) ? "Guest" : displayName;
            points.text = LeaderboardPoints.Total(data).lp.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " LP";
            int total = ModeConfig.LevelsPerMode * data.modes.Length;
            stars.text = $"{PlayGamesProgress.Read(data, PlayGamesMetric.Stars)} / {total * 3}";
            levels.text = $"{PlayGamesProgress.Read(data, PlayGamesMetric.CompletedLevels)} / {total}";
            pictures.text = $"{PlayGamesProgress.Read(data, PlayGamesMetric.ColoredImages)} / {ModeConfig.LevelsPerMode}";
            long days = PlayGamesProgress.Read(data, PlayGamesMetric.BestStreak);
            streak.text = days == 1 ? "1 day" : $"{days} days";
        }
    }
}
