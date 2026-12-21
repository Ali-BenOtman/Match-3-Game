using System.Collections.Generic;
using PrimeTween;
using UnityEngine;

// AnimationTracker.cs
// Keeps count of the animations that are still playing, so the board can wait until everything has finished
// before it plays the next event. Several helper classes add to the same counter, so it lives in one place.
// It also remembers each tile's latest move (see MoveTo).
public sealed class AnimationTracker
{
    private int pending;
    private readonly Dictionary<Tile, Tween> movingTiles = new Dictionary<Tile, Tween>(); // each tile's latest move

    public bool IsIdle
    {
        get { return pending <= 0; }
    }

    /// <summary>Call when an animation starts. Every Begin needs exactly one End.</summary>
    public void Begin()
    {
        pending++;
    }

    public void End()
    {
        pending--;
    }

    /// <summary>
    /// Moves a tile. A tile can get a new move while its last one is still playing (a spawn that then slides around a block).
    /// Two position tweens on one tile fight, and the longer one wins, leaving the tile drawn in the wrong cell.
    /// So the old move is stopped first. Stop() skips OnComplete, so the counter is fixed here.
    /// </summary>
    public void MoveTo(Tile tile, Vector3 target, float duration, Ease ease)
    {
        Tween previous;
        if (movingTiles.TryGetValue(tile, out previous) && previous.isAlive)
        {
            previous.Stop();
            pending--;
        }

        pending++;
        movingTiles[tile] = Tween.Position(tile.transform, target, duration, ease).OnComplete(() => pending--);
    }

    /// <summary>Forget a tile's move, for a tile that is about to be destroyed.</summary>
    public void Forget(Tile tile)
    {
        movingTiles.Remove(tile);
    }

    /// <summary>Stops every tile move and sets the counter to zero (used when a level starts over).</summary>
    public void Reset()
    {
        foreach (Tween move in movingTiles.Values)
            if (move.isAlive) move.Stop();
        movingTiles.Clear();
        pending = 0;
    }
}
