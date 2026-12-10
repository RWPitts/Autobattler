using System;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// The 8 passive second upgrades of the Berserker, Raider, Cutpurse and Backstabber (step 5j.2 H3b), each against its branch's
    /// passive: the upgrade keeps the branch's rule and adds its own. Units shoot from where they stand unless a test needs a melee unit.
    /// </summary>
    public class MeleePassiveUpgradeRuleTests
    {
        private const int BIG_HP = TestUnits.BIG_HP;
        private const int NEVER_FULL = 100000;
        private const int HEAL = 40;

        /// <summary>A unit with the passive; it shoots across the board unless given a range.</summary>
        private static UnitDefinition Holder(UnitPassive passive, int attackDamage = 1, int attackRange = 6, int maxHp = BIG_HP)
        {
            return new UnitDefinition(passive.ToString(), maxHp, attackDamage, attackRange: attackRange, critEvery: 0, passive: passive);
        }

        private static UnitPlacement Hurt(UnitDefinition definition, int column, int row)
        {
            return new UnitPlacement(definition, 1, new Cell(column, row)).StartingAtHalfHp();
        }

        private static UnitDefinition Caster(string name, AbilityDefinition ability)
        {
            return new UnitDefinition(name, BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: 10, ability: ability);
        }

        private static UnitDefinition Mender()
        {
            var mend = new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(HEAL));
            return Caster("Mender", mend);
        }

        private static int CountStatus(BattleResult result, int unitId, int sourceId, StatusKind kind)
        {
            return EventsOf(result, BattleEventType.StatusApplied, unitId).Count(e => e.OtherUnitId == sourceId && e.Status == kind);
        }

        private static int[] StatusedBy(BattleResult result, int sourceId, StatusKind kind)
        {
            return EventsOf(result, BattleEventType.StatusApplied).Where(e => e.OtherUnitId == sourceId && e.Status == kind).Select(e => e.UnitId).Distinct().OrderBy(id => id).ToArray();
        }

        private static bool IsNextTo(Cell a, Cell b)
        {
            return Math.Max(Math.Abs(a.Column - b.Column), Math.Abs(a.Row - b.Row)) <= 1;
        }

        // ---- Berserker (1001 HP, so a half-HP start is below half and it rages from the start) ----

        private static UnitDefinition Berserker(UnitPassive passive, int attackDamage = 1)
        {
            return Holder(passive, attackDamage, maxHp: 1001);
        }

        [Test]
        public void ARecklessLeapStillIgnoresHalfTheTargetsArmorWhileRaging()
        {
            int FirstHit(UnitPassive passive)
            {
                BattleResult result = Fight(TeamOf(Hurt(Berserker(passive, 100), 3, 2)), TeamOf(Place(TestUnits.Turret(armor: 100), 3, 5)));
                return EventsOf(result, BattleEventType.Damaged, 1).First(e => e.OtherUnitId == 0).Amount;
            }

            Assert.That(FirstHit(UnitPassive.RecklessLeap), Is.GreaterThan(FirstHit(UnitPassive.Rage)));
        }

        [Test]
        public void ARecklessLeapLeapsNextToTheLowestHpEnemyWhenItsRageStarts()
        {
            // The weak enemy (unit 2) stands at (6, 4), far from the Berserker (unit 0) at (3, 1); unit 1 is a sturdy enemy.
            BattleResult Run(UnitPassive passive) => Fight(TeamOf(Hurt(Berserker(passive), 3, 1)), TeamOf(Place(TestUnits.Turret(), 3, 5), Place(TestUnits.Turret(500), 6, 4)));

            Assert.That(EventsOf(Run(UnitPassive.BloodFrenzy), BattleEventType.Moved, 0), Is.Empty);
            BattleResult leap = Run(UnitPassive.RecklessLeap);
            BattleEvent rage = EventsOf(leap, BattleEventType.RageStarted, 0).First();
            BattleEvent landing = EventsOf(leap, BattleEventType.Moved, 0).First();
            Assert.AreEqual(rage.Tick, landing.Tick, "it leaps as its rage starts");
            Assert.That(IsNextTo(landing.To, new Cell(6, 4)), Is.True, "it lands next to the lowest-HP enemy");
        }

        [Test]
        public void ARecklessLeapStaysWhenNoCellNextToTheEnemyIsFree()
        {
            // The weak enemy (unit 1) stands in the corner (6, 5), walled in by 3 sturdy enemies.
            BattleResult result = Fight(TeamOf(Hurt(Berserker(UnitPassive.RecklessLeap), 3, 1)),
                TeamOf(Place(TestUnits.Turret(500), 6, 5), Place(TestUnits.Turret(), 5, 5), Place(TestUnits.Turret(), 5, 4), Place(TestUnits.Turret(), 6, 4)));

            Assert.That(EventsOf(result, BattleEventType.RageStarted, 0), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.Moved, 0), Is.Empty);
        }

        // The Berserker (unit 0) at (3, 1) with an ally (unit 1) next to it; the enemy binder (unit 2) stuns and roots their whole row.
        private static BattleResult TranceFight(UnitPassive passive, bool hurt = true)
        {
            var bind = new AbilityDefinition("Bind", AbilityTargeting.CurrentTarget, AbilityEffect.Stun(20, area: AbilityArea.Row), AbilityEffect.Root(20, area: AbilityArea.Row));
            UnitPlacement berserker = hurt ? Hurt(Berserker(passive), 3, 1) : Place(Berserker(passive), 3, 1);
            return Fight(TeamOf(berserker, Place(TestUnits.Turret(), 4, 1)), TeamOf(Place(Caster("Binder", bind), 3, 5)));
        }

        /// <summary>The statuses of a kind the binder (unit 2) put on the unit before the given tick.</summary>
        private static int BoundBefore(BattleResult result, int unitId, StatusKind kind, int tick)
        {
            return EventsOf(result, BattleEventType.StatusApplied, unitId).Count(e => e.OtherUnitId == 2 && e.Status == kind && e.Tick < tick);
        }

        /// <summary>The tick the first event of the type is told for unit 0 (late in the fight sudden death starts a rage, or ends it with a fall), else after the fight.</summary>
        private static int FirstTick(BattleResult result, BattleEventType type)
        {
            return EventsOf(result, type, 0).Select(e => e.Tick).DefaultIfEmpty(int.MaxValue).First();
        }

        [Test]
        public void ABattleTranceStillMakesTheAllyNextToItRage()
        {
            Assert.That(EventsOf(TranceFight(UnitPassive.BattleTrance), BattleEventType.RageStarted, 1), Is.Not.Empty);
        }

        [Test]
        public void ABattleTranceAndTheAllyItSetRagingCantBeStunnedOrRootedWhileRaging()
        {
            BattleResult warCry = TranceFight(UnitPassive.WarCry);
            BattleResult trance = TranceFight(UnitPassive.BattleTrance);
            int RageEnds(BattleResult result) => Math.Min(FirstTick(result, BattleEventType.RageEnded), FirstTick(result, BattleEventType.Died));
            int warCryEnds = RageEnds(warCry);
            int tranceEnds = RageEnds(trance);
            foreach (int unit in new[] { 0, 1 })
            {
                Assert.That(BoundBefore(warCry, unit, StatusKind.Stun, warCryEnds), Is.GreaterThan(0));
                Assert.That(BoundBefore(warCry, unit, StatusKind.Root, warCryEnds), Is.GreaterThan(0));
                Assert.That(BoundBefore(trance, unit, StatusKind.Stun, tranceEnds), Is.EqualTo(0), "unit " + unit);
                Assert.That(BoundBefore(trance, unit, StatusKind.Root, tranceEnds), Is.EqualTo(0), "unit " + unit);
            }
        }

        [Test]
        public void ABattleTranceThatIsNotRagingCanBeStunned()
        {
            BattleResult result = TranceFight(UnitPassive.BattleTrance, hurt: false);

            Assert.That(BoundBefore(result, 0, StatusKind.Stun, FirstTick(result, BattleEventType.RageStarted)), Is.GreaterThan(0));
        }

        // ---- Raider ----

        private static UnitDefinition Raider(UnitPassive passive)
        {
            return new UnitDefinition("Raider", BIG_HP, 20, moveInterval: 9, critEvery: 0, passive: passive);
        }

        // The Raider charges up lane 0 and stops before the turret (unit 1); the enemy mender (unit 2) stands far off.
        private static BattleResult CampFight(UnitPassive passive)
        {
            return Fight(TeamOf(Place(Raider(passive), 1, 0)), TeamOf(Place(TestUnits.Turret(), 0, 4), Place(Mender(), 6, 5)));
        }

        [Test]
        public void ASilentRaidStillGoesForTheHealerAfterItsCharge()
        {
            Assert.That(EventsOf(CampFight(UnitPassive.SilentRaid), BattleEventType.Attacked, 0).First().OtherUnitId, Is.EqualTo(2));
        }

        [Test]
        public void ASilentRaidIsInStealthDuringItsChargeAndFor2sAfter()
        {
            int FirstHitOnRaider(BattleResult result) => EventsOf(result, BattleEventType.Attacked).First(e => e.OtherUnitId == 0).Tick;

            BattleResult raid = CampFight(UnitPassive.RaidTheCamp);
            Assert.That(CountStatus(raid, 0, 0, StatusKind.Stealth), Is.EqualTo(0));
            int raidEnded = EventsOf(raid, BattleEventType.ChargeEnded, 0).Single().Tick;
            Assert.That(FirstHitOnRaider(raid), Is.LessThanOrEqualTo(raidEnded + SimulationRules.SILENT_RAID_STEALTH_TICKS), "without Stealth it is hit in that time");

            BattleResult silent = CampFight(UnitPassive.SilentRaid);
            int started = EventsOf(silent, BattleEventType.ChargeStarted, 0).Single().Tick;
            int ended = EventsOf(silent, BattleEventType.ChargeEnded, 0).Single().Tick;
            BattleEvent[] stealths = EventsOf(silent, BattleEventType.StatusApplied, 0).Where(e => e.Status == StatusKind.Stealth).ToArray();
            Assert.AreEqual(started, stealths.First().Tick, "hidden as the charge starts");
            Assert.AreEqual(ended, stealths.Last().Tick);
            Assert.AreEqual(SimulationRules.SILENT_RAID_STEALTH_TICKS, stealths.Last().Amount, "2 s after the charge");
            Assert.That(FirstHitOnRaider(silent), Is.GreaterThan(ended + SimulationRules.SILENT_RAID_STEALTH_TICKS));
        }

        // The Raider (unit 0) at (2, 1) charges up its own lane; ally 1 stands behind it in that lane, ally 2 in the next lane.
        private static BattleResult BattleChargeFight(UnitPassive passive)
        {
            return Fight(TeamOf(Place(Raider(passive), 2, 1), Place(TestUnits.Turret(), 2, 0), Place(TestUnits.Turret(), 3, 0)),
                TeamOf(Place(TestUnits.Turret(), 2, 5), Place(TestUnits.Turret(), 0, 5)));
        }

        [Test]
        public void ABattleChargeStillChargesDownItsOwnLane()
        {
            Assert.That(EventsOf(BattleChargeFight(UnitPassive.BattleCharge), BattleEventType.ChargeStarted, 0).Single().To.Column, Is.EqualTo(2));
        }

        [Test]
        public void ABattleChargeHastesTheAlliesInItsLaneWhenItCharges()
        {
            Assert.That(StatusedBy(BattleChargeFight(UnitPassive.Spearhead), 0, StatusKind.Haste), Is.Empty);

            BattleResult result = BattleChargeFight(UnitPassive.BattleCharge);
            int started = EventsOf(result, BattleEventType.ChargeStarted, 0).Single().Tick;
            BattleEvent haste = EventsOf(result, BattleEventType.StatusApplied, 1).Single(e => e.OtherUnitId == 0 && e.Status == StatusKind.Haste);
            Assert.AreEqual(started, haste.Tick);
            Assert.AreEqual(SimulationRules.BATTLE_CHARGE_HASTE_TICKS, haste.Amount);
            Assert.That(CountStatus(result, 2, 0, StatusKind.Haste), Is.EqualTo(0), "not the ally in the next lane");
        }

        // ---- Cutpurse ----

        // The thief (unit 0) shoots a caster (unit 1) whose mana bar never fills.
        private static BattleResult SnatchFight(UnitPassive passive)
        {
            var bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 5));
            var caster = new UnitDefinition("Caster", BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: NEVER_FULL, ability: bolt);
            return Fight(TeamOf(Place(Holder(passive), 3, 2)), TeamOf(Place(caster, 3, 5)));
        }

        [Test]
        public void ADistractStillEmptiesTheTargetsManaWithItsFirstHit()
        {
            Assert.That(EventsOf(SnatchFight(UnitPassive.Distract), BattleEventType.ManaChanged, 1).Count(e => e.Amount == 0), Is.EqualTo(1));
        }

        [Test]
        public void ADistractsFirstHitAlsoCharmsTheTarget()
        {
            Assert.That(CountStatus(SnatchFight(UnitPassive.Snatch), 1, 0, StatusKind.Charm), Is.EqualTo(0));

            BattleResult result = SnatchFight(UnitPassive.Distract);
            BattleEvent charm = EventsOf(result, BattleEventType.StatusApplied, 1).Single(e => e.OtherUnitId == 0 && e.Status == StatusKind.Charm);
            Assert.AreEqual(SimulationRules.DISTRACT_CHARM_TICKS, charm.Amount);
            Assert.AreEqual(EventsOf(result, BattleEventType.Damaged, 1).First(e => e.OtherUnitId == 0).Tick, charm.Tick, "with the first hit");
        }

        // The thief (unit 0) stands at (2, 2) next to the hitter (unit 1), which lands the killing blow on the enemy (unit 2).
        private static BattleResult GangUpFight(UnitPassive passive)
        {
            return Fight(TeamOf(Place(Holder(passive), 2, 2), Place(Holder(UnitPassive.None, 100), 3, 2)), TeamOf(Place(TestUnits.Turret(50), 3, 5)));
        }

        private static void AssertStealthWithEachSteal(BattleResult result, int thiefId)
        {
            int[] steals = EventsOf(result, BattleEventType.Pickpocketed, thiefId).Select(e => e.Tick).ToArray();
            BattleEvent[] stealths = EventsOf(result, BattleEventType.StatusApplied, thiefId).Where(e => e.Status == StatusKind.Stealth && e.OtherUnitId == thiefId).ToArray();
            Assert.That(steals, Is.Not.Empty);
            Assert.That(stealths.Select(e => e.Tick), Is.EqualTo(steals), "Stealth with each steal");
            Assert.That(stealths.All(e => e.Amount == SimulationRules.CUT_AND_RUN_STEALTH_TICKS), Is.True);
        }

        [Test]
        public void ACutAndRunStillStealsWhenTheAllyNextToItLandsAKillingBlow()
        {
            Assert.That(EventsOf(GangUpFight(UnitPassive.CutAndRun), BattleEventType.Pickpocketed, 0), Is.Not.Empty);
        }

        [Test]
        public void ACutAndRunSlipsIntoStealthAfterEachSteal()
        {
            Assert.That(CountStatus(GangUpFight(UnitPassive.GangUp), 0, 0, StatusKind.Stealth), Is.EqualTo(0));
            AssertStealthWithEachSteal(GangUpFight(UnitPassive.CutAndRun), 0);

            // Its own killing blow counts too.
            AssertStealthWithEachSteal(Fight(TeamOf(Place(Holder(UnitPassive.CutAndRun, 100), 3, 2)), TeamOf(Place(TestUnits.Turret(50), 3, 5))), 0);
        }

        [Test]
        public void AnEnemyCutAndRunSlipsIntoStealthToo()
        {
            BattleResult result = Fight(TeamOf(Place(TestUnits.Turret(50), 3, 0)), TeamOf(Place(Holder(UnitPassive.CutAndRun, 100), 3, 5)));

            AssertStealthWithEachSteal(result, 1);
        }

        // ---- Backstabber ----

        // The backstabber (unit 0, range 2) shoots unit 2, which attacks the decoy (unit 1) in front of it; the enemy mender
        // (unit 3) heals unit 2.
        private static BattleResult BackstabFight(UnitPassive passive)
        {
            return Fight(TeamOf(Place(Holder(passive, 50, 2), 3, 1), Place(TestUnits.Turret(), 3, 2)), TeamOf(Place(TestUnits.Turret(), 3, 3), Place(Mender(), 6, 5)));
        }

        [Test]
        public void AManaCutStillHalvesTheTargetsHealing()
        {
            Assert.That(EventsOf(BackstabFight(UnitPassive.ManaCut), BattleEventType.Healed, 2).Any(e => e.Amount == HEAL / 2), Is.True);
        }

        [Test]
        public void AManaCutBackstabEmptiesTheTargetsMana()
        {
            // The target (unit 2) casts, so its mana shows; it attacks the decoy (unit 1) in front of it.
            int Emptied(UnitPassive passive)
            {
                var bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 5));
                var caster = new UnitDefinition("Caster", BIG_HP, 1, critEvery: 0, maxMana: NEVER_FULL, ability: bolt);
                BattleResult result = Fight(TeamOf(Place(Holder(passive, 50, 2), 3, 1), Place(TestUnits.Turret(), 3, 2)), TeamOf(Place(caster, 3, 3)));
                Assert.That(EventsOf(result, BattleEventType.Damaged, 2).Any(e => e.OtherUnitId == 0 && e.IsBackstab), Is.True, "it backstabs");
                return EventsOf(result, BattleEventType.ManaChanged, 2).Count(e => e.Amount == 0);
            }

            Assert.That(Emptied(UnitPassive.GuttingStrike), Is.EqualTo(0));
            Assert.That(Emptied(UnitPassive.ManaCut), Is.GreaterThan(0));
        }

        // The backstabber (unit 0) at (1, 0) charges up edge lane 0, where enemies 1 and 2 stand; enemy 3 stands in lane 3.
        private static BattleResult EdgeFight(UnitPassive passive)
        {
            return Fight(TeamOf(Place(Holder(passive, attackRange: 1), 1, 0)),
                TeamOf(Place(TestUnits.Turret(), 0, 4), Place(TestUnits.Turret(), 0, 5), Place(TestUnits.Turret(), 3, 5)));
        }

        [Test]
        public void AnEdgeAmbushStillChargesDownTheNearestEdgeLane()
        {
            Assert.That(EventsOf(EdgeFight(UnitPassive.EdgeAmbush), BattleEventType.ChargeStarted, 0).Single().To.Column, Is.EqualTo(0));
        }

        [Test]
        public void AnEdgeAmbushChillsEveryEnemyInTheEdgeLaneItChargesDown()
        {
            Assert.That(StatusedBy(EdgeFight(UnitPassive.ShadowFlank), 0, StatusKind.Chill), Is.Empty);

            BattleResult result = EdgeFight(UnitPassive.EdgeAmbush);
            int started = EventsOf(result, BattleEventType.ChargeStarted, 0).Single().Tick;
            BattleEvent[] chills = EventsOf(result, BattleEventType.StatusApplied).Where(e => e.OtherUnitId == 0 && e.Status == StatusKind.Chill).ToArray();
            Assert.That(chills.Select(e => e.UnitId).OrderBy(id => id), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(chills.All(e => e.Tick == started && e.Amount == SimulationRules.EDGE_AMBUSH_CHILL_TICKS), Is.True);
        }
    }
}
