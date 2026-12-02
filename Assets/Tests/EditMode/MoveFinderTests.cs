using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class MoveFinderTests
    {
        [Test]
        public void FindsAMoveWhenOneSwapMakesAMatch()
        {
            // swapping B and the A to its right makes A A A in the second row from the bottom
            Board board = TestBoard.FromRows(5, "CDECD", "DECDE", "AABAC", "BCDEB");
            Assert.IsFalse(MatchFinder.HasAnyMatch(board));
            Assert.IsTrue(MoveFinder.HasPossibleMove(board));
        }

        [Test]
        public void ReportsNoMoveOnADeadBoard()
        {
            Board board = TestBoard.FromRows(3, "CCBA", "CABB", "BACA", "BCCB");
            Assert.IsFalse(MatchFinder.HasAnyMatch(board));
            Assert.IsFalse(MoveFinder.HasPossibleMove(board));
        }

        [Test]
        public void CheckingForMovesLeavesTheBoardUnchanged()
        {
            Board board = TestBoard.FromRows(5, "CDECD", "DECDE", "AABAC", "BCDEB");
            string before = TestBoard.Dump(board);
            MoveFinder.HasPossibleMove(board);
            Assert.AreEqual(before, TestBoard.Dump(board));
        }
    }
}
