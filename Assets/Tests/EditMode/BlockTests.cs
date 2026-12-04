using System.Collections.Generic;
using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class BlockTests
    {
        // SimpleSwapBoard (top row first):  C D E C D / D E C D E / A A B A C / B C D E B.
        // Swapping (2,1) and (3,1) clears (0,1), (1,1), (2,1).
        private static Match3Game SimpleBlockGame(int moves, BlockSpec[] blocks, GoalSpec goal, params int[] random)
        {
            Board board = Scenarios.SimpleSwapBoard();
            LevelConfig config = Scenarios.Level(board, moves, goal);
            config.Blocks.AddRange(blocks);
            return new Match3Game(config, board, new ScriptedRandom(random));
        }

        private static TurnResult PlaySimpleSwap(Match3Game game)
        {
            return game.TrySwap(new Pos(2, 1), new Pos(3, 1));
        }

        private static List<BlockHitEvent> BlockHits(TurnResult result)
        {
            var hits = new List<BlockHitEvent>();
            foreach (BoardEvent e in result.Events)
            {
                var hit = e as BlockHitEvent;
                if (hit != null) hits.Add(hit);
            }
            return hits;
        }

        private static void AssertNoEmptyCellsExceptBlocks(Match3Game game, string message)
        {
            for (int col = 0; col < game.Board.Width; col++)
            {
                for (int row = 0; row < game.Board.Height; row++)
                {
                    if (game.Board.IsBlock(col, row)) Assert.IsTrue(game.Board.Get(col, row).IsEmpty, "block cell holds a piece, " + message);
                    else Assert.IsFalse(game.Board.Get(col, row).IsEmpty, "empty cell " + col + "," + row + ", " + message);
                }
            }
        }

        // ---- the block itself ----

        [Test]
        public void ABlockTakesItsCellAndCannotBeSwapped()
        {
            Match3Game game = SimpleBlockGame(5, new[] { new BlockSpec(2, 2, 2) }, GoalSpec.ClearBlocks(1), 0, 1, 0, 1);

            Assert.AreEqual(2, game.Board.GetBlock(2, 2));
            Assert.IsTrue(game.Board.IsBlock(2, 2));
            Assert.IsTrue(game.Board.Get(2, 2).IsEmpty);
            Assert.AreEqual(1, game.Board.BlockCount);

            TurnResult result = game.TrySwap(new Pos(2, 2), new Pos(2, 3));

            Assert.IsFalse(result.Accepted);
            Assert.AreEqual(5, game.MovesLeft);
        }

        [Test]
        public void NoPieceCanBePutInABlockCell()
        {
            var board = new Board(3, 3, 3);
            board.SetBlock(1, 1, 1);

            Expect.Throws<System.InvalidOperationException>(() => board.Set(1, 1, new Piece(0)));
            board.Set(1, 1, Piece.Empty); // clearing is fine
        }

        [Test]
        public void CloneKeepsTheBlocks()
        {
            var board = new Board(3, 3, 3);
            board.SetBlock(1, 1, 2);

            Board copy = board.Clone();
            board.SetBlock(1, 1, 0);

            Assert.AreEqual(2, copy.GetBlock(1, 1));
        }

        // ---- what hits a block ----

        [Test]
        public void AMatchNextToABlockBreaksOneHitBlock()
        {
            Match3Game game = SimpleBlockGame(5, new[] { new BlockSpec(2, 2, 1) }, GoalSpec.ClearBlocks(1), 0, 1, 0, 1);

            TurnResult result = PlaySimpleSwap(game);

            List<BlockHitEvent> hits = BlockHits(result);
            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual(new Pos(2, 2), hits[0].At);
            Assert.AreEqual(0, hits[0].HitsLeft);
            Assert.AreEqual(0, game.Board.GetBlock(2, 2));
            Assert.AreEqual(LevelStatus.Won, result.Status);
        }

        [Test]
        public void ABlockWithMoreHitsSurvivesTheFirstOne()
        {
            Match3Game game = SimpleBlockGame(5, new[] { new BlockSpec(2, 2, 3), new BlockSpec(4, 3, 1) }, GoalSpec.ClearBlocks(2), 0, 2, 0, 2);

            TurnResult result = PlaySimpleSwap(game);

            List<BlockHitEvent> hits = BlockHits(result);
            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual(2, hits[0].HitsLeft);
            Assert.AreEqual(2, game.Board.GetBlock(2, 2));
            Assert.AreEqual(0, game.Goals[0].Progress, "a cracked block does not count");
        }

        [Test]
        public void AMatchOnlyTouchingAtACornerDoesNotHit()
        {
            // (3,2) touches the cleared cell (2,1) only diagonally.
            Match3Game game = SimpleBlockGame(5, new[] { new BlockSpec(3, 2, 1), new BlockSpec(4, 3, 1) }, GoalSpec.ClearBlocks(2), 0, 1, 0, 1);

            TurnResult result = PlaySimpleSwap(game);

            Assert.AreEqual(1, TestBoard.CountOf<ClearEvent>(result.Events), "this test needs a turn without a chain reaction");
            Assert.AreEqual(1, game.Board.GetBlock(3, 2));
            Assert.AreEqual(0, BlockHits(result).Count);
        }

        [Test]
        public void ABlockIsHitOncePerStepEvenWhenSeveralClearedCellsTouchIt()
        {
            // The block at (1,2) sits above the cleared (1,1) and beside nothing else cleared; the match is 3 wide so
            // (0,2) and (2,2) are not blocks. Put the block above the middle of the run.
            Match3Game game = SimpleBlockGame(5, new[] { new BlockSpec(1, 2, 3), new BlockSpec(4, 3, 1) }, GoalSpec.ClearBlocks(2), 0, 1, 0, 1);

            TurnResult result = PlaySimpleSwap(game);

            Assert.AreEqual(1, BlockHits(result).FindAll(h => h.At.Equals(new Pos(1, 2))).Count);
        }

        [Test]
        public void ARocketBlastHitsBlocksInItsRow()
        {
            var board = new Board(5, 5, 5);
            for (int col = 0; col < 5; col++)
                for (int row = 0; row < 5; row++)
                    board.Set(col, row, new Piece((2 * col + row) % 5));
            board.Set(2, 1, new Piece(board.Get(2, 1).Color, SpecialKind.RocketRow));
            LevelConfig config = Scenarios.Level(board, 10, GoalSpec.ClearBlocks(2));
            config.Blocks.Add(new BlockSpec(0, 2, 1));
            config.Blocks.Add(new BlockSpec(4, 2, 2));
            var game = new Match3Game(config, board, new ScriptedRandom(0, 1, 2, 3, 4, 0, 2, 4, 1, 3));

            // The rocket swaps up into row 2 and fires along it, over both blocks.
            TurnResult result = game.TrySwap(new Pos(2, 1), new Pos(2, 2));

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(0, game.Board.GetBlock(0, 2));
            Assert.AreEqual(1, game.Board.GetBlock(4, 2));
            Assert.AreEqual(1, game.Goals[0].Progress);
        }

        [Test]
        public void ClearingTheLastBlockWinsAClearBlocksLevel()
        {
            Match3Game game = SimpleBlockGame(5, new[] { new BlockSpec(2, 2, 1) }, GoalSpec.ClearBlocks(1), 0, 1, 0, 1);

            TurnResult result = PlaySimpleSwap(game);

            Assert.AreEqual(LevelStatus.Won, result.Status);
            Assert.AreEqual(1, game.Goals[0].Progress);
        }

        [Test]
        public void RunningOutOfMovesWithBlocksLeftLoses()
        {
            Match3Game game = SimpleBlockGame(1, new[] { new BlockSpec(3, 2, 1) }, GoalSpec.ClearBlocks(1), 0, 1, 0, 1);

            TurnResult result = PlaySimpleSwap(game);

            Assert.AreEqual(LevelStatus.Lost, result.Status);
        }

        // ---- falling around a block ----

        [Test]
        public void PiecesDoNotFallThroughABlock()
        {
            // Column 2 has a block at (2,2): the piece above it stays on top of it.
            Match3Game game = SimpleBlockGame(5, new[] { new BlockSpec(2, 2, 3), new BlockSpec(4, 3, 1) }, GoalSpec.ClearBlocks(2), 0, 2, 0, 2);
            Piece above = game.Board.Get(2, 3);

            TurnResult result = PlaySimpleSwap(game);

            Assert.AreEqual(above, game.Board.Get(2, 3));
            Assert.IsTrue(game.Board.IsBlock(2, 2));
            foreach (BoardEvent e in result.Events)
            {
                var fall = e as FallEvent;
                if (fall != null) Assert.IsFalse(fall.From.Col == 2 && fall.From.Row == 3, "the piece on top of the block must not move");
            }
        }

        [Test]
        public void TheCellUnderABlockIsFilledDiagonally()
        {
            Match3Game game = SimpleBlockGame(5, new[] { new BlockSpec(2, 2, 3), new BlockSpec(4, 3, 1) }, GoalSpec.ClearBlocks(2), 0, 2, 0, 2);

            TurnResult result = PlaySimpleSwap(game);

            FallEvent diagonal = null;
            foreach (BoardEvent e in result.Events)
            {
                var fall = e as FallEvent;
                if (fall != null && fall.From.Col != fall.To.Col) diagonal = fall;
            }
            Assert.IsNotNull(diagonal);
            Assert.AreEqual(new Pos(2, 1), diagonal.To);
            Assert.AreEqual(2, diagonal.From.Row);
            Assert.IsTrue(diagonal.From.Col == 1 || diagonal.From.Col == 3);
            AssertNoEmptyCellsExceptBlocks(game, "after the turn");
        }

        [Test]
        public void WhenBothSidesCanFeedTheScriptedRandomPicksTheSide()
        {
            // Draws: two refills, then the left-or-right pick (0 = left, 1 = right).
            Match3Game left = SimpleBlockGame(5, new[] { new BlockSpec(2, 2, 3), new BlockSpec(4, 3, 1) }, GoalSpec.ClearBlocks(2), 0, 2, 0, 2);
            Match3Game right = SimpleBlockGame(5, new[] { new BlockSpec(2, 2, 3), new BlockSpec(4, 3, 1) }, GoalSpec.ClearBlocks(2), 0, 2, 1, 2);

            TurnResult leftResult = PlaySimpleSwap(left);
            TurnResult rightResult = PlaySimpleSwap(right);

            Assert.AreEqual(1, DiagonalSource(leftResult).Col);
            Assert.AreEqual(3, DiagonalSource(rightResult).Col);
        }

        private static Pos DiagonalSource(TurnResult result)
        {
            foreach (BoardEvent e in result.Events)
            {
                var fall = e as FallEvent;
                if (fall != null && fall.From.Col != fall.To.Col) return fall.From;
            }
            Assert.Fail("no diagonal move");
            return new Pos(-1, -1);
        }

        [Test]
        public void ABrokenBlocksCellFillsLikeAnyOtherCell()
        {
            Match3Game game = SimpleBlockGame(5, new[] { new BlockSpec(2, 2, 1), new BlockSpec(4, 3, 1) }, GoalSpec.ClearBlocks(2), 0, 1, 0, 1);

            PlaySimpleSwap(game);

            Assert.IsFalse(game.Board.IsBlock(2, 2));
            AssertNoEmptyCellsExceptBlocks(game, "after the block broke");
            Assert.IsFalse(game.Board.Get(2, 2).IsEmpty);
        }

        // ---- level checks ----

        [Test]
        public void AnUnfillableLayoutIsRefused()
        {
            // The cell (0,1) sits under a block with the board edge on one side and a block on the other.
            Board board = TestBoard.FromRows(3, "ABC", "BCA", "CAB");
            LevelConfig config = Scenarios.Level(board, 5, GoalSpec.Score(10));
            config.Blocks.Add(new BlockSpec(0, 1, 1));
            config.Blocks.Add(new BlockSpec(1, 1, 1));

            // (0,0) is under the block at (0,1) and the only neighbour on the row above, (1,1), is a block too.
            Expect.Throws<System.ArgumentException>(() => new Match3Game(config, board, new ScriptedRandom(0)));
            Assert.IsTrue(Gravity.FindUnfillableCell(BoardWithBlocks(3, 3, new Pos(0, 1), new Pos(1, 1))).HasValue);
        }

        [Test]
        public void AFillableLayoutIsAccepted()
        {
            Assert.IsFalse(Gravity.FindUnfillableCell(BoardWithBlocks(5, 5, new Pos(2, 2), new Pos(1, 3))).HasValue);
        }

        private static Board BoardWithBlocks(int width, int height, params Pos[] blocks)
        {
            var board = new Board(width, height, 4);
            foreach (Pos block in blocks) board.SetBlock(block.Col, block.Row, 1);
            return board;
        }

        [Test]
        public void BadBlockLayoutsAreRefused()
        {
            Board board = Scenarios.SimpleSwapBoard();

            LevelConfig outside = Scenarios.Level(board, 5, GoalSpec.Score(10));
            outside.Blocks.Add(new BlockSpec(9, 9, 1));
            Expect.Throws<System.ArgumentException>(() => new Match3Game(outside, Scenarios.SimpleSwapBoard(), new ScriptedRandom(1)));

            LevelConfig noHits = Scenarios.Level(board, 5, GoalSpec.Score(10));
            noHits.Blocks.Add(new BlockSpec(2, 2, 0));
            Expect.Throws<System.ArgumentException>(() => new Match3Game(noHits, Scenarios.SimpleSwapBoard(), new ScriptedRandom(1)));

            LevelConfig both = Scenarios.Level(board, 5, GoalSpec.Score(10));
            both.Blocks.Add(new BlockSpec(2, 2, 1));
            both.Ice.Add(new IceSpec(2, 2, 1));
            Expect.Throws<System.ArgumentException>(() => new Match3Game(both, Scenarios.SimpleSwapBoard(), new ScriptedRandom(1)));
        }

        [Test]
        public void AClearBlocksGoalBiggerThanTheBlocksIsRefused()
        {
            Board board = Scenarios.SimpleSwapBoard();
            LevelConfig config = Scenarios.Level(board, 5, GoalSpec.ClearBlocks(2));
            config.Blocks.Add(new BlockSpec(2, 2, 1));

            Expect.Throws<System.ArgumentException>(() => new Match3Game(config, board, new ScriptedRandom(1)));
        }

        [Test]
        public void GoalsReportTheirKind()
        {
            Goal goal = Goal.Create(GoalSpec.ClearBlocks(3));

            Assert.AreEqual(GoalKind.ClearBlocks, goal.Kind);
            Assert.AreEqual(3, goal.Target);
        }

        [Test]
        public void ARandomBoardIsFilledAroundItsBlocks()
        {
            var config = Scenarios.Level(new Board(8, 8, 5), 10, GoalSpec.ClearBlocks(2));
            config.Blocks.Add(new BlockSpec(3, 4, 2));
            config.Blocks.Add(new BlockSpec(5, 2, 1));

            var game = new Match3Game(config, new XorShiftRandom(7));

            AssertNoEmptyCellsExceptBlocks(game, "at the start");
            Assert.IsFalse(MatchFinder.HasAnyMatch(game.Board));
            Assert.IsTrue(MoveFinder.HasPossibleMove(game.Board));
        }

        // ---- shuffle ----

        [Test]
        public void ShufflingLeavesBlocksWhereTheyAre()
        {
            var board = new Board(5, 5, 5);
            for (int col = 0; col < 5; col++)
                for (int row = 0; row < 5; row++)
                    board.Set(col, row, new Piece((2 * col + row) % 5));
            board.SetBlock(2, 2, 2);
            board.SetBlock(0, 4, 1);
            var events = new List<BoardEvent>();

            Shuffler.Shuffle(board, new XorShiftRandom(3), events);

            Assert.AreEqual(2, board.GetBlock(2, 2));
            Assert.AreEqual(1, board.GetBlock(0, 4));
            var shuffle = TestBoard.FirstOf<ShuffleEvent>(events);
            Assert.AreEqual(25 - 2, shuffle.Cells.Count, "block cells are not part of a shuffle");
            foreach (Pos cell in shuffle.Cells) Assert.IsFalse(board.IsBlock(cell.Col, cell.Row));
            Assert.IsFalse(MatchFinder.HasAnyMatch(board));
        }

        // ---- many random games ----

        [Test]
        public void RandomGamesWithBlocksKeepEveryRuleExact()
        {
            int won = 0, diagonalMoves = 0, brokenTotal = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var layout = new XorShiftRandom(seed + 31);
                var config = Scenarios.Level(new Board(8, 8, 5), 40, GoalSpec.Score(1));
                config.Goals.Clear();

                var scratch = new Board(8, 8, 5);
                var hp = new Dictionary<Pos, int>();
                while (hp.Count < 7)
                {
                    var cell = new Pos(layout.Next(8), layout.Next(8));
                    if (hp.ContainsKey(cell)) continue;
                    scratch.SetBlock(cell.Col, cell.Row, 1);
                    if (Gravity.FindUnfillableCell(scratch).HasValue)
                    {
                        scratch.SetBlock(cell.Col, cell.Row, 0);
                        continue;
                    }
                    hp[cell] = 1 + layout.Next(3);
                    config.Blocks.Add(new BlockSpec(cell.Col, cell.Row, hp[cell]));
                }
                config.Goals.Add(GoalSpec.ClearBlocks(7));
                config.RefillAvoidMatchPercent = 70;

                var game = new Match3Game(config, new XorShiftRandom(seed));
                var pick = new XorShiftRandom(seed + 500);
                int broken = 0;

                while (game.Status == LevelStatus.Playing)
                {
                    TurnResult result = null;
                    for (int tries = 0; tries < 400 && (result == null || !result.Accepted); tries++)
                    {
                        var a = new Pos(pick.Next(8), pick.Next(8));
                        var b = pick.Next(2) == 0 ? new Pos(a.Col + 1, a.Row) : new Pos(a.Col, a.Row + 1);
                        result = game.TrySwap(a, b);
                    }
                    Assert.IsTrue(result != null && result.Accepted, "no accepted swap, seed " + seed);

                    foreach (BoardEvent e in result.Events)
                    {
                        var fall = e as FallEvent;
                        if (fall != null && fall.From.Col != fall.To.Col) diagonalMoves++;
                    }

                    foreach (BlockHitEvent hit in BlockHits(result))
                    {
                        Assert.IsTrue(hp.ContainsKey(hit.At) && hp[hit.At] > 0, "hit on a cell without a block, seed " + seed);
                        hp[hit.At]--;
                        Assert.AreEqual(hp[hit.At], hit.HitsLeft, "hits left disagree, seed " + seed);
                        if (hit.HitsLeft == 0) broken++;
                    }

                    foreach (KeyValuePair<Pos, int> pair in hp)
                        Assert.AreEqual(pair.Value, game.Board.GetBlock(pair.Key), "block mismatch, seed " + seed);
                    Assert.AreEqual(broken, game.Goals[0].Progress, "goal progress is not the broken count, seed " + seed);
                    AssertNoEmptyCellsExceptBlocks(game, "seed " + seed);
                    Assert.IsFalse(MatchFinder.HasAnyMatch(game.Board), "ready-made match left, seed " + seed);
                    Assert.IsTrue(MoveFinder.HasPossibleMove(game.Board) || game.Status != LevelStatus.Playing, "no move, seed " + seed);
                }

                brokenTotal += broken;
                if (game.Status == LevelStatus.Won)
                {
                    won++;
                    Assert.AreEqual(0, game.Board.BlockCount, "won with blocks left, seed " + seed);
                }
                else
                {
                    Assert.IsTrue(game.Board.BlockCount > 0, "lost with no blocks left, seed " + seed);
                }
            }
            Assert.IsTrue(diagonalMoves > 0, "random play should slide pieces diagonally sometimes");
            Assert.IsTrue(brokenTotal > 0);
            System.Console.WriteLine("BLOCKS: won " + won + " of 60 random games, diagonal moves " + diagonalMoves);
        }
    }
}
