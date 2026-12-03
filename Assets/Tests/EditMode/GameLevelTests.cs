using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class GameLevelTests
    {
        private static Match3Game SimpleGame(int moves, params GoalSpec[] goals)
        {
            Board board = Scenarios.SimpleSwapBoard();
            return new Match3Game(Scenarios.Level(board, moves, goals), board, new ScriptedRandom(1, 2, 3, 4));
        }

        private static Match3Game CascadeGame(int moves, params GoalSpec[] goals)
        {
            Board board = Scenarios.CascadeBoard();
            return new Match3Game(Scenarios.Level(board, moves, goals), board, new ScriptedRandom(0, 1, 0));
        }

        private static TurnResult PlaySimpleSwap(Match3Game game)
        {
            return game.TrySwap(new Pos(2, 1), new Pos(3, 1));
        }

        private static TurnResult PlayCascadeSwap(Match3Game game)
        {
            return game.TrySwap(new Pos(0, 2), new Pos(1, 2));
        }

        [Test]
        public void LevelIsWonWhenAllGoalsAreComplete()
        {
            Match3Game game = SimpleGame(5, GoalSpec.Score(30));

            TurnResult result = PlaySimpleSwap(game);

            Assert.AreEqual(LevelStatus.Won, result.Status);
            Assert.AreEqual(LevelStatus.Won, game.Status);
        }

        [Test]
        public void LevelIsLostWhenMovesRunOutWithGoalsIncomplete()
        {
            Match3Game game = SimpleGame(1, GoalSpec.Score(1000));

            TurnResult result = PlaySimpleSwap(game);

            Assert.AreEqual(LevelStatus.Lost, result.Status);
            Assert.AreEqual(0, game.MovesLeft);
            Assert.AreEqual(0, game.Stars);
        }

        [Test]
        public void LevelKeepsPlayingWhileMovesRemainAndGoalsAreIncomplete()
        {
            Match3Game game = SimpleGame(5, GoalSpec.Score(1000));
            Assert.AreEqual(LevelStatus.Playing, PlaySimpleSwap(game).Status);
        }

        [Test]
        public void LeftoverMovesBecomeSpecialsThatFireAndStarsAreCountedAfterThem()
        {
            Match3Game game = SimpleGame(5, GoalSpec.Score(30));

            TurnResult result = PlaySimpleSwap(game);

            Assert.AreEqual(LevelStatus.Won, result.Status);
            Assert.AreEqual(0, game.MovesLeft);
            var bonus = TestBoard.FirstOf<BonusEvent>(result.Events);
            Assert.AreEqual(4, bonus.MovesLeft);
            Assert.AreEqual(4, TestBoard.CountOf<PieceChangedEvent>(result.Events));
            Assert.IsTrue(TestBoard.CountOf<ActivationEvent>(result.Events) >= 4, "every special should fire");
            Assert.IsTrue(game.Score > 30, "the fired specials should add points");
            Assert.AreEqual(game.Score, result.PointsGained);

            int expectedStars = game.Score >= 300 ? 3 : game.Score >= 200 ? 2 : 1;
            Assert.AreEqual(expectedStars, game.Stars);
            Assert.IsFalse(MatchFinder.HasAnyMatch(game.Board));
            for (int col = 0; col < game.Board.Width; col++)
                for (int row = 0; row < game.Board.Height; row++)
                    Assert.IsFalse(game.Board.Get(col, row).IsEmpty);
        }

        [Test]
        public void WinningOnTheLastMoveGivesNoBonusAndOneStar()
        {
            Match3Game game = CascadeGame(1, GoalSpec.Score(60));

            TurnResult result = PlayCascadeSwap(game);

            Assert.AreEqual(LevelStatus.Won, result.Status);
            Assert.AreEqual(75, game.Score);
            Assert.AreEqual(0, TestBoard.CountOf<BonusEvent>(result.Events));
            Assert.AreEqual(1, game.Stars);
        }

        [Test]
        public void ChainReactionOnTheLastMoveStillCountsBeforeWinOrLose()
        {
            // 30 points from the match alone is not enough for 60, but the chain reaction adds 45.
            Match3Game game = CascadeGame(1, GoalSpec.Score(60));

            PlayCascadeSwap(game);

            Assert.AreEqual(LevelStatus.Won, game.Status);
        }

        [Test]
        public void GoalCompletedOnlyByAChainReactionWinsInTheSameTurn()
        {
            Match3Game game = CascadeGame(5, GoalSpec.Score(60));

            TurnResult result = PlayCascadeSwap(game);

            Assert.AreEqual(LevelStatus.Won, result.Status);
            // The player's own turn earned 30 + 45 points; the cashed-in leftover moves only add to that.
            int turnPoints = 0;
            int clears = 0;
            foreach (BoardEvent e in result.Events)
            {
                var clear = e as ClearEvent;
                if (clear == null || clears >= 2) continue;
                turnPoints += clear.Points;
                clears++;
            }
            Assert.AreEqual(75, turnPoints);
            Assert.IsTrue(game.Score >= 75);
        }

        [Test]
        public void StarsFollowTheFinalScoreAfterLeftoverMovesAreCashedIn()
        {
            Match3Game game = CascadeGame(3, GoalSpec.Score(60));

            PlayCascadeSwap(game);

            // thresholds in the test level: 200 for two stars, 300 for three
            int expected = game.Score >= 300 ? 3 : game.Score >= 200 ? 2 : 1;
            Assert.AreEqual(expected, game.Stars);
            Assert.IsTrue(game.Score >= 75);
        }

        [Test]
        public void GoalsReportTheirKindAndColour()
        {
            Match3Game game = SimpleGame(5, GoalSpec.Score(100), GoalSpec.Collect(3, 7));

            Assert.AreEqual(GoalKind.Score, game.Goals[0].Kind);
            Assert.AreEqual(-1, game.Goals[0].Color);
            Assert.AreEqual(GoalKind.CollectColor, game.Goals[1].Kind);
            Assert.AreEqual(3, game.Goals[1].Color);
            Assert.AreEqual(7, game.Goals[1].Target);
        }

        [Test]
        public void CollectGoalCountsPiecesOfThatColour()
        {
            Match3Game game = SimpleGame(5, GoalSpec.Collect(0, 3)); // three A pieces

            PlaySimpleSwap(game);

            Assert.AreEqual(LevelStatus.Won, game.Status);
            Assert.AreEqual(3, game.Goals[0].Progress);
        }

        [Test]
        public void CollectGoalIgnoresOtherColours()
        {
            Match3Game game = SimpleGame(5, GoalSpec.Collect(1, 3)); // B pieces: none were cleared

            PlaySimpleSwap(game);

            Assert.AreEqual(LevelStatus.Playing, game.Status);
            Assert.AreEqual(0, game.Goals[0].Progress);
            Assert.IsFalse(game.Goals[0].IsComplete);
        }

        [Test]
        public void CollectGoalCountsPiecesClearedByChainReactions()
        {
            Match3Game game = CascadeGame(5, GoalSpec.Collect(2, 3)); // three C pieces, cleared by the chain reaction

            PlayCascadeSwap(game);

            Assert.AreEqual(LevelStatus.Won, game.Status);
        }

        [Test]
        public void EveryGoalMustBeCompleteToWin()
        {
            Match3Game game = SimpleGame(5, GoalSpec.Score(30), GoalSpec.Collect(1, 3));

            PlaySimpleSwap(game);

            Assert.AreEqual(LevelStatus.Playing, game.Status);
            Assert.IsTrue(game.Goals[0].IsComplete);
            Assert.IsFalse(game.Goals[1].IsComplete);
        }

        [Test]
        public void ScoreGoalProgressStopsAtItsTarget()
        {
            Match3Game game = CascadeGame(5, GoalSpec.Score(50));

            PlayCascadeSwap(game);

            Assert.AreEqual(50, game.Goals[0].Progress);
            Assert.AreEqual(50, game.Goals[0].Target);
        }

        [Test]
        public void NoSwapsAreAcceptedAfterTheLevelIsWon()
        {
            Match3Game game = SimpleGame(5, GoalSpec.Score(30));
            PlaySimpleSwap(game);
            string boardAfterWin = TestBoard.Dump(game.Board);
            int movesAfterWin = game.MovesLeft;

            TurnResult result = game.TrySwap(new Pos(0, 0), new Pos(1, 0));

            Assert.IsFalse(result.Accepted);
            Assert.AreEqual(boardAfterWin, TestBoard.Dump(game.Board));
            Assert.AreEqual(movesAfterWin, game.MovesLeft);
        }

        [Test]
        public void NoSwapsAreAcceptedAfterTheLevelIsLost()
        {
            Match3Game game = SimpleGame(1, GoalSpec.Score(1000));
            PlaySimpleSwap(game);

            TurnResult result = game.TrySwap(new Pos(0, 0), new Pos(1, 0));

            Assert.IsFalse(result.Accepted);
            Assert.AreEqual(LevelStatus.Lost, game.Status);
        }

        [Test]
        public void ScoreRulesAreConfigurable()
        {
            Board board = Scenarios.SimpleSwapBoard();
            LevelConfig config = Scenarios.Level(board, 5, GoalSpec.Score(100000));
            config.Rules.PointsPerTile = 20;
            var game = new Match3Game(config, board, new ScriptedRandom(1, 2, 3, 4));

            PlaySimpleSwap(game);

            Assert.AreEqual(60, game.Score);
        }

        [Test]
        public void GoalWithAZeroAmountIsRejected()
        {
            Expect.Throws<System.ArgumentException>(() => Goal.Create(GoalSpec.Score(0)));
        }
    }
}
