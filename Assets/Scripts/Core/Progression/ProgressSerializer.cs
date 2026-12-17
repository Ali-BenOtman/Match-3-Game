using System.Globalization;

namespace Match3.Core
{
    /// <summary>
    /// Turns PlayerProgress into one short line of text and back, for saving.
    /// Format: "v1;stars;levelsCompleted;chapterIndex;tasksDone". The version prefix lets a
    /// later version of the game change the format without misreading old saves.
    /// </summary>
    public static class ProgressSerializer
    {
        private const string Version = "v1";

        public static string Serialize(PlayerProgress progress)
        {
            return string.Join(";", Version,
                progress.Stars.ToString(CultureInfo.InvariantCulture),
                progress.LevelsCompleted.ToString(CultureInfo.InvariantCulture),
                progress.ChapterIndex.ToString(CultureInfo.InvariantCulture),
                progress.TasksDone.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Returns false (and null progress) for empty, damaged or out-of-range text.</summary>
        public static bool TryDeserialize(string text, ProgressionPlan plan, out PlayerProgress progress)
        {
            progress = null;
            if (string.IsNullOrEmpty(text)) return false;

            string[] parts = text.Split(';');
            if (parts.Length != 5 || parts[0] != Version) return false;

            int stars, levels, chapter, tasks;
            if (!TryInt(parts[1], out stars) || !TryInt(parts[2], out levels) ||
                !TryInt(parts[3], out chapter) || !TryInt(parts[4], out tasks)) return false;

            progress = PlayerProgress.Restore(plan, stars, levels, chapter, tasks);
            return progress != null;
        }

        private static bool TryInt(string text, out int value)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }
    }
}
