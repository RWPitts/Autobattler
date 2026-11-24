using System.Collections.Generic;

namespace Autobattler
{
    /// <summary>What a fight of a run did, for the result screen: the gold it paid (and how much of it Pickpocket stole), the hearts left, which units became Wounded and how many fell.</summary>
    public readonly struct RunFightSummary
    {
        public RunFightSummary(int goldGained, int hearts, IReadOnlyList<int> woundedUnitIds, int fallenCount, bool isUnpaidBoss, int pickpocketGold = 0)
        {
            GoldGained = goldGained;
            Hearts = hearts;
            WoundedUnitIds = woundedUnitIds;
            FallenCount = fallenCount;
            IsUnpaidBoss = isUnpaidBoss;
            PickpocketGold = pickpocketGold;
        }

        public int GoldGained { get; }
        public int Hearts { get; }

        /// <summary>The unit ids (in the fight) of the player's units that fell in a win or a draw and are now Wounded.</summary>
        public IReadOnlyList<int> WoundedUnitIds { get; }

        /// <summary>How many of the player's units died in a loss; the Fallen screen comes next.</summary>
        public int FallenCount { get; }

        /// <summary>True when the Act boss was not beaten: it paid no gold.</summary>
        public bool IsUnpaidBoss { get; }

        /// <summary>The gold the player's Cutpurses stole that was paid with the fight's gold (already part of <see cref="GoldGained"/>); 0 when none, or when an unbeaten boss paid nothing.</summary>
        public int PickpocketGold { get; }
    }
}
