using UnityEngine;
using UnityEngine.UI;

// DriftingKeycaps.cs
// A calm moving background: faint keycaps of different sizes drift slowly upwards and turn a little.
// A keycap that leaves the top comes back in from the bottom, so the same few are used forever.
// Put it on an empty UI object that fills the screen, placed before the things it should be behind.
[RequireComponent(typeof(RectTransform))]
public class DriftingKeycaps : MonoBehaviour
{
    [SerializeField] private Sprite keycapSprite;

    [Header("Look")]
    [SerializeField, Range(1, 60)] private int count = 18;
    [Tooltip("Keep it faint: everything else must stay brighter")]
    [SerializeField] private Color color = new Color(1f, 1f, 1f, 0.08f);
    [Tooltip("Smallest and largest keycap, in canvas units (the screen is 1080 wide)")]
    [SerializeField] private Vector2 sizeRange = new Vector2(70f, 230f);

    [Header("Movement")]
    [Tooltip("Slowest and fastest upward speed, in canvas units per second. Larger keys move faster, which looks like depth.")]
    [SerializeField] private Vector2 speedRange = new Vector2(20f, 60f);
    [Tooltip("Fastest turn in degrees per second, either way")]
    [SerializeField] private float maxTurnSpeed = 8f;

    private RectTransform area;
    private RectTransform[] keys;
    private float[] speeds;
    private float[] turnSpeeds;

    void Start()
    {
        area = (RectTransform)transform;
        Canvas.ForceUpdateCanvases(); // so the area has its real size before the keys are spread over it

        keys = new RectTransform[count];
        speeds = new float[count];
        turnSpeeds = new float[count];

        for (int i = 0; i < count; i++)
        {
            var key = new GameObject("Keycap", typeof(RectTransform), typeof(Image));
            keys[i] = (RectTransform)key.transform;
            keys[i].SetParent(area, false);

            Image image = key.GetComponent<Image>();
            image.sprite = keycapSprite;
            image.color = color;
            image.raycastTarget = false; // never blocks a tap

            // Spread over the whole screen at the start, so it does not begin empty.
            Place(i, Random.value);
        }
    }

    // Gives a keycap a new size, speed and column. height runs from 0 (bottom of the screen) to 1 (top).
    void Place(int i, float height)
    {
        float depth = Random.value; // 0 is far (small and slow), 1 is near (large and fast)
        float size = Mathf.Lerp(sizeRange.x, sizeRange.y, depth);
        keys[i].sizeDelta = new Vector2(size, size);
        speeds[i] = Mathf.Lerp(speedRange.x, speedRange.y, depth);
        turnSpeeds[i] = Random.Range(-maxTurnSpeed, maxTurnSpeed);

        Rect rect = area.rect;
        keys[i].localPosition = new Vector3(Random.Range(rect.xMin, rect.xMax), Mathf.Lerp(rect.yMin, rect.yMax, height), 0f);
        keys[i].localRotation = Quaternion.Euler(0f, 0f, Random.Range(-20f, 20f));
    }

    void Update()
    {
        Rect rect = area.rect;

        for (int i = 0; i < keys.Length; i++)
        {
            keys[i].localPosition += Vector3.up * (speeds[i] * Time.deltaTime);
            keys[i].Rotate(0f, 0f, turnSpeeds[i] * Time.deltaTime);

            // sizeRange.y is more than any keycap's half diagonal, so it is fully out of sight here.
            if (keys[i].localPosition.y > rect.yMax + sizeRange.y)
            {
                Place(i, 0f);
                keys[i].localPosition += Vector3.down * sizeRange.y;
            }
        }
    }
}
