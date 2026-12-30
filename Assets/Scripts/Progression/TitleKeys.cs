using UnityEngine;

// TitleKeys.cs
// The game's name on the main menu, spelled with keys that press and click like the ones in the hub.
// The keys are placed in the scene; this only switches them on and plays the sound.
public class TitleKeys : MonoBehaviour
{
    [SerializeField] private KeyView[] keys;
    [Tooltip("Plays the key clicks. Turn Play On Awake off on it.")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip click;
    [Tooltip("Each click is played at a random pitch in this range")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.94f, 1.06f);

    private KeyClicker clicker;

    void Start()
    {
        clicker = new KeyClicker(audioSource);

        foreach (KeyView key in keys)
        {
            // A key only reacts once it is placed. Its letter and colours are set in the scene.
            key.SetPlaced(true);
            key.Pressed += OnKeyPressed;
        }
    }

    void OnKeyPressed(KeyView key)
    {
        clicker.Play(click, pitchRange);
    }
}
