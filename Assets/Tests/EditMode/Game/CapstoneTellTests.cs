using System;
using System.IO;
using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>Checks the capstone tells of playback: the callout throttle, which capstones are frequent, their names, the library effect and the showcase fight.</summary>
    public class CapstoneTellTests
    {
        private const string CAPSTONES_PATH = "Assets/Data/Practice/CapstoneCatalog.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const string LIBRARY_PATH = "Assets/Data/Effects/EffectLibrary.asset";
        private const string SHOWCASE_PATH = "Assets/Data/Battles/Temp_CapstoneShowcase.asset";

        private static ClassCapstone[] AllCapstones => ((ClassCapstone[])Enum.GetValues(typeof(ClassCapstone))).Where(c => c != ClassCapstone.None).ToArray();

        [Test]
        public void TheThrottleLetsTheFirstCalloutThrough()
        {
            var throttle = new CapstoneTellThrottle(4f);
            Assert.IsTrue(throttle.ShouldCallOut(0, ClassCapstone.Rampage, 1f));
        }

        [Test]
        public void TheThrottleHoldsBackACalloutWithinItsWindowAndLetsOneThroughAfter()
        {
            var throttle = new CapstoneTellThrottle(4f);
            throttle.ShouldCallOut(0, ClassCapstone.Rampage, 1f);
            Assert.IsFalse(throttle.ShouldCallOut(0, ClassCapstone.Rampage, 2f));
            Assert.IsFalse(throttle.ShouldCallOut(0, ClassCapstone.Rampage, 4.5f));
            Assert.IsTrue(throttle.ShouldCallOut(0, ClassCapstone.Rampage, 5.5f));
            Assert.IsFalse(throttle.ShouldCallOut(0, ClassCapstone.Rampage, 7f), "The window counts again from the callout that got through.");
        }

        [Test]
        public void TheThrottleCountsEachUnitOnItsOwn()
        {
            var throttle = new CapstoneTellThrottle(4f);
            throttle.ShouldCallOut(0, ClassCapstone.Rampage, 1f);
            Assert.IsTrue(throttle.ShouldCallOut(1, ClassCapstone.Rampage, 1.5f));
            Assert.IsFalse(throttle.ShouldCallOut(0, ClassCapstone.Rampage, 1.5f));
        }

        [Test]
        public void TheThrottleCountsEachCapstoneOfAUnitOnItsOwn()
        {
            var throttle = new CapstoneTellThrottle(4f);
            throttle.ShouldCallOut(0, ClassCapstone.Rampage, 1f);
            Assert.IsTrue(throttle.ShouldCallOut(0, ClassCapstone.Bloodlust, 1.5f), "A Legend unit's other capstone isn't silenced.");
            Assert.IsFalse(throttle.ShouldCallOut(0, ClassCapstone.Bloodlust, 2f));
            Assert.IsFalse(throttle.ShouldCallOut(0, ClassCapstone.Rampage, 2f));
        }

        [Test]
        public void ResetForgetsEveryCallout()
        {
            var throttle = new CapstoneTellThrottle(4f);
            throttle.ShouldCallOut(0, ClassCapstone.Rampage, 1f);
            throttle.Reset();
            Assert.IsTrue(throttle.ShouldCallOut(0, ClassCapstone.Rampage, 1.5f));
        }

        [Test]
        public void SixOfTheSixteenCapstonesAreFrequent()
        {
            Assert.That(AllCapstones.Length, Is.EqualTo(16));
            ClassCapstone[] frequent = AllCapstones.Where(CapstoneTells.IsFrequent).ToArray();
            Assert.That(frequent, Is.EquivalentTo(new[]
            {
                ClassCapstone.EagleEye, ClassCapstone.Bloodlust, ClassCapstone.Rampage, ClassCapstone.CurseLink, ClassCapstone.AssassinsEdge, ClassCapstone.HallowedGround
            }));
        }

        [Test]
        public void EveryCapstoneHasANameThatTheTextFileHolds()
        {
            var capstones = AssetDatabase.LoadAssetAtPath<CapstoneCatalogAsset>(CAPSTONES_PATH);
            Assert.IsNotNull(capstones, "Missing " + CAPSTONES_PATH);
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            foreach (ClassCapstone capstone in AllCapstones)
            {
                string key = capstones.NameKeyOf(capstone);
                Assert.IsNotNull(key, capstone + " has no name key.");
                Assert.That(table.Get(key, GameTextTable.FALLBACK_LANGUAGE), Does.Not.StartWith("#"), key);
            }
        }

        [Test]
        public void TheCapstoneEffectIsInTheLibraryAndPlaysOnce()
        {
            var library = AssetDatabase.LoadAssetAtPath<EffectLibrary>(LIBRARY_PATH);
            Assert.IsNotNull(library, "Missing " + LIBRARY_PATH);
            EffectEntry entry = library.Entries.FirstOrDefault(e => e.Name == EffectNames.CAPSTONE);
            Assert.IsNotNull(entry, "Missing the library entry " + EffectNames.CAPSTONE);
            Assert.IsFalse(entry.Loop, "The capstone effect must play once.");
        }

        [Test]
        public void TheShowcaseFieldsTwoTeamsOfEightWithAllSixteenCapstones()
        {
            var showcase = AssetDatabase.LoadAssetAtPath<BattleSetup>(SHOWCASE_PATH);
            Assert.IsNotNull(showcase, "Missing " + SHOWCASE_PATH);
            Assert.That(showcase.TeamA.Placements.Count, Is.EqualTo(8));
            Assert.That(showcase.TeamB.Placements.Count, Is.EqualTo(8));

            ClassCapstone[] picked = showcase.TeamA.Placements.Concat(showcase.TeamB.Placements).Select(p => p.Capstone).ToArray();
            Assert.That(picked, Is.EquivalentTo(AllCapstones));
        }
    }
}
