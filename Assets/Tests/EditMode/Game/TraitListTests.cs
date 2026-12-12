using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>
    /// Checks the traits panel's rows: which breakpoints a run's classes can reach, the order of the rows, each
    /// breakpoint's state, that copies of a unit count once and that classes get no row.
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

            TraitRow radiant = RowOf(TraitList.Build(TeamOf(templar), reach), UnitOrigin.Radiant);

            Assert.AreEqual(2, reach.MostOf(UnitOrigin.Radiant));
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

            Assert.AreEqual(4, reach.MostOf(UnitOrigin.Radiant));
        }

        [Test]
        public void RowsAtABreakpointComeFirstTheHigherOneFirstThenByCount()
        {
            List<TraitRow> rows = TraitList.Build(OrderTeam(), new TraitReach(OrderCatalog(), allClasses));

            CollectionAssert.AreEqual(
                new[] { UnitOrigin.Frostborn, UnitOrigin.Radiant, UnitOrigin.Emberborn },
                rows.Select(row => row.Origin).ToArray());
        }

        [Test]
        public void EachBreakpointIsReachedNextLaterOrOutOfReach()
        {
            List<TraitRow> rows = TraitList.Build(OrderTeam(), new TraitReach(OrderCatalog(), allClasses));

            CollectionAssert.AreEqual(new[] { BreakpointState.Reached, BreakpointState.Next }, RowOf(rows, UnitOrigin.Frostborn).States);
            CollectionAssert.AreEqual(new[] { BreakpointState.Reached, BreakpointState.OutOfReach }, RowOf(rows, UnitOrigin.Radiant).States);
            CollectionAssert.AreEqual(new[] { BreakpointState.Next, BreakpointState.Later }, RowOf(rows, UnitOrigin.Emberborn).States);
            Assert.AreEqual(1, RowOf(rows, UnitOrigin.Frostborn).ReachedCount);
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

            TraitRow radiant = RowOf(rows, UnitOrigin.Radiant);
            Assert.AreEqual(1, radiant.Count);
            CollectionAssert.AreEqual(new[] { "Templar" }, radiant.UnitNameKeys);
        }

        [Test]
        public void MonstersAndUnitsWithoutAnOriginGetNoRowForIt()
        {
            List<TraitRow> rows = TraitList.Build(TeamOf(Unit("Wolf", UnitClass.Monster, UnitOrigin.None)), new TraitReach(OrderCatalog(), allClasses));

            Assert.IsEmpty(rows);
        }

        [Test]
        public void ClassesGetNoRow()
        {
            // Three Paladins without an origin and the order team's classes: the strip lists origins only.
            TeamSetup paladins = TeamOf(Unit("Templar", UnitClass.Paladin, UnitOrigin.None), Unit("Crusader", UnitClass.Paladin, UnitOrigin.None),
                Unit("Shieldbearer", UnitClass.Paladin, UnitOrigin.None));

            Assert.IsEmpty(TraitList.Build(paladins, new TraitReach(OrderCatalog(), allClasses)));
            Assert.That(TraitList.Build(OrderTeam(), new TraitReach(OrderCatalog(), allClasses)).Select(row => row.Origin), Has.None.EqualTo(UnitOrigin.None));
            Assert.That(TraitList.AllOrigins, Has.None.EqualTo(UnitOrigin.None));
        }

        /// <summary>Frostborn 3 and Radiant 2 (the first breakpoint), Emberborn 1 (none), and a Druid without an origin.</summary>
        private static TeamSetup OrderTeam()
        {
            return TeamOf(
                Unit("Templar", UnitClass.Paladin, UnitOrigin.Radiant),
                Unit("Crusader", UnitClass.Paladin, UnitOrigin.Radiant),
                Unit("Shieldbearer", UnitClass.Paladin, UnitOrigin.Frostborn),
                Unit("Frostcaller", UnitClass.Wizard, UnitOrigin.Frostborn),
                Unit("Raider", UnitClass.Rogue, UnitOrigin.Frostborn),
                Unit("Pyromancer", UnitClass.Wizard, UnitOrigin.Emberborn),
                Unit("Bramble", UnitClass.Druid, UnitOrigin.None));
        }

        /// <summary>The order team's units plus a fourth Frostborn and three more Emberborn: Frostborn and Emberborn can reach 4, Radiant only 2.</summary>
        private static UnitDefinition[] OrderCatalog()
        {
            var units = OrderTeam().Placements.Select(placement => placement.Definition).ToList();
            units.Add(Unit("Berserker", UnitClass.Barbarian, UnitOrigin.Frostborn));
            units.Add(Unit("Ember1", UnitClass.Wizard, UnitOrigin.Emberborn));
            units.Add(Unit("Ember2", UnitClass.Wizard, UnitOrigin.Emberborn));
            units.Add(Unit("Ember3", UnitClass.Wizard, UnitOrigin.Emberborn));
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

        private static TraitRow RowOf(IEnumerable<TraitRow> rows, UnitOrigin origin)
        {
            TraitRow row = rows.FirstOrDefault(candidate => candidate.Origin == origin);
            Assert.IsNotNull(row, "No row for " + origin);
            return row;
        }
    }
}
