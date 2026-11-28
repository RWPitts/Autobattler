using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// The D2 cast triggers: the fight starts, an ally falls (anywhere, or next to the caster) and an enemy first stands in
    /// the caster's back row. The casters' mana never fills from fighting, so every cast is the trigger's.
    /// </summary>
    public class PromotionTriggerTests
    {
        private const int NEVER_FULL = 100000;
        private static readonly AbilityDefinition BOLT = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 5));

        private static UnitDefinition Caster(AbilityTrigger trigger)
        {
            return new UnitDefinition("Caster", TestUnits.BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: NEVER_FULL, ability: BOLT.WithTrigger(trigger));
        }

        private static int CastCount(BattleResult result, int unitId)
        {
            return EventsOf(result, BattleEventType.Cast, unitId).Count;
        }

        [Test]
        public void AFightStartTriggerCastsAtTheFirstAction()
        {
            BattleResult started = Fight(TeamOf(Place(Caster(AbilityTrigger.FightStart), 3, 0)), TeamOf(Place(TestUnits.Turret(), 3, 5)));
            BattleResult plain = Fight(TeamOf(Place(Caster(AbilityTrigger.FullMana), 3, 0)), TeamOf(Place(TestUnits.Turret(), 3, 5)));

            int[] casts = EventsOf(started, BattleEventType.Cast, 0).Select(e => e.Tick).ToArray();
            Assert.That(casts.Length, Is.EqualTo(1), "once a fight");
            Assert.That(EventsOf(started, BattleEventType.Damaged).Where(e => e.OtherUnitId == 0 && e.Tick < casts[0]), Is.Empty, "before it ever attacks");
            Assert.That(CastCount(plain, 0), Is.Zero);
        }

        [Test]
        public void AnAllyFallingAnywhereFillsTheManaOfAnAllyFallsTrigger()
        {
            BattleResult result = Fight(
                TeamOf(Place(Caster(AbilityTrigger.AllyFalls), 6, 0), Place(TestUnits.Turret(1), 0, 2)),
                TeamOf(Place(TestUnits.Turret(), 0, 3)));

            Assert.That(EventsOf(result, BattleEventType.Died, 1), Is.Not.Empty, "the fragile ally falls");
            Assert.That(CastCount(result, 0), Is.EqualTo(1));
        }

        [Test]
        public void OnlyAnAllyNextToItFallingFillsTheManaOfAnAdjacentAllyFallsTrigger()
        {
            BattleResult far = Fight(
                TeamOf(Place(Caster(AbilityTrigger.AdjacentAllyFalls), 6, 0), Place(TestUnits.Turret(1), 0, 2)),
                TeamOf(Place(TestUnits.Turret(), 0, 3)));
            BattleResult near = Fight(
                TeamOf(Place(Caster(AbilityTrigger.AdjacentAllyFalls), 1, 1), Place(TestUnits.Turret(1), 0, 2)),
                TeamOf(Place(TestUnits.Turret(), 0, 3)));

            Assert.That(CastCount(far, 0), Is.Zero);
            Assert.That(CastCount(near, 0), Is.EqualTo(1));
        }

        [Test]
        public void AnEnemyFirstStandingInTheBackRowFillsTheManaOfABackRowTrigger()
        {
            var swap = new AbilityDefinition("Swap", AbilityTargeting.EnemyBackline, AbilityEffect.Swap(), AbilityEffect.Damage(DamageType.Physical, 5));
            var swapper = new UnitDefinition("Swapper", TestUnits.BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: 10, ability: swap);
            TeamSetup Enemies() => TeamOf(Place(swapper, 3, 4));

            BattleResult watched = Fight(TeamOf(Place(Caster(AbilityTrigger.EnemyReachesBackRow), 6, 0), Place(TestUnits.Turret(), 3, 0)), Enemies());
            BattleResult plain = Fight(TeamOf(Place(Caster(AbilityTrigger.FullMana), 6, 0), Place(TestUnits.Turret(), 3, 0)), Enemies());

            Assert.That(EventsOf(watched, BattleEventType.Cast, 2), Is.Not.Empty, "the swapper reached the back row");
            Assert.That(CastCount(watched, 0), Is.EqualTo(1), "once per enemy");
            Assert.That(CastCount(plain, 0), Is.Zero);
        }
    }
}
