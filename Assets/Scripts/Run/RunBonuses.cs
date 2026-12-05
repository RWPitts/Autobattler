using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The run's leader and the boons taken, and every rule number they change. <see cref="PrepState"/> owns one and
    /// <see cref="RunState"/> sets the leader and adds the boons. With neither (the practice loop, balance code), every
    /// answer is the base rule of <see cref="RunRules"/>. Leaders and boons never touch the fight itself.
    /// </summary>
    public sealed class RunBonuses
    {
        private readonly List<BoonKind> boons = new List<BoonKind>();

        /// <summary>The run's leader, or null before it is picked (and in the practice loop).</summary>
        public LeaderKind? Leader { get; private set; }

        /// <summary>The boons taken, in the order they were picked.</summary>
        public IReadOnlyList<BoonKind> Boons => boons;

        public bool Has(BoonKind boon)
        {
            return boons.Contains(boon);
        }

        /// <summary>The rank at which a unit may pick its promotion branch.</summary>
        public int PromotionRank => Leader == LeaderKind.Drillmaster ? RunRules.DRILLMASTER_PROMOTION_RANK : RunRules.PROMOTION_RANK;

        /// <summary>The rank at which a promoted unit's branch becomes its mastered move.</summary>
        public int MasteryRank => Leader == LeaderKind.Drillmaster ? RunRules.DRILLMASTER_MASTERY_RANK : RunRules.MASTERY_RANK;

        /// <summary>The XP training gives on top of everything the copy stood for.</summary>
        public int TrainXp => Has(BoonKind.Mentor) ? RunRules.MENTOR_TRAIN_XP : RunRules.TRAIN_XP;

        /// <summary>The gold one purchase of party XP costs.</summary>
        public int XpCost => Has(BoonKind.QuickStudy) ? RunRules.QUICK_STUDY_XP_COST : RunRules.XP_PURCHASE_COST;

        /// <summary>The cards of the prep's gear shop.</summary>
        public int GearShopSize => Leader == LeaderKind.Quartermaster ? RunRules.QUARTERMASTER_GEAR_SHOP_SIZE : RunRules.GEAR_SHOP_SIZE;

        /// <summary>The chance, in percent, that a gear shop card is the Masterwork version of its piece (0 without Masterwork Stock).</summary>
        public int MasterworkStockPercent => Has(BoonKind.MasterworkStock) ? RunRules.MASTERWORK_STOCK_PERCENT : 0;

        /// <summary>The units the board holds above the party level's size.</summary>
        public int BoardBonus => Has(BoonKind.WiderRanks) ? RunRules.WIDER_RANKS_BOARD_BONUS : 0;

        /// <summary>The ranks every recruit joins above its usual rank.</summary>
        public int RecruitRankBonus => Has(BoonKind.VeteranRecruits) ? RunRules.VETERAN_RECRUITS_RANK_BONUS : 0;

        /// <summary>The ranks above the recruit rank a die of a pair claims at.</summary>
        public int PairRankBonus => Leader == LeaderKind.Twinbinder ? RunRules.TWINBINDER_PAIR_RANK_BONUS : RunRules.DICE_COMBO_RANK_BONUS;

        /// <summary>The XP every bench unit gains after a won fight.</summary>
        public int BenchXp => Has(BoonKind.ReservesDrill) ? RunRules.RESERVES_DRILL_BENCH_XP : 0;

        /// <summary>The gold an elite win pays on top of the fight's pay.</summary>
        public int EliteBonusGold => Has(BoonKind.BountyHunter) ? RunRules.BOUNTY_HUNTER_GOLD : 0;

        /// <summary>The pieces of gear an elite reward offers beside its <see cref="RunRules.ELITE_FACE_OFFERS"/> face cards.</summary>
        public int EliteGearOfferCount => (Has(BoonKind.BountyHunter) ? RunRules.BOUNTY_HUNTER_OFFERS : RunRules.OFFER_SIZE) - RunRules.ELITE_FACE_OFFERS;

        /// <summary>How many different choices a camp gives.</summary>
        public int CampChoices => Has(BoonKind.LongRest) ? RunRules.LONG_REST_CAMP_CHOICES : RunRules.CAMP_CHOICES;

        /// <summary>The rolls every prep after the first gets.</summary>
        public int RollsPerPrep => Has(BoonKind.ExtraRoll) ? RunRules.EXTRA_ROLL_ROLLS_PER_PREP : RunRules.DICE_ROLLS_PER_PREP;

        /// <summary>The gold a claimed Gold face pays, before a combo's <see cref="RunRules.GOLD_FACE_COMBO_GOLD"/>.</summary>
        public int GoldFaceGold => Has(BoonKind.Fortune) ? RunRules.FORTUNE_GOLD_FACE_GOLD : RunRules.GOLD_FACE_GOLD;

        /// <summary>The gold claiming a die of a pair pays on top of what its face gives (Lucky Pairs; 0 without it).</summary>
        public int PairClaimGold => Has(BoonKind.LuckyPairs) ? RunRules.LUCKY_PAIRS_GOLD : 0;

        /// <summary>Whether the first Rethrow of each prep is free (Loaded Dice).</summary>
        public bool HasFreeRethrow => Has(BoonKind.LoadedDice);

        /// <summary>Whether held unit dice rise a tier at each Rethrow (Steady Hand).</summary>
        public bool RaisesHeldDice => Has(BoonKind.SteadyHand);

        /// <summary>Whether the first unit to fall in each fight costs no hearts (Field Medic).</summary>
        public bool FirstFallIsFree => Has(BoonKind.FieldMedic);

        /// <summary>Whether two normal pieces can be combined during prep, not only at a blacksmith (Field Forge).</summary>
        public bool CanCombineInPrep => Has(BoonKind.FieldForge);

        /// <summary>Whether a promoted unit may switch to its other branch once per prep (Retrain).</summary>
        public bool CanRetrain => Has(BoonKind.Retrain);

        /// <summary>
        /// A unit's worth in hearts by its rank (1 to 9): what it costs when it falls, and what releasing it gives back.
        /// Old Guard takes a heart off units of <see cref="RunRules.OLD_GUARD_FIRST_RANK"/> and up.
        /// </summary>
        public int HeartCost(int rank)
        {
            int discount = Has(BoonKind.OldGuard) && rank >= RunRules.OLD_GUARD_FIRST_RANK ? RunRules.OLD_GUARD_HEART_DISCOUNT : 0;
            return RunRules.HeartCost(rank) - discount;
        }

        /// <summary>What selling a piece gives back: Quartermaster sells normal and combined pieces for their full price, anything else sells for <see cref="GearCatalogEntry.SellPrice"/>.</summary>
        public int SellPrice(GearCatalogEntry entry)
        {
            bool isFullPrice = Leader == LeaderKind.Quartermaster && (entry.Kind == GearKind.Normal || entry.Kind == GearKind.Combined);
            return isFullPrice ? entry.Price : entry.SellPrice;
        }

        /// <summary>The Treasurer's gold after a won fight for the gold held before its pay (0 for any other leader).</summary>
        public int SavingsGold(int goldHeld)
        {
            return Leader == LeaderKind.Treasurer ? Math.Min(goldHeld / RunRules.TREASURER_GOLD_STEP, RunRules.TREASURER_MAX_GOLD) : 0;
        }

        /// <summary>Sets the run's leader, once.</summary>
        internal void SetLeader(LeaderKind leader)
        {
            if (Leader.HasValue)
            {
                throw new InvalidOperationException("The run already has a leader.");
            }

            Leader = leader;
        }

        /// <summary>Takes a boon, which applies from now on; a boon is taken at most once.</summary>
        internal void AddBoon(BoonKind boon)
        {
            if (Has(boon))
            {
                throw new InvalidOperationException("The run already has the boon " + boon + ".");
            }

            boons.Add(boon);
        }
    }
}
