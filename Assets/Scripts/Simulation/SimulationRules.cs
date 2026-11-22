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

        public const int MANA_PER_ATTACK = 10;
        public const int MANA_PER_HIT = 5;

        public const int MAX_STAR_LEVEL = 3;
        public const int MAX_CLASSES = 16;

        public const int DEFAULT_ATTACK_RANGE = 1;
        public const int DEFAULT_ATTACK_INTERVAL = 20;
        public const int DEFAULT_MOVE_INTERVAL = 10;
        public const int DEFAULT_CRIT_EVERY = 4;
        public const int DEFAULT_MAX_MANA = 100;

        private static readonly int[] STAR_MULTIPLIERS_PERMILLE = { 1000, 1800, 3240 };

        /// <summary>The HP and attack damage multiplier of a star level (1 to 3), in thousandths.</summary>
        public static int StarMultiplierPermille(int starLevel)
        {
            return STAR_MULTIPLIERS_PERMILLE[starLevel - 1];
        }

        /// <summary>Scales a 1-star amount (HP, attack damage, ability damage or healing) to a star level (1 to 3), rounding down.</summary>
        public static int ScaleByStars(int oneStarAmount, int starLevel)
        {
            return (int)((long)oneStarAmount * StarMultiplierPermille(starLevel) / PERMILLE);
        }
    }
}
