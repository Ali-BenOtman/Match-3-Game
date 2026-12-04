using System;
using System.Collections.Generic;

namespace Match3.Core
{
    public static class BoardGenerator
    {
        private const int MaxAttempts = 1000;

        /// <summary>
        /// Fills every cell that is not a block with a random piece so that the board has no ready-made match
        /// and at least one possible move. Needs at least 3 colours.
        /// </summary>
        public static void Fill(Board board, IRandom random)
        {
            if (board.ColorCount < 3)
                throw new InvalidOperationException("A playable board needs at least 3 colours");

            var allowed = new List<int>();
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                for (int row = 0; row < board.Height; row++)
                {
                    for (int col = 0; col < board.Width; col++)
                    {
                        if (board.IsBlock(col, row)) continue;

                        allowed.Clear();
                        for (int color = 0; color < board.ColorCount; color++) allowed.Add(color);

                        // Do not complete a run of three to the left or below.
                        if (col >= 2 && board.Get(col - 1, row).Color == board.Get(col - 2, row).Color)
                            allowed.Remove(board.Get(col - 1, row).Color);
                        if (row >= 2 && board.Get(col, row - 1).Color == board.Get(col, row - 2).Color)
                            allowed.Remove(board.Get(col, row - 1).Color);

                        board.Set(col, row, new Piece(allowed[random.Next(allowed.Count)]));
                    }
                }

                if (MoveFinder.HasPossibleMove(board)) return;
            }

            throw new InvalidOperationException("Could not generate a playable board in " + MaxAttempts + " attempts");
        }
    }
}
