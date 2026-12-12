using System;

namespace Slidoo
{
    public static class TileLineSlide
    {
        public static int[] TryCreateDirectional(int[] board, int size, int position, int rowDirection, int columnDirection, out int movedTiles)
        {
            movedTiles = 0;
            if (board == null || size < 2 || board.Length != size * size || position < 0 || position >= board.Length ||
                Math.Abs(rowDirection) + Math.Abs(columnDirection) != 1) return null;
            int empty = Array.IndexOf(board, -1);
            if (empty < 0 || empty == position) return null;
            int rows = empty / size - position / size;
            int columns = empty % size - position % size;
            if (Math.Sign(rows) != rowDirection || Math.Sign(columns) != columnDirection) return null;
            return TryCreate(board, size, position, out movedTiles);
        }

        // Shift the whole segment one cell toward the gap, preserving tile order.
        // Returns a new board so the caller can animate and undo the action atomically.
        public static int[] TryCreate(int[] board, int size, int tappedPosition, out int movedTiles)
        {
            movedTiles = 0;
            if (board == null || size < 2 || board.Length != size * size || tappedPosition < 0 || tappedPosition >= board.Length) return null;
            int empty = Array.IndexOf(board, -1);
            if (empty < 0 || tappedPosition == empty) return null;
            bool sameRow = tappedPosition / size == empty / size;
            bool sameColumn = tappedPosition % size == empty % size;
            if (!sameRow && !sameColumn) return null;
            int step = sameRow ? Math.Sign(tappedPosition - empty) : Math.Sign(tappedPosition - empty) * size;
            var result = (int[])board.Clone();
            for (int gap = empty; gap != tappedPosition; gap += step)
            {
                result[gap] = board[gap + step];
                movedTiles++;
            }
            result[tappedPosition] = -1;
            return result;
        }
    }
}
