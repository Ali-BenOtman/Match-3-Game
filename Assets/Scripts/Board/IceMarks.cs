using UnityEngine;

// IceMarks.cs
// Draws the ice pictures: the frosted-glass overlay for ice under a tile, and the solid ice block that fills a cell. The picture is
// see-through, so the tile can still be seen under it. Made in code at runtime, so no art files are
// needed yet. When real art arrives, replace GetSprite and keep the rest of the view as it is.
public static class IceMarks
{
    private const int Size = 64;

    private static Sprite thick; // ice that needs 2 hits
    private static Sprite thin;  // ice that needs 1 hit (also what 2-hit ice turns into after the first hit: cracked)

    private static readonly Sprite[] blocks = new Sprite[4];

    // The solid ice block for a block with this many hits left (3 = thick, 1 = cracked)
    public static Sprite GetBlockSprite(int hits)
    {
        int h = Mathf.Min(Mathf.Max(hits, 1), 3);
        if (blocks[h] == null) blocks[h] = BuildBlock(h);
        return blocks[h];
    }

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

    private static Color32 Mix(Color32 a, Color32 b, float t)
    {
        return new Color32(
            (byte)(a.r + (b.r - a.r) * t),
            (byte)(a.g + (b.g - a.g) * t),
            (byte)(a.b + (b.b - a.b) * t),
            255);
    }

    private static Sprite BuildBlock(int hits)
    {
        var pixels = new Color32[Size * Size];
        float radius = 10f;
        float half = (Size - 1) / 2f;
        Color32 deep = hits == 3 ? new Color32(70, 130, 200, 255) : hits == 2 ? new Color32(95, 160, 220, 255) : new Color32(125, 185, 232, 255);
        Color32 light = hits == 3 ? new Color32(150, 205, 245, 255) : hits == 2 ? new Color32(170, 220, 250, 255) : new Color32(200, 236, 255, 255);
        Color32 rim = new Color32(240, 252, 255, 255);
        int bevel = hits == 3 ? 10 : hits == 2 ? 8 : 6;

        for (int py = 0; py < Size; py++)
        {
            for (int px = 0; px < Size; px++)
            {
                // Rounded square: outside the corners is see-through
                float dx = Mathf.Max(Mathf.Abs(px - half) - (half - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(py - half) - (half - radius), 0f);
                if (Mathf.Sqrt(dx * dx + dy * dy) > radius)
                {
                    pixels[py * Size + px] = new Color32(0, 0, 0, 0);
                    continue;
                }

                int edge = Mathf.Min(Mathf.Min(px, Size - 1 - px), Mathf.Min(py, Size - 1 - py));
                Color32 color;
                if (edge < 3) color = rim;
                else if (edge < bevel) color = Mix(deep, light, py / (float)(Size - 1) * 0.6f); // the bevelled border
                else color = Mix(deep, light, 0.35f + py / (float)(Size - 1) * 0.65f);          // the face: lighter at the top

                // A bright streak across the face
                int streak = (px + py) - Size - 8;
                if (edge >= bevel && streak > -3 && streak < 3) color = new Color32(255, 255, 255, 255);

                // Cracks: half the lines at 2 hits left, all of them at 1
                if (hits <= 2 && IsCrack(px, py, hits == 1 ? Cracks.Length : 4)) color = new Color32(40, 85, 150, 255);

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
        return IsCrack(px, py, Cracks.Length);
    }

    // Only the first <count> crack segments count
    private static bool IsCrack(int px, int py, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float[] c = Cracks[i];
            if (DistanceToSegment(px, py, c[0], c[1], c[2], c[3]) <= 1.3f) return true;
        }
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
