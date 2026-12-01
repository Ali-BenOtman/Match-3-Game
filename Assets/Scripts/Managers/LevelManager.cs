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
            LoadLevel(0);
        }
    }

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
        MoveManager.Instance.SetTargetScore(currentLevel.targetScore);
        MoveManager.Instance.SetMaxMoves(currentLevel.movesAllowed);
        GameManager.Instance.SetStarThreshold(
            currentLevel.oneStarScore,
            currentLevel.twoStarScore,
            currentLevel.threeStarScore
        );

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