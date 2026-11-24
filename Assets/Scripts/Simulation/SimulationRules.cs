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
        public const int MAX_TICKS = 800;

        public const int PERMILLE = 1000;
        public const int ARMOR_SCALE = 100;
        public const int CRIT_MULTIPLIER_PERMILLE = 1500;
        public const int BACKSTAB_MULTIPLIER = 2;

        /// <summary>A shield fades this many ticks after it was given (4 seconds); a new shield gives the unit a fresh 4 seconds.</summary>
        public const int SHIELD_TICKS = 80;

        /// <summary>A Guard takes this fraction of the damage aimed at the ally it guards: 1 in GUARD_SHARE_DIVISOR (a half).</summary>
        public const int GUARD_SHARE_DIVISOR = 2;

        /// <summary>A raging unit's attack interval is divided by this (twice as fast), and it heals this percent of the damage its basic attacks deal.</summary>
        public const int RAGE_SPEED_FACTOR = 2;
        public const int RAGE_HEAL_PERCENT = 25;

        public const int MANA_PER_ATTACK = 10;
        public const int MANA_PER_HIT = 5;

        public const int MAX_RANK = 9;
        public const int RANK_STEP_PERMILLE = 250;
        public const int MAX_CLASSES = 16;

        public const int DEFAULT_ATTACK_RANGE = 1;
        public const int DEFAULT_ATTACK_INTERVAL = 20;
        public const int DEFAULT_MOVE_INTERVAL = 10;
        public const int DEFAULT_CRIT_EVERY = 4;
        public const int DEFAULT_MAX_MANA = 100;

        /// <summary>The HP and attack damage multiplier of a rank (1 to 9), in thousandths: 1000 plus 250 for every rank above the first.</summary>
        public static int RankMultiplierPermille(int rank)
        {
            return PERMILLE + RANK_STEP_PERMILLE * (rank - 1);
        }

        /// <summary>Scales a rank 1 amount (HP, attack damage, ability damage or healing) to a rank (1 to 9), rounding down.</summary>
        public static int ScaleByRank(int rankOneAmount, int rank)
        {
            return (int)((long)rankOneAmount * RankMultiplierPermille(rank) / PERMILLE);
        }

        /// <summary>The HP a Wounded unit starts its fight with: half its max HP, rounded down, at least 1.</summary>
        public static int WoundedStartHp(int maxHp)
        {
            return Math.Max(1, maxHp / 2);
        }
    }
}
