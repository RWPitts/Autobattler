using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// The 32 promotion passives of the 8 passive units, one test each, every one against the form it grows from (the base
    /// passive, or the rank-4 passive for a mastery). Units shoot from where they stand unless a test needs a melee unit.
    /// </summary>
    public class PassiveBranchTests
    {
        private const int BIG_HP = TestUnits.BIG_HP;
        private const int NEVER_FULL = 100000;
        private const int HEAL = 40;
        private const int THORNS = 14;
        private const int WARD = 200;

        /// <summary>A unit with the passive that never dies; it shoots across the board unless given a range.</summary>
        private static UnitDefinition Holder(UnitPassive passive, int attackDamage = 1, int attackRange = 6, int maxHp = BIG_HP, int passiveAmount = 0)
        {
            return new UnitDefinition(passive.ToString(), maxHp, attackDamage, attackRange: attackRange, critEvery: 0, passive: passive, passiveAmount: passiveAmount);
        }

        private static UnitDefinition Shooter(int attackDamage = 10, int maxHp = BIG_HP)
        {
            return new UnitDefinition("Shooter", maxHp, attackDamage, attackRange: 6, critEvery: 0);
        }

        private static UnitDefinition Brawler(int attackDamage = 1)
        {
            return new UnitDefinition("Brawler", BIG_HP, attackDamage, critEvery: 0);
        }

        private static UnitDefinition Walker(int moveInterval)
        {
            return new UnitDefinition("Walker", BIG_HP, 1, moveInterval: moveInterval, critEvery: 0);
        }

        private static UnitDefinition Mender()
        {
            var mend = new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(HEAL));
            return new UnitDefinition("Mender", BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: 10, ability: mend);
        }

        private static UnitPlacement Hurt(UnitDefinition definition, int column, int row)
        {
            return new UnitPlacement(definition, 1, new Cell(column, row)).StartingAtHalfHp();
        }

        private static int[] StatusedBy(BattleResult result, int sourceId, StatusKind kind)
        {
            return EventsOf(result, BattleEventType.StatusApplied).Where(e => e.OtherUnitId == sourceId && e.Status == kind).Select(e => e.UnitId).Distinct().OrderBy(id => id).ToArray();
        }

        private static bool TookThornsFrom(BattleResult result, int victimId, int thornsId)
        {
            return EventsOf(result, BattleEventType.Damaged, victimId).Any(e => e.IsThorns && e.OtherUnitId == thornsId);
        }

        // ---- Backstabber ----

        // The backstabber (unit 0, range 2) shoots unit 2, which attacks the decoy (unit 1) in front of it; an enemy mender
        // (unit 3) heals the most hurt of unit 2 and the wounded unit 4 next to it.
        private static BattleResult BackstabFight(UnitPassive passive, int lane = 3, bool woundedNeighbour = false)
        {
            UnitPlacement[] enemies = woundedNeighbour
                ? new[] { Place(TestUnits.Turret(), lane, 3), Place(Mender(), 6, 5), Hurt(TestUnits.Turret(), lane + 1, 3) }
                : new[] { Place(TestUnits.Turret(), lane, 3), Place(Mender(), 6, 5) };
            return Fight(TeamOf(Place(Holder(passive, 50, 2), lane, 1), Place(TestUnits.Turret(), lane, 2)), TeamOf(enemies));
        }

        private static bool HealedByHalf(BattleResult result, int unitId)
        {
            return EventsOf(result, BattleEventType.Healed, unitId).Any(e => e.Amount == HEAL / 2);
        }

        [Test]
        public void AGuttingStrikeBackstabHalvesTheTargetsHealing()
        {
            Assert.That(HealedByHalf(BackstabFight(UnitPassive.Backstab), 2), Is.False);
            Assert.That(HealedByHalf(BackstabFight(UnitPassive.GuttingStrike), 2), Is.True);
        }

        [Test]
        public void AFesteringWoundAlsoHalvesTheHealingOfTheEnemiesNextToTheTarget()
        {
            Assert.That(HealedByHalf(BackstabFight(UnitPassive.GuttingStrike, woundedNeighbour: true), 4), Is.False);
            Assert.That(HealedByHalf(BackstabFight(UnitPassive.FesteringWound, woundedNeighbour: true), 4), Is.True);
        }

        [Test]
        public void AShadowFlankChargesDownTheNearestEdgeLane()
        {
            bool Charged(UnitPassive passive) => EventsOf(Fight(TeamOf(Place(Holder(passive, attackRange: 1), 2, 0)), TeamOf(Place(TestUnits.Turret(), 3, 5))), BattleEventType.ChargeStarted, 0).Any();

            Assert.That(Charged(UnitPassive.Backstab), Is.False);
            Assert.That(Charged(UnitPassive.ShadowFlank), Is.True);
        }

        [Test]
        public void AnAmbushStrikesFirstBackstabStunsTheTargetOnce()
        {
            // In the edge lane, so the charge has nowhere to go.
            Assert.That(StatusedBy(BackstabFight(UnitPassive.ShadowFlank, 0), 0, StatusKind.Stun), Is.Empty);
            BattleResult ambush = BackstabFight(UnitPassive.AmbushStrike, 0);
            Assert.That(EventsOf(ambush, BattleEventType.StatusApplied, 2).Count(e => e.OtherUnitId == 0 && e.Status == StatusKind.Stun), Is.EqualTo(1));
        }

        // ---- Berserker (1001 HP, so a half-HP start is below half and it rages from the start) ----

        private static UnitDefinition Berserker(UnitPassive passive, int attackDamage = 1)
        {
            return Holder(passive, attackDamage, maxHp: 1001);
        }

        [Test]
        public void ABloodFrenzyIgnoresHalfTheTargetsArmorWhileRaging()
        {
            int FirstHit(UnitPassive passive)
            {
                BattleResult result = Fight(TeamOf(Hurt(Berserker(passive, 100), 3, 2)), TeamOf(Place(TestUnits.Turret(armor: 100), 3, 5)));
                return EventsOf(result, BattleEventType.Damaged, 1).First(e => e.OtherUnitId == 0).Amount;
            }

            Assert.That(FirstHit(UnitPassive.BloodFrenzy), Is.GreaterThan(FirstHit(UnitPassive.Rage)));
        }

        [Test]
        public void AnUndyingRageSurvivesOneKillingBlowWhileRaging()
        {
            int Saves(UnitPassive passive)
            {
                var brute = new UnitDefinition("Brute", BIG_HP, 5000, attackRange: 6, critEvery: 0);
                BattleResult result = Fight(TeamOf(Hurt(Berserker(passive), 3, 2)), TeamOf(Place(brute, 3, 5)));
                return EventsOf(result, BattleEventType.Saved, 0).Count(e => e.OtherUnitId == 0);
            }

            Assert.That(Saves(UnitPassive.BloodFrenzy), Is.EqualTo(0));
            Assert.That(Saves(UnitPassive.UndyingRage), Is.EqualTo(1));
        }

        [Test]
        public void AWarCryMakesTheAllyNextToItRageWhenItsRageStarts()
        {
            bool AllyRaged(UnitPassive passive)
            {
                BattleResult result = Fight(TeamOf(Hurt(Berserker(passive), 3, 1), Place(TestUnits.Turret(), 4, 1)), TeamOf(Place(TestUnits.Turret(), 3, 5)));
                return EventsOf(result, BattleEventType.RageStarted, 1).Any();
            }

            Assert.That(AllyRaged(UnitPassive.Rage), Is.False);
            Assert.That(AllyRaged(UnitPassive.WarCry), Is.True);
        }

        [Test]
        public void ABloodBondRagesForAWhileWhenTheAllyNextToItFalls()
        {
            // The frail ally (unit 1) next to it falls to the enemy turret; the Blood Bond itself never drops below half.
            BattleResult Run(UnitPassive passive) => Fight(TeamOf(Place(Holder(passive), 1, 1), Place(TestUnits.Turret(1), 0, 2)), TeamOf(Place(TestUnits.Turret(), 0, 3)));

            // Sudden death later takes every unit below half HP, so only the rages before it count.
            int suddenDeath = SimulationRules.SUDDEN_DEATH_START_TICKS;
            Assert.That(EventsOf(Run(UnitPassive.WarCry), BattleEventType.RageStarted, 0).Where(e => e.Tick < suddenDeath), Is.Empty);
            BattleResult bond = Run(UnitPassive.BloodBond);
            int started = EventsOf(bond, BattleEventType.RageStarted, 0).Single(e => e.Tick < suddenDeath).Tick;
            int ended = EventsOf(bond, BattleEventType.RageEnded, 0).First(e => e.Tick > started).Tick;
            Assert.That(ended - started, Is.EqualTo(SimulationRules.BLOOD_BOND_RAGE_TICKS).Within(2));
        }

        // ---- Bramblekin ----

        private static UnitDefinition Bramble(UnitPassive passive)
        {
            return Holder(passive, passiveAmount: THORNS);
        }

        [Test]
        public void BrambleHideThornsHitARangedAttacker()
        {
            bool HitBack(UnitPassive passive) => TookThornsFrom(Fight(TeamOf(Place(Bramble(passive), 3, 2)), TeamOf(Place(TestUnits.Turret(), 3, 5))), 1, 0);

            Assert.That(HitBack(UnitPassive.Thorns), Is.False);
            Assert.That(HitBack(UnitPassive.BrambleHide), Is.True);
        }

        [Test]
        public void AnEntwineRootsOnlyTheFirstEnemyThatHitsIt()
        {
            int[] Rooted(UnitPassive passive) => StatusedBy(Fight(TeamOf(Place(Bramble(passive), 3, 2)), TeamOf(Place(TestUnits.Turret(), 3, 5), Place(TestUnits.Turret(), 4, 5))), 0, StatusKind.Root);

            Assert.That(Rooted(UnitPassive.BrambleHide), Is.Empty);
            Assert.That(Rooted(UnitPassive.Entwine), Has.Length.EqualTo(1));
        }

        // The bramble (unit 0) stands at the given column of row 2; the brawler (unit 2) attacks the ally (unit 1) at (3, 2).
        private static bool BrawlerTookThorns(UnitPassive passive, int column)
        {
            BattleResult result = Fight(TeamOf(Place(Bramble(passive), column, 2), Place(TestUnits.Turret(), 3, 2)), TeamOf(Place(Brawler(), 3, 3)));
            return TookThornsFrom(result, 2, 0);
        }

        [Test]
        public void AThicketGivesItsThornsToTheAllyNextToIt()
        {
            Assert.That(BrawlerTookThorns(UnitPassive.Thorns, 4), Is.False);
            Assert.That(BrawlerTookThorns(UnitPassive.Thicket, 4), Is.True);
        }

        [Test]
        public void ABriarWallGivesItsThornsToAnAllyAnywhereInItsRow()
        {
            Assert.That(BrawlerTookThorns(UnitPassive.Thicket, 0), Is.False);
            Assert.That(BrawlerTookThorns(UnitPassive.BriarWall, 0), Is.True);
        }

        // ---- Cutpurse ----

        private static int ManaEmptied(UnitPassive passive)
        {
            var bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 5));
            var caster = new UnitDefinition("Caster", BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: NEVER_FULL, ability: bolt);
            BattleResult result = Fight(TeamOf(Place(Holder(passive), 3, 2)), TeamOf(Place(caster, 3, 5)));
            return EventsOf(result, BattleEventType.ManaChanged, 1).Count(e => e.Amount == 0);
        }

        [Test]
        public void ASnatchesFirstHitEmptiesTheTargetsMana()
        {
            Assert.That(ManaEmptied(UnitPassive.Pickpocket), Is.EqualTo(0));
            Assert.That(ManaEmptied(UnitPassive.Snatch), Is.EqualTo(1));
        }

        [Test]
        public void LightFingersEmptiesTheTargetsManaEveryThirdHitToo()
        {
            Assert.That(ManaEmptied(UnitPassive.LightFingers), Is.GreaterThan(ManaEmptied(UnitPassive.Snatch)));
        }

        // The thief (unit 0) stands at the given column of row 2; the hitter (unit 1) at (3, 2) lands the killing blow.
        private static bool ThiefStole(UnitPassive passive, int column)
        {
            BattleResult result = Fight(TeamOf(Place(Holder(passive), column, 2), Place(Shooter(100), 3, 2)), TeamOf(Place(TestUnits.Turret(50), 3, 5)));
            return EventsOf(result, BattleEventType.Pickpocketed, 0).Any();
        }

        [Test]
        public void AGangUpStealsWhenTheAllyNextToItLandsAKillingBlow()
        {
            Assert.That(ThiefStole(UnitPassive.Pickpocket, 2), Is.False);
            Assert.That(ThiefStole(UnitPassive.GangUp, 2), Is.True);
        }

        [Test]
        public void ADenOfThievesStealsWhenAnAllyInItsRowLandsAKillingBlow()
        {
            Assert.That(ThiefStole(UnitPassive.GangUp, 0), Is.False);
            Assert.That(ThiefStole(UnitPassive.DenOfThieves, 0), Is.True);
        }

        // ---- Frostcaller ----

        [Test]
        public void APermafrostBurstsForEachNewEnemyNextToIt()
        {
            int BurstTicks(UnitPassive passive)
            {
                BattleResult result = Fight(TeamOf(Place(Holder(passive), 3, 0)), TeamOf(Place(Walker(10), 3, 3), Place(Walker(40), 5, 5)));
                return EventsOf(result, BattleEventType.StatusApplied).Where(e => e.OtherUnitId == 0 && e.Status == StatusKind.Freeze).Select(e => e.Tick).Distinct().Count();
            }

            Assert.That(BurstTicks(UnitPassive.RimBurst), Is.EqualTo(1));
            Assert.That(BurstTicks(UnitPassive.Permafrost), Is.EqualTo(2));
        }

        [Test]
        public void AShatterDoublesTheNextHitOnTheEnemyItFroze()
        {
            // The shooter (unit 0) hits the walker (unit 2) the burst of the frostcaller (unit 1) froze at the start.
            bool Doubled(UnitPassive passive)
            {
                BattleResult result = Fight(TeamOf(Place(Shooter(), 2, 2), Place(Holder(passive), 3, 2)), TeamOf(Place(Walker(10), 3, 3)));
                return EventsOf(result, BattleEventType.Damaged, 2).Any(e => e.OtherUnitId == 0 && e.Amount == 20);
            }

            Assert.That(Doubled(UnitPassive.Permafrost), Is.False);
            Assert.That(Doubled(UnitPassive.Shatter), Is.True);
        }

        // The frostcaller (unit 0) at (0, 2) and an ally (unit 1) at (5, 2): enemy 2 stands next to the frostcaller, enemy 3 next to the ally.
        private static BattleResult WallFight(UnitPassive passive)
        {
            return Fight(TeamOf(Place(Holder(passive), 0, 2), Place(TestUnits.Turret(), 5, 2)), TeamOf(Place(Walker(10), 0, 3), Place(TestUnits.Turret(), 5, 3)));
        }

        [Test]
        public void AGlacialWallFreezesTheEnemiesNextToAnyAllyInItsRow()
        {
            Assert.That(StatusedBy(WallFight(UnitPassive.RimBurst), 0, StatusKind.Freeze), Is.EqualTo(new[] { 2 }));
            Assert.That(StatusedBy(WallFight(UnitPassive.GlacialWall), 0, StatusKind.Freeze), Is.EqualTo(new[] { 2, 3 }));
        }

        [Test]
        public void AHoarfrostRootsTheEnemiesItFroze()
        {
            Assert.That(StatusedBy(WallFight(UnitPassive.GlacialWall), 0, StatusKind.Root), Is.Empty);
            BattleResult result = WallFight(UnitPassive.Hoarfrost);
            Assert.That(StatusedBy(result, 0, StatusKind.Root), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(EventsOf(result, BattleEventType.StatusApplied).First(e => e.Status == StatusKind.Root).Amount,
                Is.EqualTo(SimulationRules.RIME_BURST_FREEZE_TICKS + SimulationRules.HOARFROST_ROOT_TICKS), "rooted until 2 s after the freeze ends");
        }

        // ---- High Priest ----

        private static UnitDefinition Priest(UnitPassive passive)
        {
            return Holder(passive, passiveAmount: WARD);
        }

        private static UnitDefinition Brute(int attackRange = 6)
        {
            return new UnitDefinition("Brute", BIG_HP, 1000, attackRange: attackRange, critEvery: 0);
        }

        // The brute kills the front ally (unit 1) first, then the back-row ally (unit 2).
        private static BattleResult BackRowFight(UnitPassive passive)
        {
            return Fight(TeamOf(Place(Priest(passive), 6, 0), Place(TestUnits.Turret(100), 3, 2), Place(TestUnits.Turret(100), 0, 0)), TeamOf(Place(Brute(), 3, 5)));
        }

        private static int[] Saved(BattleResult result)
        {
            return EventsOf(result, BattleEventType.Saved).Select(e => e.UnitId).ToArray();
        }

        [Test]
        public void AGuardianSpiritKeepsTheWardForTheBackRow()
        {
            Assert.That(Saved(BackRowFight(UnitPassive.DeathWard)), Is.EqualTo(new[] { 1 }));
            Assert.That(Saved(BackRowFight(UnitPassive.GuardianSpirit)), Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void ASanctifyShieldsTheAllyItSaved()
        {
            bool Shielded(UnitPassive passive) => EventsOf(BackRowFight(passive), BattleEventType.ShieldApplied, 2).Any(e => e.OtherUnitId == 0 && e.Amount == WARD);

            Assert.That(Shielded(UnitPassive.GuardianSpirit), Is.False);
            Assert.That(Shielded(UnitPassive.Sanctify), Is.True);
        }

        [Test]
        public void AMartyrsGraceWardsEachAllyNextToItOnce()
        {
            // Both frail allies stand next to the priest: each is saved once by its own ward, the first one also by the team's ward.
            int Saves(UnitPassive passive) => Saved(Fight(TeamOf(Place(Priest(passive), 3, 0), Place(TestUnits.Turret(100), 3, 1), Place(TestUnits.Turret(100), 4, 1)),
                TeamOf(Place(Brute(), 3, 5)))).Length;

            Assert.That(Saves(UnitPassive.DeathWard), Is.EqualTo(1));
            Assert.That(Saves(UnitPassive.MartyrsGrace), Is.EqualTo(3));
        }

        [Test]
        public void ARetributionWardStunsTheEnemiesNextToTheAllyItSaved()
        {
            int[] Stunned(UnitPassive passive) => StatusedBy(Fight(TeamOf(Place(Priest(passive), 6, 0), Place(TestUnits.Turret(100), 3, 2)),
                TeamOf(Place(Brute(1), 3, 3), Place(TestUnits.Turret(), 4, 3))), 0, StatusKind.Stun);

            Assert.That(Stunned(UnitPassive.MartyrsGrace), Is.Empty);
            Assert.That(Stunned(UnitPassive.RetributionWard), Is.EqualTo(new[] { 2, 3 }));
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
        public void ARaidTheCampGoesForTheHealerAfterItsCharge()
        {
            Assert.That(EventsOf(CampFight(UnitPassive.Flank), BattleEventType.Attacked, 0).First().OtherUnitId, Is.EqualTo(1));
            Assert.That(EventsOf(CampFight(UnitPassive.RaidTheCamp), BattleEventType.Attacked, 0).First().OtherUnitId, Is.EqualTo(2));
        }

        [Test]
        public void ASackStunsTheHealerItReaches()
        {
            Assert.That(StatusedBy(CampFight(UnitPassive.RaidTheCamp), 0, StatusKind.Stun), Is.Empty);
            Assert.That(StatusedBy(CampFight(UnitPassive.Sack), 0, StatusKind.Stun), Is.EqualTo(new[] { 2 }));
        }

        // The Raider at (2, 0) faces enemy 1 at the end of its lane, enemy 2 at (1, 3) and enemy 3 at (3, 4) beside it.
        private static BattleResult LaneChargeFight(UnitPassive passive)
        {
            return Fight(TeamOf(Place(Raider(passive), 2, 0)), TeamOf(Place(TestUnits.Turret(), 2, 5), Place(TestUnits.Turret(), 1, 3), Place(TestUnits.Turret(), 3, 4)));
        }

        [Test]
        public void ASpearheadChargesDownItsOwnLane()
        {
            int ChargeColumn(UnitPassive passive) => EventsOf(LaneChargeFight(passive), BattleEventType.ChargeStarted, 0).Single().To.Column;

            Assert.That(ChargeColumn(UnitPassive.Flank), Is.EqualTo(0));
            Assert.That(ChargeColumn(UnitPassive.Spearhead), Is.EqualTo(2));
        }

        [Test]
        public void ATrampleStunsTheEnemiesItsChargePasses()
        {
            Assert.That(StatusedBy(LaneChargeFight(UnitPassive.Spearhead), 0, StatusKind.Stun), Is.Empty);
            Assert.That(StatusedBy(LaneChargeFight(UnitPassive.Trample), 0, StatusKind.Stun), Is.SupersetOf(new[] { 2, 3 }));
        }

        // ---- Sharpshooter ----

        // The sharpshooter (unit 0) can hit the weak enemy (unit 2) and, once the enemy swapper (unit 3) trades cells with the
        // decoy (unit 1), the swapper standing in its team's back row.
        private static BattleResult BackRowWatchFight(UnitPassive passive)
        {
            var swap = new AbilityDefinition("Swap", AbilityTargeting.EnemyBackline, AbilityEffect.Swap(), AbilityEffect.Damage(DamageType.Physical, 5));
            var swapper = new UnitDefinition("Swapper", BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: 10, ability: swap);
            return Fight(TeamOf(Place(Holder(passive, 10, 5), 3, 1), Place(TestUnits.Turret(), 0, 0)), TeamOf(Place(TestUnits.Turret(5000), 3, 3), Place(swapper, 0, 4)));
        }

        [Test]
        public void AnOverwatchShootsTheEnemyInItsBackRowFirst()
        {
            bool ShotTheSwapper(UnitPassive passive) => EventsOf(BackRowWatchFight(passive), BattleEventType.Attacked, 0).Any(e => e.OtherUnitId == 3);

            Assert.That(ShotTheSwapper(UnitPassive.Deadeye), Is.False);
            Assert.That(ShotTheSwapper(UnitPassive.Overwatch), Is.True);
        }

        [Test]
        public void ASuppressRootsTheEnemyItHitsInItsBackRow()
        {
            Assert.That(StatusedBy(BackRowWatchFight(UnitPassive.Overwatch), 0, StatusKind.Root), Is.Empty);
            Assert.That(StatusedBy(BackRowWatchFight(UnitPassive.Suppress), 0, StatusKind.Root), Is.EqualTo(new[] { 3 }));
        }

        [Test]
        public void ASpotterShootsTheEnemyInItsOwnLaneAtAnyRange()
        {
            // Range 2: the lane enemy (unit 1) is 5 rows off, the other (unit 2) is nearer but not in range either.
            BattleResult Run(UnitPassive passive) => Fight(TeamOf(Place(Holder(passive, 10, 2), 1, 0)), TeamOf(Place(TestUnits.Turret(), 1, 5), Place(TestUnits.Turret(), 3, 3)));

            Assert.That(EventsOf(Run(UnitPassive.Deadeye), BattleEventType.Attacked, 0).First().OtherUnitId, Is.EqualTo(2));
            BattleResult spotter = Run(UnitPassive.Spotter);
            Assert.That(EventsOf(spotter, BattleEventType.Attacked, 0).First().OtherUnitId, Is.EqualTo(1));
            Assert.That(EventsOf(spotter, BattleEventType.Moved, 0), Is.Empty, "it shoots from where it stands");
        }

        [Test]
        public void APiercingShotAlsoHitsTheEnemyBehindItsTarget()
        {
            bool HitBehind(UnitPassive passive)
            {
                BattleResult result = Fight(TeamOf(Place(Holder(passive, 10, 5), 1, 0)), TeamOf(Place(TestUnits.Turret(50000), 1, 3), Place(TestUnits.Turret(), 1, 5)));
                return EventsOf(result, BattleEventType.Damaged, 2).Any(e => e.OtherUnitId == 0);
            }

            Assert.That(HitBehind(UnitPassive.Spotter), Is.False);
            Assert.That(HitBehind(UnitPassive.PiercingShot), Is.True);
        }
    }
}
