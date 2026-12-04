using System.Collections.Generic;

namespace Match3.Core
{
    public static class Gravity
    {
        public const int MaxRerolls = 4;

        /// <summary>
        /// Drops pieces straight down into empty cells. A block stops a piece, so each stretch of a column
        /// between blocks is dropped on its own. Adds a <see cref="FallEvent"/> for each piece that moved.
        /// </summary>
        public static void Collapse(Board board, List<BoardEvent> events)
        {
            for (int col = 0; col < board.Width; col++)
            {
                int write = 0;
                for (int read = 0; read < board.Height; read++)
                {
                    if (board.IsBlock(col, read))
                    {
                        write = read + 1; // the next stretch starts above the block
                        continue;
                    }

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
        /// Only the stretch of a column that reaches the top of the board gets new pieces; a column whose top cell is a block gets none.
        /// <paramref name="avoidMatchPercent"/> (0 to 100) is the chance that a new piece which would complete
        /// a match on its own is rerolled (up to <see cref="MaxRerolls"/> times). 0 means plain random.
        /// </summary>
        public static void Refill(Board board, IRandom random, List<BoardEvent> events, int avoidMatchPercent = 0)
        {
            Refill(board, random, events, avoidMatchPercent, new int[board.Width]);
        }

        // spawned[col] counts the pieces already spawned in that column during this settle, so a later wave starts above the earlier one.
        private static void Refill(Board board, IRandom random, List<BoardEvent> events, int avoidMatchPercent, int[] spawned)
        {
            int top = board.Height - 1;
            for (int col = 0; col < board.Width; col++)
            {
                if (board.IsBlock(col, top)) continue;

                // The top stretch starts just above the highest block in this column (or at the bottom).
                int bottom = 0;
                for (int row = top; row >= 0; row--)
                {
                    if (board.IsBlock(col, row))
                    {
                        bottom = row + 1;
                        break;
                    }
                }

                int firstEmpty = bottom;
                while (firstEmpty <= top && !board.Get(col, firstEmpty).IsEmpty) firstEmpty++;

                for (int row = firstEmpty; row <= top; row++)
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
                    events.Add(new SpawnEvent(new Pos(col, row), piece, board.Height + spawned[col] + (row - firstEmpty)));
                }
                if (firstEmpty <= top) spawned[col] += top - firstEmpty + 1;
            }
        }

        /// <summary>
        /// Moves pieces diagonally into cells that nothing can fall into: an empty cell with a block directly above it
        /// takes the piece from the upper-left or upper-right cell (random when both have one). Returns true if anything moved.
        /// </summary>
        private static bool SlideDiagonally(Board board, IRandom random, List<BoardEvent> events)
        {
            bool moved = false;
            for (int row = 0; row < board.Height - 1; row++)
            {
                for (int col = 0; col < board.Width; col++)
                {
                    if (board.IsBlock(col, row) || !board.Get(col, row).IsEmpty) continue;
                    if (!board.IsBlock(col, row + 1)) continue;

                    bool left = HasPiece(board, col - 1, row + 1);
                    bool right = HasPiece(board, col + 1, row + 1);
                    if (!left && !right) continue;

                    int sourceCol = left && right ? (random.Next(2) == 0 ? col - 1 : col + 1) : (left ? col - 1 : col + 1);
                    Piece piece = board.Get(sourceCol, row + 1);
                    board.Set(col, row, piece);
                    board.Set(sourceCol, row + 1, Piece.Empty);
                    events.Add(new FallEvent(new Pos(sourceCol, row + 1), new Pos(col, row), piece));
                    moved = true;
                }
            }
            return moved;
        }

        private static bool HasPiece(Board board, int col, int row)
        {
            return board.InBounds(col, row) && !board.Get(col, row).IsEmpty;
        }

        /// <summary>
        /// Everything that happens after a clear: pieces fall, new pieces spawn at the top, and pieces slide diagonally
        /// around blocks, repeated until nothing more moves. Without blocks this is exactly Collapse then Refill.
        /// </summary>
        public static void Settle(Board board, IRandom random, List<BoardEvent> events, int avoidMatchPercent = 0)
        {
            var spawned = new int[board.Width];
            int guard = 10 * board.Width * board.Height + 10;
            for (int round = 0; round < guard; round++)
            {
                Collapse(board, events);
                Refill(board, random, events, avoidMatchPercent, spawned);
                if (!SlideDiagonally(board, random, events)) return;
            }
            throw new System.InvalidOperationException("The board did not settle");
        }

        /// <summary>
        /// True when every cell that is not a block can get a piece: either it is under open space that reaches the top,
        /// or a block is above it and a neighbouring cell on the row above can feed it diagonally.
        /// A level with a cell that fails this would leave a permanent hole, so it is refused.
        /// Returns the first cell that can never be filled, or null.
        /// </summary>
        public static Pos? FindUnfillableCell(Board board)
        {
            int top = board.Height - 1;
            var fed = new bool[board.Width, board.Height];
            for (int row = top; row >= 0; row--)
            {
                for (int col = 0; col < board.Width; col++)
                {
                    if (board.IsBlock(col, row)) continue;

                    if (row == top) fed[col, row] = true;
                    else if (!board.IsBlock(col, row + 1)) fed[col, row] = fed[col, row + 1];
                    else fed[col, row] = IsFed(board, fed, col - 1, row + 1) || IsFed(board, fed, col + 1, row + 1);

                    if (!fed[col, row]) return new Pos(col, row);
                }
            }
            return null;
        }

        private static bool IsFed(Board board, bool[,] fed, int col, int row)
        {
            return board.InBounds(col, row) && !board.IsBlock(col, row) && fed[col, row];
        }
    }
}
