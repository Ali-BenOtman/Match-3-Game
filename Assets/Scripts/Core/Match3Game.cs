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
    /// A win with moves left adds a bonus per leftover move. Stars are counted after the bonus.
    /// </summary>
    public sealed class Match3Game
    {
        private const int MaxCascadeSteps = 1000;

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
        }

        private static Board CreateBoard(LevelConfig config, IRandom random)
        {
            if (config == null) throw new ArgumentNullException("config");
            if (random == null) throw new ArgumentNullException("random");
            var board = new Board(config.Width, config.Height, config.ColorCount);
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
                var fired = new HashSet<Pos>();
                while (pending.Count > 0)
                {
                    Activation activation = pending.Dequeue();
                    Piece special = Board.Get(activation.At);
                    if (!special.IsSpecial || !fired.Add(activation.At)) continue;

                    var hit = new List<Pos>();
                    SpecialEffects.CollectCells(Board, activation.At, special, activation.TargetColor, hit);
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

                Gravity.Collapse(Board, events);
                Gravity.Refill(Board, random, events, config.RefillAvoidMatchPercent);
            }

            throw new InvalidOperationException("Cascade did not settle after " + MaxCascadeSteps + " steps");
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
                if (MovesLeft > 0)
                {
                    int bonus = MovesLeft * config.Rules.BonusPerLeftoverMove;
                    Score += bonus;
                    events.Add(new BonusEvent(MovesLeft, bonus));
                }
                Stars = CountStars();
            }
            else if (MovesLeft == 0)
            {
                Status = LevelStatus.Lost;
            }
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
