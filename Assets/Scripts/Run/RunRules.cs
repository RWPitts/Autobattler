namespace Autobattler.Run
{
    /// <summary>
    /// Every tuning number of the prep rules (shop, bench, party level, merging), in one place. Money is whole gold
    /// and shop odds are whole percents, so the run code never needs a floating point number.
    /// </summary>
    public static class RunRules
    {
        public const int CLASS_COUNT = 8;
        public const int ROTATION_CLASS_COUNT = 6;

        public const int PRICE_TIERS = 3;
        public const int SHOP_SIZE = 3;
        public const int PERCENT = 100;

        public const int REROLL_COST = 2;
        public const int XP_PURCHASE_COST = 4;
        public const int XP_PURCHASE_AMOUNT = 4;
        public const int FIGHT_XP = 2;

        public const int BENCH_SLOTS = 8;
        public const int MERGE_COPIES = 3;

        public const int MAX_PARTY_LEVEL = 6;

        private static readonly int[] BOARD_SIZES = { 3, 4, 5, 6, 7, 8 };

        private static readonly int[] XP_TO_NEXT = { 2, 6, 10, 20, 32 };

        // Rows are party levels 1 to 6; columns are the 1, 2 and 3 gold units.
        private static readonly int[,] SHOP_ODDS_PERCENT =
        {
            { 100, 0, 0 },
            { 75, 25, 0 },
            { 55, 35, 10 },
            { 40, 40, 20 },
            { 30, 40, 30 },
            { 25, 40, 35 },
        };

        /// <summary>How many units a party level may place on the board (level 1 to 6).</summary>
        public static int BoardSize(int partyLevel)
        {
            return BOARD_SIZES[partyLevel - 1];
        }

        /// <summary>The XP a party level needs to reach the next one; 0 at the maximum level.</summary>
        public static int XpToNext(int partyLevel)
        {
            return partyLevel >= MAX_PARTY_LEVEL ? 0 : XP_TO_NEXT[partyLevel - 1];
        }

        /// <summary>The chance, in percent, that a shop card is a unit of this price (1 to 3 gold) at a party level.</summary>
        public static int ShopOddsPercent(int partyLevel, int price)
        {
            return SHOP_ODDS_PERCENT[partyLevel - 1, price - 1];
        }
    }
}
