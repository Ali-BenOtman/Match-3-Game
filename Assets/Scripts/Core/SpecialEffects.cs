using System.Collections.Generic;

namespace Match3.Core
{
    /// <summary>What each special piece hits when it fires.</summary>
    public static class SpecialEffects
    {
        /// <summary>A bomb clears every cell within this many cells in each direction (2 = a 5x5 square).</summary>
        public const int BombRadius = 2;

        /// <summary>Colour bomb target meaning "every piece on the board" (two colour bombs swapped together).</summary>
        public const int AllColors = -2;

        /// <summary>Colour bomb target meaning "pick the colour that is most common on the board" (a colour bomb hit by another special).</summary>
        public const int PickMostCommon = -1;

        /// <summary>Adds the cells a special at <paramref name="at"/> hits, itself included. Empty cells are skipped.</summary>
        public static void CollectCells(Board board, Pos at, Piece piece, int targetColor, List<Pos> into)
        {
            switch (piece.Special)
            {
                case SpecialKind.RocketRow:
                    for (int col = 0; col < board.Width; col++) AddIfPiece(board, new Pos(col, at.Row), into);
                    break;

                case SpecialKind.RocketColumn:
                    for (int row = 0; row < board.Height; row++) AddIfPiece(board, new Pos(at.Col, row), into);
                    break;

                case SpecialKind.Bomb:
                    for (int dc = -BombRadius; dc <= BombRadius; dc++)
                        for (int dr = -BombRadius; dr <= BombRadius; dr++)
                            AddIfPiece(board, new Pos(at.Col + dc, at.Row + dr), into);
                    break;

                case SpecialKind.ColorBomb:
                    int color = targetColor == PickMostCommon ? MostCommonColor(board) : targetColor;
                    for (int col = 0; col < board.Width; col++)
                    {
                        for (int row = 0; row < board.Height; row++)
                        {
                            Piece p = board.Get(col, row);
                            if (p.IsEmpty) continue;
                            if (targetColor == AllColors || p.Color == color) into.Add(new Pos(col, row));
                        }
                    }
                    AddIfPiece(board, at, into); // the bomb itself
                    break;
            }
        }

        /// <summary>
        /// Adds the cells with a block that a special at <paramref name="at"/> blasts over (a block is not a piece, so
        /// <see cref="CollectCells"/> leaves it out). Rockets cover their whole row or column and a bomb its square;
        /// a colour bomb only hits pieces.
        /// </summary>
        public static void CollectBlocks(Board board, Pos at, Piece piece, List<Pos> into)
        {
            switch (piece.Special)
            {
                case SpecialKind.RocketRow:
                    for (int col = 0; col < board.Width; col++) AddIfBlock(board, new Pos(col, at.Row), into);
                    break;

                case SpecialKind.RocketColumn:
                    for (int row = 0; row < board.Height; row++) AddIfBlock(board, new Pos(at.Col, row), into);
                    break;

                case SpecialKind.Bomb:
                    for (int dc = -BombRadius; dc <= BombRadius; dc++)
                        for (int dr = -BombRadius; dr <= BombRadius; dr++)
                            AddIfBlock(board, new Pos(at.Col + dc, at.Row + dr), into);
                    break;
            }
        }

        private static void AddIfBlock(Board board, Pos pos, List<Pos> into)
        {
            if (board.IsBlock(pos.Col, pos.Row) && !into.Contains(pos)) into.Add(pos);
        }

        /// <summary>The colour with the most pieces on the board (the lowest index wins a tie). Colour bombs are not counted.</summary>
        public static int MostCommonColor(Board board)
        {
            var counts = new int[board.ColorCount];
            for (int col = 0; col < board.Width; col++)
            {
                for (int row = 0; row < board.Height; row++)
                {
                    Piece p = board.Get(col, row);
                    if (p.CanMatch && p.Color < counts.Length) counts[p.Color]++;
                }
            }

            int best = 0;
            for (int color = 1; color < counts.Length; color++)
                if (counts[color] > counts[best]) best = color;
            return best;
        }

        private static void AddIfPiece(Board board, Pos pos, List<Pos> into)
        {
            if (board.InBounds(pos) && !board.Get(pos).IsEmpty && !into.Contains(pos)) into.Add(pos);
        }
    }
}
