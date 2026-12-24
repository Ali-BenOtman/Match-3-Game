using UnityEngine;
using UnityEngine.UI;

// PauseMenu.cs
// Opens and closes the pause menu and freezes the game while it is open (time scale 0 stops
// animations and waits; InputManager ignores the board). Home is wired to GameManager.ReturnToMainMenu.
// Put it on an object that is always active, not on the menu itself.
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [Tooltip("The pause menu's root object, which starts inactive")]
    [SerializeField] private GameObject menu;

    void Start()
    {
        pauseButton.onClick.AddListener(() => SetPaused(true));
        resumeButton.onClick.AddListener(() => SetPaused(false));
    }

    void SetPaused(bool paused)
    {
        menu.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
    }

    // Never leave the next scene frozen.
    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
