using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using static Autobattler.Run.Tests.FaceTestSupport;
using static Autobattler.Run.Tests.LeaderBoonTestSupport;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>
    /// The one bonus number of a claim: each combo's bonus levels, in both forms (a fielded unit joins that many levels up; a
    /// copy used to train gives that many times +50% XP), and that the number is kept by the unit and by a save.
    /// </summary>
    public class ClaimBonusTests
    {
        private static readonly object[] CASES =
        {
            new object[] { "none", 0, 0, 0, 5 },
            new object[] { "pair", 1, 0, 1, 7 },
            new object[] { "triple", 2, 0, 2, 10 },
            new object[] { "gilded", 3, 0, 2, 10 },
            new object[] { "gilded pair", 4, 0, 3, 12 },
            new object[] { "gilded triple", 5, 0, 4, 15 },
            new object[] { "echo pair", 6, 0, 1, 7 },
            new object[] { "echo triple", 7, 0, 1, 7 },
        };

        private static PrepState PrepFor(int scenario)
        {
            switch (scenario)
            {
                case 0: return PrepWithDice(ClassFace(0), ClassFace(1), ClassFace(2));
                case 1: return PrepWithDice(ClassFace(0), ClassFace(0), ClassFace(1));
                case 2: return PrepWithDice(ClassFace(0), ClassFace(0), ClassFace(0));
                case 3: return PrepWithDice(Face(FaceKind.Gilded, 0), ClassFace(1), ClassFace(2));
                case 4: return PrepWithDice(Face(FaceKind.Gilded, 0), ClassFace(0), ClassFace(1));
                case 5: return PrepWithDice(Face(FaceKind.Gilded, 0), ClassFace(0), ClassFace(0));
                case 6: return PrepWithDice(Face(FaceKind.Echo), Face(FaceKind.Echo), ClassFace(0));
                default: return PrepWithDice(Face(FaceKind.Echo), Face(FaceKind.Echo), Face(FaceKind.Echo));
            }
        }

        [TestCaseSource(nameof(CASES))]
        public void AFieldedClaimJoinsAtTheStartingLevelPlusItsBonusLevels(string name, int scenario, int die, int bonus, int xp)
        {
            PrepState prep = PrepFor(scenario);

            Assert.That(prep.BonusLevelsAt(die), Is.EqualTo(bonus), name);
            Assert.That(prep.ClaimRankAt(die), Is.EqualTo(RunRules.ActStartingLevel(prep.Act) + bonus), name);
            Assert.That(prep.ClaimFace(die), Is.EqualTo(PrepResult.Ok));

            OwnedUnit unit = prep.Roster.Get(Bench(0));
            Assert.That(unit.Rank, Is.EqualTo(RunRules.ActStartingLevel(prep.Act) + bonus), name);
            Assert.That(unit.BonusLevels, Is.EqualTo(bonus), name);
        }

        [TestCaseSource(nameof(CASES))]
        public void ACopyUsedToTrainGivesFiftyPercentMoreXpForEveryBonusLevel(string name, int scenario, int die, int bonus, int xp)
        {
            PrepState prep = PrepFor(scenario);
            Assert.That(prep.AcquireUnit(prep.Dice.CardAt(die), 1, 0), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.CopyTrainingXpAt(die), Is.EqualTo(xp), name + ", as shown on the die");
            Assert.That(prep.ClaimFace(die), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.CheckTrain(Bench(1), Bench(0), out TrainInfo preview), Is.EqualTo(PrepResult.Ok));
            Assert.That(preview.XpGained, Is.EqualTo(xp), name);
            int before = prep.Roster.Get(Bench(0)).TotalXp;
            Assert.That(prep.TrainUnit(Bench(1), Bench(0)), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Roster.Get(Bench(0)).TotalXp - before, Is.EqualTo(xp), name);
        }

        [TestCaseSource(nameof(CASES))]
        public void TheTrainInfoCarriesTheCopysBonusLevelsAndTheMatchingPercent(string name, int scenario, int die, int bonus, int xp)
        {
            PrepState prep = PrepFor(scenario);
            Assert.That(prep.AcquireUnit(prep.Dice.CardAt(die), 1, 0), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.ClaimFace(die), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.CheckTrain(Bench(1), Bench(0), out TrainInfo preview), Is.EqualTo(PrepResult.Ok));

            Assert.That(preview.CopyBonusLevels, Is.EqualTo(bonus), name);
            Assert.That(preview.TrainingBonusPercent, Is.EqualTo(bonus * RunRules.TRAINING_BONUS_PERCENT_PER_LEVEL), name);
            Assert.That(preview.XpGained, Is.EqualTo(xp), name + ": the numbers are unchanged");
        }

        [Test]
        public void TheActOneTrainingNumbersAreFivePairSevenTripleTenAndGildedTripleFifteen()
        {
            Assert.That(RunRules.CopyTrainingXp(RunRules.TRAIN_XP, 0, 1), Is.EqualTo(5));
            Assert.That(RunRules.CopyTrainingXp(RunRules.TRAIN_XP, RunRules.PAIR_BONUS_LEVELS, 1), Is.EqualTo(7), "7.5 rounds down");
            Assert.That(RunRules.CopyTrainingXp(RunRules.TRAIN_XP, RunRules.TRIPLE_BONUS_LEVELS, 1), Is.EqualTo(10));
            Assert.That(RunRules.CopyTrainingXp(RunRules.TRAIN_XP, RunRules.TRIPLE_BONUS_LEVELS + RunRules.GILDED_BONUS_LEVELS, 1), Is.EqualTo(15));
            Assert.That(RunRules.CopyTrainingXp(RunRules.TRAIN_XP, 2, 4), Is.EqualTo(10 * RunRules.ActXpScale(4)), "the Act's XP scale applies");
        }

        [Test]
        public void ATwinbinderPairIsTwoBonusLevelsInBothFormsAndAnEchoPairIsToo()
        {
            PrepState pair = PrepWithDice(ClassFace(0), ClassFace(0), ClassFace(1));
            pair.Bonuses.SetLeader(LeaderKind.Twinbinder);
            PrepState echoPair = PrepWithDice(Face(FaceKind.Echo), Face(FaceKind.Echo), ClassFace(0));
            echoPair.Bonuses.SetLeader(LeaderKind.Twinbinder);
            PrepState echoTriple = PrepWithDice(Face(FaceKind.Echo), Face(FaceKind.Echo), Face(FaceKind.Echo));
            echoTriple.Bonuses.SetLeader(LeaderKind.Twinbinder);

            foreach (PrepState prep in new[] { pair, echoPair })
            {
                Assert.That(prep.BonusLevelsAt(0), Is.EqualTo(RunRules.TWINBINDER_PAIR_BONUS_LEVELS));
                Assert.That(prep.ClaimRankAt(0), Is.EqualTo(RunRules.ActStartingLevel(1) + 2));
                Assert.That(prep.CopyTrainingXpAt(0), Is.EqualTo(10));
            }

            Assert.That(echoTriple.BonusLevelsAt(0), Is.EqualTo(RunRules.ECHO_COMBO_BONUS_LEVELS), "triples are never raised by Twinbinder");
        }

        [Test]
        public void SteadyHandsBonusRaisesTheTrainingXpToo()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(1), ClassFace(2));
            Take(prep.Bonuses, BoonKind.SteadyHand);
            prep.ToggleLock(0);
            prep.Rethrow();
            prep.Rethrow();

            Assert.That(prep.BonusLevelsAt(0), Is.EqualTo(RunRules.STEADY_HAND_MAX_BONUS_LEVELS));
            Assert.That(prep.CopyTrainingXpAt(0), Is.EqualTo(10));
        }

        [Test]
        public void TheTrainingBonusLeavesTheXpTheCopyEarnedAloneAndAddsItsOwnOnTop()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(0), ClassFace(0));
            CatalogEntry entry = prep.Dice.CardAt(0);
            prep.AcquireUnit(entry, 1, 0);
            prep.ClaimFace(0);
            OwnedUnit copy = prep.Roster.Get(Bench(1));
            copy.AddXp(3);
            Assert.That(copy.EarnedXp, Is.EqualTo(3));

            Assert.That(prep.CheckTrain(Bench(1), Bench(0), out TrainInfo preview), Is.EqualTo(PrepResult.Ok));

            Assert.That(preview.XpGained, Is.EqualTo(10 + 3), "triple bonus on the flat XP only; the earned 3 are not raised");
        }

        [Test]
        public void TheTrainingBonusIsNotCutAtTheLevelCap()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(0), ClassFace(0));
            CatalogEntry entry = prep.Dice.CardAt(0);
            prep.AcquireUnit(entry, Simulation.SimulationRules.MAX_RANK - 1, 0);
            prep.ClaimFace(0);

            Assert.That(prep.CheckTrain(Bench(1), Bench(0), out TrainInfo preview), Is.EqualTo(PrepResult.Ok));

            Assert.That(preview.XpGained, Is.EqualTo(10), "one level from the cap still gets all of it");
            Assert.That(prep.TrainUnit(Bench(1), Bench(0)), Is.EqualTo(PrepResult.Ok));
        }

        [Test]
        public void AClaimedUnitsBonusLevelsSurviveASaveAndALoad()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gilded, 0), ClassFace(0), ClassFace(0));
            prep.ClaimFace(0);
            Assert.That(prep.Roster.Get(Bench(0)).BonusLevels, Is.EqualTo(4));

            PrepState loaded = PrepState.Restore(WaveCatalog(), JsonUtility.FromJson<PrepSaveData>(JsonUtility.ToJson(prep.Save())), RunTestContent.Gear());

            Assert.That(loaded.Roster.Get(Bench(0)).BonusLevels, Is.EqualTo(4));
            Assert.That(loaded.Roster.Get(Bench(0)).Rank, Is.EqualTo(prep.Roster.Get(Bench(0)).Rank));
            Assert.That(JsonUtility.ToJson(loaded.Save()), Is.EqualTo(JsonUtility.ToJson(prep.Save())));
        }

        [Test]
        public void ASteadyHandBonusOfAHeldDieSurvivesASaveAndALoadMidThrow()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(1), ClassFace(2));
            Take(prep.Bonuses, BoonKind.SteadyHand);
            prep.ToggleLock(0);
            prep.Rethrow();
            Assert.That(prep.Dice.SteadyLevelsAt(0), Is.EqualTo(1));

            PrepState loaded = PrepState.Restore(WaveCatalog(), JsonUtility.FromJson<PrepSaveData>(JsonUtility.ToJson(prep.Save())), RunTestContent.Gear(), prep.Bonuses);

            Assert.That(loaded.Dice.SteadyLevelsAt(0), Is.EqualTo(1));
            Assert.That(loaded.BonusLevelsAt(0), Is.EqualTo(prep.BonusLevelsAt(0)));
        }

        [Test]
        public void ASaveWithANegativeBonusOrSteadyLevelIsRefused()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(0), ClassFace(1));
            PrepSaveData negativeSteady = prep.Save();
            negativeSteady.throwSteadyLevels[0] = -1;
            PrepSaveData tooManySteady = prep.Save();
            tooManySteady.throwSteadyLevels[0] = RunRules.STEADY_HAND_MAX_BONUS_LEVELS + 1;
            prep.ClaimFace(0);
            PrepSaveData negativeBonus = prep.Save();
            negativeBonus.units[0].bonusLevels = -1;

            foreach (PrepSaveData data in new[] { negativeBonus, negativeSteady, tooManySteady })
            {
                Assert.Throws<RunSaveException>(() => PrepState.Restore(WaveCatalog(), data, RunTestContent.Gear()));
            }
        }
    }
}
