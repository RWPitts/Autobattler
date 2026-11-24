using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ProtectionUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Death Ward: once per fight per High Priest, the first ally on its team (itself included) that would fall lives at 1 HP
    /// and is healed. A unit saved this way did not fall: no Died event, so no wound and no death.
    /// </summary>
    public class DeathWardTests
    {
        private const int FRAGILE_HP = 100;
        private const int HIT = 60;

        private static UnitDefinition Fragile()
        {
            return new UnitDefinition("Fragile", FRAGILE_HP, 1, attackRange: 6, critEvery: 0);
        }

        /// <summary>The fragile unit stands in front and takes the enemy's 60 damage hits at ticks 10, 30, 50: 40 HP left, then a fatal blow, then another.</summary>
        private static BattleResult FragileWithAPriest(int priestRank = 1)
        {
            TeamSetup teamA = TeamOf(Place(Fragile(), 3, 2), Place(Ward(), 3, 0, priestRank));
            return Fight(teamA, TeamOf(Place(Hitter(HIT), 3, 3)));
        }

        [Test]
        public void TheFirstFatalBlowLeavesTheUnitAtOneHpAndHealsIt()
        {
            BattleResult result = FragileWithAPriest();

            BattleEvent saved = EventsOf(result, BattleEventType.Saved).First();
            BattleEvent fatalHit = EventsOf(result, BattleEventType.Damaged, 0).First(e => e.Tick == saved.Tick);

            Assert.That(saved.Tick, Is.EqualTo(30));
            Assert.That(saved.UnitId, Is.EqualTo(0));
            Assert.That(saved.OtherUnitId, Is.EqualTo(1), "the priest's ward");
            Assert.That(saved.Amount, Is.EqualTo(WARD_HEAL));
            Assert.That(fatalHit.Amount, Is.EqualTo(FRAGILE_HP - HIT - 1), "the blow takes it down to 1 HP and no further");
            Assert.That(EventsOf(result, BattleEventType.Died, 0).First().Tick, Is.GreaterThan(saved.Tick), "it is not dead yet, and does not die this tick");
        }

        [Test]
        public void TheWardWorksOnceAndTheNextFatalBlowKills()
        {
            BattleResult result = FragileWithAPriest();

            Assert.That(EventsOf(result, BattleEventType.Saved).Count, Is.EqualTo(1));
            Assert.That(EventsOf(result, BattleEventType.Died, 0).First().Tick, Is.EqualTo(50), "1 HP and a 50 HP heal, then the next 60 damage hit");
        }

        [Test]
        public void ThePriestCanSaveItself()
        {
            TeamSetup teamA = TeamOf(Place(Ward(FRAGILE_HP), 3, 2));
            BattleResult result = Fight(teamA, TeamOf(Place(Hitter(HIT), 3, 3)));

            BattleEvent saved = EventsOf(result, BattleEventType.Saved).First();

            Assert.That(saved.UnitId, Is.EqualTo(0));
            Assert.That(saved.OtherUnitId, Is.EqualTo(0));
        }

        [Test]
        public void TheHealScalesWithTheRankOfTheHighPriest()
        {
            BattleResult result = FragileWithAPriest(priestRank: 3);

            Assert.That(EventsOf(result, BattleEventType.Saved).First().Amount, Is.EqualTo(SimulationRules.ScaleByRank(WARD_HEAL, 3)));
        }

        [Test]
        public void OnlyTheFirstAllyToFallInATickIsSaved()
        {
            // One blast takes both fragile units down at once: the first in unit order is saved, the second falls.
            TeamSetup teamA = TeamOf(Place(Fragile(), 3, 2), Place(Fragile(), 4, 2), Place(Ward(), 0, 0));
            BattleResult result = Fight(teamA, TeamOf(Place(Blaster(200), 3, 4)));

            int tick = EventsOf(result, BattleEventType.Cast).First().Tick;

            Assert.That(EventsOf(result, BattleEventType.Saved).Select(e => e.UnitId), Is.EqualTo(new[] { 0 }));
            Assert.That(EventsOf(result, BattleEventType.Died, 1).First().Tick, Is.EqualTo(tick));
            Assert.That(EventsOf(result, BattleEventType.Died, 0).First().Tick, Is.GreaterThan(tick));
        }

        [Test]
        public void ADeathWardOnTheOtherTeamSavesNoOne()
        {
            TeamSetup teamA = TeamOf(Place(Fragile(), 3, 2));
            BattleResult result = Fight(teamA, TeamOf(Place(Hitter(HIT), 3, 3), Place(Ward(), 3, 5)));

            Assert.That(EventsOf(result, BattleEventType.Saved), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Died, 0).First().Tick, Is.EqualTo(30));
        }

        [Test]
        public void ASavedUnitIsCreditedToThePriestInTheRecap()
        {
            BattleResult result = FragileWithAPriest();

            UnitRecap priest = FightRecap.Build(result).TeamA.First(unit => unit.Id == 1);

            Assert.That(priest.HealingDone, Is.EqualTo(WARD_HEAL));
        }

        [Test]
        public void ADeathWardFightPlaysOutTheSameEveryTime()
        {
            uint first = EventHash.Compute(FragileWithAPriest().Events);

            Assert.That(EventHash.Compute(FragileWithAPriest().Events), Is.EqualTo(first));
        }
    }
}
