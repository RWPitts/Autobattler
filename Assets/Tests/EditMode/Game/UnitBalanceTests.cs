using Autobattler.Run;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// The cost rule for the placeholder units, checked with the balance report's own fights: a unit's tier must show in
    /// its strength, and no unit may beat everyone.
    /// </summary>
    [Explicit("Balance passes wait for QA; run by name for a snapshot during feature development.")]
    public class UnitBalanceTests
    {
        private const string CONTENT_PATH = "Assets/Data/Run/Temp_RunContent.asset";
        private const int MIN_TEAM_SIZE = 3;
        private const int MAX_TEAM_SIZE = 6;
        private static readonly int[] COMPARED_RANKS = { 1, 4 };

        private BalanceFights fights;

        [SetUp]
        public void LoadUnits()
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContentAsset>(CONTENT_PATH);
            Assert.IsNotNull(content, "Missing " + CONTENT_PATH);
            fights = new BalanceFights(content.Units.BuildCatalog(), content.Units.DefinitionOf);
        }

        [TestCase(1)]
        [TestCase(4)]
        public void NoUnitWinsAllItsDuelsAndNoUnitLosesThemAll(int rank)
        {
            var matrix = new DuelMatrix(fights, rank);

            for (int unit = 0; unit < matrix.Entries.Count; unit++)
            {
                string name = matrix.Entries[unit].Class + " at rank " + rank;
                Assert.Less(matrix.DuelsWon(unit), matrix.OpponentCount, name + " wins every duel");
                Assert.Greater(matrix.DuelsWon(unit), 0, name + " wins no duel");
            }
        }

        [Test]
        public void TeamsOfThreeGoldUnitsBeatTeamsOfOneGoldUnitsOfTheSameSizeAndRank()
        {
            AssertTierTeamsWin(3, 1);
        }

        [Test]
        public void TeamsOfTwoGoldUnitsBeatTeamsOfOneGoldUnitsOfTheSameSizeAndRank()
        {
            AssertTierTeamsWin(2, 1);
        }

        [Test]
        public void TeamsOfThreeGoldUnitsBeatTeamsOfTwoGoldUnitsOfTheSameSizeAndRank()
        {
            AssertTierTeamsWin(3, 2);
        }

        [Test]
        public void AtEqualTierPointsATierThreeUnitAtRankOneBeatsATierOneUnitTrainedWithTwoCopiesInAtLeastAThirdOfTheMatchups()
        {
            var matchups = new TierMatchups(fights).DearRankOneVsCheapTrained();

            int won = 0;
            foreach (TierMatchup matchup in matchups)
            {
                won += matchup.Tally.IsWon ? 1 : 0;
            }

            Assert.That(matchups.Count, Is.GreaterThan(0));
            Assert.That(won * 3, Is.GreaterThanOrEqualTo(matchups.Count), "won " + won + " of " + matchups.Count);
        }

        private void AssertTierTeamsWin(int price, int againstPrice)
        {
            var costs = new TierMatchups(fights);
            foreach (int rank in COMPARED_RANKS)
            {
                for (int size = MIN_TEAM_SIZE; size <= MAX_TEAM_SIZE; size++)
                {
                    TrialTally? tally = costs.TierTeams(price, againstPrice, size, rank);

                    Assert.IsTrue(tally.HasValue, "the catalog has no tier " + price + " or " + againstPrice + " unit");
                    Assert.IsTrue(tally.Value.IsWon, "tier " + price + " team lost to tier " + againstPrice + " team: " + size + " units, rank " + rank + ", " + tally.Value);
                }
            }
        }
    }
}
