using Match3.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// KeyboardHubController.cs
// The hub screen: shows the keyboard being rebuilt, the keycap count, the "Build" button for the next task
// and the Play button. It loads the saved progress when the scene opens and saves after every change.
public class KeyboardHubController : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private ProgressionConfig config;

    [Header("Keyboard")]
    [SerializeField] private KeyboardView keyboard;

    [Header("Texts")]
    [SerializeField] private TMP_Text chapterTitleText;
    [SerializeField] private TMP_Text starsText;

    [Header("Build button")]
    [SerializeField] private Button buildButton;
    [SerializeField] private TMP_Text buildButtonText;

    [Header("Play button")]
    [SerializeField] private Button playButton;
    [SerializeField] private TMP_Text playButtonText;
    [SerializeField] private string gameSceneName = "SampleScene";

    [Header("Chapter complete screen")]
    [SerializeField] private GameObject chapterCompletePanel;
    [SerializeField] private TMP_Text chapterCompleteText;
    [SerializeField] private Button continueButton;

    [Header("Chapters screen")]
    [SerializeField] private Button chaptersButton;
    [SerializeField] private ChapterGalleryView chapterGallery;

    private ProgressRepository repository;
    private PlayerProgress progress;
    private bool isBuilding;

    void Start()
    {
        repository = config.CreateRepository();
        progress = repository.Load();

        buildButton.onClick.AddListener(OnBuildClicked);
        playButton.onClick.AddListener(OnPlayClicked);
        continueButton.onClick.AddListener(OnContinueClicked);
        chaptersButton.onClick.AddListener(OnChaptersClicked);

        ShowCurrentChapter();
    }

    // Draws the current chapter's keyboard from scratch and refreshes everything on screen.
    void ShowCurrentChapter()
    {
        keyboard.Build(config.GetChapter(progress.ChapterIndex), progress.TasksDone);
        RefreshUi();
    }

    void RefreshUi()
    {
        ChapterData chapter = config.GetChapter(progress.ChapterIndex);
        int taskCount = chapter.tasks.Length;

        chapterTitleText.text = chapter.chapterName + "  " + progress.TasksDone + "/" + taskCount;
        starsText.text = "Keycaps: " + progress.Keycaps; // starsText keeps its old name: renaming a serialized field would break the Inspector link

        if (progress.IsChapterComplete)
        {
            buildButton.gameObject.SetActive(false);
            ShowChapterComplete();
        }
        else
        {
            ChapterData.BuildTask next = chapter.tasks[progress.TasksDone];
            buildButton.gameObject.SetActive(true);
            buildButtonText.text = "Build: " + next.name + "  (" + next.starCost + (next.starCost == 1 ? " keycap)" : " keycaps)");
            buildButton.interactable = progress.CanBuildNextTask && !isBuilding;
            chapterCompletePanel.SetActive(false);
        }

        playButton.interactable = !isBuilding;
        chaptersButton.interactable = !isBuilding;
        playButtonText.text = progress.NextLevel <= config.PlayableLevelCount
            ? "Play Level " + progress.NextLevel
            : "Play Again";
    }

    void ShowChapterComplete()
    {
        chapterCompletePanel.SetActive(true);
        chapterCompleteText.text = progress.HasNextChapter
            ? config.GetChapter(progress.ChapterIndex).chapterName + " complete!"
            : "Every keyboard is built!";
    }

    void OnBuildClicked()
    {
        int taskIndex = progress.TasksDone;
        if (isBuilding || !progress.BuildNextTask()) return;

        repository.Save(progress);
        isBuilding = true;
        RefreshUi();

        keyboard.PlayTask(taskIndex, OnTaskBuilt);
    }

    void OnTaskBuilt()
    {
        isBuilding = false;
        RefreshUi();
    }

    void OnContinueClicked()
    {
        // After the last keyboard there is nowhere to advance to: just close the screen, so the hub stays usable.
        if (!progress.HasNextChapter)
        {
            chapterCompletePanel.SetActive(false);
            return;
        }
        if (!progress.AdvanceChapter()) return;

        repository.Save(progress);
        chapterCompletePanel.SetActive(false);
        ShowCurrentChapter();
    }

    void OnChaptersClicked()
    {
        chapterGallery.Show(config, progress);
    }

    void OnPlayClicked()
    {
        SceneManager.LoadScene(gameSceneName);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Testing keys, left out of release builds: G gives one keycap (as if the next level was won), K wipes the save.
    void Update()
    {
        if (isBuilding) return;

        if (Input.GetKeyDown(KeyCode.G))
        {
            if (progress.CompleteLevel(progress.NextLevel))
            {
                repository.Save(progress);
                RefreshUi();
            }
        }
        else if (Input.GetKeyDown(KeyCode.K))
        {
            PlayerPrefsProgressStore.Clear();
            progress = repository.Load();
            ShowCurrentChapter();
        }
    }
#endif
}
