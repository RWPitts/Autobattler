using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Gives each part of a run its own random sequence, derived from the run seed: the map, the rewards (offers and
    /// event units) and every fight. One part drawing numbers never shifts another's, and the same seed always derives
    /// the same sequences. (The prep state uses the run seed itself.)
    /// </summary>
    internal static class RunSeeds
    {
        private const int MAP_STREAM = 1;
        private const int REWARD_STREAM = 2;
        private const int FIGHT_STREAM = 3;
        private const uint STREAM_MIX = 0x9E3779B1u;
        private const uint INDEX_MIX = 0x85EBCA6Bu;

        public static int Map(int seed)
        {
            return Derive(seed, MAP_STREAM, 0);
        }

        public static int Rewards(int seed)
        {
            return Derive(seed, REWARD_STREAM, 0);
        }

        /// <summary>The simulation seed of the run's n-th fight (0 for the first), draws and boss retries counted.</summary>
        public static int Fight(int seed, int fightNumber)
        {
            return Derive(seed, FIGHT_STREAM, fightNumber);
        }

        private static int Derive(int seed, int stream, int index)
        {
            unchecked
            {
                uint mixed = (uint)seed ^ ((uint)stream * STREAM_MIX) ^ ((uint)index * INDEX_MIX);
                return (int)new SeededRandom((int)mixed).NextUInt();
            }
        }
    }
}
