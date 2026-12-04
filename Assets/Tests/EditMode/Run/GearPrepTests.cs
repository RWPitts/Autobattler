using System;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Gear in prep: the Armory, putting pieces on and taking them off, moving them between units, selling, and where a leaving unit's gear goes.</summary>
    public class GearPrepTests
    {
        private static readonly OwnedGear Blade = new OwnedGear(RunTestContent.BLADE);
        private static readonly OwnedGear MasterBlade = new OwnedGear(RunTestContent.BLADE, true);
        private static readonly OwnedGear Charm = new OwnedGear(RunTestContent.CHARM);

        private static PrepState NewGearPrep(int gold = 0)
        {
            return new PrepState(UniformCatalog(), 1, gold, RunTestContent.Gear());
        }

        private static OwnedUnit Place(PrepState prep, Slot slot, string id = "Paladin")
        {
            var unit = new OwnedUnit(new CatalogEntry(id, 1, UnitClass.Paladin), 1);
            prep.Roster.Place(slot, unit);
            return unit;
        }

        [Test]
        public void AUnitStartsWithOneSlotAndNoGear()
        {
            PrepState prep = NewGearPrep();
            OwnedUnit unit = Place(prep, Bench(0));

            Assert.That(unit.Slots, Is.EqualTo(RunRules.START_SLOTS));
            Assert.That(unit.Gear, Is.Empty);
            Assert.That(prep.Armory.Pieces, Is.Empty);
        }

        [Test]
        public void EquippingMovesAPieceFromTheArmoryOntoTheUnit()
        {
            PrepState prep = NewGearPrep();
            OwnedUnit unit = Place(prep, Bench(0));
            prep.AddGear(Charm);
            prep.AddGear(Blade);
            int changes = 0;
            prep.OnChanged += () => changes++;

            Assert.That(prep.CheckEquipGear(1, Bench(0)), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.EquipGear(1, Bench(0)), Is.EqualTo(PrepResult.Ok));

            Assert.That(unit.Gear, Is.EqualTo(new[] { Blade }));
            Assert.That(prep.Armory.Pieces, Is.EqualTo(new[] { Charm }));
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void EquippingIsRefusedWhenEverySlotIsWorn()
        {
            PrepState prep = NewGearPrep();
            OwnedUnit unit = Place(prep, Bench(0));
            prep.AddGear(Blade);
            prep.AddGear(Charm);
            prep.EquipGear(0, Bench(0));

            Assert.That(prep.CheckEquipGear(0, Bench(0)), Is.EqualTo(PrepResult.NoFreeGearSlot));
            Assert.That(prep.EquipGear(0, Bench(0)), Is.EqualTo(PrepResult.NoFreeGearSlot));

            Assert.That(unit.Gear, Is.EqualTo(new[] { Blade }));
            Assert.That(prep.Armory.Pieces, Is.EqualTo(new[] { Charm }));
        }

        [Test]
        public void EquippingIsRefusedForAMissingPieceOrUnit()
        {
            PrepState prep = NewGearPrep();
            Place(prep, Bench(0));
            prep.AddGear(Blade);
            int version = prep.Version;

            Assert.That(prep.EquipGear(1, Bench(0)), Is.EqualTo(PrepResult.InvalidGear));
            Assert.That(prep.EquipGear(-1, Bench(0)), Is.EqualTo(PrepResult.InvalidGear));
            Assert.That(prep.EquipGear(0, Bench(1)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.EquipGear(0, Bench(RunRules.BENCH_SLOTS)), Is.EqualTo(PrepResult.InvalidBenchSlot));
            Assert.That(prep.Version, Is.EqualTo(version));
            Assert.That(prep.Armory.Pieces.Count, Is.EqualTo(1));
        }

        [Test]
        public void UnequippingPutsThePieceBackInTheArmory()
        {
            PrepState prep = NewGearPrep();
            OwnedUnit unit = Place(prep, Board(2, 1));
            unit.AddSlot();
            unit.Wear(Blade);
            unit.Wear(Charm);

            Assert.That(prep.UnequipGear(Board(2, 1), 2), Is.EqualTo(PrepResult.InvalidGear));
            Assert.That(prep.UnequipGear(Board(3, 1), 0), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.CheckUnequipGear(Board(2, 1), 0), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.UnequipGear(Board(2, 1), 0), Is.EqualTo(PrepResult.Ok));

            Assert.That(unit.Gear, Is.EqualTo(new[] { Charm }));
            Assert.That(prep.Armory.Pieces, Is.EqualTo(new[] { Blade }));
        }

        [Test]
        public void APieceMovesStraightToAnotherUnit()
        {
            PrepState prep = NewGearPrep();
            OwnedUnit from = Place(prep, Bench(0));
            OwnedUnit to = Place(prep, Board(1, 0));
            from.Wear(MasterBlade);

            Assert.That(prep.CheckMoveGear(Bench(0), 0, Board(1, 0)), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.MoveGear(Bench(0), 0, Board(1, 0)), Is.EqualTo(PrepResult.Ok));

            Assert.That(from.Gear, Is.Empty);
            Assert.That(to.Gear, Is.EqualTo(new[] { MasterBlade }));
            Assert.That(prep.Armory.Pieces, Is.Empty);
        }

        [Test]
        public void MovingAPieceIsRefusedOntoAFullUnitItsOwnWearerOrNothing()
        {
            PrepState prep = NewGearPrep();
            OwnedUnit from = Place(prep, Bench(0));
            OwnedUnit to = Place(prep, Bench(1));
            from.Wear(Blade);
            to.Wear(Charm);
            int version = prep.Version;

            Assert.That(prep.MoveGear(Bench(0), 0, Bench(1)), Is.EqualTo(PrepResult.NoFreeGearSlot));
            Assert.That(prep.MoveGear(Bench(0), 0, Bench(0)), Is.EqualTo(PrepResult.InvalidGear));
            Assert.That(prep.MoveGear(Bench(0), 1, Bench(1)), Is.EqualTo(PrepResult.InvalidGear));
            Assert.That(prep.MoveGear(Bench(0), 0, Bench(2)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.MoveGear(Bench(2), 0, Bench(1)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.Version, Is.EqualTo(version));
            Assert.That(from.Gear, Is.EqualTo(new[] { Blade }));
            Assert.That(to.Gear, Is.EqualTo(new[] { Charm }));
        }

        [TestCase(false, RunTestContent.BLADE, RunRules.NORMAL_GEAR_PRICE)]
        [TestCase(true, RunTestContent.BLADE, RunRules.MASTERWORK_GEAR_PRICE)]
        [TestCase(false, RunTestContent.CHARM, RunRules.ABILITY_GEAR_PRICE)]
        public void SellingAPieceGivesBackHalfItsPriceRoundedDown(bool masterwork, string id, int price)
        {
            PrepState prep = NewGearPrep(gold: 10);
            var piece = new OwnedGear(id, masterwork);
            prep.AddGear(piece);

            Assert.That(prep.Gear.Find(piece).Price, Is.EqualTo(price));
            Assert.That(prep.CheckSellGear(0), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.SellGear(0), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(10 + price * RunRules.GEAR_SELL_PERCENT / 100));
            Assert.That(prep.Armory.Pieces, Is.Empty);
        }

        [Test]
        public void ThePricesComeFromTheKind()
        {
            Assert.That(RunRules.GearPrice(GearKind.Normal), Is.EqualTo(3));
            Assert.That(RunRules.GearPrice(GearKind.Masterwork), Is.EqualTo(6));
            Assert.That(RunRules.GearPrice(GearKind.Ability), Is.EqualTo(8));
            Assert.That(RunRules.GearSellPrice(3), Is.EqualTo(1));
            Assert.That(RunRules.GearSellPrice(6), Is.EqualTo(3));
            Assert.That(RunRules.GearSellPrice(8), Is.EqualTo(4));
        }

        [Test]
        public void SellingAWornPieceTakesItOffAndPaysItsSellPriceInOneChange()
        {
            PrepState prep = NewGearPrep(gold: 10);
            OwnedUnit unit = Place(prep, Bench(0));
            prep.AddGear(MasterBlade);
            prep.EquipGear(0, Bench(0));
            int changes = 0;
            prep.OnChanged += () => changes++;

            Assert.That(prep.CheckSellWornGear(Bench(0), 0), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.SellWornGear(Bench(0), 0), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(10 + RunRules.GearSellPrice(RunRules.MASTERWORK_GEAR_PRICE)));
            Assert.That(unit.Gear, Is.Empty);
            Assert.That(prep.Armory.Pieces, Is.Empty);
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void SellingAWornPieceIsRefusedWithoutThatPieceOrUnit()
        {
            PrepState prep = NewGearPrep(gold: 5);
            Place(prep, Bench(0));

            Assert.That(prep.SellWornGear(Bench(0), 0), Is.EqualTo(PrepResult.InvalidGear));
            Assert.That(prep.SellWornGear(Bench(1), 0), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.Gold, Is.EqualTo(5));
        }

        [Test]
        public void SellingIsRefusedWithoutThatPiece()
        {
            PrepState prep = NewGearPrep(gold: 5);

            Assert.That(prep.SellGear(0), Is.EqualTo(PrepResult.InvalidGear));
            Assert.That(prep.Gold, Is.EqualTo(5));
        }

        [Test]
        public void TheArmoryOnlyTakesPiecesTheCatalogHas()
        {
            PrepState prep = NewGearPrep();

            Assert.Throws<ArgumentException>(() => prep.AddGear(new OwnedGear("gear.test.unknown")));
            Assert.Throws<ArgumentException>(() => prep.AddGear(new OwnedGear(RunTestContent.CHARM, true)));
            Assert.That(prep.Armory.Pieces, Is.Empty);
        }

        [Test]
        public void TheArmoryHoldsAnyNumberOfPieces()
        {
            PrepState prep = NewGearPrep();
            for (int i = 0; i < 40; i++)
            {
                prep.AddGear(Blade);
            }

            Assert.That(prep.Armory.Pieces.Count, Is.EqualTo(40));
        }

        [Test]
        public void AReleasedUnitsGearGoesToTheArmory()
        {
            PrepState prep = NewGearPrep();
            OwnedUnit unit = Place(prep, Board(0, 0));
            unit.AddSlot();
            unit.Wear(Blade);
            unit.Wear(Charm);

            Assert.That(prep.ReleaseUnit(Board(0, 0)), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Armory.Pieces, Is.EqualTo(new[] { Blade, Charm }));
        }

        [Test]
        public void TrainingPutsTheCopysGearInTheArmoryAndKeepsTheHigherSlotCount()
        {
            PrepState prep = NewGearPrep();
            OwnedUnit target = Place(prep, Bench(0));
            OwnedUnit copy = Place(prep, Bench(1));
            target.Wear(Charm);
            copy.AddSlot();
            copy.AddSlot();
            copy.Wear(Blade);
            copy.Wear(MasterBlade);

            Assert.That(prep.TrainUnit(Bench(1), Bench(0)), Is.EqualTo(PrepResult.Ok));

            Assert.That(target.Slots, Is.EqualTo(3));
            Assert.That(target.Gear, Is.EqualTo(new[] { Charm }));
            Assert.That(prep.Armory.Pieces, Is.EqualTo(new[] { Blade, MasterBlade }));
        }

        [Test]
        public void TrainingKeepsTheTargetsSlotsWhenTheyAreHigher()
        {
            PrepState prep = NewGearPrep();
            OwnedUnit target = Place(prep, Bench(0));
            Place(prep, Bench(1));
            target.AddSlot();

            Assert.That(prep.TrainUnit(Bench(1), Bench(0)), Is.EqualTo(PrepResult.Ok));

            Assert.That(target.Slots, Is.EqualTo(2));
        }

        [Test]
        public void ARefusedTrainingMovesNoGear()
        {
            PrepState prep = NewGearPrep();
            OwnedUnit copy = Place(prep, Bench(1));
            copy.Wear(Blade);

            Assert.That(prep.TrainUnit(Bench(1), Bench(0)), Is.EqualTo(PrepResult.EmptySlot));

            Assert.That(copy.Gear, Is.EqualTo(new[] { Blade }));
            Assert.That(prep.Armory.Pieces, Is.Empty);
        }

        [Test]
        public void TheTeamFightsWithTheGearItsUnitsWear()
        {
            PrepState prep = NewGearPrep();
            OwnedUnit geared = Place(prep, Board(1, 0));
            Place(prep, Board(2, 0));
            geared.AddSlot();
            geared.Wear(MasterBlade);
            geared.Wear(Charm);

            TeamSetup team = prep.BuildTeam((id, form) => new UnitDefinition(id, 100, 10));

            Assert.That(team.Placements[0].Gear.Count, Is.EqualTo(2));
            Assert.That(team.Placements[0].Gear[0].Id, Is.EqualTo(RunTestContent.BLADE));
            Assert.That(team.Placements[0].Gear[0].Kind, Is.EqualTo(GearKind.Masterwork));
            Assert.That(team.Placements[0].Gear[1].Kind, Is.EqualTo(GearKind.Ability));
            Assert.That(team.Placements[0].Gear[0], Is.SameAs(prep.Gear.Find(MasterBlade).Piece));
            Assert.That(team.Placements[1].Gear, Is.Empty);
        }
    }
}
