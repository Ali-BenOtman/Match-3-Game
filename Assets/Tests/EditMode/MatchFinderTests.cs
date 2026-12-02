using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class MatchFinderTests
    {
        [Test]
        public void NoMatchOnBoardWithoutRuns()
        {
            Board board = TestBoard.FromRows(3, "ABA", "BAB", "ABA");
            Assert.AreEqual(0, MatchFinder.FindMatches(board).Count);
            Assert.IsFalse(MatchFinder.HasAnyMatch(board));
        }

        [Test]
        public void FindsHorizontalMatchOfThree()
        {
            Board board = TestBoard.FromRows(3, "ABC", "AAA", "CBC");
            var matches = MatchFinder.FindMatches(board);
            Assert.AreEqual(1, matches.Count);
            Assert.AreEqual(3, matches[0].Cells.Count);
            Assert.AreEqual(MatchShape.Line, matches[0].Shape);
            Assert.AreEqual(3, matches[0].LongestRun);
            Assert.AreEqual(0, matches[0].Color);
        }

        [Test]
        public void FindsVerticalMatchOfThree()
        {
            Board board = TestBoard.FromRows(3, "ABC", "ACB", "ABC");
            // column 0 is A A A from top to bottom
            var matches = MatchFinder.FindMatches(board);
            Assert.AreEqual(1, matches.Count);
            Assert.AreEqual(MatchShape.Line, matches[0].Shape);
            Assert.IsTrue(matches[0].Cells.Contains(new Pos(0, 0)));
            Assert.IsTrue(matches[0].Cells.Contains(new Pos(0, 1)));
            Assert.IsTrue(matches[0].Cells.Contains(new Pos(0, 2)));
        }

        [Test]
        public void ReportsRunLengthForFourAndFive()
        {
            var four = MatchFinder.FindMatches(TestBoard.FromRows(3, "AAAA"));
            Assert.AreEqual(1, four.Count);
            Assert.AreEqual(4, four[0].LongestRun);
            Assert.AreEqual(4, four[0].Cells.Count);

            var five = MatchFinder.FindMatches(TestBoard.FromRows(3, "AAAAA"));
            Assert.AreEqual(5, five[0].LongestRun);
        }

        [Test]
        public void TwoInARowIsNotAMatch()
        {
            Assert.AreEqual(0, MatchFinder.FindMatches(TestBoard.FromRows(3, "AABAA")).Count);
        }

        [Test]
        public void DifferentColoursDoNotMatchEachOther()
        {
            Assert.AreEqual(0, MatchFinder.FindMatches(TestBoard.FromRows(3, "ABABAB")).Count);
        }

        [Test]
        public void EmptyCellsNeverMatch()
        {
            Assert.AreEqual(0, MatchFinder.FindMatches(TestBoard.FromRows(3, "...", "...")).Count);
        }

        [Test]
        public void SeparateRunsAreSeparateMatches()
        {
            Board board = TestBoard.FromRows(3, "AAA", "CBC", "BBB");
            var matches = MatchFinder.FindMatches(board);
            Assert.AreEqual(2, matches.Count);
        }

        [Test]
        public void TShapeIsOneMatchWithTShape()
        {
            Board board = TestBoard.FromRows(3, ".A.", ".A.", "AAA");
            var matches = MatchFinder.FindMatches(board);
            Assert.AreEqual(1, matches.Count);
            Assert.AreEqual(MatchShape.T, matches[0].Shape);
            Assert.AreEqual(5, matches[0].Cells.Count);
        }

        [Test]
        public void LShapeIsOneMatchWithLShape()
        {
            Board board = TestBoard.FromRows(3, "A..", "A..", "AAA");
            var matches = MatchFinder.FindMatches(board);
            Assert.AreEqual(1, matches.Count);
            Assert.AreEqual(MatchShape.L, matches[0].Shape);
            Assert.AreEqual(5, matches[0].Cells.Count);
        }

        [Test]
        public void HasMatchAtOnlyForCellsInARun()
        {
            Board board = TestBoard.FromRows(3, "BCB", "AAA", "CBC");
            Assert.IsTrue(MatchFinder.HasMatchAt(board, 1, 1));
            Assert.IsFalse(MatchFinder.HasMatchAt(board, 1, 2));
            Assert.IsFalse(MatchFinder.HasMatchAt(board, 5, 5));
        }
    }
}
