using System;

namespace Slidoo
{
    public enum PlayGamesMetric { Stars, CompletedLevels, ColoredImages, BestStreak, TimeRushWin, MoveMasterWin, MemoryMasterWin, MarathonWin }

    public static class PlayGamesProgress
    {
        public static long Read(GameSaveData save, PlayGamesMetric metric)
        {
            if (save == null) return 0;
            if (metric == PlayGamesMetric.BestStreak)
                return Math.Max(0, Math.Max(save.challenges?.bestStreakDays ?? 0, save.challenges?.consecutiveStreakDays ?? 0));
            if (metric >= PlayGamesMetric.TimeRushWin)
            {
                int first = ((int)metric - (int)PlayGamesMetric.TimeRushWin) * 4;
                var wins = save.challenges?.firstWins;
                for (int i = first; i < Math.Min(first + 4, wins?.Length ?? 0); i++) if (wins[i]) return 1;
                return 0;
            }
            if (metric == PlayGamesMetric.ColoredImages)
            {
                int images = 0;
                for (int i = 0; i < ModeConfig.LevelsPerMode; i++)
                    if (CollectionProgress.CompletedModes(save, i) == 4) images++;
                return images;
            }
            long total = 0;
            if (save.modes == null) return 0;
            foreach (var mode in save.modes)
                if (mode?.levels != null)
                    foreach (var level in mode.levels)
                        if (level != null && level.stars > 0)
                            total += metric == PlayGamesMetric.Stars ? Math.Min(3, level.stars) : 1;
            return total;
        }
    }
}
