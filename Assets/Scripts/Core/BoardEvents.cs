using System.Collections.Generic;

namespace Match3.Core
{
    /// <summary>
    /// What happened on the board, in order. The core returns these and the Unity view plays them
    /// as animation, so the rules never depend on animation timing.
    /// </summary>
    public abstract class BoardEvent
    {
    }

    /// <summary>Two pieces swapped places and the swap was accepted.</summary>
    public sealed class SwapEvent : BoardEvent
    {
        public readonly Pos A;
        public readonly Pos B;

        public SwapEvent(Pos a, Pos b)
        {
            A = a;
            B = b;
        }
    }

    /// <summary>A swap was tried and refused because it makes no match: slide forward and bounce back. The board is unchanged.</summary>
    public sealed class InvalidSwapEvent : BoardEvent
    {
        public readonly Pos A;
        public readonly Pos B;

        public InvalidSwapEvent(Pos a, Pos b)
        {
            A = a;
            B = b;
        }
    }

    /// <summary>Pieces were cleared by matches. CascadeLevel is 0 for the player's own match, 1 for the first chain reaction, and so on.</summary>
    public sealed class ClearEvent : BoardEvent
    {
        public readonly List<Pos> Cells;
        public readonly List<Piece> Pieces;
        public readonly int CascadeLevel;
        public readonly int Points;

        public ClearEvent(List<Pos> cells, List<Piece> pieces, int cascadeLevel, int points)
        {
            Cells = cells;
            Pieces = pieces;
            CascadeLevel = cascadeLevel;
            Points = points;
        }
    }

    /// <summary>
    /// A special piece fired. Cells is everything it hits (the special's own cell included). Comes before the
    /// <see cref="ClearEvent"/> that removes those cells, so the view can play an effect first.
    /// </summary>
    public sealed class ActivationEvent : BoardEvent
    {
        public readonly Pos At;
        public readonly Piece Piece;
        public readonly List<Pos> Cells;

        public ActivationEvent(Pos at, Piece piece, List<Pos> cells)
        {
            At = at;
            Piece = piece;
            Cells = cells;
        }
    }

    /// <summary>A match created a special piece. It appears in a cell the preceding <see cref="ClearEvent"/> just emptied.</summary>
    public sealed class SpecialSpawnEvent : BoardEvent
    {
        public readonly Pos At;
        public readonly Piece Piece;

        public SpecialSpawnEvent(Pos at, Piece piece)
        {
            At = at;
            Piece = piece;
        }
    }

    /// <summary>An existing piece fell from one cell down to another.</summary>
    public sealed class FallEvent : BoardEvent
    {
        public readonly Pos From;
        public readonly Pos To;
        public readonly Piece Piece;

        public FallEvent(Pos from, Pos to, Piece piece)
        {
            From = from;
            To = to;
            Piece = piece;
        }
    }

    /// <summary>A new piece appeared above the board (at StartRow, which is at or above the top row) and fell into cell At.</summary>
    public sealed class SpawnEvent : BoardEvent
    {
        public readonly Pos At;
        public readonly Piece Piece;
        public readonly int StartRow;

        public SpawnEvent(Pos at, Piece piece, int startRow)
        {
            At = at;
            Piece = piece;
            StartRow = startRow;
        }
    }

    /// <summary>
    /// Ice under a cell was hit because the piece above it was cleared. HitsLeft is 0 when the ice broke.
    /// Comes right after the <see cref="ClearEvent"/> that cleared the cell.
    /// </summary>
    public sealed class IceHitEvent : BoardEvent
    {
        public readonly Pos At;
        public readonly int HitsLeft;

        public IceHitEvent(Pos at, int hitsLeft)
        {
            At = at;
            HitsLeft = hitsLeft;
        }
    }

    /// <summary>
    /// A block was hit: a clear next to it, or a special's blast over it. HitsLeft is 0 when the block broke
    /// (its cell is then empty and gets filled like any other). Comes after the <see cref="ClearEvent"/> that caused it.
    /// </summary>
    public sealed class BlockHitEvent : BoardEvent
    {
        public readonly Pos At;
        public readonly int HitsLeft;

        public BlockHitEvent(Pos at, int hitsLeft)
        {
            At = at;
            HitsLeft = hitsLeft;
        }
    }

    /// <summary>The board had no possible move and was shuffled. Holds the new layout of every cell that holds a piece (block cells are left out).</summary>
    public sealed class ShuffleEvent : BoardEvent
    {
        public readonly List<Pos> Cells;
        public readonly List<Piece> Pieces;

        public ShuffleEvent(List<Pos> cells, List<Piece> pieces)
        {
            Cells = cells;
            Pieces = pieces;
        }
    }

    /// <summary>An existing piece turned into a special piece (used when leftover moves are cashed in). Same cell, new piece.</summary>
    public sealed class PieceChangedEvent : BoardEvent
    {
        public readonly Pos At;
        public readonly Piece Piece;

        public PieceChangedEvent(Pos at, Piece piece)
        {
            At = at;
            Piece = piece;
        }
    }

    /// <summary>
    /// The level was won with moves left over. Each leftover move turns a piece into a special (see
    /// <see cref="PieceChangedEvent"/>) and the specials then fire. Points come from those clears, not from this event.
    /// </summary>
    public sealed class BonusEvent : BoardEvent
    {
        public readonly int MovesLeft;

        public BonusEvent(int movesLeft)
        {
            MovesLeft = movesLeft;
        }
    }
}
