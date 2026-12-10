using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ProtectionUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Ability gear: each of the 13 pieces, each trigger (a cast, a Guard guarding, Thorns hitting back, a kill, an
    /// adjacent ally falling, first below half HP, gaining a shield, the fight starting, a crit), the 2 second wait after a
    /// cast and the 5 second wait after a passive, the GearFired and ManaChanged events, and the engine pieces the last six
    /// brought: wither, push, arc, burn, haste and the Mirrorblade's splash.
    /// </summary>
    public class GearAbilityTests
    {
        private const int GATHERER_MANA = 1000;

        private static readonly AbilityDefinition POKE = new AbilityDefinition("Poke", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 1));

        private static readonly GearPiece TOME = Ability("gear.hexbound_tome.name", GearTrigger.MoveFires, GearEffect.DrainTargetMana, amount: 30);
        private static readonly GearPiece SIGIL = Ability("gear.wardens_sigil.name", GearTrigger.MoveFires, GearEffect.ShieldSelf, amount: 80);
        private static readonly GearPiece BAND = Ability("gear.kinship_band.name", GearTrigger.MoveFires, GearEffect.NearestAllyGainsMana, amount: 20);
        private static readonly GearPiece SPIKE = Ability("gear.sundering_spike.name", GearTrigger.MoveFires, GearEffect.HexTarget, ticks: 80);
        private static readonly GearPiece BLOODHORN = Ability("gear.bloodhorn.name", GearTrigger.LandsKill, GearEffect.GainHalfMana);
        private static readonly GearPiece LANTERN = Ability("gear.gravewardens_lantern.name", GearTrigger.AdjacentAllyFalls, GearEffect.ShieldAndManaSelf, amount: 80, mana: 30);
        private static readonly GearPiece MIRROR = Ability("gear.mirror_of_last_light.name", GearTrigger.FirstBelowHalfHp, GearEffect.FillMana);
        private static readonly GearPiece THORN = Ability("gear.withering_thorn.name", GearTrigger.MoveFires, GearEffect.WitherTarget, ticks: 80);
        private static readonly GearPiece GALE = Ability("gear.gale_charm.name", GearTrigger.MoveFires, GearEffect.PushTarget);
        private static readonly GearPiece PRISM = Ability("gear.stormglass_prism.name", GearTrigger.MoveFires, GearEffect.ArcFromTarget, amount: 60);
        private static readonly GearPiece AEGIS = Ability("gear.emberheart_aegis.name", GearTrigger.GainsShield, GearEffect.BurnAdjacentEnemies, amount: 15);
        private static readonly GearPiece BANNER = Ability("gear.war_banner.name", GearTrigger.FightStart, GearEffect.HasteLane, ticks: 80);
        private static readonly GearPiece MIRRORBLADE = Ability("gear.mirrorblade.name", GearTrigger.LandsCrit, GearEffect.SplashNearTarget, amount: 75);

        private static GearPiece Ability(string id, GearTrigger trigger, GearEffect effect, int amount = 0, int mana = 0, int ticks = 0)
        {
            return new GearPiece(id, new GearAbility(trigger, effect, amount, mana, ticks));
        }

        private static GearPiece[] Gear(params GearPiece[] pieces)
        {
            return pieces;
        }

        /// <summary>One attack fills its 10 mana bar, so it casts every other action, on its current target.</summary>
        private static UnitDefinition Caster(int attackInterval = SimulationRules.DEFAULT_ATTACK_INTERVAL)
        {
            return new UnitDefinition("Caster", TestUnits.BIG_HP, 1, attackRange: 6, attackInterval: attackInterval, critEvery: 0, maxMana: 10, ability: POKE);
        }

        /// <summary>Gathers mana from attacking and being hit, and its big mana bar keeps it from casting.</summary>
        private static UnitDefinition Gatherer(int maxHp = TestUnits.BIG_HP, int attackDamage = 1)
        {
            return new UnitDefinition("Gatherer", maxHp, attackDamage, attackRange: 6, critEvery: 0, maxMana: GATHERER_MANA, ability: POKE);
        }

        private static int IndexOfFirst(BattleResult result, BattleEventType type, int unitId = ANY_UNIT)
        {
            for (int i = 0; i < result.Events.Count; i++)
            {
                if (result.Events[i].Type == type && (unitId == ANY_UNIT || result.Events[i].UnitId == unitId))
                {
                    return i;
                }
            }

            Assert.Fail("No " + type + " event");
            return -1;
        }

        /// <summary>The unit's mana just before event <paramref name="eventIndex"/>, by the mana rules (attacking, being hit, casting, gear).</summary>
        private static int ManaBefore(BattleResult result, int unitId, int maxMana, int eventIndex)
        {
            int mana = 0;
            for (int i = 0; i < eventIndex; i++)
            {
                BattleEvent e = result.Events[i];
                if (e.UnitId != unitId)
                {
                    continue;
                }

                if (e.Type == BattleEventType.Attacked)
                {
                    mana += SimulationRules.MANA_PER_ATTACK;
                }
                else if (e.Type == BattleEventType.Damaged && !e.IsPoison)
                {
                    mana += SimulationRules.MANA_PER_HIT;
                }
                else if (e.Type == BattleEventType.Cast)
                {
                    mana = 0;
                }
                else if (e.Type == BattleEventType.ManaChanged)
                {
                    mana = e.Amount;
                }

                mana = Math.Min(maxMana, mana);
            }

            return mana;
        }

        private static List<BattleEvent> EventsAt(BattleState state, BattleEventType type, int unitId = ANY_UNIT)
        {
            return state.Events.Where(e => e.Type == type && (unitId == ANY_UNIT || e.UnitId == unitId)).ToList();
        }

        private static void AssertManaChanged(BattleEvent e, int unitId, int mana)
        {
            Assert.That(e.Type, Is.EqualTo(BattleEventType.ManaChanged), "a ManaChanged follows the GearFired");
            Assert.That(e.UnitId, Is.EqualTo(unitId));
            Assert.That(e.Amount, Is.EqualTo(mana));
        }

        [Test]
        public void HexboundTomeDrainsTheManaOfTheCastsTarget()
        {
            BattleResult result = Fight(TeamOf(Place(Caster(), 3, 1, gear: Gear(TOME))), TeamOf(Place(Gatherer(), 3, 4)));

            int fired = IndexOfFirst(result, BattleEventType.GearFired);
            BattleEvent gearFired = result.Events[fired];
            int before = ManaBefore(result, 1, GATHERER_MANA, fired);

            Assert.That(gearFired.Tick, Is.EqualTo(EventsOf(result, BattleEventType.Cast, 0).First().Tick), "fired by the wearer's first cast");
            Assert.That(gearFired.UnitId, Is.EqualTo(0));
            Assert.That(gearFired.OtherUnitId, Is.EqualTo(1), "the cast's target");
            Assert.That(before, Is.GreaterThan(0));
            AssertManaChanged(result.Events[fired + 1], 1, Math.Max(0, before - 30));
        }

        [Test]
        public void WardensSigilShieldsTheWearerByItsRankWithTheNextTicksShields()
        {
            BattleResult result = Fight(TeamOf(Place(Caster(), 3, 1, rank: 3, gear: Gear(SIGIL))), TeamOf(Place(Gatherer(), 3, 4)));

            BattleEvent gearFired = EventsOf(result, BattleEventType.GearFired).First();
            BattleEvent shield = EventsOf(result, BattleEventType.ShieldApplied, 0).First();

            Assert.That(gearFired.OtherUnitId, Is.EqualTo(BattleEvent.NO_UNIT), "a self effect");
            Assert.That(shield.Tick, Is.EqualTo(gearFired.Tick + 1));
            Assert.That(shield.OtherUnitId, Is.EqualTo(0));
            Assert.That(shield.Amount, Is.EqualTo(SimulationRules.ScaleByRank(80, 3)));
        }

        [Test]
        public void KinshipBandGivesManaToTheNearestAllyTiesToTheLowestId()
        {
            // Allies 1 and 2 are both next to the wearer; ally 3 is farther.
            TeamSetup teamA = TeamOf(Place(Caster(), 3, 1, gear: Gear(BAND)), Place(Gatherer(), 4, 1), Place(Gatherer(), 2, 1), Place(Gatherer(), 0, 0));
            BattleResult result = Fight(teamA, TeamOf(Place(Gatherer(), 3, 4)));

            int fired = IndexOfFirst(result, BattleEventType.GearFired);

            Assert.That(result.Events[fired].OtherUnitId, Is.EqualTo(1));
            AssertManaChanged(result.Events[fired + 1], 1, ManaBefore(result, 1, GATHERER_MANA, fired) + 20);
        }

        [Test]
        public void SunderingSpikeHexesTheCastsTargetWithTheNextTicksStatuses()
        {
            BattleResult result = Fight(TeamOf(Place(Caster(), 3, 1, gear: Gear(SPIKE))), TeamOf(Place(Gatherer(), 3, 4)));

            BattleEvent gearFired = EventsOf(result, BattleEventType.GearFired).First();
            BattleEvent hex = EventsOf(result, BattleEventType.StatusApplied, 1).First();

            Assert.That(gearFired.OtherUnitId, Is.EqualTo(1));
            Assert.That(hex.Tick, Is.EqualTo(gearFired.Tick + 1));
            Assert.That(hex.Status, Is.EqualTo(StatusKind.Hex));
            Assert.That(hex.OtherUnitId, Is.EqualTo(0));
            Assert.That(hex.Amount, Is.EqualTo(80));
        }

        [Test]
        public void BloodhornGivesHalfTheManaBarOnAKill()
        {
            // 50 damage against 100 HP: the second attack kills.
            BattleResult result = Fight(TeamOf(Place(Gatherer(attackDamage: 50), 3, 1, gear: Gear(BLOODHORN))), TeamOf(Place(Hitter(1, maxHp: 100), 3, 4)));

            int fired = IndexOfFirst(result, BattleEventType.GearFired);

            Assert.That(result.Events[fired].Tick, Is.EqualTo(EventsOf(result, BattleEventType.Died, 1).Single().Tick));
            Assert.That(result.Events[fired].OtherUnitId, Is.EqualTo(BattleEvent.NO_UNIT));
            AssertManaChanged(result.Events[fired + 1], 0, ManaBefore(result, 0, GATHERER_MANA, fired) + GATHERER_MANA / 2);
        }

        [Test]
        public void BloodhornDoesNotFireOnAnAllysKill()
        {
            // The wearer hits for 1, its ally for 50: the ally's hit drops the enemy.
            TeamSetup teamA = TeamOf(Place(Gatherer(), 3, 1, gear: Gear(BLOODHORN)), Place(Gatherer(attackDamage: 50), 4, 1));
            BattleResult result = Fight(teamA, TeamOf(Place(Hitter(1, maxHp: 100), 3, 4)));

            Assert.That(EventsOf(result, BattleEventType.Died, 2), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.GearFired), Is.Empty);
        }

        [Test]
        public void GravewardensLanternShieldsAndGivesManaWhenAnAdjacentAllyFalls()
        {
            TeamSetup teamA = TeamOf(Place(Gatherer(), 3, 1, gear: Gear(LANTERN)), Place(Hitter(1, maxHp: 30), 3, 2));
            BattleResult result = Fight(teamA, TeamOf(Place(Hitter(50), 3, 4)));

            int fired = IndexOfFirst(result, BattleEventType.GearFired);
            int deathTick = EventsOf(result, BattleEventType.Died, 1).Single().Tick;
            BattleEvent shield = EventsOf(result, BattleEventType.ShieldApplied, 0).First();

            Assert.That(result.Events[fired].Tick, Is.EqualTo(deathTick));
            AssertManaChanged(result.Events[fired + 1], 0, ManaBefore(result, 0, GATHERER_MANA, fired) + 30);
            Assert.That(shield.Tick, Is.EqualTo(deathTick + 1));
            Assert.That(shield.Amount, Is.EqualTo(80));
        }

        [Test]
        public void AnAllyFallingTwoCellsAwayFiresNothing()
        {
            TeamSetup teamA = TeamOf(Place(Gatherer(), 3, 1, gear: Gear(LANTERN)), Place(Hitter(1, maxHp: 30), 5, 2));
            BattleResult result = Fight(teamA, TeamOf(Place(Hitter(50), 5, 4)));

            Assert.That(EventsOf(result, BattleEventType.Died, 1), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.GearFired), Is.Empty);
        }

        [Test]
        public void MirrorOfLastLightFillsTheManaTheFirstTimeBelowHalfHpOnly()
        {
            // 30 damage a hit against 100 HP: the second hit leaves 40, and two more hits keep it below half until it falls.
            BattleResult result = Fight(TeamOf(Place(Gatherer(maxHp: 100), 3, 1, gear: Gear(MIRROR))), TeamOf(Place(Hitter(30), 3, 4)));

            int fired = IndexOfFirst(result, BattleEventType.GearFired);
            BattleEvent secondHit = EventsOf(result, BattleEventType.Damaged, 0).Where(e => e.OtherUnitId == 1).ElementAt(1);

            Assert.That(EventsOf(result, BattleEventType.GearFired).Count, Is.EqualTo(1), "once a fight");
            Assert.That(result.Events[fired].Tick, Is.EqualTo(secondHit.Tick));
            AssertManaChanged(result.Events[fired + 1], 0, GATHERER_MANA);
        }

        [Test]
        public void MoveFiresWhenAGuardGuards()
        {
            TeamSetup teamA = TeamOf(Place(Guard(), 3, 2, gear: Gear(SIGIL)), Place(TestUnits.Turret(), 3, 1));
            BattleResult result = Fight(teamA, TeamOf(Place(Blaster(91), 3, 4)));

            BattleEvent gearFired = EventsOf(result, BattleEventType.GearFired).First();

            Assert.That(gearFired.UnitId, Is.EqualTo(0));
            Assert.That(gearFired.Tick, Is.EqualTo(EventsOf(result, BattleEventType.Guarded, 0).First().Tick));
        }

        [Test]
        public void MoveFiresWhenThornsHitBack()
        {
            BattleResult result = Fight(TeamOf(Place(Thorny(), 3, 2, gear: Gear(SIGIL))), TeamOf(Place(TestUnits.Melee(), 3, 3)));

            BattleEvent gearFired = EventsOf(result, BattleEventType.GearFired).First();
            BattleEvent thorns = EventsOf(result, BattleEventType.Damaged, 1).First(e => e.IsThorns);

            Assert.That(gearFired.UnitId, Is.EqualTo(0));
            Assert.That(gearFired.Tick, Is.EqualTo(thorns.Tick));
        }

        [Test]
        public void APieceWaitsTwoSecondsBeforeItFiresAgain()
        {
            // Casting every 10 ticks or so, far more often than the cooldown lets the piece fire.
            BattleResult result = Fight(TeamOf(Place(Caster(attackInterval: 5), 3, 1, gear: Gear(SIGIL))), TeamOf(Place(Gatherer(), 3, 4)));

            var firedTicks = EventsOf(result, BattleEventType.GearFired).Select(e => e.Tick).ToList();
            var castTicks = EventsOf(result, BattleEventType.Cast, 0).Select(e => e.Tick).ToList();

            Assert.That(firedTicks.Count, Is.GreaterThan(1));
            Assert.That(castTicks.Count, Is.GreaterThan(firedTicks.Count), "some casts fall inside the cooldown");
            Assert.That(firedTicks.All(castTicks.Contains), Is.True);
            for (int i = 1; i < firedTicks.Count; i++)
            {
                Assert.That(firedTicks[i] - firedTicks[i - 1], Is.GreaterThanOrEqualTo(SimulationRules.GEAR_CAST_WAIT_TICKS));
            }

            Assert.That(castTicks.Any(tick => tick > firedTicks[0] && tick < firedTicks[0] + SimulationRules.GEAR_CAST_WAIT_TICKS), Is.True,
                "a cast inside the cooldown did not fire it");
        }

        /// <summary>At each tick, emits the event and checks the gear; the ticks at which the wearer's gear fired.</summary>
        private static List<int> FiredTicks(BattleState state, PendingEffects pending, int wearer, Func<int, BattleEvent> eventAt, params int[] ticks)
        {
            var fired = new List<int>();
            foreach (int tick in ticks)
            {
                state.Tick = tick;
                int from = state.Events.Count;
                state.Emit(eventAt(tick));
                GearTriggers.Check(state, pending, from);
                if (state.Events.Skip(from).Any(e => e.Type == BattleEventType.GearFired && e.UnitId == wearer))
                {
                    fired.Add(tick);
                }
            }

            return fired;
        }

        [Test]
        public void APieceACastSetsOffWaitsTwoSeconds()
        {
            var state = new BattleState(1, TeamOf(Place(Caster(), 3, 1, gear: Gear(SIGIL))), TeamOf(Place(Gatherer(), 3, 4)));
            int wait = SimulationRules.GEAR_CAST_WAIT_TICKS;

            List<int> fired = FiredTicks(state, new PendingEffects(state), 0, tick => BattleEvent.Cast(tick, 0, 1), 0, wait - 1, wait);

            Assert.That(wait, Is.EqualTo(40));
            Assert.That(fired, Is.EqualTo(new[] { 0, wait }));
        }

        [Test]
        public void APieceItsWearersPassiveSetsOffWaitsFiveSeconds()
        {
            var state = new BattleState(1, TeamOf(Place(Thorny(), 3, 2, gear: Gear(SIGIL))), TeamOf(Place(Gatherer(), 3, 3)));
            int wait = SimulationRules.GEAR_PASSIVE_WAIT_TICKS;

            List<int> fired = FiredTicks(state, new PendingEffects(state), 0,
                tick => BattleEvent.Damaged(tick, 1, 0, 5, false, DamageType.Physical, isThorns: true), 0, SimulationRules.GEAR_CAST_WAIT_TICKS, wait - 1, wait);

            Assert.That(wait, Is.EqualTo(100));
            Assert.That(fired, Is.EqualTo(new[] { 0, wait }));
        }

        [Test]
        public void LandsCritFiresOnTheWearersCritOnly()
        {
            // The wearer 0 and its ally 1 both hit enemy 2; enemy 3 stands next to it.
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 1, gear: Gear(MIRRORBLADE)), Place(Gatherer(), 2, 1)),
                TeamOf(Place(Gatherer(), 3, 3), Place(Gatherer(), 4, 4)));
            var pending = new PendingEffects(state);

            List<int> plain = FiredTicks(state, pending, 0, tick => BattleEvent.Damaged(tick, 2, 0, 40, false, DamageType.Physical), 0);
            List<int> allysCrit = FiredTicks(state, pending, 0, tick => BattleEvent.Damaged(tick, 2, 1, 40, true, DamageType.Physical), 1);
            List<int> ownCrit = FiredTicks(state, pending, 0, tick => BattleEvent.Damaged(tick, 2, 0, 40, true, DamageType.Physical), 2);

            Assert.That(plain, Is.Empty, "not a crit");
            Assert.That(allysCrit, Is.Empty, "an ally's crit");
            Assert.That(ownCrit, Is.EqualTo(new[] { 2 }));
            Assert.That(EventsAt(state, BattleEventType.GearFired).Single().OtherUnitId, Is.EqualTo(3), "the enemy next to the unit it hit");
        }

        [Test]
        public void MirrorbladeSplashIsNotAHit()
        {
            // From the target 1, unit 2 (Bramble Hide, behind the Guard) and the Guard 3 are both 1 cell away: the splash takes the
            // lower id. Unit 4 is 2 cells from the target, out of reach.
            var bramble = new UnitDefinition("Bramble", TestUnits.BIG_HP, 1, attackRange: 6, critEvery: 0, passive: UnitPassive.BrambleHide, passiveAmount: 10);
            TeamSetup teamB = TeamOf(Place(Gatherer(), 3, 3), Place(bramble, 4, 4), Place(Guard(), 4, 3), Place(Gatherer(), 1, 3));
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 1, gear: Gear(MIRRORBLADE))), teamB);
            var pending = new PendingEffects(state);

            state.Emit(BattleEvent.Damaged(0, 1, 0, 40, true, DamageType.Magic));
            GearTriggers.Check(state, pending, 0);
            state.Tick = 1;
            int afterCrit = state.Events.Count;
            pending.ApplyAll();

            BattleEvent splash = EventsAt(state, BattleEventType.Damaged, 2).Single();
            Assert.That(EventsAt(state, BattleEventType.GearFired).Single().OtherUnitId, Is.EqualTo(2));
            Assert.That(splash.Amount, Is.EqualTo(40 * 75 / 100));
            Assert.That(splash.DamageType, Is.EqualTo(DamageType.Magic), "the crit's damage type");
            Assert.That(splash.OtherUnitId, Is.EqualTo(0));
            Assert.That(splash.IsCrit, Is.False, "no crit");
            Assert.That(EventsAt(state, BattleEventType.Guarded), Is.Empty, "no Guard");
            Assert.That(EventsAt(state, BattleEventType.Damaged, 0), Is.Empty, "no Thorns");
            Assert.That(EventsAt(state, BattleEventType.Damaged, 4), Is.Empty);
            Assert.That(state.Units[2].Mana, Is.EqualTo(0), "no mana for the victim");
            Assert.That(state.Units[0].Mana, Is.EqualTo(0), "no mana for the wearer");

            state.Tick = 1 + SimulationRules.GEAR_CAST_WAIT_TICKS;
            GearTriggers.Check(state, pending, afterCrit);
            Assert.That(EventsAt(state, BattleEventType.GearFired), Has.Count.EqualTo(1), "the splash sets off no gear");
        }

        [Test]
        public void MirrorbladeWithNoEnemyNextToTheTargetDoesNotFireNorStartItsWait()
        {
            // Enemy 2 stands 2 cells from the target.
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 1, gear: Gear(MIRRORBLADE))), TeamOf(Place(Gatherer(), 3, 3), Place(Gatherer(), 3, 5)));
            var pending = new PendingEffects(state);

            state.Emit(BattleEvent.Damaged(0, 1, 0, 40, true, DamageType.Physical));
            GearTriggers.Check(state, pending, 0);
            Assert.That(EventsAt(state, BattleEventType.GearFired), Is.Empty);

            state.Grid.Move(state.Units[2], new Cell(4, 4));
            int afterFirstCrit = state.Events.Count;
            state.Emit(BattleEvent.Damaged(0, 1, 0, 40, true, DamageType.Physical));
            GearTriggers.Check(state, pending, afterFirstCrit);

            Assert.That(EventsAt(state, BattleEventType.GearFired).Single().OtherUnitId, Is.EqualTo(2), "no wait was started");
        }

        [Test]
        public void ARoguesFirstAttackCritSetsOffTheMirrorblade()
        {
            // Two Rogues: the Shiv's first attack on the first enemy (tick 10) crits for 150; the second enemy stands next to it.
            UnitDefinition shiv = TraitUnits.ClassUnit("Shiv", ClassIds.ROGUE, damage: 100, attackRange: 1);
            TeamSetup rogues = TraitUnits.ClassTeam(ClassIds.ROGUE, 1, Place(shiv, 3, 2, gear: Gear(MIRRORBLADE)));
            BattleResult result = Fight(rogues, TeamOf(Place(TraitUnits.Idle("First", maxHp: 250), 3, 3), Place(TraitUnits.Idle("Second"), 4, 3)));

            BattleEvent crit = EventsOf(result, BattleEventType.Damaged, 2).First(e => e.OtherUnitId == 0);
            BattleEvent fired = EventsOf(result, BattleEventType.GearFired, 0).First();
            BattleEvent splash = EventsOf(result, BattleEventType.Damaged, 3).First(e => e.OtherUnitId == 0);

            Assert.That(crit.IsCrit, Is.True);
            Assert.That(fired.Tick, Is.EqualTo(crit.Tick));
            Assert.That(fired.OtherUnitId, Is.EqualTo(3));
            Assert.That(splash.Tick, Is.EqualTo(crit.Tick + 1));
            Assert.That(splash.Amount, Is.EqualTo(crit.Amount * 75 / 100));
            Assert.That(splash.IsCrit, Is.False);
        }

        [Test]
        public void TwoCopiesOfAPieceFireSeparately()
        {
            BattleResult result = Fight(TeamOf(Place(Caster(), 3, 1, gear: Gear(SIGIL, SIGIL))), TeamOf(Place(Gatherer(), 3, 4)));

            int firstTick = EventsOf(result, BattleEventType.GearFired).First().Tick;
            var slots = EventsOf(result, BattleEventType.GearFired).Where(e => e.Tick == firstTick).Select(e => e.Amount);
            var shields = EventsOf(result, BattleEventType.ShieldApplied, 0).Where(e => e.Tick == firstTick + 1).Select(e => e.Amount);

            Assert.That(slots, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(shields, Is.EqualTo(new[] { 80, 80 }));
        }

        [Test]
        public void WithoutALivingEnemyTargetAPieceDoesNotFireAndStartsNoCooldown()
        {
            var state = new BattleState(1, TeamOf(Place(Caster(), 3, 1, gear: Gear(TOME))), TeamOf(Place(Gatherer(), 3, 4)));
            var pending = new PendingEffects(state);

            state.Emit(BattleEvent.Cast(0, 0, 0));
            GearTriggers.Check(state, pending, 0);
            int afterSelfCast = state.Events.Count;
            state.Emit(BattleEvent.Cast(0, 0, 1));
            GearTriggers.Check(state, pending, afterSelfCast);

            List<BattleEvent> fired = state.Events.Where(e => e.Type == BattleEventType.GearFired).ToList();
            Assert.That(fired.Count, Is.EqualTo(1), "a cast on itself gives the drain no target; the next cast, the same tick, still fires it");
            Assert.That(fired[0].OtherUnitId, Is.EqualTo(1));
        }

        [Test]
        public void GearFiredTellsTheSlotAmongAllTheUnitsGear()
        {
            var sword = new GearPiece("gear.iron_sword.name", GearKind.Normal, new GearBuff(GearStat.AttackDamage, 15));
            BattleResult result = Fight(TeamOf(Place(Caster(), 3, 1, gear: Gear(sword, TOME))), TeamOf(Place(Gatherer(), 3, 4)));

            BattleEvent gearFired = EventsOf(result, BattleEventType.GearFired).First();

            Assert.That(gearFired.UnitId, Is.EqualTo(0));
            Assert.That(gearFired.OtherUnitId, Is.EqualTo(1));
            Assert.That(gearFired.Amount, Is.EqualTo(1));
        }

        [Test]
        public void WitheringThornWithersTheCastsTargetWithTheNextTicksStatuses()
        {
            BattleResult result = Fight(TeamOf(Place(Caster(), 3, 1, gear: Gear(THORN))), TeamOf(Place(Gatherer(), 3, 4)));

            BattleEvent gearFired = EventsOf(result, BattleEventType.GearFired).First();
            BattleEvent wither = EventsOf(result, BattleEventType.StatusApplied, 1).First();

            Assert.That(gearFired.OtherUnitId, Is.EqualTo(1));
            Assert.That(wither.Tick, Is.EqualTo(gearFired.Tick + 1));
            Assert.That(wither.Status, Is.EqualTo(StatusKind.Wither));
            Assert.That(wither.OtherUnitId, Is.EqualTo(0));
            Assert.That(wither.Amount, Is.EqualTo(80));
        }

        [TestCase(false, TestName = "AWitheredUnitReceivesHalfHealing")]
        [TestCase(true, TestName = "WitherAndPoisonTogetherHalveHealingOnlyOnce")]
        public void WitherHalvesHealingOnce(bool alsoPoisoned)
        {
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 1)), TeamOf(Place(Gatherer(), 3, 4)));
            var pending = new PendingEffects(state);
            BattleUnit unit = state.Units[0];
            unit.Hp = 1000;
            unit.Status.Apply(StatusKind.Wither, 0, 80);
            if (alsoPoisoned)
            {
                unit.Poison.Start(state.Units[1], 1, 0);
            }

            state.Tick = 1;
            pending.AddHeal(unit, unit, 100);
            pending.ApplyAll();

            Assert.That(EventsAt(state, BattleEventType.Healed, 0).Single().Amount, Is.EqualTo(50));
        }

        [Test]
        public void ABurnDoesNotHalveHealing()
        {
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 1)), TeamOf(Place(Gatherer(), 3, 4)));
            var pending = new PendingEffects(state);
            BattleUnit unit = state.Units[0];
            unit.Hp = 1000;
            unit.Burn.Start(state.Units[1], 1, 0);

            state.Tick = 1;
            pending.AddHeal(unit, unit, 100);
            pending.ApplyAll();

            Assert.That(EventsAt(state, BattleEventType.Healed, 0).Single().Amount, Is.EqualTo(100));
        }

        [Test]
        public void GaleCharmPushesTheTargetOneRowAwayFromTheWearersSide()
        {
            BattleResult result = Fight(TeamOf(Place(Caster(), 3, 1, gear: Gear(GALE))), TeamOf(Place(Gatherer(), 3, 4)));

            BattleEvent gearFired = EventsOf(result, BattleEventType.GearFired).First();
            BattleEvent pushed = EventsOf(result, BattleEventType.Moved, 1).First();

            Assert.That(gearFired.OtherUnitId, Is.EqualTo(1));
            Assert.That(pushed.Tick, Is.EqualTo(gearFired.Tick + 1));
            Assert.That(pushed.From, Is.EqualTo(new Cell(3, 4)));
            Assert.That(pushed.To, Is.EqualTo(new Cell(3, 5)));
            Assert.That(pushed.IsForced, Is.True, "a push is not the unit's own step, so it does not turn the unit");
        }

        [Test]
        public void GaleCharmFiresEvenWhenThePushIsBlocked()
        {
            BattleResult result = Fight(TeamOf(Place(Caster(), 3, 1, gear: Gear(GALE))), TeamOf(Place(Gatherer(), 3, 4), Place(Gatherer(), 3, 5)));

            Assert.That(EventsOf(result, BattleEventType.GearFired), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.Moved, 1), Is.Empty);
        }

        [Test]
        public void APushIsBlockedByAnOccupiedCellOrTheEdgeOfTheBoard()
        {
            // Unit 1 has an ally right behind it; unit 3 stands on team B's back row.
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 1)), TeamOf(Place(Gatherer(), 3, 4), Place(Gatherer(), 3, 5), Place(Gatherer(), 5, 5)));
            var pending = new PendingEffects(state);

            pending.AddPush(state.Units[0], state.Units[1]);
            pending.AddPush(state.Units[0], state.Units[3]);
            pending.ApplyAll();

            Assert.That(EventsAt(state, BattleEventType.Moved), Is.Empty);
            Assert.That(state.Units[1].Cell, Is.EqualTo(new Cell(3, 4)));
            Assert.That(state.Units[3].Cell, Is.EqualTo(new Cell(5, 5)));
        }

        [Test]
        public void ATeamATargetIsPushedTowardItsOwnBackRow()
        {
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 1)), TeamOf(Place(Gatherer(), 3, 4)));
            var pending = new PendingEffects(state);

            pending.AddPush(state.Units[1], state.Units[0]);
            pending.ApplyAll();

            BattleEvent pushed = EventsAt(state, BattleEventType.Moved, 0).Single();
            Assert.That(pushed.To, Is.EqualTo(new Cell(3, 0)));
            Assert.That(state.Grid.IsFree(new Cell(3, 1)), Is.True);
        }

        [Test]
        public void AChargingRaiderIsNotPushed()
        {
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 1)), TeamOf(Place(RosterUnits.Raider(), 0, 4)));
            var pending = new PendingEffects(state);
            state.Units[1].BeginCharge(0, 4, RosterUnits.CHARGE_STEP_TICKS);

            pending.AddPush(state.Units[0], state.Units[1]);
            pending.ApplyAll();

            Assert.That(EventsAt(state, BattleEventType.Moved), Is.Empty);
            Assert.That(state.Units[1].Cell, Is.EqualTo(new Cell(0, 4)));
        }

        [Test]
        public void StormglassPrismArcsFromTheTargetToTheNearestOtherEnemy()
        {
            // The cast's target 1 stands at (3, 3); enemy 2 is 2 cells from it, enemy 3 is 3 cells away, out of reach.
            TeamSetup teamB = TeamOf(Place(Gatherer(), 3, 3), Place(Gatherer(), 5, 4), Place(Gatherer(), 0, 5));
            BattleResult result = Fight(TeamOf(Place(Caster(), 3, 1, gear: Gear(PRISM))), teamB);

            BattleEvent gearFired = EventsOf(result, BattleEventType.GearFired).First();
            BattleEvent arc = EventsOf(result, BattleEventType.Damaged, 2).First(e => e.OtherUnitId == 0);

            Assert.That(gearFired.OtherUnitId, Is.EqualTo(2));
            Assert.That(gearFired.From, Is.EqualTo(new Cell(3, 3)), "the jump starts at the target");
            Assert.That(gearFired.To, Is.EqualTo(new Cell(5, 4)), "and ends at the victim");
            Assert.That(arc.Tick, Is.EqualTo(gearFired.Tick + 1));
            Assert.That(arc.Amount, Is.EqualTo(60));
            Assert.That(arc.DamageType, Is.EqualTo(DamageType.Magic));
            Assert.That(EventsOf(result, BattleEventType.Damaged, 3).Where(e => e.OtherUnitId == 0), Is.Empty);
        }

        [Test]
        public void AnArcWithNoEnemyInRangeDoesNotFireNorStartItsCooldown()
        {
            // Enemy 2 stands 3 cells from the target.
            var state = new BattleState(1, TeamOf(Place(Caster(), 3, 1, gear: Gear(PRISM))), TeamOf(Place(Gatherer(), 3, 3), Place(Gatherer(), 0, 5)));
            var pending = new PendingEffects(state);

            state.Emit(BattleEvent.Cast(0, 0, 1));
            GearTriggers.Check(state, pending, 0);
            Assert.That(EventsAt(state, BattleEventType.GearFired), Is.Empty);

            state.Grid.Move(state.Units[2], new Cell(1, 4));
            int afterFirstCast = state.Events.Count;
            state.Emit(BattleEvent.Cast(0, 0, 1));
            GearTriggers.Check(state, pending, afterFirstCast);

            Assert.That(EventsAt(state, BattleEventType.GearFired).Single().OtherUnitId, Is.EqualTo(2), "no cooldown was started");
        }

        [Test]
        public void ArcDamageIsAHitThatAGuardTakesItsShareOf()
        {
            // From the target 1, unit 2 and the Guard 3 are both 1 cell away: the arc takes the lower id, behind the Guard.
            TeamSetup teamB = TeamOf(Place(Gatherer(), 3, 3), Place(Gatherer(), 4, 4), Place(Guard(), 4, 3));
            var state = new BattleState(1, TeamOf(Place(Caster(), 3, 1, gear: Gear(PRISM))), teamB);
            var pending = new PendingEffects(state);

            state.Emit(BattleEvent.Cast(0, 0, 1));
            GearTriggers.Check(state, pending, 0);
            state.Tick = 1;
            pending.ApplyAll();

            BattleEvent guarded = EventsAt(state, BattleEventType.Guarded, 3).Single();
            Assert.That(guarded.OtherUnitId, Is.EqualTo(2));
            Assert.That(guarded.Amount, Is.EqualTo(30));
            Assert.That(EventsAt(state, BattleEventType.Damaged, 2).Single().Amount, Is.EqualTo(30));
            Assert.That(state.Units[2].Mana, Is.EqualTo(SimulationRules.MANA_PER_HIT), "a hit gives mana");
        }

        [Test]
        public void EmberheartAegisBurnsEveryEnemyNextToTheWearer()
        {
            // Enemies 1 and 2 stand next to the wearer, enemy 3 does not. At rank 3, 15 a pulse becomes 18.
            TeamSetup teamB = TeamOf(Place(Gatherer(), 3, 3), Place(Gatherer(), 4, 3), Place(Gatherer(), 0, 5));
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 2, rank: 3, gear: Gear(AEGIS))), teamB);
            var pending = new PendingEffects(state);
            BattleUnit wearer = state.Units[0];

            pending.AddShield(wearer, wearer, 10);
            pending.ApplyAll();
            GearTriggers.Check(state, pending, 0);
            state.Tick = 1;
            pending.ApplyAll();
            state.Tick = 1 + SimulationRules.POISON_PULSE_TICKS;
            pending.ApplyAll();

            List<BattleEvent> burns = EventsAt(state, BattleEventType.BurnApplied);
            List<BattleEvent> pulses = EventsAt(state, BattleEventType.Damaged).Where(e => e.IsBurn).ToList();
            Assert.That(burns.Select(e => e.UnitId), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(burns.All(e => e.Tick == 1 && e.OtherUnitId == 0 && e.Amount == SimulationRules.BURN_TICKS), Is.True);
            Assert.That(pulses.Select(e => e.UnitId), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(pulses.All(e => e.Amount == 18 && e.OtherUnitId == 0), Is.True);
        }

        [Test]
        public void GainsShieldFiresOnAShieldFromAnyGiverButNotOnAnAllysShield()
        {
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 2, gear: Gear(AEGIS)), Place(Gatherer(), 2, 2)), TeamOf(Place(Gatherer(), 3, 3)));
            var pending = new PendingEffects(state);
            BattleUnit wearer = state.Units[0];
            BattleUnit ally = state.Units[1];

            pending.AddShield(ally, ally, 10);
            pending.ApplyAll();
            GearTriggers.Check(state, pending, 0);
            Assert.That(EventsAt(state, BattleEventType.GearFired), Is.Empty, "the ally's own shield");

            int afterAllyShield = state.Events.Count;
            pending.AddShield(ally, wearer, 10);
            pending.ApplyAll();
            GearTriggers.Check(state, pending, afterAllyShield);

            BattleEvent fired = EventsAt(state, BattleEventType.GearFired).Single();
            Assert.That(fired.UnitId, Is.EqualTo(0));
            Assert.That(fired.OtherUnitId, Is.EqualTo(BattleEvent.NO_UNIT), "a burn acts on several units");
        }

        [Test]
        public void EmberheartAegisWithNoEnemyNextToTheWearerDoesNotFireNorStartItsCooldown()
        {
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 1, gear: Gear(AEGIS))), TeamOf(Place(Gatherer(), 3, 4)));
            var pending = new PendingEffects(state);
            BattleUnit wearer = state.Units[0];

            pending.AddShield(wearer, wearer, 10);
            pending.ApplyAll();
            GearTriggers.Check(state, pending, 0);
            Assert.That(EventsAt(state, BattleEventType.GearFired), Is.Empty);

            state.Grid.Move(state.Units[1], new Cell(3, 2));
            int afterFirstShield = state.Events.Count;
            pending.AddShield(wearer, wearer, 10);
            pending.ApplyAll();
            GearTriggers.Check(state, pending, afterFirstShield);

            Assert.That(EventsAt(state, BattleEventType.GearFired), Has.Count.EqualTo(1));
        }

        [Test]
        public void AWardensSigilShieldSetsOffTheEmberheartAegisTheNextTick()
        {
            // A slow caster, so each burn wears off before the next cast.
            BattleResult result = Fight(TeamOf(Place(Caster(attackInterval: 100), 3, 2, gear: Gear(SIGIL, AEGIS))), TeamOf(Place(Gatherer(), 3, 3)));

            int castTick = EventsOf(result, BattleEventType.Cast, 0).First().Tick;
            List<BattleEvent> fired = EventsOf(result, BattleEventType.GearFired, 0);
            BattleEvent shield = EventsOf(result, BattleEventType.ShieldApplied, 0).First();
            BattleEvent burn = EventsOf(result, BattleEventType.BurnApplied, 1).First();
            BattleEvent burnEnded = EventsOf(result, BattleEventType.BurnEnded, 1).First();

            Assert.That((fired[0].Amount, fired[0].Tick), Is.EqualTo((0, castTick)), "the Sigil fires with the cast");
            Assert.That(shield.Tick, Is.EqualTo(castTick + 1));
            Assert.That((fired[1].Amount, fired[1].Tick), Is.EqualTo((1, castTick + 1)), "the Aegis fires with the shield");
            Assert.That(burn.Tick, Is.EqualTo(castTick + 2));
            Assert.That(burn.OtherUnitId, Is.EqualTo(0));
            Assert.That(burnEnded.Tick, Is.EqualTo(burn.Tick + SimulationRules.BURN_TICKS));
        }

        [Test]
        public void BurnAndPoisonPulseSideBySideOnOneUnit()
        {
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 1)), TeamOf(Place(Gatherer(), 3, 4)));
            var pending = new PendingEffects(state);
            BattleUnit source = state.Units[0];
            BattleUnit victim = state.Units[1];

            pending.AddPoison(source, victim, 10);
            pending.AddBurn(source, victim, 20);
            pending.ApplyAll();
            state.Tick = SimulationRules.POISON_PULSE_TICKS;
            pending.ApplyAll();

            List<BattleEvent> pulses = EventsAt(state, BattleEventType.Damaged, 1);
            Assert.That(EventsAt(state, BattleEventType.PoisonApplied, 1), Has.Count.EqualTo(1));
            Assert.That(EventsAt(state, BattleEventType.BurnApplied, 1), Has.Count.EqualTo(1));
            Assert.That(pulses.Select(e => (e.IsPoison, e.IsBurn, e.Amount)), Is.EqualTo(new[] { (true, false, 10), (false, true, 20) }));
        }

        [Test]
        public void ANewBurnReplacesTheOldOne()
        {
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 1)), TeamOf(Place(Gatherer(), 3, 4)));
            var pending = new PendingEffects(state);
            BattleUnit source = state.Units[0];
            BattleUnit victim = state.Units[1];

            pending.AddBurn(source, victim, 10);
            pending.ApplyAll();
            state.Tick = 10;
            pending.AddBurn(source, victim, 30);
            pending.ApplyAll();
            state.Tick = 20;
            pending.ApplyAll();
            state.Tick = 30;
            pending.ApplyAll();

            List<BattleEvent> pulses = EventsAt(state, BattleEventType.Damaged, 1);
            Assert.That(pulses.Select(e => (e.Tick, e.Amount)), Is.EqualTo(new[] { (30, 30) }), "the first burn's pulse at tick 20 is gone");
            Assert.That(victim.Burn.IsActive(10 + SimulationRules.BURN_TICKS), Is.True);
            Assert.That(victim.Burn.IsActive(11 + SimulationRules.BURN_TICKS), Is.False);
        }

        [Test]
        public void ABurnPulseIsNotAHitButFeedsLifesteal()
        {
            // The burner wears a Leech Charm. Burning unit 2 has Thorns and stands behind a Guard; burning unit 3 gathers mana.
            var leech = new GearPiece("gear.leech_charm.name", GearKind.Normal, new GearBuff(GearStat.Lifesteal, 50));
            TeamSetup teamB = TeamOf(Place(Guard(), 3, 3), Place(Thorny(), 3, 4), Place(Gatherer(), 4, 5));
            var state = new BattleState(1, TeamOf(Place(Gatherer(), 3, 1, gear: Gear(leech))), teamB);
            var pending = new PendingEffects(state);
            BattleUnit burner = state.Units[0];
            burner.Hp = 1000;

            pending.AddBurn(burner, state.Units[2], 40);
            pending.AddBurn(burner, state.Units[3], 40);
            pending.ApplyAll();
            state.Tick = SimulationRules.POISON_PULSE_TICKS;
            pending.ApplyAll();

            List<BattleEvent> damaged = EventsAt(state, BattleEventType.Damaged);
            Assert.That(damaged.Select(e => (e.UnitId, e.IsBurn, e.Amount)), Is.EqualTo(new[] { (2, true, 40), (3, true, 40) }), "no Guard share, no Thorns");
            Assert.That(EventsAt(state, BattleEventType.Guarded), Is.Empty);
            Assert.That(state.Units[3].Mana, Is.EqualTo(0), "a pulse gives no mana");
            Assert.That(EventsAt(state, BattleEventType.Healed, 0).Sum(e => e.Amount), Is.EqualTo(40), "half of each pulse heals the burner");
        }

        [Test]
        public void FightStartFiresOnceAtTickZeroAndWarBannerHastesTheWearersColumn()
        {
            // Ally 1 shares the wearer's column, ally 2 does not; the enemy in that column is no ally.
            TeamSetup teamA = TeamOf(Place(Gatherer(), 3, 1, gear: Gear(BANNER)), Place(Gatherer(), 3, 0), Place(Gatherer(), 4, 1));
            BattleResult result = Fight(teamA, TeamOf(Place(Gatherer(), 3, 4)));

            BattleEvent fired = EventsOf(result, BattleEventType.GearFired).Single();
            List<BattleEvent> hastes = EventsOf(result, BattleEventType.StatusApplied).Where(e => e.Status == StatusKind.Haste).ToList();

            Assert.That((fired.Tick, fired.UnitId, fired.OtherUnitId), Is.EqualTo((0, 0, BattleEvent.NO_UNIT)));
            Assert.That(hastes.Select(e => e.UnitId), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(hastes.All(e => e.Tick == 0 && e.Amount == 80 && e.OtherUnitId == 0), Is.True);
        }

        [Test]
        public void HasteEndsWithAStatusEnded()
        {
            BattleResult result = Fight(TeamOf(Place(Gatherer(), 3, 1, gear: Gear(BANNER))), TeamOf(Place(Gatherer(), 3, 4)));

            BattleEvent ended = EventsOf(result, BattleEventType.StatusEnded, 0).Single(e => e.Status == StatusKind.Haste);

            Assert.That(ended.Tick, Is.EqualTo(80));
        }

        [Test]
        public void WarBannerMakesTheWearerAttackFasterWhileTheHasteLasts()
        {
            BattleResult hasted = Fight(TeamOf(Place(Gatherer(), 3, 1, gear: Gear(BANNER))), TeamOf(Place(Gatherer(), 3, 4)));
            BattleResult plain = Fight(TeamOf(Place(Gatherer(), 3, 1)), TeamOf(Place(Gatherer(), 3, 4)));

            int AttacksDuringHaste(BattleResult result) => EventsOf(result, BattleEventType.Attacked, 0).Count(e => e.Tick <= 80);

            Assert.That(AttacksDuringHaste(hasted), Is.GreaterThan(AttacksDuringHaste(plain)));
        }

        [Test]
        public void HasteShortensTheAttackIntervalAndRageStillHalvesIt()
        {
            var state = new BattleState(1, TeamOf(Place(TestUnits.Berserker(), 3, 1)), TeamOf(Place(Gatherer(), 3, 4)));
            BattleUnit unit = state.Units[0];
            unit.Status.Apply(StatusKind.Haste, 0, 80);

            // 22 * 100 / 130 = 16.9.
            Assert.That(unit.AttackIntervalAt(1), Is.EqualTo(16));
            Assert.That(unit.AttackIntervalAt(81), Is.EqualTo(22), "after the haste");

            unit.Hp = 1;

            Assert.That(unit.IsEnraged, Is.True);
            Assert.That(unit.AttackIntervalAt(1), Is.EqualTo(8));
            Assert.That(unit.AttackIntervalAt(81), Is.EqualTo(11));
        }

        [Test]
        public void StartingManaIsToldAtTickZero()
        {
            var vial = new GearPiece("gear.mana_vial.name", GearKind.Normal, new GearBuff(GearStat.StartingMana, 30));
            BattleResult result = Fight(TeamOf(Place(Gatherer(), 3, 1, gear: Gear(vial))), TeamOf(Place(Gatherer(), 3, 4)));

            BattleEvent first = result.Events[0];

            Assert.That(first.Tick, Is.EqualTo(0));
            AssertManaChanged(first, 0, 30);
            Assert.That(EventsOf(result, BattleEventType.ManaChanged, 1), Is.Empty, "a unit without gear tells no mana");
        }
    }
}
