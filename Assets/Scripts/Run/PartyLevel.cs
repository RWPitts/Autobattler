namespace Autobattler.Run
{
    /// <summary>The party's level and XP. The level sets the board size and the shop odds.</summary>
    public sealed class PartyLevel
    {
        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public bool IsMax => Level >= RunRules.MAX_PARTY_LEVEL;
        public int BoardSize => RunRules.BoardSize(Level);

        /// <summary>The XP needed to reach the next level; 0 at the maximum level.</summary>
        public int XpToNext => RunRules.XpToNext(Level);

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
