using System;

namespace Autobattler.Simulation
{
    /// <summary>One stat a gear piece raises, and by how much (see <see cref="GearStat"/> for percent or flat).</summary>
    public readonly struct GearBuff
    {
        public GearBuff(GearStat stat, int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            Stat = stat;
            Amount = amount;
        }

        public GearStat Stat { get; }
        public int Amount { get; }
    }
}
