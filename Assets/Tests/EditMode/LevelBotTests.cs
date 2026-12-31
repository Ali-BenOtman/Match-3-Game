using System.Collections.Generic;
using Match3.Core;
using Match3.Tools;
using NUnit.Framework;

namespace Match3.Tests
{
    public class LevelBotTests
    {
        // Two separate moves: one lines up E (colour 4) on the top row, one lines up A (colour 0) on the second row from the bottom.
        private static Board TwoMoveBoard()
        {
            return TestBoard.FromRows(5, "EEBECD", "CDCDAB", "AABADC", "BCDCBA");
        }

        private static ClearEvent PlayBotMove(Match3Game game)
        {
            BotMove move;
            Assert.IsTrue(new GreedyBot(new XorShiftRandom(1)).TryChooseMove(game, out move));
            TurnResult result = game.TrySwap(move.A, move.B);
            Assert.IsTrue(result.Accepted);
            return TestBoard.FirstOf<ClearEvent>(result.Events);
        }

        [TestCase(0)]
        [TestCase(4)]
        public void PrefersTheMoveThatCollectsTheGoalColour(int color)
        {
            Board board = TwoMoveBoard();
            var game = new Match3Game(Scenarios.Level(board, 10, GoalSpec.Collect(color, 30)), board, new XorShiftRandom(5));

            ClearEvent clear = PlayBotMove(game);

            Assert.IsTrue(clear.Pieces.Exists(piece => piece.Color == color));
        }

        [TestCase(1)]
        [TestCase(3)]
        public void PrefersTheMoveOverIce(int iceRow)
        {
            Board board = TwoMoveBoard();
            LevelConfig config = Scenarios.Level(board, 10, GoalSpec.ClearIce(1));
            config.Ice.Add(new IceSpec(0, iceRow, 2));
            var game = new Match3Game(config, board, new XorShiftRandom(5));

            ClearEvent clear = PlayBotMove(game);

            Assert.IsTrue(clear.Cells.Contains(new Pos(0, iceRow)));
        }

        [Test]
        public void ChoosingAMoveLeavesTheGameUnchanged()
        {
            Board board = TwoMoveBoard();
            var game = new Match3Game(Scenarios.Level(board, 10, GoalSpec.Score(1000)), board, new XorShiftRandom(5));
            string before = TestBoard.Dump(game.Board);

            BotMove move;
            new GreedyBot(new XorShiftRandom(1)).TryChooseMove(game, out move);

            Assert.AreEqual(before, TestBoard.Dump(game.Board));
            Assert.AreEqual(10, game.MovesLeft);
        }

        [Test]
        public void TheSameSeedsGiveTheSameResult()
        {
            var config = new LevelConfig { Moves = 8 };
            config.Goals.Add(GoalSpec.Collect(0, 15));

            SimulationResult first = LevelSimulator.Run(random => new Match3Game(config, random), 20);
            SimulationResult second = LevelSimulator.Run(random => new Match3Game(config, random), 20);

            Assert.AreEqual(20, first.Games);
            Assert.AreEqual(first.Wins, second.Wins);
            Assert.AreEqual(first.MedianMovesToWin, second.MedianMovesToWin);
        }

        [Test]
        public void CountsTheMovesUsedEvenWhenLeftoverMovesAreCashedIn()
        {
            var config = new LevelConfig { Moves = 20 };
            config.Goals.Add(GoalSpec.Score(1)); // any accepted swap wins

            SimulationResult result = LevelSimulator.Run(random => new Match3Game(config, random), 5);

            Assert.AreEqual(5, result.Wins);
            Assert.AreEqual(1, result.MedianMovesToWin);
        }

        [Test]
        public void MedianOfAnEvenNumberOfWinsIsTheMiddleAverage()
        {
            var result = new SimulationResult(10, new List<int> { 9, 3, 4, 8 });

            Assert.AreEqual(6, result.MedianMovesToWin);
            Assert.AreEqual(40, result.WinPercent);
        }
    }
}
