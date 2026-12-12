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
                classes = WriteClasses(prep),
                units = WriteUnits(prep.Roster),
                retrainUsed = prep.RetrainUsed,
                rethrowsThisPrep = prep.RethrowsThisPrep,
            };

            (data.armoryIds, data.armoryMasterwork, data.armorySecondIds) = WriteGear(prep.Armory.Pieces);
            WriteGearShop(data, prep.GearShop);
            WriteDice(data, prep.Dice);
            data.gearPickIds = new string[prep.GearPick.Count];
            for (int i = 0; i < data.gearPickIds.Length; i++)
            {
                data.gearPickIds[i] = prep.GearPick[i].Id;
            }

            return data;
        }

        private static void WriteGearShop(PrepSaveData data, GearShop shop)
        {
            data.shopIds = new string[shop.Size];
            data.shopMasterwork = new bool[shop.Size];
            for (int i = 0; i < data.shopIds.Length; i++)
            {
                data.shopIds[i] = shop.CardAt(i)?.Id ?? string.Empty;
                data.shopMasterwork[i] = shop.CardAt(i)?.Masterwork ?? false;
            }

            data.shopFrozen = shop.IsFrozen;
        }

        private static void WriteDice(PrepSaveData data, DiceTray dice)
        {
            data.diceFaces = new int[DiceTray.FACE_COUNT];
            data.diceFaceKinds = new int[DiceTray.FACE_COUNT];
            for (int face = 0; face < data.diceFaces.Length; face++)
            {
                data.diceFaces[face] = (int)dice.FaceClass(face);
                data.diceFaceKinds[face] = (int)dice.FaceOf(face).Kind;
            }

            data.spareFaces = new int[dice.SpareFaces.Count];
            data.spareFaceKinds = new int[dice.SpareFaces.Count];
            for (int spare = 0; spare < data.spareFaces.Length; spare++)
            {
                data.spareFaces[spare] = (int)dice.SpareFaces[spare].Class;
                data.spareFaceKinds[spare] = (int)dice.SpareFaces[spare].Kind;
            }

            data.throwCards = new string[RunRules.DICE_COUNT];
            data.throwFaces = new int[RunRules.DICE_COUNT];
            data.throwClasses = new int[RunRules.DICE_COUNT];
            data.throwSteadyLevels = new int[RunRules.DICE_COUNT];
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                data.throwCards[die] = dice.CardAt(die)?.Id ?? string.Empty;
                data.throwFaces[die] = dice.ThrownFaceAt(die);
                data.throwClasses[die] = (int)dice.ThrownClassAt(die);
                data.throwSteadyLevels[die] = dice.SteadyLevelsAt(die);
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
            (string[] gearIds, bool[] gearMasterwork, string[] gearSecondIds) = WriteGear(unit.Gear);
            return new UnitSaveData
            {
                unitId = unit.Entry.Id,
                rank = unit.Rank,
                xp = unit.Xp,
                joinRank = unit.JoinRank,
                bonusLevels = unit.BonusLevels,
                onBench = slot.IsBench,
                benchIndex = slot.IsBench ? slot.BenchIndex : 0,
                column = slot.IsBench ? 0 : slot.Cell.Column,
                row = slot.IsBench ? 0 : slot.Cell.Row,
                branch = (int)unit.Branch,
                upgrade = (int)unit.Upgrade,
                capstone = (int)unit.Capstone,
                ascension = unit.Picks.Ascended.HasValue ? (int)unit.Picks.Ascended.Value + 1 : 0,
                slots = unit.Slots,
                gearIds = gearIds,
                gearMasterwork = gearMasterwork,
                gearSecondIds = gearSecondIds,
            };
        }

        private static (string[] Ids, bool[] Masterwork, string[] SecondIds) WriteGear(IReadOnlyList<OwnedGear> pieces)
        {
            var ids = new string[pieces.Count];
            var masterwork = new bool[pieces.Count];
            var secondIds = new string[pieces.Count];
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = pieces[i].Id;
                masterwork[i] = pieces[i].Masterwork;
                secondIds[i] = pieces[i].SecondId ?? string.Empty;
            }

            return (ids, masterwork, secondIds);
        }
    }
}
