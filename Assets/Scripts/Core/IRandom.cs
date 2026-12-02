using System;

namespace Match3.Core
{
    /// <summary>Source of randomness for the core. Tests plug in a scripted one.</summary>
    public interface IRandom
    {
        /// <summary>Returns a number from 0 up to, but not including, <paramref name="maxExclusive"/>.</summary>
        int Next(int maxExclusive);
    }

    /// <summary>xorshift32 generator: the same seed gives the same sequence on every platform.</summary>
    public sealed class XorShiftRandom : IRandom
    {
        private uint state;

        public XorShiftRandom(int seed)
        {
            state = unchecked((uint)seed * 2654435761u) ^ 0x9E3779B9u;
            if (state == 0) state = 2463534242u;
            for (int i = 0; i < 8; i++) NextUInt();
        }

        private uint NextUInt()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0) throw new ArgumentOutOfRangeException("maxExclusive");
            return (int)(NextUInt() % (uint)maxExclusive);
        }
    }
}
