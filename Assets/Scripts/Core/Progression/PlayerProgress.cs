using System;

namespace Match3.Core
{
    /// <summary>
    /// What the player has achieved so far, and the rules for earning and spending keycaps (the build currency; not to be confused with the 1 to 3 star score rating of a level).
    /// Levels are played in order. Winning the next level for the first time gives 1 keycap.
    /// Replays and levels outside the plan give nothing. Keycaps pay for the current chapter's
    /// build tasks, in order. When the last task is built the chapter is complete, and the
    /// game moves on with AdvanceChapter() (after the "Chapter complete" screen).
    /// </summary>
    public sealed class PlayerProgress
    {
        /// <summary>The highest star rating a level can have.</summary>
        public const int MaxStars = 3;

        private readonly ProgressionPlan plan;
        private readonly int[] stars; // best rating per level, index 0 is level 1

        public PlayerProgress(ProgressionPlan plan)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            this.plan = plan;
            stars = new int[plan.PlayableLevelCount];
        }

        /// <summary>Keycaps earned and not spent yet.</summary>
        public int Keycaps { get; private set; }

        /// <summary>Levels 1..LevelsCompleted have been won.</summary>
        public int LevelsCompleted { get; private set; }

        /// <summary>Index of the chapter (keyboard) being built.</summary>
        public int ChapterIndex { get; private set; }

        /// <summary>How many tasks of the current chapter are built.</summary>
        public int TasksDone { get; private set; }

        public int NextLevel { get { return LevelsCompleted + 1; } }

        public bool IsLevelUnlocked(int levelNumber)
        {
            return levelNumber >= 1 && levelNumber <= NextLevel && levelNumber <= plan.PlayableLevelCount;
        }

        /// <summary>Call when the player wins a level. Returns true if it gave a keycap.</summary>
        public bool CompleteLevel(int levelNumber)
        {
            if (levelNumber != NextLevel || levelNumber > plan.PlayableLevelCount) return false;

            LevelsCompleted++;
            Keycaps++;
            return true;
        }

        /// <summary>The best star rating (0 to 3) saved for a level, 0 if it was never won.</summary>
        public int StarsFor(int levelNumber)
        {
            return levelNumber >= 1 && levelNumber <= stars.Length ? stars[levelNumber - 1] : 0;
        }

        /// <summary>
        /// Keeps the rating of a won level if it beats the saved one. Call after CompleteLevel, also for replays.
        /// Returns true when the saved rating changed.
        /// </summary>
        public bool RecordStars(int levelNumber, int rating)
        {
            if (rating < 0 || rating > MaxStars) throw new ArgumentOutOfRangeException("rating");
            if (levelNumber < 1 || levelNumber > LevelsCompleted || rating <= stars[levelNumber - 1]) return false;

            stars[levelNumber - 1] = rating;
            return true;
        }

        public bool IsChapterComplete
        {
            get { return TasksDone >= plan.GetChapter(ChapterIndex).TaskCount; }
        }

        public bool HasNextChapter { get { return ChapterIndex + 1 < plan.ChapterCount; } }

        /// <summary>True once the last task of the last chapter is built.</summary>
        public bool IsEverythingBuilt { get { return IsChapterComplete && !HasNextChapter; } }

        /// <summary>
        /// How many tasks of any chapter are built: all of them for finished chapters,
        /// TasksDone for the current one, none for chapters not reached yet.
        /// </summary>
        public int TasksDoneIn(int chapterIndex)
        {
            int taskCount = plan.GetChapter(chapterIndex).TaskCount; // also rejects a bad index
            if (chapterIndex < ChapterIndex) return taskCount;
            return chapterIndex == ChapterIndex ? TasksDone : 0;
        }

        /// <summary>Keycap cost of the next task, or 0 when the chapter is already complete.</summary>
        public int NextTaskCost
        {
            get { return IsChapterComplete ? 0 : plan.GetChapter(ChapterIndex).CostOfTask(TasksDone); }
        }

        public bool CanBuildNextTask
        {
            get { return !IsChapterComplete && Keycaps >= NextTaskCost; }
        }

        /// <summary>Spends the keycaps and builds the next task. Returns false if it is not possible.</summary>
        public bool BuildNextTask()
        {
            if (!CanBuildNextTask) return false;

            Keycaps -= NextTaskCost;
            TasksDone++;
            return true;
        }

        /// <summary>Moves to the next keyboard. Only works when this chapter is complete and another exists.</summary>
        public bool AdvanceChapter()
        {
            if (!IsChapterComplete || !HasNextChapter) return false;

            ChapterIndex++;
            TasksDone = 0;
            return true;
        }

        /// <summary>
        /// Rebuilds saved progress. Returns null when the numbers cannot be valid for this plan
        /// (for example a save from an older version), so the caller can start fresh instead.
        /// </summary>
        public static PlayerProgress Restore(ProgressionPlan plan, int keycaps, int levelsCompleted, int chapterIndex, int tasksDone)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            if (keycaps < 0 || levelsCompleted < 0 || levelsCompleted > plan.PlayableLevelCount) return null;
            if (chapterIndex < 0 || chapterIndex >= plan.ChapterCount) return null;
            if (tasksDone < 0 || tasksDone > plan.GetChapter(chapterIndex).TaskCount) return null;

            return new PlayerProgress(plan)
            {
                Keycaps = keycaps,
                LevelsCompleted = levelsCompleted,
                ChapterIndex = chapterIndex,
                TasksDone = tasksDone
            };
        }
    }
}
