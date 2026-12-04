using System;

namespace Match3.Core
{
    public enum GoalKind
    {
        Score,
        CollectColor,
        ClearIce,
        ClearBlocks
    }

    /// <summary>Plain description of a goal, so a level can be stored as data and each play gets fresh progress.</summary>
    public struct GoalSpec
    {
        public GoalKind Kind;
        /// <summary>Colour index for <see cref="GoalKind.CollectColor"/>.</summary>
        public int Color;
        /// <summary>Points to reach, number of pieces to collect, ice cells to break, or blocks to break.</summary>
        public int Amount;

        public static GoalSpec Score(int points)
        {
            return new GoalSpec { Kind = GoalKind.Score, Amount = points };
        }

        public static GoalSpec ClearBlocks(int blocks)
        {
            return new GoalSpec { Kind = GoalKind.ClearBlocks, Amount = blocks };
        }

        public static GoalSpec ClearIce(int cells)
        {
            return new GoalSpec { Kind = GoalKind.ClearIce, Amount = cells };
        }

        public static GoalSpec Collect(int color, int amount)
        {
            return new GoalSpec { Kind = GoalKind.CollectColor, Color = color, Amount = amount };
        }
    }

    /// <summary>Something the player must achieve to win. New goal types (clear obstacles, ...) subclass this.</summary>
    public abstract class Goal
    {
        public abstract GoalKind Kind { get; }
        public abstract int Target { get; }
        public abstract int Progress { get; }

        /// <summary>The colour a goal is about, or -1 when it is not about a colour.</summary>
        public virtual int Color
        {
            get { return -1; }
        }

        public bool IsComplete
        {
            get { return Progress >= Target; }
        }

        public virtual void OnPointsAwarded(int points)
        {
        }

        public virtual void OnPieceCleared(Piece piece)
        {
        }

        /// <summary>Called once for each block that breaks.</summary>
        public virtual void OnBlockBroken()
        {
        }

        /// <summary>Called once for each ice cell that breaks.</summary>
        public virtual void OnIceBroken()
        {
        }

        public static Goal Create(GoalSpec spec)
        {
            if (spec.Amount <= 0) throw new ArgumentException("A goal needs a positive amount");

            switch (spec.Kind)
            {
                case GoalKind.Score:
                    return new ScoreGoal(spec.Amount);
                case GoalKind.CollectColor:
                    return new CollectColorGoal(spec.Color, spec.Amount);
                case GoalKind.ClearIce:
                    return new ClearIceGoal(spec.Amount);
                case GoalKind.ClearBlocks:
                    return new ClearBlocksGoal(spec.Amount);
                default:
                    throw new ArgumentException("Unknown goal kind " + spec.Kind);
            }
        }
    }

    public sealed class ScoreGoal : Goal
    {
        private readonly int target;
        private int points;

        public ScoreGoal(int target)
        {
            this.target = target;
        }

        public override GoalKind Kind
        {
            get { return GoalKind.Score; }
        }

        public override int Target
        {
            get { return target; }
        }

        public override int Progress
        {
            get { return Math.Min(points, target); }
        }

        public override void OnPointsAwarded(int awarded)
        {
            points += awarded;
        }
    }

    public sealed class CollectColorGoal : Goal
    {
        private readonly int color;
        private readonly int target;
        private int collected;

        public CollectColorGoal(int color, int target)
        {
            this.color = color;
            this.target = target;
        }

        public override GoalKind Kind
        {
            get { return GoalKind.CollectColor; }
        }

        public override int Color
        {
            get { return color; }
        }

        public override int Target
        {
            get { return target; }
        }

        public override int Progress
        {
            get { return Math.Min(collected, target); }
        }

        public override void OnPieceCleared(Piece piece)
        {
            if (piece.Color == color) collected++;
        }
    }

    public sealed class ClearIceGoal : Goal
    {
        private readonly int target;
        private int broken;

        public ClearIceGoal(int target)
        {
            this.target = target;
        }

        public override GoalKind Kind
        {
            get { return GoalKind.ClearIce; }
        }

        public override int Target
        {
            get { return target; }
        }

        public override int Progress
        {
            get { return Math.Min(broken, target); }
        }

        public override void OnIceBroken()
        {
            broken++;
        }
    }

    public sealed class ClearBlocksGoal : Goal
    {
        private readonly int target;
        private int broken;

        public ClearBlocksGoal(int target)
        {
            this.target = target;
        }

        public override GoalKind Kind
        {
            get { return GoalKind.ClearBlocks; }
        }

        public override int Target
        {
            get { return target; }
        }

        public override int Progress
        {
            get { return Math.Min(broken, target); }
        }

        public override void OnBlockBroken()
        {
            broken++;
        }
    }
}
