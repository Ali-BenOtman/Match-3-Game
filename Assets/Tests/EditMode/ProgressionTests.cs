using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class ProgressionTests
    {
        // Chapter 0: three tasks costing 1, 2, 2 stars. Chapter 1: two tasks costing 1 star each. Five playable levels.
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
            Assert.AreEqual(0, p.Stars);
            Assert.AreEqual(1, p.NextLevel);
            Assert.AreEqual(0, p.ChapterIndex);
            Assert.AreEqual(0, p.TasksDone);
            Assert.IsFalse(p.IsChapterComplete);
        }

        [Test]
        public void WinningTheNextLevelGivesOneStar()
        {
            var p = new PlayerProgress(MakePlan());
            Assert.IsTrue(p.CompleteLevel(1));
            Assert.AreEqual(1, p.Stars);
            Assert.AreEqual(2, p.NextLevel);
        }

        [Test]
        public void ReplayingAWonLevelGivesNothing()
        {
            var p = new PlayerProgress(MakePlan());
            p.CompleteLevel(1);
            Assert.IsFalse(p.CompleteLevel(1));
            Assert.AreEqual(1, p.Stars);
        }

        [Test]
        public void LevelsCannotBeSkipped()
        {
            var p = new PlayerProgress(MakePlan());
            Assert.IsFalse(p.CompleteLevel(3));
            Assert.AreEqual(0, p.Stars);
        }

        [Test]
        public void LevelsOutsideThePlanNeverGiveStars()
        {
            var p = new PlayerProgress(MakePlan());
            Win(p, 5);
            Assert.IsFalse(p.CompleteLevel(6)); // e.g. the sandbox level
            Assert.AreEqual(5, p.Stars);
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
        public void BuildingNeedsEnoughStarsAndSpendsThem()
        {
            var p = new PlayerProgress(MakePlan());
            Assert.IsFalse(p.BuildNextTask());

            Win(p, 1);
            Assert.AreEqual(1, p.NextTaskCost);
            Assert.IsTrue(p.BuildNextTask());
            Assert.AreEqual(0, p.Stars);
            Assert.AreEqual(1, p.TasksDone);
            Assert.AreEqual(2, p.NextTaskCost);
        }

        [Test]
        public void ATaskThatCostsMoreThanTheStarsCannotBeBuilt()
        {
            var p = new PlayerProgress(MakePlan());
            Win(p, 2);
            p.BuildNextTask(); // costs 1, leaves 1 star
            Assert.IsFalse(p.CanBuildNextTask); // next costs 2
            Assert.IsFalse(p.BuildNextTask());
            Assert.AreEqual(1, p.Stars);
        }

        [Test]
        public void FinishingAllTasksCompletesTheChapter()
        {
            var p = new PlayerProgress(MakePlan());
            Win(p, 5); // 5 stars = 1 + 2 + 2
            Assert.IsTrue(p.BuildNextTask());
            Assert.IsTrue(p.BuildNextTask());
            Assert.IsTrue(p.BuildNextTask());

            Assert.IsTrue(p.IsChapterComplete);
            Assert.AreEqual(0, p.NextTaskCost);
            Assert.IsFalse(p.BuildNextTask());
            Assert.IsFalse(p.IsEverythingBuilt);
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
        public void StarsLeftOverCarryIntoTheNextChapter()
        {
            var p = new PlayerProgress(new ProgressionPlan(5, new ChapterPlan(1), new ChapterPlan(1, 1)));
            Win(p, 3);
            p.BuildNextTask();
            p.AdvanceChapter();
            Assert.AreEqual(2, p.Stars);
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

            Assert.AreEqual(p.Stars, loaded.Stars);
            Assert.AreEqual(p.LevelsCompleted, loaded.LevelsCompleted);
            Assert.AreEqual(p.ChapterIndex, loaded.ChapterIndex);
            Assert.AreEqual(p.TasksDone, loaded.TasksDone);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("garbage")]
        [TestCase("v2;1;1;0;0")]          // unknown version
        [TestCase("v1;1;1;0")]            // too few fields
        [TestCase("v1;a;1;0;0")]          // not a number
        [TestCase("v1;-1;1;0;0")]         // negative stars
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
