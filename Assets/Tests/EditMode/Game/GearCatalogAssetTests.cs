using System.Collections.Generic;
using System.IO;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// Checks the GearCatalog asset: one stat piece per stat, stronger Masterwork amounts, the 7 ability pieces with their
    /// triggers and effects, and every name in Text.csv.
    /// </summary>
    public class GearCatalogAssetTests
    {
        private const string CATALOG_PATH = "Assets/Data/Gear/GearCatalog.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const int NORMAL_PIECE_COUNT = 9;

        private static readonly Dictionary<string, (GearTrigger Trigger, GearEffect Effect)> ABILITY_PIECES = new Dictionary<string, (GearTrigger, GearEffect)>
        {
            { "gear.hexbound_tome.name", (GearTrigger.MoveFires, GearEffect.DrainTargetMana) },
            { "gear.wardens_sigil.name", (GearTrigger.MoveFires, GearEffect.ShieldSelf) },
            { "gear.kinship_band.name", (GearTrigger.MoveFires, GearEffect.NearestAllyGainsMana) },
            { "gear.sundering_spike.name", (GearTrigger.MoveFires, GearEffect.HexTarget) },
            { "gear.bloodhorn.name", (GearTrigger.LandsKill, GearEffect.GainHalfMana) },
            { "gear.gravewardens_lantern.name", (GearTrigger.AdjacentAllyFalls, GearEffect.ShieldAndManaSelf) },
            { "gear.mirror_of_last_light.name", (GearTrigger.FirstBelowHalfHp, GearEffect.FillMana) },
        };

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
        public void HasTheSevenAbilityPiecesWithTheirTriggersAndEffects()
        {
            Assert.AreEqual(ABILITY_PIECES.Count, asset.AbilityPieces.Count);
            foreach (GearCatalogAsset.AbilityEntry entry in asset.AbilityPieces)
            {
                Assert.IsTrue(ABILITY_PIECES.TryGetValue(entry.NameKey, out var expected), "Unexpected ability piece " + entry.NameKey);
                Assert.AreEqual(expected.Trigger, entry.Trigger, entry.NameKey);
                Assert.AreEqual(expected.Effect, entry.Effect, entry.NameKey);
            }
        }

        [Test]
        public void ToPieceBuildsAnAbilityPieceWithNoBuffsAndNoMasterwork()
        {
            GearPiece normal = asset.ToPiece("gear.gravewardens_lantern.name", false);
            GearPiece masterwork = asset.ToPiece("gear.gravewardens_lantern.name", true);

            foreach (GearPiece piece in new[] { normal, masterwork })
            {
                Assert.AreEqual(GearKind.Ability, piece.Kind);
                Assert.IsEmpty(piece.Buffs);
                Assert.AreEqual(GearTrigger.AdjacentAllyFalls, piece.Ability.Trigger);
                Assert.AreEqual(GearEffect.ShieldAndManaSelf, piece.Ability.Effect);
                Assert.AreEqual(80, piece.Ability.Amount);
                Assert.AreEqual(30, piece.Ability.Mana);
            }
        }

        [Test]
        public void EveryPieceIsNamedInTextCsv()
        {
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            foreach (GearCatalogAsset.Entry entry in asset.Entries)
            {
                Assert.IsFalse(table.Get(entry.NameKey, "en").StartsWith("#"), "No text for " + entry.NameKey);
            }

            foreach (GearCatalogAsset.AbilityEntry entry in asset.AbilityPieces)
            {
                Assert.IsFalse(table.Get(entry.NameKey, "en").StartsWith("#"), "No text for " + entry.NameKey);
            }
        }
    }
}
