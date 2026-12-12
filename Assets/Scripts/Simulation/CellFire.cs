namespace Autobattler.Simulation
{
    /// <summary>A fire burning on a cell for one side: who lit it, the burn it gives, and the last tick it burns.</summary>
    internal readonly struct CellFire
    {
        public CellFire(BattleUnit owner, Team side, Cell cell, int perPulse, int lastTick)
        {
            Owner = owner;
            Side = side;
            Cell = cell;
            PerPulse = perPulse;
            LastTick = lastTick;
        }

        /// <summary>The unit whose move lit it; the fire outlives it.</summary>
        public BattleUnit Owner { get; }

        /// <summary>The side the owner fought on as it cast: that side is safe on the fire.</summary>
        public Team Side { get; }

        public Cell Cell { get; }

        /// <summary>The damage of each pulse of the burn it gives, scaled by the owner's rank at the cast's power.</summary>
        public int PerPulse { get; }

        /// <summary>The fire burns through this tick and burns out at its end.</summary>
        public int LastTick { get; }
    }
}
