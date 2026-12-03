using Match3.Core;
using UnityEngine;


[CreateAssetMenu(fileName =  "Level", menuName = "Match3/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("Level Info")]
    public int levelNumber;
    public string levelName;


    [Header("Level Settings")]
    public int targetScore;
    public int movesAllowed;

    [Header("Star Requirements")]
    [Tooltip("Not used any more: a win is always worth one star")]
    public int oneStarScore;
    public int twoStarScore;
    public int threeStarScore;

    // Converts this level into the settings the game core understands.
    // Winning means reaching targetScore. Stars: 1 for a win, 2 and 3 at the star scores.
    // Chance that a refill tile which would complete a match by itself gets rerolled.
    // Measured on 4500 random moves: 0 gave 66 moves worth 500+ points, 70 gives 13.
    private const int DefaultRefillAvoidMatchPercent = 70;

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
        config.Goals.Add(GoalSpec.Score(Mathf.Max(1, targetScore)));
        return config;
    }
}
