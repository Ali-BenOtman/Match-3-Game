using System;
using System.Collections;
using System.Collections.Generic;
using Match3.Core;
using PrimeTween;
using UnityEngine;
using UnityEngine.Serialization;

// GameBoard.cs
// The board VIEW. The rules live in Match3.Core (Match3Game). This class creates the tile
// objects, sends the player's swaps to the core, and plays the events the core returns
// as animation (swap, bounce back, clear, fall, spawn, shuffle).
public class GameBoard : MonoBehaviour
{
    [Header("Board Settings")]
    [SerializeField] public int width = 8;
    [SerializeField] public int height = 8;

    [Header("Tile Prefabs")]
    [SerializeField] private GameObject redTilePrefab;
    [SerializeField] private GameObject blueTilePrefab;
    [SerializeField] private GameObject greenTilePrefab;
    [SerializeField] private GameObject yellowTilePrefab;
    [SerializeField, FormerlySerializedAs("purpleTilePrefab")] private GameObject pinkTilePrefab;

    [Header("HUD")]
    [SerializeField] private GoalHud goalHud;

    [Header("Animation (seconds)")]
    [SerializeField] private float swapDuration = 0.15f;
    [SerializeField] private float bounceDuration = 0.08f;
    [SerializeField] private float clearDuration = 0.15f;
    [SerializeField] private float fallBaseDuration = 0.12f;
    [SerializeField] private float fallPerTileDuration = 0.06f;
    [SerializeField] private float slideDuration = 0.15f;   // a piece sliding diagonally around a block
    [SerializeField][Range(0.2f, 1f)] private float waveOverlap = 0.55f; // the next wave starts when this share of the current one has played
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
    private readonly AnimationTracker animations = new AnimationTracker(); // counts running animations, remembers each tile's move
    private int[] shownProgress = new int[0]; // goal progress as the player has seen it so far
    private ObstacleLayer iceLayer;            // the ice picture over each cell
    private ObstacleLayer blockLayer;          // the block that fills each cell
    private SpecialEffectsView effects;        // marks on special tiles and the flashes when they fire
    private readonly Dictionary<Type, EventStep> steps = new Dictionary<Type, EventStep>(); // which code plays which kind of event

