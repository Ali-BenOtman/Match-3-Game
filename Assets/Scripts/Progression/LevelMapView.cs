using Match3.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// LevelMapView.cs
// The level map of one chapter: a winding path of level buttons, first level at the bottom.
// Won levels can be replayed, the next level is highlighted, later ones are locked.
// Put it on the screen's root object, which starts inactive.
public class LevelMapView : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("Empty RectTransform in the middle of the screen. The level buttons are created inside it.")]
    [SerializeField] private RectTransform nodesRoot;
    [Tooltip("An inactive button with a TextMeshPro child, copied once per level")]
    [SerializeField] private Button levelButtonTemplate;
    [SerializeField] private Button backButton;

    [Header("Settings")]
    [SerializeField] private string gameSceneName = "SampleScene";
    [Tooltip("Vertical distance between two levels on the path")]
    [SerializeField] private float stepHeight = 210f;
    [Tooltip("How far the path swings to the left and right")]
    [SerializeField] private float swingWidth = 240f;
    [SerializeField] private Color wonColor = new Color(0.45f, 0.8f, 0.45f);
    [SerializeField] private Color nextColor = new Color(1f, 0.8f, 0.3f);
    [SerializeField] private Color lockedColor = new Color(0.55f, 0.55f, 0.6f);

    [Header("Stars")]
    [Tooltip("Picture of one star. Left empty, the level button's own picture (a dot) is used.")]
    [SerializeField] private Sprite starSprite;
    [SerializeField] private float starSize = 36f;
    [SerializeField] private Color starColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color missingStarColor = new Color(0.35f, 0.35f, 0.4f);

    void Awake()
    {
        backButton.onClick.AddListener(Hide);
    }

    public void Show(ProgressionConfig config, int chapterIndex, PlayerProgress progress)
    {
        gameObject.SetActive(true);
        titleText.text = config.GetChapter(chapterIndex).chapterName;

        for (int i = nodesRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(nodesRoot.GetChild(i).gameObject);
        }

        ProgressionPlan plan = config.BuildPlan();
        int first = plan.FirstLevelOfChapter(chapterIndex);
        int count = plan.LevelCountOfChapter(chapterIndex);

        for (int i = 0; i < count; i++)
        {
            CreateNode(first + i, i, count, progress);
        }
    }

    void CreateNode(int levelNumber, int index, int count, PlayerProgress progress)
    {
        Button node = Instantiate(levelButtonTemplate, nodesRoot);
        node.gameObject.SetActive(true);

        // Middle, right, middle, left, and so on, centred vertically.
        float x = swingWidth * Mathf.Sin(index * Mathf.PI * 0.5f);
        float y = (index - (count - 1) * 0.5f) * stepHeight;
        ((RectTransform)node.transform).anchoredPosition = new Vector2(x, y);

        bool unlocked = progress.IsLevelUnlocked(levelNumber);
        node.interactable = unlocked;
        node.image.color = !unlocked ? lockedColor : levelNumber <= progress.LevelsCompleted ? wonColor : nextColor;
        node.GetComponentInChildren<TMP_Text>().text = levelNumber.ToString();
        node.onClick.AddListener(() => Play(levelNumber));

        if (levelNumber <= progress.LevelsCompleted) CreateStars(node, progress.StarsFor(levelNumber));
    }

    // Three small pictures under a won level, as many of them lit as the player has stars.
    void CreateStars(Button node, int earned)
    {
        for (int i = 0; i < PlayerProgress.MaxStars; i++)
        {
            var star = new GameObject("Star", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)star.transform;
            rect.SetParent(node.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(starSize, starSize);
            rect.anchoredPosition = new Vector2((i - 1) * starSize * 1.2f, -starSize * 0.6f);

            Image image = star.GetComponent<Image>();
            image.sprite = starSprite != null ? starSprite : node.image.sprite;
            image.color = i < earned ? starColor : missingStarColor;
            image.raycastTarget = false;
        }
    }

    void Play(int levelNumber)
    {
        ChosenLevel.Set(levelNumber);
        SceneManager.LoadScene(gameSceneName);
    }

    void Hide()
    {
        gameObject.SetActive(false);
    }
}
