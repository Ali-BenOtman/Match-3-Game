using UnityEngine;
using UnityEngine.UI;

public class MoveManager : MonoBehaviour
{
    public static MoveManager Instance;

    [Header("Move Settings")]
    [SerializeField] private int startingMoves = 30;

    [Header("UI References")]
    [SerializeField] private Text movesText;

    [Header("Win Settings")]
    [SerializeField] private int targetScore = 500;

    private int currentMoves;
    private bool levelEnded = false;

    // True once win/lose has been decided for the current level
    public bool IsLevelEnded
    {
        get { return levelEnded; }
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

    void Start()
    {
        currentMoves = startingMoves;
        UpdateMovesUI();
    }

    // Spends one move. This no longer decides win/lose: that happens in
    // EvaluateEndOfTurn, after the board has finished resolving.
    public void UseMove()
    {
        currentMoves--;
        UpdateMovesUI();
    }

    // Called once per turn after all matches and cascades have settled.
    // Win/lose is decided only when the moves run out, so the score (and the
    // star rating) reflects the whole level. Runs at most once per level.
    public void EvaluateEndOfTurn()
    {
        if (levelEnded || currentMoves > 0) return;

        levelEnded = true;

        if (ScoreManager.Instance.GetScore() >= targetScore)
        {
            GameManager.Instance.ShowWinScreen();
        }
        else
        {
            GameManager.Instance.ShowGameOver();
        }
    }

    void UpdateMovesUI()
    {
        if (movesText != null)
        {
            movesText.text = "Moves: " + currentMoves;
        }
    }

    public int GetMoves()
    {
        return currentMoves;
    }

    public void ResetMoves()
    {
        currentMoves = startingMoves;
        levelEnded = false;
        UpdateMovesUI();
    }

    public void SetTargetScore(int score)
    {
        targetScore = score;
    }

    public void SetMaxMoves(int moves)
    {
        startingMoves = moves;
        currentMoves = moves;
        levelEnded = false;
        UpdateMovesUI();
    }
}
