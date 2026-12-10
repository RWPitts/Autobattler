namespace Autobattler.Run
{
    /// <summary>The party's level and XP. The level sets the dice odds; the Act sets the board size.</summary>
    public sealed class PartyLevel
    {
        private readonly RunBonuses bonuses;

        /// <param name="bonuses">The run's leader and boons (Wider Ranks adds to the board size); null for the base rules.</param>
        public PartyLevel(RunBonuses bonuses = null)
        {
            this.bonuses = bonuses;
        }

        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public bool IsMax => Level >= RunRules.MAX_PARTY_LEVEL;

        /// <summary>How many units the board holds: the Act's size (<see cref="RunRules.ActBoardSize"/>) plus any boon's bonus.</summary>
        public int BoardSize => RunRules.ActBoardSize(RunRules.CURRENT_ACT) + (bonuses?.BoardBonus ?? 0);

        /// <summary>The XP needed to reach the next level; 0 at the maximum level.</summary>
        public int XpToNext => RunRules.XpToNext(Level);

        /// <summary>Sets the level and XP straight from a save; the caller has checked they fit the level table.</summary>
        internal void Restore(int level, int xp)
        {
            Level = level;
            Xp = xp;
        }

        /// <summary>Adds XP. Leftover XP carries over on a level-up; at the maximum level XP is not kept.</summary>
        internal void AddXp(int amount)
        {
            Xp += amount;
            while (!IsMax && Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
            }

            if (IsMax)
            {
                Xp = 0;
            }
        }
    }
}
