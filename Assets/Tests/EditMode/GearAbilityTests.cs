using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ProtectionUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Ability gear: each of the 7 pieces, each trigger (a cast, a Guard guarding, Thorns hitting back, a kill, an
    /// adjacent ally falling, first below half HP), the 2 second cooldown, and the GearFired and ManaChanged events.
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
                Assert.That(firedTicks[i] - firedTicks[i - 1], Is.GreaterThanOrEqualTo(SimulationRules.GEAR_COOLDOWN_TICKS));
            }

            Assert.That(castTicks.Any(tick => tick > firedTicks[0] && tick < firedTicks[0] + SimulationRules.GEAR_COOLDOWN_TICKS), Is.True,
                "a cast inside the cooldown did not fire it");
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
