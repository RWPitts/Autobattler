using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>One unit of a reference board: a catalog unit at a star level.</summary>
    public readonly struct BoardUnit
    {
        public BoardUnit(CatalogEntry entry, int starLevel)
        {
            if (starLevel < 1 || starLevel > SimulationRules.MAX_STAR_LEVEL)
            {
                throw new ArgumentOutOfRangeException(nameof(starLevel));
            }

            Entry = entry ?? throw new ArgumentNullException(nameof(entry));
            StarLevel = starLevel;
        }

        public CatalogEntry Entry { get; }
        public int StarLevel { get; }

        /// <summary>The gold the unit cost: its price times the copies merged into it (1, 3 or 9).</summary>
        public int Gold
        {
            get
            {
                int copies = 1;
                for (int star = 1; star < StarLevel; star++)
                {
                    copies *= RunRules.MERGE_COPIES;
                }

                return Entry.Price * copies;
            }
        }
    }
}
