using System;
using System.Collections;
using Match3.Core;
using PrimeTween;
using UnityEngine;

// ObstacleLayer.cs
// The pictures of one kind of obstacle (ice under the tiles, or blocks that fill a cell), one picture per cell.
// The board has one layer for ice and one for blocks; they differ only in the numbers passed to the constructor.
// The rules (what is hit and when) are in the core: this class only draws what the core's hit events say.
// It is a plain class, not a MonoBehaviour. It needs a host to run the break-away coroutine on.
public sealed class ObstacleLayer
{
    private readonly MonoBehaviour host;
    private readonly Transform parent;
    private readonly AnimationTracker animations;
    private readonly Func<int, int, Vector3> cellPosition;
    private readonly string name;
    private readonly Func<int, Sprite> spriteForHits;
    private readonly float restScale;
    private readonly float hitScale;
    private readonly int sortingOffset;

    private GameObject[,] objects; // the picture over each cell (null = nothing there)
    private int sortingLayerID;
    private int sortingOrder;

    /// <param name="name">Used in object names, e.g. "Ice".</param>
    /// <param name="restScale">Size of a picture at rest.</param>
    /// <param name="hitScale">Size it swells to when hit but not broken, then shrinks back from.</param>
    /// <param name="sortingOffset">How far above a tile's sorting order the picture is drawn.</param>
    public ObstacleLayer(MonoBehaviour host, Transform parent, AnimationTracker animations,
        Func<int, int, Vector3> cellPosition, string name, Func<int, Sprite> spriteForHits,
        float restScale, float hitScale, int sortingOffset)
    {
        this.host = host;
        this.parent = parent;
        this.animations = animations;
        this.cellPosition = cellPosition;
        this.name = name;
        this.spriteForHits = spriteForHits;
        this.restScale = restScale;
        this.hitScale = hitScale;
        this.sortingOffset = sortingOffset;
    }

    /// <summary>
    /// Creates a picture in every cell where hitsAt returns more than 0.
    /// The pictures lie over the tiles: the layer and order come from baseRenderer, a tile's own picture (may be null).
    /// </summary>
    public void Populate(int width, int height, Func<int, int, int> hitsAt, SpriteRenderer baseRenderer)
    {
        objects = new GameObject[width, height];

        sortingLayerID = 0;
        sortingOrder = sortingOffset;
        if (baseRenderer != null)
        {
            sortingLayerID = baseRenderer.sortingLayerID;
            sortingOrder = baseRenderer.sortingOrder + sortingOffset;
        }

        for (int col = 0; col < width; col++)
        {
            for (int row = 0; row < height; row++)
            {
                int hits = hitsAt(col, row);
                if (hits > 0) objects[col, row] = CreateObject(col, row, hits);
            }
        }
    }

    GameObject CreateObject(int col, int row, int hits)
    {
        GameObject picture = new GameObject(name + " (" + col + ", " + row + ")");
        picture.transform.SetParent(parent, false);
        picture.transform.position = cellPosition(col, row);
        picture.transform.localScale = Vector3.one * restScale;

        SpriteRenderer spriteRenderer = picture.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = spriteForHits(hits);
        spriteRenderer.sortingLayerID = sortingLayerID;
        spriteRenderer.sortingOrder = sortingOrder;
        return picture;
    }

    /// <summary>Removes every picture (a level is starting over).</summary>
    public void Clear()
    {
        if (objects == null) return;

        for (int col = 0; col < objects.GetLength(0); col++)
        {
            for (int row = 0; row < objects.GetLength(1); row++)
            {
                if (objects[col, row] != null) UnityEngine.Object.Destroy(objects[col, row]);
                objects[col, row] = null;
            }
        }
    }

    /// <summary>
    /// Plays one hit. With hits left, the picture changes to the more cracked one and swells for a moment.
    /// With none left it swells and fades away. Returns true when the obstacle broke.
    /// </summary>
    public bool Hit(Pos at, int hitsLeft, float popSeconds, float breakSeconds)
    {
        GameObject picture = objects != null ? objects[at.Col, at.Row] : null;

        if (hitsLeft > 0)
        {
            if (picture != null)
            {
                picture.GetComponent<SpriteRenderer>().sprite = spriteForHits(hitsLeft);
                picture.transform.localScale = Vector3.one * hitScale;
                animations.Begin();
                Tween.Scale(picture.transform, restScale, popSeconds).OnComplete(() => animations.End());
            }
            return false;
        }

        if (picture != null)
        {
            objects[at.Col, at.Row] = null;
            picture.name = "Effect"; // so a level restart cleans it up if it is still fading
            host.StartCoroutine(BreakAway(picture, breakSeconds));
        }
        return true;
    }

    IEnumerator BreakAway(GameObject picture, float seconds)
    {
        animations.Begin();
        SpriteRenderer spriteRenderer = picture.GetComponent<SpriteRenderer>();
        Vector3 fromScale = picture.transform.localScale;
        Vector3 toScale = fromScale * 1.5f;

        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / seconds);
            picture.transform.localScale = Vector3.Lerp(fromScale, toScale, t);
            spriteRenderer.color = new Color(1f, 1f, 1f, 1f - t);
            yield return null;
        }

        UnityEngine.Object.Destroy(picture);
        animations.End();
    }
}
