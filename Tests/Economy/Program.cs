using System;
using Slidoo;

class Program
{
    static int checks;
    static EconomyConfig config = new EconomyConfig();
    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        checks++;
    }
    static GameSaveData Fresh()
    {
        var save = new GameSaveData();
        EconomyRules.Initialize(save, config, "2026-11-27");
        return save;
    }
    static void Main()
    {
        var s = Fresh();
        Check(s.coins == 110, "Welcome plus first daily login");
        Check(s.rewardLines?.Count == 1 && s.rewardLines[0].StartsWith("Daily login"), "Only daily login shows on first launch");
        EconomyRules.Initialize(s, config, "2026-11-27");
        Check(s.coins == 110, "Initialization is idempotent");
        Check(EconomyRules.BuyPowerup(s, config, Powerup.Undo), "Buy Undo");
        Check(s.coins == 95 && s.economy.undoStock == 1, "Purchase debit and inventory");
        for (int i = 0; i < 2; i++) Check(EconomyRules.Consume(s, config, Powerup.Undo), "Daily Undo");
        Check(s.economy.undoStock == 1, "Free uses consumed first");
        Check(EconomyRules.Consume(s, config, Powerup.Undo), "Stored Undo");
        Check(!EconomyRules.Consume(s, config, Powerup.Undo), "Empty stock rejected");
        s.economy.previewStock = 3;
        EconomyRules.Spin(s, 3);
        Check(s.rewardLines.Count == 1, "Spin uses its own result message");
        EconomyRules.Initialize(s, config, "2026-11-28");
        Check(s.coins == 105 && !s.economy.spinClaimed, "New day grants login and spin");
        Check(EconomyRules.Available(s, config, Powerup.Undo) == 2, "Free allowance resets");
        Check(s.economy.previewStock == 3 && s.economy.hintStock == 1, "Stock survives reset");
        EconomyRules.Spin(s, 1);
        EconomyRules.Initialize(s, config, "2026-11-27");
        Check(s.economy.spinClaimed && s.coins == 105, "Backward date cannot reset");
        for (int mode = 0; mode < 4; mode++)
        {
            s = Fresh();
            for (int stars = 1; stars <= 3; stars++)
            {
                s.modes[mode].levels[0].stars = stars;
                int previous = config.LevelReward(mode, stars - 1);
                Check(EconomyRules.AwardLevel(s, config, mode, 0, stars) == config.LevelReward(mode, stars) - previous, "Star improvement delta");
            }
            Check(s.coins == 110 + config.LevelReward(mode, 3), "No duplicate full award");
            for (int i = 0; i < 5; i++) Check(EconomyRules.AwardLevel(s, config, mode, 0, 1) == 5, "Replay reward");
            Check(EconomyRules.AwardLevel(s, config, mode, 0, 3) == 0, "Replay daily cap");
            Check(s.rewardLines.Count == 1, "Level rewards and replays do not queue popups");
        }
        s = Fresh();
        for (int i = 0; i < 10; i++)
        {
            s.modes[0].levels[i].stars = 1;
            Check(EconomyRules.AwardLevel(s, config, 0, i, 1) == (i == 9 ? 270 : 20), "Unique ten-level milestone");
        }
        Check(EconomyRules.AwardLevel(s, config, 0, 9, 1) == 5, "Milestone not repeated");
        s = new GameSaveData { economy = null };
        for (int i = 0; i < 10; i++) s.modes[0].levels[i].stars = 2;
        EconomyRules.Initialize(s, config, "2026-11-27");
        Check(s.coins == 110 && s.economy.paidMilestones == 1, "Old progress migration");
        s.modes[0].levels[0].stars = 3;
        Check(EconomyRules.AwardLevel(s, config, 0, 0, 3) == 15, "Migrated progress improvement only");
        for (int i = 0; i < 5; i++)
        {
            s = Fresh();
            Check(EconomyRules.ChooseSpin(config, i) == i, "Wheel ticket mapping");
            Check(EconomyRules.Spin(s, i), "First spin succeeds");
            Check(!EconomyRules.Spin(s, (i + 1) % 5), "Second spin rejected");
            Check(s.coins == (i == 0 ? 210 : 110), "Wheel coins");
            Check(s.economy.undoStock == (i == 1 ? 2 : i == 4 ? 1 : 0), "Wheel Undo");
            Check(s.economy.previewStock == (i == 2 ? 3 : i == 4 ? 1 : 0), "Wheel Preview");
            Check(s.economy.hintStock == (i >= 3 ? 1 : 0), "Wheel Hint");
        }
        Check(EconomyRules.ChooseSpin(config, -1) == -1, "Invalid wheel ticket");
        s = Fresh(); s.coins = 0;
        Check(!EconomyRules.BuyPowerup(s, config, Powerup.Hint) && s.economy.hintStock == 0, "Insufficient balance");
        Check(!EconomyRules.BuyOrEquip(s, config, true, 0), "Unaffordable frame");
        s.coins = 5600;
        Check(EconomyRules.BuyOrEquip(s, config, true, 0) && s.coins == 5000, "Buy frame");
        Check(EconomyRules.BuyOrEquip(s, config, true, 0) && s.coins == 5000, "Owned frame no second charge");
        Check(EconomyRules.BuyOrEquip(s, config, true, -1) && s.economy.equippedFrame == -1, "Restore default");
        foreach (bool frame in new[] {true, false})
        {
            var prices = frame ? config.framePrices : config.backgroundPrices;
            Check(prices.Length == 7 && !EconomyRules.BuyOrEquip(s, config, frame, prices.Length), "Invalid cosmetic index");
            var buyer = Fresh();
            for (int i = 0; i < prices.Length; i++)
            {
                Check(prices[i] > (i == 0 ? 0 : prices[i-1]), "Increasing cosmetic prices");
                buyer.coins = prices[i] - 1;
                Check(!EconomyRules.BuyOrEquip(buyer, config, frame, i) && buyer.coins == prices[i]-1, "Insufficient coins");
                buyer.coins++;
                Check(EconomyRules.BuyOrEquip(buyer, config, frame, i) && buyer.coins == 0, "Charge listed price");
                Check(EconomyRules.BuyOrEquip(buyer, config, frame, i) && buyer.coins == 0 &&
                    (frame ? buyer.economy.equippedFrame : buyer.economy.equippedBackground) == i, "Free equip");
            }
        }
        Check(!EconomyRules.ClaimReward(s, CoinReward.DailyChallenge, "2026-11-27"), "Superseded generic challenge reward blocked");
        Check(!EconomyRules.ClaimReward(s, CoinReward.DailyChallenge, "2026-11-27"), "Duplicate challenge blocked");
        for (int i = 0; i < 3; i++) Check(EconomyRules.ClaimReward(s, CoinReward.RewardedAd, "receipt" + i), "Verified ad receipt");
        Check(!EconomyRules.ClaimReward(s, CoinReward.RewardedAd, "receipt3"), "Ad cap");
        foreach (var type in new[] { Powerup.Swap, Powerup.Fix })
        {
            s = Fresh();
            Check(EconomyRules.Available(s, config, type) == 0, "New powerup starts empty");
            Check(!EconomyRules.Consume(s, config, type), "Empty new powerup cannot consume");
            Check(EconomyRules.BuyPowerup(s, config, type), "Buy new powerup");
            Check(s.coins == 110 - config.Price(type), "New powerup cost");
            EconomyRules.Initialize(s, config, "2026-11-28");
            Check(EconomyRules.Available(s, config, type) == 1, "New stock survives rollover");
            Check(EconomyRules.Consume(s, config, type), "Consume new powerup");
            Check(EconomyRules.Available(s, config, type) == 0, "Consumed stock updates count");
        }
        for (int level = 0; level < 30; level++)
            Check(CollectionProgress.ImagePath(level) == $"Puzzles/puzzle_{level+1:D2}", "Fixed image path");
        for (int mask = 0; mask < 16; mask++)
        {
            s = Fresh();
            int expected = 0;
            for (int mode = 0; mode < 4; mode++)
            {
                bool solved = (mask & (1 << mode)) != 0;
                s.modes[mode].levels[6].stars = solved ? 1 : 0;
                if (solved) expected++;
                Check(CollectionProgress.IsColored(s, 6, mode) == solved, "Quarter follows its own mode");
            }
            Check(CollectionProgress.CompletedModes(s, 6) == expected, "All completion combinations");
            Check(CollectionProgress.CompletedModes(s, 7) == 0, "Other image remains locked");
            if (expected > 0)
            {
                for (int mode = 0; mode < 4; mode++)
                    if (s.modes[mode].levels[6].stars > 0) s.modes[mode].levels[6].stars = 3;
                Check(CollectionProgress.CompletedModes(s, 6) == expected, "Replays do not color extra quarters");
            }
        }
        Console.WriteLine($"Passed {checks} economy/collection checks and {ChallengeChecks.Run()} challenge checks.");
    }
}

// Only ModeConfig's arithmetic needs Unity; economy rules use no engine APIs.
namespace UnityEngine
{
    public static class Mathf
    {
        public static float Clamp01(float value) => Math.Clamp(value, 0, 1);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int RoundToInt(float value) => (int)Math.Round(value);
    }
}
