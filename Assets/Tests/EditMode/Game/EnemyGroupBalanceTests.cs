using System.Collections.Generic;
using Autobattler.Run;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// The placeholder enemy groups against the balance report's target bands: how much unit gold the cheapest board
    /// that beats a group costs, as a share of the gold a typical player has to spend on units at that floor.
    /// </summary>
    [Explicit("Balance passes wait for QA; run by name for a snapshot during feature development.")]
    public class EnemyGroupBalanceTests
    {
        private const string CONTENT_PATH = "Assets/Data/Run/Temp_RunContent.asset";

        private List<GroupBalance> results;

        [OneTimeSetUp]
        public void MeasureTheGroups()
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContentAsset>(CONTENT_PATH);
            Assert.IsNotNull(content, "Missing " + CONTENT_PATH);
            var fights = new BalanceFights(content.Units.BuildCatalog(), content.Units.DefinitionOf);
            results = new GroupBalanceChecker(fights).CheckAll(content.Groups.BuildCatalog());
        }

        [Test]
        public void EveryPlaceholderGroupIsBeatableAndSitsInItsBand()
        {
            foreach (GroupBalance result in results)
            {
                Assert.IsTrue(result.IsBeatable, result.Group.Id + ": no reference board beats it");
                Assert.IsTrue(
                    result.IsInBand,
                    result.Group.Id + ": " + result.RatioPercent + "% (" + result.Win.Gold + " of " + result.ExpectedUnitGold + " gold), band "
                        + result.Band.MinPercent + "-" + result.Band.MaxPercent + "%");
            }
        }

        [Test]
        public void EveryFormationLosesToAtLeastOneGroupOfEveryStageOnBothFloorsOfTheStage()
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContentAsset>(CONTENT_PATH);
            var fights = new BalanceFights(content.Units.BuildCatalog(), content.Units.DefinitionOf);
            List<FormationResult> formationResults = new FormationCheck(fights).CheckAll(content.Groups.BuildCatalog());

            Assert.That(formationResults.Count, Is.EqualTo(4 * 2 * 4), "4 stages, 2 floors, 4 formations");
            foreach (FormationResult result in formationResults)
            {
                Assert.IsTrue(result.Passes, result.Formation + " beats every group of the " + result.Stage + " on floor " + result.Floor + " (unit gold " + result.ExpectedUnitGold + ")");
            }
        }

        [Test]
        public void TheGoldANormalGroupAsksForRisesFromEarlyToMidToLateToTheBoss()
        {
            Assert.Less(MostGold(BalanceTier.Early), LeastGold(BalanceTier.Mid), "Early to Mid");
            Assert.Less(MostGold(BalanceTier.Mid), LeastGold(BalanceTier.Late), "Mid to Late");
            Assert.Less(MostGold(BalanceTier.Late), LeastGold(BalanceTier.Boss), "Late to Boss");
        }

        [Test]
        public void TheLateElitesAskForMoreGoldThanTheEarlyElites()
        {
            int mostEarly = 0;
            int leastLate = int.MaxValue;
            foreach (GroupBalance result in results)
            {
                if (result.Group.Kind != GroupKind.Elite)
                {
                    continue;
                }

                if (result.Group.Stage == GroupStage.Early)
                {
                    mostEarly = System.Math.Max(mostEarly, result.Win.Gold);
                }
                else
                {
                    leastLate = System.Math.Min(leastLate, result.Win.Gold);
                }
            }

            Assert.Less(mostEarly, leastLate);
        }

        private int MostGold(BalanceTier tier)
        {
            int most = 0;
            foreach (GroupBalance result in results)
            {
                if (result.Band.Tier == tier)
                {
                    most = System.Math.Max(most, result.Win.Gold);
                }
            }

            return most;
        }

        private int LeastGold(BalanceTier tier)
        {
            int least = int.MaxValue;
            foreach (GroupBalance result in results)
            {
                if (result.Band.Tier == tier)
                {
                    least = System.Math.Min(least, result.Win.Gold);
                }
            }

            return least;
        }
    }
}
