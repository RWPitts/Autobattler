using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.RosterUnits;
using static Autobattler.Simulation.Tests.ShapeUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Pickpocket: every killing blow a Cutpurse lands, with a basic attack or a cast, steals one gold. The simulation tells it for either team (the
    /// enemy Cutpurse still gets its flash); only the player's pays, which the run's tests check.
    /// </summary>
    public class PickpocketTests
    {
        private static List<BattleEvent> Steals(BattleResult result)
        {
            return EventsOf(result, BattleEventType.Pickpocketed);
        }

        [Test]
        public void ACutpurseThatKillsWithABasicAttackStealsOneGoldOnTheTickTheVictimDies()
        {
            BattleResult result = Fight(TeamOf(Place(Cutpurse(), 3, 2)), TeamOf(Place(Victim(), 3, 3)));

            BattleEvent steal = Steals(result).Single();
            BattleEvent death = EventsOf(result, BattleEventType.Died, 1).Single();

            Assert.That(steal.UnitId, Is.EqualTo(0));
            Assert.That(steal.OtherUnitId, Is.EqualTo(1));
            Assert.That(steal.Amount, Is.EqualTo(SimulationRules.PICKPOCKET_GOLD).And.EqualTo(1));
            Assert.That(steal.Tick, Is.EqualTo(death.Tick));
        }

        [Test]
        public void EveryKillStealsAgainWithNoCap()
        {
            TeamSetup enemies = TeamOf(Place(Victim(), 3, 3), Place(Victim(), 2, 3), Place(Victim(), 4, 3), Place(Victim(), 3, 4), Place(Victim(), 2, 4));
            BattleResult result = Fight(TeamOf(Place(Cutpurse(), 3, 2)), enemies);

            Assert.That(Steals(result).Count, Is.EqualTo(5));
            Assert.That(Steals(result).Select(e => e.OtherUnitId).OrderBy(id => id), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
        }

        [Test]
        public void ABlowThatDoesNotKillStealsNothing()
        {
            BattleResult result = Fight(TeamOf(Place(Cutpurse(attackDamage: 10), 3, 2)), TeamOf(Place(Victim(maxHp: TestUnits.BIG_HP), 3, 3)));

            Assert.That(EventsOf(result, BattleEventType.Damaged, 1), Is.Not.Empty);
            Assert.That(Steals(result), Is.Empty);
        }

        [Test]
        public void ATeammatesKillStealsNothing()
        {
            BattleResult result = Fight(TeamOf(Place(Cutpurse(attackDamage: 1), 0, 2), Place(Hitter(100), 3, 0)), TeamOf(Place(Victim(), 3, 5)));

            Assert.That(EventsOf(result, BattleEventType.Died, 2), Is.Not.Empty, "the Hitter killed it");
            Assert.That(Steals(result), Is.Empty);
        }

        [Test]
        public void AKillingBlowFromACastCountsToo()
        {
            BattleResult result = Fight(TeamOf(Place(BoltThief(boltDamage: 1000), 3, 0)), TeamOf(Place(Victim(maxHp: 500), 3, 5)));

            BattleEvent steal = Steals(result).Single();

            Assert.That(steal.Tick, Is.EqualTo(KEEPER_FIRST_CAST_TICK), "the bolt, not a basic attack, finished it");
            Assert.That(EventsOf(result, BattleEventType.Cast, 0), Is.Not.Empty);
        }

        [Test]
        public void ACutpurseOnTheEnemyTeamAlsoStealsInTheEventListButNotFromAnyoneButTheEvents()
        {
            BattleResult result = Fight(TeamOf(Place(Victim(), 3, 2)), TeamOf(Place(Cutpurse(), 3, 3)));

            BattleEvent steal = Steals(result).Single();

            Assert.That(result.Units[steal.UnitId].Team, Is.EqualTo(Team.TeamB), "the event says the thief is on team B; the run pays team A only");
        }

        [Test]
        public void APoisonPulseIsNotAKillingBlow()
        {
            // The Cutpurse stands apart; a poison kills a victim next to a Plaguebringer-like caster of its own team. No steal.
            var poison = new AbilityDefinition("Blight", AbilityTargeting.CurrentTarget, AbilityEffect.Poison(60, 0));
            UnitDefinition blight = Caster(poison, maxMana: 10);
            BattleResult result = Fight(TeamOf(Place(Cutpurse(attackDamage: 1), 0, 0), Place(blight, 3, 0)), TeamOf(Place(Victim(maxHp: 100), 3, 5)));

            Assert.That(EventsOf(result, BattleEventType.Died, 2), Is.Not.Empty, "the poison killed it");
            Assert.That(Steals(result), Is.Empty);
        }

        [Test]
        public void AFightWithAPickpocketReplaysIdentically()
        {
            TeamSetup teamA = TeamOf(Place(Cutpurse(60, 300), 3, 2), Place(Cutpurse(60, 300), 2, 2));
            TeamSetup teamB = TeamOf(Place(Victim(80), 3, 3), Place(Victim(80), 2, 3), Place(Hitter(20), 3, 5));

            Assert.That(EventHash.Compute(Fight(teamA, teamB, 4).Events), Is.EqualTo(EventHash.Compute(Fight(teamA, teamB, 4).Events)));
        }
    }
}
