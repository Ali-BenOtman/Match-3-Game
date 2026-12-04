using System.Collections.Generic;
using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class IceTests
    {
        // SimpleSwapBoard: swapping (2,1) and (3,1) clears the three cells (0,1), (1,1), (2,1).
        private static Match3Game SimpleIceGame(int moves, IceSpec[] ice, params GoalSpec[] goals)
        {
            Board board = Scenarios.SimpleSwapBoard();
            LevelConfig config = Scenarios.Level(board, moves, goals);
            config.Ice.AddRange(ice);
            return new Match3Game(config, board, new ScriptedRandom(1, 2, 3, 4));
        }

        private static TurnResult PlaySimpleSwap(Match3Game game)
        {
            return game.TrySwap(new Pos(2, 1), new Pos(3, 1));
        }

        private static List<IceHitEvent> IceHits(TurnResult result)
        {
            var hits = new List<IceHitEvent>();
            foreach (BoardEvent e in result.Events)
            {
                var hit = e as IceHitEvent;
                if (hit != null) hits.Add(hit);
            }
            return hits;
        }

        [Test]
        public void TheLevelStartsWithItsIceUnderTheBoard()
        {
            Match3Game game = SimpleIceGame(5, new[] { new IceSpec(1, 1, 1), new IceSpec(4, 3, 2) }, GoalSpec.ClearIce(2));

            Assert.AreEqual(1, game.Board.GetIce(1, 1));
            Assert.AreEqual(2, game.Board.GetIce(4, 3));
            Assert.AreEqual(0, game.Board.GetIce(0, 0));
            Assert.AreEqual(2, game.Board.IceCellCount);
        }

        [Test]
        public void ClearingThePieceAboveBreaksOneHitIce()
        {
            Match3Game game = SimpleIceGame(5, new[] { new IceSpec(1, 1, 1), new IceSpec(4, 3, 1) }, GoalSpec.ClearIce(2));

            TurnResult result = PlaySimpleSwap(game);

            List<IceHitEvent> hits = IceHits(result);
            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual(new Pos(1, 1), hits[0].At);
            Assert.AreEqual(0, hits[0].HitsLeft);
            Assert.AreEqual(0, game.Board.GetIce(1, 1));
        }

        [Test]
        public void TwoHitIceSurvivesTheFirstClear()
        {
            Match3Game game = SimpleIceGame(5, new[] { new IceSpec(1, 1, 2), new IceSpec(4, 3, 1) }, GoalSpec.ClearIce(2));

            TurnResult result = PlaySimpleSwap(game);

            List<IceHitEvent> hits = IceHits(result);
            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual(1, hits[0].HitsLeft);
            Assert.AreEqual(1, game.Board.GetIce(1, 1));
            Assert.AreEqual(0, game.Goals[0].Progress, "ice that is only cracked does not count");
        }

        [Test]
        public void IceUnderCellsThatAreNotClearedIsLeftAlone()
        {
            Match3Game game = SimpleIceGame(5, new[] { new IceSpec(4, 3, 1), new IceSpec(1, 1, 1) }, GoalSpec.ClearIce(2));

            TurnResult result = PlaySimpleSwap(game);

            Assert.AreEqual(1, game.Board.GetIce(4, 3));
            foreach (IceHitEvent hit in IceHits(result)) Assert.AreNotEqual(new Pos(4, 3), hit.At);
        }

        [Test]
        public void IceStaysInItsCellWhilePiecesFallOverIt()
        {
            // The pieces above the cleared row fall; the ice under the top row does not move with them.
            Match3Game game = SimpleIceGame(5, new[] { new IceSpec(1, 3, 1), new IceSpec(1, 1, 1) }, GoalSpec.ClearIce(2));

            PlaySimpleSwap(game);

            Assert.AreEqual(1, game.Board.GetIce(1, 3));
            Assert.AreEqual(0, game.Board.GetIce(1, 2));
        }

        [Test]
        public void BreakingAllTheIceWinsAClearIceLevel()
        {
            var ice = new[] { new IceSpec(0, 1, 1), new IceSpec(1, 1, 1), new IceSpec(2, 1, 1) };
            Match3Game game = SimpleIceGame(5, ice, GoalSpec.ClearIce(3));

            TurnResult result = PlaySimpleSwap(game);

            Assert.AreEqual(LevelStatus.Won, result.Status);
            Assert.AreEqual(3, game.Goals[0].Progress);
            Assert.AreEqual(3, game.Goals[0].Target);
        }

        [Test]
        public void ScoringAloneDoesNotWinAClearIceLevel()
        {
            Match3Game game = SimpleIceGame(5, new[] { new IceSpec(4, 3, 1), new IceSpec(1, 1, 1) }, GoalSpec.ClearIce(2), GoalSpec.Score(10));

            PlaySimpleSwap(game);

            Assert.AreEqual(LevelStatus.Playing, game.Status);
            Assert.AreEqual(1, game.Goals[0].Progress);
        }

        [Test]
        public void RunningOutOfMovesWithIceLeftLosesTheLevel()
        {
            Match3Game game = SimpleIceGame(1, new[] { new IceSpec(4, 3, 1), new IceSpec(1, 1, 1) }, GoalSpec.ClearIce(2));

            TurnResult result = PlaySimpleSwap(game);

            Assert.AreEqual(LevelStatus.Lost, result.Status);
        }

        [Test]
        public void ARocketBreaksTheIceAlongItsRow()
        {
            var board = new Board(5, 5, 5);
            for (int col = 0; col < 5; col++)
                for (int row = 0; row < 5; row++)
                    board.Set(col, row, new Piece((2 * col + row) % 5));
            board.Set(2, 1, new Piece(board.Get(2, 1).Color, SpecialKind.RocketRow));
            LevelConfig config = Scenarios.Level(board, 10, GoalSpec.ClearIce(2));
            config.Ice.Add(new IceSpec(0, 2, 1));
            config.Ice.Add(new IceSpec(4, 2, 1));
            var game = new Match3Game(config, board, new ScriptedRandom(0, 1, 2, 3, 4));

            // The rocket swaps up to row 2 and fires along it.
            TurnResult result = game.TrySwap(new Pos(2, 1), new Pos(2, 2));

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(0, game.Board.GetIce(0, 2));
            Assert.AreEqual(0, game.Board.GetIce(4, 2));
            Assert.AreEqual(LevelStatus.Won, game.Status);
        }

        [Test]
        public void IceHitsComeRightAfterTheClearThatCausedThem()
        {
            Match3Game game = SimpleIceGame(5, new[] { new IceSpec(1, 1, 1), new IceSpec(4, 3, 1) }, GoalSpec.ClearIce(2));

            TurnResult result = PlaySimpleSwap(game);

            int clearAt = result.Events.FindIndex(e => e is ClearEvent);
            int hitAt = result.Events.FindIndex(e => e is IceHitEvent);
            Assert.IsTrue(clearAt >= 0 && hitAt == clearAt + 1);
        }

        [Test]
        public void CloneKeepsTheIce()
        {
            var board = new Board(3, 3, 3);
            board.SetIce(1, 2, 2);

            Board copy = board.Clone();
            board.SetIce(1, 2, 0);

            Assert.AreEqual(2, copy.GetIce(1, 2));
        }

        [Test]
        public void BadIceLayoutsAreRefused()
        {
            Board board = Scenarios.SimpleSwapBoard();

            LevelConfig outside = Scenarios.Level(board, 5, GoalSpec.Score(10));
            outside.Ice.Add(new IceSpec(9, 9, 1));
            Expect.Throws<System.ArgumentException>(() => new Match3Game(outside, Scenarios.SimpleSwapBoard(), new ScriptedRandom(1)));

            LevelConfig noHits = Scenarios.Level(board, 5, GoalSpec.Score(10));
            noHits.Ice.Add(new IceSpec(1, 1, 0));
            Expect.Throws<System.ArgumentException>(() => new Match3Game(noHits, Scenarios.SimpleSwapBoard(), new ScriptedRandom(1)));
        }

        [Test]
        public void AClearIceGoalBiggerThanTheIceIsRefused()
        {
            Board board = Scenarios.SimpleSwapBoard();
            LevelConfig config = Scenarios.Level(board, 5, GoalSpec.ClearIce(3));
            config.Ice.Add(new IceSpec(1, 1, 1));
            config.Ice.Add(new IceSpec(2, 2, 1));

            Expect.Throws<System.ArgumentException>(() => new Match3Game(config, board, new ScriptedRandom(1)));
        }

        [Test]
        public void GoalsReportTheirKind()
        {
            Goal goal = Goal.Create(GoalSpec.ClearIce(4));

            Assert.AreEqual(GoalKind.ClearIce, goal.Kind);
            Assert.AreEqual(4, goal.Target);
            Assert.AreEqual(-1, goal.Color);
        }

        // ---- many random games ----

        [Test]
        public void RandomGamesWithIceKeepTheIceBookkeepingExact()
        {
            int won = 0;
            int hitsSeen = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var layout = new XorShiftRandom(seed + 77);
                var config = Scenarios.Level(new Board(8, 8, 5), 40, GoalSpec.Score(1));
                config.Goals.Clear();
                var ice = new Dictionary<Pos, int>();
                while (ice.Count < 10)
                {
                    var cell = new Pos(layout.Next(8), layout.Next(8));
                    if (ice.ContainsKey(cell)) continue;
                    ice[cell] = 1 + layout.Next(2);
                    config.Ice.Add(new IceSpec(cell.Col, cell.Row, ice[cell]));
                }
                config.Goals.Add(GoalSpec.ClearIce(10));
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

                    foreach (IceHitEvent hit in IceHits(result))
                    {
                        hitsSeen++;
                        Assert.IsTrue(ice.ContainsKey(hit.At) && ice[hit.At] > 0, "hit on a cell without ice, seed " + seed);
                        ice[hit.At]--;
                        Assert.AreEqual(ice[hit.At], hit.HitsLeft, "hits left disagree, seed " + seed);
                        if (hit.HitsLeft == 0) broken++;
                    }

                    // The core board and the event stream agree about every cell.
                    foreach (KeyValuePair<Pos, int> pair in ice)
                        Assert.AreEqual(pair.Value, game.Board.GetIce(pair.Key), "ice mismatch, seed " + seed);
                    Assert.AreEqual(broken, game.Goals[0].Progress, "goal progress is not the broken count, seed " + seed);
                }

                if (game.Status == LevelStatus.Won)
                {
                    won++;
                    Assert.AreEqual(0, game.Board.IceCellCount, "won with ice left, seed " + seed);
                }
                else
                {
                    Assert.IsTrue(game.Board.IceCellCount > 0, "lost with no ice left, seed " + seed);
                }
            }
            Assert.IsTrue(hitsSeen > 0);
            System.Console.WriteLine("ICE: won " + won + " of 60 random games");
        }
    }
}
