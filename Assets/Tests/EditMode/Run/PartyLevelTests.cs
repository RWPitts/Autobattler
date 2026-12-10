using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class PartyLevelTests
    {
        [TestCase(1, 2, 100, 0, 0)]
        [TestCase(2, 4, 75, 25, 0)]
        [TestCase(3, 6, 55, 35, 10)]
        [TestCase(4, 8, 55, 35, 10)]
        [TestCase(5, 10, 55, 35, 10)]
        [TestCase(6, 0, 40, 40, 20)]
        public void RulesTableMatchesTheDesign(int level, int xpToNext, int odds1, int odds2, int odds3)
        {
            Assert.That(RunRules.XpToNext(level), Is.EqualTo(xpToNext));
            Assert.That(RunRules.DiceOddsPercent(level, 1), Is.EqualTo(odds1));
            Assert.That(RunRules.DiceOddsPercent(level, 2), Is.EqualTo(odds2));
            Assert.That(RunRules.DiceOddsPercent(level, 3), Is.EqualTo(odds3));
            Assert.That(odds1 + odds2 + odds3, Is.EqualTo(RunRules.PERCENT));
        }

        [TestCase(1, 3)]
        [TestCase(2, 4)]
        [TestCase(3, 4)]
        [TestCase(4, 5)]
        [TestCase(5, 5)]
        [TestCase(6, 6)]
        [TestCase(7, 6)]
        [TestCase(8, 7)]
        [TestCase(9, 7)]
        public void TheBoardSizeComesFromTheAct(int act, int boardSize)
        {
            Assert.That(RunRules.ActBoardSize(act), Is.EqualTo(boardSize));
        }

        [Test]
        public void TheBoardHoldsThreeInActOneAtEveryPartyLevel()
        {
            var party = new PartyLevel();
            while (true)
            {
                Assert.That(party.BoardSize, Is.EqualTo(3), "level " + party.Level);
                if (party.IsMax)
                {
                    break;
                }

                party.AddXp(party.XpToNext);
            }
        }

        [Test]
        public void WiderRanksHoldsFourInActOneAtEveryPartyLevel()
        {
            var bonuses = new RunBonuses();
            LeaderBoonTestSupport.Take(bonuses, BoonKind.WiderRanks);
            var party = new PartyLevel(bonuses);
            while (true)
            {
                Assert.That(party.BoardSize, Is.EqualTo(4), "level " + party.Level);
                if (party.IsMax)
                {
                    break;
                }

                party.AddXp(party.XpToNext);
            }
        }

        [Test]
        public void EveryDiceOddsRowSumsToOneHundred()
        {
            for (int level = 1; level <= RunRules.MAX_PARTY_LEVEL; level++)
            {
                int sum = 0;
                for (int tier = 1; tier <= RunRules.TIERS; tier++)
                {
                    sum += RunRules.DiceOddsPercent(level, tier);
                }

                Assert.That(sum, Is.EqualTo(RunRules.PERCENT), "level " + level);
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
        }
    }
}
