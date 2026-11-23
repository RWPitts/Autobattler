using Autobattler.Run;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// The cost rule for the placeholder units, checked with the balance report's own fights: a unit's price must show in
    /// its strength, and no unit may beat everyone.
    /// </summary>
    public class UnitBalanceTests
    {
        private const string CONTENT_PATH = "Assets/Data/Run/Temp_RunContent.asset";
        private const int MIN_TEAM_SIZE = 3;
        private const int MAX_TEAM_SIZE = 6;
        private const int MAX_COMPARED_STAR = 2;

        private BalanceFights fights;

        [SetUp]
        public void LoadUnits()
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContentAsset>(CONTENT_PATH);
            Assert.IsNotNull(content, "Missing " + CONTENT_PATH);
            fights = new BalanceFights(content.Units.BuildCatalog(), content.Units.DefinitionOf, ClassCounters.BuildTable());
        }

        [TestCase(1)]
        [TestCase(2)]
        public void NoUnitWinsAllItsDuelsAndNoUnitLosesThemAll(int star)
        {
            var matrix = new DuelMatrix(fights, star);

            for (int unit = 0; unit < matrix.Entries.Count; unit++)
            {
                string name = matrix.Entries[unit].Class + " at " + star + " star";
                Assert.Less(matrix.DuelsWon(unit), matrix.OpponentCount, name + " wins every duel");
                Assert.Greater(matrix.DuelsWon(unit), 0, name + " wins no duel");
            }
        }

        [Test]
        public void TeamsOfThreeGoldUnitsBeatTeamsOfOneGoldUnitsOfTheSameSizeAndStar()
        {
            AssertTierTeamsWin(3, 1);
        }

        [Test]
        public void TeamsOfTwoGoldUnitsBeatTeamsOfOneGoldUnitsOfTheSameSizeAndStar()
        {
            AssertTierTeamsWin(2, 1);
        }

        [Test]
        public void TeamsOfThreeGoldUnitsBeatTeamsOfTwoGoldUnitsOfTheSameSizeAndStar()
        {
            AssertTierTeamsWin(3, 2);
        }

        [Test]
        public void AtEqualGoldAThreeGoldUnitAtOneStarBeatsAOneGoldUnitAtTwoStarsInAtLeastAThirdOfTheMatchups()
        {
            var matchups = new CostMatchups(fights).DearOneStarVsCheapTwoStar();

            int won = 0;
            foreach (CostMatchup matchup in matchups)
            {
                won += matchup.Tally.IsWon ? 1 : 0;
            }

            Assert.That(matchups.Count, Is.GreaterThan(0));
            Assert.That(won * 3, Is.GreaterThanOrEqualTo(matchups.Count), "won " + won + " of " + matchups.Count);
        }

        private void AssertTierTeamsWin(int price, int againstPrice)
        {
            var costs = new CostMatchups(fights);
            for (int star = 1; star <= MAX_COMPARED_STAR; star++)
            {
                for (int size = MIN_TEAM_SIZE; size <= MAX_TEAM_SIZE; size++)
                {
                    TrialTally? tally = costs.TierTeams(price, againstPrice, size, star);

                    Assert.IsTrue(tally.HasValue, "the catalog has no " + price + " or " + againstPrice + " gold unit");
                    Assert.IsTrue(tally.Value.IsWon, price + " gold team lost to " + againstPrice + " gold team: " + size + " units, " + star + " star, " + tally.Value);
                }
            }
        }
    }
}
