using System;
using System.Diagnostics;
using Slidoo;

static class NormalDifficultyChecks
{
    static void Main() => Console.WriteLine($"Passed {Run()} difficulty, {LineSlideChecks.Run()} line-slide, and {TrustedClockChecks.Run()} server-clock checks.");
    public static int Run()
    {
        int checks = 0;
        var difficulty = new NormalPuzzleDifficulty();
        var watch = Stopwatch.StartNew();
        for (int mode = 0; mode < 4; mode++)
        {
            double earlySwaps = 0, lateSwaps = 0;
            for (int level = 0; level < 30; level++)
                for (int seed = 0; seed < 8; seed++)
                {
                    var puzzle = difficulty.Generate((GameMode)mode, level, seed * 1009 + level * 37 + mode);
                    if (!puzzle.Validate(ModeConfig.GetGridSize((GameMode)mode))) throw new Exception("Unsolvable normal level");
                    if (puzzle.minimumMoves != difficulty.Target((GameMode)mode, level)) throw new Exception("Incorrect difficulty");
                    if (level > 0 && puzzle.minimumMoves < difficulty.Target((GameMode)mode, level - 1)) throw new Exception("Difficulty decreased");
                    int[] copy = (int[])puzzle.board.Clone();
                    int actual = 0;
                    // Independently solve by arbitrary swaps; the empty cell can be a swap target.
                    for (int pos = 0; pos < copy.Length - 1; pos++)
                        if (copy[pos] != pos)
                        {
                            int from = Array.IndexOf(copy, pos);
                            copy[from] = copy[pos]; copy[pos] = pos; actual++;
                        }
                    int swaps = NormalPuzzleDifficulty.MinimumSwaps(puzzle.board);
                    if (swaps != actual || swaps == 0) throw new Exception("Invalid drag-swap budget");
                    if (level < 5) earlySwaps += swaps;
                    if (level >= 25) lateSwaps += swaps;
                    checks += 4;
                }
            if (lateSwaps <= earlySwaps * 1.5) throw new Exception("Late levels insufficiently harder for Drag mode");
            Console.WriteLine($"{(GameMode)mode}: slide {difficulty.Target((GameMode)mode, 0)}–{difficulty.Target((GameMode)mode, 29)}, drag average {earlySwaps / 40:F1} → {lateSwaps / 40:F1}");
            checks++;
        }
        Console.WriteLine($"960 normal puzzles validated in {watch.Elapsed.TotalSeconds:F2}s");
        return checks;
    }
}
