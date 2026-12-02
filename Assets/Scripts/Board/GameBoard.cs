using System.Collections;
using System.Collections.Generic;
using Match3.Core;
using PrimeTween;
using UnityEngine;

// GameBoard.cs
// The board VIEW. The rules live in Match3.Core (Match3Game). This class creates the tile
// objects, sends the player's swaps to the core, and plays the events the core returns
// as animation (swap, bounce back, clear, fall, spawn, shuffle).
public class GameBoard : MonoBehaviour
{
    // Singleton so the input and UI scripts can reach the board
    public static GameBoard Instance;

    [Header("Board Settings")]
    [SerializeField] public int width = 8;
    [SerializeField] public int height = 8;

    [Header("Tile Prefabs")]
    [SerializeField] private GameObject redTilePrefab;
    [SerializeField] private GameObject blueTilePrefab;
    [SerializeField] private GameObject greenTilePrefab;
    [SerializeField] private GameObject yellowTilePrefab;
    [SerializeField] private GameObject purpleTilePrefab;

    [Header("Animation (seconds)")]
    [SerializeField] private float swapDuration = 0.15f;
    [SerializeField] private float bounceDuration = 0.08f;
    [SerializeField] private float clearDuration = 0.15f;
    [SerializeField] private float fallBaseDuration = 0.12f;
    [SerializeField] private float fallPerTileDuration = 0.06f;
    [SerializeField] private float shuffleDuration = 0.4f;
    [SerializeField] private float bonusPause = 0.5f;
    [SerializeField] private float endOfLevelDelay = 0.4f;

    private const int TileTypeCount = 5;

    private Match3Game game;
    private Tile[,] tiles;
    private bool busy;
    private int displayedScore;
    private int pendingTweens;

    // True while a turn is being animated
    public bool IsBusy
    {
        get { return busy; }
    }

    public bool IsLevelOver
    {
        get { return game != null && game.Status != LevelStatus.Playing; }
    }

    public int Score
    {
        get { return game != null ? game.Score : 0; }
    }

    public int MovesLeft
    {
        get { return game != null ? game.MovesLeft : 0; }
    }

    public int Stars
    {
        get { return game != null ? game.Stars : 0; }
    }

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

    // Starts (or restarts) a level: builds a fresh core game and the tiles to show it.
    // Called by LevelManager. Call it only when no turn is being animated.
    public void StartLevel(LevelData levelData)
    {
        StopAllCoroutines();
        busy = false;
        pendingTweens = 0;

        DestroyAllTiles();

        LevelConfig config = levelData.ToConfig(width, height, TileTypeCount);
        game = new Match3Game(config, new XorShiftRandom(UnityEngine.Random.Range(1, int.MaxValue)));

        tiles = new Tile[width, height];
        for (int col = 0; col < width; col++)
        {
            for (int row = 0; row < height; row++)
            {
                tiles[col, row] = CreateTile(col, row, game.Board.Get(col, row).Color, row);
            }
        }

        displayedScore = 0;
        ShowScore();
        ShowMoves();
    }

    public Tile GetTileAt(int col, int row)
    {
        if (tiles != null && col >= 0 && col < width && row >= 0 && row < height)
        {
            return tiles[col, row];
        }
        return null;
    }

    // Asks the core to swap two neighbouring tiles. The core decides if the swap is allowed;
    // this class animates whatever happened.
    public void TrySwap(Tile a, Tile b)
    {
        if (busy || game == null || a == null || b == null) return;

        TurnResult result = game.TrySwap(new Pos(a.col, a.row), new Pos(b.col, b.row));
        if (result.Events.Count == 0) return; // refused without anything to show

        busy = true;
        if (result.Accepted) ShowMoves();
        StartCoroutine(PlayTurn(result));
    }

    // ---------- playing the events ----------

