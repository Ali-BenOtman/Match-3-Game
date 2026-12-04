using System.Collections.Generic;

namespace Match3.Core
{
    /// <summary>Ice under one cell. Hits is how many clears of the piece above it break the ice (1 or 2).</summary>
    public struct IceSpec
    {
        public int Col;
        public int Row;
        public int Hits;

        public IceSpec(int col, int row, int hits)
        {
            Col = col;
            Row = row;
            Hits = hits;
        }
    }

    /// <summary>A block in one cell. Hits is how many hits break it (1 to 3).</summary>
    public struct BlockSpec
    {
        public int Col;
        public int Row;
        public int Hits;

        public BlockSpec(int col, int row, int hits)
        {
            Col = col;
            Row = row;
            Hits = hits;
        }
    }

    /// <summary>Everything that defines one level. Later this is filled from data files.</summary>
    public sealed class LevelConfig
    {
        public int Width = 8;
        public int Height = 8;
        public int ColorCount = 5;
        public int Moves = 20;
        /// <summary>Chance (0 to 100) that a refill piece which would complete a match by itself is rerolled. 0 = plain random.</summary>
        public int RefillAvoidMatchPercent;
        public List<GoalSpec> Goals = new List<GoalSpec>();
        /// <summary>Cells that start with ice under them.</summary>
        public List<IceSpec> Ice = new List<IceSpec>();
        /// <summary>Cells that start with a block in them.</summary>
        public List<BlockSpec> Blocks = new List<BlockSpec>();
        /// <summary>A win is always one star. Reaching these scores (after the leftover-move bonus) gives two and three.</summary>
        public int TwoStarScore;
        public int ThreeStarScore;
        public ScoreRules Rules = new ScoreRules();
    }
}
