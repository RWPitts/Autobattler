using System;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class CatalogTests
    {
        [TestCase(0)]
        [TestCase(RunRules.ACT_COUNT + 1)]
        [TestCase(-1)]
        public void TheFirstActMustBeAnActOfTheRun(int firstAct)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CatalogEntry("a", firstAct, UnitClass.Rogue));
        }

        [TestCase("")]
        [TestCase(null)]
        public void EntryNeedsAnId(string id)
        {
            Assert.Throws<ArgumentException>(() => new CatalogEntry(id, 1, UnitClass.Rogue));
        }

        [Test]
        public void CatalogKeepsTheEntryOrder()
        {
            var first = new CatalogEntry("first", 2, UnitClass.Wizard);
            var second = new CatalogEntry("second", 1, UnitClass.Cleric);

            var catalog = new UnitCatalog(new[] { first, second });

            Assert.That(catalog.Entries, Is.EqualTo(new[] { first, second }));
        }

        [Test]
        public void CatalogRefusesTwoEntriesWithTheSameId()
        {
            var entries = new[] { new CatalogEntry("a", 1, UnitClass.Rogue), new CatalogEntry("a", 2, UnitClass.Druid) };

            Assert.Throws<ArgumentException>(() => new UnitCatalog(entries));
        }

        [Test]
        public void CatalogRefusesAMissingEntry()
        {
            Assert.Throws<ArgumentException>(() => new UnitCatalog(new CatalogEntry[] { null }));
        }

        [Test]
        public void ThereAreEightShopClassesNumberedFromZeroAndMonsterAfterThem()
        {
            Assert.That(Enum.GetValues(typeof(UnitClass)).Length, Is.EqualTo(RunRules.CLASS_COUNT + 1));
            Assert.That((int)UnitClass.Paladin, Is.EqualTo(0));
            Assert.That((int)UnitClass.Barbarian, Is.EqualTo(RunRules.CLASS_COUNT - 1));
            Assert.That((int)UnitClass.Monster, Is.EqualTo(RunRules.CLASS_COUNT));
        }
    }
}
