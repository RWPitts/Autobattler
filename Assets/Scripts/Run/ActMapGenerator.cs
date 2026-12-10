using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Makes a run's map from its seed. A drawn map that breaks a rule (see <see cref="MapChecker"/>) is thrown away and
    /// the next one is drawn from the same random sequence, up to a fixed number of tries, so the same seed always gives
    /// the same map.
    /// </summary>
    internal static class ActMapGenerator
    {
        public static ActMap Generate(int seed, RunContent content, bool tutorial = false)
        {
            var random = new SeededRandom(RunSeeds.Map(seed));
            for (int attempt = 0; attempt < RunRules.MAX_MAP_TRIES; attempt++)
            {
                ActMap map = Candidate(random, content, tutorial);
                if (MapChecker.IsValid(map))
                {
                    return map;
                }
            }

            throw new InvalidOperationException("No valid map for seed " + seed + " in " + RunRules.MAX_MAP_TRIES + " tries.");
        }

        /// <summary>One drawn map, valid or not.</summary>
        internal static ActMap Candidate(SeededRandom random, RunContent content, bool tutorial = false)
        {
            var blueprint = new MapBlueprint(random);
            MapLinker.LinkAll(blueprint, random);
            StopTypePlanner.Assign(blueprint, random);
            StopContentAssigner.Assign(blueprint, content, random, tutorial);
            return blueprint.ToMap();
        }
    }
}
