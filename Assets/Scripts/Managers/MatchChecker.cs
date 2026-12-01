using System.Collections.Generic;
using UnityEngine;

public class MatchChecker : MonoBehaviour
{
    public static MatchChecker Instance;

    private GameBoard gameBoard;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        gameBoard = GameBoard.Instance;
    }

    // Finds every tile that is part of a horizontal or vertical run of 3+
    public List<Tile> FindAllMatches()
    {
        HashSet<Tile> matched = new HashSet<Tile>();

        AddHorizontalMatches(matched);
        AddVerticalMatches(matched);

        return new List<Tile>(matched);
    }

    void AddHorizontalMatches(HashSet<Tile> matched)
    {
        for (int row = 0; row < gameBoard.height; row++)
        {
            for (int col = 0; col < gameBoard.width - 2; col++)
            {
                Tile t1 = gameBoard.GetTileAt(col, row);
                Tile t2 = gameBoard.GetTileAt(col + 1, row);
                Tile t3 = gameBoard.GetTileAt(col + 2, row);

                if (t1 != null && t2 != null && t3 != null
                    && t1.tileType == t2.tileType && t2.tileType == t3.tileType)
                {
                    matched.Add(t1);
                    matched.Add(t2);
                    matched.Add(t3);
                }
            }
        }
    }

    void AddVerticalMatches(HashSet<Tile> matched)
    {
        for (int col = 0; col < gameBoard.width; col++)
        {
            for (int row = 0; row < gameBoard.height - 2; row++)
            {
                Tile t1 = gameBoard.GetTileAt(col, row);
                Tile t2 = gameBoard.GetTileAt(col, row + 1);
                Tile t3 = gameBoard.GetTileAt(col, row + 2);

                if (t1 != null && t2 != null && t3 != null
                    && t1.tileType == t2.tileType && t2.tileType == t3.tileType)
                {
                    matched.Add(t1);
                    matched.Add(t2);
                    matched.Add(t3);
                }
            }
        }
    }

    // True if at least one swap of two neighbouring tiles would create a match.
    // Works on a snapshot of tile types, so no tiles are moved.
    public bool HasPossibleMove()
    {
        int w = gameBoard.width;
        int h = gameBoard.height;
        int[,] grid = new int[w, h];

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                Tile t = gameBoard.GetTileAt(x, y);
                grid[x, y] = t == null ? -1 : (int)t.tileType;
            }
        }

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                if (x + 1 < w && SwapMakesMatch(grid, x, y, x + 1, y)) return true;
                if (y + 1 < h && SwapMakesMatch(grid, x, y, x, y + 1)) return true;
            }
        }

        return false;
    }

    bool SwapMakesMatch(int[,] grid, int x1, int y1, int x2, int y2)
    {
        int a = grid[x1, y1];
        int b = grid[x2, y2];
        if (a < 0 || b < 0 || a == b) return false;

        grid[x1, y1] = b;
        grid[x2, y2] = a;

        bool match = HasMatchAt(grid, x1, y1) || HasMatchAt(grid, x2, y2);

        grid[x1, y1] = a;
        grid[x2, y2] = b;

        return match;
    }

    bool HasMatchAt(int[,] grid, int x, int y)
    {
        int type = grid[x, y];
        if (type < 0) return false;

        int w = grid.GetLength(0);
        int h = grid.GetLength(1);

        int count = 1;
        for (int i = x - 1; i >= 0 && grid[i, y] == type; i--) count++;
        for (int i = x + 1; i < w && grid[i, y] == type; i++) count++;
        if (count >= 3) return true;

        count = 1;
        for (int j = y - 1; j >= 0 && grid[x, j] == type; j--) count++;
        for (int j = y + 1; j < h && grid[x, j] == type; j++) count++;
        return count >= 3;
    }
}
