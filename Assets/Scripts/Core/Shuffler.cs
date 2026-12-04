using System.Collections.Generic;

namespace Match3.Core
{
    public static class Shuffler
    {
        private const int MaxAttempts = 20;
        private const int MaxRepairSwaps = 500;

        /// <summary>
        /// Rearranges the pieces of a full board (no empty cells except block cells, which stay as they are): shuffles them, then swaps pieces around until
        /// no match is left, so the board keeps exactly the same pieces. If that fails after several tries it
        /// generates a fresh board instead. Adds a <see cref="ShuffleEvent"/> with the new layout.
        /// </summary>
        public static void Shuffle(Board board, IRandom random, List<BoardEvent> events)
        {
            var pieces = new List<Piece>();
            for (int row = 0; row < board.Height; row++)
                for (int col = 0; col < board.Width; col++)
                    if (!board.IsBlock(col, row)) pieces.Add(board.Get(col, row));

            bool playable = false;
            for (int attempt = 0; attempt < MaxAttempts && !playable; attempt++)
            {
                for (int i = pieces.Count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    Piece swapped = pieces[i];
                    pieces[i] = pieces[j];
                    pieces[j] = swapped;
                }

                int index = 0;
                for (int row = 0; row < board.Height; row++)
                    for (int col = 0; col < board.Width; col++)
                        if (!board.IsBlock(col, row)) board.Set(col, row, pieces[index++]);

                // A random order almost always contains matches. Move a matched piece to a random cell until none are left.
                for (int repair = 0; repair < MaxRepairSwaps; repair++)
                {
                    Pos matched;
                    if (!FindMatchedCell(board, out matched)) break;
                    var other = new Pos(random.Next(board.Width), random.Next(board.Height));
                    if (other != matched && !board.IsBlock(other.Col, other.Row)) board.Swap(matched, other);
                }

                playable = !MatchFinder.HasAnyMatch(board) && MoveFinder.HasPossibleMove(board);
            }

            if (!playable) BoardGenerator.Fill(board, random);

            var cells = new List<Pos>();
            var layout = new List<Piece>();
            for (int row = 0; row < board.Height; row++)
            {
                for (int col = 0; col < board.Width; col++)
                {
                    if (board.IsBlock(col, row)) continue;
                    cells.Add(new Pos(col, row));
                    layout.Add(board.Get(col, row));
                }
            }
            events.Add(new ShuffleEvent(cells, layout));
        }

        private static bool FindMatchedCell(Board board, out Pos cell)
        {
            for (int row = 0; row < board.Height; row++)
            {
                for (int col = 0; col < board.Width; col++)
                {
                    if (MatchFinder.HasMatchAt(board, col, row))
                    {
                        cell = new Pos(col, row);
                        return true;
                    }
                }
            }
            cell = new Pos(0, 0);
            return false;
        }
    }
}
