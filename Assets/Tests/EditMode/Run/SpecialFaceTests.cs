using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.FaceTestSupport;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Special faces on the dice: what Gilded, Wild, Gold, Gear and Echo show and give, how they pair, and where they may be placed.</summary>
    public class SpecialFaceTests
    {
        private static int RecruitRank(PrepState prep)
        {
            return RunRules.RecruitRankAtPartyLevel(prep.Party.Level);
        }

        private static void Claim(PrepState prep, int die)
        {
            Assert.That(prep.ClaimFace(die), Is.EqualTo(PrepResult.Ok));
        }

        /// <summary>Throws the dice again (free, using no roll) until they show what is wanted.</summary>
        private static void ThrowUntil(PrepState prep, System.Func<bool> shown)
        {
            for (int attempt = 0; attempt < 1000 && !shown(); attempt++)
            {
                prep.Dice.Throw(prep.Party.Level);
            }

            Assert.That(shown(), Is.True, "the dice never showed what was wanted");
        }

        private static void Rethrow(PrepState prep)
        {
            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
        }

        [Test]
        public void AGoldFaceShowsNoUnitAndPaysFourGoldForARoll()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gold), ClassFace(0), ClassFace(1));
            int gold = prep.Gold;

            Assert.That(prep.Dice.CardAt(0), Is.Null);
            Assert.That(prep.Dice.Shows(0), Is.True);
            Assert.That(prep.Dice.ComboAt(0), Is.EqualTo(DiceCombo.None));
            Claim(prep, 0);

            Assert.That(prep.Gold, Is.EqualTo(gold + RunRules.GOLD_FACE_GOLD));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS - 1));
            Assert.That(BenchCount(prep), Is.EqualTo(0));
        }

        [Test]
        public void AGoldPairPaysSixAndUsesTheRoll()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gold), Face(FaceKind.Gold), ClassFace(0));
            int gold = prep.Gold;

            Assert.That(prep.Dice.ComboAt(0), Is.EqualTo(DiceCombo.Pair));
            Assert.That(prep.Dice.ComboAt(2), Is.EqualTo(DiceCombo.None));
            Claim(prep, 1);

            Assert.That(prep.Gold, Is.EqualTo(gold + RunRules.GOLD_FACE_GOLD + RunRules.GOLD_FACE_COMBO_GOLD));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS - 1));
        }

        [Test]
        public void AGoldTriplePaysSixAndKeepsTheRoll()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gold), Face(FaceKind.Gold), Face(FaceKind.Gold));
            int gold = prep.Gold;

            Assert.That(prep.Dice.IsTriple, Is.True);
            Claim(prep, 0);

            Assert.That(prep.Gold, Is.EqualTo(gold + RunRules.GOLD_FACE_GOLD + RunRules.GOLD_FACE_COMBO_GOLD));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS));
        }

        [Test]
        public void AGoldFaceCanBeClaimedWithAFullBench()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gold), ClassFace(0), ClassFace(1));
            CatalogEntry unit = TieredCatalog().Find(Classes[0] + "1");
            while (prep.Roster.HasFreeBenchSlot)
            {
                Assert.That(prep.AcquireUnit(unit, 1, 0), Is.EqualTo(PrepResult.Ok));
            }

            Assert.That(prep.ClaimFace(1), Is.EqualTo(PrepResult.BenchFull));
            Claim(prep, 0);
        }

        [Test]
        public void AGearFaceGivesOneRandomNormalPieceToTheArmory()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gear), ClassFace(0), ClassFace(1));

            Claim(prep, 0);

            Assert.That(prep.Armory.Pieces.Count, Is.EqualTo(1));
            Assert.That(prep.Gear.Find(prep.Armory.Pieces[0]).Kind, Is.EqualTo(GearKind.Normal));
            Assert.That(prep.GearPick, Is.Empty);
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS - 1));
        }

        [Test]
        public void AGearPairOpensAPickOfTwoNormalPiecesAndOneGoesToTheArmory()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gear), Face(FaceKind.Gear), ClassFace(0));

            Claim(prep, 0);

            Assert.That(prep.Armory.Pieces, Is.Empty);
            Assert.That(prep.GearPick.Count, Is.EqualTo(RunRules.GEAR_PICK_PIECES));
            Assert.That(prep.GearPick[0], Is.Not.EqualTo(prep.GearPick[1]));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS - 1));
            OwnedGear second = prep.GearPick[1];

            Assert.That(prep.ChooseGearPick(2), Is.EqualTo(PrepResult.InvalidGear));
            Assert.That(prep.ChooseGearPick(1), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Armory.Pieces, Is.EqualTo(new[] { second }));
            Assert.That(prep.GearPick, Is.Empty);
        }

        [Test]
        public void AGearTripleKeepsTheRollAndAnotherGearComboWaitsForTheOpenPick()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gear), Face(FaceKind.Gear), Face(FaceKind.Gear));

            Claim(prep, 0);

            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS));
            Assert.That(prep.GearPick.Count, Is.EqualTo(RunRules.GEAR_PICK_PIECES));
            ThrowUntil(prep, () => prep.Dice.IsTriple && prep.Dice.ThrownFace(0).Kind == FaceKind.Gear);
            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.GearPickOpen));
            Assert.That(prep.ChooseGearPick(0), Is.EqualTo(PrepResult.Ok));
            Claim(prep, 0);
        }

        [Test]
        public void GoldGearAndEchoPairOnlyWithTheirOwnKind()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gold), Face(FaceKind.Gear), Face(FaceKind.Echo));

            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(prep.Dice.ComboAt(die), Is.EqualTo(DiceCombo.None), "die " + die);
            }
        }

        [Test]
        public void AGoldDieCanBeHeldThroughARethrow()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gold), ClassFace(0), ClassFace(1));

            Assert.That(prep.ToggleLock(0), Is.EqualTo(PrepResult.Ok));
            Rethrow(prep);

            Assert.That(prep.Dice.IsLocked(0), Is.True);
            Assert.That(prep.Dice.ThrownFace(0).Kind, Is.EqualTo(FaceKind.Gold));
        }

        [Test]
        public void AGildedFaceShowsItsClassOneTierHigherAndPairsWithItsClass()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gilded, 0), ClassFace(0), ClassFace(1));

            Assert.That(prep.Dice.CardAt(0).Class, Is.EqualTo(Classes[0]));
            Assert.That(prep.Dice.CardAt(0).Tier, Is.EqualTo(1 + RunRules.GILDED_TIER_BONUS), "party level 1 rolls tier 1");
            Assert.That(prep.Dice.CardAt(1).Tier, Is.EqualTo(1));
            Assert.That(prep.Dice.ComboAt(0), Is.EqualTo(DiceCombo.Pair));
            Assert.That(prep.Dice.ComboAt(2), Is.EqualTo(DiceCombo.None));
        }

        [Test]
        public void AGildedFaceAndATripleStackUpToTheTopTier()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gilded, 0), ClassFace(0), ClassFace(0));

            Assert.That(prep.Dice.IsTriple, Is.True);
            Assert.That(prep.Dice.BaseCardAt(0).Tier, Is.EqualTo(2));
            Assert.That(prep.Dice.CardAt(0).Tier, Is.EqualTo(RunRules.TIERS));
            Assert.That(prep.Dice.CardAt(1).Tier, Is.EqualTo(2));

            PrepState allGilded = PrepWithDice(Face(FaceKind.Gilded, 0), Face(FaceKind.Gilded, 0), Face(FaceKind.Gilded, 0));
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(allGilded.Dice.CardAt(die).Tier, Is.EqualTo(RunRules.TIERS), "never past the top tier");
            }
        }

        [Test]
        public void AWildTakesTheClassBothOtherDiceShowAsATriple()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Wild), ClassFace(2), ClassFace(2));

            Assert.That(prep.Dice.IsTriple, Is.True);
            Assert.That(prep.Dice.ThrownClassAt(0), Is.EqualTo(Classes[2]));
            Assert.That(prep.Dice.CardAt(0).Class, Is.EqualTo(Classes[2]));
            Assert.That(prep.Dice.CardAt(0).Tier, Is.EqualTo(2), "a triple's tier bonus");
        }

        [Test]
        public void AWildPairsWithTheOneOtherDieShowingAClass()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Wild), Face(FaceKind.Gold), ClassFace(3));

            Assert.That(prep.Dice.CardAt(0).Class, Is.EqualTo(Classes[3]));
            Assert.That(prep.Dice.ComboAt(0), Is.EqualTo(DiceCombo.Pair));
            Assert.That(prep.Dice.ComboAt(2), Is.EqualTo(DiceCombo.Pair));
            Assert.That(prep.Dice.ComboAt(1), Is.EqualTo(DiceCombo.None), "a Wild never matches Gold");
        }

        [Test]
        public void AWildBesideTwoDifferentClassesPairsWithOneOfThemAtRandom()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Wild), ClassFace(1), ClassFace(4));
            var taken = new HashSet<UnitClass>();

            for (int i = 0; i < 40; i++)
            {
                prep.Dice.Throw(prep.Party.Level);
                taken.Add(prep.Dice.ThrownClassAt(0));
                Assert.That(prep.Dice.ComboAt(0), Is.EqualTo(DiceCombo.Pair));
            }

            Assert.That(taken, Is.EquivalentTo(new[] { Classes[1], Classes[4] }));
        }

        [Test]
        public void TwoWildsWithAClassDieMakeATripleOfThatClass()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Wild), ClassFace(5), Face(FaceKind.Wild));

            Assert.That(prep.Dice.IsTriple, Is.True);
            Assert.That(prep.Dice.ThrownClassAt(0), Is.EqualTo(Classes[5]));
            Assert.That(prep.Dice.ThrownClassAt(2), Is.EqualTo(Classes[5]));
        }

        [Test]
        public void TwoWildsWithoutAClassDieAreAPairOfOneRandomRunClass()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Wild), Face(FaceKind.Wild), Face(FaceKind.Echo));
            var taken = new HashSet<UnitClass>();

            for (int i = 0; i < 60; i++)
            {
                prep.Dice.Throw(prep.Party.Level);
                Assert.That(prep.Dice.ThrownClassAt(1), Is.EqualTo(prep.Dice.ThrownClassAt(0)));
                Assert.That(prep.Dice.ComboAt(0), Is.EqualTo(DiceCombo.Pair));
                Assert.That(prep.Dice.ComboAt(2), Is.EqualTo(DiceCombo.None), "a Wild never matches an Echo");
                taken.Add(prep.Dice.ThrownClassAt(0));
            }

            Assert.That(Classes, Is.SupersetOf(taken));
            Assert.That(taken.Count, Is.GreaterThan(1));
        }

        [Test]
        public void AWildAloneShowsARandomRunClass()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Wild), Face(FaceKind.Gold), Face(FaceKind.Gear));
            var taken = new HashSet<UnitClass>();

            for (int i = 0; i < 60; i++)
            {
                prep.Dice.Throw(prep.Party.Level);
                Assert.That(prep.Dice.ComboAt(0), Is.EqualTo(DiceCombo.None));
                Assert.That(prep.Dice.CardAt(0).Class, Is.EqualTo(prep.Dice.ThrownClassAt(0)));
                taken.Add(prep.Dice.ThrownClassAt(0));
            }

            Assert.That(Classes, Is.SupersetOf(taken));
            Assert.That(taken.Count, Is.GreaterThan(1));
        }

        [Test]
        public void AHeldWildKeepsItsClassWhenTheOtherDiceChange()
        {
            var faces = new DieFace[DiceTray.FACE_COUNT];
            for (int face = 0; face < faces.Length; face++)
            {
                int die = face / RunRules.DIE_FACES;
                faces[face] = die == 0 ? Face(FaceKind.Wild) : die == 1 ? ClassFace(face % 2) : Face(FaceKind.Echo);
            }

            PrepState prep = PrepWithFaces(faces);
            UnitClass held = prep.Dice.ThrownClassAt(0);
            CatalogEntry heldCard = prep.Dice.CardAt(0);
            Assert.That(prep.ToggleLock(0), Is.EqualTo(PrepResult.Ok));

            bool changed = false;
            for (int i = 0; i < 30 && !changed; i++)
            {
                Rethrow(prep);
                changed = prep.Dice.ThrownClassAt(1) != held;
            }

            Assert.That(changed, Is.True, "die 1 showed the other class");
            Assert.That(prep.Dice.ThrownClassAt(0), Is.EqualTo(held));
            Assert.That(prep.Dice.CardAt(0), Is.SameAs(heldCard));
            Assert.That(prep.Dice.ComboAt(0), Is.EqualTo(DiceCombo.None));
        }

        [Test]
        public void AFreshWildPairsWithAHeldWild()
        {
            var faces = new DieFace[DiceTray.FACE_COUNT];
            for (int face = 0; face < faces.Length; face++)
            {
                int die = face / RunRules.DIE_FACES;
                faces[face] = die == 2 ? Face(FaceKind.Echo) : face % 2 == 0 ? Face(FaceKind.Wild) : Face(FaceKind.Echo);
            }

            PrepState prep = PrepWithFaces(faces);
            for (int i = 0; i < 50 && prep.Dice.ThrownFace(0).Kind != FaceKind.Wild; i++)
            {
                prep.Dice.Throw(prep.Party.Level);
            }

            Assert.That(prep.ToggleLock(0), Is.EqualTo(PrepResult.Ok));
            for (int i = 0; i < 50 && prep.Dice.ThrownFace(1).Kind != FaceKind.Wild; i++)
            {
                Rethrow(prep);
            }

            Assert.That(prep.Dice.ThrownFace(1).Kind, Is.EqualTo(FaceKind.Wild));
            Assert.That(prep.Dice.ThrownClassAt(1), Is.EqualTo(prep.Dice.ThrownClassAt(0)));
            Assert.That(prep.Dice.ComboAt(1), Is.EqualTo(DiceCombo.Pair));
        }

        [Test]
        public void ThreeWildsAreATripleOfOneRandomRunClass()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Wild), Face(FaceKind.Wild), Face(FaceKind.Wild));

            Assert.That(prep.Dice.IsTriple, Is.True);
            Assert.That(Classes, Has.Member(prep.Dice.ThrownClassAt(0)));
        }

        [Test]
        public void AnEchoShowsTheUnitTypeOfAnOwnedUnitAndJoinsAtTheRecruitRankWithoutItsGear()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Echo), ClassFace(0), ClassFace(1));
            CatalogEntry owned = TieredCatalog().Find(Classes[2] + "3");
            Assert.That(prep.AcquireUnit(owned, 5, 0), Is.EqualTo(PrepResult.Ok));
            prep.AddGear(new OwnedGear(RunTestContent.BLADE));
            Assert.That(prep.EquipGear(0, Bench(0)), Is.EqualTo(PrepResult.Ok));
            prep.Dice.Throw(prep.Party.Level);

            Assert.That(prep.Dice.CardAt(0).Id, Is.EqualTo(owned.Id));
            Claim(prep, 0);

            OwnedUnit copy = prep.Roster.Get(Bench(1));
            Assert.That(copy.Entry.Id, Is.EqualTo(owned.Id));
            Assert.That(copy.Rank, Is.EqualTo(RecruitRank(prep)));
            Assert.That(copy.Gear, Is.Empty);
        }

        [Test]
        public void AnEchoWithNoUnitsOwnedShowsAUnitOfARunClass()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Echo), Face(FaceKind.Gold), Face(FaceKind.Gear));

            for (int i = 0; i < 20; i++)
            {
                prep.Dice.Throw(prep.Party.Level);
                Assert.That(Classes, Has.Member(prep.Dice.CardAt(0).Class));
            }
        }

        [Test]
        public void AnEchoPairClaimsOneRankHigherAndAnEchoTripleKeepsItsTierAndTheRoll()
        {
            PrepState pair = PrepWithDice(Face(FaceKind.Echo), Face(FaceKind.Echo), ClassFace(0));
            Assert.That(pair.Dice.ComboAt(0), Is.EqualTo(DiceCombo.Pair));
            Assert.That(pair.ClaimRankAt(0), Is.EqualTo(RecruitRank(pair) + pair.Bonuses.PairRankBonus));

            PrepState triple = PrepWithDice(Face(FaceKind.Echo), Face(FaceKind.Echo), Face(FaceKind.Echo));
            Assert.That(triple.Dice.IsTriple, Is.True);
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(triple.Dice.CardAt(die), Is.SameAs(triple.Dice.BaseCardAt(die)), "an Echo triple changes no tier");
            }

            Assert.That(triple.ClaimRankAt(0), Is.EqualTo(RecruitRank(triple) + RunRules.DICE_COMBO_RANK_BONUS));
            Claim(triple, 0);
            Assert.That(triple.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS));
        }

        [Test]
        public void ADieHoldsAtMostTwoGoldAndGearFacesTogether()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(1), ClassFace(2));
            DiceTray dice = prep.Dice;
            dice.Place(FaceKind.Gold, 0, prep.Party.Level);
            dice.Place(FaceKind.Gear, 1, prep.Party.Level);

            Assert.That(dice.CanPlace(FaceKind.Gold, 2), Is.False);
            Assert.That(dice.CanPlace(FaceKind.Gear, 5), Is.False);
            Assert.That(dice.CanPlace(FaceKind.Gold, 1), Is.True, "replacing a Gear face keeps the die at the limit");
            Assert.That(dice.CanPlace(FaceKind.Wild, 2), Is.True);
            Assert.That(dice.CanPlace(FaceKind.Gold, RunRules.DIE_FACES), Is.True, "another die has room");
            Assert.That(dice.Dice[0].GoldOrGearCount(), Is.EqualTo(RunRules.GOLD_GEAR_FACES_PER_DIE));
        }

        [Test]
        public void NoDieWithRoomMeansNoRoomForGoldOrGearButStillForTheOtherKinds()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(1), ClassFace(2));
            FillGoldLimit(prep.Dice, prep.Party.Level);

            Assert.That(prep.Dice.HasRoomFor(FaceKind.Gold), Is.False);
            Assert.That(prep.Dice.HasRoomFor(FaceKind.Gear), Is.False);
            Assert.That(prep.Dice.HasRoomFor(FaceKind.Wild), Is.True);
            Assert.That(prep.Dice.HasRoomFor(FaceKind.Echo), Is.True);
            Assert.That(prep.Dice.HasRoomFor(FaceKind.Gilded), Is.True);
        }

        [Test]
        public void AGildedFaceGoesOnlyOnAClassFaceAndKeepsItsClass()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(1), ClassFace(2));
            DiceTray dice = prep.Dice;
            dice.Place(FaceKind.Wild, 0, prep.Party.Level);

            Assert.That(dice.CanPlace(FaceKind.Gilded, 0), Is.False, "not on a Wild face");
            dice.Place(FaceKind.Gilded, 7, prep.Party.Level);

            Assert.That(dice.FaceOf(7), Is.EqualTo(DieFace.Of(FaceKind.Gilded, Classes[1])));
            Assert.That(dice.CanPlace(FaceKind.Gilded, 7), Is.False, "not on a Gilded face");
            Assert.That(dice.CanPlace(FaceKind.Class, 8), Is.False, "only special faces are placed");
        }

        [Test]
        public void AnyFaceMayBeReplacedAndPlacingThrowsTheDiceAgain()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(1), ClassFace(2));
            DiceTray dice = prep.Dice;
            dice.Place(FaceKind.Echo, 0, prep.Party.Level);
            dice.Place(FaceKind.Gold, 0, prep.Party.Level);

            Assert.That(dice.FaceOf(0).Kind, Is.EqualTo(FaceKind.Gold));
            Assert.That(dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS));
            Assert.That(dice.Shows(0) && dice.Shows(1) && dice.Shows(2), Is.True);
        }

        [Test]
        public void ACarveMayOverwriteASpecialFaceButNotAFaceOfItsOwnClass()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(1), ClassFace(2));
            DiceTray dice = prep.Dice;
            dice.Place(FaceKind.Gold, 0, prep.Party.Level);
            dice.Place(FaceKind.Gilded, 6, prep.Party.Level);

            Assert.That(dice.IsCarvable(Classes[1], 6), Is.False, "a Gilded face of that class");
            Assert.That(dice.CanCarve(Classes[1], 0, 1), Is.True);

            dice.Carve(Classes[1], 0, 1, prep.Party.Level);

            Assert.That(dice.FaceOf(0), Is.EqualTo(ClassFace(1)));
            Assert.That(dice.Dice[0].GoldOrGearCount(), Is.EqualTo(0));
        }

        [Test]
        public void ACompletingFaceHintCountsSpecialKinds()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gold), Face(FaceKind.Gold), Face(FaceKind.Wild));

            Assert.That(prep.Dice.CanComplete(0), Is.False, "the other dice, Gold and a Wild, don't match and none is held");
            Assert.That(prep.ToggleLock(1), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Dice.CanComplete(0), Is.True, "a Gold face matches the held Gold die");
            Assert.That(prep.Dice.CanComplete(2), Is.False, "a Wild never completes Gold");
        }
    }
}
