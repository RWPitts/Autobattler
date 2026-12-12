using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// Every tuning number of the battle simulation, in one place. Times are in ticks and ratios are in
    /// thousandths, so the simulation never needs a floating point number.
    /// </summary>
    public static class SimulationRules
    {
        public const int COLUMNS = 7;
        public const int ROWS = 6;
        public const int ROWS_PER_TEAM = 3;

        public const int TICKS_PER_SECOND = 20;

        /// <summary>A safety cap (60 seconds): sudden death ends every fight well before it, so a fight that reaches it is a draw.</summary>
        public const int MAX_TICKS = 1200;

        /// <summary>Sudden death starts on this tick (30 seconds): from then on every living unit loses part of its max HP each second.</summary>
        public const int SUDDEN_DEATH_START_TICKS = 600;

        /// <summary>Sudden death takes this percent of max HP on its first pulse, and this much more on each later pulse (2, 4, 6 ...).</summary>
        public const int SUDDEN_DEATH_STEP_PERCENT = 2;

        public const int PERMILLE = 1000;
        public const int ARMOR_SCALE = 100;
        public const int CRIT_MULTIPLIER_PERMILLE = 1500;
        public const int BACKSTAB_MULTIPLIER = 2;

        /// <summary>A shield fades this many ticks after it was given (4 seconds); a new shield gives the unit a fresh 4 seconds.</summary>
        public const int SHIELD_TICKS = 80;

        /// <summary>
        /// After an ability gear piece fires, it can't fire again for a while; each piece keeps its own wait. A piece set off by its
        /// wearer's passive acting waits GEAR_PASSIVE_WAIT_TICKS (5 seconds); every other piece GEAR_CAST_WAIT_TICKS (2 seconds).
        /// </summary>
        public const int GEAR_CAST_WAIT_TICKS = 40;
        public const int GEAR_PASSIVE_WAIT_TICKS = 100;

        /// <summary>A Guard takes this fraction of the damage aimed at the ally it guards: 1 in GUARD_SHARE_DIVISOR (a half).</summary>
        public const int GUARD_SHARE_DIVISOR = 2;

        /// <summary>A raging unit's attack interval is divided by this (twice as fast), and it heals this percent of the damage its basic attacks deal.</summary>
        public const int RAGE_SPEED_FACTOR = 2;
        public const int RAGE_HEAL_PERCENT = 25;

        /// <summary>A Deadeye doubles its basic attack against an enemy whose HP is below this percent of its max HP.</summary>
        public const int DEADEYE_MULTIPLIER = 2;
        public const int DEADEYE_BELOW_PERCENT = 30;

        /// <summary>Rime Burst freezes every adjacent enemy for this many ticks (1.5 seconds).</summary>
        public const int RIME_BURST_FREEZE_TICKS = 30;

        /// <summary>Quickening hastes every living ally its move heals for this many ticks (3 seconds).</summary>
        public const int QUICKENING_HASTE_TICKS = 60;

        /// <summary>A hexed unit's armor and magic resist are divided by this (halved).</summary>
        public const int HEX_RESIST_DIVISOR = 2;

        /// <summary>A poison lasts this many ticks (4 seconds) and pulses every POISON_PULSE_TICKS, so 4 times.</summary>
        public const int POISON_TICKS = 80;
        public const int POISON_PULSE_TICKS = 20;

        /// <summary>A poisoned or withered unit receives its healing divided by this (half, once). Shields are not healing.</summary>
        public const int POISON_HEALING_DIVISOR = 2;

        /// <summary>A burn lasts this many ticks (3 seconds) and pulses every POISON_PULSE_TICKS, so 3 times. It never cuts healing.</summary>
        public const int BURN_TICKS = 60;

        /// <summary>
        /// The second effects of step 5p.3: a burning cell burns for this many ticks (3 s), Cleave's attack speed lasts this many (3 s), and a
        /// Pickpocket's hit halves the target's mana gain for this many (3 s, refreshed by each hit), by dividing it by MANA_SLOW_DIVISOR.
        /// </summary>
        public const int BURNING_CELL_TICKS = 60;
        public const int CLEAVE_SPEED_TICKS = 60;
        public const int MANA_SLOW_TICKS = 60;
        public const int MANA_SLOW_DIVISOR = 2;

        /// <summary>A hasted unit attacks this percent faster: its attack interval is divided by (100 + HASTE_PERCENT) / 100.</summary>
        public const int HASTE_PERCENT = 30;

        /// <summary>A Stormglass Prism's arc jumps from its target to the nearest other enemy within this many cells (Chebyshev).</summary>
        public const int ARC_RANGE = 2;

        /// <summary>A Raider's charge steps take its move interval divided by this (three times as fast), and at least one tick.</summary>
        public const int FLANK_SPEED_FACTOR = 3;

        /// <summary>The gold a Cutpurse steals with each killing blow.</summary>
        public const int PICKPOCKET_GOLD = 1;

        /// <summary>
        /// The promotion branches of the passive units (GDD Promotions table). Every duration is in ticks: a Gutting Strike's healing
        /// cut (3 s), an Ambush Strike's, Retribution Ward's, Sack's and Trample's stun (1 s), Entwine's root (1.5 s), Suppress's root
        /// (1 s), Hoarfrost's root after the freeze (2 s) and Blood Bond's rage (4 s). A Blood Frenzy divides the target's armor by
        /// BLOOD_FRENZY_ARMOR_DIVISOR (half), a Shatter multiplies the next hit by SHATTER_MULTIPLIER, and a Light Fingers empties the
        /// target's mana every LIGHT_FINGERS_EVERY hits.
        /// </summary>
        public const int HEALING_CUT_TICKS = 60;
        public const int PASSIVE_STUN_TICKS = 20;
        public const int ENTWINE_ROOT_TICKS = 30;
        public const int SUPPRESS_ROOT_TICKS = 20;
        public const int HOARFROST_ROOT_TICKS = 40;
        public const int BLOOD_BOND_RAGE_TICKS = 80;
        public const int BLOOD_FRENZY_ARMOR_DIVISOR = 2;
        public const int SHATTER_MULTIPLIER = 2;
        public const int LIGHT_FINGERS_EVERY = 3;

        /// <summary>The level-14 treants (Grove Keeper): a Snaring Roots treant's root, in ticks (2 s), and the percent of its own max HP each ally in a fallen Heartwood oak's lane heals.</summary>
        public const int SNARING_ROOT_TICKS = 40;
        public const int HEARTWOOD_HEAL_PERCENT = 20;

        /// <summary>
        /// The passive second upgrades (step 5j.2): Intercept's wait between steps (4 s), Spirit Rebuke's charm (2 s), Poison Barbs'
        /// wither (3 s), Snaring Thicket's root (1.5 s) once an enemy has set off its Thorns SNARING_THICKET_EVERY times, Ice Armor's
        /// shield in percent of its max HP, and the percent of max HP an enemy must be below for an Execute. Durations are in ticks.
        /// </summary>
        public const int INTERCEPT_WAIT_TICKS = 80;
        public const int SPIRIT_REBUKE_CHARM_TICKS = 40;
        public const int POISON_BARBS_WITHER_TICKS = 60;
        public const int SNARING_THICKET_ROOT_TICKS = 30;
        public const int SNARING_THICKET_EVERY = 3;
        public const int ICE_ARMOR_SHIELD_PERCENT = 15;
        public const int EXECUTE_BELOW_PERCENT = 15;

        /// <summary>
        /// The passive second upgrades, part 2 (step 5j.2): Silent Raid's Stealth after its charge (2 s), Battle Charge's Haste
        /// (4 s), Distract's charm (1.5 s), Cut and Run's Stealth after a steal (1.5 s) and Edge Ambush's chill (3 s), in ticks.
        /// </summary>
        public const int SILENT_RAID_STEALTH_TICKS = 40;
        public const int BATTLE_CHARGE_HASTE_TICKS = 80;
        public const int DISTRACT_CHARM_TICKS = 30;
        public const int CUT_AND_RUN_STEALTH_TICKS = 30;
        public const int EDGE_AMBUSH_CHILL_TICKS = 60;

        /// <summary>
        /// The class capstones (step 5j.3): Martyrdom's heal on each ally, in percent of the Cleric's max HP; Twin Cast's second
        /// firing, in percent of the move's power; Blink's wait between teleports (4 s); Eagle Eye's range, which covers the whole
        /// board; Bloodlust's damage per enemy fallen next to it, in percent; Wild Growth's time between treants (8 s) and the most
        /// alive at once.
        /// </summary>
        public const int MARTYRDOM_HEAL_PERCENT = 100;
        public const int TWIN_CAST_POWER_PERCENT = 50;
        public const int BLINK_WAIT_TICKS = 80;
        public const int EAGLE_EYE_RANGE = COLUMNS > ROWS ? COLUMNS : ROWS;
        public const int BLOODLUST_PERCENT_PER_FALL = 10;
        public const int WILD_GROWTH_TICKS = 160;
        public const int WILD_GROWTH_MAX_ALIVE = 2;

        /// <summary>
        /// Challenge's reach in cells and how long its taunt holds (3 s); Snares' traps per Ranger and the root a trap gives (2 s).
        /// </summary>
        public const int CHALLENGE_RANGE = 2;
        public const int CHALLENGE_TAUNT_TICKS = 60;
        public const int SNARES_TRAP_COUNT = 2;
        public const int SNARES_ROOT_TICKS = 40;

        /// <summary>
        /// Regrowth's wait before the Druid grows back from its thornbush (5 s) and the HP it comes back at, in percent of its max HP;
        /// Dominate's hold on its target (2 s) and on a boss (1 s); Curse Link's share of a Cursed enemy's damage that hits every other
        /// Cursed enemy, in percent.
        /// </summary>
        public const int REGROWTH_TICKS = 100;
        public const int REGROWTH_HP_PERCENT = 50;
        public const int DOMINATE_TICKS = 40;
        public const int DOMINATE_BOSS_TICKS = 20;
        public const int CURSE_LINK_SHARE_PERCENT = 50;

        public const int MANA_PER_ATTACK = 10;
        public const int MANA_PER_HIT = 5;

        /// <summary>The mana a mana-slowed unit gains from a gain of <paramref name="amount"/>: half, rounded down (10 gives 5, 5 gives 2). The one rule the simulation and the display share.</summary>
        public static int SlowedMana(int amount)
        {
            return amount / MANA_SLOW_DIVISOR;
        }

        // Rank is the player's level (1 to 27); each one above the first adds 10% of the level 1 amounts.
        public const int MAX_RANK = 27;
        public const int RANK_STEP_PERMILLE = 100;
        public const int MAX_CLASSES = 16;

        public const int DEFAULT_ATTACK_RANGE = 1;
        public const int DEFAULT_ATTACK_INTERVAL = 20;
        public const int DEFAULT_MOVE_INTERVAL = 10;
        public const int DEFAULT_CRIT_EVERY = 4;
        public const int DEFAULT_MAX_MANA = 100;

        /// <summary>A unit fights with at most this many gear pieces.</summary>
        public const int MAX_GEAR_PIECES = 3;

        /// <summary>A unit that never crits counts as critting every this many attacks once a Whetstone makes it crit sooner.</summary>
        public const int NEVER_CRIT_BASE = 6;

        /// <summary>Gear never makes a unit crit more often than every this many attacks.</summary>
        public const int MIN_CRIT_EVERY = 2;

        /// <summary>The HP and attack damage multiplier of a rank (1 to 27), in thousandths: 1000 plus 100 for every rank above the first.</summary>
        public static int RankMultiplierPermille(int rank)
        {
            return PERMILLE + RANK_STEP_PERMILLE * (rank - 1);
        }

        /// <summary>Scales a rank 1 amount (HP, attack damage, ability damage or healing) to a rank (1 to 27), rounding down.</summary>
        public static int ScaleByRank(int rankOneAmount, int rank)
        {
            return (int)((long)rankOneAmount * RankMultiplierPermille(rank) / PERMILLE);
        }

        /// <summary>
        /// The percent of max HP sudden death takes on this tick: 0 before <see cref="SUDDEN_DEATH_START_TICKS"/> and on the
        /// ticks between its pulses, which come once a second; <see cref="SUDDEN_DEATH_STEP_PERCENT"/> more on each pulse.
        /// </summary>
        public static int SuddenDeathPercent(int tick)
        {
            int sinceStart = tick - SUDDEN_DEATH_START_TICKS;
            if (sinceStart < 0 || sinceStart % TICKS_PER_SECOND != 0)
            {
                return 0;
            }

            return SUDDEN_DEATH_STEP_PERCENT * (sinceStart / TICKS_PER_SECOND + 1);
        }

        /// <summary>The HP a sudden death pulse takes from a unit: the pulse's percent of its max HP, rounded down, at least 1.</summary>
        public static int SuddenDeathDamage(int maxHp, int percent)
        {
            return Math.Max(1, (int)((long)maxHp * percent / 100));
        }
    }
}
