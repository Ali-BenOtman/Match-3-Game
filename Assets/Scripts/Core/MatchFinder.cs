using System.Collections.Generic;

namespace Match3.Core
{
    /// <summary>Finds runs of three or more same-coloured pieces and groups connected runs into matches.</summary>
    public static class MatchFinder
    {
        private sealed class Run
        {
            public readonly bool Horizontal;
            public readonly List<Pos> Cells = new List<Pos>();

            public Run(bool horizontal)
            {
                Horizontal = horizontal;
            }
        }

        public static List<Match> FindMatches(Board board)
        {
            List<Run> runs = FindRuns(board);
            var result = new List<Match>();
            if (runs.Count == 0) return result;

            // Union runs that share a cell (a horizontal and a vertical run crossing).
            int[] parent = new int[runs.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;

            var owner = new Dictionary<Pos, int>();
            for (int i = 0; i < runs.Count; i++)
            {
                foreach (Pos cell in runs[i].Cells)
                {
                    int other;
                    if (owner.TryGetValue(cell, out other))
                        Union(parent, i, other);
                    else
                        owner[cell] = i;
                }
            }

            var rootOrder = new List<int>();
            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < runs.Count; i++)
            {
                int root = Find(parent, i);
                List<int> members;
                if (!groups.TryGetValue(root, out members))
                {
                    members = new List<int>();
                    groups[root] = members;
                    rootOrder.Add(root);
                }
                members.Add(i);
            }

            foreach (int root in rootOrder)
            {
                List<int> members = groups[root];
                var cells = new List<Pos>();
                var seen = new HashSet<Pos>();
                int longest = 0;
                bool longestHorizontal = true;
                foreach (int runIndex in members)
                {
                    Run run = runs[runIndex];
                    if (run.Cells.Count > longest)
                    {
                        longest = run.Cells.Count;
                        longestHorizontal = run.Horizontal;
                    }
                    foreach (Pos cell in run.Cells)
                        if (seen.Add(cell)) cells.Add(cell);
                }

                int color = board.Get(cells[0]).Color;
                MatchShape shape = Classify(runs, members);
                result.Add(new Match(color, cells, shape, longest, longestHorizontal));
            }

            return result;
        }

        /// <summary>True when the piece at this cell is part of a run of three or more.</summary>
        public static bool HasMatchAt(Board board, int col, int row)
        {
            Piece piece = board.Get(col, row);
            if (!piece.CanMatch) return false;

            int horizontal = 1 + CountSame(board, col, row, -1, 0, piece.Color) + CountSame(board, col, row, 1, 0, piece.Color);
            if (horizontal >= 3) return true;

            int vertical = 1 + CountSame(board, col, row, 0, -1, piece.Color) + CountSame(board, col, row, 0, 1, piece.Color);
            return vertical >= 3;
        }

        public static bool HasAnyMatch(Board board)
        {
            for (int col = 0; col < board.Width; col++)
                for (int row = 0; row < board.Height; row++)
                    if (HasMatchAt(board, col, row)) return true;
            return false;
        }

        private static int CountSame(Board board, int col, int row, int dCol, int dRow, int color)
        {
            int count = 0;
            int c = col + dCol;
            int r = row + dRow;
            while (board.Get(c, r).CanMatch && board.Get(c, r).Color == color)
            {
                count++;
                c += dCol;
                r += dRow;
            }
            return count;
        }

        private static List<Run> FindRuns(Board board)
        {
            var runs = new List<Run>();

            for (int row = 0; row < board.Height; row++)
            {
                int col = 0;
                while (col < board.Width)
                {
                    Piece piece = board.Get(col, row);
                    if (!piece.CanMatch)
                    {
                        col++;
                        continue;
                    }

                    int end = col;
                    while (end + 1 < board.Width && board.Get(end + 1, row).CanMatch && board.Get(end + 1, row).Color == piece.Color) end++;

                    if (end - col + 1 >= 3)
                    {
                        var run = new Run(true);
                        for (int c = col; c <= end; c++) run.Cells.Add(new Pos(c, row));
                        runs.Add(run);
                    }
                    col = end + 1;
                }
            }

            for (int col = 0; col < board.Width; col++)
            {
                int row = 0;
                while (row < board.Height)
                {
                    Piece piece = board.Get(col, row);
                    if (!piece.CanMatch)
                    {
                        row++;
                        continue;
                    }

                    int end = row;
                    while (end + 1 < board.Height && board.Get(col, end + 1).CanMatch && board.Get(col, end + 1).Color == piece.Color) end++;

                    if (end - row + 1 >= 3)
                    {
                        var run = new Run(false);
                        for (int r = row; r <= end; r++) run.Cells.Add(new Pos(col, r));
                        runs.Add(run);
                    }
                    row = end + 1;
                }
            }

            return runs;
        }

        private static MatchShape Classify(List<Run> runs, List<int> members)
        {
            if (members.Count == 1) return MatchShape.Line;

            foreach (int hIndex in members)
            {
                Run h = runs[hIndex];
                if (!h.Horizontal) continue;

                foreach (int vIndex in members)
                {
                    Run v = runs[vIndex];
                    if (v.Horizontal) continue;

                    foreach (Pos shared in h.Cells)
                    {
                        if (!v.Cells.Contains(shared)) continue;

                        bool endOfH = shared == h.Cells[0] || shared == h.Cells[h.Cells.Count - 1];
                        bool endOfV = shared == v.Cells[0] || shared == v.Cells[v.Cells.Count - 1];
                        return endOfH && endOfV ? MatchShape.L : MatchShape.T;
                    }
                }
            }

            return MatchShape.T;
        }

        private static int Find(int[] parent, int index)
        {
            while (parent[index] != index)
            {
                parent[index] = parent[parent[index]];
                index = parent[index];
            }
            return index;
        }

        private static void Union(int[] parent, int a, int b)
        {
            int rootA = Find(parent, a);
            int rootB = Find(parent, b);
            if (rootA != rootB) parent[rootB] = rootA;
        }
    }
}
