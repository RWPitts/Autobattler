using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>Turns a <see cref="PrepState"/> into its <see cref="PrepSaveData"/>.</summary>
    internal static class PrepSaveWriter
    {
        public static PrepSaveData Write(PrepState prep, int randomState)
        {
            return new PrepSaveData
            {
                gold = prep.Gold,
                randomState = randomState,
                partyLevel = prep.Party.Level,
                partyXp = prep.Party.Xp,
                classes = WriteClasses(prep),
                shopCards = WriteShopCards(prep.Shop),
                shopFrozen = prep.Shop.IsFrozen,
                units = WriteUnits(prep.Roster),
            };
        }

        private static int[] WriteClasses(PrepState prep)
        {
            var classes = new int[prep.Classes.Count];
            for (int i = 0; i < classes.Length; i++)
            {
                classes[i] = (int)prep.Classes[i];
            }

            return classes;
        }

        private static string[] WriteShopCards(Shop shop)
        {
            var cards = new string[RunRules.SHOP_SIZE];
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = shop.CardAt(i)?.Id ?? string.Empty;
            }

            return cards;
        }

        private static UnitSaveData[] WriteUnits(Roster roster)
        {
            var units = new List<UnitSaveData>();
            foreach ((Slot slot, OwnedUnit unit) in roster.Occupied())
            {
                units.Add(WriteUnit(slot, unit));
            }

            return units.ToArray();
        }

        /// <summary>One unit with the slot it stands in (or fell from).</summary>
        public static UnitSaveData WriteUnit(Slot slot, OwnedUnit unit)
        {
            return new UnitSaveData
            {
                unitId = unit.Entry.Id,
                rank = unit.Rank,
                xp = unit.Xp,
                wounded = unit.IsWounded,
                sellPriceLimit = unit.SellPriceLimitForSave,
                onBench = slot.IsBench,
                benchIndex = slot.IsBench ? slot.BenchIndex : 0,
                column = slot.IsBench ? 0 : slot.Cell.Column,
                row = slot.IsBench ? 0 : slot.Cell.Row,
            };
        }
    }
}
