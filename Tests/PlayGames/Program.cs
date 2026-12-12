using System;
using Slidoo;

class Program
{
    static int checks;
    static void Check(bool value, string message) { if (!value) throw new Exception(message); checks++; }
    static long Read(GameSaveData save, PlayGamesMetric metric) => PlayGamesProgress.Read(save, metric);
    static void Main()
    {
        var save = new GameSaveData();
        Check(Read(save, PlayGamesMetric.CompletedLevels) == 0 && Read(save, PlayGamesMetric.Stars) == 0, "New player cannot earn completion achievements");
        save.modes[0].levels[0].unlocked = true;
        Check(Read(save, PlayGamesMetric.CompletedLevels) == 0, "Unlocking a tile is not completing it");
        save.modes[0].levels[0].stars = 1;
        Check(Read(save, PlayGamesMetric.CompletedLevels) == 1 && Read(save, PlayGamesMetric.Stars) == 1, "First solved puzzle contributes once");
        save.modes[0].levels[0].stars = 3;
        Check(Read(save, PlayGamesMetric.CompletedLevels) == 1 && Read(save, PlayGamesMetric.Stars) == 3, "Improving a replay raises stars but not solved count");
        for (int mode = 1; mode < 3; mode++) save.modes[mode].levels[0].stars = 1;
        Check(Read(save, PlayGamesMetric.ColoredImages) == 0, "Three completed modes do not earn a full-color badge");
        save.modes[3].levels[0].stars = 1;
        Check(Read(save, PlayGamesMetric.ColoredImages) == 1, "Fourth distinct mode completes image");
        for (int mode = 0; mode < 4; mode++)
            for (int level = 0; level < 30; level++) save.modes[mode].levels[level].stars = 3;
        Check(Read(save, PlayGamesMetric.Stars) == 360 && Read(save, PlayGamesMetric.CompletedLevels) == 120 && Read(save, PlayGamesMetric.ColoredImages) == 30, "Full game produces leaderboard maxima");
        save.challenges.bestStreakDays = 30; save.challenges.consecutiveStreakDays = 1;
        Check(Read(save, PlayGamesMetric.BestStreak) == 30, "Broken streak retains earned achievement and record");
        for (int key = 0; key < 13; key++)
        {
            save.challenges.firstWins = new bool[13]; save.challenges.firstWins[key] = true;
            for (int kind = 0; kind < 4; kind++)
                Check(Read(save, (PlayGamesMetric)((int)PlayGamesMetric.TimeRushWin + kind)) == (kind == key / 4 ? 1 : 0), "Challenge victories remain separate across kinds and all difficulties");
        }
        save.challenges.firstWins = new bool[13]; save.challenges.firstMarathonRounds[0] = true;
        Check(Read(save, PlayGamesMetric.MarathonWin) == 0, "Partial marathon does not unlock finisher");
        Check(Read(null, PlayGamesMetric.Stars) == 0, "No profile does not produce a score");
        Console.WriteLine($"Passed {checks} leaderboard/achievement progression checks.");
    }
}
namespace UnityEngine
{
    public static class Mathf
    {
        public static float Clamp01(float value) => Math.Clamp(value,0,1);
        public static int Max(int a,int b) => Math.Max(a,b);
        public static int RoundToInt(float value) => (int)Math.Round(value);
    }
}
