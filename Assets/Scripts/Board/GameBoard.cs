using System.Collections.Generic;
using UnityEngine;

// GameBoard.cs
// This manages the entire game board and all tiles
// Phase 1: editor-only usings removed, the starting board has no ready-made
// matches, and tiles can be shuffled.

public class GameBoard : MonoBehaviour
{
    //SINGLETON PATTERN SO OTHER SCRIPTS CAN ACCESS THIS
    public static GameBoard Instance;

    //SERIALIZED FIELDS - these appear in Unity Inspector so we can adjust them
    [Header("Board Settings")]
    [SerializeField] public int width = 8;  // Board is 8 tiles wide
    [SerializeField] public int height = 8; // Board is 8 tiles tall

    [Header("Tile Prefabs")]
    [SerializeField] private GameObject redTilePrefab;
    [SerializeField] private GameObject blueTilePrefab;
    [SerializeField] private GameObject greenTilePrefab;
    [SerializeField] private GameObject yellowTilePrefab;
    [SerializeField] private GameObject purpleTilePrefab;

    private const int TileTypeCount = 5;

    private Tile[,] tiles; //2D array to store all tiles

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

    void Start()
    {
        CreateBoard();
    }

    void CreateBoard()
    {
        tiles = new Tile[width, height];

        // x is the outer loop, so (x-1, y) and (x, y-1) already exist when
        // (x, y) is created. CreateTile relies on that to avoid starting matches.
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                CreateTile(x, y);
            }
        }
    }

    void CreateTile(int x, int y)
    {
        TileType type = GetSafeTileType(x, y);
        GameObject prefabToUse = GetPrefabForType(type);

        GameObject tileObject = Instantiate(prefabToUse, transform);
        Tile tile = tileObject.GetComponent<Tile>();

        tile.Initialize(y, x, type);
        tiles[x, y] = tile;
        tileObject.name = "Tile( " + x + ", " + y + ")";
    }

    // Picks a random type that does not complete a 3-in-a-row with the two
    // tiles to the left or the two tiles below.
    TileType GetSafeTileType(int x, int y)
    {
        List<TileType> valid = new List<TileType>();

        for (int i = 0; i < TileTypeCount; i++)
        {
            TileType candidate = (TileType)i;

            bool horizontal = x >= 2
                && tiles[x - 1, y] != null && tiles[x - 2, y] != null
                && tiles[x - 1, y].tileType == candidate
                && tiles[x - 2, y].tileType == candidate;

            bool vertical = y >= 2
                && tiles[x, y - 1] != null && tiles[x, y - 2] != null
                && tiles[x, y - 1].tileType == candidate
                && tiles[x, y - 2].tileType == candidate;

            if (!horizontal && !vertical)
            {
                valid.Add(candidate);
            }
        }

        return valid[Random.Range(0, valid.Count)];
    }

    TileType GetRandomTileType()
    {
        return (TileType)Random.Range(0, TileTypeCount);
    }

    GameObject GetPrefabForType(TileType type)
    {
        switch (type)
        {
            case TileType.Red:
                return redTilePrefab;
            case TileType.Green:
                return greenTilePrefab;
            case TileType.Blue:
                return blueTilePrefab;
            case TileType.Purple:
                return purpleTilePrefab;
            case TileType.Yellow:
                return yellowTilePrefab;
            default:
                return redTilePrefab;
        }
    }

    // Swaps two tiles in the grid and on screen. Calling it again with the
    // same two tiles swaps them back.
    public void SwapTiles(Tile tile1, Tile tile2)
    {
        int tile1X = tile1.col;
        int tile1Y = tile1.row;
        int tile2X = tile2.col;
        int tile2Y = tile2.row;

        tiles[tile1X, tile1Y] = tile2;
        tiles[tile2X, tile2Y] = tile1;

        tile1.row = tile2Y;
        tile1.col = tile2X;
        tile2.row = tile1Y;
        tile2.col = tile1X;

        tile1.transform.position = new Vector3(tile1.col, tile1.row, 0);
        tile2.transform.position = new Vector3(tile2.col, tile2.row, 0);
    }

    public Tile GetTileAt(int col, int row)
    {
        if (tiles != null && col >= 0 && col < width && row >= 0 && row < height)
        {
            return tiles[col, row];
        }
        return null;
    }

    public void RemoveTile(Tile tile)
    {
        if (tile == null || tiles == null) return;

        // Only clear the cell if it still holds this tile
        if (tiles[tile.col, tile.row] == tile)
        {
            tiles[tile.col, tile.row] = null;
        }
        Destroy(tile.gameObject);
    }

    public void MoveTile(Tile tile, int newCol, int newRow)
    {
        tiles[tile.col, tile.row] = null;

        tile.col = newCol;
        tile.row = newRow;

        tiles[newCol, newRow] = tile;
        tile.transform.position = new Vector3(newCol, newRow, 0);
    }

    public void SpawnTileAt(int col, int row)
    {
        TileType type = GetRandomTileType();
        GameObject prefabToUse = GetPrefabForType(type);

        GameObject tileObject = Instantiate(prefabToUse, transform);
        Tile tile = tileObject.GetComponent<Tile>();

        tile.Initialize(row, col, type);
        tiles[col, row] = tile;
        tileObject.name = "Tile (" + col + ", " + row + ")";
    }

    // Randomly rearranges the existing tiles. Only call this on a full board.
    // Tiles are moved, not recoloured, so each tile keeps its own sprite.
    public void ShuffleTiles()
    {
        List<Tile> all = new List<Tile>();
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (tiles[x, y] != null) all.Add(tiles[x, y]);
            }
        }

        if (all.Count != width * height) return;

        for (int i = all.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Tile temp = all[i];
            all[i] = all[j];
            all[j] = temp;
        }

        int index = 0;
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Tile tile = all[index++];
                tiles[x, y] = tile;
                tile.col = x;
                tile.row = y;
                tile.transform.position = new Vector3(x, y, 0);
            }
        }
    }

    public void RegenerateBoard()
    {
        StopAllCoroutines();

        if (tiles != null)
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (tiles[x, y] != null)
                    {
                        Destroy(tiles[x, y].gameObject);
                        tiles[x, y] = null;
                    }
                }
            }
        }

        CreateBoard();
    }
}
