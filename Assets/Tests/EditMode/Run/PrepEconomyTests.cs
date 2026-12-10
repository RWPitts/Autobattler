using System;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    public class PrepEconomyTests
    {
        [Test]
        public void ANewRunStartsWithTheStartingGoldAndNoUnits()
        {
            PrepState prep = NewPrep(gold: 7);

            Assert.That(prep.Gold, Is.EqualTo(7));
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(0));
            Assert.That(BenchCount(prep), Is.EqualTo(0));
            Assert.That(prep.Version, Is.EqualTo(0));
        }

        [Test]
        public void ACompletedFightPaysNoGoldByItself()
        {
            PrepState prep = NewPrep(gold: 4);

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.Gold, Is.EqualTo(4));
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
