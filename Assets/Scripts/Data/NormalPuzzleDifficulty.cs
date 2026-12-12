using System;

namespace Slidoo
{
    [Serializable]
    public class NormalPuzzleDifficulty
    {
        // Mode order: Easy, Medium, Hard, Master. Edited on LevelController.
        public int[] firstLevelMoves = { 3, 6, 8, 10 };
        public int[] lastLevelMoves = { 20, 45, 80, 96 };
        public int candidateCount = 4;

        public int Target(GameMode mode, int levelIndex)
        {
            int index = (int)mode;
            int[] defaultsStart = { 3, 6, 8, 10 }, defaultsEnd = { 20, 45, 80, 96 };
            int start = firstLevelMoves != null && firstLevelMoves.Length > index ? firstLevelMoves[index] : defaultsStart[index];
            int end = lastLevelMoves != null && lastLevelMoves.Length > index ? lastLevelMoves[index] : defaultsEnd[index];
            // Keep inspector values within practical monotone-walk generation limits.
            end = Math.Max(1, Math.Min(defaultsEnd[index], end));
            start = Math.Max(1, Math.Min(end, start));
            double t = Math.Max(0, Math.Min(ModeConfig.LevelsPerMode - 1, levelIndex)) / (double)(ModeConfig.LevelsPerMode - 1);
            return start + (int)Math.Round((end - start) * t);
        }

        public ChallengePuzzle Generate(GameMode mode, int levelIndex, int seed)
        {
            int size = ModeConfig.GetGridSize(mode), target = Target(mode, levelIndex);
            var random = new Random(seed);
            ChallengePuzzle best = null;
            int bestScore = -1;
            for (int i = 0; i < Math.Max(1, Math.Min(8, candidateCount)); i++)
            {
                // Every move increases Manhattan distance. This forbids both reversals
                // and repeated states, and provides a shortest legal solution of target moves.
                ChallengePuzzle candidate;
                try { candidate = ChallengePuzzle.Generate(size, target, target, random.Next()); }
                catch (InvalidOperationException) { continue; }
                int misplaced = 0;
                for (int p = 0; p < candidate.board.Length; p++)
                    if (candidate.board[p] >= 0 && candidate.board[p] != p) misplaced++;
                int score = MinimumSwaps(candidate.board) * candidate.board.Length + misplaced;
                if (score > bestScore) { best = candidate; bestScore = score; }
            }
            // A rare exhausted search must not prevent a player from opening a level.
            // Preserve solvability and use the actual returned length for star scoring.
            while (best == null)
            {
                try { best = ChallengePuzzle.Generate(size, target, target, random.Next()); }
                catch (InvalidOperationException) { target = Math.Max(1, target - 1); }
            }
            return best;
        }

        // Exact minimum arbitrary swaps, treating the empty space as the last tile.
        // Drag can swap with either another tile or the empty space.
        public static int MinimumSwaps(int[] board)
        {
            var visited = new bool[board.Length];
            int swaps = 0;
            for (int p = 0; p < board.Length; p++)
            {
                if (visited[p]) continue;
                int length = 0, next = p;
                while (!visited[next])
                {
                    visited[next] = true;
                    length++;
                    next = board[next] < 0 ? board.Length - 1 : board[next];
                }
                swaps += length - 1;
            }
            return swaps;
        }
    }
}
