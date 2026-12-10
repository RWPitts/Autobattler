using System.Collections.Generic;
using System.IO;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// Checks the gear's words and pictures for the prep screen: every piece the run hands out (9 normal, 9 Masterwork,
    /// 13 ability) and every combined piece (45) has a name and a line per thing it does in Text.csv, the no-effect lines
    /// exist, and every stat or ability piece has a picture.
    /// </summary>
    public class GearTextTests
    {
        private const string CATALOG_PATH = "Assets/Data/Gear/GearCatalog.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const int RUN_PIECE_COUNT = 9 + 9 + 13;
        private const int COMBINED_COUNT = 45;

        private GearCatalogAsset asset;
        private GameTextTable table;

        [SetUp]
        public void Load()
        {
            asset = AssetDatabase.LoadAssetAtPath<GearCatalogAsset>(CATALOG_PATH);
            Assert.IsNotNull(asset, "Missing " + CATALOG_PATH);
            table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
        }

        [Test]
        public void EveryPieceHasANameAndTextForEachOfItsLines()
        {
            GearCatalog catalog = BuildCatalog();
            Assert.AreEqual(RUN_PIECE_COUNT, catalog.Entries.Count);
            Assert.AreEqual(COMBINED_COUNT, catalog.CombinedEntries.Count);

            var all = new List<GearCatalogEntry>(catalog.Entries);
            all.AddRange(catalog.CombinedEntries);
            foreach (GearCatalogEntry entry in all)
            {
                AssertHasText(entry.Id);
                foreach (string key in LineKeys(entry.Piece))
                {
                    AssertHasText(key);
                }
            }
        }

        [Test]
        public void ACombinedPieceHasOneLinePerBuffAndAnAbilityPieceOne()
        {
            GearCatalog catalog = BuildCatalog();

            Assert.AreEqual(2, GearText.Lines(catalog.CombinedEntries[0].Piece).Count);
            Assert.AreEqual(1, GearText.Lines(catalog.OfKind(GearKind.Ability)[0].Piece).Count);
        }

        [Test]
        public void TheNoEffectAndTagTextsExist()
        {
            foreach (string key in new[] { "gear.no_effect.passive", "gear.no_effect.no_amount", "gear.tag.masterwork", "gear.tag.ability", "gear.tag.combined", "gear.tag.once_a_fight" })
            {
                AssertHasText(key);
            }
        }

        [Test]
        public void AMoveFiresLineOnAWearerWhoseMoveActsOnceAFightCarriesTheTag()
        {
            GearPiece sigil = asset.ToPiece("gear.wardens_sigil.name", false);
            var rager = new UnitDefinition("Rager", 500, 50, passive: UnitPassive.Rage);
            var thorny = new UnitDefinition("Thorny", 500, 50, passive: UnitPassive.Thorns, passiveAmount: 5);

            Assert.That(GearText.Lines(sigil, rager)[0].IsOnceAFight, Is.True);
            Assert.That(GearText.Lines(sigil, thorny)[0].IsOnceAFight, Is.False);
            Assert.That(GearText.Lines(sigil)[0].IsOnceAFight, Is.False, "no wearer");
        }

        [Test]
        public void AnAbilityPiecesLineKeyIsItsNameKeyWithDesc()
        {
            Assert.AreEqual("gear.bloodhorn.desc", GearText.DescriptionKey("gear.bloodhorn.name"));
        }

        [Test]
        public void EveryStatAndAbilityPieceHasAPicture()
        {
            foreach (GearCatalogAsset.Entry entry in asset.Entries)
            {
                Assert.IsNotNull(entry.Picture, "No picture for " + entry.NameKey);
                Assert.AreSame(entry.Picture, asset.PictureOf(entry.NameKey));
            }

            foreach (GearCatalogAsset.AbilityEntry entry in asset.AbilityPieces)
            {
                Assert.IsNotNull(entry.Picture, "No picture for " + entry.NameKey);
            }
        }

        private GearCatalog BuildCatalog()
        {
            var pieces = new List<GearPiece>();
            foreach (GearCatalogAsset.Entry entry in asset.Entries)
            {
                pieces.Add(asset.ToPiece(entry.NameKey, false));
                pieces.Add(asset.ToPiece(entry.NameKey, true));
            }

            foreach (GearCatalogAsset.AbilityEntry entry in asset.AbilityPieces)
            {
                pieces.Add(asset.ToPiece(entry.NameKey, false));
            }

            return new GearCatalog(pieces);
        }

        private static IEnumerable<string> LineKeys(GearPiece piece)
        {
            if (piece.Ability != null)
            {
                yield return GearText.DescriptionKey(piece.Id);
                yield break;
            }

            foreach (GearBuff buff in piece.Buffs)
            {
                yield return GearText.StatKey(buff.Stat);
            }
        }

        private void AssertHasText(string key)
        {
            Assert.IsFalse(table.Get(key, "en").StartsWith("#"), "No text for " + key);
        }
    }
}
