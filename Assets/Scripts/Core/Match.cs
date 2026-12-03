using System.Collections.Generic;

namespace Match3.Core
{
    public enum MatchShape
    {
        /// <summary>A straight run of 3 or more.</summary>
        Line,
        /// <summary>Two runs meeting at the end of both (a corner).</summary>
        L,
        /// <summary>Two runs crossing, where at least one is crossed away from its end (also covers a cross).</summary>
        T
    }

    /// <summary>A group of connected cells of one colour that form a match. Day 4 uses the shape to create special pieces.</summary>
    public sealed class Match
    {
        public readonly int Color;
        public readonly List<Pos> Cells;
        public readonly MatchShape Shape;
        /// <summary>Length of the longest straight run in the group (3, 4, 5, ...).</summary>
        public readonly int LongestRun;
        /// <summary>True when the longest straight run goes left-right.</summary>
        public readonly bool LongestRunHorizontal;

        public Match(int color, List<Pos> cells, MatchShape shape, int longestRun, bool longestRunHorizontal)
        {
            Color = color;
            Cells = cells;
            Shape = shape;
            LongestRun = longestRun;
            LongestRunHorizontal = longestRunHorizontal;
        }

        /// <summary>The special piece this match creates, or None for a plain match of 3.</summary>
        public SpecialKind SpecialCreated
        {
            get
            {
                if (LongestRun >= 5) return SpecialKind.ColorBomb;
                if (Shape != MatchShape.Line) return SpecialKind.Bomb;
                if (LongestRun == 4) return LongestRunHorizontal ? SpecialKind.RocketRow : SpecialKind.RocketColumn;
                return SpecialKind.None;
            }
        }
    }
}
