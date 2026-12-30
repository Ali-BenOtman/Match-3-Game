using Match3.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;


// GameManager.cs
// The end-of-level panels. It listens to the board (LevelStarted, WinDecided, LevelWon, LevelLost), saves a win
// through the progression as soon as it is decided, and leads the player back to the hub. It is an ordinary scene object.
public class GameManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The board raises LevelStarted, WinDecided, LevelWon and LevelLost; this class saves wins and shows or hides the panels. Also the source of the final score.")]
    [SerializeField] private GameBoard board;
    [Tooltip("Tells which level was played (to save a win) and restarts it.")]
    [SerializeField] private LevelManager levelManager;

    [Header("UI Refrences")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private Button restartButton;

    [Header("Win UI References")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private TMP_Text starsText;
    [SerializeField] private TMP_Text winScoreText;
    [SerializeField] private Button nextLevelButton;

    [Header("Progression")]
    [Tooltip("The same ProgressionConfig asset the keyboard hub uses. A win is saved through it.")]
    [SerializeField] private ProgressionConfig progressionConfig;
    [Tooltip("Scene the Continue, Main Menu and Home buttons go to")]
    [SerializeField] private string hubSceneName = "KeyboardHub";

    private bool earnedKeycap; // set when the win is saved, shown later on the win panel

    void OnEnable()
    {
        if (board == null)
        {
            Debug.LogError("GameManager has no GameBoard assigned, so the win and lose panels will not show.", this);
            return;
        }
        board.LevelStarted += HidePanels;
        board.WinDecided += SaveWin;
        board.LevelWon += ShowWinScreen;
        board.LevelLost += ShowGameOver;
    }

    void OnDisable()
    {
        if (board == null) return;
        board.LevelStarted -= HidePanels;
        board.WinDecided -= SaveWin;
        board.LevelWon -= ShowWinScreen;
        board.LevelLost -= ShowGameOver;
    }

    void Start()
    {
        if (levelManager == null) Debug.LogError("GameManager has no LevelManager assigned, so wins cannot be saved and Restart will not work.", this);

        // Hide game over panel at start
        gameOverPanel.SetActive(false);
        winPanel.SetActive(false);

        //Set up the buttons
        restartButton.onClick.AddListener(RestartGame);
        nextLevelButton.onClick.AddListener(ContinueToHub);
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

    // Runs before the winning turn is animated, so leaving during the animation cannot lose the keycap
    void SaveWin()
    {
        earnedKeycap = RecordLevelWon();
    }

    public void ShowWinScreen()
    {
        // Score and the 1 to 3 star rating come from the core (the score includes the leftover-moves bonus).
        // The keycap is the separate build currency: only a first win of the next level gives one.
        int finalScore = board.Score;
        int stars = board.Stars;

        winScoreText.text = "Final Score: " + finalScore;
        // starsText keeps its old name: renaming a serialized field would break the Inspector link
        // Words, not star symbols: the default TextMeshPro font has no star glyph
        starsText.text = "Stars: " + stars + " / " + PlayerProgress.MaxStars + "\n" + (earnedKeycap ? "+1 Keycap" : "Replay: no keycap");

        gameOverPanel.SetActive(false);
        winPanel.SetActive(true);
    }

    // Restarts the current level in place: the board starts it again, and its LevelStarted event hides the panels.
    void RestartGame()
    {
        if (levelManager != null) levelManager.RestartLevel();
    }

    // Hides the end-of-level panels when a level starts
    void HidePanels()
    {
        gameOverPanel.SetActive(false);
        winPanel.SetActive(false);
    }

    // Saves the win. The first win of the next level gives a keycap; replays and test levels give nothing,
    // but a replay with a better star rating updates the rating.
    // Returns true when a keycap was earned.
    bool RecordLevelWon()
    {
        if (progressionConfig == null)
        {
            Debug.LogWarning("GameManager has no ProgressionConfig, so this win is not saved.");
            return false;
        }
        if (levelManager == null) return false;

        ProgressRepository repository = progressionConfig.CreateRepository();
        PlayerProgress progress = repository.Load();
        int levelNumber = levelManager.GetCurrentLevelNumber();
        bool earnedKeycap = progress.CompleteLevel(levelNumber);
        bool betterStars = progress.RecordStars(levelNumber, board.Stars);
        if (earnedKeycap || betterStars) repository.Save(progress);
        return earnedKeycap;
    }

    // The win panel's button: back to the keyboard hub to spend the keycap.
    void ContinueToHub()
    {
        LeaveGameFor(hubSceneName);
    }

    // Wired to the Main Menu / Home buttons in the Inspector (On Click), so keep the name.
    // For the player the main menu is the keyboard hub.
    public void ReturnToMainMenu()
    {
        LeaveGameFor(hubSceneName);
    }

    void LeaveGameFor(string sceneName)
    {
        //Reseting the time scale in case the game was paused
        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneName);
    }
}
