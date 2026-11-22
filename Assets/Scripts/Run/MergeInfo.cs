using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>
    /// What one merge did, for a screen that wants to show it: three copies became one unit a star higher. A cascade
    /// (a merge that completes another) reports one of these per merge, lowest star level first.
    /// </summary>
    public readonly struct MergeInfo
    {
        internal MergeInfo(CatalogEntry entry, int starLevel, Slot target, IReadOnlyList<Slot> sources, bool includesBoughtCard)
        {
            Entry = entry;
            StarLevel = starLevel;
            Target = target;
            Sources = sources;
            IncludesBoughtCard = includesBoughtCard;
        }

        public CatalogEntry Entry { get; }

        /// <summary>The star level of the merged unit (2 or 3).</summary>
        public int StarLevel { get; }

        /// <summary>The slot the merged unit now stands in.</summary>
        public Slot Target { get; }

        /// <summary>The slots the merged copies stood in before the merge. The target is one of them unless it was a bench slot the bought copy never reached.</summary>
        public IReadOnlyList<Slot> Sources { get; }

        /// <summary>True when one of the copies was the unit just bought, which never had a slot (it came straight from a shop card).</summary>
        public bool IncludesBoughtCard { get; }
    }
}
