using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Hands out events in a random order without repeating one until every event has been dealt, then shuffles them
    /// again (so a map with more event stops than events repeats as little as it can).
    /// </summary>
    internal sealed class EventDeck
    {
        private readonly EventCatalog catalog;
        private readonly SeededRandom random;
        private readonly List<string> remaining = new List<string>();

        public EventDeck(EventCatalog catalog, SeededRandom random)
        {
            this.catalog = catalog;
            this.random = random;
        }

        public string Next()
        {
            if (remaining.Count == 0)
            {
                foreach (EventDefinition definition in catalog.Events)
                {
                    remaining.Add(definition.Id);
                }
            }

            int pick = random.NextInt(remaining.Count);
            string id = remaining[pick];
            remaining.RemoveAt(pick);
            return id;
        }
    }
}
