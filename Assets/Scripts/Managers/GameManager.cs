using Match3.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;


public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Board")]
    [Tooltip("The board raises LevelWon and LevelLost; this class shows the panels. Also the source of the final score.")]
    [SerializeField] private GameBoard board;

    [Header("UI Refrences")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Text finalScoreText;
    [SerializeField] private Button restartButton;

    [Header("Win UI References")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private Text starsText;
    [SerializeField] private Text winScoreText;
    [SerializeField] private Button nextLevelButton;

    [Header("Victory Panel")]
    [SerializeField] private GameObject victoryPanel;

    [Header("Progression")]
    [Tooltip("The same ProgressionConfig asset the keyboard hub uses. A win is saved through it.")]
    [SerializeField] private ProgressionConfig progressionConfig;
    [Tooltip("Scene the Continue button on the win panel goes to")]
    [SerializeField] private string hubSceneName = "KeyboardHub";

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

    void OnEnable()
    {
        if (board == null)
        {
            Debug.LogError("GameManager has no GameBoard assigned, so the win and lose panels will not show.", this);
            return;
        }
        board.LevelWon += ShowWinScreen;
        board.LevelLost += ShowGameOver;
    }

    void OnDisable()
    {
        if (board == null) return;
        board.LevelWon -= ShowWinScreen;
        board.LevelLost -= ShowGameOver;
    }

    void Start()
    {
        // Hide game over panel at start
        gameOverPanel.SetActive(false);
        winPanel.SetActive(false);

        //Set up restart button 
        restartButton.onClick.AddListener(RestartGame);
        nextLevelButton.onClick.AddListener(LoadNextLevel);
    }
    public void ShowGameOver()
    {
        //Get Final score

        int finalScore = board.Score;

        //Update UI
        finalScoreText.text = "Final Score: " + finalScore;

        //Show Panel
        gameOverPanel.SetActive(true);

        Debug.Log("Game OVer!! Final Score: " + finalScore);
    }

    public void ShowWinScreen()
    {
        bool earnedKeycap = RecordLevelWon();

        // Score and the 1 to 3 star rating come from the core (the score includes the leftover-moves bonus).
        // The keycap is the separate build currency: only a first win of the next level gives one.
        int finalScore = board.Score;
        int stars = board.Stars;

        winScoreText.text = "Final Score: " + finalScore;
        // starsText keeps its old name: renaming a serialized field would break the Inspector link
        starsText.text = GetStarString(stars) + "\n" + (earnedKeycap ? "+1 Keycap" : "Replay: no keycap");

        gameOverPanel.SetActive(false);
        winPanel.SetActive(true);
    }

    string GetStarString(int stars)
    {
        switch (stars)
        {
            case 3: return "★★★";
            case 2: return "★★☆";
            case 1: return "★☆☆";
            default: return "☆☆☆";
        }
    }

    

    //Full restart (reloads scene) - for the actual restart button
    public void RestartGame()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    //Hides the end-of-level panels for the next level. LevelManager starts the new level on the board.
    public void ResetGameState()
    {
        gameOverPanel.SetActive(false);
        winPanel.SetActive(false);
    }

    // Saves the win. The first win of the next level gives a keycap; replays and test levels give nothing.
    // Returns true when a keycap was earned.
    bool RecordLevelWon()
    {
        if (progressionConfig == null)
        {
            Debug.LogWarning("GameManager has no ProgressionConfig, so this win is not saved.");
            return false;
        }

        ProgressRepository repository = progressionConfig.CreateRepository();
        PlayerProgress progress = repository.Load();
        if (progress.CompleteLevel(LevelManager.Instance.GetCurrentLevelNumber()))
        {
            repository.Save(progress);
            return true;
        }
        return false;
    }

    // The win panel's button: back to the keyboard hub to spend the keycap.
    void LoadNextLevel()
    {
        LeaveGameFor(hubSceneName);
    }

    public void ShowAllLevelsComplete()
    {
        Debug.Log("All levels complete!");

        // Hide the win panel (we don't need it for final victory)
        

        // Show the special victory panel
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
        else
        {
            // Fallback: If you haven't created VictoryPanel yet, use WinPanel
            winScoreText.text = "ALL LEVELS COMPLETE! Final Score: " + board.Score;
            starsText.text = "🎉 YAAAY! 🎉";
            winPanel.SetActive(true);
            // Hide next level button since there are no more levels
            nextLevelButton.gameObject.SetActive(false);
        }
    }


    public void ReturnToMainMenu()
    {
        Debug.Log("Returning to Main Menu...");
        LeaveGameFor("MainMenu");
    }

    void LeaveGameFor(string sceneName)
    {
        //Reseting the time scale in case the game was paused
        Time.timeScale = 1f;

        //Destroys LevelManager so it starts fresh (and re-reads the saved progress) next time
        if (LevelManager.Instance != null)
        {
            Destroy(LevelManager.Instance.gameObject);
        }

        SceneManager.LoadScene(sceneName);
    }

    
}
