using UnityEngine;

// GameSettings.cs
// The player's volume settings (0 to 1), kept in PlayerPrefs so both scenes read the same values.
public static class GameSettings
{
    private const string MusicKey = "match3.musicVolume";
    private const string SoundKey = "match3.soundVolume";

    public static float MusicVolume
    {
        get { return PlayerPrefs.GetFloat(MusicKey, 1f); }
        set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); }
    }

    public static float SoundVolume
    {
        get { return PlayerPrefs.GetFloat(SoundKey, 1f); }
        set { PlayerPrefs.SetFloat(SoundKey, Mathf.Clamp01(value)); }
    }
}
