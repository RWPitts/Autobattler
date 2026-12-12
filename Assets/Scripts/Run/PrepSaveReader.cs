using System.Collections.Generic;
using System.Linq;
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

        /// <summary>The kind and class of every tray face: a Class or Gilded face of one of the run's rotation classes, or a face of another kind (Training and Big Training among them, with no class, like Gold); no die over the Gold and Gear limit.</summary>
        public static DieFace[] ReadDiceFaces(PrepSaveData data, IReadOnlyList<UnitClass> classes)
        {
            bool whole = data.diceFaces != null && data.diceFaces.Length == DiceTray.FACE_COUNT && data.diceFaceKinds != null && data.diceFaceKinds.Length == DiceTray.FACE_COUNT;
            RunSaveException.Require(whole, "The saved dice do not have " + DiceTray.FACE_COUNT + " faces.");
            var faces = new DieFace[DiceTray.FACE_COUNT];
            var goldOrGear = new int[RunRules.DICE_COUNT];
            for (int face = 0; face < faces.Length; face++)
            {
                faces[face] = ReadFace(data.diceFaceKinds[face], data.diceFaces[face], classes);
                goldOrGear[face / RunRules.DIE_FACES] += faces[face].IsGoldOrGear ? 1 : 0;
            }

            foreach (int count in goldOrGear)
            {
                RunSaveException.Require(count <= RunRules.GOLD_GEAR_FACES_PER_DIE, "A saved die has more Gold and Gear faces than the limit.");
            }

            return faces;
        }

        /// <summary>The spare faces, in order, each checked as a tray face is (any number of them).</summary>
        public static DieFace[] ReadSpareFaces(PrepSaveData data, IReadOnlyList<UnitClass> classes)
        {
            bool whole = data.spareFaces != null && data.spareFaceKinds != null && data.spareFaces.Length == data.spareFaceKinds.Length;
            RunSaveException.Require(whole, "The saved spare faces are missing or their kinds and classes differ in number.");
            var faces = new DieFace[data.spareFaces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                faces[i] = ReadFace(data.spareFaceKinds[i], data.spareFaces[i], classes);
            }

            return faces;
        }

        /// <summary>A saved face: a known kind, and for a Class or Gilded face one of the run's rotation classes.</summary>
        private static DieFace ReadFace(int kind, int unitClass, IReadOnlyList<UnitClass> classes)
        {
            RunSaveException.Require(System.Enum.IsDefined(typeof(FaceKind), kind), "A saved die face has an unknown kind.");
            DieFace face = DieFace.Of((FaceKind)kind, (UnitClass)unitClass);
            bool inRotation = unitClass >= 0 && unitClass < RunRules.CLASS_COUNT && Contains(classes, face.Class);
            RunSaveException.Require(!face.HasClass || inRotation, "A saved die face is not one of the run's classes.");
            return face;
        }

        /// <summary>The pieces of an open Gear pick, refusing any that is not a normal piece of the gear catalog.</summary>
        public static OwnedGear[] ReadGearPick(GearCatalog gear, PrepSaveData data)
        {
            RunSaveException.Require(data.gearPickIds != null && data.gearPickIds.Length <= RunRules.GEAR_PICK_PIECES, "The saved Gear pick is missing or too big.");
            var pieces = new OwnedGear[data.gearPickIds.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                GearCatalogEntry entry = string.IsNullOrEmpty(data.gearPickIds[i]) ? null : gear.Find(new OwnedGear(data.gearPickIds[i]));
                RunSaveException.Require(entry != null && entry.Kind == GearKind.Normal, "The saved Gear pick has a piece that is not a normal piece of the gear catalog.");
                pieces[i] = entry.Owned;
            }

            return pieces;
        }

        /// <summary>Checks the saved throw and rolls left against the tray's faces and the catalog, then sets them on the tray without throwing.</summary>
        public static void ReadThrow(DiceTray dice, UnitCatalog catalog, PrepSaveData data)
        {
            bool rollsFit = data.rollsLeft >= 0 && data.rollsLeft <= RunRules.DICE_FIRST_PREP_ROLLS;
            RunSaveException.Require(rollsFit, "The saved rolls left are impossible.");
            RunSaveException.Require(data.throwCards != null && data.throwCards.Length == RunRules.DICE_COUNT, "The saved throw does not have " + RunRules.DICE_COUNT + " cards.");
            RunSaveException.Require(data.throwFaces != null && data.throwFaces.Length == RunRules.DICE_COUNT, "The saved throw does not have " + RunRules.DICE_COUNT + " faces.");
            RunSaveException.Require(data.throwClasses != null && data.throwClasses.Length == RunRules.DICE_COUNT, "The saved throw does not have " + RunRules.DICE_COUNT + " classes.");
            RunSaveException.Require(data.throwSteadyLevels != null && data.throwSteadyLevels.Length == RunRules.DICE_COUNT, "The saved throw does not have " + RunRules.DICE_COUNT + " Steady Hand levels.");
            var cards = new CatalogEntry[RunRules.DICE_COUNT];
            var classes = new UnitClass[RunRules.DICE_COUNT];
            for (int die = 0; die < cards.Length; die++)
            {
                int face = data.throwFaces[die];
                RunSaveException.Require(face >= 0 && face < RunRules.DIE_FACES, "A saved die landed on a face it does not have.");
                RunSaveException.Require(data.throwClasses[die] >= 0 && data.throwClasses[die] < RunRules.CLASS_COUNT, "A saved die shows an unknown class.");
                classes[die] = (UnitClass)data.throwClasses[die];
                bool levelsFit = data.throwSteadyLevels[die] >= 0 && data.throwSteadyLevels[die] <= RunRules.STEADY_HAND_MAX_BONUS_LEVELS;
                RunSaveException.Require(levelsFit, "A saved die has impossible Steady Hand levels.");
                if (string.IsNullOrEmpty(data.throwCards[die]))
                {
                    RunSaveException.Require(data.throwSteadyLevels[die] == 0, "A saved die with no unit has Steady Hand levels.");
                    continue;
                }

                RunSaveException.Require(data.rollsLeft > 0, "The saved throw shows a unit with no rolls left.");
                cards[die] = catalog.Find(data.throwCards[die]);
                RunSaveException.Require(cards[die] != null, "The saved throw has a unit the catalog does not know: " + data.throwCards[die] + ".");
                RunSaveException.Require(CardFitsFace(dice.Dice[die].FaceAt(face), cards[die], classes[die]), "A saved die shows a unit its face could not show.");
            }

            dice.Restore(cards, data.throwFaces, classes, data.throwSteadyLevels, data.rollsLeft);
        }

        /// <summary>A Class or Gilded face shows a unit of its class, a Wild a unit of the class it took, an Echo any unit, and Gold, Gear and Training faces none.</summary>
        private static bool CardFitsFace(DieFace face, CatalogEntry card, UnitClass thrownClass)
        {
            switch (face.Kind)
            {
                case FaceKind.Class:
                case FaceKind.Gilded:
                    return card.Class == face.Class && thrownClass == face.Class;
                case FaceKind.Wild:
                    return card.Class == thrownClass;
                case FaceKind.Echo:
                    return true;
                default:
                    return false;
            }
        }

        public static void CheckCounters(PrepSaveData data)
        {
            RunSaveException.Require(data.gold >= 0, "The saved gold is negative.");
            RunSaveException.Require(data.rethrowsThisPrep >= 0, "The saved Rethrows of this prep are negative.");
        }

        public static void ReadUnits(Roster roster, UnitCatalog catalog, GearCatalog gear, RunBonuses bonuses, IReadOnlyList<UnitClass> classes, PrepSaveData data)
        {
            RunSaveException.Require(data.units != null, "The save has no units.");
            foreach (UnitSaveData saved in data.units)
            {
                (Slot slot, OwnedUnit unit) = ReadUnit(catalog, gear, bonuses, classes, saved);
                RunSaveException.Require(roster.Get(slot) == null, "Two saved units share a slot.");
                roster.Place(slot, unit);
            }
        }

        /// <summary>The pieces in the Armory, refusing any the gear catalog doesn't have.</summary>
        public static void ReadArmory(Armory armory, GearCatalog gear, PrepSaveData data)
        {
            armory.AddAll(ReadGear(gear, data.armoryIds, data.armoryMasterwork, data.armorySecondIds, "Armory"));
        }

        /// <summary>The gear shop's cards and freeze, refusing a card that is not a normal piece of the gear catalog or its Masterwork version.</summary>
        public static void ReadGearShop(GearShop shop, PrepSaveData data)
        {
            bool whole = data.shopIds != null && data.shopMasterwork != null && data.shopIds.Length == shop.Size && data.shopMasterwork.Length == shop.Size;
            RunSaveException.Require(whole, "The saved gear shop is missing or broken.");
            var cards = new OwnedGear?[data.shopIds.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                if (string.IsNullOrEmpty(data.shopIds[i]))
                {
                    continue;
                }

                var piece = new OwnedGear(data.shopIds[i], data.shopMasterwork[i]);
                RunSaveException.Require(shop.CanStock(piece), "The saved gear shop has a piece that is not a normal piece of the gear catalog: " + piece + ".");
                cards[i] = piece;
            }

            shop.Restore(cards, data.shopFrozen);
        }

        /// <summary>One saved unit with its slot and gear, refusing a unit the catalogs or the rules (with the run's leader and boons) could not have produced.</summary>
        public static (Slot Slot, OwnedUnit Unit) ReadUnit(UnitCatalog catalog, GearCatalog gear, RunBonuses bonuses, IReadOnlyList<UnitClass> classes, UnitSaveData saved)
        {
            RunSaveException.Require(saved != null, "A saved unit is missing.");
            CatalogEntry entry = catalog.Find(saved.unitId);
            RunSaveException.Require(entry != null, "A saved unit is not in the catalog: " + saved.unitId + ".");
            bool numbersFit = saved.rank >= 1 && saved.rank <= SimulationRules.MAX_RANK
                && saved.xp >= 0 && saved.xp < System.Math.Max(UnitXp.ToNextRank(saved.rank), 1)
                && saved.joinRank >= 1 && saved.joinRank <= saved.rank
                && saved.bonusLevels >= 0;
            RunSaveException.Require(numbersFit, "A saved unit has impossible numbers.");
            UnitPicks picks = ReadPicks(entry, bonuses, classes, saved);

            Slot slot = saved.onBench ? Slot.Bench(saved.benchIndex) : Slot.Board(new Cell(saved.column, saved.row));
            RunSaveException.Require(Roster.Validate(slot) == PrepResult.Ok, "A saved unit stands in a slot that does not exist.");
            var unit = new OwnedUnit(entry, saved.rank, saved.xp, picks, saved.joinRank, saved.bonusLevels);
            unit.FollowBonuses(bonuses);
            RunSaveException.Require(saved.slots >= RunRules.START_SLOTS && saved.slots <= RunRules.MAX_SLOTS, "A saved unit has an impossible number of gear slots.");
            unit.KeepMoreSlots(saved.slots);
            List<OwnedGear> worn = ReadGear(gear, saved.gearIds, saved.gearMasterwork, saved.gearSecondIds, "unit's gear");
            RunSaveException.Require(worn.Count <= saved.slots, "A saved unit wears more gear than it has slots.");
            foreach (OwnedGear piece in worn)
            {
                unit.Wear(piece);
            }

            return (slot, unit);
        }

        /// <summary>
        /// A saved unit's promotion picks, refusing an unknown option or a pick it could not have made: each needs its
        /// level reached, and every pick after the branch needs a branch (Retrain may have cleared the upgrade under a capstone).
        /// An Ascension must also be a rule of the run's classes that works on the unit, never its own class's.
        /// </summary>
        private static UnitPicks ReadPicks(CatalogEntry entry, RunBonuses bonuses, IReadOnlyList<UnitClass> classes, UnitSaveData saved)
        {
            var picks = new UnitPicks((PickOption)saved.branch, (PickOption)saved.upgrade, (PickOption)saved.capstone);
            foreach (PromotionPick pick in UnitPicks.ORDER)
            {
                int option = (int)picks.Of(pick);
                bool fits = option >= (int)PickOption.None && option <= (int)PickOption.Second
                    && (option == (int)PickOption.None || (saved.rank >= bonuses.PickLevel(pick) && picks.Branch != PickOption.None));
                RunSaveException.Require(fits, "A saved unit has a promotion pick it could not have made.");
            }

            if (saved.ascension == 0)
            {
                return picks;
            }

            var ascended = (UnitClass)(saved.ascension - 1);
            bool canAscend = saved.rank >= bonuses.PickLevel(PromotionPick.Ascension) && picks.Branch != PickOption.None
                && classes.Contains(ascended) && entry.CanAscendTo(ascended);
            RunSaveException.Require(canAscend, "A saved unit has an Ascension it could not have made.");
            return picks.WithAscension(ascended);
        }

        /// <summary>
        /// Saved pieces as parallel arrays of ids, Masterwork flags and second ids (empty unless combined), each one the gear
        /// catalog has (a combined piece is never Masterwork, and its two ids must make one of the catalog's combined pieces).
        /// </summary>
        private static List<OwnedGear> ReadGear(GearCatalog gear, string[] ids, bool[] masterwork, string[] secondIds, string where)
        {
            bool whole = ids != null && masterwork != null && secondIds != null && ids.Length == masterwork.Length && ids.Length == secondIds.Length;
            RunSaveException.Require(whole, "The saved " + where + " is missing or broken.");
            var pieces = new List<OwnedGear>(ids.Length);
            for (int i = 0; i < ids.Length; i++)
            {
                OwnedGear? piece = ReadPiece(ids[i], masterwork[i], secondIds[i]);
                bool known = piece.HasValue && gear.Find(piece.Value) != null;
                RunSaveException.Require(known, "The saved " + where + " has a piece the gear catalog does not know: " + ids[i] + " " + secondIds[i] + ".");
                pieces.Add(piece.Value);
            }

            return pieces;
        }

        /// <summary>The piece a saved id, Masterwork flag and second id stand for, or null when they can't be one.</summary>
        private static OwnedGear? ReadPiece(string id, bool masterwork, string secondId)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            if (string.IsNullOrEmpty(secondId))
            {
                return new OwnedGear(id, masterwork);
            }

            return masterwork ? (OwnedGear?)null : OwnedGear.Combined(id, secondId);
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
