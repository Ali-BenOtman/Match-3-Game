using System.Collections.Generic;

namespace Match3.Core
{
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
        /// <summary>A win is always one star. Reaching these scores (after the leftover-move bonus) gives two and three.</summary>
        public int TwoStarScore;
        public int ThreeStarScore;
        public ScoreRules Rules = new ScoreRules();
    }
}
