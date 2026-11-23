namespace Autobattler.Run
{
    /// <summary>
    /// The share, in percent, of a player's unit gold that the cheapest board beating a group may cost: the group is
    /// balanced when its ratio is inside the band.
    /// </summary>
    public readonly struct BalanceBand
    {
        public BalanceBand(BalanceTier tier, int minPercent, int maxPercent)
        {
            Tier = tier;
            MinPercent = minPercent;
            MaxPercent = maxPercent;
        }

        public BalanceTier Tier { get; }
        public int MinPercent { get; }
        public int MaxPercent { get; }

        public bool Contains(int percent)
        {
            return percent >= MinPercent && percent <= MaxPercent;
        }
    }
}
