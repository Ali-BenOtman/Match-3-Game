using System.Collections.Generic;
using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class RefillTests
    {
        private static int CountBoardsWithAMatch(int avoidPercent)
        {
            int boardsWithMatch = 0;
            for (int seed = 1; seed <= 300; seed++)
            {
                var board = new Board(8, 8, 5);
                Gravity.Refill(board, new XorShiftRandom(seed), new List<BoardEvent>(), avoidPercent);
                if (MatchFinder.HasAnyMatch(board)) boardsWithMatch++;
            }
            return boardsWithMatch;
        }

        [Test]
        public void AvoidingMatchesMakesFreeMatchesMuchRarer()
        {
            int plain = CountBoardsWithAMatch(0);
            int avoiding = CountBoardsWithAMatch(100);

            Assert.IsTrue(plain > 250, "plain random refill almost always creates a match, got " + plain);
            Assert.IsTrue(avoiding < plain / 5, "avoiding should cut free matches a lot, got " + avoiding + " vs " + plain);
        }

        [Test]
        public void RefillWithAvoidanceStillFillsEveryCellAndIsRepeatable()
        {
            var first = new Board(6, 6, 4);
            var second = new Board(6, 6, 4);
            Gravity.Refill(first, new XorShiftRandom(9), new List<BoardEvent>(), 70);
            Gravity.Refill(second, new XorShiftRandom(9), new List<BoardEvent>(), 70);

            Assert.AreEqual(TestBoard.Dump(first), TestBoard.Dump(second));
            for (int col = 0; col < 6; col++)
                for (int row = 0; row < 6; row++)
                    Assert.IsFalse(first.Get(col, row).IsEmpty);
        }

        [Test]
        public void ZeroPercentUsesExactlyOneRandomNumberPerPiece()
        {
            // 1 colour-pick per cell, nothing extra: scripted 0,1,0,1... must be used in order.
            var board = new Board(2, 2, 2);
            Gravity.Refill(board, new ScriptedRandom(0, 1, 0, 1), new List<BoardEvent>(), 0);
            Assert.AreEqual(0, board.Get(0, 0).Color);
            Assert.AreEqual(1, board.Get(0, 1).Color);
            Assert.AreEqual(0, board.Get(1, 0).Color);
            Assert.AreEqual(1, board.Get(1, 1).Color);
        }
    }
}
