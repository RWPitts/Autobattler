namespace Autobattler.Simulation
{
    /// <summary>
    /// The tuning numbers of the traits (see <see cref="TraitCounts"/>): the breakpoints, the origin effects and the class effects. Placeholders
    /// until the QA balance pass. Times are in ticks (20 a second).
    /// </summary>
    public static class TraitRules
    {
        /// <summary>An origin's first breakpoint: this many different units of it on the board.</summary>
        public const int ORIGIN_SMALL = 2;

        /// <summary>An origin's second breakpoint. Its effect adds to the first one's.</summary>
        public const int ORIGIN_FULL = 4;

        /// <summary>A class's first breakpoint: this many different units of it on the board.</summary>
        public const int CLASS_SMALL = 2;

        /// <summary>A class's second breakpoint. Its effect adds to the first one's.</summary>
        public const int CLASS_FULL = 3;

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

        /// <summary>Paladin (2): each Paladin starts the fight with a shield of this percent of its max HP; (3) the ally behind it gets one of its own max HP too.</summary>
        public const int PALADIN_SHIELD_PERCENT = 15;

        /// <summary>Druid (2): the thornbush a fallen Druid leaves has this percent of the Druid's rank 1 max HP, scaled by the Druid's rank.</summary>
        public const int DRUID_THORNBUSH_HP_PERCENT = 40;

        /// <summary>Druid (3): the thornbush's Thorns return this much damage per melee hit at rank 1, scaled by rank.</summary>
        public const int DRUID_THORNBUSH_THORNS = 20;

        /// <summary>Wizard (2): each Wizard starts the fight with this much mana, on top of any gear's.</summary>
        public const int WIZARD_START_MANA = 30;

        /// <summary>Wizard (3): when a Wizard casts, every other Wizard on its team gains this much mana.</summary>
        public const int WIZARD_SHARE_MANA = 15;

        /// <summary>Ranger (2): a Ranger's hits deal this percent more per cell of distance beyond 1.</summary>
        public const int RANGER_DAMAGE_PER_CELL_PERCENT = 10;

        /// <summary>Ranger (3): Rangers reach this many cells farther.</summary>
        public const int RANGER_BONUS_RANGE = 1;

        /// <summary>Warlock (2): a Warlock's cast Curses its enemy target this long (4 seconds).</summary>
        public const int WARLOCK_CURSE_TICKS = 80;

        /// <summary>A Cursed unit takes this percent more damage from hits.</summary>
        public const int CURSE_DAMAGE_PERCENT = 20;

        /// <summary>Barbarian (2): a Barbarian's hits deal this percent more per living enemy next to it; (3) hits on it deal this percent less per one.</summary>
        public const int BARBARIAN_PER_ENEMY_PERCENT = 10;

        /// <summary>Barbarian: at most this many enemies next to it count.</summary>
        public const int BARBARIAN_MAX_ENEMIES = 3;

        /// <summary>Rogue (3): after a killing blow a Rogue is Stealthed this long (1.5 seconds): no enemy targets it.</summary>
        public const int ROGUE_STEALTH_TICKS = 30;
    }
}
