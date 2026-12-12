using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ShapeUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// The second effects of step 5p.3: Fireball's burning cell, Cleave's attack speed, Mend's cleanse of one and the Pickpocket's mana slow,
    /// plus the burn fix that lets a source that burns again and again keep its pulses. Most tests cast a move or land a hit on a small state
    /// by hand, so the cell, the statuses and the numbers can be read straight off the units.
    /// </summary>
    public class SecondEffectTests
    {
        private const int BURN = TraitRules.EMBERBORN_BURN_PER_PULSE;
        private const int SLOW_CASTER_INTERVAL = 200;

        private static readonly AbilityDefinition FIREBALL = new AbilityDefinition(
            "Fireball", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 10), AbilityEffect.BurnCell());

        private static readonly AbilityDefinition CLEAVE = new AbilityDefinition(
            "Cleave", AbilityTargeting.Self, AbilityEffect.Damage(DamageType.Physical, 10, 1), AbilityEffect.AttackSpeedPerHit(10));

        private static BattleState State(UnitPlacement[] teamA, UnitPlacement[] teamB)
        {
            return new BattleState(1, TeamOf(teamA), TeamOf(teamB));
        }

        private static List<BattleEvent> Of(BattleState state, BattleEventType type)
        {
            return state.Events.Where(e => e.Type == type).ToList();
        }

        /// <summary>The unit plans its cast at the state's tick and casts it, and everything it queued lands (as in a tick). The caster's mana is filled first.</summary>
        private static void Cast(BattleState state, BattleUnit caster, BattleUnit aimsAt = null, Action beforeLanding = null)
        {
            var pending = new PendingEffects(state);
            var abilities = new AbilitySystem(state, state.Grid, pending);
            if (aimsAt != null)
            {
                caster.Target = aimsAt;
            }

            caster.FillMana(state.Tick);
            Assert.IsTrue(abilities.TryPlanCast(caster, null, out UnitIntent intent), "it can cast");
            abilities.Execute(caster, intent);
            beforeLanding?.Invoke();
            pending.ApplyAll();
            BurningCells.Check(state);
        }

        /// <summary>A hit from the thief on the victim lands (as in a tick).</summary>
        private static void Hit(BattleState state, BattleUnit thief, BattleUnit victim)
        {
            var pending = new PendingEffects(state);
            pending.AddDamage(thief, victim, 10, DamageType.Physical, false, isBasicAttack: true);
            pending.ApplyAll();
        }

        private static void Fall(BattleState state, BattleUnit unit)
        {
            unit.Hp = 0;
            unit.MarkDead();
            state.Grid.Remove(unit);
        }

        [Test]
        public void TheNewKindsAreAppendedSoStoredNumbersKeepTheirMeaning()
        {
            Assert.AreEqual(17, (int)AbilityEffectKind.ManaBlock);
            Assert.AreEqual(18, (int)AbilityEffectKind.Cleanse);
            Assert.AreEqual(19, (int)AbilityEffectKind.BurnCell);
            Assert.AreEqual(20, (int)AbilityEffectKind.AttackSpeedPerHit);
            Assert.AreEqual((int)StatusKind.Taunt + 1, (int)StatusKind.ManaSlow);
            Assert.AreEqual((int)StatusKind.ManaSlow + 1, (int)StatusKind.CleaveSpeed);
            Assert.AreEqual((int)BattleEventType.CapstoneFired + 1, (int)BattleEventType.CellFireLit);
            Assert.AreEqual((int)BattleEventType.CellFireLit + 1, (int)BattleEventType.CellFireEnded);
        }

        // ---------------------------------------------------------------- burning cell

        [Test]
        public void AFireballLightsItsTargetsCellForThreeSecondsAndBurnsWhoStandsThere()
        {
            BattleState state = State(new[] { Place(Caster(FIREBALL), 3, 0) }, new[] { Place(Statue(), 3, 3) });
            state.Tick = 5;

            Cast(state, state.Units[0], aimsAt: state.Units[1]);

            BattleEvent lit = Of(state, BattleEventType.CellFireLit).Single();
            BattleEvent burn = Of(state, BattleEventType.BurnApplied).Single();
            Assert.That((lit.UnitId, lit.To, lit.Amount, lit.Tick), Is.EqualTo((0, new Cell(3, 3), SimulationRules.BURNING_CELL_TICKS, 5)));
            Assert.That(SimulationRules.BURNING_CELL_TICKS, Is.EqualTo(60));
            Assert.That((burn.UnitId, burn.OtherUnitId, burn.Amount, burn.Tick), Is.EqualTo((1, 0, SimulationRules.BURN_TICKS, 5)));
            Assert.That(state.Units[1].Burn.PerPulse, Is.EqualTo(BURN));
            Assert.That(state.Units[1].Burn.Source, Is.SameAs(state.Units[0]));
        }

        [Test]
        public void TheBurnIsTheCastersRankAtTheCastsPower()
        {
            BattleState state = State(new[] { Place(Caster(FIREBALL), 3, 0, rank: 3) }, new[] { Place(Statue(), 3, 3) });

            Cast(state, state.Units[0], aimsAt: state.Units[1]);

            Assert.That(state.Units[1].Burn.PerPulse, Is.EqualTo(SimulationRules.ScaleByRank(BURN, 3)));
        }

        [Test]
        public void AUnitThatStaysOnTheFireTakesExactlyThreePulses()
        {
            BattleResult result = Fight(TeamOf(Place(Caster(FIREBALL, attackInterval: SLOW_CASTER_INTERVAL), 3, 0)), TeamOf(Place(Statue(), 3, 3)));

            int cast = EventsOf(result, BattleEventType.Cast, 0).First().Tick;
            var pulses = EventsOf(result, BattleEventType.Damaged, 1).Where(e => e.IsBurn && e.Tick < cast + 100).ToList();
            var applied = EventsOf(result, BattleEventType.BurnApplied, 1).Where(e => e.Tick < cast + 100).ToList();

            Assert.That(pulses.Select(e => e.Tick), Is.EqualTo(new[] { cast + 20, cast + 40, cast + 60 }));
            Assert.That(pulses.All(e => e.Amount == BURN && e.OtherUnitId == 0), Is.True);
            Assert.That(applied.Select(e => e.Tick), Is.EqualTo(new[] { cast }), "the unit is still Burning when the fire is checked again, so the burn is not started twice");
            Assert.That(EventsOf(result, BattleEventType.CellFireEnded, 0).First().Tick, Is.EqualTo(cast + 60));
        }

        [Test]
        public void TheCastersOwnSideIsSafeOnItsFire()
        {
            BattleState state = State(new[] { Place(Caster(FIREBALL), 3, 0), Place(Statue(), 3, 1) }, new[] { Place(Statue(), 3, 4) });
            var cell = new Cell(3, 2);
            BattleUnit owner = state.Units[0];
            BattleUnit ally = state.Units[1];
            BattleUnit enemy = state.Units[2];
            BurningCells.Light(state, owner, Team.TeamA, cell, BURN);

            state.Tick = 1;
            state.Grid.Move(ally, cell);
            BurningCells.Check(state);
            Assert.That(ally.Burn.IsActive(state.Tick), Is.False);
            Assert.That(Of(state, BattleEventType.BurnApplied), Is.Empty);

            state.Grid.Move(ally, new Cell(3, 1));
            state.Grid.Move(enemy, cell);
            BurningCells.Check(state);
            Assert.That(enemy.Burn.IsActive(state.Tick), Is.True);
            Assert.That(Of(state, BattleEventType.BurnApplied).Single().OtherUnitId, Is.EqualTo(owner.Id));
        }

        [Test]
        public void AnEnemyThatStepsOnTheFireLaterBurnsFromThatTickAndNotOnceItHasBurnedOut()
        {
            BattleState state = State(new[] { Place(Caster(FIREBALL), 3, 0) }, new[] { Place(Statue(), 3, 4), Place(Statue(), 2, 4), Place(Statue(), 4, 4) });
            var cell = new Cell(3, 2);
            BattleUnit early = state.Units[1];
            BattleUnit late = state.Units[2];
            BurningCells.Light(state, state.Units[0], Team.TeamA, cell, BURN);

            state.Tick = 30;
            state.Grid.Move(early, cell);
            BurningCells.Check(state);
            Assert.That(Of(state, BattleEventType.BurnApplied).Single().Tick, Is.EqualTo(30));
            Assert.That(early.Burn.IsPulseDue(50), Is.True);

            state.Grid.Move(early, new Cell(3, 4));
            state.Tick = SimulationRules.BURNING_CELL_TICKS;
            state.Grid.Move(late, cell);
            BurningCells.Check(state);
            Assert.That(late.Burn.IsActive(state.Tick), Is.True, "the fire burns through its last tick");

            BurningCells.EndExpired(state);
            Assert.That(Of(state, BattleEventType.CellFireEnded).Single().To, Is.EqualTo(cell));
            Assert.That(state.Fires, Is.Empty);

            state.Grid.Move(late, new Cell(2, 4));
            state.Tick++;
            state.Grid.Move(state.Units[3], cell);
            int appliedBefore = Of(state, BattleEventType.BurnApplied).Count;
            BurningCells.Check(state);
            Assert.That(Of(state, BattleEventType.BurnApplied).Count, Is.EqualTo(appliedBefore), "no fire is left to catch it");
        }

        [Test]
        public void TheFireOutlivesItsCasterAndBurnsTheCellOfATargetTheHitKilled()
        {
            BattleState state = State(new[] { Place(Caster(FIREBALL), 3, 0) }, new[] { Place(RosterUnits.Victim(maxHp: 5), 3, 3), Place(Statue(), 0, 5) });
            BattleUnit caster = state.Units[0];
            BattleUnit victim = state.Units[1];
            BattleUnit walker = state.Units[2];

            Cast(state, caster, aimsAt: victim);

            Assert.That(victim.Hp, Is.LessThanOrEqualTo(0), "the hit killed it");
            Assert.That(Of(state, BattleEventType.CellFireLit).Single().To, Is.EqualTo(new Cell(3, 3)));

            Fall(state, victim);
            Fall(state, caster);
            state.Tick = 20;
            state.Grid.Move(walker, new Cell(3, 3));
            BurningCells.Check(state);

            Assert.That(walker.Burn.IsActive(state.Tick), Is.True);
            Assert.That(walker.Burn.Source, Is.SameAs(caster), "the dead Pyromancer still gets the credit");
        }

        [Test]
        public void AFallenUnitDoesNotCatchFire()
        {
            BattleState state = State(new[] { Place(Caster(FIREBALL), 3, 0) }, new[] { Place(Statue(), 3, 3), Place(Statue(), 2, 3) });
            BurningCells.Light(state, state.Units[0], Team.TeamA, new Cell(3, 3), BURN);
            BurningCells.Light(state, state.Units[0], Team.TeamA, new Cell(2, 3), BURN);
            state.Units[1].Hp = 0;
            state.Units[2].Hp = 0;
            state.Units[2].MarkDead();
            state.Events.Clear();

            BurningCells.Check(state);

            Assert.That(Of(state, BattleEventType.BurnApplied), Is.Empty);
        }

        [Test]
        public void TheSameSideRelightingARefreshesItAndOpposingSidesFiresShareACell()
        {
            BattleState state = State(new[] { Place(Caster(FIREBALL), 3, 0) }, new[] { Place(Caster(FIREBALL), 3, 5) });
            var cell = new Cell(3, 3);

            BurningCells.Light(state, state.Units[0], Team.TeamA, cell, BURN);
            BurningCells.Light(state, state.Units[1], Team.TeamB, cell, BURN);
            state.Tick = 30;
            BurningCells.Light(state, state.Units[0], Team.TeamA, cell, BURN);

            Assert.That(state.Fires.Count, Is.EqualTo(2), "one fire per cell and side");
            Assert.That(state.Fires.Single(f => f.Side == Team.TeamA).LastTick, Is.EqualTo(30 + SimulationRules.BURNING_CELL_TICKS), "refreshed");
            Assert.That(Of(state, BattleEventType.CellFireLit).Count, Is.EqualTo(3), "a refresh is told again");

            state.Tick = SimulationRules.BURNING_CELL_TICKS;
            BurningCells.EndExpired(state);

            Assert.That(state.Fires.Single().Side, Is.EqualTo(Team.TeamA), "team B's older fire went out, team A's burns on");
            Assert.That(Of(state, BattleEventType.CellFireEnded).Single().UnitId, Is.EqualTo(1));
        }

        [Test]
        public void AUnitThatIsAlreadyBurningIsNotBurnedAgainByTheFire()
        {
            BattleState state = State(new[] { Place(Caster(FIREBALL), 3, 0) }, new[] { Place(Statue(), 3, 3) });
            BattleUnit burning = state.Units[1];
            burning.Burn.Start(burning, 7, 0);
            state.Tick = 10;
            BurningCells.Light(state, state.Units[0], Team.TeamA, new Cell(3, 3), BURN);

            BurningCells.Check(state);

            Assert.That(Of(state, BattleEventType.BurnApplied), Is.Empty);
            Assert.That(burning.Burn.PerPulse, Is.EqualTo(7));
        }

        [Test]
        public void ASelfMoveBurnsTheCellOfTheEnemyNearestTheCasterAndLeavesTheFarOneAlone()
        {
            var ward = new AbilityDefinition("Flame Ward", AbilityTargeting.Self, AbilityEffect.Damage(DamageType.Magic, 10, 2), AbilityEffect.BurnCell());
            BattleState state = State(new[] { Place(Caster(ward), 3, 2) }, new[] { Place(Statue(), 3, 4), Place(Statue(), 2, 3), Place(Statue(), 0, 5) });

            Cast(state, state.Units[0]);

            Assert.That(Of(state, BattleEventType.CellFireLit).Single().To, Is.EqualTo(new Cell(2, 3)), "the enemy next to the caster, not the lower id two cells away");
            Assert.That(state.Units[2].Burn.IsActive(state.Tick), Is.True);
            Assert.That(state.Units[1].Burn.IsActive(state.Tick), Is.False);
        }

        [Test]
        public void ASelfMovesNearestTieGoesToTheLowestIdAndItsCellIsReadWhereItStandsOnLanding()
        {
            var ward = new AbilityDefinition("Flame Ward", AbilityTargeting.Self, AbilityEffect.Damage(DamageType.Magic, 10, 1), AbilityEffect.BurnCell());
            BattleState state = State(new[] { Place(Caster(ward), 3, 2) }, new[] { Place(Statue(), 4, 3), Place(Statue(), 2, 3) });

            Cast(state, state.Units[0], beforeLanding: () => state.Grid.Move(state.Units[1], new Cell(4, 4)));

            Assert.That(Of(state, BattleEventType.CellFireLit).Single().To, Is.EqualTo(new Cell(4, 4)), "id 1 won the tie, and burns where it stood on landing");
        }

        [Test]
        public void FlushOutBurnsTheCellItsTargetWasPulledTo()
        {
            var flushOut = new AbilityDefinition("Flush Out", AbilityTargeting.EnemyBackline, AbilityEffect.Damage(DamageType.Magic, 10, 1),
                AbilityEffect.Push(-1, 1), AbilityEffect.BurnCell());
            BattleState state = State(new[] { Place(Caster(flushOut), 3, 0) }, new[] { Place(Statue(), 3, 5) });

            Cast(state, state.Units[0]);

            Assert.That(state.Units[1].Cell, Is.EqualTo(new Cell(3, 4)), "pulled one cell forward");
            Assert.That(Of(state, BattleEventType.CellFireLit).Single().To, Is.EqualTo(new Cell(3, 4)));
            Assert.That(state.Units[1].Burn.IsActive(state.Tick), Is.True);
        }

        [Test]
        public void ABurnCellOnAnAllyTargetingMoveIsRefused()
        {
            Assert.Throws<ArgumentException>(() => new AbilityDefinition("Bad", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(10), AbilityEffect.BurnCell()));
            Assert.DoesNotThrow(() => new AbilityDefinition("Fine", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(10), AbilityEffect.Cleanse()));
        }

        // ---------------------------------------------------------------- burn fix

        [Test]
        public void ABurnThatLandsOnABurningUnitKeepsThePulseRhythmButTakesTheNewSourceAndDamage()
        {
            BattleState state = State(new[] { Place(Statue(), 3, 0), Place(Statue(), 2, 0) }, new[] { Place(Statue(), 3, 3) });
            BattleUnit target = state.Units[2];
            target.Burn.Start(state.Units[0], 10, 0);
            state.Tick = 10;
            var pending = new PendingEffects(state);
            pending.AddBurn(state.Units[1], target, 30);

            pending.ApplyAll();

            Assert.That(target.Burn.Source, Is.SameAs(state.Units[1]));
            Assert.That(target.Burn.PerPulse, Is.EqualTo(30));
            Assert.That(target.Burn.IsPulseDue(20), Is.True, "the pulses stay on the first burn's rhythm");
            Assert.That(target.Burn.IsPulseDue(30), Is.False);
            Assert.That(target.Burn.IsActive(10 + SimulationRules.BURN_TICKS), Is.True, "the duration is extended");
            Assert.That(target.Burn.IsActive(11 + SimulationRules.BURN_TICKS), Is.False);
        }

        [Test]
        public void ANewPoisonStillStartsItsPulsesOverAndABurnOnAUnitNotBurningStartsFresh()
        {
            var poison = new DamageOverTime(SimulationRules.POISON_TICKS, SimulationRules.POISON_PULSE_TICKS);
            poison.Start(null, 5, 0);
            poison.Start(null, 5, 10);
            Assert.That(poison.IsPulseDue(20), Is.False);
            Assert.That(poison.IsPulseDue(30), Is.True, "a poison starts over");

            var burn = new DamageOverTime(SimulationRules.BURN_TICKS, SimulationRules.POISON_PULSE_TICKS);
            burn.Refresh(null, 5, 10);
            Assert.That(burn.IsPulseDue(30), Is.True, "a burn that was not burning starts at once");
        }

        [Test]
        public void AnEmberbornAttackerWhoseIntervalIsUnderAPulseStillBurnsItsTarget()
        {
            UnitDefinition flame = TraitUnits.Unit("Flame", UnitOrigin.Emberborn, damage: 10, attackInterval: 18);
            BattleResult result = Fight(TraitUnits.TeamA(UnitOrigin.Emberborn, 1, Place(flame, 3, 2)), TeamOf(Place(TraitUnits.Idle("Target"), 3, 3)));

            var pulses = EventsOf(result, BattleEventType.Damaged, 2).Where(e => e.IsBurn && e.Tick < 400).ToList();

            Assert.That(pulses.Count, Is.GreaterThan(15), "it burned every 20 ticks the whole time");
            for (int i = 1; i < pulses.Count; i++)
            {
                Assert.That(pulses[i].Tick - pulses[i - 1].Tick, Is.EqualTo(SimulationRules.POISON_PULSE_TICKS));
            }
        }

        // ---------------------------------------------------------------- cleave speed

        private static BattleState CleaveState(params Cell[] enemies)
        {
            return State(new[] { Place(Caster(CLEAVE), 3, 2) }, enemies.Select(cell => Place(Statue(), cell.Column, cell.Row)).ToArray());
        }

        [Test]
        public void CleaveAttacksTenPercentFasterForThreeSecondsForEachEnemyTheDamageReached()
        {
            BattleState state = CleaveState(new Cell(2, 3), new Cell(3, 3), new Cell(4, 3), new Cell(0, 5));
            BattleUnit caster = state.Units[0];
            state.Tick = 4;

            Cast(state, caster);

            BattleEvent applied = Of(state, BattleEventType.StatusApplied).Single(e => e.Status == StatusKind.CleaveSpeed);
            Assert.That((applied.UnitId, applied.OtherUnitId, applied.Amount), Is.EqualTo((0, 0, SimulationRules.CLEAVE_SPEED_TICKS)));
            Assert.That(SimulationRules.CLEAVE_SPEED_TICKS, Is.EqualTo(60));
            Assert.That(caster.CleaveSpeedPercent, Is.EqualTo(30), "three enemies were next to it; the one far away was not reached");
            Assert.That(caster.AttackIntervalAt(5), Is.EqualTo(SimulationRules.DEFAULT_ATTACK_INTERVAL * 100 / 130));
            Assert.That(caster.AttackIntervalAt(4 + SimulationRules.CLEAVE_SPEED_TICKS), Is.EqualTo(15));
            Assert.That(caster.AttackIntervalAt(5 + SimulationRules.CLEAVE_SPEED_TICKS), Is.EqualTo(SimulationRules.DEFAULT_ATTACK_INTERVAL));
        }

        [Test]
        public void ANewCleaveReplacesTheOldBonusAndNeverAddsToIt()
        {
            BattleState state = CleaveState(new Cell(2, 3), new Cell(3, 3), new Cell(4, 3));
            BattleUnit caster = state.Units[0];
            state.Tick = 4;
            Cast(state, caster);
            Assert.That(caster.CleaveSpeedPercent, Is.EqualTo(30));

            state.Grid.Move(state.Units[2], new Cell(0, 5));
            state.Grid.Move(state.Units[3], new Cell(1, 5));
            state.Tick = 10;
            Cast(state, caster);

            Assert.That(caster.CleaveSpeedPercent, Is.EqualTo(10), "replaced by the smaller cleave, not added");
            Assert.That(caster.AttackIntervalAt(11), Is.EqualTo(20 * 100 / 110));
            Assert.That(caster.Status.IsActive(StatusKind.CleaveSpeed, 10 + SimulationRules.CLEAVE_SPEED_TICKS), Is.True, "and it lasts three seconds from the new cast");
        }

        [Test]
        public void CleaveHasNoCapAndCombinesWithHaste()
        {
            var wide = new AbilityDefinition("Reaver", AbilityTargeting.Self, AbilityEffect.Damage(DamageType.Physical, 10, 2), AbilityEffect.AttackSpeedPerHit(10));
            BattleState state = State(
                new[] { Place(Caster(wide), 3, 2) },
                new[] { Place(Statue(), 1, 3), Place(Statue(), 2, 3), Place(Statue(), 3, 3), Place(Statue(), 4, 3), Place(Statue(), 5, 3), Place(Statue(), 3, 4) });
            BattleUnit caster = state.Units[0];
            caster.Status.Apply(StatusKind.Haste, 0, 1000);
            state.Tick = 1;

            Cast(state, caster);

            Assert.That(caster.CleaveSpeedPercent, Is.EqualTo(60), "six enemies, 10% each");
            Assert.That(caster.AttackIntervalAt(2), Is.EqualTo(20 * 100 / (100 + SimulationRules.HASTE_PERCENT) * 100 / 160), "haste, then the cleave");
        }

        // ---------------------------------------------------------------- mend cleanse

        private static AbilityDefinition Mend(bool cleanses, int radius = 0)
        {
            return cleanses
                ? new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(100, radius), AbilityEffect.Cleanse(radius))
                : new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(100, radius));
        }

        private static BattleState MendState(AbilityDefinition mend, params UnitPlacement[] allies)
        {
            return State(new[] { Place(Caster(mend), 3, 0) }.Concat(allies).ToArray(), new[] { Place(Statue(), 3, 5) });
        }

        [Test]
        public void MendFreesAnAllyOfOneEffectInTheOrderStunFreezeRootPoison()
        {
            BattleState state = MendState(Mend(true), Place(Statue(), 3, 1).StartingAtHalfHp());
            BattleUnit ally = state.Units[1];
            ally.Status.Apply(StatusKind.Root, 0, 1000);
            ally.Status.Apply(StatusKind.Stun, 0, 1000);
            ally.Status.Apply(StatusKind.Freeze, 0, 1000);
            ally.Poison.Start(state.Units[2], 5, 0);
            ally.Burn.Start(state.Units[2], 5, 0);

            var expected = new Func<bool>[]
            {
                () => !ally.Status.IsActive(StatusKind.Stun, state.Tick) && ally.Status.IsActive(StatusKind.Freeze, state.Tick),
                () => !ally.Status.IsActive(StatusKind.Freeze, state.Tick) && ally.Status.IsActive(StatusKind.Root, state.Tick),
                () => !ally.Status.IsActive(StatusKind.Root, state.Tick) && ally.Poison.IsActive(state.Tick),
                () => !ally.Poison.IsActive(state.Tick),
            };
            for (int i = 0; i < expected.Length; i++)
            {
                state.Tick = i + 1;
                Cast(state, state.Units[0]);
                Assert.That(expected[i](), Is.True, "after cast " + (i + 1));
            }

            Assert.That(Of(state, BattleEventType.StatusEnded).Select(e => e.Status), Is.EqualTo(new[] { StatusKind.Stun, StatusKind.Freeze, StatusKind.Root }));
            Assert.That(Of(state, BattleEventType.PoisonEnded).Count, Is.EqualTo(1));

            state.Tick = 5;
            Cast(state, state.Units[0]);
            Assert.That(ally.Burn.IsActive(state.Tick), Is.True, "a burn is never cleansed");
            Assert.That(Of(state, BattleEventType.StatusEnded).Count, Is.EqualTo(3), "nothing left to remove");
        }

        [Test]
        public void ThePoisonIsCleansedBeforeTheHealLandsSoAPoisonedAllyGetsTheFullHeal()
        {
            BattleState cleansing = MendState(Mend(true), Place(Statue(), 3, 1).StartingAtHalfHp());
            cleansing.Units[1].Poison.Start(cleansing.Units[2], 5, 0);
            cleansing.Tick = 1;
            Cast(cleansing, cleansing.Units[0]);

            BattleState plain = MendState(Mend(false), Place(Statue(), 3, 1).StartingAtHalfHp());
            plain.Units[1].Poison.Start(plain.Units[2], 5, 0);
            plain.Tick = 1;
            Cast(plain, plain.Units[0]);

            Assert.That(Of(cleansing, BattleEventType.Healed).Single().Amount, Is.EqualTo(100), "the full heal");
            Assert.That(Of(plain, BattleEventType.Healed).Single().Amount, Is.EqualTo(50), "without the cleanse the poison halves it");
        }

        [Test]
        public void ACircleOfMendingFreesEachAllyItHealsOfOneEffectAndNoOneElse()
        {
            BattleState state = MendState(Mend(true, radius: 1), Place(Statue(), 3, 1).StartingAtHalfHp(), Place(Statue(), 2, 1), Place(Statue(), 0, 0));
            BattleUnit target = state.Units[1];
            BattleUnit neighbour = state.Units[2];
            BattleUnit far = state.Units[3];
            foreach (BattleUnit unit in new[] { target, neighbour, far })
            {
                unit.Status.Apply(StatusKind.Stun, 0, 1000);
                unit.Status.Apply(StatusKind.Root, 0, 1000);
            }

            state.Tick = 1;
            Cast(state, state.Units[0]);

            Assert.That(target.Status.IsActive(StatusKind.Stun, 1), Is.False);
            Assert.That(neighbour.Status.IsActive(StatusKind.Stun, 1), Is.False);
            Assert.That(far.Status.IsActive(StatusKind.Stun, 1), Is.True, "it was not healed, so it was not cleansed");
            Assert.That(target.Status.IsActive(StatusKind.Root, 1), Is.True, "only one effect each");
        }

        // ---------------------------------------------------------------- mana slow

        private static UnitDefinition ManaVictim(int maxMana = 100)
        {
            return Statue(maxMana: maxMana, ability: new AbilityDefinition("Hold", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 1)));
        }

        private static BattleState ThiefState(UnitPassive passive, UnitDefinition victim = null)
        {
            var thief = new UnitDefinition("Thief", TestUnits.BIG_HP, 1, attackRange: 6, attackInterval: 100000, critEvery: 0, passive: passive);
            return State(new[] { Place(thief, 3, 2) }, new[] { Place(victim ?? ManaVictim(), 3, 3) });
        }

        [TestCase(UnitPassive.Pickpocket)]
        [TestCase(UnitPassive.Snatch)]
        [TestCase(UnitPassive.LightFingers)]
        [TestCase(UnitPassive.GangUp)]
        [TestCase(UnitPassive.DenOfThieves)]
        [TestCase(UnitPassive.Distract)]
        [TestCase(UnitPassive.CutAndRun)]
        public void EveryPickpocketPassiveSlowsTheManaOfTheEnemyItHits(UnitPassive passive)
        {
            BattleState state = ThiefState(passive);
            state.Tick = 1;

            Hit(state, state.Units[0], state.Units[1]);

            BattleEvent slow = Of(state, BattleEventType.StatusApplied).Single(e => e.Status == StatusKind.ManaSlow);
            Assert.That((slow.UnitId, slow.OtherUnitId, slow.Amount), Is.EqualTo((1, 0, SimulationRules.MANA_SLOW_TICKS)));
            Assert.That(SimulationRules.MANA_SLOW_TICKS, Is.EqualTo(60));
            Assert.That(state.Units[1].Status.IsActive(StatusKind.ManaSlow, 1 + SimulationRules.MANA_SLOW_TICKS), Is.True);
            Assert.That(state.Units[1].Status.IsActive(StatusKind.ManaSlow, 2 + SimulationRules.MANA_SLOW_TICKS), Is.False);
        }

        [Test]
        public void AnotherPassivesHitSlowsNothing()
        {
            BattleState state = ThiefState(UnitPassive.None);

            Hit(state, state.Units[0], state.Units[1]);

            Assert.That(Of(state, BattleEventType.StatusApplied), Is.Empty);
        }

        [Test]
        public void EachHitRefreshesTheSlow()
        {
            BattleState state = ThiefState(UnitPassive.Pickpocket);
            state.Tick = 1;
            Hit(state, state.Units[0], state.Units[1]);
            state.Tick = 40;

            Hit(state, state.Units[0], state.Units[1]);

            Assert.That(state.Units[1].Status.IsActive(StatusKind.ManaSlow, 40 + SimulationRules.MANA_SLOW_TICKS), Is.True);
            Assert.That(state.Units[1].Status.IsActive(StatusKind.ManaSlow, 41 + SimulationRules.MANA_SLOW_TICKS), Is.False);
        }

        [Test]
        public void ATargetWithNoManaBarIsNotSlowed()
        {
            BattleState state = ThiefState(UnitPassive.Pickpocket, Statue());

            Hit(state, state.Units[0], state.Units[1]);

            Assert.That(Of(state, BattleEventType.StatusApplied), Is.Empty);
        }

        [Test]
        public void ASlowedUnitGainsHalfItsManaRoundedDownButAFullFillStillFillsTheBar()
        {
            BattleState state = ThiefState(UnitPassive.Pickpocket);
            BattleUnit victim = state.Units[1];
            state.Tick = 1;
            Hit(state, state.Units[0], victim);
            Assert.That(victim.Mana, Is.EqualTo(SimulationRules.MANA_PER_HIT), "the hit itself gave its full mana before the slow landed");

            victim.ResetMana();
            victim.GainMana(SimulationRules.MANA_PER_ATTACK, state.Tick);
            Assert.That(victim.Mana, Is.EqualTo(5), "10 gives 5");
            victim.GainMana(SimulationRules.MANA_PER_HIT, state.Tick);
            Assert.That(victim.Mana, Is.EqualTo(7), "5 gives 2");
            Assert.That(SimulationRules.SlowedMana(1), Is.EqualTo(0));

            victim.FillMana(state.Tick);
            Assert.That(victim.IsManaFull, Is.True, "a cast trigger's fill is not slowed");
        }

        [Test]
        public void AManaBlockStillBlocksBothTheSlowedGainsAndTheFills()
        {
            BattleState state = ThiefState(UnitPassive.Pickpocket);
            BattleUnit victim = state.Units[1];
            victim.Status.Apply(StatusKind.ManaBlock, 0, 1000);
            victim.Status.Apply(StatusKind.ManaSlow, 0, 1000);
            state.Tick = 1;

            victim.GainMana(10, state.Tick);
            victim.FillMana(state.Tick);

            Assert.That(victim.Mana, Is.EqualTo(0));
        }
    }
}
