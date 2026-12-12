using System;
using UnityEngine;

namespace Slidoo
{
    [CreateAssetMenu(menuName = "Slidoo/Play Games Configuration")]
    public class PlayGamesConfig : ScriptableObject
    {
        [Tooltip("Enable after adding the real Play Games project ID and resource IDs.")]
        public bool enabledForBuild;
        [Tooltip("Numeric Play Games Services project ID, NOT the Firebase project ID or OAuth client ID.")]
        public string applicationId = "";
        public Leaderboard[] leaderboards = {
            new Leaderboard("Total Stars", PlayGamesMetric.Stars),
            new Leaderboard("Completed Levels", PlayGamesMetric.CompletedLevels),
            new Leaderboard("Colored Images", PlayGamesMetric.ColoredImages),
            new Leaderboard("Best Streak", PlayGamesMetric.BestStreak)
        };
        public Achievement[] achievements = {
            new Achievement("First Puzzle", PlayGamesMetric.CompletedLevels, 1),
            new Achievement("Puzzle Explorer", PlayGamesMetric.CompletedLevels, 10),
            new Achievement("Puzzle Champion", PlayGamesMetric.CompletedLevels, 30),
            new Achievement("SLIDOO Master", PlayGamesMetric.CompletedLevels, 120),
            new Achievement("Star Collector", PlayGamesMetric.Stars, 90),
            new Achievement("Perfect Collection", PlayGamesMetric.Stars, 360),
            new Achievement("First Colors", PlayGamesMetric.ColoredImages, 1),
            new Achievement("Art Collector", PlayGamesMetric.ColoredImages, 30),
            new Achievement("Perfect Week", PlayGamesMetric.BestStreak, 7),
            new Achievement("Perfect Month", PlayGamesMetric.BestStreak, 30),
            new Achievement("Time Rush Winner", PlayGamesMetric.TimeRushWin, 1),
            new Achievement("Move Master Winner", PlayGamesMetric.MoveMasterWin, 1),
            new Achievement("Memory Master Winner", PlayGamesMetric.MemoryMasterWin, 1),
            new Achievement("Marathon Finisher", PlayGamesMetric.MarathonWin, 1)
        };
        [Serializable] public class Leaderboard
        {
            public string name, id = ""; public PlayGamesMetric metric;
            public Leaderboard(string n, PlayGamesMetric m) { name = n; metric = m; }
        }
        [Serializable] public class Achievement
        {
            public string name, id = ""; public PlayGamesMetric metric; public int target;
            public Achievement(string n, PlayGamesMetric m, int t) { name = n; metric = m; target = t; }
        }
    }
}
