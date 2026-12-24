using UnityEngine;

// InputManager.cs
// Turns mouse drags into swap requests. The board decides if the swap is allowed.
public class InputManager : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private float minDragDistance = 0.3f;

    [Header("References")]
    [SerializeField] private GameBoard gameBoard;

    private Tile selectedTile;
    private Camera mainCamera;

    void Start()
    {
        if (gameBoard == null) Debug.LogError("InputManager has no GameBoard assigned, so input is disabled.", this);
        mainCamera = Camera.main;
    }

    void Update()
    {
        if (gameBoard == null) return;

        // Ignore input while the game is paused, the board is animating or the level is over
        if (Time.timeScale == 0f || gameBoard.IsBusy || gameBoard.IsLevelOver)
        {
            selectedTile = null;
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            selectedTile = GetTileAtMousePosition();
        }

        if (Input.GetMouseButtonUp(0) && selectedTile != null)
        {
            TrySwapInDragDirection();
            selectedTile = null;
        }
    }

    // Swaps the pressed tile with its neighbour in the direction of the drag.
    void TrySwapInDragDirection()
    {
        Vector2 delta = GetMouseWorldPosition() - (Vector2)selectedTile.transform.position;
        if (delta.magnitude < minDragDistance) return;

        int dCol = 0;
        int dRow = 0;

        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
        {
            dCol = delta.x > 0 ? 1 : -1;
        }
        else
        {
            dRow = delta.y > 0 ? 1 : -1;
        }

        Tile target = gameBoard.GetTileAt(selectedTile.col + dCol, selectedTile.row + dRow);
        if (target != null)
        {
            gameBoard.TrySwap(selectedTile, target);
        }
    }

    Vector2 GetMouseWorldPosition()
    {
        Vector3 p = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        return new Vector2(p.x, p.y);
    }

    Tile GetTileAtMousePosition()
    {
        RaycastHit2D hit = Physics2D.Raycast(GetMouseWorldPosition(), Vector2.zero);

        if (hit.collider != null)
        {
            return hit.collider.GetComponent<Tile>();
        }

        return null;
    }
}
