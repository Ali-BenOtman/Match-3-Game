using Match3.Core;
using UnityEngine;

// PlayerPrefsProgressStore.cs
// Saves the progress text in PlayerPrefs (works in the editor, on Android and in WebGL).
public class PlayerPrefsProgressStore : IProgressStore
{
    private const string Key = "match3.progress";

    public string Load()
    {
        return PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetString(Key) : null;
    }

    public void Save(string text)
    {
        PlayerPrefs.SetString(Key, text);
        PlayerPrefs.Save();
    }

    // Wipes the save (used by the testing key in the hub).
    public static void Clear()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