    IEnumerator PlayTurn(TurnResult result)
    {
        List<BoardEvent> events = result.Events;
        int i = 0;

        while (i < events.Count)
        {
            BoardEvent e = events[i];

            SwapEvent swap = e as SwapEvent;
            InvalidSwapEvent invalid = e as InvalidSwapEvent;
            ClearEvent clear = e as ClearEvent;
            ShuffleEvent shuffle = e as ShuffleEvent;
            BonusEvent bonus = e as BonusEvent;

            if (swap != null)
            {
                yield return StartCoroutine(PlaySwap(swap.A, swap.B));
                i++;
            }
            else if (invalid != null)
            {
                yield return StartCoroutine(PlayInvalidSwap(invalid.A, invalid.B));
                i++;
            }
            else if (clear != null)
            {
                displayedScore += clear.Points;
                ShowScore();
                yield return StartCoroutine(PlayClear(clear));
                i++;
            }
            else if (e is FallEvent || e is SpawnEvent)
            {
                // Everything that falls or spawns after a clear moves at the same time
                int start = i;
                while (i < events.Count && (events[i] is FallEvent || events[i] is SpawnEvent)) i++;
                yield return StartCoroutine(PlaySettle(events, start, i));
            }
            else if (shuffle != null)
            {
                yield return StartCoroutine(PlayShuffle(shuffle));
                i++;
            }
            else if (bonus != null)
            {
                displayedScore += bonus.Points;
                ShowScore();
                yield return new WaitForSeconds(bonusPause);
                i++;
            }
            else
            {
                i++;
            }
        }

        displayedScore = game.Score;
        ShowScore();

        if (game.Status != LevelStatus.Playing)
        {
            yield return new WaitForSeconds(endOfLevelDelay);
            if (game.Status == LevelStatus.Won)
            {
                GameManager.Instance.ShowWinScreen();
            }
            else
            {
                GameManager.Instance.ShowGameOver();
            }
        }

        busy = false;
    }

    IEnumerator PlaySwap(Pos a, Pos b)
    {
        Tile tileA = tiles[a.Col, a.Row];
        Tile tileB = tiles[b.Col, b.Row];

        tiles[a.Col, a.Row] = tileB;
        tiles[b.Col, b.Row] = tileA;
        tileA.col = b.Col;
        tileA.row = b.Row;
        tileB.col = a.Col;
        tileB.row = a.Row;

        MoveTo(tileA, CellPosition(b.Col, b.Row), swapDuration, Ease.InOutSine);
        MoveTo(tileB, CellPosition(a.Col, a.Row), swapDuration, Ease.InOutSine);
        yield return StartCoroutine(WaitForTweens());
    }

    // The swap makes no match: the tiles slide towards each other, then bounce back. Nothing changes in the grid.
    IEnumerator PlayInvalidSwap(Pos a, Pos b)
    {
        Tile tileA = tiles[a.Col, a.Row];
        Tile tileB = tiles[b.Col, b.Row];
        Vector3 posA = CellPosition(a.Col, a.Row);
        Vector3 posB = CellPosition(b.Col, b.Row);
        Vector3 nudge = (posB - posA) * 0.3f;

        MoveTo(tileA, posA + nudge, bounceDuration, Ease.InOutSine);
        MoveTo(tileB, posB - nudge, bounceDuration, Ease.InOutSine);
        yield return StartCoroutine(WaitForTweens());

        MoveTo(tileA, posA, bounceDuration, Ease.InOutSine);
        MoveTo(tileB, posB, bounceDuration, Ease.InOutSine);
        yield return StartCoroutine(WaitForTweens());
    }

    IEnumerator PlayClear(ClearEvent clear)
    {
        foreach (Pos cell in clear.Cells)
        {
            Tile tile = tiles[cell.Col, cell.Row];
            if (tile == null) continue;

            tiles[cell.Col, cell.Row] = null;
            pendingTweens++;
            Tween.Scale(tile.transform, 0f, clearDuration).OnComplete(() =>
            {
                pendingTweens--;
                if (tile != null) Destroy(tile.gameObject);
            });
        }

        yield return StartCoroutine(WaitForTweens());
    }

    IEnumerator PlaySettle(List<BoardEvent> events, int start, int end)
    {
        for (int k = start; k < end; k++)
        {
            FallEvent fall = events[k] as FallEvent;
            SpawnEvent spawn = events[k] as SpawnEvent;

            if (fall != null)
            {
                Tile tile = tiles[fall.From.Col, fall.From.Row];
                tiles[fall.To.Col, fall.To.Row] = tile;
                tiles[fall.From.Col, fall.From.Row] = null;
                tile.col = fall.To.Col;
                tile.row = fall.To.Row;

                int distance = fall.From.Row - fall.To.Row;
                MoveTo(tile, CellPosition(fall.To.Col, fall.To.Row), FallDuration(distance), Ease.OutBack);
            }
            else if (spawn != null)
            {
                Tile tile = CreateTile(spawn.At.Col, spawn.At.Row, spawn.Piece.Color, spawn.StartRow);
                tiles[spawn.At.Col, spawn.At.Row] = tile;

                int distance = spawn.StartRow - spawn.At.Row;
                MoveTo(tile, CellPosition(spawn.At.Col, spawn.At.Row), FallDuration(distance), Ease.OutBack);
            }
        }

        yield return StartCoroutine(WaitForTweens());
    }

