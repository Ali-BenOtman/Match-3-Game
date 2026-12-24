using System.Globalization;

namespace Match3.Core
{
    /// <summary>
    /// Turns PlayerProgress into one short line of text and back, for saving.
    /// Format: "v2;keycaps;levelsCompleted;chapterIndex;tasksDone;stars", where stars has one digit (0 to 3)
    /// per completed level. The version prefix lets the format change without misreading old saves:
    /// "v1" saves (the same without stars) still load, with no stars.
    /// </summary>
    public static class ProgressSerializer
    {
        private const string Version = "v2";
        private const string VersionWithoutStars = "v1";

        public static string Serialize(PlayerProgress progress)
        {
            var stars = new char[progress.LevelsCompleted];
            for (int i = 0; i < stars.Length; i++) stars[i] = (char)('0' + progress.StarsFor(i + 1));

            return string.Join(";", Version,
                progress.Keycaps.ToString(CultureInfo.InvariantCulture),
                progress.LevelsCompleted.ToString(CultureInfo.InvariantCulture),
                progress.ChapterIndex.ToString(CultureInfo.InvariantCulture),
                progress.TasksDone.ToString(CultureInfo.InvariantCulture),
                new string(stars));
        }

        /// <summary>Returns false (and null progress) for empty, damaged or out-of-range text.</summary>
        public static bool TryDeserialize(string text, ProgressionPlan plan, out PlayerProgress progress)
        {
            progress = null;
            if (string.IsNullOrEmpty(text)) return false;

            string[] parts = text.Split(';');
            bool hasStars = parts.Length == 6 && parts[0] == Version;
            if (!hasStars && !(parts.Length == 5 && parts[0] == VersionWithoutStars)) return false;

            int keycaps, levels, chapter, tasks;
            if (!TryInt(parts[1], out keycaps) || !TryInt(parts[2], out levels) ||
                !TryInt(parts[3], out chapter) || !TryInt(parts[4], out tasks)) return false;

            PlayerProgress restored = PlayerProgress.Restore(plan, keycaps, levels, chapter, tasks);
            if (restored == null || (hasStars && !TryReadStars(parts[5], restored))) return false;

            progress = restored;
            return true;
        }

        private static bool TryReadStars(string text, PlayerProgress progress)
        {
            if (text.Length != progress.LevelsCompleted) return false;

            for (int i = 0; i < text.Length; i++)
            {
                int rating = text[i] - '0';
                if (rating < 0 || rating > PlayerProgress.MaxStars) return false;
                progress.RecordStars(i + 1, rating);
            }
            return true;
        }

        private static bool TryInt(string text, out int value)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }
    }
}
