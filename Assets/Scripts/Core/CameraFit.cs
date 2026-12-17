using System;

namespace Match3.Core
{
    /// <summary>
    /// Works out how an orthographic camera must be sized and placed so the whole board fits on any screen shape
    /// (phone, tablet, landscape), with room kept above the board for the HUD and below it for the bottom bar.
    /// One board cell is one world unit and cell (0,0) is centred on the world origin, so the board covers
    /// x from -0.5 to width - 0.5 and y from -0.5 to height - 0.5.
    /// </summary>
    public static class CameraFit
    {
        public readonly struct Result
        {
            public readonly float OrthoSize;
            public readonly float CenterX;
            public readonly float CenterY;

            public Result(float orthoSize, float centerX, float centerY)
            {
                OrthoSize = orthoSize;
                CenterX = centerX;
                CenterY = centerY;
            }
        }

        /// <param name="aspect">Screen width divided by screen height.</param>
        /// <param name="topMargin">World units kept free above the board (for the HUD).</param>
        /// <param name="bottomMargin">World units kept free below the board.</param>
        /// <param name="sideMargin">World units kept free on each side of the board.</param>
        public static Result Compute(int boardWidth, int boardHeight, float aspect,
            float topMargin, float bottomMargin, float sideMargin)
        {
            if (boardWidth <= 0) throw new ArgumentOutOfRangeException("boardWidth");
            if (boardHeight <= 0) throw new ArgumentOutOfRangeException("boardHeight");
            if (aspect <= 0f) throw new ArgumentOutOfRangeException("aspect");

            // The camera shows 2 * size units of height and 2 * size * aspect units of width.
            // Take whichever need is bigger, so the board never gets cut off.
            float neededForHeight = (boardHeight + topMargin + bottomMargin) / 2f;
            float neededForWidth = (boardWidth + 2f * sideMargin) / (2f * aspect);
            float size = Math.Max(neededForHeight, neededForWidth);

            // If the screen is taller than needed, share the spare height between top and bottom
            // so the board stays visually centred in the space left for it.
            float spare = 2f * size - (boardHeight + topMargin + bottomMargin);
            float spaceBelowBoard = bottomMargin + spare / 2f;
            float centerY = -0.5f - spaceBelowBoard + size;

            float centerX = (boardWidth - 1) / 2f;
            return new Result(size, centerX, centerY);
        }
    }
}
