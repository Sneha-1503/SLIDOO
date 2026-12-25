using System;
using System.Collections.Generic;
namespace Slidoo
{
	public enum CoinReward
	{
		DailyChallenge,
		TimeRush,
		MoveMaster,
		MemoryMaster,
		Marathon,
		RewardedAd
	}
}


namespace Slidoo
{
	[Serializable]
	public class EconomyConfig
	{
		public int welcomeCoins = 100;

		public int dailyLoginCoins = 10;

		public int dailyFreeUndo = 2;

		public int dailyFreePreview = 2;

		public int undoPrice = 15;

		public int previewPrice = 20;

		public int hintPrice = 30;

		public int swapPrice = 40;

		public int fixPrice = 50;

		public int replayCoins = 5;

		public int dailyRewardedReplays = 5;

		public int milestoneCoins = 250;

		public int[] easyRewards = new int[3] { 20, 35, 50 };

		public int[] mediumRewards = new int[3] { 30, 50, 80 };

		public int[] hardRewards = new int[3] { 40, 60, 90 };

		public int[] masterRewards = new int[3] { 50, 70, 100 };

		public int[] wheelWeights = new int[5] { 1, 1, 1, 1, 1 };

		public int[] framePrices = new int[] { 600, 1100, 1700, 2400, 3200, 4000, 5000 };

		public int[] backgroundPrices = new int[] { 450, 900, 1400, 2100, 2800, 3500, 4500 };

		public int Price(Powerup type)
		{
			return type switch
			{
				Powerup.Undo => undoPrice, 
				Powerup.Preview => previewPrice, 
				Powerup.Hint => hintPrice, 
				Powerup.Swap => swapPrice, 
				Powerup.Fix => fixPrice, 
				_ => throw new ArgumentOutOfRangeException("type"), 
			};
		}

		public int LevelReward(int mode, int stars)
		{
			if (stars <= 0)
			{
				return 0;
			}
			return (new int[4][] { easyRewards, mediumRewards, hardRewards, masterRewards })[mode][Math.Min(stars, 3) - 1];
		}
	}
}


namespace Slidoo
{
	public static class EconomyRules
	{
		public static void Initialize(GameSaveData save, EconomyConfig config, string today, bool verifiedDay = true)
		{
			if (save.economy == null)
			{
				save.economy = new EconomyState();
			}
			EconomyState economy = save.economy;
			if (economy.claimedRewards == null)
			{
				economy.claimedRewards = new List<string>();
			}
			if (economy.ownedFrames == null)
			{
				economy.ownedFrames = new bool[3];
			}
			if (economy.ownedBackgrounds == null)
			{
				economy.ownedBackgrounds = new bool[2];
			}
			if (economy.ownedFrames.Length < config.framePrices.Length)
			{
				Array.Resize(ref economy.ownedFrames, config.framePrices.Length);
			}
			if (economy.ownedBackgrounds.Length < config.backgroundPrices.Length)
			{
				Array.Resize(ref economy.ownedBackgrounds, config.backgroundPrices.Length);
			}
			if (economy.version == 0)
			{
				for (int i = 0; i < save.modes.Length; i++)
				{
					LevelSave[] levels = save.modes[i].levels;
					foreach (LevelSave levelSave in levels)
					{
						levelSave.coinsAwarded = config.LevelReward(i, levelSave.stars);
					}
				}
				economy.paidMilestones = Completed(save) / 10;
				economy.version = 1;
			}
			if (verifiedDay)
			{
				RefreshDay(economy, today);
			}
			if (!economy.welcomeClaimed)
			{
				save.GrantCoins(config.welcomeCoins);
				economy.welcomeClaimed = true;
			}
			if (verifiedDay && !economy.loginClaimed)
			{
				save.GrantCoins(config.dailyLoginCoins, dailyPopupTitle: "Daily login");
				economy.loginClaimed = true;
			}
		}

		public static void RefreshDay(EconomyState state, string today)
		{
			if (string.CompareOrdinal(today, state.day) > 0)
			{
				state.day = today;
				state.loginClaimed = false;
				state.spinClaimed = false;
				state.freeUndoUsed = (state.freePreviewUsed = (state.rewardedReplays = (state.rewardedAds = 0)));
			}
		}

		public static int Completed(GameSaveData save)
		{
			int num = 0;
			ModeSave[] modes = save.modes;
			foreach (ModeSave modeSave in modes)
			{
				num += modeSave.CompletedCount();
			}
			return num;
		}

		public static int AwardLevel(GameSaveData save, EconomyConfig config, int mode, int levelIndex, int stars)
		{
			LevelSave levelSave = save.modes[mode].levels[levelIndex];
			int num = config.LevelReward(mode, stars);
			int num2 = Math.Max(0, num - levelSave.coinsAwarded);
			if (num2 > 0)
			{
				levelSave.coinsAwarded = num;
			}
			else if (save.economy.rewardedReplays < config.dailyRewardedReplays)
			{
				num2 = config.replayCoins;
				save.economy.rewardedReplays++;
			}
			int num3 = Completed(save) / 10;
			if (num3 > save.economy.paidMilestones)
			{
				num2 += (num3 - save.economy.paidMilestones) * config.milestoneCoins;
				save.economy.paidMilestones = num3;
			}
			save.GrantCoins(num2);
			return num2;
		}

		public static int Available(GameSaveData save, EconomyConfig config, Powerup type)
		{
			EconomyState economy = save.economy;
			return type switch
			{
				Powerup.Undo => Math.Max(0, config.dailyFreeUndo - economy.freeUndoUsed) + economy.undoStock, 
				Powerup.Preview => Math.Max(0, config.dailyFreePreview - economy.freePreviewUsed) + economy.previewStock, 
				Powerup.Hint => economy.hintStock, 
				Powerup.Swap => economy.swapStock, 
				Powerup.Fix => economy.fixStock, 
				_ => 0, 
			};
		}

