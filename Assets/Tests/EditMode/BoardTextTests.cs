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

        [Test]
        public void EachLetterMakesItsSpecialAndKeepsTheColour()
        {
            Board board = TestBoard.FromRows(5, "ABCD", "BCDA", "CDAB", "DABC");
            BoardText.ApplySpecials(board, "RCBX");

            Assert.AreEqual(new Piece(0, SpecialKind.RocketRow), board.Get(0, 3));
            Assert.AreEqual(new Piece(1, SpecialKind.RocketColumn), board.Get(1, 3));
            Assert.AreEqual(new Piece(2, SpecialKind.Bomb), board.Get(2, 3));
            Assert.AreEqual(new Piece(3, SpecialKind.ColorBomb), board.Get(3, 3));
        }

        [Test]
        public void TopRowFirstAndLowerCaseAndDotsAreAccepted()
        {
            Board board = TestBoard.FromRows(5, "ABCD", "BCDA", "CDAB", "DABC");
            BoardText.ApplySpecials(board, "....\r\n....\r\n....\r\n.b..");

            Assert.AreEqual(SpecialKind.Bomb, board.Get(1, 0).Special);
            Assert.AreEqual(SpecialKind.None, board.Get(0, 0).Special);
            Assert.AreEqual(SpecialKind.None, board.Get(1, 3).Special);
        }

        [Test]
        public void UnknownCharactersAndTextOutsideTheBoardAreIgnored()
        {
            Board board = TestBoard.FromRows(5, "AB", "BC");
            BoardText.ApplySpecials(board, "?!zzzR\n..\nRRRR");

            for (int col = 0; col < 2; col++)
                for (int row = 0; row < 2; row++)
                    Assert.AreEqual(SpecialKind.None, board.Get(col, row).Special);
        }

        [Test]
        public void ASpecialOnAnEmptyCellIsRefused()
        {
            Board board = TestBoard.FromRows(5, "A.", "BC");
            Expect.Throws<System.ArgumentException>(() => BoardText.ApplySpecials(board, ".R"));
        }

        [Test]
        public void APlacedRocketFiresWhenSwappedAndClearsItsRow()
        {
            Board board = TestBoard.FromRows(5, "ABCD", "BCDA", "CDAB", "DABC");
            BoardText.ApplySpecials(board, "R...");
            LevelConfig config = Scenarios.Level(board, 5, GoalSpec.Score(100000));
            var game = new Match3Game(config, board, new XorShiftRandom(3));

            TurnResult result = game.TrySwap(new Pos(0, 3), new Pos(1, 3));

            Assert.IsTrue(result.Accepted);
            ActivationEvent fired = TestBoard.FirstOf<ActivationEvent>(result.Events);
            Assert.IsNotNull(fired);
            Assert.AreEqual(SpecialKind.RocketRow, fired.Piece.Special);
            Assert.AreEqual(4, fired.Cells.Count);
        }
    }
}