    // The board had no possible move. Existing tiles slide to their new cells. If the core had to
    // generate a different set of colours, the missing tiles pop in and the extra ones are removed.
    IEnumerator PlayShuffle(ShuffleEvent shuffle)
    {
        List<Tile>[] pool = new List<Tile>[TileTypeCount];
        for (int c = 0; c < TileTypeCount; c++) pool[c] = new List<Tile>();

        for (int col = 0; col < width; col++)
        {
            for (int row = 0; row < height; row++)
            {
                Tile tile = tiles[col, row];
                if (tile != null) pool[(int)tile.tileType].Add(tile);
                tiles[col, row] = null;
            }
        }

        for (int k = 0; k < shuffle.Cells.Count; k++)
        {
            Pos cell = shuffle.Cells[k];
            int color = shuffle.Pieces[k].Color;
            List<Tile> available = pool[color];
            Tile tile;

            if (available.Count > 0)
            {
                tile = available[available.Count - 1];
                available.RemoveAt(available.Count - 1);
            }
            else
            {
                tile = CreateTile(cell.Col, cell.Row, color, cell.Row);
                tile.transform.localScale = Vector3.zero;
                Tween.Scale(tile.transform, 1f, shuffleDuration);
            }

            tiles[cell.Col, cell.Row] = tile;
            tile.col = cell.Col;
            tile.row = cell.Row;
            MoveTo(tile, CellPosition(cell.Col, cell.Row), shuffleDuration, Ease.InOutSine);
        }

        for (int c = 0; c < TileTypeCount; c++)
        {
            foreach (Tile leftover in pool[c]) Destroy(leftover.gameObject);
        }

        yield return StartCoroutine(WaitForTweens());
    }

    // ---------- helpers ----------

    void MoveTo(Tile tile, Vector3 target, float duration, Ease ease)
    {
        pendingTweens++;
        Tween.Position(tile.transform, target, duration, ease).OnComplete(() => pendingTweens--);
    }

    IEnumerator WaitForTweens()
    {
        while (pendingTweens > 0) yield return null;
    }

    float FallDuration(int distance)
    {
        return fallBaseDuration + fallPerTileDuration * distance;
    }

    static Vector3 CellPosition(int col, int row)
    {
        return new Vector3(col, row, 0f);
    }

    Tile CreateTile(int col, int row, int color, int startRow)
    {
        GameObject tileObject = Instantiate(GetPrefabForColor(color), transform);
        Tile tile = tileObject.GetComponent<Tile>();

        tile.Initialize(row, col, (TileType)color);
        tile.transform.position = CellPosition(col, startRow);
        tileObject.name = "Tile (" + col + ", " + row + ")";
        return tile;
    }

    void DestroyAllTiles()
    {
        if (tiles == null) return;

        for (int col = 0; col < width; col++)
        {
            for (int row = 0; row < height; row++)
            {
                if (tiles[col, row] != null)
                {
                    Destroy(tiles[col, row].gameObject);
                    tiles[col, row] = null;
                }
            }
        }
    }

    GameObject GetPrefabForColor(int color)
    {
        switch ((TileType)color)
        {
            case TileType.Red:
                return redTilePrefab;
            case TileType.Blue:
                return blueTilePrefab;
            case TileType.Green:
                return greenTilePrefab;
            case TileType.Yellow:
                return yellowTilePrefab;
            case TileType.Purple:
                return purpleTilePrefab;
            default:
                return redTilePrefab;
        }
    }

    void ShowScore()
    {
        if (ScoreManager.Instance != null) ScoreManager.Instance.ShowScore(displayedScore);
    }

    void ShowMoves()
    {
        if (MoveManager.Instance != null) MoveManager.Instance.ShowMoves(game.MovesLeft);
    }
}
