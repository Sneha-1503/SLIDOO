using System;
using System.Collections.Generic;

namespace Slidoo
{
    public enum Powerup { Undo, Preview, Hint, Swap, Fix }
    public enum CoinReward { DailyChallenge, TimeRush, MoveMaster, MemoryMaster, Marathon, RewardedAd }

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
        public int[] easyRewards = { 20, 35, 50 };
        public int[] mediumRewards = { 30, 50, 80 };
        public int[] hardRewards = { 40, 60, 90 };
        public int[] masterRewards = { 50, 70, 100 };
        // Clockwise: 100 coins, 2 Undo, 3 Preview, 1 Hint, one of each.
        public int[] wheelWeights = { 1, 1, 1, 1, 1 };
        public int[] framePrices = { 5000, 10000, 15000 };
        public int[] backgroundPrices = { 7500, 15000 };

        public int Price(Powerup type)
        {
            switch (type)
            {
                case Powerup.Undo: return undoPrice;
                case Powerup.Preview: return previewPrice;
                case Powerup.Hint: return hintPrice;
                case Powerup.Swap: return swapPrice;
                case Powerup.Fix: return fixPrice;
                default: throw new ArgumentOutOfRangeException(nameof(type));
            }
        }

        public int LevelReward(int mode, int stars)
        {
            if (stars <= 0) return 0;
            int[][] rewards = { easyRewards, mediumRewards, hardRewards, masterRewards };
            return rewards[mode][Math.Min(stars, 3) - 1];
        }
    }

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

    // Pure rules: callers persist the complete changed save in one transaction.
    public static class EconomyRules
    {
        public static void Initialize(GameSaveData save, EconomyConfig config, string today)
        {
            if (save.economy == null) save.economy = new EconomyState();
            var state = save.economy;
            if (state.claimedRewards == null) state.claimedRewards = new List<string>();
            if (state.ownedFrames == null) state.ownedFrames = new bool[3];
            if (state.ownedBackgrounds == null) state.ownedBackgrounds = new bool[2];
            if (state.ownedFrames.Length < config.framePrices.Length) Array.Resize(ref state.ownedFrames, config.framePrices.Length);
            if (state.ownedBackgrounds.Length < config.backgroundPrices.Length) Array.Resize(ref state.ownedBackgrounds, config.backgroundPrices.Length);
            if (state.version == 0)
            {
                // Existing completed levels keep their records without retroactive grants.
                for (int mode = 0; mode < save.modes.Length; mode++)
                    foreach (var level in save.modes[mode].levels)
                        level.coinsAwarded = config.LevelReward(mode, level.stars);
                state.paidMilestones = Completed(save) / 10;
                state.version = 1;
            }
            RefreshDay(state, today);
            if (!state.welcomeClaimed)
            {
                save.coins += config.welcomeCoins;
                state.welcomeClaimed = true;
            }
            if (!state.loginClaimed)
            {
                save.coins += config.dailyLoginCoins;
                state.loginClaimed = true;
            }
        }

        public static void RefreshDay(EconomyState state, string today)
        {
            // A backwards clock/date does not reset allowances.
            if (string.CompareOrdinal(today, state.day) <= 0) return;
            state.day = today;
            state.loginClaimed = false;
            state.spinClaimed = false;
            state.freeUndoUsed = state.freePreviewUsed = state.rewardedReplays = state.rewardedAds = 0;
        }

        public static int Completed(GameSaveData save)
        {
            int count = 0;
            foreach (var mode in save.modes) count += mode.CompletedCount();
            return count;
        }

        public static int AwardLevel(GameSaveData save, EconomyConfig config, int mode, int levelIndex, int stars)
        {
            var level = save.modes[mode].levels[levelIndex];
            int entitlement = config.LevelReward(mode, stars);
            int reward = Math.Max(0, entitlement - level.coinsAwarded);
            if (reward > 0) level.coinsAwarded = entitlement;
            else if (save.economy.rewardedReplays < config.dailyRewardedReplays)
            {
                reward = config.replayCoins;
                save.economy.rewardedReplays++;
            }
            int milestones = Completed(save) / 10;
            if (milestones > save.economy.paidMilestones)
            {
                reward += (milestones - save.economy.paidMilestones) * config.milestoneCoins;
                save.economy.paidMilestones = milestones;
            }
            save.coins += reward;
            return reward;
        }

        public static int Available(GameSaveData save, EconomyConfig config, Powerup type)
        {
            var state = save.economy;
            switch (type)
            {
                case Powerup.Undo: return Math.Max(0, config.dailyFreeUndo - state.freeUndoUsed) + state.undoStock;
                case Powerup.Preview: return Math.Max(0, config.dailyFreePreview - state.freePreviewUsed) + state.previewStock;
                case Powerup.Hint: return state.hintStock;
                case Powerup.Swap: return state.swapStock;
                case Powerup.Fix: return state.fixStock;
                default: return 0;
            }
        }

        public static bool Consume(GameSaveData save, EconomyConfig config, Powerup type)
        {
            if (Available(save, config, type) <= 0) return false;
            var state = save.economy;
            switch (type)
            {
                case Powerup.Undo:
                    if (state.freeUndoUsed < config.dailyFreeUndo) state.freeUndoUsed++;
                    else state.undoStock--;
                    break;
                case Powerup.Preview:
                    if (state.freePreviewUsed < config.dailyFreePreview) state.freePreviewUsed++;
                    else state.previewStock--;
                    break;
                case Powerup.Hint: state.hintStock--; break;
                case Powerup.Swap: state.swapStock--; break;
                case Powerup.Fix: state.fixStock--; break;
            }
            return true;
        }

        public static bool BuyPowerup(GameSaveData save, EconomyConfig config, Powerup type)
        {
            int price = config.Price(type);
            if (price <= 0 || save.coins < price) return false;
            save.coins -= price;
            switch (type)
            {
                case Powerup.Undo: save.economy.undoStock++; break;
                case Powerup.Preview: save.economy.previewStock++; break;
                case Powerup.Hint: save.economy.hintStock++; break;
                case Powerup.Swap: save.economy.swapStock++; break;
                case Powerup.Fix: save.economy.fixStock++; break;
            }
            return true;
        }

        public static int ChooseSpin(EconomyConfig config, int ticket)
        {
            if (ticket < 0) return -1;
            if (config.wheelWeights == null || config.wheelWeights.Length != 5) return -1;
            for (int i = 0; i < 5; i++)
            {
                ticket -= Math.Max(0, config.wheelWeights[i]);
                if (ticket < 0) return i;
            }
            return -1;
        }

        public static bool Spin(GameSaveData save, int reward)
        {
            var state = save.economy;
            if (state.spinClaimed || reward < 0 || reward >= 5) return false;
            state.spinClaimed = true;
            state.lastSpin = reward;
            switch (reward)
            {
                case 0: save.coins += 100; break;
                case 1: state.undoStock += 2; break;
                case 2: state.previewStock += 3; break;
                case 3: state.hintStock++; break;
                case 4: state.undoStock++; state.previewStock++; state.hintStock++; break;
            }
            return true;
        }

        public static bool BuyOrEquip(GameSaveData save, EconomyConfig config, bool frame, int index)
        {
            var owned = frame ? save.economy.ownedFrames : save.economy.ownedBackgrounds;
            var prices = frame ? config.framePrices : config.backgroundPrices;
            if (index < -1 || index >= owned.Length || index >= prices.Length) return false;
            if (index >= 0 && !owned[index])
            {
                if (prices[index] <= 0 || save.coins < prices[index]) return false;
                save.coins -= prices[index];
                owned[index] = true;
                return true; // Purchase first; a subsequent tap equips the owned cosmetic.
            }
            if (frame) save.economy.equippedFrame = index;
            else save.economy.equippedBackground = index;
            return true;
        }

        // Called only after the owning challenge/ad integration verifies completion.
        public static bool ClaimReward(GameSaveData save, CoinReward type, string completionId)
        {
            if (string.IsNullOrWhiteSpace(completionId)) return false;
            string key = type + ":" + completionId;
            if (save.economy.claimedRewards.Contains(key)) return false;
            int amount;
            switch (type)
            {
                case CoinReward.DailyChallenge: return false; // Missions now use ChallengeRules.
                case CoinReward.TimeRush: return false;
                case CoinReward.MoveMaster: return false;
                case CoinReward.MemoryMaster: return false;
                case CoinReward.Marathon: return false;
                case CoinReward.RewardedAd:
                    if (save.economy.rewardedAds >= 3) return false;
                    amount = 50;
                    save.economy.rewardedAds++;
                    break;
                default: return false;
            }
            save.economy.claimedRewards.Add(key);
            save.coins += amount;
            return true;
        }
    }
}
