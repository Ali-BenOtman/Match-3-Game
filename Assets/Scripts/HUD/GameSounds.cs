using Match3.Core;
using UnityEngine;

// GameSounds.cs
// Plays the game scene's sound effects when the board says something happened.
// Drop real clips into the two clip fields; while they are empty a sound is generated from maths.
public class GameSounds : MonoBehaviour
{
    [SerializeField] private GameBoard board;
    [Tooltip("Turn Play On Awake off on it.")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip swapClip;
    [SerializeField] private AudioClip matchClip;

    private AudioClip swap;
    private AudioClip match;

    void Awake()
    {
        swap = swapClip != null ? swapClip : Generate("swap", 520f, 0.03f, 0.2f, 0.1f);
        match = matchClip != null ? matchClip : Generate("match", 880f, 0.06f, 0.05f, 0.2f);
    }

    void OnEnable()
    {
        board.PiecesSwapped += PlaySwap;
        board.PiecesCleared += PlayMatch;
    }

    void OnDisable()
    {
        board.PiecesSwapped -= PlaySwap;
        board.PiecesCleared -= PlayMatch;
    }

    void PlaySwap()
    {
        audioSource.PlayOneShot(swap, GameSettings.SoundVolume);
    }

    void PlayMatch()
    {
        audioSource.PlayOneShot(match, GameSettings.SoundVolume);
    }

    static AudioClip Generate(string name, float toneHz, float decay, float noise, float length)
    {
        const int sampleRate = 44100;
        float[] samples = ClickSynth.Generate(sampleRate, toneHz, decay, noise, length, 1);

        AudioClip clip = AudioClip.Create("placeholder " + name, samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
