using System.Collections;
using System.Collections.Generic;
using Match3.Core;
using UnityEngine;
using UnityEngine.UI;

// KeyboardView.cs
// Draws one keyboard from a ChapterData: the body, and a KeyView for every key of the shared layout.
// Shows which keys are built, plays the "build task" animation, and plays the click when a key is pressed.
public class KeyboardView : MonoBehaviour
{
    [Header("Scene references")]
    [Tooltip("Empty RectTransform the keys are created inside. The script sizes it itself.")]
    [SerializeField] private RectTransform keysRoot;
    [Tooltip("The key prefab (a KeyView)")]
    [SerializeField] private KeyView keyPrefab;
    [Tooltip("The image behind the keys that is the keyboard body")]
    [SerializeField] private Image caseImage;
    [Tooltip("Plays the key clicks. Turn Play On Awake off on it.")]
    [SerializeField] private AudioSource audioSource;

    [Header("Settings")]
    [Tooltip("Size of one key unit in canvas units. 15 units make the width of the keyboard.")]
    [SerializeField] private float unitSize = 64f;
    [Tooltip("Seconds between keys appearing while a task is built")]
    [SerializeField] private float secondsBetweenKeys = 0.04f;
    [Tooltip("Each click is played at a random pitch in this range, so repeated presses do not sound identical")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.94f, 1.06f);

    private readonly List<KeyView>[] rowKeys = new List<KeyView>[KeyboardLayout.RowCount];
    private ChapterData chapter;
    private AudioClip clip;
    private AudioClip generatedClip;

    // Clicks take turns on several audio sources: changing one source's pitch would also bend the click
    // it is still playing, which is audible when sliding quickly across the keys.
    private const int VoiceCount = 6;
    private AudioSource[] voices;
    private int nextVoice;

    // Creates the keys for this chapter and shows the first tasksDone tasks as already built.
    public void Build(ChapterData chapterData, int tasksDone)
    {
        chapter = chapterData;
        ClearKeys();

        keysRoot.sizeDelta = new Vector2(KeyboardLayout.RowWidth * unitSize, KeyboardLayout.RowCount * unitSize);

        for (int row = 0; row < KeyboardLayout.RowCount; row++)
        {
            rowKeys[row] = new List<KeyView>();
            float x = 0f;

            foreach (KeySpec spec in KeyboardLayout.GetRow(row))
            {
                KeyView key = Instantiate(keyPrefab, keysRoot);

                RectTransform rect = (RectTransform)key.transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(x * unitSize, -row * unitSize);
                rect.sizeDelta = new Vector2(spec.Width * unitSize, unitSize);

                key.Setup(spec.Label, chapter.keycapColor, chapter.keyLabelColor, chapter.socketColor);
                key.Pressed += OnKeyPressed;
                rowKeys[row].Add(key);

                x += spec.Width;
            }
        }

        PrepareClip();
        ShowBuilt(tasksDone);
    }

    // Instantly shows the first tasksDone tasks as built and the rest as empty slots.
    public void ShowBuilt(int tasksDone)
    {
        foreach (List<KeyView> keys in rowKeys)
        {
            foreach (KeyView key in keys) key.SetPlaced(false);
        }

        for (int task = 0; task < tasksDone && task < chapter.tasks.Length; task++)
        {
            foreach (int row in ValidRows(chapter.tasks[task]))
            {
                foreach (KeyView key in rowKeys[row]) key.SetPlaced(true);
            }
        }

        caseImage.color = tasksDone >= 1 ? chapter.caseColor : chapter.caseBrokenColor;
    }

    // Animates building one task: the keys appear one by one, each with a click.
    // The first task also repairs the keyboard body. onDone is called when the animation ends.
    public void PlayTask(int taskIndex, System.Action onDone)
    {
        StartCoroutine(PlayTaskRoutine(taskIndex, onDone));
    }

    IEnumerator PlayTaskRoutine(int taskIndex, System.Action onDone)
    {
        if (taskIndex == 0)
        {
            caseImage.color = chapter.caseColor;
            PlayClick();
            yield return new WaitForSeconds(0.25f);
        }

        foreach (int row in ValidRows(chapter.tasks[taskIndex]))
        {
            foreach (KeyView key in rowKeys[row])
            {
                key.Place();
                PlayClick();
                yield return new WaitForSeconds(secondsBetweenKeys);
            }
        }

        yield return new WaitForSeconds(0.3f);
        if (onDone != null) onDone();
    }

    void OnKeyPressed(KeyView key)
    {
        PlayClick();
    }

    void PlayClick()
    {
        if (clip == null) return;
        if (voices == null) CreateVoices();

        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        voice.pitch = Random.Range(pitchRange.x, pitchRange.y);
        voice.PlayOneShot(clip, GameSettings.SoundVolume);
    }

    // The source set in the Inspector plus copies of it.
    void CreateVoices()
    {
        voices = new AudioSource[VoiceCount];
        voices[0] = audioSource;
        for (int i = 1; i < voices.Length; i++)
        {
            AudioSource copy = audioSource.gameObject.AddComponent<AudioSource>();
            copy.playOnAwake = false;
            copy.volume = audioSource.volume;
            copy.spatialBlend = audioSource.spatialBlend;
            copy.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
            voices[i] = copy;
        }
    }

    // Uses the chapter's real clip, or a generated placeholder click when there is none.
    void PrepareClip()
    {
        if (generatedClip != null) Destroy(generatedClip);
        generatedClip = null;

        if (chapter.keyClick != null)
        {
            clip = chapter.keyClick;
            return;
        }

        const int sampleRate = 44100;
        float[] samples = ClickSynth.Generate(sampleRate, chapter.placeholderToneHz, chapter.placeholderDecay,
            chapter.placeholderNoise, chapter.placeholderLength, 1);

        generatedClip = AudioClip.Create(chapter.chapterName + " placeholder click", samples.Length, 1, sampleRate, false);
        generatedClip.SetData(samples, 0);
        clip = generatedClip;
    }

    void ClearKeys()
    {
        for (int i = keysRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(keysRoot.GetChild(i).gameObject);
        }
        for (int row = 0; row < rowKeys.Length; row++) rowKeys[row] = new List<KeyView>();
    }

    // The task's row numbers that really exist (a bad number in the data is skipped, not a crash).
    static IEnumerable<int> ValidRows(ChapterData.BuildTask task)
    {
        if (task.keyRows == null) yield break;
        foreach (int row in task.keyRows)
        {
            if (row >= 0 && row < KeyboardLayout.RowCount) yield return row;
        }
    }

    void OnDestroy()
    {
        if (generatedClip != null) Destroy(generatedClip);
    }
}
