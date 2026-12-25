using Match3.Core;
using TMPro;
using UnityEngine;

// LevelManager.cs
// Picks which level is played and tells the board to start it. It is an ordinary scene object: the board and the
// level text are serialized references, and nothing needs to survive a scene reload (restarting a level just starts it again).
public class LevelManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameBoard board;

    [Header("Level Settings")]
    [SerializeField] private LevelData[] allLevels;

    [Header("UI References")]
    [SerializeField] private TMP_Text levelText;

    [Header("Progression")]
    [Tooltip("The same ProgressionConfig asset the keyboard hub uses. The game starts on the player's next unplayed level.")]
    [SerializeField] private ProgressionConfig progressionConfig;

    [Header("Testing")]
    [Tooltip("Which level the game starts on, as a position in the list above. Leave at 0 for normal play (then the saved progress decides).")]
    [SerializeField] private int startLevelIndex = 0;

    private LevelData currentLevel;
    private int currentLevelIndex = 0;

    void Start()
    {
        if (board == null)
        {
            Debug.LogError("LevelManager has no GameBoard assigned, so no level can start.", this);
            return;
        }

        LoadLevel(PickStartLevelIndex());
    }

    // The testing override wins. Then the level tapped on the hub's level map. Otherwise the level whose number
    // is the player's next level to play (once every level is won, the last playable level can be replayed).
    int PickStartLevelIndex()
    {
        if (startLevelIndex > 0 || progressionConfig == null)
        {
            return Mathf.Clamp(startLevelIndex, 0, allLevels.Length - 1);
        }

        PlayerProgress progress = progressionConfig.CreateRepository().Load();
        int levelNumber = Mathf.Min(progress.NextLevel, progressionConfig.PlayableLevelCount);

        int chosen = ChosenLevel.Take();
        if (progress.IsLevelUnlocked(chosen)) levelNumber = chosen;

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
    }
#endif

    public void LoadLevel(int levelIndex)
    {
        if (levelIndex < 0 || levelIndex >= allLevels.Length) return;

        currentLevelIndex = levelIndex;
        currentLevel = allLevels[levelIndex];
        Debug.Log("Loading " + currentLevel.levelName);

        // The board builds a fresh game from this level's data (moves, goals, star scores)
        board.StartLevel(currentLevel);

        if (levelText != null) levelText.text = "Level " + currentLevel.levelNumber;
    }

    /// <summary>Starts the current level over, in place (no scene reload).</summary>
    public void RestartLevel()
    {
        LoadLevel(currentLevelIndex);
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
