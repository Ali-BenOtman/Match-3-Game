namespace Match3.Core
{
    /// <summary>The numbers that decide how many points things are worth. Change them here, not in the rules code.</summary>
    public sealed class ScoreRules
    {
        public int PointsPerTile = 10;
        /// <summary>Extra percent per cascade step: 50 means the first chain reaction is worth 150%, the second 200%.</summary>
        public int CascadeBonusPercent = 50;
        public int BonusPerLeftoverMove = 100;

        public int PointsForClear(int tiles, int cascadeLevel)
        {
            return tiles * PointsPerTile * (100 + CascadeBonusPercent * cascadeLevel) / 100;
        }
    }
}
