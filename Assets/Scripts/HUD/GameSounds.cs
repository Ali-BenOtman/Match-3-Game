using Match3.Core;
using UnityEngine;

// GameSounds.cs
// Plays the game scene's sound effects when the board says something happened.
// A good swap is silent on purpose, so the match sound stands out. An empty clip field plays nothing.
public class GameSounds : MonoBehaviour
{
    [SerializeField] private GameBoard board;
    [Tooltip("Turn Play On Awake off on it.")]
    [SerializeField] private AudioSource audioSource;

    [Header("Board")]
    [SerializeField] private AudioClip matchClip;
    [Tooltip("A swap that makes no match and bounces back")]
    [SerializeField] private AudioClip rejectedSwapClip;

    [Header("Special pieces")]
    [Tooltip("Row and column rockets")]
    [SerializeField] private AudioClip rocketClip;
    [SerializeField] private AudioClip bombClip;
    [SerializeField] private AudioClip colorBombClip;

    [Header("End of level")]
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip loseClip;

    void OnEnable()
    {
        board.PiecesCleared += PlayMatch;
        board.SwapRejected += PlayRejectedSwap;
        board.SpecialFired += PlaySpecial;
        board.LevelWon += PlayWin;
        board.LevelLost += PlayLose;
    }

    void OnDisable()
    {
        board.PiecesCleared -= PlayMatch;
        board.SwapRejected -= PlayRejectedSwap;
        board.SpecialFired -= PlaySpecial;
        board.LevelWon -= PlayWin;
        board.LevelLost -= PlayLose;
    }

    void PlayMatch()
    {
        Play(matchClip);
    }

    void PlayRejectedSwap()
    {
        Play(rejectedSwapClip);
    }

    void PlaySpecial(SpecialKind kind)
    {
        switch (kind)
        {
            case SpecialKind.RocketRow:
            case SpecialKind.RocketColumn:
                Play(rocketClip);
                break;
            case SpecialKind.Bomb:
                Play(bombClip);
                break;
            case SpecialKind.ColorBomb:
                Play(colorBombClip);
                break;
        }
    }

    void PlayWin()
    {
        Play(winClip);
    }

    void PlayLose()
    {
        Play(loseClip);
    }

    void Play(AudioClip clip)
    {
        if (clip != null) audioSource.PlayOneShot(clip, GameSettings.SoundVolume);
    }
}
