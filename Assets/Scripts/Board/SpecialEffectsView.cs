using System;
using System.Collections;
using Match3.Core;
using UnityEngine;

// SpecialEffectsView.cs
// Everything you SEE for special pieces: the small picture on a special tile, and the flash that plays when one fires.
// What a special hits is decided in the core (ActivationEvent.Cells); this class only draws it.
// It is a plain class, not a MonoBehaviour. It needs a host to run the flash coroutine on.
public sealed class SpecialEffectsView
{
    // Effects are named like this, so ClearEffects can find the ones still playing when a level starts over.
    // ObstacleLayer gives its fading pictures the same name.
    public const string EffectName = "Effect";

    private readonly MonoBehaviour host;
    private readonly Transform parent;
    private readonly AnimationTracker animations;
    private readonly Func<int, int, Vector3> cellPosition;

    public SpecialEffectsView(MonoBehaviour host, Transform parent, AnimationTracker animations, Func<int, int, Vector3> cellPosition)
    {
        this.host = host;
        this.parent = parent;
        this.animations = animations;
        this.cellPosition = cellPosition;
    }

    /// <summary>Adds the picture that shows a tile is special. It is a child of the tile, so it moves and scales with it.</summary>
    public void AddMark(Tile tile, SpecialKind kind)
    {
        Sprite sprite = SpecialMarks.GetSprite(kind);
        if (sprite == null) return;

        SpriteRenderer baseRenderer = tile.GetComponentInChildren<SpriteRenderer>();

        GameObject mark = new GameObject("SpecialMark");
        mark.transform.SetParent(tile.transform, false);
        mark.transform.localPosition = Vector3.zero;
        // The picture is one unit wide: stretch it to the size of the tile it covers.
        mark.transform.localScale = Vector3.one * (baseRenderer != null ? baseRenderer.localBounds.size.x : 1f);

        SpriteRenderer spriteRenderer = mark.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        if (baseRenderer != null)
        {
            spriteRenderer.sortingLayerID = baseRenderer.sortingLayerID;
            spriteRenderer.sortingOrder = baseRenderer.sortingOrder + 1;
        }
        else
        {
            spriteRenderer.sortingOrder = 1;
        }
    }

    /// <summary>Plays the flash for a special that fired. The board size is needed for the rockets, which cross the whole board.</summary>
    public void PlayActivation(ActivationEvent activation, int boardWidth, int boardHeight, float seconds)
    {
        Pos at = activation.At;

        switch (activation.Piece.Special)
        {
            case SpecialKind.RocketRow:
                Flash(SpecialMarks.Square, new Vector3((boardWidth - 1) / 2f, at.Row, 0f),
                    new Vector3(boardWidth, 0.5f, 1f), new Vector3(boardWidth, 0f, 1f), Color.white, seconds);
                break;

            case SpecialKind.RocketColumn:
                Flash(SpecialMarks.Square, new Vector3(at.Col, (boardHeight - 1) / 2f, 0f),
                    new Vector3(0.5f, boardHeight, 1f), new Vector3(0f, boardHeight, 1f), Color.white, seconds);
                break;

            case SpecialKind.Bomb:
                float size = 2 * SpecialEffects.BombRadius + 1;
                Flash(SpecialMarks.Circle, cellPosition(at.Col, at.Row),
                    new Vector3(1f, 1f, 1f), new Vector3(size, size, 1f), new Color(1f, 0.6f, 0.1f, 1f), seconds);
                break;

            case SpecialKind.ColorBomb:
                foreach (Pos cell in activation.Cells)
                {
                    Flash(SpecialMarks.Circle, cellPosition(cell.Col, cell.Row),
                        new Vector3(1.4f, 1.4f, 1f), new Vector3(0.2f, 0.2f, 1f), Color.white, seconds);
                }
                break;
        }
    }

    void Flash(Sprite sprite, Vector3 position, Vector3 fromScale, Vector3 toScale, Color color, float seconds)
    {
        GameObject flash = new GameObject(EffectName);
        flash.transform.SetParent(parent, false);
        flash.transform.position = position;
        flash.transform.localScale = fromScale;

        SpriteRenderer spriteRenderer = flash.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.color = color;
        spriteRenderer.sortingOrder = 50;

        host.StartCoroutine(FlashRoutine(flash, spriteRenderer, fromScale, toScale, color, seconds));
    }

    // Scales an effect from one size to another while it fades out, then removes it.
    IEnumerator FlashRoutine(GameObject flash, SpriteRenderer spriteRenderer, Vector3 fromScale, Vector3 toScale, Color color, float seconds)
    {
        animations.Begin();
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / seconds);
            flash.transform.localScale = Vector3.Lerp(fromScale, toScale, t);
            spriteRenderer.color = new Color(color.r, color.g, color.b, 1f - t);
            yield return null;
        }

        UnityEngine.Object.Destroy(flash);
        animations.End();
    }

    /// <summary>Removes effects left behind when a level is restarted in the middle of one.</summary>
    public void ClearEffects()
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child.name == EffectName) UnityEngine.Object.Destroy(child.gameObject);
        }
    }
}
