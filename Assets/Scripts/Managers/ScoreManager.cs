using UnityEngine;
using UnityEngine.UI;

// ScoreManager.cs
// Only shows the score now. Scoring rules live in Match3.Core (ScoreRules), and the board tells this
// class what to display.
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance;

    [Header("UI References")]
    [SerializeField] private Text scoreText;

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

    public void ShowScore(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + score;
        }
    }
}
