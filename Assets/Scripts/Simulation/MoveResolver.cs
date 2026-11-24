using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>
    /// Settles contested cells. When two or more units want the same cell in one tick, none of them moves, and
    /// each treats that cell as blocked the next time it plans.
    /// </summary>
    internal static class MoveResolver
    {
        /// <summary>Intents and units are indexed by unit id.</summary>
        public static void Resolve(UnitIntent[] intents, IReadOnlyList<BattleUnit> units)
        {
            for (int i = 0; i < intents.Length; i++)
            {
                if (!intents[i].HasDestination)
                {
                    continue;
                }

                for (int j = i + 1; j < intents.Length; j++)
                {
                    if (intents[j].HasDestination && intents[j].Destination == intents[i].Destination)
                    {
                        intents[i].MarkBlocked();
                        intents[j].MarkBlocked();
                    }
                }
            }

            for (int i = 0; i < intents.Length; i++)
            {
                if (intents[i].IsBlocked)
                {
                    units[i].BlockedCell = intents[i].Destination;
                }
            }
        }
    }
}
