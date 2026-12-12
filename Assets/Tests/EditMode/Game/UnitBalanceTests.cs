using Autobattler.Run;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// The placeholder units, checked with the balance report's own fights: no unit may beat everyone, and none loses to everyone.
    /// </summary>
    [Explicit("Balance passes wait for QA; run by name for a snapshot during feature development.")]
    public class UnitBalanceTests
    {
        private const string CONTENT_PATH = "Assets/Data/Run/Temp_RunContent.asset";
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

    }
}
