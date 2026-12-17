using Match3.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance;

    [Header("Level Settings")]
    [SerializeField] private LevelData[] allLevels;

    [Header("UI References")]
    [SerializeField] private Text levelText;

    [Header("Progression")]
    [Tooltip("The same ProgressionConfig asset the keyboard hub uses. The game starts on the player's next unplayed level.")]
    [SerializeField] private ProgressionConfig progressionConfig;

    [Header("Testing")]
    [Tooltip("Which level the game starts on, as a position in the list above. Leave at 0 for normal play (then the saved progress decides).")]
    [SerializeField] private int startLevelIndex = 0;

    private LevelData currentLevel;
    private int currentLevelIndex = 0;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // When game scene loads, reconnect UI and update it
        if (scene.name == "SampleScene")
        {
            // If levelText wasn't assigned in Inspector, find it
            if (levelText == null)
            {
                GameObject textObj = GameObject.Find("LevelText");
                if (textObj != null)
                {
                    levelText = textObj.GetComponent<Text>();
                    Debug.Log("LevelText found and reconnected!");
                }
                else
                {
                    Debug.LogError("LevelText not found in scene!");
                }
            }

            // Apply current level settings to update UI
            if (currentLevel != null)
            {
                ApplyLevelSettings();
                Debug.Log("Applied settings for: " + currentLevel.levelName);
            }
        }
    }

    void Start()
    {
        if (currentLevel == null)
        {
            LoadLevel(PickStartLevelIndex());
        }
    }

    // The testing override wins. Otherwise the level whose number is the player's next level to play
    // (once every level is won, the last playable level can be replayed).
    int PickStartLevelIndex()
    {
        if (startLevelIndex > 0 || progressionConfig == null)
        {
            return Mathf.Clamp(startLevelIndex, 0, allLevels.Length - 1);
        }

        PlayerProgress progress = progressionConfig.CreateRepository().Load();
        int levelNumber = Mathf.Min(progress.NextLevel, progressionConfig.PlayableLevelCount);

        for (int i = 0; i < allLevels.Length; i++)
        {
            if (allLevels[i].levelNumber == levelNumber) return i;
        }

        Debug.LogWarning("No level with number " + levelNumber + " in the list, starting on the first one.");
        return 0;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Testing keys, left out of release builds: ] next level, [ previous level, R restart this level.
    void Update()
    {
        if (currentLevel == null) return;

        int target = currentLevelIndex;
        if (Input.GetKeyDown(KeyCode.RightBracket)) target++;
        else if (Input.GetKeyDown(KeyCode.LeftBracket)) target--;
        else if (!Input.GetKeyDown(KeyCode.R)) return;

        if (target < 0 || target >= allLevels.Length) return;

        LoadLevel(target);
        if (GameManager.Instance != null) GameManager.Instance.ResetGameState();
    }
#endif

    public void LoadLevel(int levelIndex)
    {
        if (levelIndex >= 0 && levelIndex < allLevels.Length)
        {
            currentLevelIndex = levelIndex;
            currentLevel = allLevels[levelIndex];
            Debug.Log("Loading " + currentLevel.levelName);

            if (levelText != null)
            {
                levelText.text = currentLevel.levelName;
            }

            ApplyLevelSettings();
        }
    }

    void ApplyLevelSettings()
    {
        // The board builds a fresh game from this level's data (moves, goal, star scores)
        if (GameBoard.Instance != null)
        {
            GameBoard.Instance.StartLevel(currentLevel);
        }

        if (levelText != null)
        {
            levelText.text = currentLevel.levelName;
            Debug.Log("UI updated to: " + currentLevel.levelName);
        }
    }

    public void LoadNextLevel()
    {
        int nextLevel = currentLevelIndex + 1;
        if (nextLevel < allLevels.Length)
        {
            LoadLevel(nextLevel);
            GameManager.Instance.ResetGameState();
        }
        else
        {
            Debug.Log("No more levels! You won the game!!!");
            GameManager.Instance.ShowAllLevelsComplete();
        }
    }

    public LevelData GetCurrentLevel()
    {
        return currentLevel;
    }

    public int GetCurrentLevelNumber()
    {
        return currentLevel.levelNumber;
    }
}