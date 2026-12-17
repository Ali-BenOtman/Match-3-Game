namespace Match3.Core
{
    /// <summary>
    /// Where the saved progress text lives. The game will use a PlayerPrefs version of this;
    /// tests use a simple in-memory one, so the rules never depend on Unity.
    /// </summary>
    public interface IProgressStore
    {
        /// <summary>The saved text, or null when nothing has been saved yet.</summary>
        string Load();

        void Save(string text);
    }
}
