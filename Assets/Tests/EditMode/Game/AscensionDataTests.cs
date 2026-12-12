using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>Which classes' rules Ascension offers each unit of the real catalog (<see cref="ClassRuleFit"/>).</summary>
    public class AscensionDataTests
    {
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";

        /// <summary>Every unit and the classes it may ascend into, in class order.</summary>
        private static readonly (string Unit, string Classes)[] OFFERS =
        {
            ("crusader", "Rogue Druid Wizard Barbarian"),
            ("shieldbearer", "Rogue Druid Barbarian"),
            ("templar", "Rogue Druid Wizard Barbarian"),
            ("nightblade", "Paladin Druid Wizard Warlock Barbarian"),
            ("backstabber", "Paladin Druid Barbarian"),
            ("cutpurse", "Paladin Druid Barbarian"),
            ("rootcaller", "Paladin Rogue Wizard Ranger Warlock Barbarian"),
            ("bramblekin", "Paladin Rogue Barbarian"),
            ("grove_keeper", "Paladin Rogue Wizard Ranger Barbarian"),
            ("pyromancer", "Paladin Rogue Druid Ranger Barbarian"),
            ("frostcaller", "Paladin Rogue Druid Ranger Barbarian"),
            ("stormcaller", "Paladin Rogue Druid Ranger Warlock Barbarian"),
            ("priest", "Paladin Rogue Druid Wizard Ranger Barbarian"),
            ("acolyte", "Paladin Rogue Druid Wizard Ranger Barbarian"),
            ("high_priest", "Paladin Rogue Druid Ranger Barbarian"),
            ("trapper", "Paladin Rogue Druid Wizard Warlock Barbarian"),
            ("longbow", "Paladin Rogue Druid Wizard Warlock Barbarian"),
            ("sharpshooter", "Paladin Rogue Druid Barbarian"),
            ("cultist", "Paladin Rogue Druid Wizard Ranger Barbarian"),
            ("hexer", "Paladin Rogue Druid Wizard Ranger Barbarian"),
            ("plaguebringer", "Paladin Rogue Druid Wizard Ranger Barbarian"),
            ("marauder", "Paladin Rogue Druid Wizard"),
            ("berserker", "Paladin Rogue Druid"),
            ("raider", "Paladin Rogue Druid"),
        };

        private UnitCatalogAsset catalog;
        private IReadOnlyList<CatalogEntry> entries;

        [OneTimeSetUp]
        public void LoadCatalog()
        {
            catalog = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH);
            entries = catalog.BuildCatalog().Entries;
        }

        [Test]
        public void EveryUnitOffersTheRulesThatWorkOnIt()
        {
            Dictionary<string, string> offers = entries.ToDictionary(entry => entry.Id, entry => string.Join(" ", entry.Options.Ascensions));

            Assert.That(offers, Is.EquivalentTo(OFFERS.ToDictionary(offer => "unit." + offer.Unit + ".name", offer => offer.Classes)));
        }

        [Test]
        public void ARuleIsOfferedOnlyIfItWorksInEveryFormOfTheMove()
        {
            var forms = new[]
            {
                MoveForm.Base, new MoveForm(PickOption.First), new MoveForm(PickOption.First, PickOption.First), new MoveForm(PickOption.First, PickOption.Second),
                new MoveForm(PickOption.Second), new MoveForm(PickOption.Second, PickOption.First), new MoveForm(PickOption.Second, PickOption.Second),
            };
            foreach (CatalogEntry entry in entries)
            {
                List<UnitDefinition> promoted = forms.Select(form => catalog.Get(entry.Id).ToDefinition(form)).ToList();
                List<UnitClass> works = Enumerable.Range(0, RunRules.CLASS_COUNT).Select(i => (UnitClass)i)
                    .Where(c => c != entry.Class && promoted.All(definition => ClassRuleFit.Works(definition, (int)c))).ToList();

                Assert.That(entry.Options.Ascensions, Is.EqualTo(works), entry.Id);
            }
        }

        [TestCase("crusader")]
        [TestCase("pyromancer")]
        [TestCase("marauder")]
        public void AUnitWithABranchCastOnItselfNeverGetsTheWarlockRule(string unit)
        {
            CatalogEntry entry = entries.Single(e => e.Id == "unit." + unit + ".name");

            Assert.That(ClassRuleFit.Works(catalog.Get(entry.Id).ToDefinition(), ClassIds.WARLOCK), "its base move is cast on an enemy");
            Assert.That(entry.CanAscendTo(UnitClass.Warlock), Is.False);
        }

        [Test]
        public void EveryRunWithAUnitsClassHasARuleToOfferIt()
        {
            List<UnitClass[]> rotations = Enumerable.Range(0, 1 << RunRules.CLASS_COUNT)
                .Select(bits => Enumerable.Range(0, RunRules.CLASS_COUNT).Where(i => (bits & (1 << i)) != 0).Select(i => (UnitClass)i).ToArray())
                .Where(classes => classes.Length == RunRules.ROTATION_CLASS_COUNT).ToList();

            foreach (CatalogEntry entry in entries)
            {
                foreach (UnitClass[] rotation in rotations.Where(classes => classes.Contains(entry.Class)))
                {
                    Assert.That(rotation.Any(entry.CanAscendTo), entry.Id + " in " + string.Join(" ", rotation));
                }
            }
        }
    }
}
