using System;
using System.Collections.Generic;

namespace Match3.Core
{
    public enum LevelStatus
    {
        Playing,
        Won,
        Lost
    }

    /// <summary>The outcome of one swap attempt.</summary>
    public sealed class TurnResult
    {
        /// <summary>False when the swap was refused. A refused swap costs no move and leaves the board unchanged.</summary>
        public readonly bool Accepted;
        /// <summary>What happened, in order, for the view to animate.</summary>
        public readonly List<BoardEvent> Events;
        public readonly LevelStatus Status;
        /// <summary>Points earned this turn, bonus for leftover moves included.</summary>
        public readonly int PointsGained;

        public TurnResult(bool accepted, List<BoardEvent> events, LevelStatus status, int pointsGained)
        {
            Accepted = accepted;
            Events = events;
            Status = status;
            PointsGained = pointsGained;
        }
    }

    /// <summary>
    /// One play of one level. Rules, in order:
    /// a swap must be adjacent and make a match (else it is refused and costs nothing);
    /// an accepted swap costs a move; matches clear, pieces fall, new ones spawn, and chain reactions repeat;
    /// only when the board has settled are the goals checked: all complete = Won, no moves left = Lost.
    /// A win with moves left turns each leftover move into a special piece that fires; stars are counted after that.
    /// </summary>
    public sealed class Match3Game
    {
        private const int MaxCascadeSteps = 1000;
        private const int MaxLeftoverFirings = 100;

        private readonly LevelConfig config;
        private readonly IRandom random;
        private readonly List<Goal> goals = new List<Goal>();

        public Board Board { get; private set; }
        public int MovesLeft { get; private set; }
        public int Score { get; private set; }
        public LevelStatus Status { get; private set; }
        /// <summary>0 until the level is won, then 1 to 3.</summary>
        public int Stars { get; private set; }

        public IList<Goal> Goals
        {
            get { return goals.AsReadOnly(); }
        }

        /// <summary>Starts a level with a randomly generated board.</summary>
        public Match3Game(LevelConfig config, IRandom random)
            : this(config, CreateBoard(config, random), random)
        {
        }

        /// <summary>Starts a level from a given board (for hand-made layouts and tests). The board must have no ready-made match.</summary>
        public Match3Game(LevelConfig config, Board board, IRandom random)
        {
            if (config == null) throw new ArgumentNullException("config");
            if (board == null) throw new ArgumentNullException("board");
            if (random == null) throw new ArgumentNullException("random");
            if (config.Moves < 1) throw new ArgumentException("A level needs at least 1 move");
            if (config.Goals == null || config.Goals.Count == 0) throw new ArgumentException("A level needs at least 1 goal");
            if (board.Width != config.Width || board.Height != config.Height || board.ColorCount != config.ColorCount)
                throw new ArgumentException("The board size and colour count must match the level config");
            if (MatchFinder.HasAnyMatch(board)) throw new ArgumentException("The starting board must not contain a match");

            this.config = config;
            this.random = random;
            Board = board;
            MovesLeft = config.Moves;
            Status = LevelStatus.Playing;
            foreach (GoalSpec spec in config.Goals) goals.Add(Goal.Create(spec));

            PlaceBlocks(board, config);
            foreach (IceSpec ice in config.Ice)
            {
                if (!board.InBounds(ice.Col, ice.Row)) throw new ArgumentException("Ice at " + ice.Col + "," + ice.Row + " is outside the board");
                if (ice.Hits < 1) throw new ArgumentException("Ice needs at least 1 hit");
                if (board.IsBlock(ice.Col, ice.Row)) throw new ArgumentException("A cell cannot hold both ice and a block (" + ice.Col + "," + ice.Row + ")");
                board.SetIce(ice.Col, ice.Row, ice.Hits);
            }
            foreach (Goal goal in goals)
            {
                if (goal.Kind == GoalKind.ClearIce && goal.Target > board.IceCellCount)
                    throw new ArgumentException("A clear-ice goal needs at least as many ice cells as its amount");
                if (goal.Kind == GoalKind.ClearBlocks && goal.Target > board.BlockCount)
                    throw new ArgumentException("A clear-blocks goal needs at least as many blocks as its amount");
            }
        }

