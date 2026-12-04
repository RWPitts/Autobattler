using System;

namespace Autobattler.Run
{
    /// <summary>
    /// What a run draws from: the units the dice can show, the enemy groups, the events and the gear. The game layer builds it from
    /// assets; tests build it in code. Every pool a map needs must have something in it.
    /// </summary>
    public sealed class RunContent
    {
        public RunContent(UnitCatalog units, EnemyGroupCatalog groups, EventCatalog events, GearCatalog gear)
        {
            Gear = gear ?? throw new ArgumentNullException(nameof(gear));
            Units = units ?? throw new ArgumentNullException(nameof(units));
            Groups = groups ?? throw new ArgumentNullException(nameof(groups));
            Events = events ?? throw new ArgumentNullException(nameof(events));

            foreach (GroupStage stage in Enum.GetValues(typeof(GroupStage)))
            {
                Require(groups.NormalGroups(stage).Count > 0, "a normal enemy group for the " + stage + " stage");
            }

            Require(groups.EliteGroups(GroupStage.Early).Count > 0, "an elite enemy group in the Early pool (floors 4 to 8)");
            Require(groups.EliteGroups(GroupStage.Late).Count > 0, "an elite enemy group in the Late pool (floors 9 to 12)");
            Require(groups.BossGroups().Count > 0, "a boss enemy group");
            Require(events.Events.Count > 0, "an event");
        }

        public UnitCatalog Units { get; }
        public EnemyGroupCatalog Groups { get; }
        public EventCatalog Events { get; }

        /// <summary>Every piece of gear the run can hand out.</summary>
        public GearCatalog Gear { get; }

        private static void Require(bool condition, string what)
        {
            if (!condition)
            {
                throw new ArgumentException("A run needs " + what + ".");
            }
        }
    }
}