    // The board announces what happened; the HUD and the win and lose panels listen. The board does not know who they are.
    /// <summary>The score to show changed (it counts up while tiles pop).</summary>
    public event Action<int> ScoreChanged;
    /// <summary>The moves left to show changed.</summary>
    public event Action<int> MovesChanged;
    /// <summary>A level was (re)started: the board is fresh, so end-of-level panels should hide.</summary>
    public event Action LevelStarted;
    /// <summary>
    /// The core has decided the level is won, before any of it is animated. Save the win here: the player can
    /// leave from the pause menu during the animation. Stars and Score are already final.
    /// </summary>
    public event Action WinDecided;
    /// <summary>The turn was played to the end and the level is won.</summary>
    public event Action LevelWon;
    /// <summary>The turn was played to the end and the level is lost.</summary>
    public event Action LevelLost;
    /// <summary>A swap makes no match and starts to bounce back.</summary>
    public event Action SwapRejected;
    /// <summary>A kind of special piece fires (once per kind when several fire together).</summary>
    public event Action<SpecialKind> SpecialFired;
    /// <summary>A group of pieces starts to pop (once per cascade step).</summary>
    public event Action PiecesCleared;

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
        iceLayer = new ObstacleLayer(this, transform, animations, CellPosition, "Ice", IceMarks.GetSprite, 1.02f, 1.2f, 2);
        blockLayer = new ObstacleLayer(this, transform, animations, CellPosition, "Block", IceMarks.GetBlockSprite, 0.96f, 1.12f, 1);
        effects = new SpecialEffectsView(this, transform, animations, CellPosition);
        RegisterEventSteps();
    }

    // Starts (or restarts) a level: builds a fresh core game and the tiles to show it.
    // Called by LevelManager. Call it only when no turn is being animated.
    public void StartLevel(LevelData levelData)
    {
        StopAllCoroutines();
        busy = false;
        animations.Reset();

        DestroyAllTiles();
        iceLayer.Clear();
        blockLayer.Clear();
        effects.ClearEffects();

        LevelConfig config = levelData.ToConfig(width, height, TileTypeCount);
        // A fixed seed in the level replays the same game; otherwise a new seed is picked. It is printed so a bug can be replayed.
        int seed = levelData.seed != 0 ? levelData.seed : UnityEngine.Random.Range(1, int.MaxValue);
        Debug.Log(levelData.levelName + ": seed " + seed);

        var random = new XorShiftRandom(seed);
        Board startBoard = levelData.BuildStartBoard(width, height, TileTypeCount, random);
        game = startBoard != null ? new Match3Game(config, startBoard, random) : new Match3Game(config, random);

        tiles = new Tile[width, height];
        for (int col = 0; col < width; col++)
        {
            for (int row = 0; row < height; row++)
            {
                // A cell with a block holds no tile
                Piece piece = game.Board.Get(col, row);
                if (piece.IsEmpty) continue;

                tiles[col, row] = CreateTile(col, row, piece.Color, row);
                // A level can start with specials on the board (see LevelData.specialLayout): show them as such
                if (piece.IsSpecial) effects.AddMark(tiles[col, row], piece.Special);
            }
        }

        SpriteRenderer tileRenderer = FindTileRenderer();
        iceLayer.Populate(width, height, (col, row) => game.Board.GetIce(col, row), tileRenderer);
        blockLayer.Populate(width, height, (col, row) => game.Board.GetBlock(col, row), tileRenderer);

        displayedScore = 0;
        shownProgress = new int[game.Goals.Count];
        ShowScore();
        ShowMoves();
        ShowGoals();

        if (LevelStarted != null) LevelStarted();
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
        // A refused swap never gets here with Won: no swaps are taken once the level is over
        if (result.Status == LevelStatus.Won) WinDecided?.Invoke();
        StartCoroutine(PlayTurn(result));
    }

    // ---------- playing the events ----------

    // How one kind of event is played. play gets the list and the range [start, end) to play.
    // When batch is true, consecutive events that use the same step are played together (they animate at the same time).
    sealed class EventStep
    {
        public readonly Func<List<BoardEvent>, int, int, IEnumerator> play;
        public readonly bool batch;

        public EventStep(Func<List<BoardEvent>, int, int, IEnumerator> play, bool batch)
        {
            this.play = play;
            this.batch = batch;
        }
    }

    // The one place that says which code plays which core event. A new kind of event is one line here plus its handler.
    void RegisterEventSteps()
    {
        steps[typeof(SwapEvent)] = new EventStep((ev, start, end) => PlaySwap(((SwapEvent)ev[start]).A, ((SwapEvent)ev[start]).B), false);
        steps[typeof(InvalidSwapEvent)] = new EventStep((ev, start, end) => PlayInvalidSwap(((InvalidSwapEvent)ev[start]).A, ((InvalidSwapEvent)ev[start]).B), false);
        steps[typeof(ClearEvent)] = new EventStep((ev, start, end) => PlayClearStep((ClearEvent)ev[start]), false);
        steps[typeof(ShuffleEvent)] = new EventStep((ev, start, end) => PlayShuffle((ShuffleEvent)ev[start]), false);
        steps[typeof(BonusEvent)] = new EventStep((ev, start, end) => PlayBonusPause(), false);

        steps[typeof(IceHitEvent)] = new EventStep(PlayIceHits, true);
        steps[typeof(BlockHitEvent)] = new EventStep(PlayBlockHits, true);
        steps[typeof(ActivationEvent)] = new EventStep(PlayActivations, true);
        steps[typeof(SpecialSpawnEvent)] = new EventStep(PlaySpecialSpawns, true);
        steps[typeof(PieceChangedEvent)] = new EventStep(PlayPieceChanges, true);

        // Everything that falls or spawns after a clear moves at the same time, so both share one step
        var settle = new EventStep(PlaySettle, true);
        steps[typeof(FallEvent)] = settle;
        steps[typeof(SpawnEvent)] = settle;
    }

    IEnumerator PlayTurn(TurnResult result)
    {
        List<BoardEvent> events = result.Events;
        int i = 0;

        while (i < events.Count)
        {
            EventStep step;
            if (!steps.TryGetValue(events[i].GetType(), out step))
            {
                i++; // an event the view has nothing to show for
                continue;
            }

            int end = i + 1;
            if (step.batch)
            {
                EventStep next;
                while (end < events.Count && steps.TryGetValue(events[end].GetType(), out next) && next == step) end++;
            }

            yield return StartCoroutine(step.play(events, i, end));
            i = end;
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
                if (LevelWon != null) LevelWon();
            }
            else
            {
                if (LevelLost != null) LevelLost();
            }
        }

        busy = false;
    }

    // The score and goal counters move while the tiles pop
    IEnumerator PlayClearStep(ClearEvent clear)
    {
        displayedScore += clear.Points;
        ShowScore();
        CountCleared(clear);
        ShowGoals();
        PiecesCleared?.Invoke();
        yield return StartCoroutine(PlayClear(clear));
    }

    // The leftover moves are used up: the HUD shows 0, then the pieces turn into specials
    IEnumerator PlayBonusPause()
    {
        ShowMoves();
        yield return new WaitForSeconds(bonusPause);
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
        SwapRejected?.Invoke();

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
            animations.Forget(tile);
            animations.Begin();
            Tween.Scale(tile.transform, 0f, clearDuration).OnComplete(() =>
            {
                animations.End();
                if (tile != null) Destroy(tile.gameObject);
            });
        }

        yield return StartCoroutine(WaitForTweens());
    }

    // A special piece fires: its tile swells and a flash shows what it hits. The ClearEvent that follows removes the cells.
    IEnumerator PlayActivations(List<BoardEvent> events, int start, int end)
    {
        var announced = new HashSet<SpecialKind>();
        for (int k = start; k < end; k++)
        {
            ActivationEvent activation = (ActivationEvent)events[k];

            Tile tile = tiles[activation.At.Col, activation.At.Row];
            if (tile != null)
            {
                animations.Begin();
                Tween.Scale(tile.transform, 1.35f, activationDuration * 0.5f).OnComplete(() => animations.End());
            }

            effects.PlayActivation(activation, width, height, activationDuration);
            if (announced.Add(activation.Piece.Special)) SpecialFired?.Invoke(activation.Piece.Special);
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

            effects.AddMark(tile, change.Piece.Special);
            tile.transform.localScale = Vector3.one * 0.6f;
            animations.Begin();
            Tween.Scale(tile.transform, 1f, specialPopDuration).OnComplete(() => animations.End());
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
            effects.AddMark(tile, spawn.Piece.Special);
            tiles[spawn.At.Col, spawn.At.Row] = tile;

            tile.transform.localScale = Vector3.zero;
            animations.Begin();
            Tween.Scale(tile.transform, 1f, specialPopDuration).OnComplete(() => animations.End());
        }

        yield return StartCoroutine(WaitForTweens());
    }

    // Pieces fall, new ones drop in, and next to blocks pieces also slide diagonally. A tile can move more than once
    // in one settle (it slides, then falls), so each tile gets one move from where it started to where it ends up.
    IEnumerator PlaySettle(List<BoardEvent> events, int start, int end)
    {
        // Straight falls and diagonal slides play as separate waves, one after the other, so a piece slides
        // only after the cell it moves into has been emptied, and it reads as a cascade, not one lump.
        int k = start;
        while (k < end)
        {
            bool diagonal = IsDiagonal(events[k]);
            int runEnd = k;
            while (runEnd < end && IsDiagonal(events[runEnd]) == diagonal) runEnd++;

            float longest = StartSettleWave(events, k, runEnd, diagonal);
            if (runEnd < end) yield return new WaitForSeconds(longest * waveOverlap);
            k = runEnd;
        }

        yield return StartCoroutine(WaitForTweens());
    }

    static bool IsDiagonal(BoardEvent e)
    {
        FallEvent fall = e as FallEvent;
        return fall != null && fall.From.Col != fall.To.Col;
    }

    // Starts the moves of one wave and returns how long the longest one takes (the caller waits)
    float StartSettleWave(List<BoardEvent> events, int start, int end, bool diagonal)
    {
        float longest = 0f;
        var order = new List<Tile>();
        var distance = new Dictionary<Tile, int>();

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

                if (!distance.ContainsKey(tile))
                {
                    distance[tile] = 0;
                    order.Add(tile);
                }
                distance[tile] += fall.From.Row - fall.To.Row;
            }
            else if (spawn != null)
            {
                Tile tile = CreateTile(spawn.At.Col, spawn.At.Row, spawn.Piece.Color, spawn.StartRow);
                tiles[spawn.At.Col, spawn.At.Row] = tile;

                distance[tile] = spawn.StartRow - spawn.At.Row;
                order.Add(tile);
            }
        }

        foreach (Tile tile in order)
        {
            float duration = diagonal ? slideDuration : FallDuration(distance[tile]);
            if (duration > longest) longest = duration;
            MoveTo(tile, CellPosition(tile.col, tile.row), duration, diagonal ? Ease.InOutSine : Ease.OutBack);
        }

        return longest;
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
            foreach (Tile leftover in pool[c])
            {
                animations.Forget(leftover);
                Destroy(leftover.gameObject);
            }
        }

        yield return StartCoroutine(WaitForTweens());
    }

    // ---------- ice and blocks (drawn by two ObstacleLayers) ----------

    // The picture of any tile, to copy its sorting layer and order (null if the board has no tile)
    SpriteRenderer FindTileRenderer()
    {
        for (int col = 0; col < width; col++)
        {
            for (int row = 0; row < height; row++)
            {
                if (tiles[col, row] != null) return tiles[col, row].GetComponentInChildren<SpriteRenderer>();
            }
        }
        return null;
    }

    // Ice under cleared tiles cracks (2-hit ice turns into the cracked picture) or breaks (swells and fades away).
    IEnumerator PlayIceHits(List<BoardEvent> events, int start, int end)
    {
        for (int k = start; k < end; k++)
        {
            IceHitEvent hit = (IceHitEvent)events[k];
            // Broken: the goal counter moves while the ice pops
            if (iceLayer.Hit(hit.At, hit.HitsLeft, iceBreakDuration * 0.5f, iceBreakDuration))
                CountBroken(GoalKind.ClearIce);
        }

        ShowGoals();
        yield return StartCoroutine(WaitForTweens());
    }

    // Blocks hit by a clear or a blast: they shake into a more cracked picture, or break (swell and fade away).
    IEnumerator PlayBlockHits(List<BoardEvent> events, int start, int end)
    {
        for (int k = start; k < end; k++)
        {
            BlockHitEvent hit = (BlockHitEvent)events[k];
            if (blockLayer.Hit(hit.At, hit.HitsLeft, iceBreakDuration * 0.6f, iceBreakDuration))
                CountBroken(GoalKind.ClearBlocks);
        }

        ShowGoals();
        yield return StartCoroutine(WaitForTweens());
    }

    void CountBroken(GoalKind kind)
    {
        for (int g = 0; g < shownProgress.Length; g++)
            if (game.Goals[g].Kind == kind) shownProgress[g]++;
    }

    // ---------- helpers ----------

    void MoveTo(Tile tile, Vector3 target, float duration, Ease ease)
    {
        animations.MoveTo(tile, target, duration, ease);
    }

    IEnumerator WaitForTweens()
    {
        while (!animations.IsIdle) yield return null;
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
            case TileType.Pink:
                return pinkTilePrefab;
            default:
                return redTilePrefab;
        }
    }

    void ShowScore()
    {
        if (ScoreChanged != null) ScoreChanged(displayedScore);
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

        // A score goal shows the score the player has seen so far; the others show the counted progress
        var progress = new int[game.Goals.Count];
        for (int g = 0; g < progress.Length; g++)
            progress[g] = game.Goals[g].Kind == GoalKind.Score ? displayedScore : shownProgress[g];

        goalHud.Show(GoalText.Lines(game.Goals, progress, color => ((TileType)color).ToString()));
    }

    void ShowMoves()
    {
        if (MovesChanged != null) MovesChanged(game.MovesLeft);
    }
}
