using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>One stop of the Act map. It never changes once the map is made.</summary>
    public sealed class MapStop
    {
        internal MapStop(StopId id, StopType type, string groupId, string eventId, IReadOnlyList<StopId> links)
        {
            Id = id;
            Type = type;
            GroupId = groupId;
            EventId = eventId;
            Links = links;
        }

        public StopId Id { get; }
        public StopType Type { get; }

        /// <summary>The enemy group of a fight, elite or boss stop; null for any other stop.</summary>
        public string GroupId { get; }

        /// <summary>The event of an event stop; null for any other stop.</summary>
        public string EventId { get; }

        /// <summary>The stops of the next floor the player can move to from here (empty for the boss).</summary>
        public IReadOnlyList<StopId> Links { get; }

        public bool HasEnemy => Type == StopType.Fight || Type == StopType.Elite || Type == StopType.Boss;
    }
}
