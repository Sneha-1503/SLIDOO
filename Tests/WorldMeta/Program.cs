using System;
using System.Linq;
using Slidoo;

static class Program
{
    static int checks;
    static void Check(bool condition, string label) { checks++; if (!condition) throw new Exception(label); }
    static GameSaveData Save(int n)
    {
        var s = new GameSaveData();
        for (int i = 0; i < n; i++) s.modes[i / 30].levels[i % 30].stars = 1;
        WorldMetaRules.Normalize(s); return s;
    }
    static void Main()
    {
        for (int count = 0; count <= 120; count++)
        {
            var s = Save(count);
            Check(WorldMetaRules.Count(s) == count, "backfill " + count);
            WorldMetaRules.Normalize(s); Check(WorldMetaRules.Count(s) == count, "idempotent " + count);
            Check(s.modes.Length == 4 && s.modes.All(m => m.levels.Length == 30), "preserve catalog");
            for (int island = 0; island < 6; island++)
            {
                Check(WorldMetaRules.Available(s, island) == (island == 0 || count >= island * 20 + 1), "island unlock");
                for (int stage = 0; stage < 6; stage++)
                {
                    s.worldMeta.islands[island] = new WorldIslandSave { completedProjects = stage, layout = WorldMetaRules.Start(island, stage) };
                    bool expected = count >= WorldMetaRules.Threshold(island, stage);
                    Check(WorldMetaRules.Claim(s, island) == expected, "claim threshold");
                }
            }
        }
        var replay = Save(1); replay.modes[0].levels[0].stars = 3; WorldMetaRules.Normalize(replay);
        Check(WorldMetaRules.Count(replay) == 1, "star improvement no extra credit");
        replay.modes[1].levels[0].unlocked = true; WorldMetaRules.Normalize(replay);
        Check(WorldMetaRules.Count(replay) == 1, "debug unlock is not completion");
        var legacy = Save(80); legacy.worldMeta = null; WorldMetaRules.Normalize(legacy);
        Check(WorldMetaRules.Count(legacy) == 80 && legacy.worldMeta.islands.All(x => x.completedProjects == 0), "legacy rewards banked, not claimed");
        var all = Save(120);
        for (int island = 0; island < 6; island++)
        {
            for (int p = 0; p < 6; p++)
            {
                Check(WorldMetaRules.Claim(all, island), "full journey claim");
                var state = all.worldMeta.islands[island];
                if (WorldMetaRules.IsConnection(p))
                {
                    Check(!WorldMetaRules.Claim(all, island), "active task cannot claim twice");
                    Check(!WorldMetaRules.Move(all, island, -1), "cannot move empty");
                    int[] original = (int[])state.layout.Clone();
                    int tile = WorldMetaRules.Hint(state.layout);
                    Check(tile >= 0 && WorldMetaRules.Move(all, island, tile), "hint supplies legal move");
                    if (state.taskActive) { Check(WorldMetaRules.ResetTask(all, island, true), "undo"); Check(original.SequenceEqual(state.layout), "undo exact board"); }
                    for (int n = 0; state.taskActive && n < 30; n++)
                    {
                        tile = WorldMetaRules.Hint(state.layout);
                        Check(tile >= 0 && WorldMetaRules.Move(all, island, tile), "authored task solved by hints");
                    }
                    Check(!state.taskActive && state.completedProjects == p + 1, "persistent goal completion");
                    Check(!WorldMetaRules.ResetTask(all, island, false), "cannot reset earned goal");
                }
            }
            Check(WorldMetaRules.Valid(all.worldMeta.islands[island].layout, true), "ninth tile fills actual empty");
            Check(!WorldMetaRules.Claim(all, island), "capstone idempotent");
        }
        Check(WorldMetaRules.Pending(all) == 0, "all 36 rewards completed");
        var broken = Save(3); broken.worldMeta.islands[0].layout = new[] { 1, 1 }; WorldMetaRules.Normalize(broken);
        Check(WorldMetaRules.Valid(broken.worldMeta.islands[0].layout, false), "bad layout repaired");
        var diagonal = WorldMetaRules.Solved(); var swap = diagonal[5]; diagonal[5] = diagonal[8]; diagonal[8] = swap;
        Check(!WorldMetaRules.Connected(diagonal), "diagonal destination invalid");
        Console.WriteLine("Passed " + checks + " world-meta checks, including all 120 boundaries and 12 authored connections.");
    }
}
