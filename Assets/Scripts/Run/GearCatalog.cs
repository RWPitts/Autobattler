using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Every piece of gear a run can hand out: each stat piece in its normal and Masterwork versions, and each ability
    /// piece; and every piece the blacksmith can combine from two normal pieces (two of the same piece too), which carries
    /// both buffs. A piece is found by its id, Masterwork flag and second id (<see cref="OwnedGear"/>).
    /// </summary>
    public sealed class GearCatalog
    {
        private readonly Dictionary<OwnedGear, GearCatalogEntry> byPiece = new Dictionary<OwnedGear, GearCatalogEntry>();
        private readonly List<GearCatalogEntry> entries = new List<GearCatalogEntry>();
        private readonly List<GearCatalogEntry> combined = new List<GearCatalogEntry>();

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

            AddCombinedPieces();
        }

        /// <summary>A catalog with no gear, for prep states that never see any (the practice loop).</summary>
        public static GearCatalog Empty { get; } = new GearCatalog(new GearPiece[0]);

        /// <summary>The pieces a run hands out (no combined pieces: see <see cref="CombinedEntries"/>).</summary>
        public IReadOnlyList<GearCatalogEntry> Entries => entries;

        /// <summary>Every piece the blacksmith can combine, one per pair of normal pieces (a piece paired with itself too).</summary>
        public IReadOnlyList<GearCatalogEntry> CombinedEntries => combined;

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

        /// <summary>
        /// The text key of the name of the piece combined from two normal pieces: <c>gear.combined.a.b.name</c>, with a and b
        /// the two ids in sorted order without their <c>gear.</c> and <c>.name</c> parts.
        /// </summary>
        public static string CombinedNameKey(string firstId, string secondId)
        {
            OwnedGear sorted = OwnedGear.Combined(firstId, secondId);
            return "gear.combined." + ShortId(sorted.Id) + "." + ShortId(sorted.SecondId) + ".name";
        }

        private static string ShortId(string id)
        {
            const string prefix = "gear.";
            const string suffix = ".name";
            int start = id.StartsWith(prefix, StringComparison.Ordinal) ? prefix.Length : 0;
            int end = id.EndsWith(suffix, StringComparison.Ordinal) ? id.Length - suffix.Length : id.Length;
            return id.Substring(start, Math.Max(0, end - start));
        }

        private void AddCombinedPieces()
        {
            List<GearCatalogEntry> normal = OfKind(GearKind.Normal);
            for (int a = 0; a < normal.Count; a++)
            {
                for (int b = a; b < normal.Count; b++)
                {
                    GearCatalogEntry entry = GearCatalogEntry.Combine(normal[a], normal[b], CombinedNameKey(normal[a].Id, normal[b].Id));
                    byPiece.Add(entry.Owned, entry);
                    combined.Add(entry);
                }
            }
        }
    }
}
