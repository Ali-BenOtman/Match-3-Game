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

    [Header("HUD")]
    [SerializeField] private GoalHud goalHud;

    [Header("Animation (seconds)")]
    [SerializeField] private float swapDuration = 0.15f;
    [SerializeField] private float bounceDuration = 0.08f;
    [SerializeField] private float clearDuration = 0.15f;
    [SerializeField] private float fallBaseDuration = 0.12f;
    [SerializeField] private float fallPerTileDuration = 0.06f;
    [SerializeField] private float shuffleDuration = 0.4f;
    [SerializeField] private float specialPopDuration = 0.2f;
    [SerializeField] private float activationDuration = 0.3f;
    [SerializeField] private float iceBreakDuration = 0.3f;
    [SerializeField] private float bonusPause = 0.5f;
    [SerializeField] private float endOfLevelDelay = 0.4f;

    private const int TileTypeCount = 5;

    private Match3Game game;
    private Tile[,] tiles;
    private bool busy;
    private int displayedScore;
    private int pendingTweens;
    private int[] shownProgress = new int[0]; // goal progress as the player has seen it so far
    private GameObject[,] iceObjects;          // the ice picture over each cell (null = no ice)
    private int iceSortingLayerID;
    private int iceSortingOrder = 2;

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
        DestroyAllIce();
        DestroyEffects();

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

        CreateAllIce();

        displayedScore = 0;
        shownProgress = new int[game.Goals.Count];
        ShowScore();
        ShowMoves();
        ShowGoals();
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
                CountCleared(clear);
                ShowGoals();
                yield return StartCoroutine(PlayClear(clear));
                i++;
            }
            else if (e is IceHitEvent)
            {
                // Ice hit by the same clear cracks or breaks together
                int start = i;
                while (i < events.Count && events[i] is IceHitEvent) i++;
                yield return StartCoroutine(PlayIceHits(events, start, i));
            }
            else if (e is ActivationEvent)
            {
                // Specials that fire together play their effects together
                int start = i;
                while (i < events.Count && events[i] is ActivationEvent) i++;
                yield return StartCoroutine(PlayActivations(events, start, i));
            }
            else if (e is SpecialSpawnEvent)
            {
                int start = i;
                while (i < events.Count && events[i] is SpecialSpawnEvent) i++;
                yield return StartCoroutine(PlaySpecialSpawns(events, start, i));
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
                // The leftover moves are used up: the HUD shows 0, then the pieces turn into specials
                ShowMoves();
                yield return new WaitForSeconds(bonusPause);
                i++;
            }
            else if (e is PieceChangedEvent)
            {
                int start = i;
                while (i < events.Count && events[i] is PieceChangedEvent) i++;
                yield return StartCoroutine(PlayPieceChanges(events, start, i));
            }
            else
            {
                i++;
            }
        }

        displayedScore = game.Score;
        ShowScore();
        for (int g = 0; g < shownProgress.Length; g++) shownProgress[g] = game.Goals[g].Progress;
        ShowGoals();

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

    // A special piece fires: its tile swells and a flash shows what it hits. The ClearEvent that follows removes the cells.
    IEnumerator PlayActivations(List<BoardEvent> events, int start, int end)
    {
        for (int k = start; k < end; k++)
        {
            ActivationEvent activation = (ActivationEvent)events[k];

            Tile tile = tiles[activation.At.Col, activation.At.Row];
            if (tile != null)
            {
                pendingTweens++;
                Tween.Scale(tile.transform, 1.35f, activationDuration * 0.5f).OnComplete(() => pendingTweens--);
            }

            SpawnActivationEffect(activation);
        }

        yield return StartCoroutine(WaitForTweens());
    }

    // Leftover moves turn existing tiles into specials: the tile keeps its place and gets the special's picture.
    IEnumerator PlayPieceChanges(List<BoardEvent> events, int start, int end)
    {
        for (int k = start; k < end; k++)
        {
            PieceChangedEvent change = (PieceChangedEvent)events[k];
            Tile tile = tiles[change.At.Col, change.At.Row];
            if (tile == null) continue;

            AddSpecialMark(tile, change.Piece.Special);
            tile.transform.localScale = Vector3.one * 0.6f;
            pendingTweens++;
            Tween.Scale(tile.transform, 1f, specialPopDuration).OnComplete(() => pendingTweens--);
        }

        yield return StartCoroutine(WaitForTweens());
    }

    // A match created special pieces: they pop into the cells the clear just emptied.
    IEnumerator PlaySpecialSpawns(List<BoardEvent> events, int start, int end)
    {
        for (int k = start; k < end; k++)
        {
            SpecialSpawnEvent spawn = (SpecialSpawnEvent)events[k];

            Tile tile = CreateTile(spawn.At.Col, spawn.At.Row, spawn.Piece.Color, spawn.At.Row);
            AddSpecialMark(tile, spawn.Piece.Special);
            tiles[spawn.At.Col, spawn.At.Row] = tile;

            tile.transform.localScale = Vector3.zero;
            pendingTweens++;
            Tween.Scale(tile.transform, 1f, specialPopDuration).OnComplete(() => pendingTweens--);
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

    // ---------- ice ----------

    void CreateAllIce()
    {
        iceObjects = new GameObject[width, height];

        // Lie over the tiles: take the layer and order from a tile's own picture
        iceSortingLayerID = 0;
        iceSortingOrder = 2;
        Tile sample = tiles[0, 0];
        SpriteRenderer baseRenderer = sample != null ? sample.GetComponentInChildren<SpriteRenderer>() : null;
        if (baseRenderer != null)
        {
            iceSortingLayerID = baseRenderer.sortingLayerID;
            iceSortingOrder = baseRenderer.sortingOrder + 2;
        }

        for (int col = 0; col < width; col++)
        {
            for (int row = 0; row < height; row++)
            {
                int hits = game.Board.GetIce(col, row);
                if (hits > 0) iceObjects[col, row] = CreateIceObject(col, row, hits);
            }
        }
    }

    GameObject CreateIceObject(int col, int row, int hits)
    {
        GameObject ice = new GameObject("Ice (" + col + ", " + row + ")");
        ice.transform.SetParent(transform, false);
        ice.transform.position = CellPosition(col, row);
        ice.transform.localScale = Vector3.one * 1.02f;

        SpriteRenderer spriteRenderer = ice.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = IceMarks.GetSprite(hits);
        spriteRenderer.sortingLayerID = iceSortingLayerID;
        spriteRenderer.sortingOrder = iceSortingOrder;
        return ice;
    }

    void DestroyAllIce()
    {
        if (iceObjects == null) return;

        for (int col = 0; col < iceObjects.GetLength(0); col++)
        {
            for (int row = 0; row < iceObjects.GetLength(1); row++)
            {
                if (iceObjects[col, row] != null) Destroy(iceObjects[col, row]);
                iceObjects[col, row] = null;
            }
        }
    }

    // Ice under cleared tiles cracks (2-hit ice turns into the cracked picture) or breaks (swells and fades away).
    IEnumerator PlayIceHits(List<BoardEvent> events, int start, int end)
    {
        for (int k = start; k < end; k++)
        {
            IceHitEvent hit = (IceHitEvent)events[k];
            GameObject ice = iceObjects != null ? iceObjects[hit.At.Col, hit.At.Row] : null;

            if (hit.HitsLeft > 0)
            {
                if (ice != null)
                {
                    ice.GetComponent<SpriteRenderer>().sprite = IceMarks.GetSprite(hit.HitsLeft);
                    ice.transform.localScale = Vector3.one * 1.2f;
                    pendingTweens++;
                    Tween.Scale(ice.transform, 1.02f, iceBreakDuration * 0.5f).OnComplete(() => pendingTweens--);
                }
                continue;
            }

            // Broken: the goal counter moves while the ice pops
            for (int g = 0; g < shownProgress.Length; g++)
                if (game.Goals[g].Kind == GoalKind.ClearIce) shownProgress[g]++;

            if (ice != null)
            {
                iceObjects[hit.At.Col, hit.At.Row] = null;
                ice.name = "Effect"; // so a level restart cleans it up if it is still fading
                StartCoroutine(IceBreakRoutine(ice));
            }
        }

        ShowGoals();
        yield return StartCoroutine(WaitForTweens());
    }

    IEnumerator IceBreakRoutine(GameObject ice)
    {
        pendingTweens++;
        SpriteRenderer spriteRenderer = ice.GetComponent<SpriteRenderer>();
        Vector3 fromScale = ice.transform.localScale;
        Vector3 toScale = fromScale * 1.5f;

        float elapsed = 0f;
        while (elapsed < iceBreakDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / iceBreakDuration);
            ice.transform.localScale = Vector3.Lerp(fromScale, toScale, t);
            spriteRenderer.color = new Color(1f, 1f, 1f, 1f - t);
            yield return null;
        }

        Destroy(ice);
        pendingTweens--;
    }

    // ---------- special pieces: marks and effects ----------

    // Adds the picture that shows a tile is special. The picture is a child of the tile, so it moves and scales with it.
    void AddSpecialMark(Tile tile, SpecialKind kind)
    {
        Sprite sprite = SpecialMarks.GetSprite(kind);
        if (sprite == null) return;

        SpriteRenderer baseRenderer = tile.GetComponentInChildren<SpriteRenderer>();

        GameObject mark = new GameObject("SpecialMark");
        mark.transform.SetParent(tile.transform, false);
        mark.transform.localPosition = Vector3.zero;
        mark.transform.localScale = Vector3.one * SpecialMarks.ScaleFor(kind);

        SpriteRenderer spriteRenderer = mark.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        if (baseRenderer != null)
        {
            spriteRenderer.sortingLayerID = baseRenderer.sortingLayerID;
            spriteRenderer.sortingOrder = baseRenderer.sortingOrder + 1;
        }
        else
        {
            spriteRenderer.sortingOrder = 1;
        }
    }

    void SpawnActivationEffect(ActivationEvent activation)
    {
        Pos at = activation.At;

        switch (activation.Piece.Special)
        {
            case SpecialKind.RocketRow:
                SpawnFlash(SpecialMarks.Square, new Vector3((width - 1) / 2f, at.Row, 0f),
                    new Vector3(width, 0.5f, 1f), new Vector3(width, 0f, 1f), Color.white);
                break;

            case SpecialKind.RocketColumn:
                SpawnFlash(SpecialMarks.Square, new Vector3(at.Col, (height - 1) / 2f, 0f),
                    new Vector3(0.5f, height, 1f), new Vector3(0f, height, 1f), Color.white);
                break;

            case SpecialKind.Bomb:
                float size = 2 * SpecialEffects.BombRadius + 1;
                SpawnFlash(SpecialMarks.Circle, CellPosition(at.Col, at.Row),
                    new Vector3(1f, 1f, 1f), new Vector3(size, size, 1f), new Color(1f, 0.6f, 0.1f, 1f));
                break;

            case SpecialKind.ColorBomb:
                foreach (Pos cell in activation.Cells)
                {
                    SpawnFlash(SpecialMarks.Circle, CellPosition(cell.Col, cell.Row),
                        new Vector3(1.4f, 1.4f, 1f), new Vector3(0.2f, 0.2f, 1f), Color.white);
                }
                break;
        }
    }

    void SpawnFlash(Sprite sprite, Vector3 position, Vector3 fromScale, Vector3 toScale, Color color)
    {
        GameObject flash = new GameObject("Effect");
        flash.transform.SetParent(transform, false);
        flash.transform.position = position;
        flash.transform.localScale = fromScale;

        SpriteRenderer spriteRenderer = flash.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.color = color;
        spriteRenderer.sortingOrder = 50;

        StartCoroutine(FlashRoutine(flash, spriteRenderer, fromScale, toScale, color));
    }

    // Scales an effect from one size to another while it fades out, then removes it.
    IEnumerator FlashRoutine(GameObject flash, SpriteRenderer spriteRenderer, Vector3 fromScale, Vector3 toScale, Color color)
    {
        pendingTweens++;
        float elapsed = 0f;
        while (elapsed < activationDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / activationDuration);
            flash.transform.localScale = Vector3.Lerp(fromScale, toScale, t);
            spriteRenderer.color = new Color(color.r, color.g, color.b, 1f - t);
            yield return null;
        }

        Destroy(flash);
        pendingTweens--;
    }

    // Removes effects left behind when a level is restarted in the middle of one
    void DestroyEffects()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.name == "Effect") Destroy(child.gameObject);
        }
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

    // Adds the pieces of a clear to the collect goals, so the counters move while tiles pop
    void CountCleared(ClearEvent clear)
    {
        for (int g = 0; g < shownProgress.Length; g++)
        {
            Goal goal = game.Goals[g];
            if (goal.Kind != GoalKind.CollectColor) continue;

            foreach (Piece piece in clear.Pieces)
                if (piece.Color == goal.Color) shownProgress[g]++;
        }
    }

    void ShowGoals()
    {
        if (goalHud == null || game == null) return;

        var text = new System.Text.StringBuilder();
        for (int g = 0; g < game.Goals.Count; g++)
        {
            Goal goal = game.Goals[g];
            int progress = goal.Kind == GoalKind.Score ? displayedScore : shownProgress[g];
            progress = Mathf.Min(progress, goal.Target);

            if (g > 0) text.Append("\n");
            if (goal.Kind == GoalKind.Score)
                text.Append("Score ").Append(progress).Append(" / ").Append(goal.Target);
            else if (goal.Kind == GoalKind.ClearIce)
                text.Append("Break ice ").Append(progress).Append(" / ").Append(goal.Target);
            else
                text.Append("Collect ").Append((TileType)goal.Color).Append(" ").Append(progress).Append(" / ").Append(goal.Target);
            if (progress >= goal.Target) text.Append("  (done)");
        }
        goalHud.Show(text.ToString());
    }

    void ShowMoves()
    {
        if (MoveManager.Instance != null) MoveManager.Instance.ShowMoves(game.MovesLeft);
    }
}
