using UnityEngine;
using UnityEngine.UI;

// ScoreManager.cs
// Only shows the score. Scoring rules live in Match3.Core (ScoreRules). It listens to the board's
// ScoreChanged event, so the board does not need to know this class exists.
public class ScoreManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameBoard board;

    [Header("UI References")]
    [SerializeField] private Text scoreText;

    void OnEnable()
    {
        if (board == null)
        {
            Debug.LogError("ScoreManager has no GameBoard assigned, so the score will not show.", this);
            return;
        }
        board.ScoreChanged += ShowScore;
    }

    void OnDisable()
    {
        if (board != null) board.ScoreChanged -= ShowScore;
    }

    public void ShowScore(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + score;
        }
    }
}
