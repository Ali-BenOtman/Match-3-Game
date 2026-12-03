using System;
using System.Collections.Generic;
using Match3.Core;
using UnityEngine;


[CreateAssetMenu(fileName =  "Level", menuName = "Match3/Level Data")]
public class LevelData : ScriptableObject
{
    // One thing the player must do to win the level.
    [Serializable]
    public struct LevelGoal
    {
        public GoalKind kind;
        [Tooltip("Only used when kind is CollectColor")]
        public TileType color;
        [Tooltip("Points to reach, or number of tiles to collect")]
        public int amount;
    }

    [Header("Level Info")]
    public int levelNumber;
    public string levelName;


    [Header("Level Settings")]
    [Tooltip("Used only when the Goals list below is empty: then the level is won by reaching this score")]
    public int targetScore;
    public int movesAllowed;

    [Header("Goals (the level is won when ALL are done)")]
    public List<LevelGoal> goals = new List<LevelGoal>();

    [Header("Star Requirements")]
    [Tooltip("Not used any more: a win is always worth one star")]
    public int oneStarScore;
    public int twoStarScore;
    public int threeStarScore;

    // Chance that a refill tile which would complete a match by itself gets rerolled.
    // Measured on 4500 random moves: 0 gave 66 moves worth 500+ points, 70 gives 13.
    private const int DefaultRefillAvoidMatchPercent = 70;

    // Converts this level into the settings the game core understands.
    // Winning means completing every goal. Stars: 1 for a win, 2 and 3 at the star scores.
    public LevelConfig ToConfig(int width, int height, int colorCount)
    {
        var config = new LevelConfig
        {
            Width = width,
            Height = height,
            ColorCount = colorCount,
            Moves = movesAllowed,
            TwoStarScore = twoStarScore,
            ThreeStarScore = threeStarScore,
            RefillAvoidMatchPercent = DefaultRefillAvoidMatchPercent
        };

        if (goals != null && goals.Count > 0)
        {
            foreach (LevelGoal goal in goals)
            {
                int amount = Mathf.Max(1, goal.amount);
                if (goal.kind == GoalKind.CollectColor)
                    config.Goals.Add(GoalSpec.Collect((int)goal.color, amount));
                else
                    config.Goals.Add(GoalSpec.Score(amount));
            }
        }
        else
        {
            config.Goals.Add(GoalSpec.Score(Mathf.Max(1, targetScore)));
        }
        return config;
    }
}
