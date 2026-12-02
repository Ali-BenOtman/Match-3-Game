using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class BoardGeneratorTests
    {
        [Test]
        public void GeneratedBoardsHaveNoMatchAndAtLeastOnePossibleMove()
        {
            for (int seed = 1; seed <= 300; seed++)
            {
                var board = new Board(8, 8, 5);
                BoardGenerator.Fill(board, new XorShiftRandom(seed));

                Assert.IsFalse(MatchFinder.HasAnyMatch(board), "match on board for seed " + seed);
                Assert.IsTrue(MoveFinder.HasPossibleMove(board), "no move on board for seed " + seed);
            }
        }

        [Test]
        public void GeneratedBoardIsFullAndUsesOnlyValidColours()
        {
            var board = new Board(6, 7, 4);
            BoardGenerator.Fill(board, new XorShiftRandom(42));

            for (int col = 0; col < board.Width; col++)
            {
                for (int row = 0; row < board.Height; row++)
                {
                    Piece piece = board.Get(col, row);
                    Assert.IsFalse(piece.IsEmpty);
                    Assert.IsTrue(piece.Color >= 0 && piece.Color < 4);
                }
            }
        }

        [Test]
        public void SameSeedGivesSameBoard()
        {
            var first = new Board(8, 8, 5);
            var second = new Board(8, 8, 5);
            BoardGenerator.Fill(first, new XorShiftRandom(123));
            BoardGenerator.Fill(second, new XorShiftRandom(123));
            Assert.AreEqual(TestBoard.Dump(first), TestBoard.Dump(second));
        }

        [Test]
        public void DifferentSeedsGiveDifferentBoards()
        {
            var first = new Board(8, 8, 5);
            var second = new Board(8, 8, 5);
            BoardGenerator.Fill(first, new XorShiftRandom(1));
            BoardGenerator.Fill(second, new XorShiftRandom(2));
            Assert.AreNotEqual(TestBoard.Dump(first), TestBoard.Dump(second));
        }

        [Test]
        public void FewerThanThreeColoursIsRejected()
        {
            var board = new Board(4, 4, 2);
            bool threw = false;
            try
            {
                BoardGenerator.Fill(board, new XorShiftRandom(1));
            }
            catch (System.InvalidOperationException)
            {
                threw = true;
            }
            Assert.IsTrue(threw);
        }
    }
}
