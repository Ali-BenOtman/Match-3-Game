using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// KeyView.cs
// One key on the keyboard. While the key is missing only its dark slot shows. Once it is built the keycap
// appears with a small pop, and pressing it makes the cap sink (and tells the keyboard to play the click).
// Sliding a held finger or mouse across the keyboard presses each key it passes over.
// Prefab layout:  Key (Image = the slot, this script)  >  Cap (Image)  >  Label (Text)
public class KeyView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image socketImage;
    [SerializeField] private RectTransform cap;
    [SerializeField] private Image capImage;
    [SerializeField] private TMP_Text label;
    [Tooltip("How far the cap sinks when pressed, in canvas units")]
    [SerializeField] private float pressDepth = 6f;

    public event System.Action<KeyView> Pressed;
    public bool IsPlaced { get; private set; }

    private Vector2 capRestPosition;

    void Awake()
    {
        capRestPosition = cap.anchoredPosition;
    }

    public void Setup(string text, Color capColor, Color labelColor, Color socketColor)
    {
        label.text = text;
        label.color = labelColor;
        capImage.color = capColor;
        socketImage.color = socketColor;
    }

    // Shows the keycap or just the empty slot, with no animation (used when the hub opens).
    public void SetPlaced(bool placed)
    {
        IsPlaced = placed;
        cap.gameObject.SetActive(placed);
        cap.localScale = Vector3.one;
        cap.anchoredPosition = capRestPosition;
    }

    // Builds the key with a small pop-in.
    public void Place()
    {
        SetPlaced(true);
        StartCoroutine(PopIn());
    }

    IEnumerator PopIn()
    {
        const float duration = 0.2f;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = Mathf.Clamp01(t);
            // grows from small to full size, overshooting a little in the middle
            float scale = Mathf.Lerp(0.2f, 1f, k) + 0.15f * Mathf.Sin(k * Mathf.PI);
            cap.localScale = Vector3.one * scale;
            yield return null;
        }
        cap.localScale = Vector3.one;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Press();
    }

    // Sliding onto a key with the button (or finger) already down presses it.
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Input.GetMouseButton(0)) Press();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Release();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Release();
    }

    // A screen closed while a key was down must not leave it sunk.
    void OnDisable()
    {
        Release();
    }

    void Press()
    {
        if (!IsPlaced) return;

        cap.anchoredPosition = capRestPosition + Vector2.down * pressDepth;
        if (Pressed != null) Pressed(this);
        StartCoroutine(ReleaseWhenLetGo());
    }

    // Unity only sends "pointer up" to the key where the press started, so a key reached by sliding watches for it.
    IEnumerator ReleaseWhenLetGo()
    {
        while (Input.GetMouseButton(0)) yield return null;
        Release();
    }

    void Release()
    {
        cap.anchoredPosition = capRestPosition;
    }
}
