using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// The promotion branches as the unit assets hold them: each branch and
    /// each mastery plays differently from the form before it, and every key the forms name is in Text.csv. Each form
    /// fights on a stand-in body that reaches the whole board, so only the walkers in a test walk.
    /// </summary>
    public class PromotionBranchTests
    {
        private const string UNITS_FOLDER = "Assets/Data/Units/";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const int BIG_HP = 100000;
        private const int NEVER_FULL = 100000;
        private const int QUICK_MANA = 10;
        private const int BLAST = 91;
        private const int HUNT_MANA = 50;

        private static readonly MoveForm FIRST = new MoveForm(PromotionBranch.First, false);
        private static readonly MoveForm FIRST_MASTERED = new MoveForm(PromotionBranch.First, true);
        private static readonly MoveForm SECOND = new MoveForm(PromotionBranch.Second, false);
        private static readonly MoveForm SECOND_MASTERED = new MoveForm(PromotionBranch.Second, true);
        private static readonly MoveForm[] FORMS = { MoveForm.Base, FIRST, FIRST_MASTERED, SECOND, SECOND_MASTERED };

        private static UnitAsset Load(string unit)
        {
            string path = UNITS_FOLDER + "Temp_" + unit + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<UnitAsset>(path);
            Assert.IsNotNull(asset, "Missing " + path);
            return asset;
        }

        /// <summary>A body that reaches the whole board and never dies, carrying the unit form's move.</summary>
        private static UnitDefinition Body(string unit, MoveForm form, int maxMana = QUICK_MANA)
        {
            UnitDefinition definition = Load(unit).ToDefinition(form);
            return new UnitDefinition(definition.Name, BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: maxMana,
                ability: definition.Ability, passive: definition.Passive, passiveAmount: definition.PassiveAmount);
        }

        private static UnitDefinition Turret(int maxHp = BIG_HP)
        {
            return new UnitDefinition("Turret", maxHp, 1, attackRange: 6, critEvery: 0);
        }

        private static UnitDefinition Walker(int moveInterval)
        {
            return new UnitDefinition("Walker", BIG_HP, 1, moveInterval: moveInterval, critEvery: 0);
        }

        private static UnitDefinition Mender(int maxHp)
        {
            var mend = new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(5));
            return new UnitDefinition("Mender", maxHp, 1, attackRange: 6, critEvery: 0, maxMana: NEVER_FULL, ability: mend);
        }

        private static UnitDefinition Blaster(int radius, AbilityArea area)
        {
            var blast = new AbilityDefinition("Blast", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, BLAST, radius, area));
            return new UnitDefinition("Blaster", BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: QUICK_MANA, ability: blast);
        }

        private static UnitPlacement Place(UnitDefinition definition, int column, int row)
        {
            return new UnitPlacement(definition, 1, new Cell(column, row));
        }

        private static BattleResult Fight(UnitPlacement[] teamA, params UnitPlacement[] teamB)
        {
            return BattleEngine.Simulate(1, new TeamSetup(teamA), new TeamSetup(teamB));
        }

        private static List<BattleEvent> Events(BattleResult result, BattleEventType type, int unitId)
        {
            return result.Events.Where(e => e.Type == type && e.UnitId == unitId).ToList();
        }

        private static int FirstCastTick(BattleResult result, int unitId)
        {
            return Events(result, BattleEventType.Cast, unitId).First().Tick;
        }

        // Shieldbearer: unit 0 guards turrets 1 (behind it in its lane), 2 (behind that, in the back row) and 3
        // (diagonally behind it); the enemy blaster (unit 4) casts on it.
        private static BattleResult GuardFight(MoveForm form, int radius, AbilityArea area)
        {
            return Fight(
                new[] { Place(Body("Shieldbearer", form), 3, 2), Place(Turret(), 3, 1), Place(Turret(), 3, 0), Place(Turret(), 2, 1) },
                Place(Blaster(radius, area), 3, 4));
        }

        private static int[] GuardedAtFirstBlast(BattleResult result)
        {
            int tick = FirstCastTick(result, 4);
            return Events(result, BattleEventType.Guarded, 0).Where(e => e.Tick == tick).Select(e => e.OtherUnitId).OrderBy(id => id).ToArray();
        }

        [Test]
        public void ShieldbearerSentinelGuardsTheBackRowAndWardenHitsBack()
        {
            Assert.That(GuardedAtFirstBlast(GuardFight(MoveForm.Base, 0, AbilityArea.Lane)), Is.EqualTo(new[] { 1 }), "base Guard: the ally just behind");
            Assert.That(GuardedAtFirstBlast(GuardFight(FIRST, 0, AbilityArea.Lane)), Is.EqualTo(new[] { 2 }), "Sentinel: the back-row ally");

            BattleResult sentinel = GuardFight(FIRST, 0, AbilityArea.Lane);
            BattleResult warden = GuardFight(FIRST_MASTERED, 0, AbilityArea.Lane);
            Assert.That(GuardedAtFirstBlast(warden), Is.EqualTo(new[] { 2 }));
            Assert.That(Events(warden, BattleEventType.Damaged, 4).Any(e => e.OtherUnitId == 0 && e.IsThorns), Is.True, "the Warden hits the blaster back");
            Assert.That(Events(sentinel, BattleEventType.Damaged, 4).Any(e => e.OtherUnitId == 0 && e.IsThorns), Is.False);
        }

        [Test]
        public void ShieldbearerBulwarkGuardsTheWholeLaneAndRampartTheDiagonals()
        {
            Assert.That(GuardedAtFirstBlast(GuardFight(SECOND, 0, AbilityArea.Lane)), Is.EqualTo(new[] { 1, 2 }), "Bulwark: everyone behind it in its lane");
            Assert.That(GuardedAtFirstBlast(GuardFight(SECOND, 1, AbilityArea.Radius)), Is.EqualTo(new[] { 1 }), "Bulwark: not the diagonal");
            Assert.That(GuardedAtFirstBlast(GuardFight(SECOND_MASTERED, 1, AbilityArea.Radius)), Is.EqualTo(new[] { 1, 3 }), "Rampart: the diagonal too");
        }

        private static UnitPlacement Hurt(int column, int row)
        {
            return new UnitPlacement(Turret(100), 1, new Cell(column, row)).StartingAtHalfHp();
        }

        /// <summary>The units the first cast of unit 0 reached with events of this type, which it is the source of.</summary>
        private static int[] ReachedAtFirstCast(BattleResult result, BattleEventType type)
        {
            int tick = FirstCastTick(result, 0);
            return result.Events.Where(e => e.Type == type && e.Tick == tick && e.OtherUnitId == 0).Select(e => e.UnitId).OrderBy(id => id).ToArray();
        }

        private static int[] StatusedAtFirstCast(BattleResult result)
        {
            int tick = FirstCastTick(result, 0);
            return result.Events.Where(e => e.Type == BattleEventType.StatusApplied && e.Tick == tick).Select(e => e.UnitId).OrderBy(id => id).ToArray();
        }

        // Walker 1 comes next to the unit early, walker 2 (unit 2) late; its mana never fills from fighting.
        private static int CastsAgainstWalkers(string unit, MoveForm form)
        {
            BattleResult result = Fight(
                new[] { Place(Body(unit, form, NEVER_FULL), 3, 0) },
                Place(Walker(10), 3, 3), Place(Walker(40), 5, 5));
            return Events(result, BattleEventType.Cast, 0).Count;
        }

        // The frail ally (unit 1) next to the unit falls to the enemy turret; the unit's mana never fills from fighting.
        private static int CastsWhenAnAllyFalls(string unit, MoveForm form)
        {
            BattleResult result = Fight(new[] { Place(Body(unit, form, NEVER_FULL), 1, 1), Place(Turret(1), 0, 2) }, Place(Turret(), 0, 3));
            return Events(result, BattleEventType.Cast, 0).Count;
        }

        [Test]
        public void StormcallerLightningRodCastsWhenAnEnemyArrivesAndOverchargeForEachOne()
        {
            Assert.That(CastsAgainstWalkers("Stormcaller", MoveForm.Base), Is.EqualTo(0), "base: only full mana casts");
            Assert.That(CastsAgainstWalkers("Stormcaller", FIRST), Is.EqualTo(1), "Lightning Rod: the first enemy next to it");
            Assert.That(CastsAgainstWalkers("Stormcaller", FIRST_MASTERED), Is.EqualTo(2), "Overcharge: each new enemy next to it");
        }

        // Stormcaller at (1, 0): its nearest enemy is unit 1 in lane 3; units 2 and 3 stand in its own lane 1, far away.
        private static BattleResult LaneFight(MoveForm form)
        {
            return Fight(new[] { Place(Body("Stormcaller", form), 1, 0) }, Place(Turret(), 3, 3), Place(Turret(), 1, 4), Place(Turret(), 1, 5));
        }

        [Test]
        public void StormcallerStormLanceFiresDownItsOwnLaneAndStormFrontRootsIt()
        {
            Assert.That(Events(LaneFight(MoveForm.Base), BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(1), "base: its current target");
            Assert.That(Events(LaneFight(SECOND), BattleEventType.Cast, 0).First().OtherUnitId, Is.InRange(2, 3), "Storm Lance: its own lane");

            int[] RootedAtFirstCast(BattleResult result)
            {
                int tick = FirstCastTick(result, 0);
                return result.Events.Where(e => e.Type == BattleEventType.StatusApplied && e.Tick == tick).Select(e => e.UnitId).OrderBy(id => id).ToArray();
            }

            Assert.That(RootedAtFirstCast(LaneFight(SECOND)), Is.Empty);
            Assert.That(RootedAtFirstCast(LaneFight(SECOND_MASTERED)), Is.EqualTo(new[] { 2, 3 }), "Storm Front: every enemy in the lane");
        }

        // Nightblade: a frail enemy healer (unit 1) in front, a back-liner (unit 2) behind.
        private static BattleResult HuntFight(MoveForm form)
        {
            return Fight(new[] { Place(Body("Nightblade", form, HUNT_MANA), 3, 0) }, Place(Mender(50), 3, 3), Place(Turret(), 2, 5));
        }

        [Test]
        public void NightbladeHuntLeapsOntoTheHealerAndDeathMarkLeapsAgainWhenItFalls()
        {
            Assert.That(Events(HuntFight(MoveForm.Base), BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(2), "base: the back line");
            Assert.That(Events(HuntFight(FIRST), BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(1), "Hunt: the healer");

            int[] hunt = Events(HuntFight(FIRST), BattleEventType.Cast, 0).Select(e => e.Tick).ToArray();
            int[] deathMark = Events(HuntFight(FIRST_MASTERED), BattleEventType.Cast, 0).Select(e => e.Tick).ToArray();
            Assert.That(deathMark[1] - deathMark[0], Is.LessThan(hunt[1] - hunt[0]), "Death Mark: the healer fell, so it goes again at once");
        }

        [Test]
        public void NightbladeHuntPoisonsTheHealerItLandsOn()
        {
            bool HealerPoisoned(MoveForm form)
            {
                BattleResult result = Fight(new[] { Place(Body("Nightblade", form), 3, 0) }, Place(Mender(BIG_HP), 3, 3), Place(Turret(), 2, 5));
                return Events(result, BattleEventType.PoisonApplied, 1).Any(e => e.Tick == FirstCastTick(result, 0));
            }

            Assert.That(HealerPoisoned(MoveForm.Base), Is.False, "base: no poison");
            Assert.That(HealerPoisoned(FIRST), Is.True, "Hunt: the healer is poisoned");
            Assert.That(HealerPoisoned(FIRST_MASTERED), Is.True, "Death Mark too");
        }

        // Nightblade at (3, 0): the back-liner is unit 2 at (3, 5).
        private static BattleResult SwapFight(MoveForm form)
        {
            return Fight(new[] { Place(Body("Nightblade", form), 3, 0) }, Place(Turret(), 2, 3), Place(Turret(), 3, 5));
        }

        [Test]
        public void NightbladeShadowSwapPullsTheBackLinerInAndAmbushStunsIt()
        {
            bool PulledIn(BattleResult result) => Events(result, BattleEventType.Moved, 2).Any(e => e.To == new Cell(3, 0));
            Assert.That(PulledIn(SwapFight(MoveForm.Base)), Is.False, "base: it leaps, the target stays");
            Assert.That(PulledIn(SwapFight(SECOND)), Is.True, "Shadow Swap: the target lands in its cell");
            BattleResult swapped = SwapFight(SECOND);
            Assert.That(Events(swapped, BattleEventType.Moved, 2).First(e => e.To == new Cell(3, 0)).IsForced, Is.True, "the swapped target was moved");
            Assert.That(Events(swapped, BattleEventType.Moved, 0).Any(e => e.To == new Cell(3, 5) && !e.IsForced), Is.True, "the swapper moved itself");

            bool StunnedAtCast(BattleResult result)
            {
                int tick = FirstCastTick(result, 0);
                return Events(result, BattleEventType.StatusApplied, 2).Any(e => e.Tick == tick);
            }

            Assert.That(StunnedAtCast(SwapFight(SECOND)), Is.False);
            Assert.That(StunnedAtCast(SwapFight(SECOND_MASTERED)), Is.True, "Ambush: the swapped enemy is stunned");
        }

        [Test]
        public void CrusaderHoldTheLineBashesTheFirstEnemyNextToItAndIronGateEachOne()
        {
            Assert.That(CastsAgainstWalkers("Crusader", MoveForm.Base), Is.EqualTo(0), "base: only full mana casts");
            Assert.That(CastsAgainstWalkers("Crusader", FIRST), Is.EqualTo(1), "Hold the Line: the first enemy next to it");
            Assert.That(CastsAgainstWalkers("Crusader", FIRST_MASTERED), Is.EqualTo(2), "Iron Gate: each new enemy next to it");
        }

        // Crusader at (3, 2): units 1 and 2 stand next to it, unit 3 two cells away, unit 4 three.
        private static BattleResult QuakeFight(MoveForm form)
        {
            return Fight(new[] { Place(Body("Crusader", form), 3, 2) }, Place(Turret(), 3, 3), Place(Turret(), 4, 3), Place(Turret(), 3, 4), Place(Turret(), 0, 5));
        }

        [Test]
        public void CrusaderEarthshakerStunsEveryEnemyNextToItAndQuakeWithinTwoCells()
        {
            Assert.That(StatusedAtFirstCast(QuakeFight(MoveForm.Base)), Is.EqualTo(new[] { 1 }), "base: its target");
            Assert.That(StatusedAtFirstCast(QuakeFight(SECOND)), Is.EqualTo(new[] { 1, 2 }), "Earthshaker: every enemy next to it");
            Assert.That(StatusedAtFirstCast(QuakeFight(SECOND_MASTERED)), Is.EqualTo(new[] { 1, 2, 3 }), "Quake: within 2 cells");
        }

        // Templar at (3, 2): unit 1 is far along its row, unit 2 far down its lane, unit 3 diagonally next to it.
        private static int[] ShieldedAtFirstCast(MoveForm form)
        {
            BattleResult result = Fight(
                new[] { Place(Body("Templar", form), 3, 2), Place(Turret(), 0, 2), Place(Turret(), 3, 0), Place(Turret(), 4, 1) },
                Place(Turret(), 3, 4));
            return ReachedAtFirstCast(result, BattleEventType.ShieldApplied);
        }

        [Test]
        public void TemplarBastionLineShieldsItsRowAndRallyCastsWhenAnAllyFalls()
        {
            Assert.That(ShieldedAtFirstCast(MoveForm.Base), Has.No.Member(1).And.No.Member(2), "base: only the allies next to it");
            Assert.That(ShieldedAtFirstCast(FIRST), Is.EqualTo(new[] { 0, 1 }), "Bastion Line: its row");
            Assert.That(CastsWhenAnAllyFalls("Templar", FIRST), Is.EqualTo(0));
            Assert.That(CastsWhenAnAllyFalls("Templar", FIRST_MASTERED), Is.EqualTo(1), "Rally: an ally fell");
        }

        // Templar at (3, 0) holds off a brute (unit 1) whose hit breaks a 140 shield.
        private static bool BruteStunned(MoveForm form)
        {
            var brute = new UnitDefinition("Brute", BIG_HP, 200, attackRange: 6, critEvery: 0);
            BattleResult result = Fight(new[] { Place(Body("Templar", form), 3, 0) }, Place(brute, 3, 5));
            return Events(result, BattleEventType.StatusApplied, 1).Any();
        }

        [Test]
        public void TemplarPhalanxShieldsItsLaneAndRetributionStunsWhoeverBreaksAShield()
        {
            Assert.That(ShieldedAtFirstCast(SECOND), Is.EqualTo(new[] { 0, 2 }), "Phalanx: its lane");
            Assert.That(BruteStunned(SECOND), Is.False);
            Assert.That(BruteStunned(SECOND_MASTERED), Is.True, "Retribution: the brute broke a shield");
        }

        // Acolyte at (6, 1): unit 1 is hurt in the front row, unit 2 hurt in the back row.
        private static int[] BackRowShielded(MoveForm form)
        {
            BattleResult result = Fight(new[] { Place(Body("Acolyte", form), 6, 1), Hurt(3, 2), Hurt(0, 0) }, Place(Turret(), 6, 5));
            return ReachedAtFirstCast(result, BattleEventType.ShieldApplied);
        }

        // Acolyte at (6, 0): an enemy swapper trades cells with the ally at (3, 0), so it stands in the back row.
        private static int CastsWhenAnEnemyReachesTheBackRow(MoveForm form)
        {
            var swap = new AbilityDefinition("Swap", AbilityTargeting.EnemyBackline, AbilityEffect.Swap(), AbilityEffect.Damage(DamageType.Physical, 5));
            var swapper = new UnitDefinition("Swapper", BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: QUICK_MANA, ability: swap);
            BattleResult result = Fight(new[] { Place(Body("Acolyte", form, NEVER_FULL), 6, 0), Place(Turret(), 3, 0) }, Place(swapper, 3, 4));
            return Events(result, BattleEventType.Cast, 0).Count;
        }

        [Test]
        public void AcolyteWatchfulShieldsTheBackRowFirstAndGuardianAngelCastsWhenAnEnemyReachesIt()
        {
            Assert.That(BackRowShielded(MoveForm.Base), Is.EqualTo(new[] { 1 }), "base: the most-hurt ally");
            Assert.That(BackRowShielded(FIRST), Is.EqualTo(new[] { 1, 2 }), "Watchful: the hurt back-row ally and the most-hurt ally");
            Assert.That(CastsWhenAnEnemyReachesTheBackRow(FIRST), Is.EqualTo(0));
            Assert.That(CastsWhenAnEnemyReachesTheBackRow(FIRST_MASTERED), Is.EqualTo(1), "Guardian Angel: an enemy reached the back row");
        }

        // Unit 0 at (6, 2): unit 1 at (3, 1) is the most hurt; unit 2 next to it at (3, 0), unit 3 far off.
        private static int[] ReachedAroundTheHurt(string unit, MoveForm form, BattleEventType type, bool secondWounded)
        {
            UnitPlacement second = secondWounded ? Hurt(3, 0) : Place(Turret(), 3, 0);
            BattleResult result = Fight(new[] { Place(Body(unit, form), 6, 2), Hurt(3, 1), second, Place(Turret(), 0, 0) }, Place(Turret(), 6, 5));
            return ReachedAtFirstCast(result, type);
        }

        [Test]
        public void AcolyteHaloShieldsTheAlliesAroundItsTargetAndVigilCastsWhenAnAllyNextToItFalls()
        {
            Assert.That(ReachedAroundTheHurt("Acolyte", MoveForm.Base, BattleEventType.ShieldApplied, false), Is.EqualTo(new[] { 1 }), "base: the most-hurt ally");
            Assert.That(ReachedAroundTheHurt("Acolyte", SECOND, BattleEventType.ShieldApplied, false), Is.EqualTo(new[] { 1, 2 }), "Halo: and the ally next to it");
            Assert.That(CastsWhenAnAllyFalls("Acolyte", SECOND), Is.EqualTo(0));
            Assert.That(CastsWhenAnAllyFalls("Acolyte", SECOND_MASTERED), Is.EqualTo(1), "Vigil: the ally next to it fell");
        }

        [Test]
        public void PriestCircleOfMendingHealsTheAlliesAroundItsTargetAndSecondWindCastsWhenAnAllyFalls()
        {
            Assert.That(ReachedAroundTheHurt("Priest", MoveForm.Base, BattleEventType.Healed, true), Has.Length.EqualTo(1), "base: the most-hurt ally");
            Assert.That(ReachedAroundTheHurt("Priest", FIRST, BattleEventType.Healed, true), Is.EqualTo(new[] { 1, 2 }), "Circle of Mending: and the ally next to it");
            Assert.That(CastsWhenAnAllyFalls("Priest", FIRST), Is.EqualTo(0));
            Assert.That(CastsWhenAnAllyFalls("Priest", FIRST_MASTERED), Is.EqualTo(1), "Second Wind: an ally fell");
        }

        // Priest at (3, 0), at full HP: units 1 and 2 are hurt in its lane, unit 3 hurt elsewhere.
        private static BattleResult LifelineFight(MoveForm form)
        {
            return Fight(new[] { Place(Body("Priest", form), 3, 0), Hurt(3, 1), Hurt(3, 2), Hurt(0, 0) }, Place(Turret(), 6, 5));
        }

        [Test]
        public void PriestLifelineHealsItsLaneAndQuickeningHastesEveryAllyItHeals()
        {
            Assert.That(ReachedAtFirstCast(LifelineFight(MoveForm.Base), BattleEventType.Healed), Has.Length.EqualTo(1), "base: the most-hurt ally");
            Assert.That(ReachedAtFirstCast(LifelineFight(SECOND), BattleEventType.Healed), Is.EqualTo(new[] { 1, 2 }), "Lifeline: its hurt lane");
            Assert.That(ReachedAtFirstCast(LifelineFight(SECOND), BattleEventType.ShieldApplied), Is.Empty);
            Assert.That(ReachedAtFirstCast(LifelineFight(SECOND), BattleEventType.StatusApplied), Is.Empty);
            Assert.That(ReachedAtFirstCast(LifelineFight(SECOND_MASTERED), BattleEventType.StatusApplied), Is.EqualTo(new[] { 0, 1, 2 }), "Quickening: itself and its lane");
            Assert.That(ReachedAtFirstCast(LifelineFight(SECOND_MASTERED), BattleEventType.ShieldApplied), Is.Empty, "no Overflow shield");
        }

        // Rootcaller at (3, 0): a plain enemy (unit 1) is nearest, an area caster (unit 2) stands far back.
        private static BattleResult ChokeFight(MoveForm form, int maxMana = QUICK_MANA)
        {
            return Fight(new[] { Place(Body("Rootcaller", form, maxMana), 3, 0) }, Place(Turret(), 3, 3), Place(Blaster(1, AbilityArea.Radius), 0, 5));
        }

        [Test]
        public void RootcallerChokeGoesForTheAreaCasterAndDeepRootsCastsAtTheStart()
        {
            Assert.That(Events(ChokeFight(MoveForm.Base), BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(1), "base: its target");
            Assert.That(Events(ChokeFight(FIRST), BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(2), "Choke: the area caster");
            Assert.That(Events(ChokeFight(FIRST, NEVER_FULL), BattleEventType.Cast, 0), Is.Empty);
            Assert.That(Events(ChokeFight(FIRST_MASTERED, NEVER_FULL), BattleEventType.Cast, 0), Has.Count.EqualTo(1), "Deep Roots: the fight started");
        }

        // Rootcaller at (3, 2): its target (unit 1) and unit 2 stand in the enemy front row, unit 3 in their back row.
        private static BattleResult RowFight(MoveForm form)
        {
            return Fight(new[] { Place(Body("Rootcaller", form), 3, 2) }, Place(Turret(), 3, 3), Place(Turret(), 0, 3), Place(Turret(), 3, 5));
        }

        [Test]
        public void RootcallerRootWallRootsTheTargetsRowAndStrangleweedHitsItToo()
        {
            Assert.That(StatusedAtFirstCast(RowFight(MoveForm.Base)), Is.EqualTo(new[] { 1 }), "base: its target");
            Assert.That(StatusedAtFirstCast(RowFight(SECOND)), Is.EqualTo(new[] { 1, 2 }), "Root Wall: the target's row");
            Assert.That(ReachedAtFirstCast(RowFight(SECOND), BattleEventType.Damaged), Is.EqualTo(new[] { 1 }));
            Assert.That(ReachedAtFirstCast(RowFight(SECOND_MASTERED), BattleEventType.Damaged), Is.EqualTo(new[] { 1, 2 }), "Strangleweed: damage to the row");
        }

        // Grove Keeper at (3, 0), its mana never full: the treant grows at (3, 1); a melee brawler (unit 2) kills the frail
        // ally (unit 1) after a few hits, then turns on the nearest enemy, the treant.
        private static BattleResult SaplingFight(MoveForm form)
        {
            var brawler = new UnitDefinition("Brawler", BIG_HP, 1, critEvery: 0);
            return Fight(new[] { Place(Body("GroveKeeper", form, NEVER_FULL), 3, 0), Place(Turret(3), 3, 2) }, Place(brawler, 3, 3));
        }

        private static bool TreantHitBack(BattleResult result)
        {
            int treant = result.Events.First(e => e.Type == BattleEventType.Summoned).UnitId;
            return Events(result, BattleEventType.Damaged, 2).Any(e => e.OtherUnitId == treant && e.IsThorns);
        }

        [Test]
        public void GroveKeeperSaplingWatchGrowsATreantAtTheStartAndBriarTreantsHaveThorns()
        {
            Assert.That(Events(SaplingFight(MoveForm.Base), BattleEventType.Cast, 0), Is.Empty, "base: only full mana casts");
            Assert.That(SaplingFight(FIRST).Events.Count(e => e.Type == BattleEventType.Summoned), Is.EqualTo(1), "Sapling Watch: a treant at the start");
            Assert.That(TreantHitBack(SaplingFight(FIRST)), Is.False);
            Assert.That(TreantHitBack(SaplingFight(FIRST_MASTERED)), Is.True, "Briar Treant: Thorns");
        }

        // Grove Keeper at (3, 1) with an ally (unit 1) behind it: the treant grows at (3, 2) and an enemy lane blaster
        // (unit 2) hits them all. Only the placed units count: treants that grow again stand guard too.
        private static int[] GuardedByTheTreant(MoveForm form)
        {
            BattleResult result = Fight(new[] { Place(Body("GroveKeeper", form), 3, 1), Place(Turret(), 3, 0) }, Place(Blaster(0, AbilityArea.Lane), 3, 5));
            return result.Events.Where(e => e.Type == BattleEventType.Guarded && e.OtherUnitId < 2).Select(e => e.OtherUnitId).Distinct().OrderBy(id => id).ToArray();
        }

        [Test]
        public void GroveKeeperGuardianOakGuardsTheAllyBehindItAndElderOakTheWholeLane()
        {
            Assert.That(GuardedByTheTreant(MoveForm.Base), Is.Empty, "base: a plain treant");
            Assert.That(GuardedByTheTreant(SECOND), Is.EqualTo(new[] { 0 }), "Guardian Oak: the Grove Keeper behind it");
            Assert.That(GuardedByTheTreant(SECOND_MASTERED), Is.EqualTo(new[] { 0, 1 }), "Elder Oak: everyone behind it");
        }

        [Test]
        public void EveryCatalogUnitHasItsOwnMoveOnBothBranches()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH);
            foreach (UnitAsset asset in catalog.Units)
            {
                Assert.That(asset.FirstPromotion.Move.IsEmpty, Is.False, asset.name + ": the first branch keeps the base move");
                Assert.That(asset.SecondPromotion.Move.IsEmpty, Is.False, asset.name + ": the second branch keeps the base move");
            }
        }

        [Test]
        public void EveryFormHasItsNameLineAndHintInText()
        {
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            string Text(string key) => table.Get(key, "en");

            foreach (string unit in new[] { "Shieldbearer", "Stormcaller", "Nightblade", "Crusader", "Templar", "Acolyte", "Priest", "Rootcaller", "GroveKeeper",
                         "Cultist", "Hexer", "Longbow", "Marauder", "Plaguebringer", "Pyromancer", "Trapper",
                         "Backstabber", "Berserker", "Bramblekin", "Cutpurse", "Frostcaller", "HighPriest", "Raider", "Sharpshooter" })
            {
                UnitAsset asset = Load(unit);
                foreach (UnitPromotion promotion in new[] { asset.FirstPromotion, asset.SecondPromotion })
                {
                    Assert.That(promotion.Move.IsEmpty || promotion.Mastered.IsEmpty, Is.False, unit + ": both forms are filled");
                    Assert.That(Text(promotion.HintKey), Does.Not.StartWith("#"), unit + " hint " + promotion.HintKey);
                }

                foreach (MoveForm form in FORMS)
                {
                    UnitDefinition definition = asset.ToDefinition(form);
                    Assert.That(Text(AbilitySummary.MoveNameKey(definition)), Does.Not.StartWith("#"), unit + " " + form + " name");

                    string line = AbilitySummary.Build(definition, 1, Text);
                    Assert.That(line, Does.Not.Contain("#"), unit + " " + form + " line: " + line);
                }
            }
        }
    }
}
