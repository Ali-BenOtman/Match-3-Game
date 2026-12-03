using System.Collections.Generic;
using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class SpecialPieceTests
    {
        private static Match3Game Start(Board board, params int[] refill)
        {
            return new Match3Game(Scenarios.Level(board, 10, GoalSpec.Score(1000000)), board, new ScriptedRandom(refill));
        }

        /// <summary>A 5x5 board with no match anywhere: the colour of a cell is (2 * col + row) % 5.</summary>
        private static Board PatternBoard()
        {
            var board = new Board(5, 5, 5);
            for (int col = 0; col < 5; col++)
                for (int row = 0; row < 5; row++)
                    board.Set(col, row, new Piece((2 * col + row) % 5));
            return board;
        }

        // ---- what a match creates ----

        [Test]
        public void MatchSizeAndShapeDecideTheSpecialPiece()
        {
            var cells = new List<Pos>();
            Assert.AreEqual(SpecialKind.None, new Match(0, cells, MatchShape.Line, 3, true).SpecialCreated);
            Assert.AreEqual(SpecialKind.RocketRow, new Match(0, cells, MatchShape.Line, 4, true).SpecialCreated);
            Assert.AreEqual(SpecialKind.RocketColumn, new Match(0, cells, MatchShape.Line, 4, false).SpecialCreated);
            Assert.AreEqual(SpecialKind.ColorBomb, new Match(0, cells, MatchShape.Line, 5, true).SpecialCreated);
            Assert.AreEqual(SpecialKind.Bomb, new Match(0, cells, MatchShape.L, 3, true).SpecialCreated);
            Assert.AreEqual(SpecialKind.Bomb, new Match(0, cells, MatchShape.T, 3, false).SpecialCreated);
            Assert.AreEqual(SpecialKind.ColorBomb, new Match(0, cells, MatchShape.T, 5, false).SpecialCreated);
        }

        [Test]
        public void HorizontalFourCreatesARowRocketOnThePieceThatMoved()
        {
            Board board = TestBoard.FromRows(5, "CDADE", "AABAD", "EDCDE");
            Match3Game game = Start(board, 3, 4, 3);

            TurnResult result = game.TrySwap(new Pos(2, 1), new Pos(2, 2));

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(4, TestBoard.FirstOf<ClearEvent>(result.Events).Cells.Count);
            var spawn = TestBoard.FirstOf<SpecialSpawnEvent>(result.Events);
            Assert.AreEqual(new Pos(2, 1), spawn.At);
            Assert.AreEqual(SpecialKind.RocketRow, spawn.Piece.Special);
            Assert.AreEqual(0, spawn.Piece.Color);
            Assert.AreEqual(SpecialKind.RocketRow, game.Board.Get(2, 1).Special);
        }

        [Test]
        public void VerticalFourCreatesAColumnRocket()
        {
            Board board = TestBoard.FromRows(5, "CAD", "DAC", "ACA", "EAC", "DCE");
            Match3Game game = Start(board, 1, 3, 2);

            TurnResult result = game.TrySwap(new Pos(0, 2), new Pos(1, 2));

            Assert.IsTrue(result.Accepted);
            var spawn = TestBoard.FirstOf<SpecialSpawnEvent>(result.Events);
            Assert.AreEqual(SpecialKind.RocketColumn, spawn.Piece.Special);
            Assert.AreEqual(new Pos(1, 2), spawn.At);
        }

        [Test]
        public void FiveInARowCreatesAColorBomb()
        {
            Board board = TestBoard.FromRows(5, "CDADE", "AABAA", "EDCDE");
            Match3Game game = Start(board, 1, 2, 1, 2);

            TurnResult result = game.TrySwap(new Pos(2, 1), new Pos(2, 2));

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(5, TestBoard.FirstOf<ClearEvent>(result.Events).Cells.Count);
            Assert.AreEqual(SpecialKind.ColorBomb, TestBoard.FirstOf<SpecialSpawnEvent>(result.Events).Piece.Special);
        }

        [Test]
        public void LShapeCreatesABombAtTheCorner()
        {
            Board board = TestBoard.FromRows(5, "CAEBD", "BADCE", "AEAAC", "DBCEA");
            Match3Game game = Start(board, 3, 4, 3, 4);

            TurnResult result = game.TrySwap(new Pos(0, 1), new Pos(1, 1));

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(5, TestBoard.FirstOf<ClearEvent>(result.Events).Cells.Count);
            var spawn = TestBoard.FirstOf<SpecialSpawnEvent>(result.Events);
            Assert.AreEqual(SpecialKind.Bomb, spawn.Piece.Special);
            Assert.AreEqual(new Pos(1, 1), spawn.At);
        }

        [Test]
        public void ColorBombNeverMakesAMatchItself()
        {
            Board board = TestBoard.FromRows(3, "AAA");
            board.Set(1, 0, new Piece(0, SpecialKind.ColorBomb));

            Assert.IsFalse(MatchFinder.HasAnyMatch(board));
            Assert.AreEqual(0, MatchFinder.FindMatches(board).Count);
        }

        // ---- what a special does ----

        [Test]
        public void SwappingARocketClearsItsRowWithoutNeedingAMatch()
        {
            Board board = PatternBoard();
            board.Set(2, 1, new Piece(board.Get(2, 1).Color, SpecialKind.RocketRow));
            Match3Game game = Start(board, 0, 1, 2, 3, 4);

            // Swap with the cell above: the rocket moves to row 2 and fires along it.
            TurnResult result = game.TrySwap(new Pos(2, 1), new Pos(2, 2));

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(9, game.MovesLeft);
            var activation = TestBoard.FirstOf<ActivationEvent>(result.Events);
            Assert.AreEqual(new Pos(2, 2), activation.At);
            Assert.AreEqual(5, activation.Cells.Count);
            foreach (Pos cell in activation.Cells) Assert.AreEqual(2, cell.Row);
        }

        [Test]
        public void BombClearsAnAreaAroundItClippedAtTheEdge()
        {
            Board board = PatternBoard();
            board.Set(2, 2, new Piece(board.Get(2, 2).Color, SpecialKind.Bomb));
            Match3Game game = Start(board, 0, 1, 2, 3, 4);

            // The bomb moves up to (2,3) and clears columns 0-4, rows 1-4 (the radius reaches row 5, which is off the board).
            TurnResult result = game.TrySwap(new Pos(2, 2), new Pos(2, 3));

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(20, TestBoard.FirstOf<ActivationEvent>(result.Events).Cells.Count);
        }

        [Test]
        public void ColorBombSwappedWithAPieceClearsEveryPieceOfThatColor()
        {
            Board board = PatternBoard();
            board.Set(0, 0, new Piece(0, SpecialKind.ColorBomb));
            int swappedColor = board.Get(1, 0).Color;
            int sameColor = 0;
            for (int col = 0; col < 5; col++)
                for (int row = 0; row < 5; row++)
                    if (board.Get(col, row).Color == swappedColor) sameColor++;
            Match3Game game = Start(board, 0, 1, 2, 3, 4);

            TurnResult result = game.TrySwap(new Pos(0, 0), new Pos(1, 0));

            Assert.IsTrue(result.Accepted);
            // every piece of that colour, plus the bomb itself
            Assert.AreEqual(sameColor + 1, TestBoard.FirstOf<ClearEvent>(result.Events).Cells.Count);
        }

        [Test]
        public void TwoColorBombsSwappedTogetherClearTheWholeBoard()
        {
            Board board = PatternBoard();
            board.Set(0, 0, new Piece(0, SpecialKind.ColorBomb));
            board.Set(1, 0, new Piece(1, SpecialKind.ColorBomb));
            Match3Game game = Start(board, 0, 1, 2, 3, 4);

            TurnResult result = game.TrySwap(new Pos(0, 0), new Pos(1, 0));

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(25, TestBoard.FirstOf<ClearEvent>(result.Events).Cells.Count);
        }

        [Test]
        public void ASpecialCaughtInAnotherSpecialsBlastFiresToo()
        {
            Board board = PatternBoard();
            board.Set(0, 1, new Piece(board.Get(0, 1).Color, SpecialKind.RocketRow));
            board.Set(3, 2, new Piece(board.Get(3, 2).Color, SpecialKind.Bomb));
            Match3Game game = Start(board, 0, 1, 2, 3, 4);

            // The rocket moves up into row 2 and fires along it; the bomb sits in that row.
            TurnResult result = game.TrySwap(new Pos(0, 1), new Pos(0, 2));

            Assert.AreEqual(2, TestBoard.CountOf<ActivationEvent>(result.Events));
            Assert.IsTrue(TestBoard.FirstOf<ClearEvent>(result.Events).Cells.Count > 5);
        }

        [Test]
        public void ASpecialInsideAMatchFires()
        {
            // Moving the A at (2,1) down makes A A A along the bottom row. The A at (0,0) is a row rocket,
            // so it also clears the two other cells in that row.
            Board board = TestBoard.FromRows(5, "BCDEB", "CDAEC", "AADCE");
            board.Set(0, 0, new Piece(0, SpecialKind.RocketRow));
            Match3Game game = Start(board, 1, 2, 3, 4, 0);

            TurnResult result = game.TrySwap(new Pos(2, 1), new Pos(2, 0));

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(1, TestBoard.CountOf<ActivationEvent>(result.Events));
            Assert.AreEqual(new Pos(0, 0), TestBoard.FirstOf<ActivationEvent>(result.Events).At);
            Assert.AreEqual(5, TestBoard.FirstOf<ClearEvent>(result.Events).Cells.Count);
        }

        [Test]
        public void ABoardWithASpecialAlwaysHasAMove()
        {
            Board dead = TestBoard.FromRows(3, "CCBA", "CABB", "BACA", "BCCB");
            Assert.IsFalse(MoveFinder.HasPossibleMove(dead));

            dead.Set(1, 1, new Piece(dead.Get(1, 1).Color, SpecialKind.RocketColumn));
            Assert.IsTrue(MoveFinder.HasPossibleMove(dead));
        }

        // ---- many random games ----

        [Test]
        public void RandomWinsWithLeftoverMovesSettleOnAFullBoard()
        {
            int wonWithBonus = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var config = Scenarios.Level(new Board(8, 8, 5), 30, GoalSpec.Score(100));
                config.RefillAvoidMatchPercent = 70;
                var game = new Match3Game(config, new XorShiftRandom(seed));
                var pick = new XorShiftRandom(seed + 900);

                while (game.Status == LevelStatus.Playing)
                {
                    TurnResult result = null;
                    for (int tries = 0; tries < 400 && (result == null || !result.Accepted); tries++)
                    {
                        var a = new Pos(pick.Next(8), pick.Next(8));
                        var b = pick.Next(2) == 0 ? new Pos(a.Col + 1, a.Row) : new Pos(a.Col, a.Row + 1);
                        result = game.TrySwap(a, b);
                    }
                    Assert.IsTrue(result != null && result.Accepted);
                }

                Assert.AreEqual(LevelStatus.Won, game.Status);
                Assert.AreEqual(0, game.MovesLeft, "leftover moves are all cashed in, seed " + seed);
                Assert.IsFalse(MatchFinder.HasAnyMatch(game.Board), "match left on the board, seed " + seed);
                for (int col = 0; col < 8; col++)
                    for (int row = 0; row < 8; row++)
                        Assert.IsFalse(game.Board.Get(col, row).IsEmpty, "empty cell, seed " + seed);
                if (game.Stars >= 1) wonWithBonus++;
            }
            Assert.AreEqual(60, wonWithBonus);
        }

        [Test]
        public void RandomGamesWithSpecialsAlwaysSettleOnAFullBoard()
        {
            int specialsSpawned = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var config = Scenarios.Level(new Board(8, 8, 5), 25, GoalSpec.Score(10000000));
                config.RefillAvoidMatchPercent = 70;
                var random = new XorShiftRandom(seed);
                var game = new Match3Game(config, random);
                var pick = new XorShiftRandom(seed + 500);

                while (game.Status == LevelStatus.Playing)
                {
                    TurnResult result = null;
                    for (int tries = 0; tries < 400 && (result == null || !result.Accepted); tries++)
                    {
                        var a = new Pos(pick.Next(8), pick.Next(8));
                        var b = pick.Next(2) == 0 ? new Pos(a.Col + 1, a.Row) : new Pos(a.Col, a.Row + 1);
                        result = game.TrySwap(a, b);
                    }
                    Assert.IsTrue(result != null && result.Accepted, "no accepted swap found, seed " + seed);

                    specialsSpawned += TestBoard.CountOf<SpecialSpawnEvent>(result.Events);
                    for (int col = 0; col < 8; col++)
                        for (int row = 0; row < 8; row++)
                            Assert.IsFalse(game.Board.Get(col, row).IsEmpty, "empty cell after a turn, seed " + seed);
                    Assert.IsFalse(MatchFinder.HasAnyMatch(game.Board), "ready-made match left, seed " + seed);
                    Assert.IsTrue(MoveFinder.HasPossibleMove(game.Board) || game.Status != LevelStatus.Playing, "no move, seed " + seed);
                }
            }
            Assert.IsTrue(specialsSpawned > 0, "random play should create some special pieces");
        }
    }
}
