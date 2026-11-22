namespace Autobattler.Simulation
{
    /// <summary>The mulberry32 generator: the same seed gives the same numbers on every machine.</summary>
    public sealed class SeededRandom
    {
        private uint state;

        public SeededRandom(int seed)
        {
            state = unchecked((uint)seed);
        }

        public uint NextUInt()
        {
            unchecked
            {
                state += 0x6D2B79F5u;
                uint t = state;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return t ^ (t >> 14);
            }
        }

        /// <summary>A whole number from 0 up to, but not including, <paramref name="maxExclusive"/>.</summary>
        public int NextInt(int maxExclusive)
        {
            return (int)(((ulong)NextUInt() * (ulong)maxExclusive) >> 32);
        }
    }
}
