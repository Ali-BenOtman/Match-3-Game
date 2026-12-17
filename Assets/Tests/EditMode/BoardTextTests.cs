using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class BoardTextTests
    {
        [Test]
        public void LettersBecomeColoursWithTopRowFirst()
        {
            Board board = BoardText.Parse("AB\nCD", 2, 2, 5, new XorShiftRandom(1));

            Assert.AreEqual("AB|CD", TestBoard.Dump(board));
            Assert.AreEqual(2, board.Get(0, 0).Color); // bottom-left is the last line's first letter
        }

        [Test]
        public void LowerCaseAndWindowsLineEndingsAreAccepted()
        {
            Board board = BoardText.Parse("ab\r\ncd", 2, 2, 5, new XorShiftRandom(1));
            Assert.AreEqual("AB|CD", TestBoard.Dump(board));
        }

        [Test]
        public void DotsAndMissingTextAreFilledWithoutMakingAMatch()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                Board board = BoardText.Parse("AA.\n", 8, 8, 5, new XorShiftRandom(seed));

                for (int col = 0; col < 8; col++)
                    for (int row = 0; row < 8; row++)
                        Assert.IsFalse(board.Get(col, row).IsEmpty);
                Assert.AreEqual(0, board.Get(0, 7).Color);
                Assert.IsFalse(MatchFinder.HasAnyMatch(board), "seed " + seed);
            }
        }

        [Test]
        public void SameSeedGivesTheSameBoard()
        {
            string first = TestBoard.Dump(BoardText.Parse("A.\n..", 6, 6, 5, new XorShiftRandom(7)));
            string second = TestBoard.Dump(BoardText.Parse("A.\n..", 6, 6, 5, new XorShiftRandom(7)));
            Assert.AreEqual(first, second);
        }

        [Test]
        public void LettersBeyondTheColourCountAreRandomCells()
        {
            Board board = BoardText.Parse("Z", 3, 3, 3, new XorShiftRandom(2));
            Assert.IsTrue(board.Get(0, 2).Color >= 0 && board.Get(0, 2).Color < 3);
        }
    }
}
