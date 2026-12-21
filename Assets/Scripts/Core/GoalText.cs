using System;
using System.Collections.Generic;
using System.Text;

namespace Match3.Core
{
    /// <summary>
    /// The goal lines the HUD shows, for example "Collect Red 3 / 10  (done)". Kept in the core so the wording can be tested
    /// and the view only has to display the result.
    /// </summary>
    public static class GoalText
    {
        /// <param name="progress">How far along the player has seen the goal go (it is capped at the target here).</param>
        /// <param name="colorName">Turns a colour index into its name, for collect goals.</param>
        public static string Line(Goal goal, int progress, Func<int, string> colorName)
        {
            if (goal == null) throw new ArgumentNullException("goal");
            if (colorName == null) throw new ArgumentNullException("colorName");

            int shown = Math.Min(progress, goal.Target);
            string text;

            switch (goal.Kind)
            {
                case GoalKind.Score:
                    text = "Score " + shown + " / " + goal.Target;
                    break;
                case GoalKind.ClearBlocks:
                    text = "Ice blocks " + shown + " / " + goal.Target;
                    break;
                case GoalKind.ClearIce:
                    text = "Break ice " + shown + " / " + goal.Target;
                    break;
                default:
                    text = "Collect " + colorName(goal.Color) + " " + shown + " / " + goal.Target;
                    break;
            }

            return shown >= goal.Target ? text + "  (done)" : text;
        }

        /// <summary>One line per goal, in order, separated by new lines. progress[i] belongs to goals[i].</summary>
        public static string Lines(IList<Goal> goals, IList<int> progress, Func<int, string> colorName)
        {
            if (goals == null) throw new ArgumentNullException("goals");
            if (progress == null) throw new ArgumentNullException("progress");
            if (progress.Count != goals.Count) throw new ArgumentException("Every goal needs a progress number");

            var text = new StringBuilder();
            for (int i = 0; i < goals.Count; i++)
            {
                if (i > 0) text.Append("\n");
                text.Append(Line(goals[i], progress[i], colorName));
            }
            return text.ToString();
        }
    }
}
