using UnityEngine;
using UnityEngine.UI;

// MoveManager.cs
// Only shows the moves left now. Moves, goals and win/lose live in Match3.Core (Match3Game).
public class MoveManager : MonoBehaviour
{
    public static MoveManager Instance;

    [Header("UI References")]
    [SerializeField] private Text movesText;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void ShowMoves(int movesLeft)
    {
        if (movesText != null)
        {
            movesText.text = "Moves: " + movesLeft;
        }
    }
}
