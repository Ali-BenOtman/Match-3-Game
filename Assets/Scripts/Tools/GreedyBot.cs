using System;
using System.Collections.Generic;
using Match3.Core;

namespace Match3.Tools
{
    /// <summary>One swap the bot could make, and how much it likes it.</summary>
    public struct BotMove
    {
        public readonly Pos A;
        public readonly Pos B;
        public readonly int Value;

        public BotMove(Pos a, Pos b, int value)
        {
            A = a;
            B = b;
            Value = value;
        }
    }

    /// <summary>
    /// Picks the swap whose first clear is worth the most: every cleared cell counts, and cells that move an
    /// unfinished goal count extra. It does not look ahead at cascades (it cannot know what will fall in) and does
    /// not plan special pieces, so it plays worse than an attentive person. Ties are broken with the given IRandom.
    /// </summary>
    public sealed class GreedyBot
    {
        private const int CellValue = 1;
        private const int GoalColorValue = 3;
        private const int ObstacleValue = 4;

        private readonly IRandom random;

        public GreedyBot(IRandom random)
        {
            if (random == null) throw new ArgumentNullException("random");
            this.random = random;
        }

        /// <summary>False when there is no swap the game would accept. The game is not changed.</summary>
        public bool TryChooseMove(Match3Game game, out BotMove best)
        {
            var bestMoves = new List<BotMove>();
            Board board = game.Board.Clone();

            for (int col = 0; col < board.Width; col++)
            {
                for (int row = 0; row < board.Height; row++)
                {
                    Consider(game, board, new Pos(col, row), new Pos(col + 1, row), bestMoves);
                    Consider(game, board, new Pos(col, row), new Pos(col, row + 1), bestMoves);
                }
            }

            if (bestMoves.Count == 0)
            {
                best = default(BotMove);
                return false;
            }

            best = bestMoves[random.Next(bestMoves.Count)];
            return true;
        }

        // Tries one swap on the copy of the board, keeps it if it is as good as the best so far, and swaps back.
        private static void Consider(Match3Game game, Board board, Pos a, Pos b, List<BotMove> bestMoves)
        {
            if (!board.InBounds(a) || !board.InBounds(b)) return;
            if (board.Get(a).IsEmpty || board.Get(b).IsEmpty) return;

            board.Swap(a, b);
            bool special = board.Get(a).IsSpecial || board.Get(b).IsSpecial;
            if (special || MatchFinder.HasAnyMatch(board))
            {
                var move = new BotMove(a, b, Evaluate(game, board, a, b));
                if (bestMoves.Count > 0 && move.Value > bestMoves[0].Value) bestMoves.Clear();
                if (bestMoves.Count == 0 || move.Value == bestMoves[0].Value) bestMoves.Add(move);
            }
            board.Swap(a, b);
        }

        // Values the first clear of a swap already made on the board: the matches, plus everything specials would hit.
        private static int Evaluate(Match3Game game, Board board, Pos a, Pos b)
        {
            var cleared = new HashSet<Pos>();
            var blocks = new List<Pos>();
            var pending = new Queue<KeyValuePair<Pos, int>>(); // a special's cell, and a colour bomb's target

            foreach (Match match in MatchFinder.FindMatches(board))
            {
                foreach (Pos cell in match.Cells)
                {
                    if (cleared.Add(cell) && board.Get(cell).IsSpecial)
                        pending.Enqueue(new KeyValuePair<Pos, int>(cell, SpecialEffects.PickMostCommon));
                }
            }
            EnqueueSwapped(board, a, b, pending);
            EnqueueSwapped(board, b, a, pending);

            var fired = new HashSet<Pos>();
            while (pending.Count > 0)
            {
                KeyValuePair<Pos, int> next = pending.Dequeue();
                Piece piece = board.Get(next.Key);
                if (!piece.IsSpecial || !fired.Add(next.Key)) continue;

                var hit = new List<Pos>();
                SpecialEffects.CollectCells(board, next.Key, piece, next.Value, hit);
                SpecialEffects.CollectBlocks(board, next.Key, piece, blocks);
                foreach (Pos cell in hit)
                {
                    cleared.Add(cell);
                    if (board.Get(cell).IsSpecial && !fired.Contains(cell))
                        pending.Enqueue(new KeyValuePair<Pos, int>(cell, SpecialEffects.PickMostCommon));
                }
            }

            return Value(game, board, cleared, blocks);
        }

        // A special the player moves fires even without a match. A colour bomb then takes the other piece's colour.
        private static void EnqueueSwapped(Board board, Pos at, Pos other, Queue<KeyValuePair<Pos, int>> pending)
        {
            Piece piece = board.Get(at);
            if (!piece.IsSpecial) return;

            int target = SpecialEffects.PickMostCommon;
            if (piece.Special == SpecialKind.ColorBomb)
            {
                Piece partner = board.Get(other);
                target = partner.Special == SpecialKind.ColorBomb ? SpecialEffects.AllColors : partner.Color;
            }
            pending.Enqueue(new KeyValuePair<Pos, int>(at, target));
        }

        private static int Value(Match3Game game, Board board, HashSet<Pos> cleared, List<Pos> blastedBlocks)
        {
            int value = cleared.Count * CellValue;

            foreach (Goal goal in game.Goals)
            {
                if (goal.IsComplete) continue;

                if (goal.Kind == GoalKind.CollectColor)
                {
                    foreach (Pos cell in cleared)
                        if (board.Get(cell).Color == goal.Color) value += GoalColorValue;
                }
                else if (goal.Kind == GoalKind.ClearIce)
                {
                    foreach (Pos cell in cleared)
                        if (board.GetIce(cell) > 0) value += ObstacleValue;
                }
                else if (goal.Kind == GoalKind.ClearBlocks)
                {
                    value += CountBlocksHit(board, cleared, blastedBlocks) * ObstacleValue;
                }
            }
            return value;
        }

        // A block is hit by a blast over it or by a cleared cell next to it, once either way.
        private static int CountBlocksHit(Board board, HashSet<Pos> cleared, List<Pos> blasted)
        {
            var hit = new HashSet<Pos>(blasted);
            foreach (Pos cell in cleared)
            {
                AddIfBlock(board, new Pos(cell.Col + 1, cell.Row), hit);
                AddIfBlock(board, new Pos(cell.Col - 1, cell.Row), hit);
                AddIfBlock(board, new Pos(cell.Col, cell.Row + 1), hit);
                AddIfBlock(board, new Pos(cell.Col, cell.Row - 1), hit);
            }
            return hit.Count;
        }

        private static void AddIfBlock(Board board, Pos pos, HashSet<Pos> into)
        {
            if (board.IsBlock(pos.Col, pos.Row)) into.Add(pos);
        }
    }
}
