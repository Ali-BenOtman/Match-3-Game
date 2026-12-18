using System;
using Match3.Core;
using UnityEngine;

// ChapterData.cs
// One keyboard (one chapter): its name, colours, build tasks and click sound.
// Create one per keyboard with: right-click in Project > Create > Match3 > Chapter Data.
[CreateAssetMenu(fileName = "Chapter", menuName = "Match3/Chapter Data")]
public class ChapterData : ScriptableObject
{
    // One step of rebuilding the keyboard. It costs keycaps (the field keeps its old name, starCost, so saved assets still load) and puts whole rows of keys back.
    [Serializable]
    public struct BuildTask
    {
        public string name;
        [Tooltip("Keycaps needed to build this task (at least 1)")]
        public int starCost;
        [Tooltip("Which keyboard rows this task puts back. Row 0 is the top (number) row, row 4 the bottom (space bar) row. Leave empty for a task that places no keys.")]
        public int[] keyRows;
    }

    [Header("Info")]
    public string chapterName = "Keyboard";

    [Header("Colours (placeholders until real art exists)")]
    [Tooltip("The keyboard body while it is still broken (before task 1 is built)")]
    public Color caseBrokenColor = new Color(0.35f, 0.33f, 0.33f);
    [Tooltip("The keyboard body once task 1 (the first task) is built")]
    public Color caseColor = new Color(0.16f, 0.18f, 0.24f);
    public Color keycapColor = new Color(0.92f, 0.92f, 0.95f);
    public Color keyLabelColor = new Color(0.2f, 0.2f, 0.25f);
    [Tooltip("The empty slot shown where a key has not been built yet")]
    public Color socketColor = new Color(0f, 0f, 0f, 0.35f);

    [Header("Build tasks (built in this order). The FIRST task also repairs the keyboard body.")]
    public BuildTask[] tasks;

    [Header("Sound")]
    [Tooltip("The real key sound. Leave empty to use the generated placeholder click below.")]
    public AudioClip keyClick;
    [Tooltip("Placeholder click: pitch of the tone. High (about 2800) is clicky, low (about 180) is a deep thock.")]
    public float placeholderToneHz = 2800f;
    [Tooltip("Placeholder click: how fast the tone fades, in seconds")]
    public float placeholderDecay = 0.012f;
    [Tooltip("Placeholder click: 0 = pure tone, 1 = pure noise tick")]
    [Range(0f, 1f)] public float placeholderNoise = 0.5f;
    [Tooltip("Placeholder click: total length in seconds")]
    public float placeholderLength = 0.08f;

    public int[] TaskCosts()
    {
        var costs = new int[tasks.Length];
        for (int i = 0; i < tasks.Length; i++) costs[i] = tasks[i].starCost;
        return costs;
    }

    // Keeps the data valid while it is being edited in the Inspector.
    void OnValidate()
    {
        if (tasks == null) return;

        var rowUsed = new bool[KeyboardLayout.RowCount];
        for (int i = 0; i < tasks.Length; i++)
        {
            if (tasks[i].starCost < 1) tasks[i].starCost = 1;
            if (tasks[i].keyRows == null) continue;

            foreach (int row in tasks[i].keyRows)
            {
                if (row < 0 || row >= KeyboardLayout.RowCount)
                {
                    Debug.LogWarning(name + ": task " + i + " uses row " + row + ", but rows go from 0 to " + (KeyboardLayout.RowCount - 1), this);
                }
                else if (rowUsed[row])
                {
                    Debug.LogWarning(name + ": row " + row + " is built by more than one task", this);
                }
                else
                {
                    rowUsed[row] = true;
                }
            }
        }

        for (int row = 0; row < rowUsed.Length; row++)
        {
            if (!rowUsed[row]) Debug.LogWarning(name + ": no task builds row " + row + ", so those keys would never appear", this);
        }
    }
}
