using UnityEngine;
using UnityEngine.UI;

public class ScoreManager : MonoBehaviour
{
    // Only one score manager exists
    public static ScoreManager Instance;

    [Header("Score Settings")]
    [SerializeField] private int pointsPerTile = 10;

    // Extra score per cascade round, in percent. With 50: the first chain
    // reaction scores +50%, the second +100%, and so on.
    [SerializeField] private int cascadeBonusPercent = 50;

    [Header("UI References")]
    [SerializeField] private Text scoreText;

    private int currentScore = 0;
    private int highestCascade = 0;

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
        UpdateScoreUI();
    }

    // cascadeLevel is 0 for the player's own match, 1 for the first
    // chain reaction, 2 for the second, and so on.
    public void AddScore(int tilesMatched, int cascadeLevel = 0)
    {
        int basePoints = tilesMatched * pointsPerTile;
        int bonus = basePoints * cascadeBonusPercent * cascadeLevel / 100;

        currentScore += basePoints + bonus;
        highestCascade = Mathf.Max(highestCascade, cascadeLevel);

        UpdateScoreUI();
    }

    public int GetScore()
    {
        return currentScore;
    }

    public int GetHighestCascade()
    {
        return highestCascade;
    }

    // Reset score (for new game)
    public void ResetScore()
    {
        currentScore = 0;
        highestCascade = 0;
        UpdateScoreUI();
    }

    void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + currentScore;
        }
    }
}
