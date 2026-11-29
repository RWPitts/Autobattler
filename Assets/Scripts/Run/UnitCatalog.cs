using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>
    /// Every unit the dice can show. The order of the entries is part of the rules: the dice pick among them in this
    /// order, so the same seed gives the same throws only while the catalog keeps its order.
    /// </summary>
    public sealed class UnitCatalog
    {
        private readonly CatalogEntry[] entries;

        public UnitCatalog(IEnumerable<CatalogEntry> entries)
        {
            var ids = new HashSet<string>();
            var list = new List<CatalogEntry>();
            foreach (CatalogEntry entry in entries)
            {
                if (entry == null)
                {
                    throw new ArgumentException("The catalog has a missing entry.", nameof(entries));
                }

                if (!ids.Add(entry.Id))
                {
                    throw new ArgumentException("The catalog has two entries with the id " + entry.Id + ".", nameof(entries));
                }

                list.Add(entry);
            }

            this.entries = list.ToArray();
        }

        public IReadOnlyList<CatalogEntry> Entries => entries;

        /// <summary>The entry with this id, or null.</summary>
        public CatalogEntry Find(string id)
        {
            foreach (CatalogEntry entry in entries)
            {
                if (entry.Id == id)
                {
                    return entry;
                }
            }

            return null;
        }
    }
}
