using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Counting traits: each different placed unit counts once toward its origin and its class.</summary>
    public class TraitCountTests
    {
        private const int CLASS_ID = 3;

        [Test]
        public void TwoCopiesOfAUnitCountOnce()
        {
            UnitDefinition sun = Unit("Sun", UnitOrigin.Radiant);
            TraitCounts traits = TraitCounts.For(TeamOf(Place(sun, 0, 0), Place(sun, 1, 0)));

            Assert.That(traits.OriginCount(UnitOrigin.Radiant), Is.EqualTo(1));
            Assert.That(traits.HasOrigin(UnitOrigin.Radiant, TraitRules.ORIGIN_SMALL), Is.False);
        }

        [Test]
        public void DifferentUnitsOfAnOriginEachCount()
        {
            TraitCounts traits = TraitCounts.For(TeamOf(Place(Unit("Sun", UnitOrigin.Radiant), 0, 0), Place(Unit("Dawn", UnitOrigin.Radiant), 1, 0),
                Place(Unit("Ice", UnitOrigin.Frostborn), 2, 0)));

            Assert.That(traits.OriginCount(UnitOrigin.Radiant), Is.EqualTo(2));
            Assert.That(traits.OriginCount(UnitOrigin.Frostborn), Is.EqualTo(1));
            Assert.That(traits.HasOrigin(UnitOrigin.Radiant, TraitRules.ORIGIN_SMALL), Is.True);
            Assert.That(traits.HasOrigin(UnitOrigin.Radiant, TraitRules.ORIGIN_FULL), Is.False);
        }

        [Test]
        public void ClassesCountEachDifferentUnitOnce()
        {
            var knight = new UnitDefinition("Knight", 100, 1, classId: CLASS_ID);
            var squire = new UnitDefinition("Squire", 100, 1, classId: CLASS_ID);
            TraitCounts traits = TraitCounts.For(TeamOf(Place(knight, 0, 0), Place(knight, 1, 0), Place(squire, 2, 0)));

            Assert.That(traits.ClassCount(CLASS_ID), Is.EqualTo(2));
        }

        [Test]
        public void AUnitWithoutAClassOrOriginCountsForNothing()
        {
            var plain = new UnitDefinition("Plain", 100, 1);
            TraitCounts traits = TraitCounts.For(TeamOf(Place(plain, 0, 0)));

            Assert.That(plain.ClassId, Is.EqualTo(UnitDefinition.NO_CLASS));
            Assert.That(plain.Origin, Is.EqualTo(UnitOrigin.None));
            Assert.That(traits.ClassCount(UnitDefinition.NO_CLASS), Is.Zero);
            Assert.That(Enumerable.Range(0, SimulationRules.MAX_CLASSES).Sum(traits.ClassCount), Is.Zero);
            Assert.That(traits.OriginCount(UnitOrigin.None), Is.Zero);
            Assert.That(traits.HasOrigin(UnitOrigin.None, 1), Is.False);
        }

        [Test]
        public void EachTeamCountsItsOwnUnits()
        {
            TeamSetup teamA = TeamOf(Place(Unit("Sun", UnitOrigin.Radiant), 0, 0));
            TeamSetup teamB = TeamOf(Place(Unit("Dawn", UnitOrigin.Radiant), 0, 5));
            var state = new BattleState(1, teamA, teamB);

            Assert.That(state.TraitsOf(Team.TeamA).OriginCount(UnitOrigin.Radiant), Is.EqualTo(1));
            Assert.That(state.TraitsOf(Team.TeamB).OriginCount(UnitOrigin.Radiant), Is.EqualTo(1));
            Assert.That(state.HasOriginTrait(state.Units[0], UnitOrigin.Radiant, TraitRules.ORIGIN_SMALL), Is.False);
        }

        [Test]
        public void AGrownUnitNeverCounts()
        {
            // A Radiant keeper at half HP grows a Radiant treant in front of it. Were the treant counted, Radiant (2) would heal the keeper.
            UnitDefinition treant = Unit("Sapling", UnitOrigin.Radiant);
            var keeper = new UnitDefinition("Keeper", TestUnits.BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: 10,
                ability: RosterUnits.SummonTreant(treant), origin: UnitOrigin.Radiant);
            BattleResult result = Fight(TeamOf(Place(keeper, 3, 0).StartingAtHalfHp()), TeamOf(Place(Unit("Target", UnitOrigin.None), 3, 5)));

            BattleEvent grown = EventsOf(result, BattleEventType.Summoned).First();
            Assert.That(grown.Tick, Is.LessThan(TraitRules.RADIANT_PULSE_TICKS * 2));
            Assert.That(BattleGrid.Distance(grown.To, new Cell(3, 0)), Is.EqualTo(1));
            Assert.That(EventsOf(result, BattleEventType.Healed, 0), Is.Empty);
        }
    }
}
