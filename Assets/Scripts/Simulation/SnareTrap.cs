namespace Autobattler.Simulation
{
    /// <summary>A Snares trap waiting on a cell, and the Ranger that set it.</summary>
    internal readonly struct SnareTrap
    {
        public SnareTrap(BattleUnit owner, Cell cell)
        {
            Owner = owner;
            Cell = cell;
        }

        public BattleUnit Owner { get; }
        public Cell Cell { get; }
    }
}
