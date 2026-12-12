using System;
using System.IO;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>What a level-up shows: the stats gained over all the levels at once and the highest ladder milestone crossed.</summary>
    public class LevelUpTests
    {
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const int HP = 400;
        private const int ATTACK = 30;

        private GameTextTable table;

        [SetUp]
        public void Load()
        {
            table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
        }

        private string English(string key)
        {
            string text = table.Get(key, "en");
            Assert.IsFalse(text.StartsWith("#"), "No text for " + key);
            return text;
        }

        private static UnitDefinition Unit(int attack = ATTACK)
        {
            return new UnitDefinition("Unit", HP, attack);
        }

        private static LadderNode[] Ladder(LadderState picks = LadderState.PickOpen)
        {
            return new[]
            {
                new LadderNode(5, LadderKind.Branch, picks),
                new LadderNode(8, LadderKind.SecondSlot, LadderState.Reached),
                new LadderNode(11, LadderKind.ClassUpgrade, LadderState.Reached),
                new LadderNode(14, LadderKind.Upgrade, picks),
                new LadderNode(26, LadderKind.Legend, LadderState.Locked),
            };
        }

        private static int Gain(int amount, int before, int after)
        {
            return SimulationRules.ScaleByRank(amount, after) - SimulationRules.ScaleByRank(amount, before);
        }

        [Test]
        public void OneLevelGainsTheCardsNumbersAfterMinusBefore()
        {
            LevelUpSummary summary = LevelUpSummary.Of(Unit(), Ladder(), 2, 3);

            Assert.AreEqual(3, summary.Level);
            Assert.AreEqual(Gain(HP, 2, 3), summary.HpGain);
            Assert.AreEqual(Gain(ATTACK, 2, 3), summary.AttackGain);
            Assert.AreEqual("+" + summary.HpGain + " HP +" + summary.AttackGain + " attack", summary.GainText(English, " "));
        }

        [Test]
        public void SeveralLevelsAtOnceAreSummed()
        {
            LevelUpSummary summary = LevelUpSummary.Of(Unit(), Ladder(), 1, 6);

            Assert.AreEqual(Gain(HP, 1, 6), summary.HpGain);
            Assert.AreEqual(Gain(ATTACK, 1, 6), summary.AttackGain);
        }

        [Test]
        public void AStatThatGainsNothingIsLeftOut()
        {
            LevelUpSummary summary = LevelUpSummary.Of(Unit(attack: 1), Ladder(), 1, 2);

            Assert.AreEqual("+" + summary.HpGain + " HP", summary.GainText(English, " "));
        }

        [Test]
        public void ALevelBetweenTwoMilestonesNamesNothing()
        {
            LevelUpSummary summary = LevelUpSummary.Of(Unit(), Ladder(), 5, 7);

            Assert.IsNull(summary.Unlock);
            Assert.IsNull(summary.UnlockText(English));
        }

        [TestCase(4, 5, LadderKind.Branch)]
        [TestCase(7, 8, LadderKind.SecondSlot)]
        [TestCase(10, 11, LadderKind.ClassUpgrade)]
        [TestCase(4, 11, LadderKind.ClassUpgrade)]
        [TestCase(1, 30, LadderKind.Legend)]
        public void CrossingMilestonesNamesTheHighest(int before, int after, LadderKind expected)
        {
            LevelUpSummary summary = LevelUpSummary.Of(Unit(), Ladder(), before, after);

            Assert.AreEqual(expected, summary.Unlock);
            Assert.AreEqual(English(LevelUpSummary.UnlockKeyOf(expected)), summary.UnlockText(English));
        }

        [Test]
        public void APickAlreadyMadeIsNothingNew()
        {
            Assert.IsNull(LevelUpSummary.Of(Unit(), Ladder(LadderState.Reached), 4, 6).Unlock);
            Assert.AreEqual(LadderKind.ClassUpgrade, LevelUpSummary.Of(Unit(), Ladder(LadderState.Reached), 10, 15).Unlock);
        }

        [Test]
        public void EveryMilestoneHasItsLine()
        {
            foreach (LadderKind kind in Enum.GetValues(typeof(LadderKind)))
            {
                Assert.IsNotEmpty(English(LevelUpSummary.UnlockKeyOf(kind)));
            }
        }
    }
}
