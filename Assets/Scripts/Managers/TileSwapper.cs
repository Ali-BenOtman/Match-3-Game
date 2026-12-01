using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TileSwapper : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField] private float swapDelay = 0.15f;
    [SerializeField] private float endOfLevelDelay = 0.5f;

    private GameBoard gameBoard;
    private MatchChecker matchChecker;
    private BoardRefiller boardRefiller;
    private bool isBusy = false;

    // True while a swap is being resolved (swap, matches, cascades, shuffle)
    public bool IsBusy
    {
        get { return isBusy; }
    }

    void Start()
    {
        gameBoard = GameBoard.Instance;
        matchChecker = MatchChecker.Instance;
        boardRefiller = BoardRefiller.Instance;
    }

    // Returns true if the swap was accepted and started
    public bool TrySwapTiles(Tile tile1, Tile tile2)
    {
        if (isBusy) return false;
        if (tile1 == null || tile2 == null) return false;
        if (MoveManager.Instance.IsLevelEnded) return false;
        if (MoveManager.Instance.GetMoves() <= 0) return false;
        if (!AreAdjacent(tile1, tile2)) return false;

        StartCoroutine(SwapRoutine(tile1, tile2));
        return true;
    }

    //Check if two tiles are next to each other (not diagonal)
    bool AreAdjacent(Tile tile1, Tile tile2)
    {
        int rowDiff = Mathf.Abs(tile1.row - tile2.row);
        int colDiff = Mathf.Abs(tile1.col - tile2.col);

        return (rowDiff == 1 && colDiff == 0) || (rowDiff == 0 && colDiff == 1);
    }

    IEnumerator SwapRoutine(Tile a, Tile b)
    {
        isBusy = true;

        gameBoard.SwapTiles(a, b);
        yield return new WaitForSeconds(swapDelay);

        List<Tile> matches = matchChecker.FindAllMatches();

        if (matches.Count == 0)
        {
            // Invalid move: swap back and do not spend a move
            gameBoard.SwapTiles(a, b);
            yield return new WaitForSeconds(swapDelay);
            isBusy = false;
            yield break;
        }

        // Valid move: now it costs a move
        MoveManager.Instance.UseMove();
        ScoreManager.Instance.AddScore(matches.Count, 0);

        foreach (Tile tile in matches)
        {
            gameBoard.RemoveTile(tile);
        }

        yield return StartCoroutine(boardRefiller.RefillBoard());

        // If the board is stuck, reshuffle (only matters while moves remain)
        if (MoveManager.Instance.GetMoves() > 0 && !matchChecker.HasPossibleMove())
        {
            yield return new WaitForSeconds(0.3f);
            boardRefiller.ShuffleUntilPlayable();
            yield return new WaitForSeconds(0.3f);
        }

        // Decide win/lose only once everything has settled
        yield return new WaitForSeconds(endOfLevelDelay);
        MoveManager.Instance.EvaluateEndOfTurn();

        isBusy = false;
    }
}
