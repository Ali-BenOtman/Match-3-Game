using UnityEngine;

// MusicPlayer.cs
// Loops the background music and follows the Music slider.
// It lives in the MainMenu scene and survives scene changes, so the track does not restart
// between the menu, the hub and the levels. Nothing loads MainMenu a second time, so there is
// only ever one of these and it needs no static instance.
public class MusicPlayer : MonoBehaviour
{
    [Tooltip("Give it the music clip and turn Play On Awake off.")]
    [SerializeField] private AudioSource audioSource;
    [Tooltip("How loud the music is with the Music slider at full, so it sits under the key clicks.")]
    [SerializeField, Range(0f, 1f)] private float fullVolume = 0.5f;

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        ApplyVolume();
        audioSource.loop = true;
        audioSource.Play();
    }

    // Read every frame so that dragging the slider is heard at once.
    void Update()
    {
        ApplyVolume();
    }

    void ApplyVolume()
    {
        audioSource.volume = GameSettings.MusicVolume * fullVolume;
    }
}
