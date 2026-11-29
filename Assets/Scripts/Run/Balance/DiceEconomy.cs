namespace Autobattler.Run
{
    /// <summary>
    /// What a typical player has for recruiting on a floor: <see cref="BalanceRules.RECRUIT_SPEND_PERCENT"/> of the gold of
    /// the run so far (every earlier floor a won fight), <see cref="BalanceRules.DICE_XP_SPEND_PERCENT"/> of that spent on
    /// XP in whole purchases and the rest on rethrows, the party level that XP and the fights give, and the rolls of every
    /// prep so far.
    /// </summary>
    public static class DiceEconomy
    {
        /// <summary>The recruiting share of the starting gold plus that of every fight before this floor, all won, each rounded to the nearest gold.</summary>
        public static int GoldBeforeFloor(int floor)
        {
            int gold = RecruitShare(RunRules.StartingGold());
            for (int earlier = 1; earlier < floor; earlier++)
            {
                gold += RecruitShare(RunRules.FightPay(earlier, FightOutcome.Win, false, 0));
            }

            return gold;
        }

        /// <summary>The XP bought by this floor's prep: whole purchases from the XP share of the gold.</summary>
        public static int XpBoughtBeforeFloor(int floor)
        {
            int xpGold = GoldBeforeFloor(floor) * BalanceRules.DICE_XP_SPEND_PERCENT / RunRules.PERCENT;
            return xpGold / RunRules.XP_PURCHASE_COST * RunRules.XP_PURCHASE_AMOUNT;
        }

        /// <summary>The rethrows paid for by this floor's prep: whole rethrows from the gold not set aside for XP.</summary>
        public static int RethrowsBeforeFloor(int floor)
        {
            int gold = GoldBeforeFloor(floor);
            int rethrowGold = gold - gold * BalanceRules.DICE_XP_SPEND_PERCENT / RunRules.PERCENT;
            return rethrowGold / RunRules.RETHROW_COST;
        }

        /// <summary>The party level at this floor's prep: the XP of the fights before it plus the XP bought.</summary>
        public static int PartyLevelAtFloor(int floor)
        {
            var level = new PartyLevel();
            level.AddXp((floor - 1) * RunRules.FIGHT_XP + XpBoughtBeforeFloor(floor));
            return level.Level;
        }

        /// <summary>The board size at this floor's prep.</summary>
        public static int BoardSizeAtFloor(int floor)
        {
            return RunRules.BoardSize(PartyLevelAtFloor(floor));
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
