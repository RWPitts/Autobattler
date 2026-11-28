using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Every tuning number of the prep rules (shop, bench, party level, ranks and training) and of the Act run (hearts, income, map,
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

        // Unit ranks: XP to the next rank is RANK_XP_BASE + RANK_XP_STEP x (rank - 1). A unit gets FIGHT_UNIT_XP for every
        // fight it is on the board for, and WIN_UNIT_XP more when the fight is won. Training with a copy gives TRAIN_XP
        // (plus everything the copy stood for). Selling returns price x (rank + SELL_RANK_OFFSET) / SELL_RANK_DIVISOR.
        public const int RANK_XP_BASE = 4;
        public const int RANK_XP_STEP = 3;
        public const int FIGHT_UNIT_XP = 2;
        public const int WIN_UNIT_XP = 1;
        public const int TRAIN_XP = 4;
        public const int SELL_RANK_OFFSET = 3;
        public const int SELL_RANK_DIVISOR = 4;

        /// <summary>The rank at which a unit may pick one of its 2 promotion branches, which reshapes its own move.</summary>
        public const int PROMOTION_RANK = 4;

        /// <summary>The rank at which a promoted unit's branch becomes its mastered move.</summary>
        public const int MASTERY_RANK = 7;

        /// <summary>The minimum rank a recruit joins at.</summary>
        public const int RECRUIT_RANK = 2;

        /// <summary>Starts recruits at rank 2, then gives replacements one rank above the party from level 3 onward.</summary>
        public static int RecruitRankAtPartyLevel(int partyLevel)
        {
            if (partyLevel < 1 || partyLevel > MAX_PARTY_LEVEL)
            {
                throw new ArgumentOutOfRangeException(nameof(partyLevel));
            }

            return partyLevel < 3 ? RECRUIT_RANK : partyLevel + 1;
        }

        /// <summary>Preserves an event's authored rank unless campaign progress calls for a stronger recruit.</summary>
        public static int RewardRecruitRank(int authoredRank, int partyLevel)
        {
            if (authoredRank < 1 || authoredRank > SimulationRules.MAX_RANK)
            {
                throw new ArgumentOutOfRangeException(nameof(authoredRank));
            }

            return Math.Max(authoredRank, RecruitRankAtPartyLevel(partyLevel));
        }

        public const int MAX_PARTY_LEVEL = 6;

        // The Act run: hearts, gold and income. Hearts heal Wounded units and bring back units that died; there is no cap and
        // running out of them never ends the run.
        public const int STARTING_GOLD = 10;
        public const int STARTING_HEARTS = 10;
        public const int HEAL_COST = 1;
        public const int FIGHT_INCOME_BASE = 4;
        public const int FIGHT_INCOME_CAP = 12;
        public const int WIN_BONUS_GOLD = 2;

        // The Act map: 13 floors of 3 or 4 stops, then the boss floor.
        public const int ACT_FLOORS = 13;
        public const int BOSS_FLOOR = 14;
        public const int MIN_STOPS_PER_FLOOR = 3;
        public const int MAX_STOPS_PER_FLOOR = 4;
        public const int MAX_LINKS_PER_STOP = 2;
        // A link climbs or drops at most this part of the floor's height (a stop's place on its floor is (index + 0.5) / stops),
        // which is one row of a 3-stop floor, so the curved roads stay clear of the stops they pass. Links into the boss are free.
        public const int LINK_SHIFT_PARTS = 3;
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
        public const int MERCHANT_RANK = 3;
        public const int MERCHANT_PRICE_MULTIPLIER = 3;
        public const int MIN_EVENT_CHOICES = 2;
        public const int MAX_EVENT_CHOICES = 3;
        public const int CAMP_HEARTS = 3;
        public const int CAMP_XP = 4;

        // Bringing back a unit that died costs hearts by rank: 1 for ranks 1 to 3, 2 for ranks 4 to 6, 3 for ranks 7 to 9.
        public const int BRING_BACK_RANKS_PER_COST = 3;

        // Dice mode: units are claimed for free from the Recruit dice, so the run pays only the shop's spare gold.

        /// <summary>The share of the shop's gold (start, fight pay, merchant prices) a Dice run gets, in percent.</summary>
        public const int DICE_GOLD_PERCENT = 35;

        /// <summary>How many Recruit dice a Dice run throws at once.</summary>
        public const int DICE_COUNT = 3;

        /// <summary>The faces on each Recruit die.</summary>
        public const int DIE_FACES = 6;

        /// <summary>The rolls (one claim or one pass each) every prep after the first gets.</summary>
        public const int DICE_ROLLS_PER_PREP = 3;

        /// <summary>The rolls of the first prep, so the first fight starts with about as many units as the shop gives.</summary>
        public const int DICE_FIRST_PREP_ROLLS = 7;

        /// <summary>The gold a new throw of the same roll costs.</summary>
        public const int RETHROW_COST = 2;

        /// <summary>How many faces one carve at a camp turns into the chosen class.</summary>
        public const int CARVE_FACES = 2;

        public const int SAVE_VERSION = 7;
        public const int MIN_SUPPORTED_SAVE_VERSION = 6;

        private static readonly int[] BOARD_SIZES = { 3, 4, 5, 6, 7, 8 };

        private static readonly int[] XP_TO_NEXT = { 2, 4, 6, 8, 10 };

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

        // Dice faces cost nothing, so from level 4 they roll at lower odds than the shop: levels 4 and 5 at the shop's
        // level 3 odds, level 6 at its level 4 odds.
        private static readonly int[,] DICE_ODDS_PERCENT =
        {
            { 100, 0, 0 },
            { 75, 25, 0 },
            { 55, 35, 10 },
            { 55, 35, 10 },
            { 55, 35, 10 },
            { 40, 40, 20 },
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

        /// <summary>The chance, in percent, that a Dice face rolls a unit of this price (1 to 3 gold) at a party level.</summary>
        public static int DiceOddsPercent(int partyLevel, int price)
        {
            return DICE_ODDS_PERCENT[partyLevel - 1, price - 1];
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

        /// <summary>
        /// The gold a fight of the run pays. Like <see cref="FightGold(int, FightOutcome)"/>, except that the Act boss pays
        /// nothing for a loss or a draw, so it can't be retried for income forever.
        /// </summary>
        public static int FightGold(int floor, FightOutcome outcome, bool isBoss)
        {
            return isBoss && outcome != FightOutcome.Win ? 0 : FightGold(floor, outcome);
        }

        /// <summary>
        /// The gold the player's Cutpurses stole in a fight pays like the fight's income does: after a win, a loss or a draw, but not
        /// at the Act boss unless the boss was beaten.
        /// </summary>
        public static int PickpocketPay(int stolen, FightOutcome outcome, bool isBoss)
        {
            return isBoss && outcome != FightOutcome.Win ? 0 : stolen;
        }

        /// <summary>
        /// Everything a fight of the run pays: its income (<see cref="FightGold(int, FightOutcome, bool)"/>) plus what the
        /// Cutpurses stole (<see cref="PickpocketPay"/>). A Dice run gets <see cref="DiceGold"/> of the sum, rounded once.
        /// </summary>
        public static int FightPay(int floor, FightOutcome outcome, bool isBoss, int stolen, RunMode mode)
        {
            int shopPay = FightGold(floor, outcome, isBoss) + PickpocketPay(stolen, outcome, isBoss);
            return mode == RunMode.Dice ? DiceGold(shopPay) : shopPay;
        }

        /// <summary>The gold a run starts with: 10 in the shop, its <see cref="DiceGold"/> share (4) with the dice.</summary>
        public static int StartingGold(RunMode mode)
        {
            return mode == RunMode.Dice ? DiceGold(STARTING_GOLD) : STARTING_GOLD;
        }

        /// <summary>A Dice run's share of a shop amount of gold (0 or more): <see cref="DICE_GOLD_PERCENT"/> of it, rounded to the nearest whole gold.</summary>
        public static int DiceGold(int shopGold)
        {
            if (shopGold < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(shopGold));
            }

            return (shopGold * DICE_GOLD_PERCENT + PERCENT / 2) / PERCENT;
        }

        /// <summary>The hearts it costs to bring back a unit of this rank (1 to 9) that died in a loss.</summary>
        public static int BringBackCost(int rank)
        {
            return 1 + (rank - 1) / BRING_BACK_RANKS_PER_COST;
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

        /// <summary>The first floor a group of this kind and stage can appear on (an enemy group's ranks rise from there).</summary>
        public static int FirstFloorOfGroup(GroupKind kind, GroupStage stage)
        {
            switch (kind)
            {
                case GroupKind.Boss:
                    return BOSS_FLOOR;
                case GroupKind.Elite:
                    return stage == GroupStage.Early ? ELITE_FIRST_FLOOR : ELITE_EARLY_LAST_FLOOR + 1;
                default:
                    return stage == GroupStage.Early ? 1 : (stage == GroupStage.Mid ? EARLY_LAST_FLOOR + 1 : MID_LAST_FLOOR + 1);
            }
        }

        /// <summary>The last floor a group of this kind and stage can appear on.</summary>
        public static int LastFloorOfGroup(GroupKind kind, GroupStage stage)
        {
            switch (kind)
            {
                case GroupKind.Boss:
                    return BOSS_FLOOR;
                case GroupKind.Elite:
                    return stage == GroupStage.Early ? ELITE_EARLY_LAST_FLOOR : ELITE_LAST_FLOOR;
                default:
                    return stage == GroupStage.Early ? EARLY_LAST_FLOOR : (stage == GroupStage.Mid ? MID_LAST_FLOOR : ACT_FLOORS);
            }
        }

        /// <summary>What the merchant asks for a rank 3 unit of a catalog price: three copies' worth, or its <see cref="DiceGold"/> share (1, 2 or 3) in a Dice run.</summary>
        public static int MerchantPrice(int unitPrice, RunMode mode = RunMode.Shop)
        {
            int shopPrice = unitPrice * MERCHANT_PRICE_MULTIPLIER;
            return mode == RunMode.Dice ? DiceGold(shopPrice) : shopPrice;
        }
    }
}
