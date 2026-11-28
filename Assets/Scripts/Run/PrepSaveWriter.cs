using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>Turns a <see cref="PrepState"/> into its <see cref="PrepSaveData"/>.</summary>
    internal static class PrepSaveWriter
    {
        public static PrepSaveData Write(PrepState prep, int randomState)
        {
            var data = new PrepSaveData
            {
                gold = prep.Gold,
                randomState = randomState,
                partyLevel = prep.Party.Level,
                partyXp = prep.Party.Xp,
                classes = WriteClasses(prep),
                units = WriteUnits(prep.Roster),
                mode = (int)prep.Mode,
            };

            if (prep.Mode == RunMode.Dice)
            {
                WriteDice(data, prep.Dice);
            }
            else
            {
                data.shopCards = WriteShopCards(prep.Shop);
                data.shopFrozen = prep.Shop.IsFrozen;
            }

            return data;
        }

        private static void WriteDice(PrepSaveData data, DiceTray dice)
        {
            data.diceFaces = new int[DiceTray.FACE_COUNT];
            for (int face = 0; face < data.diceFaces.Length; face++)
            {
                data.diceFaces[face] = (int)dice.FaceClass(face);
            }

            data.throwCards = new string[RunRules.DICE_COUNT];
            data.throwFaces = new int[RunRules.DICE_COUNT];
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                data.throwCards[die] = dice.CardAt(die)?.Id ?? string.Empty;
                data.throwFaces[die] = dice.ThrownFaceAt(die);
            }

            data.rollsLeft = dice.RollsLeft;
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
                hasSellPriceLimit = unit.HasSellPriceLimit,
                onBench = slot.IsBench,
                benchIndex = slot.IsBench ? slot.BenchIndex : 0,
                column = slot.IsBench ? 0 : slot.Cell.Column,
                row = slot.IsBench ? 0 : slot.Cell.Row,
                branch = (int)unit.Branch,
            };
        }
    }
}
