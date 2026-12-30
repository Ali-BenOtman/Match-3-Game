using UnityEngine;

// ButtonSoundPlayer.cs
// Plays a random keyboard click whenever a button with ButtonSound is pressed.
// Like MusicPlayer it lives in the MainMenu scene and survives scene changes, so a button that loads
// another scene does not cut off its own click.
public class ButtonSoundPlayer : MonoBehaviour
{
    [Tooltip("Turn Play On Awake off on it.")]
    [SerializeField] private AudioSource audioSource;
    [Tooltip("One of these is picked at random for each press")]
    [SerializeField] private AudioClip[] clicks;
    [Tooltip("Each click is played at a random pitch in this range")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.94f, 1.06f);

    private KeyClicker clicker;

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        clicker = new KeyClicker(audioSource);
    }

    void OnEnable()
    {
        ButtonSound.Pressed += PlayClick;
    }

    void OnDisable()
    {
        ButtonSound.Pressed -= PlayClick;
    }

    void PlayClick()
    {
        if (clicks.Length == 0) return;
        clicker.Play(clicks[Random.Range(0, clicks.Length)], pitchRange);
    }
}
