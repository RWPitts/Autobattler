using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>Every event a run can draw, as assets, in a fixed order (the order is part of the run rules). Builds the run rules' <see cref="EventCatalog"/>.</summary>
    [CreateAssetMenu(fileName = "EventCatalog", menuName = "Autobattler/Run/Event Catalog")]
    public sealed class EventCatalogAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Every event of the Act. The order is part of the rules: the same run seed gives the same map only while it stays the same.")]
        private List<EventAsset> events = new List<EventAsset>();

        public IReadOnlyList<EventAsset> Events => events;

        public EventCatalog BuildCatalog()
        {
            var plain = new List<EventDefinition>(events.Count);
            foreach (EventAsset asset in events)
            {
                if (asset == null)
                {
                    throw new InvalidOperationException("The event catalog " + name + " has an empty slot.");
                }

                plain.Add(asset.ToDefinition());
            }

            return new EventCatalog(plain);
        }
    }
}
