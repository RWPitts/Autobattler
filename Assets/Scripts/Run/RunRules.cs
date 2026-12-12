using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Every tuning number of the prep rules (Recruit dice, bench, board size per Act, unit levels and training) and of the Act run (hearts, income, map,
    /// rewards, camps, saves), in one place. Money is whole gold and every chance and share is a whole percent, so the
    /// run code never needs fractions.
    /// </summary>
    public static class RunRules
    {
        public const int CLASS_COUNT = 8;
        public const int ROTATION_CLASS_COUNT = 6;

        public const int PERCENT = 100;

        public const int BENCH_SLOTS = 8;

        // Unit levels (the code calls them ranks): XP to the next level is LEVEL_XP_STEP x the current level. Every unit XP
        // gain is multiplied by the Act's XP scale (ActXpScale). Only a won fight gives XP: WIN_UNIT_XP to every unit on the
        // board. Training with a copy gives TRAIN_XP plus the XP the copy earned since it joined. Releasing a unit gives no
        // XP or gold back (a run gives its hearts back).
        public const int LEVEL_XP_STEP = 5;
        public const int WIN_UNIT_XP = 1;
        public const int TRAIN_XP = 5;

        /// <summary>Mentor: the XP training gives instead of <see cref="TRAIN_XP"/> (plus the copy's earned XP as usual).</summary>
        public const int MENTOR_TRAIN_XP = 2 * TRAIN_XP;

        /// <summary>Reserves Drill: the XP every bench unit gains after a won fight.</summary>
        public const int RESERVES_DRILL_BENCH_XP = 1;

        /// <summary>Ascension: the level of the fourth promotion pick, another class's rule.</summary>
        public const int ASCENSION_LEVEL = 23;

        /// <summary>Legend: from this level the class's other capstone is on too. Not a pick.</summary>
        public const int LEGEND_LEVEL = 26;

        /// <summary>The level from which a unit has at least 2 gear slots.</summary>
        public const int SECOND_SLOT_LEVEL = 8;

        /// <summary>The level from which a unit has 3 gear slots.</summary>
        public const int THIRD_SLOT_LEVEL = 17;

        // The levels of the 4 promotion picks, in pick order: the branch (one of 2, reshaping the unit's own move), the
        // branch's upgrade (its mastery or its second upgrade), the class's capstone (one of 2) and Ascension.
        private static readonly int[] PICK_LEVELS = { 5, 14, 20, ASCENSION_LEVEL };

        // Drillmaster: each of the first 3 picks comes 2 levels early; Ascension doesn't.
        private static readonly int[] DRILLMASTER_PICK_LEVELS = { 3, 12, 18, ASCENSION_LEVEL };

        /// <summary>Veteran Recruits: the levels every recruit (a claimed face or a reward unit) joins above its usual level, never past the top level.</summary>
        public const int VETERAN_RECRUITS_RANK_BONUS = 2;

        /// <summary>The Acts of a run.</summary>
        public const int ACT_COUNT = 9;

        /// <summary>The Act the run is in. The run has only Act 1 until step 6b records the Act.</summary>
        public const int CURRENT_ACT = 1;

        /// <summary>The levels a spread team's level may be exceeded by on an enemy unit (<see cref="ExpectedLevelAtFloor(int)"/>).</summary>
        public const int ENEMY_LEVEL_MARGIN = 2;

        /// <summary>The level at which a unit may make a promotion pick: 5 for the branch, 14 for its upgrade, 20 for the capstone, 23 for Ascension.</summary>
        public static int PickLevel(PromotionPick pick)
        {
            return PICK_LEVELS[PickIndex(pick)];
        }

        /// <summary>Drillmaster: the level of a promotion pick instead of <see cref="PickLevel"/> (3, 12, 18 and 23).</summary>
        public static int DrillmasterPickLevel(PromotionPick pick)
        {
            return DRILLMASTER_PICK_LEVELS[PickIndex(pick)];
        }

        private static int PickIndex(PromotionPick pick)
        {
            if (pick < PromotionPick.Branch || pick > PromotionPick.Ascension)
            {
                throw new ArgumentOutOfRangeException(nameof(pick));
            }

            return (int)pick - (int)PromotionPick.Branch;
        }

        /// <summary>The gear slots a unit of a level has at least; a camp's Forge opens the next one early.</summary>
        public static int SlotsAtLevel(int level)
        {
            if (level >= THIRD_SLOT_LEVEL)
            {
                return MAX_SLOTS;
            }

            return level >= SECOND_SLOT_LEVEL ? START_SLOTS + 1 : START_SLOTS;
        }

        /// <summary>The level recruits join at in an Act (1 to 9): 1, 4, 7 … 25.</summary>
        public static int ActStartingLevel(int act)
        {
            if (act < 1 || act > ACT_COUNT)
            {
                throw new ArgumentOutOfRangeException(nameof(act));
            }

            return 3 * act - 2;
        }

        /// <summary>What every unit XP gain is multiplied by in an Act: its starting level, so a level takes about as many fights in every Act.</summary>
        public static int ActXpScale(int act)
        {
            return ActStartingLevel(act);
        }

        /// <summary>
        /// The XP a claimed Training face gives: <paramref name="trainXp"/> (<see cref="RunBonuses.TrainXp"/>, so Mentor
        /// doubles it), times <see cref="BIG_TRAINING_XP_FACTOR"/> for Big Training, times the Act's XP scale, and in a pair
        /// or a triple times <see cref="TRAINING_COMBO_XP_NUMERATOR"/> over <see cref="TRAINING_COMBO_XP_DENOMINATOR"/>, rounded down.
        /// </summary>
        public static int TrainingFaceXp(int trainXp, bool isBig, bool inCombo, int act)
        {
            int xp = trainXp * (isBig ? BIG_TRAINING_XP_FACTOR : 1) * ActXpScale(act);
            return inCombo ? xp * TRAINING_COMBO_XP_NUMERATOR / TRAINING_COMBO_XP_DENOMINATOR : xp;
        }

        /// <summary>
        /// The flat XP a copy gives when it trains a unit: <paramref name="trainXp"/> (<see cref="RunBonuses.TrainXp"/>) times the
        /// Act's XP scale, and <see cref="TRAINING_BONUS_PERCENT_PER_LEVEL"/> percent more for each of the claim's
        /// <paramref name="bonusLevels"/>, rounded down. The XP the copy earned in fights is added by the caller, without the bonus.
        /// </summary>
        public static int CopyTrainingXp(int trainXp, int bonusLevels, int act)
        {
            return trainXp * ActXpScale(act) * (PERCENT + TRAINING_BONUS_PERCENT_PER_LEVEL * bonusLevels) / PERCENT;
        }

        /// <summary>The gold a paid Rethrow costs after <paramref name="paidBefore"/> paid ones this prep: <see cref="RETHROW_COST"/>, then <see cref="RETHROW_COST_STEP"/> more each time.</summary>
        public static int RethrowCost(int paidBefore)
        {
            return RETHROW_COST + RETHROW_COST_STEP * paidBefore;
        }

        /// <summary>Keeps an event's authored level unless the Act's starting level is higher.</summary>
        public static int RewardRecruitRank(int authoredRank, int act)
        {
            if (authoredRank < 1 || authoredRank > SimulationRules.MAX_RANK)
            {
                throw new ArgumentOutOfRangeException(nameof(authoredRank));
            }

            return Math.Max(authoredRank, ActStartingLevel(act));
        }

        /// <summary>A spread team's level on a floor of the current Act (<see cref="ExpectedLevelAtFloor(int, int)"/>).</summary>
        public static int ExpectedLevelAtFloor(int floor)
        {
            return ExpectedLevelAtFloor(CURRENT_ACT, floor);
        }

        /// <summary>
        /// A spread team's level on a floor (1 to the boss floor) of an Act: the Act's starting level on floor 1, rising
        /// evenly to 3 x the Act at the boss (rounded down between).
        /// </summary>
        public static int ExpectedLevelAtFloor(int act, int floor)
        {
            if (floor < 1 || floor > BOSS_FLOOR)
            {
                throw new ArgumentOutOfRangeException(nameof(floor));
            }

            int start = ActStartingLevel(act);
            int rise = 3 * act - start;
            return start + rise * (floor - 1) / (BOSS_FLOOR - 1);
        }

        /// <summary>The highest level an enemy unit fights at on a floor of the current Act: <see cref="ExpectedLevelAtFloor(int)"/> plus <see cref="ENEMY_LEVEL_MARGIN"/>.</summary>
        public static int EnemyLevelCap(int floor)
        {
            return Math.Min(ExpectedLevelAtFloor(floor) + ENEMY_LEVEL_MARGIN, SimulationRules.MAX_RANK);
        }

        /// <summary>The units elites and the boss field beyond the Act's board size.</summary>
        public const int ELITE_BOSS_EXTRA_UNITS = 1;

        // The Act run: hearts, gold and income. Hearts pay for every unit that falls in a fight, won or lost; there is no cap
        // and running out of them never ends the run by itself.
        public const int STARTING_GOLD = 10;
        public const int STARTING_HEARTS = 30;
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

        // Blacksmiths: 1 or 2 per map, on stops of floors 4 to 12 left free by the elites.
        public const int BLACKSMITH_FIRST_FLOOR = 4;
        public const int BLACKSMITH_LAST_FLOOR = 12;
        public const int MIN_BLACKSMITHS = 1;
        public const int MAX_BLACKSMITHS = 2;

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
        /// <summary>The cards an elite reward shows: <see cref="ELITE_FACE_OFFERS"/> face cards and the rest gear.</summary>
        public const int OFFER_SIZE = 3;

        /// <summary>The earned face cards among an elite reward's cards (the rest are gear).</summary>
        public const int ELITE_FACE_OFFERS = 1;
        public const int MIN_EVENT_CHOICES = 2;
        public const int MAX_EVENT_CHOICES = 3;
        public const int CAMP_HEARTS = 10;

        /// <summary>How many of its choices a camp gives.</summary>
        public const int CAMP_CHOICES = 1;

        /// <summary>Long Rest: how many different choices a camp gives instead of <see cref="CAMP_CHOICES"/>.</summary>
        public const int LONG_REST_CAMP_CHOICES = 2;

        /// <summary>Bounty Hunter: the gold an elite win pays on top of the fight's pay.</summary>
        public const int BOUNTY_HUNTER_GOLD = 4;

        /// <summary>Bounty Hunter: the cards an elite reward shows instead of <see cref="OFFER_SIZE"/> (one more piece of gear).</summary>
        public const int BOUNTY_HUNTER_OFFERS = 4;

        // Leaders: after New Run the player picks 1 of LEADER_OFFERS different leaders, with no reroll.

        /// <summary>The leaders a new run offers.</summary>
        public const int LEADER_OFFERS = 3;

        /// <summary>Captain: the level the picked unit joins at (the offer is one unit of each of the run's classes, <see cref="ROTATION_CLASS_COUNT"/> in all).</summary>
        public const int CAPTAIN_UNIT_RANK = 3;

        /// <summary>Treasurer: after a won fight, 1 gold for every this many gold held (before the fight's pay).</summary>
        public const int TREASURER_GOLD_STEP = 10;

        /// <summary>Treasurer: the most gold one win's saving pays.</summary>
        public const int TREASURER_MAX_GOLD = 3;

        // Boons: three picks per run of 1 of BOON_OFFERS different boons not taken yet, with one free reroll per pick.
        // Pick 1 is due after the player leaves a stop on FIRST_BOON_PICK_FLOOR; pick 2 after the first elite win or
        // after SECOND_BOON_PICK_FLOOR, whichever comes first; pick 3 after THIRD_BOON_PICK_FLOOR.

        /// <summary>The boons a pick offers.</summary>
        public const int BOON_OFFERS = 3;

        /// <summary>The boon picks of a run.</summary>
        public const int BOON_PICKS = 3;

        /// <summary>The floor after which the first boon pick is due.</summary>
        public const int FIRST_BOON_PICK_FLOOR = 3;

        /// <summary>The floor after which the second boon pick is due when no elite has been won yet.</summary>
        public const int SECOND_BOON_PICK_FLOOR = 7;

        /// <summary>The floor after which the third boon pick is due.</summary>
        public const int THIRD_BOON_PICK_FLOOR = 10;

        // A unit's worth in hearts, by level: 1 for levels 1 to 9, 2 for levels 10 to 18, 3 for levels 19 to 27. A unit that
        // falls costs it, and releasing a unit gives it back.
        public const int HEART_COST_RANKS_PER_HEART = 9;

        /// <summary>Old Guard: the lowest level whose units cost <see cref="OLD_GUARD_HEART_DISCOUNT"/> heart less.</summary>
        public const int OLD_GUARD_FIRST_RANK = 10;

        /// <summary>Old Guard: the hearts taken off the worth of a unit of <see cref="OLD_GUARD_FIRST_RANK"/> and up.</summary>
        public const int OLD_GUARD_HEART_DISCOUNT = 1;

        // Recruit dice: the only way prep recruits units, claimed for free.

        /// <summary>How many Recruit dice are thrown at once.</summary>
        public const int DICE_COUNT = 3;

        /// <summary>The faces on each Recruit die.</summary>
        public const int DIE_FACES = 6;

        /// <summary>The rolls (one claim or one pass each) every prep after the first gets.</summary>
        public const int DICE_ROLLS_PER_PREP = 3;

        /// <summary>The rolls of the first prep, so the first fight starts with a full board.</summary>
        public const int DICE_FIRST_PREP_ROLLS = 7;

        /// <summary>The gold the first paid Rethrow of a prep costs.</summary>
        public const int RETHROW_COST = 2;

        /// <summary>The gold each further paid Rethrow in the same prep costs more than the last (2, 3, 4 …); the price is back to <see cref="RETHROW_COST"/> in the next prep.</summary>
        public const int RETHROW_COST_STEP = 1;

        // Every claim bonus is a count of bonus levels. Fielded, each is +1 level above the Act's starting level; used to
        // train, each is +TRAINING_BONUS_PERCENT_PER_LEVEL percent on the copy's flat training XP. They add up.

        /// <summary>The bonus levels a die of a pair claims with.</summary>
        public const int PAIR_BONUS_LEVELS = 1;

        /// <summary>The bonus levels a die of a triple claims with.</summary>
        public const int TRIPLE_BONUS_LEVELS = 2;

        /// <summary>The bonus levels a Gilded die adds, on top of its pair or triple.</summary>
        public const int GILDED_BONUS_LEVELS = 2;

        /// <summary>The bonus levels an Echo die of a pair or a triple claims with (instead of a pair's or a triple's).</summary>
        public const int ECHO_COMBO_BONUS_LEVELS = 1;

        /// <summary>Twinbinder: the bonus levels a die of a pair (an Echo pair too) claims with instead of <see cref="PAIR_BONUS_LEVELS"/>; a triple's stay as they are.</summary>
        public const int TWINBINDER_PAIR_BONUS_LEVELS = 2;

        /// <summary>The percent of the flat training XP each bonus level adds when the claim trains a unit.</summary>
        public const int TRAINING_BONUS_PERCENT_PER_LEVEL = 50;

        // A new die has DIE_FACES - DIE_BASIC_FACES Class faces and DIE_BASIC_FACES basic faces (Gold, Gear or Training);
        // the other kinds are earned (see FaceKind).

        /// <summary>The basic faces (Gold, Gear or Training, at random) on each new die; the rest of its faces are Class faces of different run classes.</summary>
        public const int DIE_BASIC_FACES = 1;

        /// <summary>Big Training: how many times the Training XP a Big Training face gives.</summary>
        public const int BIG_TRAINING_XP_FACTOR = 2;

        /// <summary>A Training face of a pair or a triple gives its XP times this over <see cref="TRAINING_COMBO_XP_DENOMINATOR"/> (half as much again), rounded down.</summary>
        public const int TRAINING_COMBO_XP_NUMERATOR = 3;

        /// <summary>See <see cref="TRAINING_COMBO_XP_NUMERATOR"/>.</summary>
        public const int TRAINING_COMBO_XP_DENOMINATOR = 2;

        /// <summary>The gold a claimed Gold face pays.</summary>
        public const int GOLD_FACE_GOLD = 4;

        /// <summary>The gold a Gold face of a pair or a triple pays on top of <see cref="GOLD_FACE_GOLD"/>.</summary>
        public const int GOLD_FACE_COMBO_GOLD = 2;

        /// <summary>The normal pieces a Gear face of a pair or a triple offers to pick one from (a lone Gear face gives one piece).</summary>
        public const int GEAR_PICK_PIECES = 2;

        /// <summary>The most Gold and Gear faces, counted together, one die may hold, so recruiting is never cut off.</summary>
        public const int GOLD_GEAR_FACES_PER_DIE = 2;

        /// <summary>The earned face cards the merchant sells beside its gear.</summary>
        public const int MERCHANT_FACE_OFFERS = 2;

        /// <summary>The gold an earned face card costs at the merchant.</summary>
        public const int MERCHANT_FACE_PRICE = 6;

        /// <summary>The gold the blacksmith asks to Gild a plain class face (turn it into a Gilded face of its class).</summary>
        public const int GILD_COST = 5;

        /// <summary>Banner-Bearer: the spare Class faces, of a class the player picks, the run starts with.</summary>
        public const int BANNER_FACES = 3;

        /// <summary>The gold a normal stat piece of gear costs.</summary>
        public const int NORMAL_GEAR_PRICE = 3;

        /// <summary>The gold a Masterwork stat piece of gear costs.</summary>
        public const int MASTERWORK_GEAR_PRICE = 6;

        /// <summary>The gold an ability piece of gear costs.</summary>
        public const int ABILITY_GEAR_PRICE = 8;

        /// <summary>The normal pieces the prep's gear shop offers at once.</summary>
        public const int GEAR_SHOP_SIZE = 4;

        /// <summary>Quartermaster: the pieces the gear shop offers instead of <see cref="GEAR_SHOP_SIZE"/>.</summary>
        public const int QUARTERMASTER_GEAR_SHOP_SIZE = 5;

        /// <summary>Masterwork Stock: the chance, in percent, that a gear shop card is the Masterwork version of its piece, at the normal price.</summary>
        public const int MASTERWORK_STOCK_PERCENT = 20;

        /// <summary>The gold a new set of gear shop pieces costs (a reroll also clears the freeze).</summary>
        public const int GEAR_REROLL_COST = 2;

        /// <summary>The Masterwork pieces the merchant sells.</summary>
        public const int MERCHANT_MASTERWORK_PIECES = 2;

        /// <summary>The ability pieces the merchant sells.</summary>
        public const int MERCHANT_ABILITY_PIECES = 2;

        /// <summary>The share of its price a piece sold from the Armory gives back (rounded down).</summary>
        public const int GEAR_SELL_PERCENT = 50;

        // Quartermaster sells normal and combined pieces for their full price; Masterwork and ability pieces still sell for
        // GEAR_SELL_PERCENT, so a shop Masterwork from Masterwork Stock can't be sold for a profit.

        /// <summary>The gold the blacksmith asks to combine two normal pieces into one (sacrificing is free).</summary>
        public const int COMBINE_COST = 3;

        /// <summary>The gear slots a unit starts with.</summary>
        public const int START_SLOTS = 1;

        /// <summary>The most gear slots a unit can have (a camp's Forge adds one at a time).</summary>
        public const int MAX_SLOTS = 3;

        /// <summary>Wider Ranks: the units the board holds above the Act's size.</summary>
        public const int WIDER_RANKS_BOARD_BONUS = 1;

        /// <summary>Lucky Pairs: the gold claiming a die of a pair pays on top of what its face gives (not a triple's die).</summary>
        public const int LUCKY_PAIRS_GOLD = 2;

        /// <summary>Extra Roll: the rolls every prep after the first gets instead of <see cref="DICE_ROLLS_PER_PREP"/>.</summary>
        public const int EXTRA_ROLL_ROLLS_PER_PREP = 4;

        /// <summary>Fortune: the gold a claimed Gold face pays instead of <see cref="GOLD_FACE_GOLD"/> (the combo's gold still on top).</summary>
        public const int FORTUNE_GOLD_FACE_GOLD = 7;

        /// <summary>Gilded Path: the Gilded faces, each of a class the player picks, that go to the spare faces on taking it.</summary>
        public const int GILDED_PATH_FACES = 2;

        /// <summary>Steady Hand: the bonus levels a held unit die gains at each Rethrow it sits through, up to <see cref="STEADY_HAND_MAX_BONUS_LEVELS"/>.</summary>
        public const int STEADY_HAND_BONUS_PER_RETHROW = 1;

        /// <summary>Steady Hand: the most bonus levels a held unit die gains.</summary>
        public const int STEADY_HAND_MAX_BONUS_LEVELS = 2;

        public const int SAVE_VERSION = 20;
        public const int MIN_SUPPORTED_SAVE_VERSION = 19;

        // How many units the board holds in Acts 1 to 9.
        private static readonly int[] ACT_BOARD_SIZES = { 3, 4, 4, 5, 5, 6, 6, 7, 7 };

        /// <summary>How many units the player may place on the board in an Act (1 to 9), before any boon's bonus.</summary>
        public static int ActBoardSize(int act)
        {
            return ACT_BOARD_SIZES[act - 1];
        }

        /// <summary>The most units an enemy group of this kind fields in an Act: the Act's board size, plus <see cref="ELITE_BOSS_EXTRA_UNITS"/> for elites and the boss.</summary>
        public static int EnemyUnitLimit(GroupKind kind, int act)
        {
            bool fieldsExtra = kind == GroupKind.Elite || kind == GroupKind.Boss;
            return ActBoardSize(act) + (fieldsExtra ? ELITE_BOSS_EXTRA_UNITS : 0);
        }

        /// <summary>
        /// The gold a fight on this floor pays: for a win, 4 plus the floor number (at most 12) and 2 more. A loss is only a
        /// try that must be fought again, so it pays nothing.
        /// </summary>
        public static int FightGold(int floor, FightOutcome outcome)
        {
            int income = Math.Min(FIGHT_INCOME_BASE + floor, FIGHT_INCOME_CAP);
            return outcome == FightOutcome.Win ? income + WIN_BONUS_GOLD : 0;
        }

        /// <summary>The gold the player's Cutpurses stole in a fight pays like the fight's income does: after a win only.</summary>
        public static int PickpocketPay(int stolen, FightOutcome outcome)
        {
            return outcome == FightOutcome.Win ? stolen : 0;
        }

        /// <summary>
        /// Everything a fight of the run pays: its income (<see cref="FightGold"/>) plus what the Cutpurses stole
        /// (<see cref="PickpocketPay"/>). Nothing for a loss.
        /// </summary>
        public static int FightPay(int floor, FightOutcome outcome, int stolen)
        {
            return FightGold(floor, outcome) + PickpocketPay(stolen, outcome);
        }

        /// <summary>The gold a run starts with.</summary>
        public static int StartingGold()
        {
            return STARTING_GOLD;
        }

        /// <summary>
        /// What a piece of gear of this kind costs. Combined pieces are made, never bought, so they have no price of their own
        /// (<see cref="CombinedGearPrice"/>).
        /// </summary>
        public static int GearPrice(GearKind kind)
        {
            switch (kind)
            {
                case GearKind.Normal:
                    return NORMAL_GEAR_PRICE;
                case GearKind.Masterwork:
                    return MASTERWORK_GEAR_PRICE;
                case GearKind.Ability:
                    return ABILITY_GEAR_PRICE;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "This kind of gear has no price.");
            }
        }

        /// <summary>What a combined piece is worth: the prices of its two pieces together. It is never on sale; selling it gives back <see cref="GearSellPrice"/> of this.</summary>
        public static int CombinedGearPrice(int firstPrice, int secondPrice)
        {
            return firstPrice + secondPrice;
        }

        /// <summary>What selling a piece with this price from the Armory gives back: <see cref="GEAR_SELL_PERCENT"/> of it, rounded down.</summary>
        public static int GearSellPrice(int price)
        {
            return price * GEAR_SELL_PERCENT / PERCENT;
        }

        /// <summary>A unit's worth in hearts by its level (1 to 27): what it costs when it falls, and what releasing it gives back.</summary>
        public static int HeartCost(int rank)
        {
            return 1 + (rank - 1) / HEART_COST_RANKS_PER_HEART;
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
    }
}
