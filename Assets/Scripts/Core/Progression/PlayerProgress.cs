using System;

namespace Match3.Core
{
    /// <summary>
    /// What the player has achieved so far, and the rules for earning and spending stars.
    /// Levels are played in order. Winning the next level for the first time gives 1 star.
    /// Replays and levels outside the plan give nothing. Stars pay for the current chapter's
    /// build tasks, in order. When the last task is built the chapter is complete, and the
    /// game moves on with AdvanceChapter() (after the "Chapter complete" screen).
    /// </summary>
    public sealed class PlayerProgress
    {
        private readonly ProgressionPlan plan;

        public PlayerProgress(ProgressionPlan plan)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            this.plan = plan;
        }

        /// <summary>Stars earned and not spent yet.</summary>
        public int Stars { get; private set; }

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

        /// <summary>Call when the player wins a level. Returns true if it gave a star.</summary>
        public bool CompleteLevel(int levelNumber)
        {
            if (levelNumber != NextLevel || levelNumber > plan.PlayableLevelCount) return false;

            LevelsCompleted++;
            Stars++;
            return true;
        }

        public bool IsChapterComplete
        {
            get { return TasksDone >= plan.GetChapter(ChapterIndex).TaskCount; }
        }

        public bool HasNextChapter { get { return ChapterIndex + 1 < plan.ChapterCount; } }

        /// <summary>True once the last task of the last chapter is built.</summary>
        public bool IsEverythingBuilt { get { return IsChapterComplete && !HasNextChapter; } }

        /// <summary>Star cost of the next task, or 0 when the chapter is already complete.</summary>
        public int NextTaskCost
        {
            get { return IsChapterComplete ? 0 : plan.GetChapter(ChapterIndex).CostOfTask(TasksDone); }
        }

        public bool CanBuildNextTask
        {
            get { return !IsChapterComplete && Stars >= NextTaskCost; }
        }

        /// <summary>Spends the stars and builds the next task. Returns false if it is not possible.</summary>
        public bool BuildNextTask()
        {
            if (!CanBuildNextTask) return false;

            Stars -= NextTaskCost;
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
        public static PlayerProgress Restore(ProgressionPlan plan, int stars, int levelsCompleted, int chapterIndex, int tasksDone)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            if (stars < 0 || levelsCompleted < 0 || levelsCompleted > plan.PlayableLevelCount) return null;
            if (chapterIndex < 0 || chapterIndex >= plan.ChapterCount) return null;
            if (tasksDone < 0 || tasksDone > plan.GetChapter(chapterIndex).TaskCount) return null;

            return new PlayerProgress(plan)
            {
                Stars = stars,
                LevelsCompleted = levelsCompleted,
                ChapterIndex = chapterIndex,
                TasksDone = tasksDone
            };
        }
    }
}
