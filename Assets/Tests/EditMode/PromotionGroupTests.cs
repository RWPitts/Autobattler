using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// The D2 targetings and riders: hostile effects around the caster, the row, lane, back-row and radius ally groups,
    /// the enemy whose move hits an area, the shield-break stun and overflow healing as a shield.
    /// </summary>
    public class PromotionGroupTests
    {
        private static UnitDefinition Caster(AbilityDefinition ability, int attackRange = 6)
        {
            return new UnitDefinition("Caster", TestUnits.BIG_HP, 1, attackRange: attackRange, critEvery: 0, maxMana: 10, ability: ability);
        }

        private static UnitPlacement Hurt(int column, int row)
        {
            return new UnitPlacement(TestUnits.Turret(100), 1, new Cell(column, row)).StartingAtHalfHp();
        }

        private static int[] ReachedAtFirstCast(BattleResult result, BattleEventType type, int casterId = 0)
        {
            int tick = EventsOf(result, BattleEventType.Cast, casterId).First().Tick;
            return EventsOf(result, type).Where(e => e.Tick == tick && e.OtherUnitId == casterId).Select(e => e.UnitId).ToArray();
        }

        [Test]
        public void ASelfAreaMoveHitsAndStunsOnlyTheEnemiesNextToTheCaster()
        {
            var quake = new AbilityDefinition("Quake", AbilityTargeting.Self, AbilityEffect.Damage(DamageType.Physical, 5, 1), AbilityEffect.Stun(20, 1));
            BattleResult result = Fight(TeamOf(Place(Caster(quake, 1), 3, 2)), TeamOf(Place(TestUnits.Turret(), 3, 3), Place(TestUnits.Turret(), 4, 3), Place(TestUnits.Turret(), 0, 5)));

            Assert.That(ReachedAtFirstCast(result, BattleEventType.StatusApplied), Is.EquivalentTo(new[] { 1, 2 }));
        }

        [Test]
        public void ASelfAreaMoveWaitsWhileNoEnemyIsInReach()
        {
            var quake = new AbilityDefinition("Quake", AbilityTargeting.Self, AbilityEffect.Damage(DamageType.Physical, 5, 1));
            BattleResult result = Fight(TeamOf(Place(Caster(quake), 3, 0)), TeamOf(Place(TestUnits.Turret(), 3, 5)));

            Assert.That(EventsOf(result, BattleEventType.Cast, 0), Is.Empty);
        }

        [Test]
        public void ARowShieldReachesEveryAllyInTheCastersRowOnly()
        {
            var bastion = new AbilityDefinition("Bastion", AbilityTargeting.SelfAndRowAllies, AbilityEffect.Shield(5));
            BattleResult result = Fight(
                TeamOf(Place(Caster(bastion), 3, 0), Place(TestUnits.Turret(), 0, 0), Place(TestUnits.Turret(), 6, 0), Place(TestUnits.Turret(), 3, 1)),
                TeamOf(Place(TestUnits.Turret(), 3, 5)));

            Assert.That(ReachedAtFirstCast(result, BattleEventType.ShieldApplied), Is.EquivalentTo(new[] { 0, 1, 2 }));
        }

        [Test]
        public void ALaneShieldReachesEveryAllyInTheCastersLaneOnly()
        {
            var phalanx = new AbilityDefinition("Phalanx", AbilityTargeting.SelfAndLaneAllies, AbilityEffect.Shield(5));
            BattleResult result = Fight(
                TeamOf(Place(Caster(phalanx), 3, 0), Place(TestUnits.Turret(), 3, 1), Place(TestUnits.Turret(), 3, 2), Place(TestUnits.Turret(), 4, 0)),
                TeamOf(Place(TestUnits.Turret(), 0, 5)));

            Assert.That(ReachedAtFirstCast(result, BattleEventType.ShieldApplied), Is.EquivalentTo(new[] { 0, 1, 2 }));
        }

        [Test]
        public void ABackRowAllyTargetingPicksTheHurtAllyInTheBackRowFirst()
        {
            var plain = new AbilityDefinition("Blessing", AbilityTargeting.MostHurtAlly, AbilityEffect.Shield(5));
            var watchful = new AbilityDefinition("Watchful", AbilityTargeting.MostHurtBackRowAlly, AbilityEffect.Shield(5));
            TeamSetup Allies(AbilityDefinition ability) => TeamOf(Place(Caster(ability), 6, 1), Hurt(3, 2), Hurt(0, 0));

            Assert.That(ReachedAtFirstCast(Fight(Allies(plain), TeamOf(Place(TestUnits.Turret(), 6, 5))), BattleEventType.ShieldApplied), Is.EqualTo(new[] { 1 }));
            Assert.That(ReachedAtFirstCast(Fight(Allies(watchful), TeamOf(Place(TestUnits.Turret(), 6, 5))), BattleEventType.ShieldApplied), Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void TheTwoAllyTargetingShieldsTheHurtBackRowAllyAndTheMostHurtAllyOnceEach()
        {
            var watchful = new AbilityDefinition("Watchful", AbilityTargeting.MostHurtBackRowAndMostHurtAlly, AbilityEffect.Shield(5));
            BattleResult two = Fight(TeamOf(Place(Caster(watchful), 6, 1), Hurt(3, 2), Hurt(0, 0)), TeamOf(Place(TestUnits.Turret(), 6, 5)));
            BattleResult same = Fight(TeamOf(Place(Caster(watchful), 6, 1), Place(TestUnits.Turret(), 3, 2), Hurt(0, 0)), TeamOf(Place(TestUnits.Turret(), 6, 5)));

            Assert.That(ReachedAtFirstCast(two, BattleEventType.ShieldApplied), Is.EquivalentTo(new[] { 1, 2 }));
            Assert.That(ReachedAtFirstCast(same, BattleEventType.ShieldApplied), Is.EqualTo(new[] { 2 }), "the same ally is shielded once");
        }

        [Test]
        public void AHealRadiusAlsoReachesTheAlliesNextToTheTarget()
        {
            var circle = new AbilityDefinition("Circle", AbilityTargeting.MostHurtAlly, AbilityEffect.Shield(5, 1));
            BattleResult result = Fight(
                TeamOf(Place(Caster(circle), 6, 2), Hurt(3, 1), Place(TestUnits.Turret(), 3, 0), Place(TestUnits.Turret(), 0, 0)),
                TeamOf(Place(TestUnits.Turret(), 6, 5)));

            Assert.That(ReachedAtFirstCast(result, BattleEventType.ShieldApplied), Is.EquivalentTo(new[] { 1, 2 }));
        }

        [Test]
        public void EnemyAreaCasterGoesToTheEnemyWhoseMoveHitsAnAreaBeforeTheBackLine()
        {
            var choke = new AbilityDefinition("Choke", AbilityTargeting.EnemyAreaCaster, AbilityEffect.Root(20));
            var blast = new AbilityDefinition("Blast", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 5, area: AbilityArea.Lane));
            BattleResult result = Fight(TeamOf(Place(Caster(choke), 3, 0)), TeamOf(Place(Caster(blast), 3, 3), Place(TestUnits.Turret(), 2, 5)));
            BattleResult none = Fight(TeamOf(Place(Caster(choke), 3, 0)), TeamOf(Place(TestUnits.Turret(), 3, 3), Place(TestUnits.Turret(), 2, 5)));

            Assert.That(EventsOf(result, BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(1));
            Assert.That(EventsOf(none, BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(2), "none: the back line");
        }

        [Test]
        public void ABrokenShieldWithTheStunRiderStunsTheEnemyThatBrokeIt()
        {
            var sanctuary = new AbilityDefinition("Sanctuary", AbilityTargeting.SelfAndAdjacentAllies, AbilityEffect.Shield(5));
            TeamSetup Enemies() => TeamOf(Place(TestUnits.Turret(attackDamage: 50), 3, 5));

            BattleResult rider = Fight(TeamOf(Place(Caster(sanctuary.WithRider(AbilityRider.ShieldBreakStun, 20)), 3, 0)), Enemies());
            BattleResult plain = Fight(TeamOf(Place(Caster(sanctuary), 3, 0)), Enemies());

            bool Stunned(BattleResult result) => EventsOf(result, BattleEventType.StatusApplied, 1).Any(e => e.OtherUnitId == 0 && e.Status == StatusKind.Stun);
            Assert.That(Stunned(rider), Is.True);
            Assert.That(Stunned(plain), Is.False);
        }

        [Test]
        public void TheQuickeningRiderHastesTheHealedAllyForThreeSeconds()
        {
            var mend = new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(500));
            TeamSetup Allies(AbilityDefinition ability) => TeamOf(Place(Caster(ability), 6, 0), Hurt(3, 0));

            BattleResult quickening = Fight(Allies(mend.WithRider(AbilityRider.Quickening, 0)), TeamOf(Place(TestUnits.Turret(), 0, 5)));
            BattleResult plain = Fight(Allies(mend), TeamOf(Place(TestUnits.Turret(), 0, 5)));

            int castTick = EventsOf(quickening, BattleEventType.Cast, 0).First().Tick;
            BattleEvent haste = EventsOf(quickening, BattleEventType.StatusApplied, 1).Single(e => e.Tick == castTick);
            Assert.That(haste.Status, Is.EqualTo(StatusKind.Haste));
            Assert.That(haste.Amount, Is.EqualTo(SimulationRules.QUICKENING_HASTE_TICKS));
            Assert.That(haste.OtherUnitId, Is.EqualTo(0));
            Assert.That(ReachedAtFirstCast(quickening, BattleEventType.ShieldApplied), Is.Empty, "no shield from the rider any more");
            Assert.That(ReachedAtFirstCast(plain, BattleEventType.StatusApplied), Is.Empty);
        }
    }
}
