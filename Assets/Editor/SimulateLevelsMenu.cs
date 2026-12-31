using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Match3.Core;
using Match3.Tools;
using UnityEditor;
using UnityEngine;

// SimulateLevelsMenu.cs
// Menu "Match3 > Simulate all levels": the bot plays every level that gives a keycap, and the win rates are
// written to the Console and to docs/LEVEL_BALANCE.md. It only reads the level assets.
public static class SimulateLevelsMenu
{
    private const int GamesPerLevel = 200;
    // The same as the GameBoard in the game scene
    private const int Width = 8;
    private const int Height = 8;
    private const int ColorCount = 5;
    // Win rates outside this range are listed for a person to look at
    private const double HardBelowPercent = 30;
    private const double EasyAbovePercent = 95;

    [MenuItem("Match3/Simulate all levels")]
    public static void SimulateAllLevels()
    {
        List<LevelData> levels = FindPlayableLevels();
        var table = new StringBuilder();
        var toCheck = new List<string>();

        table.AppendLine("| Level | Moves allowed | Games | Win rate | Median moves to win |");
        table.AppendLine("|---:|---:|---:|---:|---:|");

        try
        {
            for (int i = 0; i < levels.Count; i++)
            {
                LevelData level = levels[i];
                EditorUtility.DisplayProgressBar("Simulating levels", level.name, (float)i / levels.Count);

                LevelConfig config = level.ToConfig(Width, Height, ColorCount);
                SimulationResult result = LevelSimulator.Run(random => NewGame(level, config, random), GamesPerLevel);

                string percent = result.WinPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%";
                string median = result.Wins > 0 ? result.MedianMovesToWin.ToString("0.#", CultureInfo.InvariantCulture) : "-";
                table.AppendLine("| " + level.levelNumber + " | " + config.Moves + " | " + result.Games + " | " + percent + " | " + median + " |");
                Debug.Log("Level " + level.levelNumber + ": win rate " + percent + ", median moves to win " + median);

                if (result.WinPercent < HardBelowPercent) toCheck.Add("- Level " + level.levelNumber + " may be too hard (" + percent + ")");
                else if (result.WinPercent > EasyAbovePercent) toCheck.Add("- Level " + level.levelNumber + " may be too easy (" + percent + ")");
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        string path = Path.Combine(Application.dataPath, "..", "docs", "LEVEL_BALANCE.md");
        File.WriteAllText(path, Report(table.ToString(), toCheck));
        Debug.Log("Wrote " + Path.GetFullPath(path));
    }

    // Levels above the playable count are test boards, so they are left out.
    private static List<LevelData> FindPlayableLevels()
    {
        int playable = int.MaxValue;
        foreach (string guid in AssetDatabase.FindAssets("t:ProgressionConfig"))
            playable = AssetDatabase.LoadAssetAtPath<ProgressionConfig>(AssetDatabase.GUIDToAssetPath(guid)).PlayableLevelCount;

        var levels = new List<LevelData>();
        foreach (string guid in AssetDatabase.FindAssets("t:LevelData"))
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(AssetDatabase.GUIDToAssetPath(guid));
            if (level.levelNumber <= playable) levels.Add(level);
        }
        levels.Sort((a, b) => a.levelNumber.CompareTo(b.levelNumber));
        return levels;
    }

    // Builds a game the same way GameBoard.StartLevel does
    private static Match3Game NewGame(LevelData level, LevelConfig config, IRandom random)
    {
        Board start = level.BuildStartBoard(Width, Height, ColorCount, random);
        return start != null ? new Match3Game(config, start, random) : new Match3Game(config, random);
    }

    private static string Report(string table, List<string> toCheck)
    {
        var text = new StringBuilder();
        text.AppendLine("# Level balance");
        text.AppendLine();
        text.AppendLine("Written by **Match3 > Simulate all levels**. Do not edit by hand; run it again after changing a level.");
        text.AppendLine();
        text.AppendLine("A greedy bot plays each level with seeds 1 to " + GamesPerLevel + ". It takes the swap whose first clear is worth the most");
        text.AppendLine("and does not plan cascades or special pieces, so its win rates are not those of a person. Use them to compare levels.");
        text.AppendLine();
        text.Append(table);
        text.AppendLine();
        text.AppendLine("## Worth a look");
        text.AppendLine();
        text.AppendLine("Win rate below " + HardBelowPercent + "% or above " + EasyAbovePercent + "%. No level was changed.");
        text.AppendLine();
        text.AppendLine(toCheck.Count > 0 ? string.Join("\n", toCheck) : "None.");
        return text.ToString();
    }
}
