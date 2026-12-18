using Match3.Core;
using UnityEngine;

// ProgressionConfig.cs
// The list of keyboards (chapters) in order, and how many levels give keycaps.
// Create one with: right-click in Project > Create > Match3 > Progression Config.
// Every script that needs progress (the hub, later the game scene) points to this same asset.
[CreateAssetMenu(fileName = "ProgressionConfig", menuName = "Match3/Progression Config")]
public class ProgressionConfig : ScriptableObject
{
    [Tooltip("The keyboards, in the order the player builds them")]
    [SerializeField] private ChapterData[] chapters;

    [Tooltip("How many levels count towards keycaps (levels are numbered from 1). Test levels above this give no keycaps.")]
    [SerializeField] private int playableLevelCount = 10;

    public int ChapterCount { get { return chapters.Length; } }
    public int PlayableLevelCount { get { return playableLevelCount; } }

    public ChapterData GetChapter(int index)
    {
        return chapters[index];
    }

    public ProgressionPlan BuildPlan()
    {
        var chapterPlans = new ChapterPlan[chapters.Length];
        for (int i = 0; i < chapters.Length; i++)
        {
            chapterPlans[i] = new ChapterPlan(chapters[i].TaskCosts());
        }
        return new ProgressionPlan(playableLevelCount, chapterPlans);
    }

    public ProgressRepository CreateRepository()
    {
        return new ProgressRepository(new PlayerPrefsProgressStore(), BuildPlan());
    }
}
