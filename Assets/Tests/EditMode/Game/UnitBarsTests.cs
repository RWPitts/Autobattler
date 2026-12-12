using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>Checks the level badge of a unit's bars: its dark outline keeps the same width around a round badge and a wider two-digit one.</summary>
    public class UnitBarsTests
    {
        private const string UNIT_PREFAB_PATH = "Assets/Prefabs/Battle/UnitView.prefab";

        private GameObject unit;

        [SetUp]
        public void MakeUnit()
        {
            unit = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(UNIT_PREFAB_PATH));
        }

        [TearDown]
        public void DropUnit()
        {
            Object.DestroyImmediate(unit);
        }

        [TestCase(3)]
        [TestCase(12)]
        public void TheBadgeHasAnEvenOutlineBelowIt(int level)
        {
            var bars = unit.GetComponentInChildren<UnitBars>(true);
            bars.Initialize(level, 500, 100);

            var badge = bars.transform.Find("RankBack").GetComponent<SpriteRenderer>();
            var outline = badge.transform.Find("RankOutline").GetComponent<SpriteRenderer>();
            Vector3 growth = outline.bounds.size - badge.bounds.size;
            Assert.Greater(growth.x, 0.01f, "the outline shows around the badge");
            Assert.AreEqual(growth.x, growth.y, 0.001f, "the outline is as wide at the sides as at the top");
            Assert.Less(outline.sortingOrder, badge.sortingOrder, "the outline lies under the badge");
        }
    }
}
