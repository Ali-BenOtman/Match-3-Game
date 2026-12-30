using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ButtonSound.cs
// Put it on a Button to give it the click sound. It only announces the press; ButtonSoundPlayer makes the noise.
// The event is static so that buttons in every scene, and buttons copied at runtime, need no wiring.
[RequireComponent(typeof(Button))]
public class ButtonSound : MonoBehaviour, IPointerDownHandler
{
    public static event Action Pressed;

    private Button button;

    void Awake()
    {
        button = GetComponent<Button>();
    }

    // On press rather than on click, like the keyboard keys. A greyed out button stays silent.
    public void OnPointerDown(PointerEventData eventData)
    {
        if (button.IsInteractable()) Pressed?.Invoke();
    }
}
