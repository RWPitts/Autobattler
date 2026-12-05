using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Stormborn: a speed burst at the start of the fight; (4) every 3rd basic attack arcs to a second enemy.</summary>
    public class StormbornTests
    {
        private const int STORM = 0;
        private const int DAMAGE = 30;

        private static BattleResult StormShoots(int fillers)
        {
            return Fight(TeamA(UnitOrigin.Stormborn, fillers, Place(Unit("Bolt", UnitOrigin.Stormborn, damage: DAMAGE), 3, 2)),
                TeamOf(Place(Unit("Target", UnitOrigin.None), 3, 3), Place(Unit("Second", UnitOrigin.None), 4, 4)));
        }

        [Test]
        public void TwoStormbornUnitsStartWithASpeedBurst()
        {
            BattleResult result = StormShoots(1);

            var bursts = EventsOf(result, BattleEventType.StatusApplied).Where(e => e.Status == StatusKind.SpeedBurst).ToList();

            Assert.That(bursts.Select(e => e.UnitId), Is.EquivalentTo(new[] { 0, 1 }));
            Assert.That(bursts.All(e => e.Tick == 0 && e.Amount == TraitRules.STORMBORN_BURST_TICKS), Is.True);
        }

        [Test]
        public void ASpeedBurstMakesAttacksFasterUntilItEnds()
        {
            BattleResult result = StormShoots(1);

            var attacks = EventsOf(result, BattleEventType.Attacked, STORM).Select(e => e.Tick).Take(6);
            int fast = SimulationRules.DEFAULT_ATTACK_INTERVAL * 100 / (100 + TraitRules.STORMBORN_BURST_PERCENT);

            // The opening cooldown is half the normal interval; the burst lasts ticks 1 to 60.
            Assert.That(attacks, Is.EqualTo(new[] { 10, 10 + fast, 10 + 2 * fast, 10 + 3 * fast, 10 + 4 * fast, 10 + 4 * fast + SimulationRules.DEFAULT_ATTACK_INTERVAL }));
        }

        [Test]
        public void ASpeedBurstMakesStepsFaster()
        {
            var runner = new UnitDefinition("Runner", TestUnits.BIG_HP, 1, critEvery: 0, origin: UnitOrigin.Stormborn);
            BattleResult result = Fight(TeamA(UnitOrigin.Stormborn, 1, Place(runner, 3, 0)), TeamOf(Place(Unit("Target", UnitOrigin.None), 3, 5)));

            var steps = EventsOf(result, BattleEventType.Moved, STORM).Select(e => e.Tick).ToList();
            int fast = SimulationRules.DEFAULT_MOVE_INTERVAL * 100 / (100 + TraitRules.STORMBORN_BURST_PERCENT);

            // The first step, on tick 0, comes before the burst lands; the ones after it are quicker.
            Assert.That(steps.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(steps[1] - steps[0], Is.EqualTo(SimulationRules.DEFAULT_MOVE_INTERVAL));
            Assert.That(steps[2] - steps[1], Is.EqualTo(fast));
        }

        [Test]
        public void OneStormbornUnitHasNoBurst()
        {
            BattleResult result = StormShoots(0);

            Assert.That(EventsOf(result, BattleEventType.StatusApplied).Any(e => e.Status == StatusKind.SpeedBurst), Is.False);
            Assert.That(EventsOf(result, BattleEventType.Attacked, STORM).Skip(1).First().Tick, Is.EqualTo(10 + SimulationRules.DEFAULT_ATTACK_INTERVAL));
        }

        [Test]
        public void FourStormbornUnitsArcEveryThirdAttackToASecondEnemy()
        {
            BattleResult result = StormShoots(3);
            int second = 5;

            var attacks = EventsOf(result, BattleEventType.Attacked, STORM).Select(e => e.Tick).Where(t => t < 400).ToList();
            var arcs = EventsOf(result, BattleEventType.Damaged, second).Where(e => e.OtherUnitId == STORM && e.Tick < 400).ToList();

            Assert.That(arcs.Select(e => e.Tick), Is.EqualTo(attacks.Where((_, i) => (i + 1) % TraitRules.STORMBORN_ARC_EVERY == 0)));
            Assert.That(arcs.All(e => e.DamageType == DamageType.Magic && e.Amount == DAMAGE * TraitRules.STORMBORN_ARC_PERCENT / 100), Is.True);
            Assert.That(EventsOf(result, BattleEventType.Attacked, STORM).Where(e => e.Tick < 400).All(e => e.OtherUnitId == 4), Is.True, "it never targets the second enemy");
        }

        [Test]
        public void ThreeStormbornUnitsNeverArc()
        {
            BattleResult result = StormShoots(2);

            Assert.That(EventsOf(result, BattleEventType.Damaged, 3).Count(e => e.OtherUnitId == STORM && e.Tick < 400), Is.GreaterThan(3));
            Assert.That(EventsOf(result, BattleEventType.Damaged, 4).Any(e => e.OtherUnitId == STORM && e.Tick < 400), Is.False);
        }
    }
}
