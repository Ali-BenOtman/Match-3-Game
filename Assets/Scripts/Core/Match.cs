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

        public Match(int color, List<Pos> cells, MatchShape shape, int longestRun)
        {
            Color = color;
            Cells = cells;
            Shape = shape;
            LongestRun = longestRun;
        }
    }
}
