using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Feyborn: each Feyborn unit ignores the first hit that would damage it; (4) its attacker is Charmed (no attacks) for a while.</summary>
    public class FeybornTests
    {
        private const int FEY = 0;

        /// <summary>Team A: a Feyborn unit right in front of the enemy hitter (the first team B unit), plus fillers.</summary>
        private static BattleResult HitterOnFey(int fillers)
        {
            return Fight(TeamA(UnitOrigin.Feyborn, fillers, Place(Unit("Glimmer", UnitOrigin.Feyborn), 3, 2)), TeamOf(Place(ProtectionUnits.Hitter(10), 3, 3)));
        }

        [Test]
        public void TwoFeybornUnitsIgnoreTheFirstHitOnEach()
        {
            BattleResult result = HitterOnFey(1);
            int hitter = 2;

            var attacks = EventsOf(result, BattleEventType.Attacked, hitter).Select(e => e.Tick).ToList();
            BattleEvent ignored = EventsOf(result, BattleEventType.HitIgnored).Single();

            Assert.That(ignored.UnitId, Is.EqualTo(FEY));
            Assert.That(ignored.OtherUnitId, Is.EqualTo(hitter));
            Assert.That(ignored.Tick, Is.EqualTo(attacks[0]));
            Assert.That(EventsOf(result, BattleEventType.Damaged, FEY).First().Tick, Is.EqualTo(attacks[1]), "the second hit lands");
        }

        [Test]
        public void OneFeybornUnitIgnoresNothing()
        {
            BattleResult result = HitterOnFey(0);

            Assert.That(EventsOf(result, BattleEventType.HitIgnored), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Damaged, FEY).First().Tick, Is.EqualTo(EventsOf(result, BattleEventType.Attacked, 1).First().Tick));
        }

        [Test]
        public void ThornsDoNotUseUpTheIgnore()
        {
            // The Feyborn unit hits a Thorns enemy in melee from tick 10; the enemy's own first hit only comes at tick 50.
            var thorny = new UnitDefinition("Thorny", TestUnits.BIG_HP, 1, attackRange: 6, attackInterval: 100, critEvery: 0,
                passive: UnitPassive.Thorns, passiveAmount: ProtectionUnits.THORNS);
            BattleResult result = Fight(TeamA(UnitOrigin.Feyborn, 1, Place(Unit("Glimmer", UnitOrigin.Feyborn, attackRange: 1), 3, 2)),
                TeamOf(Place(thorny, 3, 3)));

            int thornyFirstHit = EventsOf(result, BattleEventType.Attacked, 2).First().Tick;

            Assert.That(EventsOf(result, BattleEventType.Damaged, FEY).Where(e => e.Tick < thornyFirstHit).All(e => e.IsThorns), Is.True);
            Assert.That(EventsOf(result, BattleEventType.Damaged, FEY).Count(e => e.Tick < thornyFirstHit), Is.GreaterThan(0));
            Assert.That(EventsOf(result, BattleEventType.HitIgnored).Single().Tick, Is.EqualTo(thornyFirstHit));
        }

        [Test]
        public void FourFeybornUnitsCharmTheAttackerWhoseHitWasIgnored()
        {
            BattleResult result = HitterOnFey(3);
            int hitter = 4;

            var attacks = EventsOf(result, BattleEventType.Attacked, hitter).Select(e => e.Tick).ToList();
            BattleEvent charm = EventsOf(result, BattleEventType.StatusApplied, hitter).Single(e => e.Status == StatusKind.Charm);

            Assert.That(charm.Tick, Is.EqualTo(attacks[0]));
            Assert.That(charm.OtherUnitId, Is.EqualTo(FEY));
            Assert.That(charm.Amount, Is.EqualTo(TraitRules.FEYBORN_CHARM_TICKS));
            Assert.That(attacks[1], Is.EqualTo(attacks[0] + TraitRules.FEYBORN_CHARM_TICKS + 1), "no attack until the Charm wears off");
        }

        [Test]
        public void ThreeFeybornUnitsCharmNobody()
        {
            BattleResult result = HitterOnFey(2);

            Assert.That(EventsOf(result, BattleEventType.HitIgnored), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.StatusApplied).Any(e => e.Status == StatusKind.Charm), Is.False);
        }
    }
}
