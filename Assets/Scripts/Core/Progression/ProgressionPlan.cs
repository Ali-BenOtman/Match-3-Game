using System;

namespace Match3.Core
{
    /// <summary>
    /// One chapter (one keyboard): an ordered list of build tasks, each costing some keycaps.
    /// Example: new ChapterPlan(1, 1, 1, 1, 1) is five tasks that cost one keycap each.
    /// </summary>
    public sealed class ChapterPlan
    {
        private readonly int[] taskCosts;

        public ChapterPlan(params int[] taskCosts)
        {
            if (taskCosts == null || taskCosts.Length == 0)
                throw new ArgumentException("A chapter needs at least one task.", "taskCosts");

            foreach (int cost in taskCosts)
            {
                if (cost < 1) throw new ArgumentException("Every task must cost at least 1 keycap.", "taskCosts");
            }

            this.taskCosts = (int[])taskCosts.Clone();
        }

        public int TaskCount { get { return taskCosts.Length; } }

        public int CostOfTask(int taskIndex)
        {
            if (taskIndex < 0 || taskIndex >= taskCosts.Length) throw new ArgumentOutOfRangeException("taskIndex");
            return taskCosts[taskIndex];
        }

        public int TotalCost
        {
            get
            {
                int sum = 0;
                foreach (int cost in taskCosts) sum += cost;
                return sum;
            }
        }
    }

    /// <summary>
    /// The fixed shape of the whole game's progression: the chapters in order, and how many levels
    /// count towards keycaps. Levels are numbered from 1. Any level number above PlayableLevelCount
    /// (for example a sandbox test level) never gives a keycap.
    /// </summary>
    public sealed class ProgressionPlan
    {
        private readonly ChapterPlan[] chapters;

        public ProgressionPlan(int playableLevelCount, params ChapterPlan[] chapters)
        {
            if (playableLevelCount < 1) throw new ArgumentOutOfRangeException("playableLevelCount");
            if (chapters == null || chapters.Length == 0)
                throw new ArgumentException("At least one chapter is needed.", "chapters");

            foreach (ChapterPlan chapter in chapters)
            {
                if (chapter == null) throw new ArgumentException("A chapter is null.", "chapters");
            }

            PlayableLevelCount = playableLevelCount;
            this.chapters = (ChapterPlan[])chapters.Clone();
        }

        public int PlayableLevelCount { get; private set; }

        public int ChapterCount { get { return chapters.Length; } }

        public ChapterPlan GetChapter(int chapterIndex)
        {
            if (chapterIndex < 0 || chapterIndex >= chapters.Length) throw new ArgumentOutOfRangeException("chapterIndex");
            return chapters[chapterIndex];
        }

        /// <summary>
        /// The number of the first level that belongs to a chapter. A chapter owns as many levels as
        /// its tasks cost keycaps, because each new level won gives one keycap.
        /// </summary>
        public int FirstLevelOfChapter(int chapterIndex)
        {
            GetChapter(chapterIndex); // rejects a bad index
            int first = 1;
            for (int i = 0; i < chapterIndex; i++) first += chapters[i].TotalCost;
            return first;
        }

        /// <summary>How many playable levels a chapter has. Smaller than its cost (even 0) if the levels run out.</summary>
        public int LevelCountOfChapter(int chapterIndex)
        {
            int first = FirstLevelOfChapter(chapterIndex);
            return Math.Max(0, Math.Min(chapters[chapterIndex].TotalCost, PlayableLevelCount - first + 1));
        }
    }
}
