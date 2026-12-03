using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class GameTurnTests
    {
        private static Match3Game NewSimpleGame(int moves = 5)
        {
            Board board = Scenarios.SimpleSwapBoard();
            return new Match3Game(Scenarios.Level(board, moves, GoalSpec.Score(100000)), board, new ScriptedRandom(1, 2, 3, 4));
        }

        [Test]
        public void ValidSwapIsAcceptedAndCostsOneMove()
        {
            Match3Game game = NewSimpleGame();

            TurnResult result = game.TrySwap(new Pos(2, 1), new Pos(3, 1));

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(4, game.MovesLeft);
            Assert.AreEqual(LevelStatus.Playing, result.Status);
        }

        [Test]
        public void ValidSwapReportsEventsInOrder()
        {
            Match3Game game = NewSimpleGame();

            TurnResult result = game.TrySwap(new Pos(2, 1), new Pos(3, 1));

            Assert.IsTrue(result.Events[0] is SwapEvent);
            Assert.IsTrue(result.Events[1] is ClearEvent);
            var clear = (ClearEvent)result.Events[1];
            Assert.AreEqual(3, clear.Cells.Count);
            Assert.AreEqual(0, clear.CascadeLevel);
            Assert.AreEqual(30, clear.Points);
            Assert.AreEqual(6, TestBoard.CountOf<FallEvent>(result.Events));
            Assert.AreEqual(3, TestBoard.CountOf<SpawnEvent>(result.Events));
            Assert.AreEqual(30, game.Score);
            Assert.AreEqual(30, result.PointsGained);
        }

        [Test]
        public void ValidSwapLeavesASettledBoardWithScriptedRefill()
        {
            Match3Game game = NewSimpleGame();
            game.TrySwap(new Pos(2, 1), new Pos(3, 1));
            Assert.AreEqual("BCDCD|CDEDE|DECBC|BCDEB", TestBoard.Dump(game.Board));
            Assert.IsFalse(MatchFinder.HasAnyMatch(game.Board));
        }

        [Test]
        public void SwapThatMakesNoMatchIsRefusedAndCostsNothing()
        {
            Match3Game game = NewSimpleGame();
            string before = TestBoard.Dump(game.Board);

            TurnResult result = game.TrySwap(new Pos(0, 0), new Pos(1, 0));

            Assert.IsFalse(result.Accepted);
            Assert.AreEqual(5, game.MovesLeft);
            Assert.AreEqual(0, game.Score);
            Assert.AreEqual(before, TestBoard.Dump(game.Board));
            Assert.AreEqual(1, result.Events.Count);
            Assert.IsTrue(result.Events[0] is InvalidSwapEvent);
        }

        [Test]
        public void SwapOfNonNeighboursIsRefused()
        {
            Match3Game game = NewSimpleGame();
            string before = TestBoard.Dump(game.Board);

            TurnResult result = game.TrySwap(new Pos(0, 0), new Pos(2, 0));
            Assert.IsFalse(result.Accepted);

            result = game.TrySwap(new Pos(0, 0), new Pos(1, 1));
            Assert.IsFalse(result.Accepted);

            Assert.AreEqual(5, game.MovesLeft);
            Assert.AreEqual(before, TestBoard.Dump(game.Board));
        }

        [Test]
        public void SwapOutsideTheBoardIsRefused()
        {
            Match3Game game = NewSimpleGame();
            Assert.IsFalse(game.TrySwap(new Pos(4, 0), new Pos(5, 0)).Accepted);
            Assert.IsFalse(game.TrySwap(new Pos(-1, 0), new Pos(0, 0)).Accepted);
            Assert.AreEqual(5, game.MovesLeft);
        }

        [Test]
        public void ChainReactionClearsAgainWithABiggerBonus()
        {
            Board board = Scenarios.CascadeBoard();
            var game = new Match3Game(Scenarios.Level(board, 5, GoalSpec.Score(100000)), board, new ScriptedRandom(0, 1, 0));

            TurnResult result = game.TrySwap(new Pos(0, 2), new Pos(1, 2));

            Assert.AreEqual(2, TestBoard.CountOf<ClearEvent>(result.Events));
            ClearEvent first = null;
            ClearEvent second = null;
            foreach (BoardEvent e in result.Events)
            {
                var clear = e as ClearEvent;
                if (clear == null) continue;
                if (first == null) first = clear; else second = clear;
            }
            Assert.AreEqual(0, first.CascadeLevel);
            Assert.AreEqual(30, first.Points);
            Assert.AreEqual(1, second.CascadeLevel);
            Assert.AreEqual(45, second.Points);
            Assert.AreEqual(75, game.Score);
            Assert.AreEqual(4, game.MovesLeft);
            Assert.IsFalse(MatchFinder.HasAnyMatch(game.Board));
        }

        [Test]
        public void NoPossibleMoveAfterATurnShufflesTheBoard()
        {
            // A plain match of 3 (no special piece is made) that leaves a board with no move.
            Board board = TestBoard.FromRows(3, "CCAA", "BBCB", "ACCB", "CABA");
            var config = Scenarios.Level(board, 5, GoalSpec.Score(100000));
            var game = new Match3Game(config, board, new ScriptedRandom(0, 1, 2));

            TurnResult result = game.TrySwap(new Pos(2, 0), new Pos(3, 0));

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(1, TestBoard.CountOf<ShuffleEvent>(result.Events));
            Assert.IsTrue(result.Events[result.Events.Count - 1] is ShuffleEvent);
            Assert.AreEqual(LevelStatus.Playing, game.Status);
            Assert.IsFalse(MatchFinder.HasAnyMatch(game.Board));
            Assert.IsTrue(MoveFinder.HasPossibleMove(game.Board));
        }

        [Test]
        public void StartingBoardWithAMatchIsRejected()
        {
            Board board = TestBoard.FromRows(5, "AAAB", "BCDE");
            Expect.Throws<System.ArgumentException>(() =>
                new Match3Game(Scenarios.Level(board, 5, GoalSpec.Score(10)), board, new XorShiftRandom(1)));
        }

        [Test]
        public void LevelWithoutGoalsOrMovesIsRejected()
        {
            Board board = Scenarios.SimpleSwapBoard();
            Expect.Throws<System.ArgumentException>(() =>
                new Match3Game(Scenarios.Level(board, 5), board, new XorShiftRandom(1)));
            Expect.Throws<System.ArgumentException>(() =>
                new Match3Game(Scenarios.Level(board, 0, GoalSpec.Score(10)), board, new XorShiftRandom(1)));
        }

        [Test]
        public void GameWithGeneratedBoardStartsPlayable()
        {
            var config = new LevelConfig { Width = 8, Height = 8, ColorCount = 5, Moves = 20, ThreeStarScore = 1 };
            config.Goals.Add(GoalSpec.Score(500));

            var game = new Match3Game(config, new XorShiftRandom(9));

            Assert.AreEqual(LevelStatus.Playing, game.Status);
            Assert.AreEqual(20, game.MovesLeft);
            Assert.IsFalse(MatchFinder.HasAnyMatch(game.Board));
            Assert.IsTrue(MoveFinder.HasPossibleMove(game.Board));
        }

        private static string PlayFixedSwaps(int seed)
        {
            var config = new LevelConfig { Width = 6, Height = 6, ColorCount = 4, Moves = 10, ThreeStarScore = 1 };
            config.Goals.Add(GoalSpec.Score(100000));
            var game = new Match3Game(config, new XorShiftRandom(seed));
            for (int col = 0; col < 5 && game.MovesLeft > 5; col++)
                for (int row = 0; row < 6 && game.MovesLeft > 5; row++)
                    game.TrySwap(new Pos(col, row), new Pos(col + 1, row));
            return TestBoard.Dump(game.Board) + "/" + game.Score;
        }

        [Test]
        public void SameSeedPlaysTheSameGame()
        {
            Assert.AreEqual(PlayFixedSwaps(77), PlayFixedSwaps(77));
        }
    }
}
