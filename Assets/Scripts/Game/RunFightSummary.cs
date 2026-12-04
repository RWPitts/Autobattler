namespace Autobattler
{
    /// <summary>What a fight of a run did, for the result screen: whether it was won, the gold it paid (and how much of it Pickpocket stole), the hearts paid for the fallen and those left, and how many of the player's units fell.</summary>
    public readonly struct RunFightSummary
    {
        public RunFightSummary(bool isWin, int goldGained, int hearts, int heartsPaid, int fallenCount, int pickpocketGold = 0)
        {
            IsWin = isWin;
            GoldGained = goldGained;
            Hearts = hearts;
            HeartsPaid = heartsPaid;
            FallenCount = fallenCount;
            PickpocketGold = pickpocketGold;
        }

        /// <summary>Whether the fight was won; a loss is a try, fought again from the same stop.</summary>
        public bool IsWin { get; }

        /// <summary>The gold the fight paid; 0 for a loss, which is only a try.</summary>
        public int GoldGained { get; }

        /// <summary>The hearts left after paying for the fallen.</summary>
        public int Hearts { get; }

        /// <summary>The hearts the fallen cost, paid at once; 0 when none fell or the hearts fell short (the Fallen screen then decides).</summary>
        public int HeartsPaid { get; }

        /// <summary>How many of the player's units fell (summons aside): each cost its hearts, or waits on the Fallen screen when the hearts fell short.</summary>
        public int FallenCount { get; }

        /// <summary>The gold the player's Cutpurses stole that was paid with the fight's gold (already part of <see cref="GoldGained"/>); 0 when none, or after a loss.</summary>
        public int PickpocketGold { get; }
    }
}
