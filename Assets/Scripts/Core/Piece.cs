using System;

namespace Match3.Core
{
    /// <summary>
    /// What a piece does when it fires. Specials keep the colour of the match that made them,
    /// except that a colour bomb never matches anything.
    /// </summary>
    public enum SpecialKind
    {
        None = 0,
        /// <summary>Made by a horizontal match of 4. Clears its whole row.</summary>
        RocketRow = 1,
        /// <summary>Made by a vertical match of 4. Clears its whole column.</summary>
        RocketColumn = 2,
        /// <summary>Made by an L or T match. Clears the cells around it (see <see cref="SpecialEffects.BombRadius"/>).</summary>
        Bomb = 3,
        /// <summary>Made by a match of 5 or more. Swapped with a piece, it clears every piece of that colour.</summary>
        ColorBomb = 4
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

        public bool IsSpecial
        {
            get { return !IsEmpty && Special != SpecialKind.None; }
        }

        /// <summary>False for empty cells and colour bombs: they never form a match.</summary>
        public bool CanMatch
        {
            get { return !IsEmpty && Special != SpecialKind.ColorBomb; }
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
            return IsEmpty ? "empty" : (Special == SpecialKind.None ? "piece(" + Color + ")" : Special + "(" + Color + ")");
        }
    }
}