        // Puts the level's blocks on the board (they empty their cell) and refuses layouts that would leave a permanent hole.
        private static void PlaceBlocks(Board board, LevelConfig config)
        {
            foreach (BlockSpec block in config.Blocks)
            {
                if (!board.InBounds(block.Col, block.Row)) throw new ArgumentException("Block at " + block.Col + "," + block.Row + " is outside the board");
                if (block.Hits < 1) throw new ArgumentException("A block needs at least 1 hit");
                board.SetBlock(block.Col, block.Row, block.Hits);
            }

            Pos? hole = Gravity.FindUnfillableCell(board);
            if (hole.HasValue)
                throw new ArgumentException("Cell " + hole.Value.Col + "," + hole.Value.Row + " could never be filled with this block layout");
        }

        private static Board CreateBoard(LevelConfig config, IRandom random)
        {
            if (config == null) throw new ArgumentNullException("config");
            if (random == null) throw new ArgumentNullException("random");
            var board = new Board(config.Width, config.Height, config.ColorCount);
            PlaceBlocks(board, config);
            BoardGenerator.Fill(board, random);
            return board;
        }

        public TurnResult TrySwap(Pos a, Pos b)
        {
            var events = new List<BoardEvent>();

            if (Status != LevelStatus.Playing) return Refused(events);
            if (!Board.InBounds(a) || !Board.InBounds(b)) return Refused(events);
            if (!a.IsAdjacentTo(b)) return Refused(events);
            if (Board.Get(a).IsEmpty || Board.Get(b).IsEmpty) return Refused(events);

            Board.Swap(a, b);
            bool swapsASpecial = Board.Get(a).IsSpecial || Board.Get(b).IsSpecial;
            if (!swapsASpecial && !MatchFinder.HasAnyMatch(Board))
            {
                Board.Swap(a, b);
                events.Add(new InvalidSwapEvent(a, b));
                return Refused(events);
            }

            events.Add(new SwapEvent(a, b));
            MovesLeft--;
            int scoreBefore = Score;

            ResolveCascades(events, SwapActivations(a, b), a, b);
            UpdateStatus(events);

            if (Status == LevelStatus.Playing && !MoveFinder.HasPossibleMove(Board))
                Shuffler.Shuffle(Board, random, events);

            return new TurnResult(true, events, Status, Score - scoreBefore);
        }

        private TurnResult Refused(List<BoardEvent> events)
        {
            return new TurnResult(false, events, Status, 0);
        }

        private struct Activation
        {
            public readonly Pos At;
            /// <summary>For a colour bomb: the colour to clear, or one of the <see cref="SpecialEffects"/> markers.</summary>
            public readonly int TargetColor;

            public Activation(Pos at, int targetColor)
            {
                At = at;
                TargetColor = targetColor;
            }
        }

        /// <summary>Specials the player swapped fire even without a match. Called after the swap, so a and b hold the swapped pieces.</summary>
        private List<Activation> SwapActivations(Pos a, Pos b)
        {
            var result = new List<Activation>();
            Piece pa = Board.Get(a);
            Piece pb = Board.Get(b);
            bool bothColorBombs = pa.Special == SpecialKind.ColorBomb && pb.Special == SpecialKind.ColorBomb;

            if (pa.IsSpecial) result.Add(new Activation(a, TargetFor(pa, pb, bothColorBombs)));
            if (pb.IsSpecial) result.Add(new Activation(b, TargetFor(pb, pa, bothColorBombs)));
            return result;
        }

        private static int TargetFor(Piece special, Piece other, bool bothColorBombs)
        {
            if (special.Special != SpecialKind.ColorBomb) return SpecialEffects.PickMostCommon;
            return bothColorBombs ? SpecialEffects.AllColors : other.Color;
        }

