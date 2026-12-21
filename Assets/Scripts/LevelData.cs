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
        [Tooltip("Points to reach, or number of tiles to collect. Ignored for ClearIce and ClearBlocks: everything in the layout must be broken")]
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

    [Header("Ice (optional)")]
    [TextArea(8, 10)]
    [Tooltip("One line per board row, TOP row first. '.' = no ice, '1' = ice that breaks on the first hit, '2' = needs two hits. Missing characters mean no ice. Add a ClearIce goal to make breaking it the goal.")]
    public string iceLayout;

    [Header("Ice blocks (optional)")]
    [TextArea(8, 10)]
    [Tooltip("One line per board row, TOP row first. '.' = no block, '1', '2' or '3' = a block that takes that many hits. A match next to a block, or a rocket or bomb over it, hits it once. Add a ClearBlocks goal to make breaking them the goal.")]
    public string blockLayout;

    [Header("Testing (optional)")]
    [TextArea(8, 10)]
    [Tooltip("Start from an exact board. One line per board row, TOP row first. A = red, B = blue, C = green, D = yellow, E = purple. '.' = a random colour. Missing rows or characters are random too. Leave empty for a normal random board. The board must not already contain a match.")]
    public string startBoard;
    [TextArea(8, 10)]
    [Tooltip("Place special pieces on the start board. One line per board row, TOP row first. R = row rocket, C = column rocket, B = bomb, X = colour bomb, '.' = nothing. A special keeps the colour of the piece in that cell. Works with or without a Start Board.")]
    public string specialLayout;
    [Tooltip("0 = a different random game each time. Any other number replays the same board and the same refills (the number used is printed in the Console when the level starts).")]
    public int seed;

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

        config.Ice.AddRange(ParseIce(width, height));
        config.Blocks.AddRange(ParseBlocks(width, height));

        if (goals != null)
        {
            foreach (LevelGoal goal in goals)
            {
                int amount = Mathf.Max(1, goal.amount);
                if (goal.kind == GoalKind.CollectColor)
                {
                    config.Goals.Add(GoalSpec.Collect((int)goal.color, amount));
                }
                else if (goal.kind == GoalKind.ClearBlocks)
                {
                    if (config.Blocks.Count > 0) config.Goals.Add(GoalSpec.ClearBlocks(config.Blocks.Count));
                    else Debug.LogWarning(name + ": has a ClearBlocks goal but the Block Layout has no blocks, so the goal is ignored");
                }
                else if (goal.kind == GoalKind.ClearIce)
                {
                    if (config.Ice.Count > 0) config.Goals.Add(GoalSpec.ClearIce(config.Ice.Count));
                    else Debug.LogWarning(name + ": has a ClearIce goal but the Ice Layout has no ice, so the goal is ignored");
                }
                else
                {
                    config.Goals.Add(GoalSpec.Score(amount));
                }
            }
        }

        if (config.Goals.Count == 0) config.Goals.Add(GoalSpec.Score(Mathf.Max(1, targetScore)));
        return config;
    }

    // The hand-drawn starting board (with any special pieces placed on it), or null when this level starts from a random board.
    public Board BuildStartBoard(int width, int height, int colorCount, IRandom random)
    {
        bool hasStartBoard = !string.IsNullOrWhiteSpace(startBoard);
        bool hasSpecials = !string.IsNullOrWhiteSpace(specialLayout);
        if (!hasStartBoard && !hasSpecials) return null;

        Board board = BoardText.Parse(hasStartBoard ? startBoard : "", width, height, colorCount, random);
        if (hasSpecials) BoardText.ApplySpecials(board, specialLayout);
        return board;
    }

    // Reads the block layout text the same way: '1' to '3' = a block with that many hits.
    private List<BlockSpec> ParseBlocks(int width, int height)
    {
        var blocks = new List<BlockSpec>();
        if (string.IsNullOrEmpty(blockLayout)) return blocks;

        string[] lines = blockLayout.Replace("\r", "").Split('\n');
        for (int line = 0; line < lines.Length && line < height; line++)
        {
            int row = height - 1 - line;
            string text = lines[line].Trim();
            for (int col = 0; col < text.Length && col < width; col++)
            {
                if (text[col] >= '1' && text[col] <= '3') blocks.Add(new BlockSpec(col, row, text[col] - '0'));
            }
        }
        return blocks;
    }

    // Reads the ice layout text. The first line is the TOP row of the board. Characters outside the board are ignored.
    private List<IceSpec> ParseIce(int width, int height)
    {
        var ice = new List<IceSpec>();
        if (string.IsNullOrEmpty(iceLayout)) return ice;

        string[] lines = iceLayout.Replace("\r", "").Split('\n');
        for (int line = 0; line < lines.Length && line < height; line++)
        {
            int row = height - 1 - line;
            string text = lines[line].Trim();
            for (int col = 0; col < text.Length && col < width; col++)
            {
                if (text[col] == '1') ice.Add(new IceSpec(col, row, 1));
                else if (text[col] == '2') ice.Add(new IceSpec(col, row, 2));
            }
        }
        return ice;
    }
}
