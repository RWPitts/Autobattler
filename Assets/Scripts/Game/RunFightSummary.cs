namespace Autobattler
{
    /// <summary>What a fight of a run did, for the result screen: the gold it paid (and how much of it Pickpocket stole), the hearts left and how many of the player's units fell.</summary>
    public readonly struct RunFightSummary
    {
        public RunFightSummary(int goldGained, int hearts, int fallenCount, int pickpocketGold = 0)
        {
            GoldGained = goldGained;
            Hearts = hearts;
            FallenCount = fallenCount;
            PickpocketGold = pickpocketGold;
        }

        /// <summary>The gold the fight paid; 0 for a loss, which is only a try.</summary>
        public int GoldGained { get; }

        public int Hearts { get; }

        /// <summary>How many of the player's units fell (summons aside): each cost its hearts, or waits on the Fallen screen when the hearts fell short.</summary>
        public int FallenCount { get; }

        /// <summary>The gold the player's Cutpurses stole that was paid with the fight's gold (already part of <see cref="GoldGained"/>); 0 when none, or after a loss.</summary>
        public int PickpocketGold { get; }
    }
}
