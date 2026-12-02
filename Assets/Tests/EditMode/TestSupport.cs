using System;
using System.Collections.Generic;
using System.Text;
using Match3.Core;

namespace Match3.Tests
{
    /// <summary>Helpers that make boards readable in tests.</summary>
    public static class TestBoard
    {
        /// <summary>
        /// Builds a board from text rows written TOP to BOTTOM. 'A' is colour 0, 'B' is 1, and so on. '.' is an empty cell.
        /// </summary>
        public static Board FromRows(int colorCount, params string[] rows)
        {
            int height = rows.Length;
            int width = rows[0].Length;
            var board = new Board(width, height, colorCount);
            for (int i = 0; i < height; i++)
            {
                int row = height - 1 - i;
                for (int col = 0; col < width; col++)
                {
                    char c = rows[i][col];
                    board.Set(col, row, c == '.' ? Piece.Empty : new Piece(c - 'A'));
                }
            }
            return board;
        }

        /// <summary>Writes a board back as text, top row first, rows separated by '|'.</summary>
        public static string Dump(Board board)
        {
            var sb = new StringBuilder();
            for (int row = board.Height - 1; row >= 0; row--)
            {
                for (int col = 0; col < board.Width; col++)
                {
                    Piece p = board.Get(col, row);
                    sb.Append(p.IsEmpty ? '.' : (char)('A' + p.Color));
                }
                if (row > 0) sb.Append('|');
            }
            return sb.ToString();
        }

        public static T FirstOf<T>(IEnumerable<BoardEvent> events) where T : BoardEvent
        {
            foreach (BoardEvent e in events)
            {
                T match = e as T;
                if (match != null) return match;
            }
            return null;
        }

        public static int CountOf<T>(IEnumerable<BoardEvent> events) where T : BoardEvent
        {
            int count = 0;
            foreach (BoardEvent e in events)
                if (e is T) count++;
            return count;
        }
    }

    public static class Expect
    {
        public static void Throws<T>(Action action) where T : Exception
        {
            try
            {
                action();
            }
            catch (T)
            {
                return;
            }
            NUnit.Framework.Assert.Fail("Expected " + typeof(T).Name + " but nothing was thrown");
        }
    }

    /// <summary>Boards and levels used by several tests.</summary>
    public static class Scenarios
    {
        /// <summary>Swapping (2,1) and (3,1) makes A A A on the second row from the bottom.</summary>
        public static Board SimpleSwapBoard()
        {
            return TestBoard.FromRows(5, "CDECD", "DECDE", "AABAC", "BCDEB");
        }

        /// <summary>
        /// Swapping (0,2) and (1,2) makes a vertical A A A in column 0. The C above it then falls to the bottom
        /// and makes C C C along the bottom row: one chain reaction.
        /// </summary>
        public static Board CascadeBoard()
        {
            return TestBoard.FromRows(5, "CDEDE", "BADBD", "AEBEC", "ACCDB");
        }

        public static LevelConfig Level(Board board, int moves, params GoalSpec[] goals)
        {
            var config = new LevelConfig
            {
                Width = board.Width,
                Height = board.Height,
                ColorCount = board.ColorCount,
                Moves = moves,
                TwoStarScore = 200,
                ThreeStarScore = 300
            };
            foreach (GoalSpec goal in goals) config.Goals.Add(goal);
            return config;
        }
    }

    /// <summary>A random source that returns a fixed list of numbers in a loop, so tests know exactly what spawns.</summary>
    public sealed class ScriptedRandom : IRandom
    {
        private readonly int[] values;
        private int index;

        public ScriptedRandom(params int[] values)
        {
            this.values = values;
        }

        public int Next(int maxExclusive)
        {
            int value = values[index % values.Length] % maxExclusive;
            index++;
            return value;
        }
    }
}