        private void ResolveCascades(List<BoardEvent> events, List<Activation> swapActivations, Pos swapA, Pos swapB)
        {
            for (int level = 0; level < MaxCascadeSteps; level++)
            {
                List<Match> matches = MatchFinder.FindMatches(Board);
                bool hasSwapActivations = level == 0 && swapActivations.Count > 0;
                if (matches.Count == 0 && !hasSwapActivations) return;

                var cells = new List<Pos>();
                var inClear = new HashSet<Pos>();
                var pending = new Queue<Activation>();

                foreach (Match match in matches)
                {
                    foreach (Pos cell in match.Cells)
                    {
                        if (inClear.Add(cell)) cells.Add(cell);
                        if (Board.Get(cell).IsSpecial) pending.Enqueue(new Activation(cell, SpecialEffects.PickMostCommon));
                    }
                }
                if (hasSwapActivations)
                    foreach (Activation activation in swapActivations) pending.Enqueue(activation);

                // Fire specials. A special caught in another's blast fires too (chain reaction).
                var blastBlocks = new List<Pos>();
                var fired = new HashSet<Pos>();
                while (pending.Count > 0)
                {
                    Activation activation = pending.Dequeue();
                    Piece special = Board.Get(activation.At);
                    if (!special.IsSpecial || !fired.Add(activation.At)) continue;

                    var hit = new List<Pos>();
                    SpecialEffects.CollectCells(Board, activation.At, special, activation.TargetColor, hit);
                    SpecialEffects.CollectBlocks(Board, activation.At, special, blastBlocks);
                    events.Add(new ActivationEvent(activation.At, special, hit));

                    foreach (Pos cell in hit)
                    {
                        if (inClear.Add(cell)) cells.Add(cell);
                        if (Board.Get(cell).IsSpecial && !fired.Contains(cell))
                            pending.Enqueue(new Activation(cell, SpecialEffects.PickMostCommon));
                    }
                }

                var pieces = new List<Piece>();
                foreach (Pos cell in cells) pieces.Add(Board.Get(cell));

                int points = config.Rules.PointsForClear(cells.Count, level);
                Score += points;
                foreach (Goal goal in goals) goal.OnPointsAwarded(points);
                foreach (Piece piece in pieces)
                    foreach (Goal goal in goals) goal.OnPieceCleared(piece);

                foreach (Pos cell in cells) Board.Set(cell, Piece.Empty);
                events.Add(new ClearEvent(cells, pieces, level, points));

                // Ice under a cleared cell takes a hit. It stays in its cell while the pieces above it fall.
                foreach (Pos cell in cells)
                {
                    int hits = Board.GetIce(cell);
                    if (hits <= 0) continue;

                    Board.SetIce(cell.Col, cell.Row, hits - 1);
                    events.Add(new IceHitEvent(cell, hits - 1));
                    if (hits - 1 == 0)
                        foreach (Goal goal in goals) goal.OnIceBroken();
                }

                // A block takes one hit per step if a special blasted over it or a cleared cell touches it.
                HitBlocks(cells, blastBlocks, events);

                // A match of 4 or more, or an L or T, leaves a special piece behind.
                foreach (Match match in matches)
                {
                    SpecialKind kind = match.SpecialCreated;
                    if (kind == SpecialKind.None) continue;

                    Pos at = PickSpecialCell(match, level == 0 ? swapA : (Pos?)null, level == 0 ? swapB : (Pos?)null);
                    var created = new Piece(match.Color, kind);
                    Board.Set(at, created);
                    events.Add(new SpecialSpawnEvent(at, created));
                }

                Gravity.Settle(Board, random, events, config.RefillAvoidMatchPercent);
            }

            throw new InvalidOperationException("Cascade did not settle after " + MaxCascadeSteps + " steps");
        }

        private static readonly Pos[] Neighbours = { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) };

        private void HitBlocks(List<Pos> clearedCells, List<Pos> blastBlocks, List<BoardEvent> events)
        {
            var toHit = new List<Pos>();
            var seen = new HashSet<Pos>();

            foreach (Pos block in blastBlocks)
                if (Board.IsBlock(block.Col, block.Row) && seen.Add(block)) toHit.Add(block);

            foreach (Pos cell in clearedCells)
            {
                foreach (Pos step in Neighbours)
                {
                    var next = new Pos(cell.Col + step.Col, cell.Row + step.Row);
                    if (Board.IsBlock(next.Col, next.Row) && seen.Add(next)) toHit.Add(next);
                }
            }

            foreach (Pos block in toHit)
            {
                int hitsLeft = Board.GetBlock(block) - 1;
                Board.SetBlock(block.Col, block.Row, hitsLeft);
                events.Add(new BlockHitEvent(block, hitsLeft));
                if (hitsLeft == 0)
                    foreach (Goal goal in goals) goal.OnBlockBroken();
            }
        }

