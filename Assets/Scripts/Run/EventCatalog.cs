using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>Every event a run can draw. The order is part of the rules: the same seed picks the same events only while it holds.</summary>
    public sealed class EventCatalog
    {
        private readonly EventDefinition[] events;

        public EventCatalog(IEnumerable<EventDefinition> events)
        {
            var ids = new HashSet<string>();
            var list = new List<EventDefinition>();
            foreach (EventDefinition definition in events)
            {
                if (definition == null || !ids.Add(definition.Id))
                {
                    throw new ArgumentException("The event catalog has a missing or repeated event.", nameof(events));
                }

                list.Add(definition);
            }

            this.events = list.ToArray();
        }

        public IReadOnlyList<EventDefinition> Events => events;

        /// <summary>The event with this id, or null.</summary>
        public EventDefinition Find(string id)
        {
            foreach (EventDefinition definition in events)
            {
                if (definition.Id == id)
                {
                    return definition;
                }
            }

            return null;
        }
    }
}
