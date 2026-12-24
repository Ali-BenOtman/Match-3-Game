using UnityEngine;
using UnityEngine.UI;

// SettingsPanel.cs
// The two volume sliders. The same component is used on the hub's settings screen and in the pause menu.
public class SettingsPanel : MonoBehaviour
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider soundSlider;

    void Awake()
    {
        musicSlider.onValueChanged.AddListener(value => GameSettings.MusicVolume = value);
        soundSlider.onValueChanged.AddListener(value => GameSettings.SoundVolume = value);
    }

    // Show the saved values each time the panel opens.
    void OnEnable()
    {
        musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        soundSlider.SetValueWithoutNotify(GameSettings.SoundVolume);
    }

    void OnDisable()
    {
        PlayerPrefs.Save();
    }
}
