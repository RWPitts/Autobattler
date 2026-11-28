using System.Collections.Generic;
using Autobattler.Run;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// The placeholder enemy groups against the imperfect board check: random boards bought at the shop's odds must win
    /// often enough against every group, with few draws, so semi-bad choices still win most early fights.
    /// </summary>
    [Explicit("Balance passes wait for QA; run by name for a snapshot during feature development.")]
    public class RandomBoardBalanceTests
    {
        private const string CONTENT_PATH = "Assets/Data/Run/Temp_RunContent.asset";

        private List<RandomBoardResult> results;

        [OneTimeSetUp]
        public void FightTheRandomBoards()
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContentAsset>(CONTENT_PATH);
            Assert.IsNotNull(content, "Missing " + CONTENT_PATH);
            var fights = new BalanceFights(content.Units.BuildCatalog(), content.Units.DefinitionOf);
            results = new RandomBoardCheck(fights).CheckAll(content.Groups.BuildCatalog());
        }

        [Test]
        public void EveryGroupIsWonOftenEnoughByRandomBoardsOnBothFloorsWithFewDraws()
        {
            var failures = new List<string>();
            foreach (RandomBoardResult result in results)
            {
                if (!result.Passes)
                {
                    failures.Add(result.Group.Id + " floor " + result.Floor + ": won " + result.WinPercent + "% (min " + result.MinWinPercent
                        + "%), drawn " + result.DrawPercent + "% (max " + result.MaxDrawPercent + "%)");
                }
            }

            Assert.IsEmpty(failures, failures.Count + " group floor(s) fail:\n" + string.Join("\n", failures));
        }
    }
}
