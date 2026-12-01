using UnityEngine;

public class InputManager : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private float minDragDistance = 0.3f;

    private Tile selectedTile;
    private TileSwapper tileSwapper;
    private GameBoard gameBoard;
    private Camera mainCamera;

    void Start()
    {
        tileSwapper = GetComponent<TileSwapper>();
        gameBoard = GameBoard.Instance;
        mainCamera = Camera.main;
    }

    void Update()
    {
        if (tileSwapper == null || gameBoard == null) return;

        // Ignore input while the board is resolving or the level is over
        if (tileSwapper.IsBusy || MoveManager.Instance.IsLevelEnded)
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
    // More forgiving than requiring the release point to be exactly on the
    // neighbouring tile.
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
            tileSwapper.TrySwapTiles(selectedTile, target);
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
