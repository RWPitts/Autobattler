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

        /// <summary>
        /// The rethrows paid for by this floor's prep when the recruiting gold goes on them as soon as it comes: each prep
        /// buys while its climbing price (<see cref="RunRules.RethrowCost"/>, back to the start every prep) is affordable.
        /// </summary>
        public static int RethrowsBeforeFloor(int floor)
        {
            int rethrows = 0;
            int spent = 0;
            for (int prep = 1; prep <= floor; prep++)
            {
                int gold = GoldBeforeFloor(prep);
                for (int paid = 0; spent + RunRules.RethrowCost(paid) <= gold; paid++)
                {
                    spent += RunRules.RethrowCost(paid);
                    rethrows++;
                }
            }

            return rethrows;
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
