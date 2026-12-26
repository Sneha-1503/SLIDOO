using System;
using System.Globalization;
using UnityEngine;
namespace Slidoo
{
	public enum ControlType
	{
		Swipe,
		Tap,
		Drag
	}
}

namespace Slidoo
{
	public enum GameMode
	{
		Easy,
		Medium,
		Hard,
		Master
	}
}


namespace Slidoo
{
    // Cumulative server grants survive retries, restores and missed claim responses.
    [Serializable]
    public sealed class LeagueGrants
    {
        public int coins, swap, undo, hint;

        public bool Apply(GameSaveData save)
        {
            var old = save.leagueGrants ?? new LeagueGrants();
            if (coins < old.coins || swap < old.swap || undo < old.undo || hint < old.hint) return false;
            if (coins == old.coins && swap == old.swap && hint == old.hint && undo == old.undo) return false;
            var inventory = save.economy;
            if (inventory == null || save.coins > int.MaxValue - (coins-old.coins) ||
                inventory.swapStock > int.MaxValue - (swap-old.swap) ||
                inventory.undoStock > int.MaxValue - (undo-old.undo) ||
                inventory.hintStock > int.MaxValue - (hint-old.hint)) return false;
            save.GrantCoins(coins-old.coins);
            inventory.swapStock += swap-old.swap;
            inventory.undoStock += undo-old.undo;
            inventory.hintStock += hint-old.hint;
            save.leagueGrants = new LeagueGrants {coins=coins,swap=swap,undo=undo,hint=hint};
            return true;
        }
    }

	[Serializable]
	public class GameSaveData
	{
		// Receipts belong only to the current save operation, never to cloud data.
		[NonSerialized] internal System.Collections.Generic.List<string> rewardLines;

		internal void RecordReward(string line)
		{
			(rewardLines ??= new System.Collections.Generic.List<string>()).Add(line);
		}

		internal void GrantCoins(int amount, string dailyPopupTitle = null)
		{
			coins += amount;
			if (amount > 0 && dailyPopupTitle != null) RecordReward($"{dailyPopupTitle}   +{amount} coins");
		}

		public ModeSave[] modes;

		public PlayerProfileData profile = new PlayerProfileData();

		public bool soundEnabled = true;

		public bool musicEnabled = true;

		public int coins;
		public LeagueGrants leagueGrants;

		public System.Collections.Generic.List<string> rewardedAchievements = new System.Collections.Generic.List<string>();

		public LeaderboardPoints leaderboard;

		public ChallengeSave challenges = new ChallengeSave();

		public EconomyState economy = new EconomyState();

		public WorldMetaSave worldMeta = new WorldMetaSave();

		public bool vibrationEnabled = true;

		public int controlType;

		public GameSaveData()
		{
			modes = new ModeSave[4];
			modes[0] = new ModeSave(startUnlocked: true);
			for (int i = 1; i < 4; i++)
			{
				modes[i] = new ModeSave(startUnlocked: false);
			}
		}
	}
}

namespace Slidoo
{
    [Serializable]
    public class WorldMetaSave
    {
        public int schemaVersion = 1;
        public int[] completedLevelIds = new int[0];
        public WorldIslandSave[] islands = new WorldIslandSave[6];
        public int lastIsland;
        public bool reducedMotion;
    }

    [Serializable]
    public class WorldIslandSave
    {
        public int completedProjects;
        public bool taskActive;
        public int[] layout;
        public int moves;
        public int[] undoLayout;
    }
}


namespace Slidoo
{
	public static class HudNumber
	{
		public static string Format(int value)
		{
			long num = Math.Abs((long)value);
			if (num < 1000)
			{
				return value.ToString(CultureInfo.InvariantCulture);
			}
			long num2 = ((num >= 1000000000) ? 1000000000 : ((num >= 1000000) ? 1000000 : 1000));
			return (Math.Truncate((decimal)value * 10m / (decimal)num2) / 10m).ToString("0.#", CultureInfo.InvariantCulture) + num2 switch
			{
				1000000L => "M", 
				1000000000L => "B", 
				_ => "K", 
			};
		}
	}
}


namespace Slidoo
{
	[Serializable]
	public class LevelSave
	{
		public bool unlocked;

		public int stars;

		public int coinsAwarded;

		public int bestMoves;

		public float bestTime;

		public LevelSave()
		{
		}

		public LevelSave(bool u)
		{
			unlocked = u;
		}
	}
}


namespace Slidoo
{
	public static class ModeConfig
	{
		public static readonly int[] GridSizes = new int[4] { 3, 4, 5, 6 };

		public static readonly string[] ModeNames = new string[4] { "Easy", "Medium", "Hard", "Master" };

		public const int LevelsPerMode = 30;

		public const int UnlockRequirement = 15;

		public const int ImagePoolSize = 30;

		public static int GetGridSize(GameMode mode)
		{
			return GridSizes[(int)mode];
		}

		public static int GetShuffleDepth(GameMode mode, int levelIndex)
		{
			int gridSize = GetGridSize(mode);
			float num = Mathf.Clamp01((float)levelIndex / 29f);
			return Mathf.Max(5, Mathf.RoundToInt((float)(gridSize * gridSize) * (0.3f + 0.7f * num)));
		}

		public static int GetStars(int moves, int shuffleDepth)
		{
			if (moves <= shuffleDepth)
			{
				return 3;
			}
			if (moves <= Mathf.RoundToInt((float)shuffleDepth * 1.5f))
			{
				return 2;
			}
			return 1;
		}
	}
}


namespace Slidoo
{
	[Serializable]
	public class ModeSave
	{
		public bool modeUnlocked;

		public LevelSave[] levels;

		public ModeSave()
		{
		}

		public ModeSave(bool startUnlocked)
		{
			modeUnlocked = startUnlocked;
			levels = new LevelSave[30];
			for (int i = 0; i < levels.Length; i++)
			{
				levels[i] = new LevelSave(i == 0 && startUnlocked);
			}
		}

		public int CompletedCount()
		{
			int num = 0;
			LevelSave[] array = levels;
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i].stars > 0)
				{
					num++;
				}
			}
			return num;
		}

		public int TotalStars()
		{
			int num = 0;
			LevelSave[] array = levels;
			foreach (LevelSave levelSave in array)
			{
				num += levelSave.stars;
			}
			return num;
		}
	}
}

namespace Slidoo
{
	[Serializable]
	public class PlayerProfileData
	{
		public string customName = "";

		public int avatarIndex = -1;
	}
}

