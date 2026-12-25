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
            new Achievement("First Puzzle", PlayGamesMetric.CompletedLevels, 1, "first_puzzle", 50),
            new Achievement("Puzzle Explorer", PlayGamesMetric.CompletedLevels, 10, "explorer", 100),
            new Achievement("Puzzle Champion", PlayGamesMetric.CompletedLevels, 30, "champion", 150),
            new Achievement("SLIDOO Master", PlayGamesMetric.CompletedLevels, 120, "master", 300),
            new Achievement("Star Collector", PlayGamesMetric.Stars, 90, "star_collector", 150),
            new Achievement("Perfect Collection", PlayGamesMetric.Stars, 360, "perfect_collection", 300),
            new Achievement("First Colors", PlayGamesMetric.ColoredImages, 1, "first_colors", 100),
            new Achievement("Art Collector", PlayGamesMetric.ColoredImages, 30, "art_collector", 300),
            new Achievement("Perfect Week", PlayGamesMetric.BestStreak, 7, "perfect_week", 150),
            new Achievement("Perfect Month", PlayGamesMetric.BestStreak, 30, "perfect_month", 250),
            new Achievement("Time Rush Winner", PlayGamesMetric.TimeRushWin, 1, "time_rush", 75),
            new Achievement("Move Master Winner", PlayGamesMetric.MoveMasterWin, 1, "move_master", 100),
            new Achievement("Memory Master Winner", PlayGamesMetric.MemoryMasterWin, 1, "memory_master", 125),
            new Achievement("Marathon Finisher", PlayGamesMetric.MarathonWin, 1, "marathon", 200)
        };
        [Serializable] public class Leaderboard
        {
            public string name, id = ""; public PlayGamesMetric metric;
            public Leaderboard(string n, PlayGamesMetric m) { name = n; metric = m; }
        }
        [Serializable] public class Achievement
        {
            public string name, id = ""; public PlayGamesMetric metric; public int target;
            // Keep the save key stable when the title, target or price is edited.
            [HideInInspector] public string rewardKey;
            [Range(50, 300)] public int coins;
            public int RewardCoins => Math.Max(50, Math.Min(300, coins));

            public Achievement(string n, PlayGamesMetric m, int t, string key, int amount)
            {
                name = n; metric = m; target = t; rewardKey = key; coins = amount;
            }
        }

        // Local achievements work independently of the optional Play Games integration.
        public bool GrantEarnedRewards(GameSaveData save)
        {
            if (save == null || achievements == null) return false;
            var paid = save.rewardedAchievements ??= new System.Collections.Generic.List<string>();
            bool changed = false;
            foreach (var item in achievements)
            {
                if (item == null || item.target <= 0 || string.IsNullOrEmpty(item.rewardKey) ||
                    paid.Contains(item.rewardKey) || PlayGamesProgress.Read(save, item.metric) < item.target)
                    continue;
                if (save.coins > int.MaxValue - item.RewardCoins) continue;
                save.GrantCoins(item.RewardCoins);
                paid.Add(item.rewardKey);
                changed = true;
            }
            return changed;
        }
    }
}
