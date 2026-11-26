using System;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    public class PrepEconomyTests
    {
        [Test]
        public void ANewRunStartsAtLevelOneWithTheStartingGold()
        {
            PrepState prep = NewPrep(gold: 7);

            Assert.That(prep.Gold, Is.EqualTo(7));
            Assert.That(prep.Party.Level, Is.EqualTo(1));
            Assert.That(prep.Party.Xp, Is.EqualTo(0));
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(0));
            Assert.That(BenchCount(prep), Is.EqualTo(0));
            Assert.That(prep.Version, Is.EqualTo(0));
        }

        [Test]
        public void BuyXpCostsFourGoldAndGivesFourXpWithCarryOver()
        {
            PrepState prep = NewPrep(gold: 10);

            Assert.That(prep.BuyXp(), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(6));
            Assert.That(prep.Party.Level, Is.EqualTo(2));
            Assert.That(prep.Party.Xp, Is.EqualTo(2));
        }

        [Test]
        public void BuyXpIsRefusedWhenGoldIsShort()
        {
            PrepState prep = NewPrep(gold: 3);
            int version = prep.Version;

            Assert.That(prep.BuyXp(), Is.EqualTo(PrepResult.NotEnoughGold));

            Assert.That(prep.Gold, Is.EqualTo(3));
            Assert.That(prep.Party.Xp, Is.EqualTo(0));
            Assert.That(prep.Version, Is.EqualTo(version));
        }

        [Test]
        public void BuyXpWithExactlyFourGoldWorks()
        {
            PrepState prep = NewPrep(gold: 4);

            Assert.That(prep.BuyXp(), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Gold, Is.EqualTo(0));
        }

        [Test]
        public void ACompletedFightGivesTwoXpAndNoGold()
        {
            PrepState prep = NewPrep(gold: 12);
            prep.BuyXp();
            prep.BuyXp();
            Assert.That(prep.Party.Level, Is.EqualTo(3));
            Assert.That(prep.Party.Xp, Is.EqualTo(2));
            Assert.That(prep.Gold, Is.EqualTo(4));

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.Party.Xp, Is.EqualTo(4));
            Assert.That(prep.Gold, Is.EqualTo(4));
        }

        [Test]
        public void FightsRaiseThePartyLevelAtTheTableThresholds()
        {
            PrepState prep = NewPrep();

            // 2, 4, 6, 8 and 10 XP to the next level: at 2 XP per fight the party reaches level 6 after 15 fights.
            int[] fightsForLevel = { 0, 0, 1, 3, 6, 10, 15 };
            for (int fight = 1; fight <= 15; fight++)
            {
                prep.CompleteFight(FightOutcome.Win);

                int expectedLevel = 1;
                for (int level = 2; level <= RunRules.MAX_PARTY_LEVEL; level++)
                {
                    if (fight >= fightsForLevel[level])
                    {
                        expectedLevel = level;
                    }
                }

                Assert.That(prep.Party.Level, Is.EqualTo(expectedLevel), "after fight " + fight);
            }
        }

        [Test]
        public void TheMaximumLevelRefusesToSellXpAndChargesNothing()
        {
            PrepState prep = NewPrep(gold: 20);
            for (int fight = 0; fight < 15; fight++)
            {
                prep.CompleteFight(FightOutcome.Win);
            }

            Assert.That(prep.Party.IsMax, Is.True);
            int version = prep.Version;

            Assert.That(prep.BuyXp(), Is.EqualTo(PrepResult.MaxLevel));

            Assert.That(prep.Gold, Is.EqualTo(20));
            Assert.That(prep.Party.Level, Is.EqualTo(RunRules.MAX_PARTY_LEVEL));
            Assert.That(prep.Version, Is.EqualTo(version));

            prep.CompleteFight(FightOutcome.Win);
            Assert.That(prep.Party.Level, Is.EqualTo(RunRules.MAX_PARTY_LEVEL));
            Assert.That(prep.Party.Xp, Is.EqualTo(0));
        }

        [Test]
        public void GoldIncomeIsAddedByTheCaller()
        {
            PrepState prep = NewPrep(gold: 3);

            prep.AddGold(5);

            Assert.That(prep.Gold, Is.EqualTo(8));
        }

        [Test]
        public void AddingNegativeGoldIsAProgrammingError()
        {
            PrepState prep = NewPrep(gold: 3);

            Assert.Throws<ArgumentOutOfRangeException>(() => prep.AddGold(-1));
            Assert.That(prep.Gold, Is.EqualTo(3));
        }
    }
}
