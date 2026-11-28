using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Reads the parts of a <see cref="PrepSaveData"/> back, refusing any value the rules or the catalog could not have produced.</summary>
    internal static class PrepSaveReader
    {
        public static UnitClass[] ReadClasses(PrepSaveData data)
        {
            RunSaveException.Require(data.classes != null && data.classes.Length == RunRules.ROTATION_CLASS_COUNT, "The saved rotation does not have " + RunRules.ROTATION_CLASS_COUNT + " classes.");
            var classes = new UnitClass[data.classes.Length];
            var seen = new HashSet<int>();
            for (int i = 0; i < classes.Length; i++)
            {
                bool valid = data.classes[i] >= 0 && data.classes[i] < RunRules.CLASS_COUNT && seen.Add(data.classes[i]);
                RunSaveException.Require(valid, "The saved rotation has an unknown or repeated class.");
                classes[i] = (UnitClass)data.classes[i];
            }

            return classes;
        }

        public static CatalogEntry[] ReadShopCards(UnitCatalog catalog, PrepSaveData data)
        {
            RunSaveException.Require(data.shopCards != null && data.shopCards.Length == RunRules.SHOP_SIZE, "The saved shop does not have " + RunRules.SHOP_SIZE + " cards.");
            var cards = new CatalogEntry[RunRules.SHOP_SIZE];
            for (int i = 0; i < cards.Length; i++)
            {
                if (!string.IsNullOrEmpty(data.shopCards[i]))
                {
                    cards[i] = catalog.Find(data.shopCards[i]);
                    RunSaveException.Require(cards[i] != null, "The saved shop has a unit the catalog does not know: " + data.shopCards[i] + ".");
                }
            }

            return cards;
        }

        public static void CheckCounters(PrepSaveData data)
        {
            RunSaveException.Require(data.gold >= 0, "The saved gold is negative.");
        }

        /// <summary>Checks the party level and its XP against the level table, then sets the party.</summary>
        public static void ReadParty(PartyLevel party, PrepSaveData data)
        {
            bool levelFits = data.partyLevel >= 1 && data.partyLevel <= RunRules.MAX_PARTY_LEVEL;
            RunSaveException.Require(levelFits, "The saved party level does not exist.");
            bool xpFits = data.partyXp >= 0 && data.partyXp < System.Math.Max(RunRules.XpToNext(data.partyLevel), 1);
            RunSaveException.Require(xpFits, "The saved party XP does not fit its level.");
            party.Restore(data.partyLevel, data.partyXp);
        }

        public static void ReadUnits(Roster roster, UnitCatalog catalog, PrepSaveData data)
        {
            RunSaveException.Require(data.units != null, "The save has no units.");
            foreach (UnitSaveData saved in data.units)
            {
                (Slot slot, OwnedUnit unit) = ReadUnit(catalog, saved);
                RunSaveException.Require(roster.Get(slot) == null, "Two saved units share a slot.");
                roster.Place(slot, unit);
            }
        }

        /// <summary>One saved unit with its slot, refusing a unit the catalog or the rules could not have produced.</summary>
        public static (Slot Slot, OwnedUnit Unit) ReadUnit(UnitCatalog catalog, UnitSaveData saved)
        {
            RunSaveException.Require(saved != null, "A saved unit is missing.");
            CatalogEntry entry = catalog.Find(saved.unitId);
            RunSaveException.Require(entry != null, "A saved unit is not in the catalog: " + saved.unitId + ".");
            bool numbersFit = saved.rank >= 1 && saved.rank <= SimulationRules.MAX_RANK
                && saved.xp >= 0 && saved.xp < System.Math.Max(UnitXp.ToNextRank(saved.rank), 1)
                && saved.sellPriceLimit >= 0;
            RunSaveException.Require(numbersFit, "A saved unit has impossible numbers.");

            Slot slot = saved.onBench ? Slot.Bench(saved.benchIndex) : Slot.Board(new Cell(saved.column, saved.row));
            RunSaveException.Require(Roster.Validate(slot) == PrepResult.Ok, "A saved unit stands in a slot that does not exist.");
            return (slot, new OwnedUnit(entry, saved.rank, saved.xp, saved.wounded, saved.sellPriceLimit > 0 ? saved.sellPriceLimit : (int?)null));
        }
    }
}
