using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEngine;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Dice that pay: holding dice for a rethrow, pairs claiming a rank higher, and triples one tier higher that keep the roll.</summary>
    public class DiceComboTests
    {
        private const int SEED = 3;

        /// <summary>Die faces given by rotation index (0 to 5), 6 per die: every face of a die the same class.</summary>
        private static int[] DieClasses(int die0, int die1, int die2)
        {
            var faces = new int[DiceTray.FACE_COUNT];
            for (int face = 0; face < faces.Length; face++)
            {
                int die = face / RunRules.DIE_FACES;
                faces[face] = die == 0 ? die0 : die == 1 ? die1 : die2;
            }

            return faces;
        }

        /// <summary>A first prep (7 rolls, party level 1) whose tray faces are all Class faces of the given rotation classes, freshly thrown with them.</summary>
        private static PrepState PrepWithFaces(int[] rotationIndexOfFace, UnitCatalog catalog = null)
        {
            PrepSaveData data = new PrepState(TieredCatalog(), SEED, RICH).Save();
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                data.diceFaces[face] = data.classes[rotationIndexOfFace[face]];
                data.diceFaceKinds[face] = (int)FaceKind.Class;
            }

            data.throwCards = new[] { string.Empty, string.Empty, string.Empty };
            data.throwFaces = new int[RunRules.DICE_COUNT];
            PrepState prep = PrepState.Restore(catalog ?? TieredCatalog(), data);
            prep.Dice.Throw(prep.Act);
            return prep;
        }

        private static PrepState NoComboPrep()
        {
            return PrepWithFaces(DieClasses(0, 1, 2));
        }

        private static PrepState PairPrep()
        {
            return PrepWithFaces(DieClasses(0, 0, 1));
        }

        private static PrepState TriplePrep(UnitCatalog catalog = null)
        {
            return PrepWithFaces(DieClasses(0, 0, 0), catalog);
        }

        private static int RecruitRank(PrepState prep)
        {
            return RunRules.ActStartingLevel(prep.Act);
        }

        private static void Lock(PrepState prep, int die)
        {
            Assert.That(prep.ToggleLock(die), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Dice.IsLocked(die), Is.True);
        }

        [Test]
        public void HoldingADieIsFreeAndCanBeUndone()
        {
            PrepState prep = NoComboPrep();
            int gold = prep.Gold;

            Lock(prep, 1);
            Assert.That(prep.ToggleLock(1), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Dice.IsLocked(1), Is.False);
            Assert.That(prep.Gold, Is.EqualTo(gold));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS));
        }

        [Test]
        public void OneDieMustStayFree()
        {
            PrepState prep = NoComboPrep();
            Lock(prep, 0);
            Lock(prep, 1);

            Assert.That(prep.Dice.CanLock(2), Is.False);
            Assert.That(prep.ToggleLock(2), Is.EqualTo(PrepResult.LastUnlockedDie));
            Assert.That(prep.Dice.IsLocked(2), Is.False);

            Assert.That(prep.ToggleLock(0), Is.EqualTo(PrepResult.Ok));
            Lock(prep, 2);
        }

        [Test]
        public void NoDieCanBeHeldWithoutRolls()
        {
            PrepState prep = NoComboPrep();
            prep.CompleteLostTry();

            Assert.That(prep.ToggleLock(0), Is.EqualTo(PrepResult.CannotLock));
        }

        [Test]
        public void ADieWithoutAUnitCannotBeHeld()
        {
            var classes = new PrepState(TieredCatalog(), SEED).Classes;
            var catalog = new UnitCatalog(new List<CatalogEntry> { new CatalogEntry("Only", 1, classes[1]) });
            PrepState prep = PrepWithFaces(DieClasses(0, 1, 1), catalog);
            Assert.That(prep.Dice.CardAt(0), Is.Null);

            Assert.That(prep.ToggleLock(0), Is.EqualTo(PrepResult.CannotLock));
            Lock(prep, 1);
        }

        [Test]
        public void NoDieCanBeHeldWhileATripleShows()
        {
            PrepState prep = TriplePrep();
            Assert.That(prep.Dice.IsTriple, Is.True);

            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(prep.ToggleLock(die), Is.EqualTo(PrepResult.CannotLock));
            }
        }

        [TestCase(-1)]
        [TestCase(RunRules.DICE_COUNT)]
        public void HoldingNeedsADieOfTheTray(int die)
        {
            Assert.That(NoComboPrep().ToggleLock(die), Is.EqualTo(PrepResult.InvalidCard));
        }

        [Test]
        public void ARethrowKeepsTheHeldDiceAndThrowsTheRest()
        {
            PrepState prep = NoComboPrep();
            Lock(prep, 0);
            Lock(prep, 2);
            CatalogEntry heldCard0 = prep.Dice.CardAt(0);
            CatalogEntry heldCard2 = prep.Dice.CardAt(2);
            int heldFace0 = prep.Dice.ThrownFaceAt(0);
            int heldFace2 = prep.Dice.ThrownFaceAt(2);
            var freeFaces = new HashSet<int>();

            for (int rethrow = 0; rethrow < 30; rethrow++)
            {
                Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
                Assert.That(prep.Dice.CardAt(0), Is.SameAs(heldCard0));
                Assert.That(prep.Dice.CardAt(2), Is.SameAs(heldCard2));
                Assert.That(prep.Dice.ThrownFaceAt(0), Is.EqualTo(heldFace0));
                Assert.That(prep.Dice.ThrownFaceAt(2), Is.EqualTo(heldFace2));
                Assert.That(prep.Dice.IsLocked(0) && prep.Dice.IsLocked(2), Is.True, "a rethrow keeps the holds");
                freeFaces.Add(prep.Dice.ThrownFaceAt(1));
            }

            Assert.That(freeFaces.Count, Is.GreaterThan(1), "the free die was thrown again");
        }

        [Test]
        public void AClaimLetsGoOfTheHeldDice()
        {
            PrepState prep = NoComboPrep();
            Lock(prep, 0);

            Assert.That(prep.ClaimFace(1), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Dice.IsLocked(0), Is.False);
        }

        [Test]
        public void APassLetsGoOfTheHeldDice()
        {
            PrepState prep = NoComboPrep();
            Lock(prep, 0);

            Assert.That(prep.PassRoll(), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Dice.IsLocked(0), Is.False);
        }

        [Test]
        public void APlacedSpareLetsGoOfTheHeldDice()
        {
            PrepState prep = NoComboPrep();
            Lock(prep, 0);

            FaceTestSupport.SetFace(prep.Dice, 0, DieFace.Of(prep.Classes[1]), prep.Act);

            Assert.That(prep.Dice.IsLocked(0), Is.False);
        }

        [Test]
        public void ANewPrepLetsGoOfTheHeldDice()
        {
            PrepState prep = NoComboPrep();
            Lock(prep, 0);

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.Dice.IsLocked(0), Is.False);
        }

        [Test]
        public void ThrownDiceWithoutAMatchMakeNoCombo()
        {
            PrepState prep = NoComboPrep();

            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(prep.Dice.ComboAt(die), Is.EqualTo(DiceCombo.None));
                Assert.That(prep.ClaimRankAt(die), Is.EqualTo(RecruitRank(prep)));
            }
        }

        [Test]
        public void APairClaimsOneRankHigherAndTheOddDieTheRecruitRank()
        {
            PrepState prep = PairPrep();
            Assert.That(prep.Dice.ComboAt(0), Is.EqualTo(DiceCombo.Pair));
            Assert.That(prep.Dice.ComboAt(1), Is.EqualTo(DiceCombo.Pair));
            Assert.That(prep.Dice.ComboAt(2), Is.EqualTo(DiceCombo.None));
            int recruitRank = RecruitRank(prep);

            Assert.That(prep.ClaimFace(1), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.ClaimFace(2), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(recruitRank + RunRules.DICE_COMBO_RANK_BONUS));
            Assert.That(prep.Roster.Get(Bench(1)).Rank, Is.EqualTo(recruitRank));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS - 2), "a pair's claim uses its roll");
        }

        [Test]
        public void ATripleShowsEveryUnitOneTierHigher()
        {
            PrepState prep = TriplePrep();

            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(prep.Dice.ComboAt(die), Is.EqualTo(DiceCombo.Triple));
                Assert.That(prep.Dice.CardAt(die).Tier, Is.EqualTo(prep.Dice.BaseCardAt(die).Tier + RunRules.DICE_TRIPLE_TIER_BONUS), "Act 1 rolls tiers 1 and 2 only");
                Assert.That(prep.Dice.CardAt(die).Class, Is.EqualTo(prep.Classes[0]));
            }
        }

        [Test]
        public void ATripleOfTopTierUnitsStaysAtTheTopTier()
        {
            PrepState prep = TriplePrep(UniformCatalog(RunRules.TIERS));

            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(prep.Dice.CardAt(die).Tier, Is.EqualTo(RunRules.TIERS));
            }
        }

        [Test]
        public void ATripleClaimJoinsOneRankHigherKeepsTheRollAndThrowsAllAgain()
        {
            PrepState prep = TriplePrep();
            CatalogEntry claimed = prep.Dice.CardAt(1);
            var events = new List<string>();
            prep.OnFaceClaimed += die => events.Add("claimed " + die);
            prep.OnDiceThrown += () => events.Add("thrown");

            Assert.That(prep.ClaimFace(1), Is.EqualTo(PrepResult.Ok));

            OwnedUnit unit = prep.Roster.Get(Bench(0));
            Assert.That(unit.Entry, Is.SameAs(claimed));
            Assert.That(unit.Rank, Is.EqualTo(RecruitRank(prep) + RunRules.DICE_COMBO_RANK_BONUS));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS));
            Assert.That(events, Is.EqualTo(new[] { "claimed 1", "thrown" }));
        }

        [Test]
        public void ARethrowThatMakesATripleUpgradesTheHeldDiceAndLetsGoOfThem()
        {
            // Dice 0 and 1 always show class 0; die 2 shows class 0 on half its faces.
            int[] faces = DieClasses(0, 0, 1);
            for (int face = 0; face < RunRules.DIE_FACES; face += 2)
            {
                faces[2 * RunRules.DIE_FACES + face] = 0;
            }

            PrepState prep = PrepWithFaces(faces);
            for (int attempt = 0; attempt < 1000 && (prep.Dice.IsTriple || prep.Dice.CardAt(0).Tier != 1 || prep.Dice.CardAt(1).Tier != 1); attempt++)
            {
                prep.Dice.Throw(prep.Act);
            }

            Lock(prep, 0);
            Lock(prep, 1);
            Assert.That(prep.Dice.CardAt(0).Tier, Is.EqualTo(1));

            for (int rethrow = 0; rethrow < 50 && !prep.Dice.IsTriple; rethrow++)
            {
                Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
            }

            Assert.That(prep.Dice.IsTriple, Is.True, "die 2 lands on class 0 within 50 throws");
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(prep.Dice.IsLocked(die), Is.False);
                Assert.That(prep.Dice.CardAt(die).Tier, Is.EqualTo(prep.Dice.BaseCardAt(die).Tier + RunRules.DICE_TRIPLE_TIER_BONUS));
            }
        }

        [Test]
        public void ASavedThrowComesBackWithNoDieHeld()
        {
            PrepState prep = NoComboPrep();
            Lock(prep, 0);
            string json = JsonUtility.ToJson(prep.Save());

            PrepState restored = PrepState.Restore(TieredCatalog(), JsonUtility.FromJson<PrepSaveData>(json));

            Assert.That(restored.Dice.IsLocked(0), Is.False);
            Assert.That(DiceText(restored), Is.EqualTo(DiceText(prep)));
        }

        [Test]
        public void ASavedTripleComesBackAsShown()
        {
            PrepState prep = TriplePrep();
            string json = JsonUtility.ToJson(prep.Save());

            PrepState restored = PrepState.Restore(TieredCatalog(), JsonUtility.FromJson<PrepSaveData>(json));

            Assert.That(restored.Dice.IsTriple, Is.True);
            Assert.That(DiceText(restored), Is.EqualTo(DiceText(prep)));
        }

        [Test]
        public void WithoutATripleTheBaseUnitIsTheUnitShown()
        {
            PrepState prep = PairPrep();

            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(prep.Dice.BaseCardAt(die), Is.SameAs(prep.Dice.CardAt(die)));
            }
        }

        [Test]
        public void ATriplesBaseUnitsAreOneTierLowerOfTheSameClass()
        {
            PrepState prep = TriplePrep();

            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(prep.Dice.BaseCardAt(die).Class, Is.EqualTo(prep.Dice.CardAt(die).Class));
                Assert.That(prep.Dice.BaseCardAt(die).Tier, Is.EqualTo(prep.Dice.CardAt(die).Tier - 1));
            }
        }

        [Test]
        public void ATripleOfTopTierUnitsHasTopTierBaseUnits()
        {
            PrepState prep = TriplePrep(UniformCatalog(RunRules.TIERS));

            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(prep.Dice.BaseCardAt(die).Tier, Is.EqualTo(RunRules.TIERS));
            }
        }

        [Test]
        public void ADieWithAFaceOfAHeldDiesClassCanComplete()
        {
            // Die 1 shows class 1 except one face of class 0, die 0's class.
            int[] faces = DieClasses(0, 1, 2);
            faces[RunRules.DIE_FACES + 3] = 0;
            PrepState prep = PrepWithFaces(faces);
            Assert.That(prep.Dice.CanComplete(1), Is.False, "dice 0 and 2 differ and none is held");

            Lock(prep, 0);

            Assert.That(prep.Dice.CanComplete(1), Is.True);
        }

        [Test]
        public void ADieWithAFaceOfTheOtherDicesPairCanComplete()
        {
            int[] faces = DieClasses(0, 0, 1);
            faces[2 * RunRules.DIE_FACES] = 0;
            PrepState prep = PrepWithFaces(faces);

            Assert.That(prep.Dice.CanComplete(2), Is.True);
        }

        [Test]
        public void ADieWithoutAMatchingFaceCannotComplete()
        {
            PrepState prep = PairPrep();
            Lock(prep, 2);

            Assert.That(prep.Dice.CanComplete(2), Is.False, "die 2 has only class 1 faces");
            Assert.That(prep.Dice.CanComplete(0), Is.False, "die 0 has only class 0 faces; die 2 holds class 1");
        }
    }
}
