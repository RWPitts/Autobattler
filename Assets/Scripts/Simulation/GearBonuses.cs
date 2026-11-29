using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>The buffs of a unit's gear summed per stat; two pieces of the same kind stack.</summary>
    internal sealed class GearBonuses
    {
        private static readonly int STAT_COUNT = Enum.GetValues(typeof(GearStat)).Length;

        private readonly int[] totals = new int[STAT_COUNT];

        public GearBonuses(IReadOnlyList<GearPiece> gear)
        {
            foreach (GearPiece piece in gear)
            {
                foreach (GearBuff buff in piece.Buffs)
                {
                    totals[(int)buff.Stat] += buff.Amount;
                }
            }
        }

        public int Get(GearStat stat)
        {
            return totals[(int)stat];
        }

        /// <summary>Raises <paramref name="amount"/> by the percent this stat gives, rounding down.</summary>
        public int RaiseByPercent(int amount, GearStat stat)
        {
            return (int)((long)amount * (100 + Get(stat)) / 100);
        }
    }
}