        /// <summary>
        /// Where a new special piece appears: on the piece the player just moved if it is part of the match,
        /// else where the two runs of an L or T cross, else in the middle of the line.
        /// </summary>
        private static Pos PickSpecialCell(Match match, Pos? swapA, Pos? swapB)
        {
            if (swapB.HasValue && match.Cells.Contains(swapB.Value)) return swapB.Value;
            if (swapA.HasValue && match.Cells.Contains(swapA.Value)) return swapA.Value;

            if (match.Shape != MatchShape.Line)
            {
                foreach (Pos cell in match.Cells)
                {
                    bool horizontalNeighbour = match.Cells.Contains(new Pos(cell.Col - 1, cell.Row)) || match.Cells.Contains(new Pos(cell.Col + 1, cell.Row));
                    bool verticalNeighbour = match.Cells.Contains(new Pos(cell.Col, cell.Row - 1)) || match.Cells.Contains(new Pos(cell.Col, cell.Row + 1));
                    if (horizontalNeighbour && verticalNeighbour) return cell;
                }
            }

            return match.Cells[match.Cells.Count / 2];
        }

        private void UpdateStatus(List<BoardEvent> events)
        {
            bool allComplete = true;
            foreach (Goal goal in goals)
                if (!goal.IsComplete) allComplete = false;

            if (allComplete)
            {
                Status = LevelStatus.Won;
                if (MovesLeft > 0) CashInLeftoverMoves(events);
                Stars = CountStars();
            }
            else if (MovesLeft == 0)
            {
                Status = LevelStatus.Lost;
            }
        }

        /// <summary>
        /// Each leftover move turns a random plain piece into a rocket or bomb. Then every special on the board
        /// fires, one after another, with the usual clears, chains and points. Stars are counted after this.
        /// </summary>
        private void CashInLeftoverMoves(List<BoardEvent> events)
        {
            int moves = MovesLeft;
            MovesLeft = 0;
            events.Add(new BonusEvent(moves));

            var candidates = new List<Pos>();
            for (int col = 0; col < Board.Width; col++)
                for (int row = 0; row < Board.Height; row++)
                    if (Board.Get(col, row).CanMatch && !Board.Get(col, row).IsSpecial) candidates.Add(new Pos(col, row));

            int count = Math.Min(moves, candidates.Count);
            for (int i = 0; i < count; i++)
            {
                int index = random.Next(candidates.Count);
                Pos at = candidates[index];
                candidates.RemoveAt(index);

                var piece = new Piece(Board.Get(at).Color, LeftoverSpecial(random.Next(3)));
                Board.Set(at, piece);
                events.Add(new PieceChangedEvent(at, piece));
            }

            for (int guard = 0; guard < MaxLeftoverFirings; guard++)
            {
                Pos at;
                if (!TryFindSpecial(out at)) break;

                var fire = new List<Activation> { new Activation(at, SpecialEffects.PickMostCommon) };
                ResolveCascades(events, fire, new Pos(-1, -1), new Pos(-1, -1));
            }
        }

        private static SpecialKind LeftoverSpecial(int roll)
        {
            if (roll == 0) return SpecialKind.RocketRow;
            if (roll == 1) return SpecialKind.RocketColumn;
            return SpecialKind.Bomb;
        }

        private bool TryFindSpecial(out Pos found)
        {
            for (int col = 0; col < Board.Width; col++)
            {
                for (int row = 0; row < Board.Height; row++)
                {
                    if (Board.Get(col, row).IsSpecial)
                    {
                        found = new Pos(col, row);
                        return true;
                    }
                }
            }
            found = new Pos(-1, -1);
            return false;
        }

        private int CountStars()
        {
            int stars = 1; // a win is always worth at least one star
            if (Score >= config.TwoStarScore) stars = 2;
            if (Score >= config.ThreeStarScore) stars = 3;
            return stars;
        }
    }
}
