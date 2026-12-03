using UnityEngine;
using UnityEngine.UI;

// GoalHud.cs
// Shows the level's goals and how far along they are. The board builds the text; this only displays it.
public class GoalHud : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Text goalsText;

    public void Show(string text)
    {
        if (goalsText != null) goalsText.text = text;
    }
}
