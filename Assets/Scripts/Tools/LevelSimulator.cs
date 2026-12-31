using System;
using System.Collections.Generic;
using Match3.Core;

namespace Match3.Tools
{
    /// <summary>What the bot achieved on one level over many games.</summary>
    public sealed class SimulationResult
    {
        public readonly int Games;
        public readonly int Wins;
        /// <summary>Median number of swaps in the games that were won, or 0 when none were.</summary>
        public readonly double MedianMovesToWin;

        public SimulationResult(int games, List<int> movesOfWins)
        {
            Games = games;
            Wins = movesOfWins.Count;
            MedianMovesToWin = Median(movesOfWins);
        }

        public double WinPercent
        {
            get { return Games == 0 ? 0 : 100.0 * Wins / Games; }
        }

        private static double Median(List<int> values)
        {
            if (values.Count == 0) return 0;
            var sorted = new List<int>(values);
            sorted.Sort();
            int middle = sorted.Count / 2;
            return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2.0;
        }
    }

    public static class LevelSimulator
    {
        /// <summary>
        /// Plays the level with seeds 1 to games. newGame builds a fresh game that draws from the given random.
        /// The same level and seeds always give the same result.
        /// </summary>
        public static SimulationResult Run(Func<IRandom, Match3Game> newGame, int games)
        {
            var movesOfWins = new List<int>();

            for (int seed = 1; seed <= games; seed++)
            {
                Match3Game game = newGame(new XorShiftRandom(seed));
                // The bot has its own random, so breaking a tie does not change what falls onto the board.
                var bot = new GreedyBot(new XorShiftRandom(seed));

                int moves = 0; // counted here: the win bonus sets the game's MovesLeft to 0
                BotMove move;
                while (game.Status == LevelStatus.Playing && bot.TryChooseMove(game, out move))
                {
                    if (!game.TrySwap(move.A, move.B).Accepted)
                        throw new InvalidOperationException("The bot chose a swap the game refused");
                    moves++;
                }

                if (game.Status == LevelStatus.Won) movesOfWins.Add(moves);
            }

            return new SimulationResult(games, movesOfWins);
        }
    }
}
