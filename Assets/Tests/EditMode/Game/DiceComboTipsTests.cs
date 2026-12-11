using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>The pair and triple tips: shown while such a combo is on the dice, until the player has claimed one of that kind, for good.</summary>
    public class DiceComboTipsTests
    {
        private static UnitCatalog Catalog()
        {
            var entries = new List<CatalogEntry>();
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                entries.Add(new CatalogEntry(((UnitClass)i).ToString(), 1, (UnitClass)i));
            }

            return new UnitCatalog(entries);
        }

        /// <summary>A prep whose dice 0 and 1 always show the first rotation class and die 2 the given one, after a rethrow.</summary>
        private static PrepState PrepWithDie2Class(int rotationIndex)
        {
            UnitCatalog catalog = Catalog();
            PrepSaveData data = new PrepState(catalog, 1, 100).Save();
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                data.diceFaces[face] = data.classes[face < 2 * RunRules.DIE_FACES ? 0 : rotationIndex];
            }

            data.throwCards = new[] { string.Empty, string.Empty, string.Empty };
            PrepState prep = PrepState.Restore(catalog, data);
            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
            return prep;
        }

        /// <summary>A prep whose die 0 shows a Training face, die 1 a Big Training face and die 2 a Class face, after a rethrow: a Training pair.</summary>
        private static PrepState PrepWithTrainingPair()
        {
            UnitCatalog catalog = Catalog();
            PrepSaveData data = new PrepState(catalog, 1, 100).Save();
            FaceKind[] kinds = { FaceKind.Training, FaceKind.BigTraining, FaceKind.Class };
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                int die = face / RunRules.DIE_FACES;
                data.diceFaceKinds[face] = (int)kinds[die];
                data.diceFaces[face] = kinds[die] == FaceKind.Class ? data.classes[0] : 0;
            }

            data.throwCards = new[] { string.Empty, string.Empty, string.Empty };
            PrepState prep = PrepState.Restore(catalog, data);
            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
            return prep;
        }

        [Test]
        public void ATrainingPairShowsItsOwnTipEvenAfterAUnitPairWasLearned()
        {
            var tips = new DiceComboTips(new MemoryStorage());
            tips.MarkClaimed(DiceCombo.Pair);
            PrepState trainingPair = PrepWithTrainingPair();

            Assert.That(tips.TipKey(trainingPair.Dice), Is.EqualTo("dice.tip.pair_training"));

            tips.MarkClaimed(DiceCombo.Pair, true);

            Assert.That(tips.TipKey(trainingPair.Dice), Is.Null, "it stays learned");
        }

        [Test]
        public void ClaimingATrainingPairDoesNotTeachTheUnitPair()
        {
            var tips = new DiceComboTips(new MemoryStorage());

            tips.MarkClaimed(DiceCombo.Pair, true);

            Assert.That(tips.TipKey(PrepWithDie2Class(1).Dice), Is.EqualTo("dice.tip.pair"));
            Assert.That(GameText.Get("dice.tip.pair_training"), Does.Not.StartWith("#"));
        }

        [Test]
        public void APairShowsItsTipUntilAPairIsClaimed()
        {
            var storage = new MemoryStorage();
            PrepState prep = PrepWithDie2Class(1);

            Assert.That(new DiceComboTips(storage).TipKey(prep.Dice), Is.EqualTo("dice.tip.pair"));

            new DiceComboTips(storage).MarkClaimed(DiceCombo.Pair);

            Assert.That(new DiceComboTips(storage).TipKey(prep.Dice), Is.Null, "it stays learned");
        }

        [Test]
        public void ATripleShowsItsOwnTipEvenAfterAPairWasClaimed()
        {
            var storage = new MemoryStorage();
            var tips = new DiceComboTips(storage);
            tips.MarkClaimed(DiceCombo.Pair);
            PrepState prep = PrepWithDie2Class(0);

            Assert.That(tips.TipKey(prep.Dice), Is.EqualTo("dice.tip.triple"));

            tips.MarkClaimed(DiceCombo.Triple);

            Assert.That(tips.TipKey(prep.Dice), Is.Null);
        }

        [Test]
        public void AnEmptyThrowShowsNoTip()
        {
            PrepState prep = PrepWithDie2Class(1);
            prep.CompleteLostTry();

            Assert.That(new DiceComboTips(new MemoryStorage()).TipKey(prep.Dice), Is.Null);
        }

        private sealed class MemoryStorage : ISettingsStorage
        {
            private readonly Dictionary<string, int> values = new Dictionary<string, int>();

            public bool TryGetInt(string key, out int value)
            {
                return values.TryGetValue(key, out value);
            }

            public void SetInt(string key, int value)
            {
                values[key] = value;
            }

            public void Flush()
            {
            }
        }
    }
}
