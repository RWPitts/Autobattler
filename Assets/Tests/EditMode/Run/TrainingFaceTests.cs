using System.Linq;
using NUnit.Framework;
using static Autobattler.Run.Tests.FaceTestSupport;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Training and Big Training faces: claimed by dragging the die onto an owned unit, their XP, how they pair, and when they are refused.</summary>
    public class TrainingFaceTests
    {
        private static Slot AddUnit(PrepState prep)
        {
            CatalogEntry entry = WaveCatalog().Entries.First(unit => unit.Class == Classes[0]);
            Assert.That(prep.AcquireUnit(entry, RunRules.ActStartingLevel(prep.Act), 0), Is.EqualTo(PrepResult.Ok));
            return Bench(BenchCount(prep) - 1);
        }

        private static int BaseXp(PrepState prep)
        {
            return RunRules.TRAIN_XP * RunRules.ActXpScale(prep.Act);
        }

        [Test]
        public void ATrainingDieTrainsTheUnitItIsDroppedOnAndUsesTheRoll()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Training), ClassFace(0), ClassFace(1));
            Slot unit = AddUnit(prep);
            int xpBefore = prep.Roster.Get(unit).TotalXp;
            int rolls = prep.Dice.RollsLeft;
            TrainInfo? trained = null;
            int claimedDie = -1;
            prep.OnTrained += info => trained = info;
            prep.OnFaceClaimed += die => claimedDie = die;

            Assert.That(prep.CheckClaimTraining(0, unit, out TrainInfo preview), Is.EqualTo(PrepResult.Ok));
            Assert.That(preview.XpGained, Is.EqualTo(BaseXp(prep)));
            Assert.That(prep.ClaimTraining(0, unit), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Roster.Get(unit).TotalXp - xpBefore, Is.EqualTo(BaseXp(prep)));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(rolls - 1));
            Assert.That(trained.HasValue, Is.True);
            Assert.That(trained.Value.HasCopy, Is.False);
            Assert.That(trained.Value.Target, Is.EqualTo(unit));
            Assert.That(claimedDie, Is.EqualTo(0));
        }

        [Test]
        public void ATrainingDiceTrainInfoHasNoCopyAndNoBonusLevels()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Training), Face(FaceKind.Training), Face(FaceKind.Training));
            Slot unit = AddUnit(prep);

            Assert.That(prep.CheckClaimTraining(0, unit, out TrainInfo preview), Is.EqualTo(PrepResult.Ok));

            Assert.That(preview.HasCopy, Is.False);
            Assert.That(preview.CopyBonusLevels, Is.EqualTo(0), "even a triple's Training face gives XP, not bonus levels");
            Assert.That(preview.TrainingBonusPercent, Is.EqualTo(0));
        }

        [Test]
        public void TrainingXpScalesWithTheActAndBigTrainingAndRoundsTheComboDown()
        {
            Assert.That(RunRules.TrainingFaceXp(RunRules.TRAIN_XP, false, false, 1), Is.EqualTo(5));
            Assert.That(RunRules.TrainingFaceXp(RunRules.TRAIN_XP, false, false, 3), Is.EqualTo(5 * 7));
            Assert.That(RunRules.TrainingFaceXp(RunRules.TRAIN_XP, true, false, 3), Is.EqualTo(2 * 5 * 7));
            Assert.That(RunRules.TrainingFaceXp(RunRules.TRAIN_XP, false, true, 1), Is.EqualTo(7), "7.5 rounds down");
            Assert.That(RunRules.TrainingFaceXp(RunRules.TRAIN_XP, false, true, 3), Is.EqualTo(52), "52.5 rounds down");
            Assert.That(RunRules.TrainingFaceXp(RunRules.MENTOR_TRAIN_XP, true, true, 1), Is.EqualTo(30));
        }

        [Test]
        public void ABigTrainingDieGivesTwiceTheXp()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.BigTraining), ClassFace(0), ClassFace(1));
            Slot unit = AddUnit(prep);
            int xpBefore = prep.Roster.Get(unit).TotalXp;

            Assert.That(prep.ClaimTraining(0, unit), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Roster.Get(unit).TotalXp - xpBefore, Is.EqualTo(RunRules.BIG_TRAINING_XP_FACTOR * BaseXp(prep)));
        }

        [Test]
        public void TrainingPairsWithBigTrainingForHalfAsMuchAgainRoundedDown()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Training), Face(FaceKind.BigTraining), ClassFace(0));
            Slot unit = AddUnit(prep);
            int xpBefore = prep.Roster.Get(unit).TotalXp;
            int rolls = prep.Dice.RollsLeft;

            Assert.That(prep.Dice.ComboAt(0), Is.EqualTo(DiceCombo.Pair));
            Assert.That(prep.Dice.ComboAt(1), Is.EqualTo(DiceCombo.Pair));
            Assert.That(prep.TrainingXpAt(1), Is.EqualTo(2 * BaseXp(prep) * 3 / 2));
            Assert.That(prep.ClaimTraining(0, unit), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Roster.Get(unit).TotalXp - xpBefore, Is.EqualTo(BaseXp(prep) * 3 / 2));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(rolls - 1));
        }

        [Test]
        public void ATrainingTripleKeepsTheRoll()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Training), Face(FaceKind.Training), Face(FaceKind.Training));
            Slot unit = AddUnit(prep);
            int xpBefore = prep.Roster.Get(unit).TotalXp;
            int rolls = prep.Dice.RollsLeft;

            Assert.That(prep.Dice.IsTriple, Is.True);
            Assert.That(prep.ClaimTraining(2, unit), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Roster.Get(unit).TotalXp - xpBefore, Is.EqualTo(BaseXp(prep) * 3 / 2));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(rolls));
        }

        [Test]
        public void MentorDoublesTrainingFaces()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Training), ClassFace(0), ClassFace(1));
            LeaderBoonTestSupport.Take(prep.Bonuses, BoonKind.Mentor);
            Slot unit = AddUnit(prep);
            int xpBefore = prep.Roster.Get(unit).TotalXp;

            Assert.That(prep.ClaimTraining(0, unit), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Roster.Get(unit).TotalXp - xpBefore, Is.EqualTo(RunRules.MENTOR_TRAIN_XP * RunRules.ActXpScale(prep.Act)));
        }

        [Test]
        public void WildNeverMatchesTraining()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Wild), Face(FaceKind.Training), ClassFace(0));

            Assert.That(prep.Dice.ComboAt(1), Is.EqualTo(DiceCombo.None));
            Assert.That(prep.Dice.ComboAt(0), Is.EqualTo(DiceCombo.Pair), "the Wild pairs with the class die instead");
        }

        [Test]
        public void ATrainingDieIsRefusedWithNoUnitAndByAPlainClaim()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Training), ClassFace(0), ClassFace(1));
            int rolls = prep.Dice.RollsLeft;

            Assert.That(prep.CheckClaimTraining(0, Bench(0), out _), Is.EqualTo(PrepResult.NoUnitToTrain));
            Assert.That(prep.ClaimTraining(0, Bench(0)), Is.EqualTo(PrepResult.NoUnitToTrain));

            Slot unit = AddUnit(prep);
            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.DragOntoUnit));
            Assert.That(prep.ClaimTraining(1, unit), Is.EqualTo(PrepResult.InvalidCard), "die 1 shows a unit, not a scroll");
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(rolls));
            Assert.That(prep.Dice.ThrownFace(0).Kind, Is.EqualTo(FaceKind.Training));
        }
    }
}
