using System;

namespace Match3.Core
{
    /// <summary>A rectangular grid of pieces. No Unity types, so it can be tested without the editor.</summary>
    public sealed class Board
    {
        private readonly Piece[,] cells;
        private readonly int[,] ice;

        public int Width { get; private set; }
        public int Height { get; private set; }
        public int ColorCount { get; private set; }

        public Board(int width, int height, int colorCount)
        {
            if (width < 1) throw new ArgumentOutOfRangeException("width");
            if (height < 1) throw new ArgumentOutOfRangeException("height");
            if (colorCount < 1) throw new ArgumentOutOfRangeException("colorCount");

            Width = width;
            Height = height;
            ColorCount = colorCount;
            cells = new Piece[width, height];
            ice = new int[width, height];
            for (int col = 0; col < width; col++)
                for (int row = 0; row < height; row++)
                    cells[col, row] = Piece.Empty;
        }

        public bool InBounds(int col, int row)
        {
            return col >= 0 && col < Width && row >= 0 && row < Height;
        }

        public bool InBounds(Pos pos)
        {
            return InBounds(pos.Col, pos.Row);
        }

        /// <summary>Returns the piece at a cell, or <see cref="Piece.Empty"/> when the cell is outside the board.</summary>
        public Piece Get(int col, int row)
        {
            return InBounds(col, row) ? cells[col, row] : Piece.Empty;
        }

        public Piece Get(Pos pos)
        {
            return Get(pos.Col, pos.Row);
        }

        public void Set(int col, int row, Piece piece)
        {
            if (!InBounds(col, row))
                throw new ArgumentOutOfRangeException("col/row", "Cell " + col + "," + row + " is outside the board");
            cells[col, row] = piece;
        }

        public void Set(Pos pos, Piece piece)
        {
            Set(pos.Col, pos.Row, piece);
        }

        /// <summary>
        /// Ice lies under a cell and stays there while pieces fall over it. Returns the hits it still needs
        /// (0 = no ice), or 0 when the cell is outside the board.
        /// </summary>
        public int GetIce(int col, int row)
        {
            return InBounds(col, row) ? ice[col, row] : 0;
        }

        public int GetIce(Pos pos)
        {
            return GetIce(pos.Col, pos.Row);
        }

        public void SetIce(int col, int row, int hits)
        {
            if (!InBounds(col, row))
                throw new ArgumentOutOfRangeException("col/row", "Cell " + col + "," + row + " is outside the board");
            if (hits < 0) throw new ArgumentOutOfRangeException("hits");
            ice[col, row] = hits;
        }

        /// <summary>How many cells still have ice under them.</summary>
        public int IceCellCount
        {
            get
            {
                int count = 0;
                for (int col = 0; col < Width; col++)
                    for (int row = 0; row < Height; row++)
                        if (ice[col, row] > 0) count++;
                return count;
            }
        }

        public void Swap(Pos a, Pos b)
        {
            Piece pieceA = Get(a);
            Set(a, Get(b));
            Set(b, pieceA);
        }

        public Board Clone()
        {
            var copy = new Board(Width, Height, ColorCount);
            for (int col = 0; col < Width; col++)
                for (int row = 0; row < Height; row++)
                {
                    copy.cells[col, row] = cells[col, row];
                    copy.ice[col, row] = ice[col, row];
                }
            return copy;
        }
    }
}
