using System;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// The 10 passive second upgrades (step 5j.2 H3a), each against its branch's passive: the upgrade keeps the branch's rule and
    /// adds its own. Units shoot from where they stand unless a test needs a melee unit.
    /// </summary>
    public class PassiveUpgradeRuleTests
    {
        private const int BIG_HP = TestUnits.BIG_HP;
        private const int THORNS = 14;
        private const int WARD = 200;

        /// <summary>A unit with the passive that never dies; it shoots across the board unless given a range.</summary>
        private static UnitDefinition Holder(UnitPassive passive, int attackDamage = 1, int attackRange = 6, int passiveAmount = 0)
        {
            return new UnitDefinition(passive.ToString(), BIG_HP, attackDamage, attackRange: attackRange, critEvery: 0, passive: passive, passiveAmount: passiveAmount);
        }

        private static UnitDefinition Caster(string name, AbilityDefinition ability, int maxHp = BIG_HP, int maxMana = 10)
        {
            return new UnitDefinition(name, maxHp, 1, attackRange: 6, critEvery: 0, maxMana: maxMana, ability: ability);
        }

        /// <summary>An enemy whose move hits the unit in its foes' back row for 50.</summary>
        private static UnitDefinition BackRowSniper()
        {
            return Caster("Sniper", new AbilityDefinition("Snipe", AbilityTargeting.EnemyBackline, AbilityEffect.Damage(DamageType.Physical, 50)));
        }

        /// <summary>An enemy whose move swaps cells with the unit in its foes' back row, so it then stands there.</summary>
        private static UnitDefinition Swapper()
        {
            return Caster("Swapper", new AbilityDefinition("Swap", AbilityTargeting.EnemyBackline, AbilityEffect.Swap(), AbilityEffect.Damage(DamageType.Physical, 5)));
        }

        private static UnitDefinition Brute(int attackRange = 6)
        {
            return new UnitDefinition("Brute", BIG_HP, 1000, attackRange: attackRange, critEvery: 0);
        }

        private static int CountStatus(BattleResult result, int unitId, int sourceId, StatusKind kind)
        {
            return EventsOf(result, BattleEventType.StatusApplied, unitId).Count(e => e.OtherUnitId == sourceId && e.Status == kind);
        }

        private static bool IsNextTo(Cell a, Cell b)
        {
            return Math.Max(Math.Abs(a.Column - b.Column), Math.Abs(a.Row - b.Row)) <= 1;
        }

        // ---- Shieldbearer ----

        // The guard (unit 0) stands in its lane with an ally (unit 1) behind it in the back row; the sniper hits that ally.
        private static bool GuardedTheBackRow(UnitPassive passive)
        {
            BattleResult result = Fight(TeamOf(Place(Holder(passive), 3, 1), Place(TestUnits.Turret(), 3, 0)), TeamOf(Place(BackRowSniper(), 6, 5)));
            return EventsOf(result, BattleEventType.Guarded, 0).Any(e => e.OtherUnitId == 1);
        }

        [Test]
        public void AnInterceptStillGuardsItsBackRow()
        {
            Assert.That(GuardedTheBackRow(UnitPassive.Sentinel), Is.True);
            Assert.That(GuardedTheBackRow(UnitPassive.Intercept), Is.True);
        }

        [Test]
        public void AnInterceptStepsNextToTheEnemyThatReachesItsBackRow()
        {
            // The swapper (unit 2) trades cells with the decoy (unit 1) at (0, 0), so it stands in the guard's back row.
            BattleResult Run(UnitPassive passive) => Fight(TeamOf(Place(Holder(passive), 6, 2), Place(TestUnits.Turret(), 0, 0)), TeamOf(Place(Swapper(), 0, 4)));

            // A later swap may trade cells with the guard itself: only a step it chose counts.
            Assert.That(EventsOf(Run(UnitPassive.Sentinel), BattleEventType.Moved, 0).Where(e => !e.IsForced), Is.Empty);
            BattleResult intercept = Run(UnitPassive.Intercept);
            BattleEvent arrival = EventsOf(intercept, BattleEventType.Moved, 2).First();
            BattleEvent step = EventsOf(intercept, BattleEventType.Moved, 0).First(e => !e.IsForced);
            Assert.AreEqual(new Cell(0, 0), arrival.To);
            Assert.AreEqual(arrival.Tick, step.Tick, "it steps the tick the enemy arrives");
            Assert.That(IsNextTo(step.To, arrival.To), Is.True, "it steps into a cell next to the enemy");
        }

        [Test]
        public void AStandFastStillGuardsTheAllyBehindIt()
        {
            Assert.That(GuardedTheBackRow(UnitPassive.Bulwark), Is.True);
            Assert.That(GuardedTheBackRow(UnitPassive.StandFast), Is.True);
        }

        [Test]
        public void AStandFastCantBeStunnedWhileAnAllyStandsBehindItInItsLane()
        {
            // The stunner shoots the guard (unit 0, nearest); the ally (unit 1) stands behind it in its lane, or in the next lane.
            int Stuns(UnitPassive passive, int allyColumn)
            {
                var stunner = Caster("Stunner", new AbilityDefinition("Stun", AbilityTargeting.CurrentTarget, AbilityEffect.Stun(20)));
                BattleResult result = Fight(TeamOf(Place(Holder(passive), 3, 2), Place(TestUnits.Turret(), allyColumn, 0)), TeamOf(Place(stunner, 3, 5)));
                return CountStatus(result, 0, 2, StatusKind.Stun);
            }

            Assert.That(Stuns(UnitPassive.Bulwark, 3), Is.GreaterThan(0));
            Assert.That(Stuns(UnitPassive.StandFast, 3), Is.EqualTo(0), "immune while the ally stands behind it");
            Assert.That(Stuns(UnitPassive.StandFast, 4), Is.GreaterThan(0), "no ally behind it in its lane: no immunity");
        }

        // ---- High Priest ----

        // The brute (unit 3) kills the front ally (unit 1), then the back-row ally (unit 2); the priest (unit 0) stands far off.
        private static BattleResult RebukeFight(UnitPassive passive)
        {
            return Fight(TeamOf(Place(Holder(passive, passiveAmount: WARD), 6, 0), Place(TestUnits.Turret(100), 0, 2), Place(TestUnits.Turret(100), 0, 0)),
                TeamOf(Place(Brute(), 0, 3)));
        }

        [Test]
        public void ASpiritRebukeStillKeepsItsWardForTheBackRow()
        {
            Assert.That(EventsOf(RebukeFight(UnitPassive.GuardianSpirit), BattleEventType.Saved).Select(e => e.UnitId), Is.EqualTo(new[] { 2 }));
            Assert.That(EventsOf(RebukeFight(UnitPassive.SpiritRebuke), BattleEventType.Saved).Select(e => e.UnitId), Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void ASpiritRebukeCharmsAndPushesBackTheEnemyWhoseBlowItStopped()
        {
            BattleResult spirit = RebukeFight(UnitPassive.GuardianSpirit);
            Assert.That(CountStatus(spirit, 3, 0, StatusKind.Charm), Is.EqualTo(0));
            Assert.That(EventsOf(spirit, BattleEventType.Moved, 3).Where(e => e.IsForced), Is.Empty);

            BattleResult rebuke = RebukeFight(UnitPassive.SpiritRebuke);
            int savedTick = EventsOf(rebuke, BattleEventType.Saved).Single().Tick;
            BattleEvent charm = EventsOf(rebuke, BattleEventType.StatusApplied, 3).Single(e => e.OtherUnitId == 0 && e.Status == StatusKind.Charm);
            Assert.AreEqual(savedTick, charm.Tick);
            Assert.AreEqual(SimulationRules.SPIRIT_REBUKE_CHARM_TICKS, charm.Amount);
            BattleEvent push = EventsOf(rebuke, BattleEventType.Moved, 3).Single(e => e.IsForced);
            Assert.AreEqual(new Cell(0, 4), push.To, "pushed 1 cell back");
        }

        // The frail caster (unit 1) stands next to the priest (unit 0); the brute's blows would kill it.
        private static BattleResult RitesFight(UnitPassive passive)
        {
            var bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 5));
            return Fight(TeamOf(Place(Holder(passive, passiveAmount: WARD), 3, 0), Place(Caster("Frail", bolt, 100, 1000), 3, 1)), TeamOf(Place(Brute(), 3, 5)));
        }

        [Test]
        public void ALastRitesStillWardsEachAllyNextToIt()
        {
            int Saves(UnitPassive passive) => EventsOf(RitesFight(passive), BattleEventType.Saved, 1).Count;

            Assert.That(Saves(UnitPassive.MartyrsGrace), Is.EqualTo(2));
            Assert.That(Saves(UnitPassive.LastRites), Is.EqualTo(2));
        }

        [Test]
        public void ALastRitesFillsTheSavedAllysManaSoItCasts()
        {
            Assert.That(EventsOf(RitesFight(UnitPassive.MartyrsGrace), BattleEventType.Cast, 1), Is.Empty);

            BattleResult rites = RitesFight(UnitPassive.LastRites);
            int savedTick = EventsOf(rites, BattleEventType.Saved, 1).First().Tick;
            Assert.That(EventsOf(rites, BattleEventType.ManaChanged, 1).Any(e => e.Tick == savedTick && e.Amount == 1000), Is.True);
            Assert.That(EventsOf(rites, BattleEventType.Cast, 1), Is.Not.Empty);
        }

        // ---- Bramblekin ----

        [Test]
        public void PoisonBarbsHitARangedAttackerAndWitherIt()
        {
            BattleResult Run(UnitPassive passive) => Fight(TeamOf(Place(Holder(passive, passiveAmount: THORNS), 3, 2)), TeamOf(Place(TestUnits.Turret(), 3, 5)));

            Assert.That(CountStatus(Run(UnitPassive.BrambleHide), 1, 0, StatusKind.Wither), Is.EqualTo(0));
            BattleResult barbs = Run(UnitPassive.PoisonBarbs);
            Assert.That(EventsOf(barbs, BattleEventType.Damaged, 1).Any(e => e.IsThorns && e.OtherUnitId == 0 && e.Amount == THORNS), Is.True, "its Thorns still hit a ranged attacker");
            BattleEvent wither = EventsOf(barbs, BattleEventType.StatusApplied, 1).First(e => e.OtherUnitId == 0 && e.Status == StatusKind.Wither);
            Assert.AreEqual(SimulationRules.POISON_BARBS_WITHER_TICKS, wither.Amount);
        }

        // The bramble (unit 0) stands next to the ally (unit 1) the brawler (unit 2) attacks.
        private static BattleResult ThicketFight(UnitPassive passive)
        {
            var brawler = new UnitDefinition("Brawler", BIG_HP, 1, critEvery: 0);
            return Fight(TeamOf(Place(Holder(passive, passiveAmount: THORNS), 4, 2), Place(TestUnits.Turret(), 3, 2)), TeamOf(Place(brawler, 3, 3)));
        }

        [Test]
        public void ASnaringThicketRootsAnEnemyEveryThirdTimeItSetsOffItsThorns()
        {
            Assert.That(CountStatus(ThicketFight(UnitPassive.Thicket), 2, 0, StatusKind.Root), Is.EqualTo(0));

            BattleResult snaring = ThicketFight(UnitPassive.SnaringThicket);
            int[] thornsTicks = EventsOf(snaring, BattleEventType.Damaged, 2).Where(e => e.IsThorns && e.OtherUnitId == 0).Select(e => e.Tick).ToArray();
            int[] rootTicks = EventsOf(snaring, BattleEventType.StatusApplied, 2).Where(e => e.OtherUnitId == 0 && e.Status == StatusKind.Root).Select(e => e.Tick).ToArray();
            Assert.That(thornsTicks.Length, Is.GreaterThanOrEqualTo(6), "the covered ally's Thorns still hit the brawler");
            Assert.AreEqual(thornsTicks.Length / SimulationRules.SNARING_THICKET_EVERY, rootTicks.Length, "the count starts again after each root");
            Assert.AreEqual(thornsTicks[2], rootTicks[0], "rooted on the 3rd");
            Assert.AreEqual(thornsTicks[5], rootTicks[1], "and again on the 6th");
        }

        // ---- Frostcaller ----

        [Test]
        public void AnIceArmorBurstsForEachNewEnemyAndShieldsItselfEachTime()
        {
            BattleResult Run(UnitPassive passive) => Fight(TeamOf(Place(Holder(passive), 3, 0)), TeamOf(Place(Walker(10), 3, 3), Place(Walker(40), 5, 5)));
            int BurstTicks(BattleResult result) => EventsOf(result, BattleEventType.StatusApplied).Where(e => e.OtherUnitId == 0 && e.Status == StatusKind.Freeze).Select(e => e.Tick).Distinct().Count();

            BattleResult permafrost = Run(UnitPassive.Permafrost);
            Assert.That(EventsOf(permafrost, BattleEventType.ShieldApplied, 0), Is.Empty);
            BattleResult iceArmor = Run(UnitPassive.IceArmor);
            Assert.That(BurstTicks(iceArmor), Is.EqualTo(2), "it still bursts for each new enemy");
            int[] shields = EventsOf(iceArmor, BattleEventType.ShieldApplied, 0).Where(e => e.OtherUnitId == 0).Select(e => e.Amount).ToArray();
            Assert.That(shields, Is.EqualTo(new[] { BIG_HP * SimulationRules.ICE_ARMOR_SHIELD_PERCENT / 100, BIG_HP * SimulationRules.ICE_ARMOR_SHIELD_PERCENT / 100 }));
        }

        private static UnitDefinition Walker(int moveInterval)
        {
            return new UnitDefinition("Walker", BIG_HP, 1, moveInterval: moveInterval, critEvery: 0);
        }

        // The frostcaller (unit 0) at (0, 2) and a frail ally (unit 1) at (5, 2); the walker (unit 2) stands next to the frostcaller,
        // the brute (unit 3) shoots the ally from afar.
        private static BattleResult ColdSnapFight(UnitPassive passive)
        {
            return Fight(TeamOf(Place(Holder(passive), 0, 2), Place(TestUnits.Turret(100), 5, 2)), TeamOf(Place(Walker(10), 0, 3), Place(Brute(), 5, 5)));
        }

        [Test]
        public void AColdSnapBurstsAgainWhenAnAllyInItsRowFalls()
        {
            Assert.That(CountStatus(ColdSnapFight(UnitPassive.GlacialWall), 2, 0, StatusKind.Freeze), Is.EqualTo(1), "a Glacial Wall bursts once a fight");
            BattleResult coldSnap = ColdSnapFight(UnitPassive.ColdSnap);
            Assert.That(CountStatus(coldSnap, 2, 0, StatusKind.Freeze), Is.EqualTo(2));
            int fellTick = EventsOf(coldSnap, BattleEventType.Died, 1).Single().Tick;
            Assert.That(EventsOf(coldSnap, BattleEventType.StatusApplied, 2).Last(e => e.OtherUnitId == 0 && e.Status == StatusKind.Freeze).Tick, Is.EqualTo(fellTick));
        }

        // ---- Sharpshooter ----

        // The sharpshooter (unit 0) can hit the weak enemy (unit 2) and, once the swapper (unit 3) trades cells with the decoy
        // (unit 1), the swapper standing in its team's back row.
        private static BattleResult BackRowWatchFight(UnitPassive passive)
        {
            return Fight(TeamOf(Place(Holder(passive, 10, 5), 3, 1), Place(TestUnits.Turret(), 0, 0)), TeamOf(Place(TestUnits.Turret(5000), 3, 3), Place(Swapper(), 0, 4)));
        }

        [Test]
        public void AKnockbackShotPushesTheEnemyItHitsInItsBackRow()
        {
            Assert.That(EventsOf(BackRowWatchFight(UnitPassive.Overwatch), BattleEventType.Moved, 3).Where(e => e.IsForced), Is.Empty);

            BattleResult knockback = BackRowWatchFight(UnitPassive.KnockbackShot);
            Assert.That(EventsOf(knockback, BattleEventType.Attacked, 0).Any(e => e.OtherUnitId == 3), Is.True, "it still shoots the enemy in its back row first");
            BattleEvent push = EventsOf(knockback, BattleEventType.Moved, 3).First(e => e.IsForced);
            Assert.AreEqual(new Cell(0, 0), push.From);
            Assert.AreEqual(new Cell(0, 1), push.To);
        }

        // The sharpshooter (unit 0, range 2) can only reach the target (unit 2) at the end of its lane, as a Spotter. The chipper
        // (unit 1) hits the target once for the given damage, then waits 10 s; a warding priest (unit 3) may stand by the target.
        private static BattleResult ExecuteFight(UnitPassive passive, int chip, bool warded = false)
        {
            var chipper = new UnitDefinition("Chipper", BIG_HP, chip, attackRange: 6, attackInterval: 200, critEvery: 0);
            UnitPlacement target = Place(TestUnits.Turret(1000), 1, 5);
            TeamSetup enemies = warded ? TeamOf(target, Place(Holder(UnitPassive.DeathWard, passiveAmount: WARD), 6, 5)) : TeamOf(target);
            return Fight(TeamOf(Place(Holder(passive, attackRange: 2), 1, 0), Place(chipper, 0, 0)), enemies);
        }

        private static int FellTick(BattleResult result)
        {
            return EventsOf(result, BattleEventType.Died, 2).Select(e => e.Tick).DefaultIfEmpty(int.MaxValue).Single();
        }

        [Test]
        public void AnExecuteFellsAnEnemyInItsLaneBelow15PercentHp()
        {
            Assert.That(FellTick(ExecuteFight(UnitPassive.Spotter, 900)), Is.GreaterThanOrEqualTo(200), "a Spotter's shots don't finish it");

            BattleResult execute = ExecuteFight(UnitPassive.Execute, 900);
            BattleEvent finishing = EventsOf(execute, BattleEventType.Damaged, 2).Single(e => e.OtherUnitId == 0 && e.IsExecute && e.Amount > 2);
            Assert.That(FellTick(execute), Is.EqualTo(finishing.Tick), "the shot below 15% HP fells it");
            Assert.That(finishing.Tick, Is.LessThan(200));
        }

        [Test]
        public void AnExecuteWaitsUntilTheEnemyIsBelow15PercentHp()
        {
            // At 20% HP the sharpshooter's 2-damage shots can't bring it below 15% before the chipper hits again.
            BattleResult result = ExecuteFight(UnitPassive.Execute, 800);
            Assert.That(EventsOf(result, BattleEventType.Damaged, 2).Where(e => e.OtherUnitId == 0 && e.Amount > 2), Is.Empty);
        }

        [Test]
        public void ADeathWardStillSavesAnEnemyFromAnExecute()
        {
            BattleResult result = ExecuteFight(UnitPassive.Execute, 900, warded: true);
            BattleEvent finishing = EventsOf(result, BattleEventType.Damaged, 2).First(e => e.OtherUnitId == 0 && e.IsExecute && e.Amount > 2);
            BattleEvent saved = EventsOf(result, BattleEventType.Saved, 2).Single();
            Assert.AreEqual(finishing.Tick, saved.Tick);
            Assert.AreEqual(3, saved.OtherUnitId);
            Assert.That(FellTick(result), Is.GreaterThan(finishing.Tick));
        }
    }
}