		public static bool Consume(GameSaveData save, EconomyConfig config, Powerup type)
		{
			if (Available(save, config, type) <= 0)
			{
				return false;
			}
			EconomyState economy = save.economy;
			switch (type)
			{
			case Powerup.Undo:
				if (economy.freeUndoUsed < config.dailyFreeUndo)
				{
					economy.freeUndoUsed++;
				}
				else
				{
					economy.undoStock--;
				}
				break;
			case Powerup.Preview:
				if (economy.freePreviewUsed < config.dailyFreePreview)
				{
					economy.freePreviewUsed++;
				}
				else
				{
					economy.previewStock--;
				}
				break;
			case Powerup.Hint:
				economy.hintStock--;
				break;
			case Powerup.Swap:
				economy.swapStock--;
				break;
			case Powerup.Fix:
				economy.fixStock--;
				break;
			}
			return true;
		}

		public static bool BuyPowerup(GameSaveData save, EconomyConfig config, Powerup type)
		{
			int num = config.Price(type);
			if (num <= 0 || save.coins < num)
			{
				return false;
			}
			save.coins -= num;
			switch (type)
			{
			case Powerup.Undo:
				save.economy.undoStock++;
				break;
			case Powerup.Preview:
				save.economy.previewStock++;
				break;
			case Powerup.Hint:
				save.economy.hintStock++;
				break;
			case Powerup.Swap:
				save.economy.swapStock++;
				break;
			case Powerup.Fix:
				save.economy.fixStock++;
				break;
			}
			return true;
		}

		public static int ChooseSpin(EconomyConfig config, int ticket)
		{
			if (ticket < 0)
			{
				return -1;
			}
			if (config.wheelWeights == null || config.wheelWeights.Length != 5)
			{
				return -1;
			}
			for (int i = 0; i < 5; i++)
			{
				ticket -= Math.Max(0, config.wheelWeights[i]);
				if (ticket < 0)
				{
					return i;
				}
			}
			return -1;
		}

		public static readonly string[] SpinRewards = { "100 coins", "2 Undo", "3 Preview", "1 Hint", "1 Undo + 1 Preview + 1 Hint" };

		public static bool Spin(GameSaveData save, int reward)
		{
			EconomyState economy = save.economy;
			if (economy.spinClaimed || reward < 0 || reward >= 5)
			{
				return false;
			}
			economy.spinClaimed = true;
			economy.lastSpin = reward;
			switch (reward)
			{
			case 0:
				save.coins += 100;
				break;
			case 1:
				economy.undoStock += 2;
				break;
			case 2:
				economy.previewStock += 3;
				break;
			case 3:
				economy.hintStock++;
				break;
			case 4:
				economy.undoStock++;
				economy.previewStock++;
				economy.hintStock++;
				break;
			}
			return true;
		}

		public static bool BuyOrEquip(GameSaveData save, EconomyConfig config, bool frame, int index)
		{
			bool[] array = (frame ? save.economy.ownedFrames : save.economy.ownedBackgrounds);
			int[] array2 = (frame ? config.framePrices : config.backgroundPrices);
			if (index < -1 || index >= array.Length || index >= array2.Length)
			{
				return false;
			}
			if (index >= 0 && !array[index])
			{
				if (array2[index] <= 0 || save.coins < array2[index])
				{
					return false;
				}
				save.coins -= array2[index];
				array[index] = true;
				return true;
			}
			if (frame)
			{
				save.economy.equippedFrame = index;
			}
			else
			{
				save.economy.equippedBackground = index;
			}
			return true;
		}

		public static bool ClaimReward(GameSaveData save, CoinReward type, string completionId)
		{
			if (string.IsNullOrWhiteSpace(completionId))
			{
				return false;
			}
			string item = type.ToString() + ":" + completionId;
			if (save.economy.claimedRewards.Contains(item))
			{
				return false;
			}
			switch (type)
			{
			case CoinReward.DailyChallenge:
				return false;
			case CoinReward.TimeRush:
				return false;
			case CoinReward.MoveMaster:
				return false;
			case CoinReward.MemoryMaster:
				return false;
			case CoinReward.Marathon:
				return false;
			case CoinReward.RewardedAd:
			{
				if (save.economy.rewardedAds >= 3)
				{
					return false;
				}
				int num = 50;
				save.economy.rewardedAds++;
				save.economy.claimedRewards.Add(item);
				save.GrantCoins(num);
				return true;
			}
			default:
				return false;
			}
		}
	}
}


namespace Slidoo
{
	[Serializable]
	public class EconomyState
	{
		public int version;

		public bool welcomeClaimed;

		public string day = "";

		public bool loginClaimed;

		public bool spinClaimed;

		public int freeUndoUsed;

		public int freePreviewUsed;

		public int rewardedReplays;

		public int rewardedAds;

		public int undoStock;

		public int previewStock;

		public int hintStock;

		public int swapStock;

		public int fixStock;

		public int paidMilestones;

		public int lastSpin = -1;

		public List<string> claimedRewards = new List<string>();

		public bool[] ownedFrames = new bool[3];

		public bool[] ownedBackgrounds = new bool[2];

		public int equippedFrame = -1;

		public int equippedBackground = -1;
	}
}

namespace Slidoo
{
	public enum Powerup
	{
		Undo,
		Preview,
		Hint,
		Swap,
		Fix
	}
}
