using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ProtectionUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Thorns: a melee attacker (range 1) takes damage every time its basic attack hits the unit.</summary>
    public class ThornsTests
    {
        private const int THORNY = 0;
        private const int ATTACKER = 1;

        private static BattleResult MeleeAttacksThorny(UnitDefinition attacker, int thornyRank = 1)
        {
            return Fight(TeamOf(Place(Thorny(), 3, 2, thornyRank)), TeamOf(Place(attacker, 3, 3)));
        }

        private static UnitDefinition Melee(int damage, int armor = 0)
        {
            return new UnitDefinition("Melee", TestUnits.BIG_HP, damage, armor: armor, critEvery: 0);
        }

        [Test]
        public void AMeleeAttackerTakesThornsDamageEveryTimeItHitsTheUnit()
        {
            BattleResult result = MeleeAttacksThorny(Melee(30));

            var hits = EventsOf(result, BattleEventType.Damaged, THORNY).Where(e => e.OtherUnitId == ATTACKER).ToList();
            var thorns = EventsOf(result, BattleEventType.Damaged, ATTACKER).Where(e => e.IsThorns).ToList();

            Assert.That(hits.Count, Is.GreaterThan(3));
            Assert.That(thorns.Select(e => e.Tick), Is.EqualTo(hits.Select(e => e.Tick)), "one thorns hit per hit, on the same tick");
            Assert.That(thorns.All(e => e.OtherUnitId == THORNY && e.Amount == THORNS), Is.True);
            Assert.That(hits.All(e => !e.IsThorns), Is.True);
        }

        [Test]
        public void ThornsIgnoreArmor()
        {
            BattleResult result = MeleeAttacksThorny(Melee(30, armor: 500));

            Assert.That(EventsOf(result, BattleEventType.Damaged, ATTACKER).First(e => e.IsThorns).Amount, Is.EqualTo(THORNS));
        }

        [Test]
        public void ThornsScaleWithTheRankOfTheUnit()
        {
            BattleResult result = MeleeAttacksThorny(Melee(30), thornyRank: 3);

            Assert.That(EventsOf(result, BattleEventType.Damaged, ATTACKER).First(e => e.IsThorns).Amount, Is.EqualTo(SimulationRules.ScaleByRank(THORNS, 3)));
        }

        [Test]
        public void ARangedAttackerTakesNoThorns()
        {
            BattleResult result = MeleeAttacksThorny(Hitter(30));

            Assert.That(EventsOf(result, BattleEventType.Damaged, THORNY).Count(e => e.OtherUnitId == ATTACKER), Is.GreaterThan(3));
            Assert.That(EventsOf(result, BattleEventType.Damaged).Any(e => e.IsThorns), Is.False);
        }

        [Test]
        public void AnAbilityHitIsNotABasicAttackSoThornsStaySilent()
        {
            var smash = new AbilityDefinition("Smash", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, 50));
            var smasher = new UnitDefinition("Smasher", TestUnits.BIG_HP, 1, critEvery: 0, maxMana: 10, ability: smash);
            BattleResult result = MeleeAttacksThorny(smasher);

            int castTick = EventsOf(result, BattleEventType.Cast).First().Tick;

            Assert.That(EventsOf(result, BattleEventType.Damaged).Where(e => e.Tick == castTick).Any(e => e.IsThorns), Is.False);
        }

        [Test]
        public void ThornsCanFinishAnAttacker()
        {
            BattleResult result = MeleeAttacksThorny(new UnitDefinition("Weak", THORNS * 2, 5, critEvery: 0));

            Assert.That(EventsOf(result, BattleEventType.Died, ATTACKER), Is.Not.Empty);
            Assert.That(result.Winner, Is.EqualTo(BattleWinner.TeamA));
        }

        [Test]
        public void AThornsFightPlaysOutTheSameEveryTime()
        {
            uint first = EventHash.Compute(MeleeAttacksThorny(Melee(30)).Events);

            Assert.That(EventHash.Compute(MeleeAttacksThorny(Melee(30)).Events), Is.EqualTo(first));
        }
    }
}
