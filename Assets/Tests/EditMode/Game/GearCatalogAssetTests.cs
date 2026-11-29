using System.Collections.Generic;
using System.IO;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>Checks the GearCatalog asset: one piece per normal stat, stronger Masterwork amounts, and every name in Text.csv.</summary>
    public class GearCatalogAssetTests
    {
        private const string CATALOG_PATH = "Assets/Data/Gear/GearCatalog.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const int NORMAL_PIECE_COUNT = 9;

        private GearCatalogAsset asset;

        [SetUp]
        public void LoadCatalog()
        {
            asset = AssetDatabase.LoadAssetAtPath<GearCatalogAsset>(CATALOG_PATH);
            Assert.IsNotNull(asset, "Missing " + CATALOG_PATH);
        }

        [Test]
        public void HasTheNinePiecesWithDistinctStats()
        {
            var stats = new HashSet<GearStat>();
            foreach (GearCatalogAsset.Entry entry in asset.Entries)
            {
                Assert.IsTrue(stats.Add(entry.Stat), entry.NameKey + " repeats the stat " + entry.Stat);
            }

            Assert.AreEqual(NORMAL_PIECE_COUNT, asset.Entries.Count);
        }

        [Test]
        public void MasterworkAmountsAreHigherThanNormalOnes()
        {
            foreach (GearCatalogAsset.Entry entry in asset.Entries)
            {
                Assert.Greater(entry.Amount, 0, entry.NameKey);
                Assert.Greater(entry.MasterworkAmount, entry.Amount, entry.NameKey);
            }
        }

        [Test]
        public void ToPieceBuildsANormalOrMasterworkPieceWithItsOneBuff()
        {
            GearCatalogAsset.Entry entry = asset.Entries[0];

            GearPiece normal = asset.ToPiece(entry.NameKey, false);
            GearPiece masterwork = asset.ToPiece(entry.NameKey, true);

            Assert.AreEqual(GearKind.Normal, normal.Kind);
            Assert.AreEqual(entry.Amount, normal.Buffs[0].Amount);
            Assert.AreEqual(GearKind.Masterwork, masterwork.Kind);
            Assert.AreEqual(entry.MasterworkAmount, masterwork.Buffs[0].Amount);
            Assert.AreEqual(entry.Stat, masterwork.Buffs[0].Stat);
        }

        [Test]
        public void EveryPieceIsNamedInTextCsv()
        {
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            foreach (GearCatalogAsset.Entry entry in asset.Entries)
            {
                Assert.IsFalse(table.Get(entry.NameKey, "en").StartsWith("#"), "No text for " + entry.NameKey);
            }
        }
    }
}
