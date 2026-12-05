using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Emberborn: an Emberborn unit's hits set the enemy Burning; (4) a Burning enemy that falls sets its neighbours Burning.</summary>
    public class EmberbornTests
    {
        private const int EMBER = 0;
        private const int BURN = TraitRules.EMBERBORN_BURN_PER_PULSE;

        private static BattleResult EmberShootsTarget(int fillers, int rank = 1)
        {
            return Fight(TeamA(UnitOrigin.Emberborn, fillers, Place(Unit("Flame", UnitOrigin.Emberborn, damage: 10), 3, 2, rank)),
                TeamOf(Place(Unit("Target", UnitOrigin.None), 3, 3)));
        }

        [Test]
        public void TwoEmberbornUnitsSetTheEnemiesTheyHitBurning()
        {
            BattleResult result = EmberShootsTarget(1);
            int target = 2;

            BattleEvent burn = EventsOf(result, BattleEventType.BurnApplied, target).First();
            int firstHit = EventsOf(result, BattleEventType.Damaged, target).First().Tick;

            Assert.That(burn.Tick, Is.EqualTo(firstHit));
            Assert.That(burn.OtherUnitId, Is.EqualTo(EMBER));
            Assert.That(burn.Amount, Is.EqualTo(SimulationRules.BURN_TICKS));
            Assert.That(EventsOf(result, BattleEventType.Damaged, target).First(e => e.IsBurn).Amount, Is.EqualTo(BURN));
        }

        [Test]
        public void TheBurnScalesWithTheRankOfTheEmberbornUnit()
        {
            BattleResult result = EmberShootsTarget(1, rank: 3);

            Assert.That(EventsOf(result, BattleEventType.Damaged, 2).First(e => e.IsBurn).Amount, Is.EqualTo(SimulationRules.ScaleByRank(BURN, 3)));
        }

        [Test]
        public void OneEmberbornUnitBurnsNobody()
        {
            BattleResult result = EmberShootsTarget(0);

            Assert.That(EventsOf(result, BattleEventType.Damaged, 1), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.BurnApplied), Is.Empty);
        }

        /// <summary>
        /// The Emberborn shooter (id 0) hits the weak enemy once (at tick 20) and sets it Burning; the burn's first pulse (tick 40)
        /// finishes it, well before the shooter's next attack (tick 60). Team B: the weak enemy, three neighbours of it and one
        /// enemy two cells away.
        /// </summary>
        private static BattleResult BurningEnemyFalls(int fillers, out int weak)
        {
            TeamSetup teamA = TeamA(UnitOrigin.Emberborn, fillers, Place(Unit("Flame", UnitOrigin.Emberborn, damage: 10, attackInterval: 40), 3, 2));
            weak = 1 + fillers;
            TeamSetup teamB = TeamOf(
                Place(Unit("Weak", UnitOrigin.None, maxHp: 15), 3, 3),
                Place(Unit("Left", UnitOrigin.None), 2, 4),
                Place(Unit("Behind", UnitOrigin.None), 3, 4),
                Place(Unit("Right", UnitOrigin.None), 4, 4),
                Place(Unit("Far", UnitOrigin.None), 5, 5));
            return Fight(teamA, teamB);
        }

        [Test]
        public void FourEmberbornUnitsMakeABurningEnemyBurstWhenItFalls()
        {
            BattleResult result = BurningEnemyFalls(3, out int weak);

            int deathTick = EventsOf(result, BattleEventType.Died, weak).Single().Tick;
            var burst = EventsOf(result, BattleEventType.BurnApplied).Where(e => e.Tick == deathTick + 1).ToList();

            Assert.That(deathTick, Is.EqualTo(40), "the burn pulse finished it");
            Assert.That(burst.Select(e => e.UnitId), Is.EquivalentTo(new[] { weak + 1, weak + 2, weak + 3 }), "its neighbours, not the enemy two cells away");
            Assert.That(burst.All(e => e.OtherUnitId == EMBER), Is.True, "credited to the burn's source");
            Assert.That(EventsOf(result, BattleEventType.Damaged, weak + 2).First(e => e.IsBurn).Amount, Is.EqualTo(BURN));
        }

        [Test]
        public void ThreeEmberbornUnitsMakeNoBurst()
        {
            BattleResult result = BurningEnemyFalls(2, out int weak);

            int deathTick = EventsOf(result, BattleEventType.Died, weak).Single().Tick;

            Assert.That(EventsOf(result, BattleEventType.BurnApplied).Any(e => e.Tick == deathTick + 1), Is.False);
        }
    }
}
