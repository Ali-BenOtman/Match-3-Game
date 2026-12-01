using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BoardRefiller : MonoBehaviour
{
    // SINGLETON PATTERN
    public static BoardRefiller Instance;

    private GameBoard gameBoard;
    private MatchChecker matchChecker;
    private bool isProcessing = false;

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
        gameBoard = GameBoard.Instance;
        matchChecker = MatchChecker.Instance;
    }

    // Stop all refilling when loading a new level
    public void StopRefilling()
    {
        StopAllCoroutines();
        isProcessing = false;
    }

    // Drops tiles, spawns new ones, and keeps resolving cascades until the
    // board is stable. Each cascade round scores with a growing bonus.
    public IEnumerator RefillBoard()
    {
        isProcessing = true;
        int cascadeLevel = 0;

        while (true)
        {
            yield return StartCoroutine(DropTiles());
            yield return StartCoroutine(SpawnNewTiles());

            List<Tile> matches = matchChecker.FindAllMatches();
            if (matches.Count == 0) break;

            cascadeLevel++;
            ScoreManager.Instance.AddScore(matches.Count, cascadeLevel);

            foreach (Tile tile in matches)
            {
                gameBoard.RemoveTile(tile);
            }

            yield return new WaitForSeconds(0.3f);
        }

        isProcessing = false;
    }

    // Makes tiles fall down to fill gaps
    IEnumerator DropTiles()
    {
        bool tilesMoved = true;

        while (tilesMoved)
        {
            tilesMoved = false;

            for (int col = 0; col < gameBoard.width; col++)
            {
                for (int row = 0; row < gameBoard.height; row++)
                {
                    if (gameBoard.GetTileAt(col, row) != null) continue;

                    for (int rowAbove = row + 1; rowAbove < gameBoard.height; rowAbove++)
                    {
                        Tile tileAbove = gameBoard.GetTileAt(col, rowAbove);
                        if (tileAbove != null)
                        {
                            gameBoard.MoveTile(tileAbove, col, row);
                            tilesMoved = true;
                            break;
                        }
                    }
                }
            }

            yield return new WaitForSeconds(0.1f);
        }
    }

    // Spawn new tiles at the top
    IEnumerator SpawnNewTiles()
    {
        for (int col = 0; col < gameBoard.width; col++)
        {
            for (int row = 0; row < gameBoard.height; row++)
            {
                if (gameBoard.GetTileAt(col, row) == null)
                {
                    gameBoard.SpawnTileAt(col, row);
                }
            }
        }

        yield return new WaitForSeconds(0.2f);
    }

    // Reshuffles until the board has no ready-made matches and at least one
    // valid move. Gives up after a safety limit of attempts.
    public void ShuffleUntilPlayable()
    {
        int attempts = 0;

        while ((matchChecker.FindAllMatches().Count > 0 || !matchChecker.HasPossibleMove())
               && attempts < 50)
        {
            gameBoard.ShuffleTiles();
            attempts++;
        }
    }

    public bool IsProcessing()
    {
        return isProcessing;
    }
}
