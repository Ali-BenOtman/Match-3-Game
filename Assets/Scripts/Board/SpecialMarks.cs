using System;
using System.Collections.Generic;
using Match3.Core;
using UnityEngine;

// SpecialMarks.cs
// Draws the little pictures that show which tiles are special (row/column rocket, bomb, colour bomb).
// The pictures are made in code at runtime, so the game needs no art files for them yet. When real art
// arrives, replace GetSprite and keep the rest of the view as it is.
public static class SpecialMarks
{
    private const int Size = 64;

    private static readonly Dictionary<SpecialKind, Sprite> cache = new Dictionary<SpecialKind, Sprite>();
    private static Sprite circle;
    private static Sprite square;

    // Colours of the five tile types, used for the rainbow ball
    private static readonly Color32[] Rainbow =
    {
        new Color32(220, 60, 60, 255),
        new Color32(60, 120, 230, 255),
        new Color32(70, 190, 90, 255),
        new Color32(240, 210, 60, 255),
        new Color32(170, 90, 220, 255)
    };

    // A plain white filled circle, used for blast effects
    public static Sprite Circle
    {
        get
        {
            if (circle == null) circle = Build((x, y) => x * x + y * y <= 1f, (x, y) => new Color32(255, 255, 255, 255), new Color32(0, 0, 0, 0), 0);
            return circle;
        }
    }

    // A plain white square, used for rocket beams
    public static Sprite Square
    {
        get
        {
            if (square == null) square = Build((x, y) => true, (x, y) => new Color32(255, 255, 255, 255), new Color32(0, 0, 0, 0), 0);
            return square;
        }
    }

    public static float ScaleFor(SpecialKind kind)
    {
        return kind == SpecialKind.ColorBomb ? 0.95f : 0.85f;
    }

    public static Sprite GetSprite(SpecialKind kind)
    {
        Sprite sprite;
        if (cache.TryGetValue(kind, out sprite)) return sprite;

        switch (kind)
        {
            case SpecialKind.RocketRow:
                sprite = Build((x, y) => ArrowShape(Math.Abs(x), Math.Abs(y)), White, new Color32(0, 0, 0, 255), 2);
                break;
            case SpecialKind.RocketColumn:
                sprite = Build((x, y) => ArrowShape(Math.Abs(y), Math.Abs(x)), White, new Color32(0, 0, 0, 255), 2);
                break;
            case SpecialKind.Bomb:
                sprite = Build(BombShape, (x, y) => new Color32(35, 35, 45, 255), new Color32(255, 255, 255, 255), 2);
                break;
            case SpecialKind.ColorBomb:
                sprite = Build((x, y) => x * x + y * y <= 0.7f, RainbowFill, new Color32(255, 255, 255, 255), 2);
                break;
            default:
                return null;
        }

        cache[kind] = sprite;
        return sprite;
    }

    // ---- shapes (coordinates run from -1 to 1, y up) ----

    // A double-headed arrow along the x axis. ax and ay are the absolute coordinates.
    private static bool ArrowShape(float ax, float ay)
    {
        bool bar = ax < 0.5f && ay < 0.12f;
        bool head = ax >= 0.35f && ax <= 0.85f && ay <= (0.85f - ax);
        return bar || head;
    }

    private static bool BombShape(float x, float y)
    {
        bool body = x * x + (y + 0.1f) * (y + 0.1f) <= 0.3f;
        bool fuse = x >= 0.1f && x <= 0.24f && y >= 0.4f && y <= 0.72f;
        bool spark = (x - 0.17f) * (x - 0.17f) + (y - 0.8f) * (y - 0.8f) <= 0.02f;
        return body || fuse || spark;
    }

    private static Color32 White(float x, float y)
    {
        return new Color32(255, 255, 255, 255);
    }

    private static Color32 RainbowFill(float x, float y)
    {
        double angle = Math.Atan2(y, x) + Math.PI; // 0 to 2 pi
        int sector = (int)(angle / (2 * Math.PI) * Rainbow.Length);
        if (sector >= Rainbow.Length) sector = Rainbow.Length - 1;
        return Rainbow[sector];
    }

    // Draws a shape into a texture: pixels inside the shape get the fill colour,
    // pixels within outlineWidth of it get the outline colour, the rest stay transparent.
    private static Sprite Build(Func<float, float, bool> shape, Func<float, float, Color32> fill, Color32 outline, int outlineWidth)
    {
        var mask = new bool[Size * Size];
        for (int py = 0; py < Size; py++)
        {
            for (int px = 0; px < Size; px++)
            {
                float x = (px + 0.5f) / Size * 2f - 1f;
                float y = (py + 0.5f) / Size * 2f - 1f;
                mask[py * Size + px] = shape(x, y);
            }
        }

        var pixels = new Color32[Size * Size];
        for (int py = 0; py < Size; py++)
        {
            for (int px = 0; px < Size; px++)
            {
                int index = py * Size + px;
                if (mask[index])
                {
                    float x = (px + 0.5f) / Size * 2f - 1f;
                    float y = (py + 0.5f) / Size * 2f - 1f;
                    pixels[index] = fill(x, y);
                }
                else if (outlineWidth > 0 && NearMask(mask, px, py, outlineWidth))
                {
                    pixels[index] = outline;
                }
                else
                {
                    pixels[index] = new Color32(0, 0, 0, 0);
                }
            }
        }

        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    private static bool NearMask(bool[] mask, int px, int py, int width)
    {
        for (int dy = -width; dy <= width; dy++)
        {
            for (int dx = -width; dx <= width; dx++)
            {
                int nx = px + dx;
                int ny = py + dy;
                if (nx < 0 || ny < 0 || nx >= Size || ny >= Size) continue;
                if (mask[ny * Size + nx]) return true;
            }
        }
        return false;
    }
}
