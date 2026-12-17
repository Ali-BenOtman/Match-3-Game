using Match3.Core;
using UnityEngine;

// BoardCameraFit.cs
// Put this on the Main Camera. It sizes and places the camera so the whole board fits on any screen
// (phone, tablet, landscape), and does it again whenever the screen size or shape changes.
// The maths lives in Match3.Core.CameraFit so it can be unit tested.
public class BoardCameraFit : MonoBehaviour
{
    [SerializeField] private GameBoard board;
    [SerializeField] private Camera targetCamera;

    [Header("Free space around the board (in board cells)")]
    [Tooltip("Room above the board for the level, moves and goals HUD.")]
    [SerializeField] private float topMargin = 2f;
    [Tooltip("Room below the board.")]
    [SerializeField] private float bottomMargin = 1.5f;
    [Tooltip("Room on the left and on the right of the board.")]
    [SerializeField] private float sideMargin = 0.5f;

    private int lastScreenWidth;
    private int lastScreenHeight;

    void Start()
    {
        Apply();
    }

    // Only does work when the window or device orientation actually changed.
    void Update()
    {
        if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
        {
            Apply();
        }
    }

    void Apply()
    {
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
        if (lastScreenHeight <= 0) return;

        float aspect = (float)lastScreenWidth / lastScreenHeight;
        CameraFit.Result fit = CameraFit.Compute(board.width, board.height, aspect, topMargin, bottomMargin, sideMargin);

        targetCamera.orthographicSize = fit.OrthoSize;
        Transform t = targetCamera.transform;
        t.position = new Vector3(fit.CenterX, fit.CenterY, t.position.z);
    }
}
