using System;

namespace Match3.Core
{
    /// <summary>
    /// Special pieces (line clearer, bomb, colour bomb) are added on Day 4.
    /// The field exists now so the rest of the code does not change when they arrive.
    /// </summary>
    public enum SpecialKind
    {
        None = 0
    }

    /// <summary>A piece on the board: a colour index (0 and up) and an optional special kind.</summary>
    public struct Piece : IEquatable<Piece>
    {
        public static readonly Piece Empty = new Piece(-1, SpecialKind.None);

        public readonly int Color;
        public readonly SpecialKind Special;

        public Piece(int color, SpecialKind special = SpecialKind.None)
        {
            Color = color;
            Special = special;
        }

        public bool IsEmpty
        {
            get { return Color < 0; }
        }

        public bool Equals(Piece other)
        {
            return Color == other.Color && Special == other.Special;
        }

        public override bool Equals(object obj)
        {
            return obj is Piece && Equals((Piece)obj);
        }

        public override int GetHashCode()
        {
            return (Color * 397) ^ (int)Special;
        }

        public static bool operator ==(Piece a, Piece b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(Piece a, Piece b)
        {
            return !a.Equals(b);
        }

        public override string ToString()
        {
            return IsEmpty ? "empty" : "piece(" + Color + ")";
        }
    }
}
