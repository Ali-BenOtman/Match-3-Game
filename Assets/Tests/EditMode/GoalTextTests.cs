using System;
using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class GoalTextTests
    {
        private static readonly Func<int, string> Names = color => "Color" + color;

        [Test]
        public void ScoreGoal_ShowsProgressAndTarget()
        {
            Goal goal = Goal.Create(GoalSpec.Score(500));
            Assert.AreEqual("Score 120 / 500", GoalText.Line(goal, 120, Names));
        }

        [Test]
        public void CollectGoal_UsesTheColourName()
        {
            Goal goal = Goal.Create(GoalSpec.Collect(2, 15));
            Assert.AreEqual("Collect Color2 4 / 15", GoalText.Line(goal, 4, Names));
        }

        [Test]
        public void IceGoal_ShowsBreakIce()
        {
            Goal goal = Goal.Create(GoalSpec.ClearIce(6));
            Assert.AreEqual("Break ice 1 / 6", GoalText.Line(goal, 1, Names));
        }

        [Test]
        public void BlockGoal_ShowsIceBlocks()
        {
            Goal goal = Goal.Create(GoalSpec.ClearBlocks(3));
            Assert.AreEqual("Ice blocks 0 / 3", GoalText.Line(goal, 0, Names));
        }

        [Test]
        public void CompleteGoal_IsMarkedDone()
        {
            Goal goal = Goal.Create(GoalSpec.Score(100));
            Assert.AreEqual("Score 100 / 100  (done)", GoalText.Line(goal, 100, Names));
        }

        [Test]
        public void ProgressAboveTarget_IsCappedAtTarget()
        {
            Goal goal = Goal.Create(GoalSpec.Score(100));
            Assert.AreEqual("Score 100 / 100  (done)", GoalText.Line(goal, 340, Names));
        }

        [Test]
        public void Lines_JoinsGoalsWithNewLines()
        {
            Goal[] goals = { Goal.Create(GoalSpec.Score(100)), Goal.Create(GoalSpec.ClearIce(4)) };
            int[] progress = { 30, 4 };
            Assert.AreEqual("Score 30 / 100\nBreak ice 4 / 4  (done)", GoalText.Lines(goals, progress, Names));
        }

        [Test]
        public void Lines_RefusesMismatchedProgress()
        {
            Goal[] goals = { Goal.Create(GoalSpec.Score(100)) };
            Assert.Throws<ArgumentException>(() => GoalText.Lines(goals, new int[0], Names));
        }
    }
}
