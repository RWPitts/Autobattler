using System;

namespace Autobattler.Run
{
    /// <summary>
    /// Every tuning number of the prep rules (shop, bench, party level, merging) and of the Act run (lives, income, map,
    /// rewards, camps, saves), in one place. Money is whole gold and every chance and share is a whole percent, so the
    /// run code never needs fractions.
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

        // The Act run: lives, gold and income.
        public const int STARTING_GOLD = 10;
        public const int STARTING_LIVES = 4;
        public const int MAX_LIVES = 4;
        public const int FIGHT_INCOME_BASE = 4;
        public const int FIGHT_INCOME_CAP = 12;
        public const int WIN_BONUS_GOLD = 2;

        // The Act map: 13 floors of 3 or 4 stops, then the boss floor.
        public const int ACT_FLOORS = 13;
        public const int BOSS_FLOOR = 14;
        public const int MIN_STOPS_PER_FLOOR = 3;
        public const int MAX_STOPS_PER_FLOOR = 4;
        public const int MAX_LINKS_PER_STOP = 2;
        public const int FIGHT_ONLY_FLOORS = 3;
        public const int CAMP_FLOOR = 13;
        public const int MAX_MAP_TRIES = 200;

        // Elites sit on single stops of floors 4 to 12 (never a whole floor). The safest path from floor 1 to the boss meets
        // exactly 1 elite and the riskiest meets 3 or 4, so the player picks how many to fight.
        public const int ELITE_FIRST_FLOOR = 4;
        public const int ELITE_LAST_FLOOR = 12;
        public const int SAFEST_PATH_ELITES = 1;
        public const int MIN_RISKIEST_PATH_ELITES = 3;
        public const int MAX_RISKIEST_PATH_ELITES = 4;
        public const int ELITE_RAISE_TRIES = 100;

        // The other stops: a merchant can only appear from floor 5, and every floor-4 stop must reach one by floor 10.
        public const int MERCHANT_REACH_FLOOR = 4;
        public const int MERCHANT_FIRST_FLOOR = 5;
        public const int MERCHANT_LAST_FLOOR = 10;
        public const int MIN_FIGHT_SHARE_PERCENT = 40;
        public const int MAX_FIGHT_SHARE_PERCENT = 60;
        public const int FIGHT_WEIGHT = 50;
        public const int EVENT_WEIGHT = 20;
        public const int MERCHANT_WEIGHT = 15;
        public const int CAMP_WEIGHT = 15;

        // Enemy stages by floor: early up to floor 4, mid up to floor 9, late after that.
        public const int EARLY_LAST_FLOOR = 4;
        public const int MID_LAST_FLOOR = 9;

        // Elites draw from an early pool up to floor 8 and a late pool after that (floors 9 to 12).
        public const int ELITE_EARLY_LAST_FLOOR = 8;

        // Rewards, events and camps.
        public const int OFFER_SIZE = 3;
        public const int MERCHANT_STAR = 2;
        public const int MERCHANT_PRICE_MULTIPLIER = 3;
        public const int MIN_EVENT_CHOICES = 2;
        public const int MAX_EVENT_CHOICES = 3;
        public const int CAMP_LIVES = 1;
        public const int CAMP_XP = 4;

        public const int SAVE_VERSION = 1;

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

        /// <summary>
        /// The gold a fight on this floor pays, whatever the result: 4 plus the floor number, at most 12, and 2 more for
        /// a win. A draw and a loss pay the same.
        /// </summary>
        public static int FightGold(int floor, FightOutcome outcome)
        {
            int income = Math.Min(FIGHT_INCOME_BASE + floor, FIGHT_INCOME_CAP);
            return outcome == FightOutcome.Win ? income + WIN_BONUS_GOLD : income;
        }

        /// <summary>The enemy stage the normal fights of a floor draw their groups from.</summary>
        public static GroupStage StageOfFloor(int floor)
        {
            if (floor <= EARLY_LAST_FLOOR)
            {
                return GroupStage.Early;
            }

            return floor <= MID_LAST_FLOOR ? GroupStage.Mid : GroupStage.Late;
        }

        /// <summary>The elite pool the elite stops of a floor draw their groups from: Early up to floor 8, Late after that.</summary>
        public static GroupStage EliteStageOfFloor(int floor)
        {
            return floor <= ELITE_EARLY_LAST_FLOOR ? GroupStage.Early : GroupStage.Late;
        }

        /// <summary>What the merchant asks for a 2-star unit of a catalog price: three copies' worth.</summary>
        public static int MerchantPrice(int unitPrice)
        {
            return unitPrice * MERCHANT_PRICE_MULTIPLIER;
        }
    }
}
