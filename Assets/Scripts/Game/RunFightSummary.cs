using System.Collections.Generic;

namespace Autobattler
{
    /// <summary>What a fight of a run did, for the result screen: the gold it paid, the hearts left, which units became Wounded and how many fell.</summary>
    public readonly struct RunFightSummary
    {
        public RunFightSummary(int goldGained, int hearts, IReadOnlyList<int> woundedUnitIds, int fallenCount, bool isUnpaidBoss)
        {
            GoldGained = goldGained;
            Hearts = hearts;
            WoundedUnitIds = woundedUnitIds;
            FallenCount = fallenCount;
            IsUnpaidBoss = isUnpaidBoss;
        }

        public int GoldGained { get; }
        public int Hearts { get; }

        /// <summary>The unit ids (in the fight) of the player's units that fell in a win or a draw and are now Wounded.</summary>
        public IReadOnlyList<int> WoundedUnitIds { get; }

        /// <summary>How many of the player's units died in a loss; the Fallen screen comes next.</summary>
        public int FallenCount { get; }

        /// <summary>True when the Act boss was not beaten: it paid no gold.</summary>
        public bool IsUnpaidBoss { get; }
    }
}
