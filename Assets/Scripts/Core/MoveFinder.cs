namespace Match3.Core
{
    public static class MoveFinder
    {
        /// <summary>
        /// True when at least one swap of two neighbouring pieces would create a match,
        /// or a special piece could be swapped (a special can always be swapped with a neighbour).
        /// The board is changed temporarily while checking and is restored before returning.
        /// </summary>
        public static bool HasPossibleMove(Board board)
        {
            for (int col = 0; col < board.Width; col++)
                for (int row = 0; row < board.Height; row++)
                    if (board.Get(col, row).IsSpecial) return true;

            for (int col = 0; col < board.Width; col++)
            {
                for (int row = 0; row < board.Height; row++)
                {
                    var here = new Pos(col, row);
                    if (WouldMatch(board, here, new Pos(col + 1, row))) return true;
                    if (WouldMatch(board, here, new Pos(col, row + 1))) return true;
                }
            }
            return false;
        }

        private static bool WouldMatch(Board board, Pos a, Pos b)
        {
            if (!board.InBounds(a) || !board.InBounds(b)) return false;
            if (board.Get(a).IsEmpty || board.Get(b).IsEmpty) return false;

            board.Swap(a, b);
            bool matches = MatchFinder.HasMatchAt(board, a.Col, a.Row) || MatchFinder.HasMatchAt(board, b.Col, b.Row);
            board.Swap(a, b);
            return matches;
        }
    }
}
