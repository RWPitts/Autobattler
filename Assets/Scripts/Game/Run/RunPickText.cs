using Autobattler.Run;

namespace Autobattler
{
    /// <summary>
    /// The names and lines of the leaders and boons (<c>leader.&lt;id&gt;.name</c>, <c>boon.&lt;id&gt;.line</c>), with the rule
    /// numbers filled in, and the id each one's picture is styled by (<c>pick-art--&lt;id&gt;</c> in RunPicks.uss).
    /// </summary>
    public static class RunPickText
    {
        private const string ART_CLASS_PREFIX = "pick-art--";

        public static string IdOf(LeaderKind leader)
        {
            switch (leader)
            {
                case LeaderKind.Drillmaster: return "drillmaster";
                case LeaderKind.Captain: return "captain";
                case LeaderKind.BannerBearer: return "banner_bearer";
                case LeaderKind.Twinbinder: return "twinbinder";
                case LeaderKind.Quartermaster: return "quartermaster";
                default: return "treasurer";
            }
        }

        public static string IdOf(BoonKind boon)
        {
            switch (boon)
            {
                case BoonKind.ReservesDrill: return "reserves_drill";
                case BoonKind.Mentor: return "mentor";
                case BoonKind.FieldMedic: return "field_medic";
                case BoonKind.BountyHunter: return "bounty_hunter";
                case BoonKind.LongRest: return "long_rest";
                case BoonKind.FieldForge: return "field_forge";
                case BoonKind.Retrain: return "retrain";
                case BoonKind.WiderRanks: return "wider_ranks";
                case BoonKind.VeteranRecruits: return "veteran_recruits";
                case BoonKind.OldGuard: return "old_guard";
                case BoonKind.LoadedDice: return "loaded_dice";
                case BoonKind.LuckyPairs: return "lucky_pairs";
                case BoonKind.SteadyHand: return "steady_hand";
                case BoonKind.ExtraRoll: return "extra_roll";
                case BoonKind.GildedPath: return "gilded_path";
                case BoonKind.Fortune: return "fortune";
                default: return "masterwork_stock";
            }
        }

        public static string NameOf(LeaderKind leader)
        {
            return GameText.Get("leader." + IdOf(leader) + ".name");
        }

        public static string NameOf(BoonKind boon)
        {
            return GameText.Get("boon." + IdOf(boon) + ".name");
        }

        public static string LineOf(LeaderKind leader)
        {
            return GameText.Format("leader." + IdOf(leader) + ".line", NumbersOf(leader));
        }

        public static string LineOf(BoonKind boon)
        {
            return GameText.Format("boon." + IdOf(boon) + ".line", NumbersOf(boon));
        }

        /// <summary>The style class that gives an element the leader's portrait.</summary>
        public static string ArtClassOf(LeaderKind leader)
        {
            return ART_CLASS_PREFIX + IdOf(leader);
        }

        /// <summary>The style class that gives an element the boon's icon.</summary>
        public static string ArtClassOf(BoonKind boon)
        {
            return ART_CLASS_PREFIX + IdOf(boon);
        }

        private static object[] NumbersOf(LeaderKind leader)
        {
            switch (leader)
            {
                case LeaderKind.Drillmaster: return new object[] { RunRules.DrillmasterPickLevel(PromotionPick.Branch), RunRules.DrillmasterPickLevel(PromotionPick.Upgrade), RunRules.DrillmasterPickLevel(PromotionPick.Capstone) };
                case LeaderKind.Captain: return new object[] { RunRules.CAPTAIN_UNIT_RANK };
                case LeaderKind.BannerBearer: return new object[] { RunRules.BANNER_FACES };
                case LeaderKind.Twinbinder: return new object[] { RunRules.TWINBINDER_PAIR_BONUS_LEVELS, RunRules.TWINBINDER_PAIR_BONUS_LEVELS * RunRules.TRAINING_BONUS_PERCENT_PER_LEVEL };
                case LeaderKind.Quartermaster: return new object[] { RunRules.QUARTERMASTER_GEAR_SHOP_SIZE };
                default: return new object[] { RunRules.TREASURER_GOLD_STEP, RunRules.TREASURER_MAX_GOLD };
            }
        }

        private static object[] NumbersOf(BoonKind boon)
        {
            switch (boon)
            {
                case BoonKind.ReservesDrill: return new object[] { RunRules.RESERVES_DRILL_BENCH_XP };
                case BoonKind.Mentor: return new object[] { RunRules.MENTOR_TRAIN_XP };
                case BoonKind.BountyHunter: return new object[] { RunRules.BOUNTY_HUNTER_GOLD, RunRules.BOUNTY_HUNTER_OFFERS };
                case BoonKind.LongRest: return new object[] { RunRules.LONG_REST_CAMP_CHOICES };
                case BoonKind.WiderRanks: return new object[] { RunRules.WIDER_RANKS_BOARD_BONUS };
                case BoonKind.VeteranRecruits: return new object[] { RunRules.VETERAN_RECRUITS_RANK_BONUS };
                case BoonKind.OldGuard: return new object[] { RunRules.OLD_GUARD_FIRST_RANK, RunRules.OLD_GUARD_HEART_DISCOUNT };
                case BoonKind.MasterworkStock: return new object[] { RunRules.MASTERWORK_STOCK_PERCENT };
                case BoonKind.LuckyPairs: return new object[] { RunRules.LUCKY_PAIRS_GOLD };
                case BoonKind.SteadyHand: return new object[] { RunRules.STEADY_HAND_BONUS_PER_RETHROW, RunRules.STEADY_HAND_BONUS_PER_RETHROW * RunRules.TRAINING_BONUS_PERCENT_PER_LEVEL, RunRules.STEADY_HAND_MAX_BONUS_LEVELS };
                case BoonKind.ExtraRoll: return new object[] { RunRules.EXTRA_ROLL_ROLLS_PER_PREP };
                case BoonKind.GildedPath: return new object[] { RunRules.GILDED_PATH_FACES };
                case BoonKind.Fortune: return new object[] { RunRules.FORTUNE_GOLD_FACE_GOLD };
                default: return new object[0];
            }
        }
    }
}
