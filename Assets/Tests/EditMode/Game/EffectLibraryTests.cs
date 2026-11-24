using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>Checks the effect library asset: every entry is playable, the status and event entries exist, and every unit asset names entries that exist.</summary>
    public class EffectLibraryTests
    {
        private const string LIBRARY_PATH = "Assets/Data/Effects/EffectLibrary.asset";

        private EffectLibrary library;

        [SetUp]
        public void LoadLibrary()
        {
            library = AssetDatabase.LoadAssetAtPath<EffectLibrary>(LIBRARY_PATH);
            Assert.IsNotNull(library, "Missing " + LIBRARY_PATH);
        }

        [Test]
        public void EveryEntryHasANameFramesAndPositiveSpeedAndSize()
        {
            Assert.That(library.Entries.Count, Is.GreaterThan(0));
            foreach (EffectEntry entry in library.Entries)
            {
                Assert.IsFalse(string.IsNullOrEmpty(entry.Name), "An entry has no name.");
                Assert.IsNotNull(entry.Frames, entry.Name + " has no frames.");
                Assert.That(entry.Frames.Length, Is.GreaterThan(0), entry.Name + " has no frames.");
                foreach (var frame in entry.Frames)
                {
                    Assert.IsNotNull(frame, entry.Name + " has an empty frame.");
                }

                Assert.That(entry.FramesPerSecond, Is.GreaterThan(0f), entry.Name + " has no frame rate.");
                Assert.That(entry.Size, Is.GreaterThan(0f), entry.Name + " has no size.");
                Assert.That(entry.Seconds, Is.GreaterThan(0f), entry.Name + " lasts no time.");
            }
        }

        [Test]
        public void EntryNamesAreUnique()
        {
            var seen = new HashSet<string>();
            foreach (EffectEntry entry in library.Entries)
            {
                Assert.IsTrue(seen.Add(entry.Name), "The name " + entry.Name + " is used twice.");
            }
        }

        [Test]
        public void TheStatusAndEventEntriesExist()
        {
            foreach (string name in EffectNames.Required)
            {
                Assert.IsTrue(library.Contains(name), "Missing the library entry " + name);
            }
        }

        [Test]
        public void StatusEntriesLoopAndEventEntriesPlayOnce()
        {
            Assert.IsTrue(Entry(EffectNames.STUN).Loop, "The stun effect must loop until the stun ends.");
            Assert.IsTrue(Entry(EffectNames.ROOT).Loop, "The root effect must loop until the root ends.");
            Assert.IsTrue(Entry(EffectNames.FREEZE).Loop, "The freeze effect must loop until the freeze ends.");
            Assert.IsTrue(Entry(EffectNames.HEX).Loop, "The hex effect must loop until the hex ends.");
            foreach (string name in new[] { EffectNames.DEATH, EffectNames.RANK_UP, EffectNames.TRAIN, EffectNames.HEAL, EffectNames.HEART_BUFF, EffectNames.HEARTS,
                EffectNames.RIME_BURST, EffectNames.POISON_PULSE, EffectNames.EXECUTE })
            {
                Assert.IsFalse(Entry(name).Loop, name + " must play once.");
            }
        }

        [Test]
        public void EveryUnitAssetNamesOnlyEntriesThatExist()
        {
            string[] guids = AssetDatabase.FindAssets("t:UnitAsset", new[] { "Assets/Data/Units" });
            Assert.That(guids.Length, Is.GreaterThan(0));
            foreach (string guid in guids)
            {
                var unit = AssetDatabase.LoadAssetAtPath<UnitAsset>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (string name in unit.Effects.AllNames())
                {
                    if (!string.IsNullOrEmpty(name) && name != EffectNames.NO_PROJECTILE)
                    {
                        Assert.IsTrue(library.Contains(name), unit.name + " names the unknown effect " + name);
                    }
                }
            }
        }

        [Test]
        public void ARangedUnitsProjectileLoopsWhileItFlies()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:UnitAsset", new[] { "Assets/Data/Units" }))
            {
                var unit = AssetDatabase.LoadAssetAtPath<UnitAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (unit.ToDefinition().AttackRange > 1 && !string.IsNullOrEmpty(unit.Effects.AttackEffect))
                {
                    Assert.IsTrue(Entry(unit.Effects.AttackEffect).Loop, unit.name + "'s shot must loop while it flies.");
                }
            }
        }

        [Test]
        public void AMeleeUnitsSwingStartsAtTheAttackerAndShowsWhichSideItBelongsTo()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:UnitAsset", new[] { "Assets/Data/Units" }))
            {
                var unit = AssetDatabase.LoadAssetAtPath<UnitAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (unit.ToDefinition().AttackRange > 1)
                {
                    continue;
                }

                foreach (string name in new[] { unit.Effects.AttackEffect, unit.Effects.AbilityProjectile })
                {
                    if (string.IsNullOrEmpty(name))
                    {
                        continue;
                    }

                    EffectEntry swing = Entry(name);
                    Assert.AreEqual(EffectAnchor.Source, swing.Anchor, unit.name + "'s swing " + name + " must start at the attacker, not on its victim.");
                    Assert.That(swing.Reach, Is.GreaterThan(0f), name + " must reach toward the target.");
                    Assert.AreEqual(EffectFacing.AimAtTarget, swing.Facing, name + " must turn toward the target.");
                }
            }
        }

        private EffectEntry Entry(string name)
        {
            Assert.IsTrue(library.TryGet(name, out EffectEntry entry), "Missing the library entry " + name);
            return entry;
        }
    }
}
