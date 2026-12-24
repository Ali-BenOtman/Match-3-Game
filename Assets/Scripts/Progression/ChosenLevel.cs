using UnityEngine;

// ChosenLevel.cs
// Carries "the level tapped on the level map" from the hub to the game scene. It is kept in PlayerPrefs,
// so neither scene needs an object that survives loading. Reading it clears it, so it is used only once.
public static class ChosenLevel
{
    private const string Key = "match3.chosenLevel";

    public static void Set(int levelNumber)
    {
        PlayerPrefs.SetInt(Key, levelNumber);
    }

    // Returns the chosen level number, or 0 when none was chosen.
    public static int Take()
    {
        int levelNumber = PlayerPrefs.GetInt(Key, 0);
        PlayerPrefs.DeleteKey(Key);
        return levelNumber;
    }
}
