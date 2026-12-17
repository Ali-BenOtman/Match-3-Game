using System;

namespace Match3.Core
{
    /// <summary>
    /// Builds a starting board from text, so a level can start from an exact layout (for sandbox levels and testing).
    /// </summary>
    public static class BoardText
    {
        /// <summary>
        /// Rows are written TOP to BOTTOM. 'A' is colour 0, 'B' is colour 1, and so on (any other character, such as '.',
        /// means "pick a random colour"). Random cells are filled so they do not complete a match by themselves.
        /// Missing rows or characters count as random, and anything outside the board is ignored.
        /// </summary>
        public static Board Parse(string text, int width, int height, int colorCount, IRandom random)
        {
            if (random == null) throw new ArgumentNullException("random");

            var board = new Board(width, height, colorCount);
            string[] lines = (text ?? "").Replace("\r", "").Split('\n');

            for (int line = 0; line < lines.Length && line < height; line++)
            {
                int row = height - 1 - line;
                string rowText = lines[line].Trim();
                for (int col = 0; col < rowText.Length && col < width; col++)
                {
                    int color = char.ToUpperInvariant(rowText[col]) - 'A';
                    if (color >= 0 && color < colorCount) board.Set(col, row, new Piece(color));
                }
            }

            FillRandomCells(board, random);
            return board;
        }

        // Each empty cell gets a random colour, trying the other colours in turn if the first would make a match.
        private static void FillRandomCells(Board board, IRandom random)
        {
            for (int row = 0; row < board.Height; row++)
            {
                for (int col = 0; col < board.Width; col++)
                {
                    if (!board.Get(col, row).IsEmpty) continue;

                    int first = random.Next(board.ColorCount);
                    for (int i = 0; i < board.ColorCount; i++)
                    {
                        board.Set(col, row, new Piece((first + i) % board.ColorCount));
                        if (!MatchFinder.HasMatchAt(board, col, row)) break;
                    }
                }
            }
        }
    }
}
