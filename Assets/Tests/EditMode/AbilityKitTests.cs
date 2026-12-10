using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// The step 5j.2 effects kit: push and pull, charm, chill (delayed too), burn, mana drain, arc and lifesteal, a shield
    /// around a Self move's caster, the below-half-HP trigger and a move's second trigger. Each caster is unit 0 and casts
    /// once, at its first action, unless a test says otherwise.
    /// </summary>
    public class AbilityKitTests
    {
        private const int NEVER_FULL = 100000;
        private static readonly AbilityDefinition HOLD_MANA = new AbilityDefinition("Hold", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 1));

        private static UnitDefinition Caster(AbilityTargeting targeting, params AbilityEffect[] effects)
        {
            return CasterWith(new AbilityDefinition("Move", targeting, effects).WithTrigger(AbilityTrigger.FightStart));
        }

        private static UnitDefinition CasterWith(AbilityDefinition move, int maxHp = TestUnits.BIG_HP)
        {
            return new UnitDefinition("Caster", maxHp, 1, attackRange: 6, critEvery: 0, maxMana: NEVER_FULL, ability: move);
        }

        private static BattleEvent ForcedMove(BattleResult result, int unitId)
        {
            return EventsOf(result, BattleEventType.Moved, unitId).Single(e => e.IsForced);
        }

        private static int FirstCastTick(BattleResult result)
        {
            return EventsOf(result, BattleEventType.Cast, 0).First().Tick;
        }

        [Test]
        public void APushMovesTheTargetBackAndAPullMovesItForward()
        {
            BattleResult pushed = Fight(TeamOf(Place(Caster(AbilityTargeting.CurrentTarget, AbilityEffect.Push(1)), 3, 0)), TeamOf(Place(TestUnits.Turret(), 3, 3)));
            BattleResult pulled = Fight(TeamOf(Place(Caster(AbilityTargeting.CurrentTarget, AbilityEffect.Push(-1)), 3, 0)), TeamOf(Place(TestUnits.Turret(), 3, 3)));

            Assert.AreEqual(new Cell(3, 4), ForcedMove(pushed, 1).To, "back, away from the caster's side");
            Assert.AreEqual(new Cell(3, 2), ForcedMove(pulled, 1).To, "forward, toward it");
        }

        [Test]
        public void ALanePushMovesAStackedLaneTogetherAndStopsAtTheEdge()
        {
            BattleResult result = Fight(
                TeamOf(Place(Caster(AbilityTargeting.CurrentTarget, AbilityEffect.Push(2, area: AbilityArea.Lane)), 3, 0)),
                TeamOf(Place(TestUnits.Turret(), 3, 3), Place(TestUnits.Turret(), 3, 4)));

            Assert.AreEqual(new Cell(3, 5), ForcedMove(result, 2).To, "the back unit moves first and stops at the edge");
            Assert.AreEqual(new Cell(3, 4), ForcedMove(result, 1).To, "the front unit follows into the freed cell, then is blocked");
        }

        [Test]
        public void AnAroundCasterPushReachesTheEnemiesNextToTheCasterNotTheTarget()
        {
            BattleResult result = Fight(
                TeamOf(Place(Caster(AbilityTargeting.EnemyBackline, AbilityEffect.Damage(DamageType.Magic, 1), AbilityEffect.Push(1, 1, AbilityArea.AroundCaster)), 3, 2)),
                TeamOf(Place(TestUnits.Turret(), 3, 3), Place(TestUnits.Turret(), 0, 4)));

            Assert.AreEqual(2, EventsOf(result, BattleEventType.Cast, 0).Single().OtherUnitId, "cast on the back-most enemy");
            Assert.AreEqual(new Cell(3, 4), ForcedMove(result, 1).To, "the enemy next to the caster");
            Assert.IsEmpty(EventsOf(result, BattleEventType.Moved, 2), "the far target stays");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => AbilityEffect.Push(1, 0, AbilityArea.AroundCaster), "AroundCaster needs a radius");
        }

        [Test]
        public void CharmAndChillLandForTheirTicks()
        {
            BattleResult result = Fight(
                TeamOf(Place(Caster(AbilityTargeting.CurrentTarget, AbilityEffect.Charm(30), AbilityEffect.Chill(50)), 3, 0)),
                TeamOf(Place(TestUnits.Turret(), 3, 3)));

            var statuses = EventsOf(result, BattleEventType.StatusApplied, 1).Where(e => e.OtherUnitId == 0).ToList();
            Assert.AreEqual(30, statuses.Single(e => e.Status == StatusKind.Charm).Amount);
            Assert.AreEqual(50, statuses.Single(e => e.Status == StatusKind.Chill).Amount);
        }

        [Test]
        public void ADelayedChillLandsWhenTheRootEnds()
        {
            BattleResult result = Fight(
                TeamOf(Place(Caster(AbilityTargeting.CurrentTarget, AbilityEffect.Root(40), AbilityEffect.Chill(80, delayTicks: 40)), 3, 0)),
                TeamOf(Place(TestUnits.Turret(), 3, 3)));

            var statuses = EventsOf(result, BattleEventType.StatusApplied, 1).ToList();
            BattleEvent root = statuses.Single(e => e.Status == StatusKind.Root);
            BattleEvent chill = statuses.Single(e => e.Status == StatusKind.Chill);
            Assert.AreEqual(root.Tick + 40, chill.Tick);
            Assert.AreEqual(80, chill.Amount);
        }

        [Test]
        public void ABurnSetsEveryEnemyInItsAreaBurning()
        {
            BattleResult result = Fight(
                TeamOf(Place(Caster(AbilityTargeting.CurrentTarget, AbilityEffect.Burn(1)), 3, 0)),
                TeamOf(Place(TestUnits.Turret(), 3, 3), Place(TestUnits.Turret(), 4, 4), Place(TestUnits.Turret(), 0, 5)));

            Assert.That(EventsOf(result, BattleEventType.BurnApplied).Select(e => e.UnitId), Is.EquivalentTo(new[] { 1, 2 }));
            BattleEvent pulse = EventsOf(result, BattleEventType.Damaged, 1).First(e => e.IsBurn);
            Assert.AreEqual(TraitRules.EMBERBORN_BURN_PER_PULSE, pulse.Amount, "the Emberborn pulse");
        }

        [Test]
        public void AManaDrainEmptiesTheManaTheHitGave()
        {
            UnitDefinition enemy = TestUnits.Shooter(maxMana: NEVER_FULL, ability: HOLD_MANA);
            BattleResult result = Fight(
                TeamOf(Place(Caster(AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, 5), AbilityEffect.DrainMana()), 3, 0)),
                TeamOf(Place(enemy, 3, 3)));

            int cast = FirstCastTick(result);
            Assert.That(EventsOf(result, BattleEventType.ManaChanged, 1).Where(e => e.Tick == cast).Select(e => e.Amount), Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void AnArcJumpsFromTheLastEnemyHitToTheNearestEnemyInTheNextLane()
        {
            BattleResult result = Fight(
                TeamOf(Place(Caster(AbilityTargeting.EnemyOwnLane, AbilityEffect.Damage(DamageType.Magic, 10, area: AbilityArea.Lane), AbilityEffect.Arc(50)), 3, 0)),
                TeamOf(
                    Place(TestUnits.Turret(), 3, 3),
                    Place(TestUnits.Turret(), 3, 5),
                    Place(TestUnits.Turret(), 4, 5),
                    Place(TestUnits.Turret(), 2, 3),
                    Place(TestUnits.Turret(), 5, 5)));

            int cast = FirstCastTick(result);
            var hits = EventsOf(result, BattleEventType.Damaged).Where(e => e.Tick == cast && e.OtherUnitId == 0).ToList();
            Assert.That(hits.Select(e => e.UnitId), Is.EquivalentTo(new[] { 1, 2, 3 }), "the lane, then the next-lane enemy nearest its far end");
            Assert.AreEqual(50, hits.Single(e => e.UnitId == 3).Amount);
            Assert.AreEqual(DamageType.Magic, hits.Single(e => e.UnitId == 3).DamageType);
        }

        [Test]
        public void LifestealHealsTheCasterItsShareOfTheMovesDamage()
        {
            UnitPlacement caster = Place(Caster(AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, 100), AbilityEffect.Lifesteal(25)), 3, 0).StartingAtHalfHp();
            BattleResult result = Fight(TeamOf(caster), TeamOf(Place(TestUnits.Turret(), 3, 3)));

            int cast = FirstCastTick(result);
            int dealt = EventsOf(result, BattleEventType.Damaged, 1).Where(e => e.Tick == cast && e.OtherUnitId == 0).Sum(e => e.Amount);
            BattleEvent heal = EventsOf(result, BattleEventType.Healed, 0).Single(e => e.Tick == cast);
            Assert.AreEqual(100, dealt);
            Assert.AreEqual(25, heal.Amount);
            Assert.AreEqual(0, heal.OtherUnitId);
        }

        [Test]
        public void ASelfMoveShieldsTheCasterAndTheAlliesWithinItsRadius()
        {
            UnitDefinition caster = Caster(AbilityTargeting.Self, AbilityEffect.Stun(30, 1), AbilityEffect.Shield(50, 1));
            BattleResult result = Fight(
                TeamOf(Place(caster, 3, 2), Place(TestUnits.Turret(), 2, 2), Place(TestUnits.Turret(), 6, 0)),
                TeamOf(Place(TestUnits.Turret(), 3, 3)));

            Assert.That(EventsOf(result, BattleEventType.ShieldApplied).Where(e => e.OtherUnitId == 0).Select(e => e.UnitId), Is.EquivalentTo(new[] { 0, 1 }));
        }

        [Test]
        public void TheBelowHalfHpTriggerCastsOnceTheFirstTimeHpDropsBelowHalf()
        {
            AbilityDefinition bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 5));
            TeamSetup Enemies() => TeamOf(Place(TestUnits.Turret(attackDamage: 100), 3, 3));

            BattleResult watched = Fight(TeamOf(Place(CasterWith(bolt.WithTrigger(AbilityTrigger.FirstBelowHalfHp), 1000), 3, 0)), Enemies());
            BattleResult plain = Fight(TeamOf(Place(CasterWith(bolt, 1000), 3, 0)), Enemies());

            int cast = EventsOf(watched, BattleEventType.Cast, 0).Single().Tick;
            int lostBefore = EventsOf(watched, BattleEventType.Damaged, 0).Where(e => e.Tick < cast).Sum(e => e.Amount);
            Assert.That(lostBefore * 2, Is.GreaterThan(1000), "only after it dropped below half");
            Assert.IsEmpty(EventsOf(plain, BattleEventType.Cast, 0));
        }

        [Test]
        public void ASecondTriggerAlsoFillsTheMana()
        {
            AbilityDefinition bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 5))
                .WithTrigger(AbilityTrigger.AdjacentAllyFalls).WithSecondTrigger(AbilityTrigger.FightStart);

            BattleResult result = Fight(TeamOf(Place(CasterWith(bolt), 3, 0)), TeamOf(Place(TestUnits.Turret(), 3, 3)));

            Assert.IsTrue(bolt.HasTrigger(AbilityTrigger.AdjacentAllyFalls) && bolt.HasTrigger(AbilityTrigger.FightStart));
            Assert.AreEqual(1, EventsOf(result, BattleEventType.Cast, 0).Count, "the fight-start slot cast it");
            Assert.AreEqual(AbilityTrigger.FightStart, bolt.WithRecastOnKill(true).SecondTrigger, "copies keep it");
        }
    }
}
