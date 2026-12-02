using System.Collections.Generic;
using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class ShufflerTests
    {
        private static int[] CountColours(Board board)
        {
            var counts = new int[board.ColorCount];
            for (int col = 0; col < board.Width; col++)
                for (int row = 0; row < board.Height; row++)
                    counts[board.Get(col, row).Color]++;
            return counts;
        }

        [Test]
        public void ShuffleKeepsTheSamePiecesAndLeavesAPlayableBoard()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                var board = new Board(8, 8, 5);
                BoardGenerator.Fill(board, new XorShiftRandom(seed));
                int[] before = CountColours(board);
                var events = new List<BoardEvent>();

                Shuffler.Shuffle(board, new XorShiftRandom(seed + 1000), events);

                Assert.AreEqual(before, CountColours(board), "pieces changed for seed " + seed);
                Assert.IsFalse(MatchFinder.HasAnyMatch(board), "match after shuffle for seed " + seed);
                Assert.IsTrue(MoveFinder.HasPossibleMove(board), "no move after shuffle for seed " + seed);
            }
        }

        [Test]
        public void ShuffleKeepsTheSamePiecesWithFewColoursToo()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                var board = new Board(8, 8, 4);
                BoardGenerator.Fill(board, new XorShiftRandom(seed));
                int[] before = CountColours(board);
                var events = new List<BoardEvent>();

                Shuffler.Shuffle(board, new XorShiftRandom(seed + 2000), events);

                Assert.AreEqual(before, CountColours(board), "pieces changed for seed " + seed);
                Assert.IsFalse(MatchFinder.HasAnyMatch(board), "match after shuffle for seed " + seed);
                Assert.IsTrue(MoveFinder.HasPossibleMove(board), "no move after shuffle for seed " + seed);
            }
        }

        [Test]
        public void ShuffleReportsTheFullNewLayout()
        {
            var board = new Board(5, 5, 4);
            BoardGenerator.Fill(board, new XorShiftRandom(7));
            var events = new List<BoardEvent>();

            Shuffler.Shuffle(board, new XorShiftRandom(8), events);

            Assert.AreEqual(1, events.Count);
            var shuffle = (ShuffleEvent)events[0];
            Assert.AreEqual(25, shuffle.Cells.Count);
            for (int i = 0; i < shuffle.Cells.Count; i++)
                Assert.AreEqual(board.Get(shuffle.Cells[i]), shuffle.Pieces[i]);
        }

        [Test]
        public void DeadBoardGetsRepaired()
        {
            Board board = TestBoard.FromRows(3, "CCBA", "CABB", "BACA", "BCCB");
            var events = new List<BoardEvent>();

            Shuffler.Shuffle(board, new XorShiftRandom(3), events);

            Assert.IsFalse(MatchFinder.HasAnyMatch(board));
            Assert.IsTrue(MoveFinder.HasPossibleMove(board));
        }
    }
}
