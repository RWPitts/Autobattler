using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Every piece of gear a run can hand out: each stat piece in its normal and Masterwork versions, and each ability
    /// piece. A piece is found by its id and Masterwork flag (<see cref="OwnedGear"/>).
    /// </summary>
    public sealed class GearCatalog
    {
        private readonly Dictionary<OwnedGear, GearCatalogEntry> byPiece = new Dictionary<OwnedGear, GearCatalogEntry>();
        private readonly List<GearCatalogEntry> entries = new List<GearCatalogEntry>();

        public GearCatalog(IEnumerable<GearPiece> pieces)
        {
            if (pieces == null)
            {
                throw new ArgumentNullException(nameof(pieces));
            }

            foreach (GearPiece piece in pieces)
            {
                var entry = new GearCatalogEntry(piece);
                if (byPiece.ContainsKey(entry.Owned))
                {
                    throw new ArgumentException("The gear catalog has the piece " + entry.Owned + " twice.", nameof(pieces));
                }

                byPiece.Add(entry.Owned, entry);
                entries.Add(entry);
            }
        }

        /// <summary>A catalog with no gear, for prep states that never see any (the practice loop).</summary>
        public static GearCatalog Empty { get; } = new GearCatalog(new GearPiece[0]);

        public IReadOnlyList<GearCatalogEntry> Entries => entries;

        /// <summary>Every piece of one kind, in catalog order.</summary>
        public List<GearCatalogEntry> OfKind(GearKind kind)
        {
            return entries.FindAll(entry => entry.Kind == kind);
        }

        /// <summary>The entry of an owned piece, or null when the catalog doesn't have it.</summary>
        public GearCatalogEntry Find(OwnedGear piece)
        {
            return piece.Id != null && byPiece.TryGetValue(piece, out GearCatalogEntry entry) ? entry : null;
        }
    }
}
