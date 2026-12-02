using System.Collections.Generic;
using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class GravityTests
    {
        [Test]
        public void CollapseDropsPiecesIntoGapsAndLeavesFullColumnsAlone()
        {
            // column 0 (top to bottom): A, empty, B. Column 1 is full.
            Board board = TestBoard.FromRows(3, "AC", ".B", "BC");
            var events = new List<BoardEvent>();

            Gravity.Collapse(board, events);

            Assert.AreEqual(".C|AB|BC", TestBoard.Dump(board));
            Assert.AreEqual(1, events.Count);
            var fall = (FallEvent)events[0];
            Assert.AreEqual(new Pos(0, 2), fall.From);
            Assert.AreEqual(new Pos(0, 1), fall.To);
            Assert.AreEqual(0, fall.Piece.Color);
        }

        [Test]
        public void CollapseMovesEveryPieceAboveAGapDownTheSameDistance()
        {
            Board board = TestBoard.FromRows(3, "A", "B", ".", ".", "C");
            var events = new List<BoardEvent>();

            Gravity.Collapse(board, events);

            Assert.AreEqual(".|.|A|B|C", TestBoard.Dump(board));
            Assert.AreEqual(2, events.Count);
        }

        [Test]
        public void CollapseDoesNothingOnAFullBoard()
        {
            Board board = TestBoard.FromRows(3, "AB", "BA");
            var events = new List<BoardEvent>();
            Gravity.Collapse(board, events);
            Assert.AreEqual(0, events.Count);
            Assert.AreEqual("AB|BA", TestBoard.Dump(board));
        }

        [Test]
        public void RefillFillsTopOfColumnsWithScriptedPieces()
        {
            Board board = TestBoard.FromRows(3, ".C", ".B", "BC");
            var events = new List<BoardEvent>();

            Gravity.Refill(board, new ScriptedRandom(0, 1), events);

            Assert.AreEqual("BC|AB|BC", TestBoard.Dump(board));
            Assert.AreEqual(2, events.Count);
            var first = (SpawnEvent)events[0];
            Assert.AreEqual(new Pos(0, 1), first.At);
            Assert.AreEqual(0, first.Piece.Color);
            Assert.AreEqual(3, first.StartRow);
            var second = (SpawnEvent)events[1];
            Assert.AreEqual(new Pos(0, 2), second.At);
            Assert.AreEqual(1, second.Piece.Color);
            Assert.AreEqual(4, second.StartRow);
        }

        [Test]
        public void CollapseThenRefillLeavesNoEmptyCells()
        {
            Board board = TestBoard.FromRows(4, "ABCD", "..CD", "A.C.", "AB..");
            var events = new List<BoardEvent>();

            Gravity.Collapse(board, events);
            Gravity.Refill(board, new XorShiftRandom(5), events);

            for (int col = 0; col < board.Width; col++)
                for (int row = 0; row < board.Height; row++)
                    Assert.IsFalse(board.Get(col, row).IsEmpty);
        }
    }
}
