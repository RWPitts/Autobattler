using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class PartyLevelTests
    {
        [TestCase(1, 3, 2, 100, 0, 0)]
        [TestCase(2, 4, 6, 75, 25, 0)]
        [TestCase(3, 5, 10, 55, 35, 10)]
        [TestCase(4, 6, 20, 40, 40, 20)]
        [TestCase(5, 7, 32, 30, 40, 30)]
        [TestCase(6, 8, 0, 25, 40, 35)]
        public void RulesTableMatchesTheDesign(int level, int boardSize, int xpToNext, int odds1, int odds2, int odds3)
        {
            Assert.That(RunRules.BoardSize(level), Is.EqualTo(boardSize));
            Assert.That(RunRules.XpToNext(level), Is.EqualTo(xpToNext));
            Assert.That(RunRules.ShopOddsPercent(level, 1), Is.EqualTo(odds1));
            Assert.That(RunRules.ShopOddsPercent(level, 2), Is.EqualTo(odds2));
            Assert.That(RunRules.ShopOddsPercent(level, 3), Is.EqualTo(odds3));
            Assert.That(odds1 + odds2 + odds3, Is.EqualTo(RunRules.PERCENT));
        }

        [Test]
        public void StartsAtLevelOneWithNoXp()
        {
            var party = new PartyLevel();

            Assert.That(party.Level, Is.EqualTo(1));
            Assert.That(party.Xp, Is.EqualTo(0));
            Assert.That(party.BoardSize, Is.EqualTo(3));
            Assert.That(party.XpToNext, Is.EqualTo(2));
            Assert.That(party.IsMax, Is.False);
        }

        [Test]
        public void XpBelowTheThresholdOnlyAccumulates()
        {
            var party = new PartyLevel();

            party.AddXp(1);

            Assert.That(party.Level, Is.EqualTo(1));
            Assert.That(party.Xp, Is.EqualTo(1));
        }

        [Test]
        public void ReachingTheThresholdExactlyLevelsUpWithNoLeftover()
        {
            var party = new PartyLevel();

            party.AddXp(2);

            Assert.That(party.Level, Is.EqualTo(2));
            Assert.That(party.Xp, Is.EqualTo(0));
            Assert.That(party.BoardSize, Is.EqualTo(4));
            Assert.That(party.XpToNext, Is.EqualTo(6));
        }

        [Test]
        public void LeftoverXpCarriesOverOnLevelUp()
        {
            var party = new PartyLevel();

            party.AddXp(1);
            party.AddXp(4);

            Assert.That(party.Level, Is.EqualTo(2));
            Assert.That(party.Xp, Is.EqualTo(3));
        }

        [Test]
        public void OneGrantCanCrossSeveralLevels()
        {
            var party = new PartyLevel();

            party.AddXp(10);

            Assert.That(party.Level, Is.EqualTo(3));
            Assert.That(party.Xp, Is.EqualTo(2));
        }

        [Test]
        public void ReachingTheMaximumLevelExactlyStopsThere()
        {
            var party = new PartyLevel();

            party.AddXp(2 + 6 + 10 + 20 + 32);

            Assert.That(party.Level, Is.EqualTo(RunRules.MAX_PARTY_LEVEL));
            Assert.That(party.IsMax, Is.True);
            Assert.That(party.Xp, Is.EqualTo(0));
            Assert.That(party.XpToNext, Is.EqualTo(0));
        }

        [Test]
        public void TheMaximumLevelKeepsNoXp()
        {
            var party = new PartyLevel();

            party.AddXp(1000);
            party.AddXp(5);

            Assert.That(party.Level, Is.EqualTo(RunRules.MAX_PARTY_LEVEL));
            Assert.That(party.Xp, Is.EqualTo(0));
            Assert.That(party.BoardSize, Is.EqualTo(8));
        }
    }
}
