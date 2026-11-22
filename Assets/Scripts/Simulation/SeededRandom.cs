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

        /// <summary>
        /// The generator's whole state, as a signed number that fits in a save file. A generator made with
        /// <see cref="FromState"/> continues exactly where this one is.
        /// </summary>
        public int State => unchecked((int)state);

        /// <summary>Restores a generator from a <see cref="State"/> value; it gives the numbers the saved generator would have given next.</summary>
        public static SeededRandom FromState(int savedState)
        {
            return new SeededRandom(savedState);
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
