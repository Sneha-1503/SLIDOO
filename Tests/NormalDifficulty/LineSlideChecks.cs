using System;
using System.Linq;
using Slidoo;

static class LineSlideChecks
{
    public static int Run()
    {
        int cases = 0;
        for (int size = 3; size <= 6; size++)
        for (int empty = 0; empty < size * size; empty++)
        for (int tap = 0; tap < size * size; tap++)
        {
            var board = Enumerable.Range(0, size * size).ToArray();
            board[empty] = -1;
            var original = (int[])board.Clone();
            var next = TileLineSlide.TryCreate(board, size, tap, out int moves);
            bool valid = tap != empty && (tap / size == empty / size || tap % size == empty % size);
            foreach (var direction in new[] { (row: -1, col: 0), (row: 1, col: 0), (row: 0, col: -1), (row: 0, col: 1) })
            {
                bool towardGap = valid && Math.Sign(empty / size - tap / size) == direction.row &&
                    Math.Sign(empty % size - tap % size) == direction.col;
                var swipe = TileLineSlide.TryCreateDirectional(board, size, tap, direction.row, direction.col, out int swipeMoves);
                if (towardGap ? swipe == null || !swipe.SequenceEqual(next) || swipeMoves != moves : swipe != null || swipeMoves != 0)
                    throw new Exception("Incorrect directional slide");
                cases++;
            }
            if (!board.SequenceEqual(original)) throw new Exception("Input board mutated");
            if (!valid)
            {
                if (next != null || moves != 0) throw new Exception("Invalid tap moved tiles");
            }
            else
            {
                int distance = Math.Abs(tap / size - empty / size) + Math.Abs(tap % size - empty % size);
                if (moves != distance || next[tap] != -1 || !next.OrderBy(x => x).SequenceEqual(board.OrderBy(x => x)))
                    throw new Exception("Incorrect line-slide state");
                // Independent adjacent-move simulation verifies every intermediate tile and untouched cell.
                var expected = (int[])board.Clone();
                int gap = empty;
                while (gap != tap)
                {
                    int source = gap / size == tap / size ? gap + Math.Sign(tap - gap) : gap + size * Math.Sign(tap - gap);
                    expected[gap] = expected[source]; expected[source] = -1; gap = source;
                }
                if (!next.SequenceEqual(expected)) throw new Exception("Tile order changed");
                var restored = TileLineSlide.TryCreate(next, size, empty, out int reverseMoves);
                if (!restored.SequenceEqual(board) || reverseMoves != moves) throw new Exception("Reverse shift failed");
            }
            cases++;
        }
        if (TileLineSlide.TryCreate(null, 3, 0, out _) != null ||
            TileLineSlide.TryCreate(new int[9], 3, 0, out _) != null ||
            TileLineSlide.TryCreate(new int[8], 3, 0, out _) != null)
            throw new Exception("Invalid board accepted");
        return cases + 3;
    }
}
