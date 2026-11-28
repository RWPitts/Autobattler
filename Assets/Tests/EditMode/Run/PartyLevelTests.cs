using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class PartyLevelTests
    {
        [TestCase(1, 3, 2, 100, 0, 0)]
        [TestCase(2, 4, 4, 75, 25, 0)]
        [TestCase(3, 5, 6, 55, 35, 10)]
        [TestCase(4, 6, 8, 40, 40, 20)]
        [TestCase(5, 7, 10, 30, 40, 30)]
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

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void DiceOddsMatchTheShopUpToLevelThree(int level)
        {
            for (int price = 1; price <= RunRules.PRICE_TIERS; price++)
            {
                Assert.That(RunRules.DiceOddsPercent(level, price), Is.EqualTo(RunRules.ShopOddsPercent(level, price)));
            }
        }

        [Test]
        public void EveryDiceOddsRowSumsToOneHundred()
        {
            for (int level = 1; level <= RunRules.MAX_PARTY_LEVEL; level++)
            {
                int sum = 0;
                for (int price = 1; price <= RunRules.PRICE_TIERS; price++)
                {
                    sum += RunRules.DiceOddsPercent(level, price);
                }

                Assert.That(sum, Is.EqualTo(RunRules.PERCENT), "level " + level);
            }
        }

        [Test]
        public void DiceRollThreeGoldUnitsNoMoreOftenThanTheShopFromLevelFour()
        {
            for (int level = 4; level <= RunRules.MAX_PARTY_LEVEL; level++)
            {
                Assert.That(RunRules.DiceOddsPercent(level, 3), Is.LessThanOrEqualTo(RunRules.ShopOddsPercent(level, 3)), "level " + level);
            }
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
            Assert.That(party.XpToNext, Is.EqualTo(4));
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
            Assert.That(party.Xp, Is.EqualTo(4));
        }

        [Test]
        public void ReachingTheMaximumLevelExactlyStopsThere()
        {
            var party = new PartyLevel();

            party.AddXp(2 + 4 + 6 + 8 + 10);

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
