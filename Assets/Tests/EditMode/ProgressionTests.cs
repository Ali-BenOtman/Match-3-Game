using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class ProgressionTests
    {
        // Chapter 0: three tasks costing 1, 2, 2 keycaps. Chapter 1: two tasks costing 1 keycap each. Five playable levels.
        static ProgressionPlan MakePlan()
        {
            return new ProgressionPlan(5, new ChapterPlan(1, 2, 2), new ChapterPlan(1, 1));
        }

        static void Win(PlayerProgress progress, int count)
        {
            for (int i = 0; i < count; i++) progress.CompleteLevel(progress.NextLevel);
        }

        [Test]
        public void StartsEmpty()
        {
            var p = new PlayerProgress(MakePlan());
            Assert.AreEqual(0, p.Keycaps);
            Assert.AreEqual(1, p.NextLevel);
            Assert.AreEqual(0, p.ChapterIndex);
            Assert.AreEqual(0, p.TasksDone);
            Assert.IsFalse(p.IsChapterComplete);
        }

        [Test]
        public void WinningTheNextLevelGivesOneKeycap()
        {
            var p = new PlayerProgress(MakePlan());
            Assert.IsTrue(p.CompleteLevel(1));
            Assert.AreEqual(1, p.Keycaps);
            Assert.AreEqual(2, p.NextLevel);
        }

        [Test]
        public void ReplayingAWonLevelGivesNothing()
        {
            var p = new PlayerProgress(MakePlan());
            p.CompleteLevel(1);
            Assert.IsFalse(p.CompleteLevel(1));
            Assert.AreEqual(1, p.Keycaps);
        }

        [Test]
        public void LevelsCannotBeSkipped()
        {
            var p = new PlayerProgress(MakePlan());
            Assert.IsFalse(p.CompleteLevel(3));
            Assert.AreEqual(0, p.Keycaps);
        }

        [Test]
        public void LevelsOutsideThePlanNeverGiveKeycaps()
        {
            var p = new PlayerProgress(MakePlan());
            Win(p, 5);
            Assert.IsFalse(p.CompleteLevel(6)); // e.g. the sandbox level
            Assert.AreEqual(5, p.Keycaps);
        }

        [Test]
        public void UnlockedLevelsAreTheCompletedOnesPlusTheNext()
        {
            var p = new PlayerProgress(MakePlan());
            Win(p, 2);
            Assert.IsTrue(p.IsLevelUnlocked(1));
            Assert.IsTrue(p.IsLevelUnlocked(3));
            Assert.IsFalse(p.IsLevelUnlocked(4));
            Assert.IsFalse(p.IsLevelUnlocked(0));
        }

        [Test]
        public void LastPlayableLevelIsTheLastUnlockedOne()
        {
            var p = new PlayerProgress(MakePlan());
            Win(p, 5);
            Assert.IsFalse(p.IsLevelUnlocked(6));
        }

        [Test]
        public void BuildingNeedsEnoughKeycapsAndSpendsThem()
        {
            var p = new PlayerProgress(MakePlan());
            Assert.IsFalse(p.BuildNextTask());

            Win(p, 1);
            Assert.AreEqual(1, p.NextTaskCost);
            Assert.IsTrue(p.BuildNextTask());
            Assert.AreEqual(0, p.Keycaps);
            Assert.AreEqual(1, p.TasksDone);
            Assert.AreEqual(2, p.NextTaskCost);
        }

        [Test]
        public void ATaskThatCostsMoreThanTheKeycapsCannotBeBuilt()
        {
            var p = new PlayerProgress(MakePlan());
            Win(p, 2);
            p.BuildNextTask(); // costs 1, leaves 1 keycap
            Assert.IsFalse(p.CanBuildNextTask); // next costs 2
            Assert.IsFalse(p.BuildNextTask());
            Assert.AreEqual(1, p.Keycaps);
        }

        [Test]
        public void FinishingAllTasksCompletesTheChapter()
        {
            var p = new PlayerProgress(MakePlan());
            Win(p, 5); // 5 keycaps = 1 + 2 + 2
            Assert.IsTrue(p.BuildNextTask());
            Assert.IsTrue(p.BuildNextTask());
            Assert.IsTrue(p.BuildNextTask());

            Assert.IsTrue(p.IsChapterComplete);
            Assert.AreEqual(0, p.NextTaskCost);
            Assert.IsFalse(p.BuildNextTask());
            Assert.IsFalse(p.IsEverythingBuilt);
        }

        [Test]
        public void TasksDoneInCoversFinishedCurrentAndUnreachedChapters()
        {
            var p = new PlayerProgress(MakePlan());
            Win(p, 5);
            p.BuildNextTask();
            Assert.AreEqual(1, p.TasksDoneIn(0));
            Assert.AreEqual(0, p.TasksDoneIn(1));

            p.BuildNextTask();
            p.BuildNextTask();
            p.AdvanceChapter();
            Assert.AreEqual(3, p.TasksDoneIn(0));
            Assert.AreEqual(0, p.TasksDoneIn(1));
        }

        [Test]
        public void TasksDoneInRejectsAChapterThatDoesNotExist()
        {
            var p = new PlayerProgress(MakePlan());
            Assert.Throws<System.ArgumentOutOfRangeException>(() => p.TasksDoneIn(2));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => p.TasksDoneIn(-1));
        }

        [Test]
        public void EachChapterOwnsAsManyLevelsAsItsTasksCost()
        {
            var plan = new ProgressionPlan(10, new ChapterPlan(1, 2, 2), new ChapterPlan(1, 1));
            Assert.AreEqual(1, plan.FirstLevelOfChapter(0));
            Assert.AreEqual(5, plan.LevelCountOfChapter(0));
            Assert.AreEqual(6, plan.FirstLevelOfChapter(1));
            Assert.AreEqual(2, plan.LevelCountOfChapter(1));
        }

        [Test]
        public void ChapterLevelsStopAtTheLastPlayableLevel()
        {
            var plan = new ProgressionPlan(4, new ChapterPlan(1, 1, 1), new ChapterPlan(1, 1, 1), new ChapterPlan(1));
            Assert.AreEqual(1, plan.LevelCountOfChapter(1));
            Assert.AreEqual(0, plan.LevelCountOfChapter(2));
        }

        [Test]
        public void OnlyABetterRatingOfAWonLevelIsKept()
        {
            var p = new PlayerProgress(MakePlan());
            Assert.IsFalse(p.RecordStars(1, 3)); // not won yet
            Win(p, 1);
            Assert.IsTrue(p.RecordStars(1, 2));
            Assert.IsFalse(p.RecordStars(1, 1));
            Assert.AreEqual(2, p.StarsFor(1));
            Assert.IsTrue(p.RecordStars(1, 3));
            Assert.AreEqual(3, p.StarsFor(1));
            Assert.AreEqual(0, p.StarsFor(99));
        }

        [Test]
        public void StarsSurviveSavingAndLoading()
        {
            var p = new PlayerProgress(MakePlan());
            Win(p, 2);
            p.RecordStars(2, 3);

            PlayerProgress loaded;
            Assert.IsTrue(ProgressSerializer.TryDeserialize(ProgressSerializer.Serialize(p), MakePlan(), out loaded));
            Assert.AreEqual(0, loaded.StarsFor(1));
            Assert.AreEqual(3, loaded.StarsFor(2));
        }

        [Test]
        public void SavesFromBeforeStarsStillLoad()
        {
            PlayerProgress loaded;
            Assert.IsTrue(ProgressSerializer.TryDeserialize("v1;2;3;0;1", MakePlan(), out loaded));
            Assert.AreEqual(3, loaded.LevelsCompleted);
            Assert.AreEqual(0, loaded.StarsFor(1));
        }

        [Test]
        public void AdvanceChapterOnlyWorksWhenTheChapterIsComplete()
        {
            var p = new PlayerProgress(MakePlan());
            Assert.IsFalse(p.AdvanceChapter());

            Win(p, 5);
            p.BuildNextTask(); p.BuildNextTask(); p.BuildNextTask();

            Assert.IsTrue(p.AdvanceChapter());
            Assert.AreEqual(1, p.ChapterIndex);
            Assert.AreEqual(0, p.TasksDone);
            Assert.IsFalse(p.IsChapterComplete);
        }

        [Test]
        public void KeycapsLeftOverCarryIntoTheNextChapter()
        {
            var p = new PlayerProgress(new ProgressionPlan(5, new ChapterPlan(1), new ChapterPlan(1, 1)));
            Win(p, 3);
            p.BuildNextTask();
            p.AdvanceChapter();
            Assert.AreEqual(2, p.Keycaps);
            Assert.IsTrue(p.BuildNextTask());
            Assert.IsTrue(p.BuildNextTask());
            Assert.IsTrue(p.IsEverythingBuilt);
        }

        [Test]
        public void TheLastChapterCannotAdvance()
        {
            var p = new PlayerProgress(new ProgressionPlan(1, new ChapterPlan(1)));
            Win(p, 1);
            p.BuildNextTask();
            Assert.IsTrue(p.IsEverythingBuilt);
            Assert.IsFalse(p.AdvanceChapter());
        }

        [Test]
        public void SaveAndLoadGiveTheSameProgress()
        {
            ProgressionPlan plan = MakePlan();
            var p = new PlayerProgress(plan);
            Win(p, 4);
            p.BuildNextTask();

            PlayerProgress loaded;
            Assert.IsTrue(ProgressSerializer.TryDeserialize(ProgressSerializer.Serialize(p), plan, out loaded));

            Assert.AreEqual(p.Keycaps, loaded.Keycaps);
            Assert.AreEqual(p.LevelsCompleted, loaded.LevelsCompleted);
            Assert.AreEqual(p.ChapterIndex, loaded.ChapterIndex);
            Assert.AreEqual(p.TasksDone, loaded.TasksDone);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("garbage")]
        [TestCase("v3;1;1;0;0;0")]        // unknown version
        [TestCase("v2;1;1;0;0")]          // stars field missing
        [TestCase("v2;1;2;0;0;3")]        // one rating for two completed levels
        [TestCase("v2;1;1;0;0;4")]        // rating above 3
        [TestCase("v1;1;1;0")]            // too few fields
        [TestCase("v1;a;1;0;0")]          // not a number
        [TestCase("v1;-1;1;0;0")]         // negative keycaps
        [TestCase("v1;0;6;0;0")]          // more levels than the plan has
        [TestCase("v1;0;0;2;0")]          // chapter does not exist
        [TestCase("v1;0;0;0;4")]          // more tasks than the chapter has
        public void BadSavesAreRejected(string text)
        {
            PlayerProgress loaded;
            Assert.IsFalse(ProgressSerializer.TryDeserialize(text, MakePlan(), out loaded));
            Assert.IsNull(loaded);
        }

        [Test]
        public void PlansRejectInvalidData()
        {
            Assert.Throws<System.ArgumentException>(() => new ChapterPlan());
            Assert.Throws<System.ArgumentException>(() => new ChapterPlan(1, 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new ProgressionPlan(0, new ChapterPlan(1)));
            Assert.Throws<System.ArgumentException>(() => new ProgressionPlan(5));
        }
    }
}
