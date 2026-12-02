using System;

namespace Match3.Core
{
    /// <summary>
    /// A cell position. Column 0 is the left edge and row 0 is the BOTTOM edge:
    /// pieces fall toward row 0.
    /// </summary>
    public struct Pos : IEquatable<Pos>
    {
        public readonly int Col;
        public readonly int Row;

        public Pos(int col, int row)
        {
            Col = col;
            Row = row;
        }

        public bool IsAdjacentTo(Pos other)
        {
            return Math.Abs(Col - other.Col) + Math.Abs(Row - other.Row) == 1;
        }

        public bool Equals(Pos other)
        {
            return Col == other.Col && Row == other.Row;
        }

        public override bool Equals(object obj)
        {
            return obj is Pos && Equals((Pos)obj);
        }

        public override int GetHashCode()
        {
            return (Col * 397) ^ Row;
        }

        public static bool operator ==(Pos a, Pos b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(Pos a, Pos b)
        {
            return !a.Equals(b);
        }

        public override string ToString()
        {
            return "(" + Col + "," + Row + ")";
        }
    }
}
