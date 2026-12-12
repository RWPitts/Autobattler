using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;

namespace Autobattler
{
    /// <summary>
    /// What the unit card needs to draw a unit's road and describe its nodes: the ladder's 8 milestones, the picks already
    /// made, and the data the picks to come are chosen from.
    /// </summary>
    public sealed class UnitRoad
    {
        public UnitRoad(UnitAsset asset, CatalogEntry entry, CapstoneCatalogAsset capstones, int rank, UnitPicks picks, IReadOnlyList<UnitClass> ascensionChoices, IReadOnlyList<LadderNode> nodes)
        {
            Asset = asset;
            Entry = entry;
            Capstones = capstones;
            Rank = rank;
            Picks = picks;
            AscensionChoices = ascensionChoices;
            Nodes = nodes;
        }

        public UnitAsset Asset { get; }
        public CatalogEntry Entry { get; }
        public CapstoneCatalogAsset Capstones { get; }
        public int Rank { get; }
        public UnitPicks Picks { get; }

        /// <summary>The classes whose rule Ascension offers this unit, from the run's classes.</summary>
        public IReadOnlyList<UnitClass> AscensionChoices { get; }

        public IReadOnlyList<LadderNode> Nodes { get; }

        /// <summary>The road of a unit the player owns.</summary>
        public static UnitRoad Of(UnitCatalogAsset catalog, OwnedUnit unit, IReadOnlyList<UnitClass> runClasses)
        {
            return new UnitRoad(catalog.Get(unit.Entry.Id), unit.Entry, catalog.Capstones, unit.Rank, unit.Picks, ChoicesOf(unit.Entry, runClasses), UnitLadder.For(unit));
        }

        /// <summary>The road of a unit not yet owned, joining at <paramref name="rank"/>.</summary>
        public static UnitRoad OfRecruit(UnitCatalogAsset catalog, CatalogEntry entry, int rank, RunBonuses bonuses, IReadOnlyList<UnitClass> runClasses)
        {
            return new UnitRoad(catalog.Get(entry.Id), entry, catalog.Capstones, rank, default, ChoicesOf(entry, runClasses), UnitLadder.ForRecruit(entry, rank, bonuses));
        }

        private static IReadOnlyList<UnitClass> ChoicesOf(CatalogEntry entry, IReadOnlyList<UnitClass> runClasses)
        {
            return runClasses.Where(entry.CanAscendTo).ToList();
        }
    }
}
