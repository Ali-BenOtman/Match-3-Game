using System;
using Match3.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ChapterGalleryView.cs
// The "Chapters" screen of the hub: every keyboard at once, as far as the player has built it,
// with clickable keys. It only shows progress and never changes it.
// Put it on the screen's root object, which starts inactive.
public class ChapterGalleryView : MonoBehaviour
{
    [Serializable]
    private struct Entry
    {
        public TMP_Text title;
        public KeyboardView keyboard;
    }

    [Tooltip("One entry per chapter, in chapter order")]
    [SerializeField] private Entry[] entries;
    [SerializeField] private Button closeButton;

    void Awake()
    {
        closeButton.onClick.AddListener(Hide);
    }

    public void Show(ProgressionConfig config, PlayerProgress progress)
    {
        gameObject.SetActive(true);

        for (int i = 0; i < entries.Length && i < config.ChapterCount; i++)
        {
            ChapterData chapter = config.GetChapter(i);
            int done = progress.TasksDoneIn(i);

            entries[i].title.text = i > progress.ChapterIndex
                ? chapter.chapterName + "  (locked)"
                : chapter.chapterName + "  " + done + "/" + chapter.tasks.Length;
            entries[i].keyboard.Build(chapter, done);
        }
    }

    void Hide()
    {
        gameObject.SetActive(false);
    }
}
