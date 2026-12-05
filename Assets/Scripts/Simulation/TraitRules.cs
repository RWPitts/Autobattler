namespace Autobattler.Simulation
{
    /// <summary>
    /// The tuning numbers of the traits (see <see cref="TraitCounts"/>): the breakpoints and the origin effects. Placeholders
    /// until the QA balance pass. Times are in ticks (20 a second).
    /// </summary>
    public static class TraitRules
    {
        /// <summary>An origin's first breakpoint: this many different units of it on the board.</summary>
        public const int ORIGIN_SMALL = 2;

        /// <summary>An origin's second breakpoint. Its effect adds to the first one's.</summary>
        public const int ORIGIN_FULL = 4;

        /// <summary>Radiant: the aura heals every this many ticks (once a second), the first pulse on this tick.</summary>
        public const int RADIANT_PULSE_TICKS = 20;

        /// <summary>Radiant (2): each pulse heals an ally this percent of its own max HP.</summary>
        public const int RADIANT_HEAL_PERCENT = 2;

        /// <summary>Radiant (2): the aura reaches allies this many cells from a Radiant unit (Chebyshev).</summary>
        public const int RADIANT_RANGE = 1;

        /// <summary>Radiant (4): each pulse heals this percent of max HP instead.</summary>
        public const int RADIANT_FULL_HEAL_PERCENT = 4;

        /// <summary>Radiant (4): the aura reaches this many cells instead.</summary>
        public const int RADIANT_FULL_RANGE = 2;

        /// <summary>Frostborn (2): an enemy whose hit damages a Frostborn unit is Chilled this long (3 seconds); a new Chill refreshes it.</summary>
        public const int CHILL_TICKS = 60;

        /// <summary>A Chilled unit's attacks take this percent longer.</summary>
        public const int CHILL_SLOW_PERCENT = 30;

        /// <summary>Frostborn (4): the Chill that makes this many in a row (without the Chill wearing off) freezes the unit.</summary>
        public const int FROSTBORN_CHILLS_TO_FREEZE = 3;

        /// <summary>Frostborn (4): how long that freeze lasts (1.5 seconds).</summary>
        public const int FROSTBORN_FREEZE_TICKS = 30;

        /// <summary>Emberborn (2): the damage of each pulse of an Emberborn unit's burn at rank 1, scaled by its rank.</summary>
        public const int EMBERBORN_BURN_PER_PULSE = 20;

        /// <summary>Stormborn (2): the speed burst every Stormborn unit starts the fight with lasts this long (3 seconds).</summary>
        public const int STORMBORN_BURST_TICKS = 60;

        /// <summary>A speed burst makes attacks and steps this percent faster (their intervals are divided by 1.5).</summary>
        public const int STORMBORN_BURST_PERCENT = 50;

        /// <summary>Stormborn (4): every this many basic attacks of a Stormborn unit, lightning arcs to a second enemy.</summary>
        public const int STORMBORN_ARC_EVERY = 3;

        /// <summary>Stormborn (4): the arc deals this percent of the attack's base damage, as magic damage.</summary>
        public const int STORMBORN_ARC_PERCENT = 50;

        /// <summary>Feyborn (4): the unit whose hit a Feyborn unit ignored is Charmed this long (2 seconds): it can't attack or cast.</summary>
        public const int FEYBORN_CHARM_TICKS = 40;

        /// <summary>Hollow (2): whenever any unit falls, each living Hollow unit heals this percent of its max HP.</summary>
        public const int HOLLOW_HEAL_PERCENT = 5;

        /// <summary>Hollow (4): the Hollow unit saved at 1 HP then heals this percent of its max HP.</summary>
        public const int HOLLOW_SAVE_HEAL_PERCENT = 25;
    }
}
