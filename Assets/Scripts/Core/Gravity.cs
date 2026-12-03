using System.Collections.Generic;

namespace Match3.Core
{
    public static class Gravity
    {
        public const int MaxRerolls = 4;

        /// <summary>Drops pieces down into empty cells. Adds a <see cref="FallEvent"/> for each piece that moved.</summary>
        public static void Collapse(Board board, List<BoardEvent> events)
        {
            for (int col = 0; col < board.Width; col++)
            {
                int write = 0;
                for (int read = 0; read < board.Height; read++)
                {
                    Piece piece = board.Get(col, read);
                    if (piece.IsEmpty) continue;

                    if (read != write)
                    {
                        board.Set(col, write, piece);
                        board.Set(col, read, Piece.Empty);
                        events.Add(new FallEvent(new Pos(col, read), new Pos(col, write), piece));
                    }
                    write++;
                }
            }
        }

        /// <summary>
        /// Fills empty cells at the top of each column with new random pieces, column by column from the left,
        /// bottom to top. Adds a <see cref="SpawnEvent"/> for each. Call <see cref="Collapse"/> first.
        /// <paramref name="avoidMatchPercent"/> (0 to 100) is the chance that a new piece which would complete
        /// a match on its own is rerolled (up to <see cref="MaxRerolls"/> times). 0 means plain random.
        /// </summary>
        public static void Refill(Board board, IRandom random, List<BoardEvent> events, int avoidMatchPercent = 0)
        {
            for (int col = 0; col < board.Width; col++)
            {
                int firstEmpty = 0;
                while (firstEmpty < board.Height && !board.Get(col, firstEmpty).IsEmpty) firstEmpty++;

                for (int row = firstEmpty; row < board.Height; row++)
                {
                    var piece = new Piece(random.Next(board.ColorCount));
                    board.Set(col, row, piece);

                    if (avoidMatchPercent > 0 && MatchFinder.HasMatchAt(board, col, row)
                        && random.Next(100) < avoidMatchPercent)
                    {
                        for (int i = 0; i < MaxRerolls && MatchFinder.HasMatchAt(board, col, row); i++)
                        {
                            piece = new Piece(random.Next(board.ColorCount));
                            board.Set(col, row, piece);
                        }
                    }

                    // All new pieces in a column start stacked just above the top and fall the same distance.
                    events.Add(new SpawnEvent(new Pos(col, row), piece, board.Height + (row - firstEmpty)));
                }
            }
        }
    }
}
