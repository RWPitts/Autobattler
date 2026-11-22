using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Picks the 6 of the 8 classes a run's shop draws from.</summary>
    internal static class ClassRotation
    {
        /// <summary>Six distinct classes, in class order.</summary>
        public static UnitClass[] Pick(SeededRandom random)
        {
            var pool = new UnitClass[RunRules.CLASS_COUNT];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = (UnitClass)i;
            }

            for (int i = 0; i < RunRules.ROTATION_CLASS_COUNT; i++)
            {
                int j = i + random.NextInt(pool.Length - i);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            var picked = new UnitClass[RunRules.ROTATION_CLASS_COUNT];
            Array.Copy(pool, picked, picked.Length);
            Array.Sort(picked);
            return picked;
        }
    }
}
