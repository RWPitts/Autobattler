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

        public static RunMode ReadMode(PrepSaveData data)
        {
            RunSaveException.Require(data.mode == (int)RunMode.Shop || data.mode == (int)RunMode.Dice, "The saved run mode does not exist.");
            return (RunMode)data.mode;
        }

        /// <summary>The class of every tray face, each one of the run's rotation classes.</summary>
        public static UnitClass[] ReadDiceFaces(PrepSaveData data, IReadOnlyList<UnitClass> classes)
        {
            RunSaveException.Require(data.diceFaces != null && data.diceFaces.Length == DiceTray.FACE_COUNT, "The saved dice do not have " + DiceTray.FACE_COUNT + " faces.");
            var faces = new UnitClass[DiceTray.FACE_COUNT];
            for (int face = 0; face < faces.Length; face++)
            {
                faces[face] = (UnitClass)data.diceFaces[face];
                bool inRotation = data.diceFaces[face] >= 0 && data.diceFaces[face] < RunRules.CLASS_COUNT && Contains(classes, faces[face]);
                RunSaveException.Require(inRotation, "A saved die face is not one of the run's classes.");
            }

            return faces;
        }

        /// <summary>Checks the saved throw and rolls left against the tray's faces and the catalog, then sets them on the tray without throwing.</summary>
        public static void ReadThrow(DiceTray dice, UnitCatalog catalog, PrepSaveData data)
        {
            bool rollsFit = data.rollsLeft >= 0 && data.rollsLeft <= RunRules.DICE_FIRST_PREP_ROLLS;
            RunSaveException.Require(rollsFit, "The saved rolls left are impossible.");
            RunSaveException.Require(data.throwCards != null && data.throwCards.Length == RunRules.DICE_COUNT, "The saved throw does not have " + RunRules.DICE_COUNT + " cards.");
            RunSaveException.Require(data.throwFaces != null && data.throwFaces.Length == RunRules.DICE_COUNT, "The saved throw does not have " + RunRules.DICE_COUNT + " faces.");
            var cards = new CatalogEntry[RunRules.DICE_COUNT];
            for (int die = 0; die < cards.Length; die++)
            {
                int face = data.throwFaces[die];
                RunSaveException.Require(face >= 0 && face < RunRules.DIE_FACES, "A saved die landed on a face it does not have.");
                if (string.IsNullOrEmpty(data.throwCards[die]))
                {
                    continue;
                }

                RunSaveException.Require(data.rollsLeft > 0, "The saved throw shows a unit with no rolls left.");
                cards[die] = catalog.Find(data.throwCards[die]);
                RunSaveException.Require(cards[die] != null, "The saved throw has a unit the catalog does not know: " + data.throwCards[die] + ".");
                RunSaveException.Require(cards[die].Class == dice.Dice[die].FaceAt(face), "A saved die shows a unit of another class than its face.");
            }

            dice.Restore(cards, data.throwFaces, data.rollsLeft);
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
            bool branchFits = saved.branch >= (int)PromotionBranch.None && saved.branch <= (int)PromotionBranch.Second
                && (saved.branch == (int)PromotionBranch.None || saved.rank >= RunRules.PROMOTION_RANK);
            RunSaveException.Require(branchFits, "A saved unit has a promotion branch it could not have.");

            Slot slot = saved.onBench ? Slot.Bench(saved.benchIndex) : Slot.Board(new Cell(saved.column, saved.row));
            RunSaveException.Require(Roster.Validate(slot) == PrepResult.Ok, "A saved unit stands in a slot that does not exist.");
            return (slot, new OwnedUnit(entry, saved.rank, saved.xp, saved.wounded, ReadSellPriceLimit(saved), (PromotionBranch)saved.branch));
        }

        /// <summary>A save from before <see cref="UnitSaveData.hasSellPriceLimit"/> wrote 0 for no limit, so there a limit of 0 is none.</summary>
        private static int? ReadSellPriceLimit(UnitSaveData saved)
        {
            if (saved.hasSellPriceLimit)
            {
                return saved.sellPriceLimit;
            }

            return saved.sellPriceLimit > 0 ? saved.sellPriceLimit : (int?)null;
        }

        private static bool Contains(IReadOnlyList<UnitClass> classes, UnitClass unitClass)
        {
            for (int i = 0; i < classes.Count; i++)
            {
                if (classes[i] == unitClass)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
