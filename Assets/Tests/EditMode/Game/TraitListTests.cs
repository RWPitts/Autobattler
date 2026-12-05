using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>
    /// Checks the traits panel's rows: which breakpoints a run's classes can reach, the order of the rows, each
    /// breakpoint's state, and that copies of a unit count once.
    /// </summary>
    public class TraitListTests
    {
        private static readonly UnitClass[] allClasses = Enumerable.Range(0, RunRules.CLASS_COUNT).Select(i => (UnitClass)i).ToArray();

        [Test]
        public void ARotationWithoutTwoOfAnOriginsClassesGreysItsFullBreakpoint()
        {
            UnitDefinition templar = Unit("Templar", UnitClass.Paladin, UnitOrigin.Radiant);
            UnitDefinition acolyte = Unit("Acolyte", UnitClass.Cleric, UnitOrigin.Radiant);
            var catalog = new[] { templar, acolyte, Unit("Longbow", UnitClass.Ranger, UnitOrigin.Radiant), Unit("Keeper", UnitClass.Druid, UnitOrigin.Radiant) };
            var rotation = new[] { UnitClass.Paladin, UnitClass.Cleric, UnitClass.Rogue, UnitClass.Wizard, UnitClass.Warlock, UnitClass.Barbarian };
            var reach = new TraitReach(catalog, rotation);

            TraitRow radiant = RowOf(TraitList.Build(TeamOf(templar), reach), Trait.Of(UnitOrigin.Radiant));

            Assert.AreEqual(2, reach.MostOf(Trait.Of(UnitOrigin.Radiant)));
            CollectionAssert.AreEqual(new[] { BreakpointState.Next, BreakpointState.OutOfReach }, radiant.States);
        }

        [Test]
        public void AFullRotationCanReachEveryBreakpointOfAFullOrigin()
        {
            var catalog = new[]
            {
                Unit("Templar", UnitClass.Paladin, UnitOrigin.Radiant), Unit("Acolyte", UnitClass.Cleric, UnitOrigin.Radiant),
                Unit("Longbow", UnitClass.Ranger, UnitOrigin.Radiant), Unit("Keeper", UnitClass.Druid, UnitOrigin.Radiant),
            };

            var reach = new TraitReach(catalog, allClasses);

            Assert.AreEqual(4, reach.MostOf(Trait.Of(UnitOrigin.Radiant)));
            Assert.AreEqual(1, reach.MostOf(Trait.Of(UnitClass.Paladin)));
        }

        [Test]
        public void RowsAtABreakpointComeFirstTheHigherOneFirstThenByCount()
        {
            List<TraitRow> rows = TraitList.Build(OrderTeam(), new TraitReach(OrderCatalog(), allClasses));

            CollectionAssert.AreEqual(
                new[]
                {
                    Trait.Of(UnitClass.Paladin), Trait.Of(UnitOrigin.Frostborn), Trait.Of(UnitOrigin.Radiant),
                    Trait.Of(UnitClass.Rogue), Trait.Of(UnitClass.Druid), Trait.Of(UnitClass.Wizard),
                },
                rows.Select(row => row.Trait).ToArray());
        }

        [Test]
        public void EachBreakpointIsReachedNextLaterOrOutOfReach()
        {
            List<TraitRow> rows = TraitList.Build(OrderTeam(), new TraitReach(OrderCatalog(), allClasses));

            CollectionAssert.AreEqual(new[] { BreakpointState.Reached, BreakpointState.Reached }, RowOf(rows, Trait.Of(UnitClass.Paladin)).States);
            CollectionAssert.AreEqual(new[] { BreakpointState.Reached, BreakpointState.Next }, RowOf(rows, Trait.Of(UnitOrigin.Frostborn)).States);
            CollectionAssert.AreEqual(new[] { BreakpointState.Reached, BreakpointState.OutOfReach }, RowOf(rows, Trait.Of(UnitOrigin.Radiant)).States);
            CollectionAssert.AreEqual(new[] { BreakpointState.Next, BreakpointState.Later }, RowOf(rows, Trait.Of(UnitClass.Wizard)).States);
            Assert.AreEqual(2, RowOf(rows, Trait.Of(UnitClass.Paladin)).ReachedCount);
        }

        [Test]
        public void AnEmptyBoardGivesNoRows()
        {
            List<TraitRow> rows = TraitList.Build(new TeamSetup(new UnitPlacement[0]), new TraitReach(OrderCatalog(), allClasses));

            Assert.IsEmpty(rows);
        }

        [Test]
        public void TwoCopiesOfAUnitCountOnce()
        {
            UnitDefinition templar = Unit("Templar", UnitClass.Paladin, UnitOrigin.Radiant);

            List<TraitRow> rows = TraitList.Build(TeamOf(templar, templar), new TraitReach(new[] { templar }, allClasses));

            TraitRow paladin = RowOf(rows, Trait.Of(UnitClass.Paladin));
            Assert.AreEqual(1, paladin.Count);
            CollectionAssert.AreEqual(new[] { "Templar" }, paladin.UnitNameKeys);
        }

        [Test]
        public void MonstersAndUnitsWithoutAnOriginGetNoRowForIt()
        {
            List<TraitRow> rows = TraitList.Build(TeamOf(Unit("Wolf", UnitClass.Monster, UnitOrigin.None)), new TraitReach(OrderCatalog(), allClasses));

            Assert.IsEmpty(rows);
        }

        /// <summary>Paladin 3 (both breakpoints), Frostborn 3 and Radiant 2 (the first), Rogue, Druid and Wizard 1 (none).</summary>
        private static TeamSetup OrderTeam()
        {
            return TeamOf(
                Unit("Templar", UnitClass.Paladin, UnitOrigin.Radiant),
                Unit("Crusader", UnitClass.Paladin, UnitOrigin.Radiant),
                Unit("Shieldbearer", UnitClass.Paladin, UnitOrigin.Frostborn),
                Unit("Frostcaller", UnitClass.Wizard, UnitOrigin.Frostborn),
                Unit("Raider", UnitClass.Rogue, UnitOrigin.Frostborn),
                Unit("Bramble", UnitClass.Druid, UnitOrigin.None));
        }

        /// <summary>The order team's units plus a fourth Frostborn and two more Wizards: Frostborn can reach 4, Radiant only 2, Wizard 3.</summary>
        private static UnitDefinition[] OrderCatalog()
        {
            var units = OrderTeam().Placements.Select(placement => placement.Definition).ToList();
            units.Add(Unit("Berserker", UnitClass.Barbarian, UnitOrigin.Frostborn));
            units.Add(Unit("Pyromancer", UnitClass.Wizard, UnitOrigin.Emberborn));
            units.Add(Unit("Stormcaller", UnitClass.Wizard, UnitOrigin.Stormborn));
            return units.ToArray();
        }

        private static UnitDefinition Unit(string name, UnitClass unitClass, UnitOrigin origin)
        {
            return new UnitDefinition(name, 100, 10, classId: (int)unitClass, origin: origin);
        }

        private static TeamSetup TeamOf(params UnitDefinition[] units)
        {
            return new TeamSetup(units.Select((unit, i) => new UnitPlacement(unit, 1, new Cell(i % 3, i / 3))));
        }

        private static TraitRow RowOf(IEnumerable<TraitRow> rows, Trait trait)
        {
            TraitRow row = rows.FirstOrDefault(candidate => candidate.Trait.Equals(trait));
            Assert.IsNotNull(row, "No row for " + trait);
            return row;
        }
    }
}
