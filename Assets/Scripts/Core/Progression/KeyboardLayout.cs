using System;
using System.Collections.Generic;
using System.Globalization;

namespace Match3.Core
{
    /// <summary>One key on the keyboard: its label and its width in key units (a normal key is 1).</summary>
    public readonly struct KeySpec
    {
        public readonly string Label;
        public readonly float Width;

        public KeySpec(string label, float width)
        {
            Label = label;
            Width = width;
        }
    }

    /// <summary>
    /// The shape of the keyboard the player rebuilds: a compact 60% layout of 5 rows, each exactly
    /// 15 key units wide. Row 0 is the TOP row (the number row). Build tasks refer to whole rows.
    /// </summary>
    public static class KeyboardLayout
    {
        public const int RowCount = 5;
        public const float RowWidth = 15f;

        // "Label:width" is a key of that width; a plain label is a width-1 key.
        private static readonly KeySpec[][] Rows =
        {
            Parse("` 1 2 3 4 5 6 7 8 9 0 - = Back:2"),
            Parse("Tab:1.5 Q W E R T Y U I O P [ ] \\:1.5"),
            Parse("Caps:1.75 A S D F G H J K L ; ' Enter:2.25"),
            Parse("Shift:2.25 Z X C V B N M , . / Shift:2.75"),
            Parse("Ctrl:1.25 Win:1.25 Alt:1.25 Space:6.25 Alt:1.25 Fn:1.25 Menu:1.25 Ctrl:1.25"),
        };

        public static IReadOnlyList<KeySpec> GetRow(int row)
        {
            if (row < 0 || row >= RowCount) throw new ArgumentOutOfRangeException("row");
            return Rows[row];
        }

        private static KeySpec[] Parse(string row)
        {
            string[] tokens = row.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var keys = new KeySpec[tokens.Length];

            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i];
                string label = token;
                float width = 1f;

                int colon = token.LastIndexOf(':');
                if (colon > 0)
                {
                    label = token.Substring(0, colon);
                    width = float.Parse(token.Substring(colon + 1), CultureInfo.InvariantCulture);
                }

                keys[i] = new KeySpec(label, width);
            }

            return keys;
        }
    }
}
