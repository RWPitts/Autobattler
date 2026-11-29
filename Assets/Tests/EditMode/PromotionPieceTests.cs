using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// The engine pieces the promotion branches are built from: the guard variants, cast triggers, the healer and
    /// own-lane targetings, area statuses, the swap and the recast on a kill. The shooters reach the whole board, so
    /// nobody walks unless a test says so.
    /// </summary>
    public class PromotionPieceTests
    {
        private const int BLAST = 91;
        private const int NEVER_FULL = 100000;

        private static UnitDefinition Caster(AbilityDefinition ability, int maxMana = 10, int attackRange = 6)
        {
            return new UnitDefinition("Caster", TestUnits.BIG_HP, 1, attackRange: attackRange, critEvery: 0, maxMana: maxMana, ability: ability);
        }

        private static UnitDefinition Guardian(UnitPassive passive)
        {
            return new UnitDefinition("Guardian", TestUnits.BIG_HP, 1, attackRange: 6, critEvery: 0, passive: passive);
        }

        private static UnitDefinition Blaster(int radius = 0, AbilityArea area = AbilityArea.Radius)
        {
            var blast = new AbilityDefinition("Blast", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, BLAST, radius, area));
            return Caster(blast);
        }

        private static int[] GuardedVictims(BattleResult result, int guardId)
        {
            int tick = EventsOf(result, BattleEventType.Cast).First().Tick;
            return EventsOf(result, BattleEventType.Guarded, guardId).Where(e => e.Tick == tick).Select(e => e.OtherUnitId).ToArray();
        }

        [Test]
        public void ASentinelGuardsAnAllyInItsBackRowFromAnotherLane()
        {
            BattleResult result = Fight(
                TeamOf(Place(TestUnits.Turret(), 3, 2), Place(TestUnits.Turret(), 3, 0), Place(Guardian(UnitPassive.Sentinel), 6, 2)),
                TeamOf(Place(Blaster(area: AbilityArea.Lane), 3, 4)));

            Assert.That(GuardedVictims(result, 2), Is.EquivalentTo(new[] { 1 }), "only the back-row ally");
        }

        [Test]
        public void AWardenSendsTheGuardedShareBackAsMagicDamage()
        {
            BattleResult result = Fight(
                TeamOf(Place(TestUnits.Turret(), 3, 2), Place(TestUnits.Turret(), 3, 0), Place(Guardian(UnitPassive.Warden), 6, 2)),
                TeamOf(Place(Blaster(area: AbilityArea.Lane), 3, 4)));

            int tick = EventsOf(result, BattleEventType.Cast).First().Tick;
            var returned = EventsOf(result, BattleEventType.Damaged, 3).Where(e => e.Tick == tick && e.OtherUnitId == 2 && e.IsThorns).Select(e => e.Amount);
            Assert.That(returned, Is.EquivalentTo(new[] { BLAST / 2 }));
        }

        [Test]
        public void ABulwarkGuardsEveryAllyBehindItInItsLane()
        {
            BattleResult result = Fight(
                TeamOf(Place(Guardian(UnitPassive.Bulwark), 3, 2), Place(TestUnits.Turret(), 3, 1), Place(TestUnits.Turret(), 3, 0)),
                TeamOf(Place(Blaster(area: AbilityArea.Lane), 3, 4)));

            Assert.That(GuardedVictims(result, 0), Is.EquivalentTo(new[] { 1, 2 }));
        }

        [Test]
        public void APlainGuardStillGuardsOnlyTheNearestAllyBehindIt()
        {
            BattleResult result = Fight(
                TeamOf(Place(Guardian(UnitPassive.Guard), 3, 2), Place(TestUnits.Turret(), 3, 1), Place(TestUnits.Turret(), 3, 0)),
                TeamOf(Place(Blaster(area: AbilityArea.Lane), 3, 4)));

            Assert.That(GuardedVictims(result, 0), Is.EquivalentTo(new[] { 1 }));
        }

        [Test]
        public void ARampartAlsoGuardsTheCellsDiagonallyBehindIt()
        {
            BattleResult result = Fight(
                TeamOf(Place(Guardian(UnitPassive.Rampart), 3, 2), Place(TestUnits.Turret(), 2, 1)),
                TeamOf(Place(Blaster(radius: 2), 3, 4)));

            Assert.That(GuardedVictims(result, 0), Is.EquivalentTo(new[] { 1 }));
        }

        [Test]
        public void AnEnemyComingNextToItFillsTheManaOfAFirstEnemyAdjacentTrigger()
        {
            var bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 5));
            var walker = new UnitDefinition("Walker", TestUnits.BIG_HP, 1, critEvery: 0);

            BattleResult triggered = Fight(TeamOf(Place(Caster(bolt.WithTrigger(AbilityTrigger.FirstEnemyAdjacent), NEVER_FULL, 1), 3, 0)), TeamOf(Place(walker, 3, 5)));
            BattleResult plain = Fight(TeamOf(Place(Caster(bolt, NEVER_FULL, 1), 3, 0)), TeamOf(Place(walker, 3, 5)));

            Assert.That(EventsOf(triggered, BattleEventType.Cast, 0).Count, Is.EqualTo(1), "once a fight");
            Assert.That(EventsOf(plain, BattleEventType.Cast, 0), Is.Empty);
        }

        [Test]
        public void EachNewEnemyComingNextToItFillsTheManaOfAnEachEnemyAdjacentTrigger()
        {
            var bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 5));
            TeamSetup Walkers() => TeamOf(
                Place(new UnitDefinition("Early", TestUnits.BIG_HP, 1, moveInterval: 10, critEvery: 0), 3, 3),
                Place(new UnitDefinition("Late", TestUnits.BIG_HP, 1, moveInterval: 40, critEvery: 0), 5, 5));

            BattleResult each = Fight(TeamOf(Place(Caster(bolt.WithTrigger(AbilityTrigger.EachEnemyAdjacent), NEVER_FULL), 3, 0)), Walkers());
            BattleResult first = Fight(TeamOf(Place(Caster(bolt.WithTrigger(AbilityTrigger.FirstEnemyAdjacent), NEVER_FULL), 3, 0)), Walkers());

            int[] casts = EventsOf(each, BattleEventType.Cast, 0).Select(e => e.Tick).ToArray();
            Assert.That(casts.Length, Is.EqualTo(2), "one cast per walker");
            Assert.That(casts[1], Is.GreaterThan(casts[0]), "on different ticks");
            Assert.That(EventsOf(first, BattleEventType.Cast, 0).Count, Is.EqualTo(1));
        }

        [Test]
        public void EnemyOwnLaneGoesToTheEnemyInTheCastersLaneAtAnyRange()
        {
            var lance = new AbilityDefinition("Lance", AbilityTargeting.EnemyOwnLane, AbilityEffect.Damage(DamageType.Magic, 5));
            BattleResult result = Fight(TeamOf(Place(Caster(lance), 1, 0)), TeamOf(Place(TestUnits.Turret(), 3, 3), Place(TestUnits.Turret(), 1, 5)));

            Assert.That(EventsOf(result, BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(2));
        }

        [Test]
        public void EnemyOwnLaneFallsBackToTheCurrentTargetWhenTheLaneIsEmpty()
        {
            var lance = new AbilityDefinition("Lance", AbilityTargeting.EnemyOwnLane, AbilityEffect.Damage(DamageType.Magic, 5));
            BattleResult result = Fight(TeamOf(Place(Caster(lance), 1, 0)), TeamOf(Place(TestUnits.Turret(), 3, 3)));

            Assert.That(EventsOf(result, BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(1));
        }

        [Test]
        public void ARowPoisonReachesEveryEnemyInTheTargetsRow()
        {
            var wind = new AbilityDefinition("Wind", AbilityTargeting.CurrentTarget, AbilityEffect.Poison(5, 0, AbilityArea.Row));
            BattleResult result = Fight(TeamOf(Place(Caster(wind), 3, 0)), TeamOf(Place(TestUnits.Turret(), 3, 3), Place(TestUnits.Turret(), 0, 3), Place(TestUnits.Turret(), 3, 5)));

            int tick = EventsOf(result, BattleEventType.Cast, 0).First().Tick;
            var poisoned = EventsOf(result, BattleEventType.PoisonApplied).Where(e => e.Tick == tick).Select(e => e.UnitId);
            Assert.That(poisoned, Is.EquivalentTo(new[] { 1, 2 }));
        }

        [Test]
        public void EnemyHealerGoesToTheEnemyWhoseMoveHealsBeforeTheBackLine()
        {
            var strike = new AbilityDefinition("Strike", AbilityTargeting.EnemyHealer, AbilityEffect.Damage(DamageType.Physical, 5));
            BattleResult result = Fight(TeamOf(Place(Caster(strike), 3, 0)), TeamOf(Place(ProtectionUnits.Mender(), 3, 3), Place(TestUnits.Turret(), 2, 5)));
            BattleResult noHealer = Fight(TeamOf(Place(Caster(strike), 3, 0)), TeamOf(Place(TestUnits.Turret(), 3, 3), Place(TestUnits.Turret(), 2, 5)));

            Assert.That(EventsOf(result, BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(1));
            Assert.That(EventsOf(noHealer, BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(2), "no healer: the back line");
        }

        [Test]
        public void AnAreaRootReachesEveryEnemyInTheTargetsLane()
        {
            var snare = new AbilityDefinition("Snare", AbilityTargeting.CurrentTarget, AbilityEffect.Root(20, area: AbilityArea.Lane));
            BattleResult result = Fight(TeamOf(Place(Caster(snare), 3, 0)), TeamOf(Place(TestUnits.Turret(), 3, 3), Place(TestUnits.Turret(), 3, 5), Place(TestUnits.Turret(), 4, 4)));

            int tick = EventsOf(result, BattleEventType.Cast, 0).First().Tick;
            var rooted = EventsOf(result, BattleEventType.StatusApplied).Where(e => e.Tick == tick).Select(e => e.UnitId);
            Assert.That(rooted, Is.EquivalentTo(new[] { 1, 2 }));
        }

        [Test]
        public void ASwapTradesCellsWithTheBacklineTarget()
        {
            var swap = new AbilityDefinition("Swap", AbilityTargeting.EnemyBackline, AbilityEffect.Swap(), AbilityEffect.Damage(DamageType.Physical, 5));
            BattleResult result = Fight(TeamOf(Place(Caster(swap), 3, 0)), TeamOf(Place(TestUnits.Turret(), 3, 5)));

            int tick = EventsOf(result, BattleEventType.Cast, 0).First().Tick;
            BattleEvent casterMove = EventsOf(result, BattleEventType.Moved, 0).First(e => e.Tick == tick);
            BattleEvent targetMove = EventsOf(result, BattleEventType.Moved, 1).First(e => e.Tick == tick);
            Assert.That(casterMove.To, Is.EqualTo(new Cell(3, 5)));
            Assert.That(targetMove.To, Is.EqualTo(new Cell(3, 0)));
        }

        [Test]
        public void ARecastOnKillCastsAgainSoonerThanManaWould()
        {
            var finisher = new AbilityDefinition("Finisher", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, 500));
            TeamSetup Enemies() => TeamOf(Place(TestUnits.Turret(50), 3, 3), Place(TestUnits.Turret(50), 4, 3), Place(TestUnits.Turret(), 5, 5));

            BattleResult recast = Fight(TeamOf(Place(Caster(finisher.WithRecastOnKill(true), 50), 3, 0)), Enemies());
            BattleResult plain = Fight(TeamOf(Place(Caster(finisher, 50), 3, 0)), Enemies());

            int[] recastTicks = EventsOf(recast, BattleEventType.Cast, 0).Select(e => e.Tick).ToArray();
            int[] plainTicks = EventsOf(plain, BattleEventType.Cast, 0).Select(e => e.Tick).ToArray();
            Assert.That(recastTicks[1] - recastTicks[0], Is.LessThan(plainTicks[1] - plainTicks[0]));
        }
    }
}
