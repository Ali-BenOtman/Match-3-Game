using UnityEngine;
using UnityEngine.UI;

// MoveManager.cs
// Only shows the moves left. Moves, goals and win/lose live in Match3.Core (Match3Game). It listens to the
// board's MovesChanged event, so the board does not need to know this class exists.
public class MoveManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameBoard board;

    [Header("UI References")]
    [SerializeField] private Text movesText;

    void OnEnable()
    {
        if (board == null)
        {
            Debug.LogError("MoveManager has no GameBoard assigned, so the moves will not show.", this);
            return;
        }
        board.MovesChanged += ShowMoves;
    }

    void OnDisable()
    {
        if (board != null) board.MovesChanged -= ShowMoves;
    }

    public void ShowMoves(int movesLeft)
    {
        if (movesText != null)
        {
            movesText.text = "Moves: " + movesLeft;
        }
    }
}
