using UnityEngine;

// IceMarks.cs
// Draws the frosted-glass picture that lies over a cell with ice under its tile. The picture is
// see-through, so the tile can still be seen under it. Made in code at runtime, so no art files are
// needed yet. When real art arrives, replace GetSprite and keep the rest of the view as it is.
public static class IceMarks
{
    private const int Size = 64;

    private static Sprite thick; // ice that needs 2 hits
    private static Sprite thin;  // ice that needs 1 hit (also what 2-hit ice turns into after the first hit: cracked)

    public static Sprite GetSprite(int hits)
    {
        if (hits >= 2)
        {
            if (thick == null) thick = Build(true);
            return thick;
        }
        if (thin == null) thin = Build(false);
        return thin;
    }

    private static Sprite Build(bool isThick)
    {
        var pixels = new Color32[Size * Size];
        byte fillAlpha = isThick ? (byte)150 : (byte)95;

        for (int py = 0; py < Size; py++)
        {
            for (int px = 0; px < Size; px++)
            {
                // Distance from the edge of the square, in pixels
                int edge = Mathf.Min(Mathf.Min(px, Size - 1 - px), Mathf.Min(py, Size - 1 - py));

                Color32 color;
                if (edge < 3)
                {
                    color = new Color32(235, 250, 255, 235); // bright frosty rim
                }
                else if (isThick && edge < 7)
                {
                    color = new Color32(170, 215, 245, 215); // second rim: this ice is thick
                }
                else
                {
                    color = new Color32(175, 220, 250, fillAlpha);
                }

                // A bright streak across the glass
                int streak = (px + py) - Size;
                if (edge >= 3 && streak > -3 && streak < 3) color = new Color32(255, 255, 255, 170);

                // Cracks on thin ice: a few dark-blue zigzag lines from the middle
                if (!isThick && IsCrack(px, py)) color = new Color32(60, 110, 170, 235);

                pixels[py * Size + px] = color;
            }
        }

        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    // Crack lines (as pixel segments) leaving the middle of the square
    private static readonly float[][] Cracks =
    {
        new[] { 32f, 32f, 40f, 40f }, new[] { 40f, 40f, 38f, 50f }, new[] { 38f, 50f, 46f, 58f },
        new[] { 32f, 32f, 22f, 28f }, new[] { 22f, 28f, 10f, 30f },
        new[] { 32f, 32f, 27f, 22f }, new[] { 27f, 22f, 30f, 8f }
    };

    private static bool IsCrack(int px, int py)
    {
        foreach (float[] c in Cracks)
            if (DistanceToSegment(px, py, c[0], c[1], c[2], c[3]) <= 1.3f) return true;
        return false;
    }

    private static float DistanceToSegment(float px, float py, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax;
        float dy = by - ay;
        float t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy));
        float cx = ax + t * dx - px;
        float cy = ay + t * dy - py;
        return Mathf.Sqrt(cx * cx + cy * cy);
    }
}
