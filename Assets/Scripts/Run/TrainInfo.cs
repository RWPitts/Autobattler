namespace Autobattler.Run
{
    /// <summary>
    /// What training one unit with a copy does (or would do, for a preview): the copy is used up and the target gains
    /// <see cref="XpGained"/>, which may rank it up.
    /// </summary>
    public readonly struct TrainInfo
    {
        internal TrainInfo(CatalogEntry entry, Slot copy, Slot target, int xpGained, int rankBefore, int rankAfter)
        {
            Entry = entry;
            Copy = copy;
            Target = target;
            XpGained = xpGained;
            RankBefore = rankBefore;
            RankAfter = rankAfter;
        }

        public CatalogEntry Entry { get; }

        /// <summary>The slot the used-up copy stood in.</summary>
        public Slot Copy { get; }

        /// <summary>The slot of the unit that is trained.</summary>
        public Slot Target { get; }

        /// <summary>The XP the target gains: the training bonus plus everything the copy stood for.</summary>
        public int XpGained { get; }

        public int RankBefore { get; }
        public int RankAfter { get; }

        public bool RankedUp => RankAfter > RankBefore;
    }
}
