namespace Autobattler.Run
{
    /// <summary>
    /// What a typical player has for recruiting on a floor: <see cref="BalanceRules.RECRUIT_SPEND_PERCENT"/> of the gold of
    /// the run so far (every earlier floor a won fight), spent on rethrows, and the rolls of every prep so far.
    /// </summary>
    public static class DiceEconomy
    {
        /// <summary>The recruiting share of the starting gold plus that of every fight before this floor, all won, each rounded to the nearest gold.</summary>
        public static int GoldBeforeFloor(int floor)
        {
            int gold = RecruitShare(RunRules.StartingGold());
            for (int earlier = 1; earlier < floor; earlier++)
            {
                gold += RecruitShare(RunRules.FightPay(earlier, FightOutcome.Win, 0));
            }

            return gold;
        }

        /// <summary>The rethrows paid for by this floor's prep: whole rethrows from the recruiting gold.</summary>
        public static int RethrowsBeforeFloor(int floor)
        {
            return GoldBeforeFloor(floor) / RunRules.RETHROW_COST;
        }

        /// <summary>The board size at this floor's prep.</summary>
        public static int BoardSizeAtFloor(int floor)
        {
            return RunRules.ActBoardSize(RunRules.CURRENT_ACT);
        }

        /// <summary>The rolls of one prep: more at the first, since the run starts with an empty board.</summary>
        public static int RollsAtPrep(int floor)
        {
            return floor == 1 ? RunRules.DICE_FIRST_PREP_ROLLS : RunRules.DICE_ROLLS_PER_PREP;
        }

        /// <summary>Every roll, so every possible claim, of the preps up to and including this floor's.</summary>
        public static int ClaimsByFloor(int floor)
        {
            return RunRules.DICE_FIRST_PREP_ROLLS + (floor - 1) * RunRules.DICE_ROLLS_PER_PREP;
        }

        private static int RecruitShare(int gold)
        {
            return (gold * BalanceRules.RECRUIT_SPEND_PERCENT + RunRules.PERCENT / 2) / RunRules.PERCENT;
        }
    }
}
