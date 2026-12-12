using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// The fight loop. A fight is a pure function of (seed, team A, team B). Each tick every unit decides from
    /// the same snapshot, then casts and attacks queue their effects, steps are taken, all damage and healing
    /// land, sudden death takes its share (from 30 seconds), and only then do deaths resolve; last, the tick's events fire
    /// ability gear.
    /// </summary>
    public sealed class BattleEngine
    {
        private static readonly StatusKind[] ALL_STATUS_KINDS =
        {
            StatusKind.Stun, StatusKind.Root, StatusKind.Freeze, StatusKind.Hex, StatusKind.Wither, StatusKind.Haste, StatusKind.Chill,
            StatusKind.Charm, StatusKind.SpeedBurst, StatusKind.Curse, StatusKind.Stealth, StatusKind.ManaBlock, StatusKind.HoldOn,
            StatusKind.Taunt, StatusKind.ManaSlow, StatusKind.CleaveSpeed
        };

        private readonly BattleState state;
        private readonly PendingEffects pending;
        private readonly AbilitySystem abilities;
        private readonly ActionPlanner planner;
        private UnitIntent[] intents;

        private BattleEngine(BattleState state)
        {
            this.state = state;
            pending = new PendingEffects(state);
            abilities = new AbilitySystem(state, state.Grid, pending);
            planner = new ActionPlanner(state, new PathFinder(state.Grid), abilities);
            intents = new UnitIntent[state.Units.Count];
            FlankCharge.Arm(state);
            GearEffects.AnnounceStartingMana(state);
            CastTriggers.CheckFightStart(state);
            GearTriggers.CheckFightStart(state, pending);
            StormbornSurge.CheckFightStart(state, pending);
            PaladinVow.CheckFightStart(state, pending);
            WizardFocus.CheckFightStart(state);
            WildGrowth.Arm(state);
            Challenge.CheckFightStart(state);
            SnareTraps.Set(state);
        }

        /// <summary>Plays a whole fight.</summary>
        public static BattleResult Simulate(int seed, TeamSetup teamA, TeamSetup teamB)
        {
            if (teamA == null)
            {
                throw new ArgumentNullException(nameof(teamA));
            }

            if (teamB == null)
            {
                throw new ArgumentNullException(nameof(teamB));
            }

            return new BattleEngine(new BattleState(seed, teamA, teamB)).Run();
        }

        private BattleResult Run()
        {
            BattleWinner? winner = FindWinner();
            while (winner == null && state.Tick < SimulationRules.MAX_TICKS)
            {
                PlayTick();
                winner = FindWinner();
                if (winner == null)
                {
                    FinishTick();
                    state.Tick++;
                }
            }

            BattleWinner result = winner ?? BattleWinner.Draw;
            state.Emit(BattleEvent.FightEnded(state.Tick, result));
            return new BattleResult(result, state.Tick, state.Events, CollectFinalStates());
        }

        private void PlayTick()
        {
            int firstEventOfTick = state.Events.Count;
            if (intents.Length != state.Units.Count)
            {
                intents = new UnitIntent[state.Units.Count];
            }

            for (int i = 0; i < intents.Length; i++)
            {
                BattleUnit unit = state.Units[i];
                intents[i] = unit.IsAlive ? planner.Plan(unit) : default;
            }

            MoveResolver.Resolve(intents, state.Units);

            for (int i = 0; i < intents.Length; i++)
            {
                Act(state.Units[i], intents[i]);
            }

            for (int i = 0; i < intents.Length; i++)
            {
                TakeStep(state.Units[i], intents[i]);
            }

            FlankCharge.CheckSteps(state, pending, intents);
            RadiantAura.Pulse(state, pending);
            pending.ApplyAll();
            Dominate.Land(state);
            BurningCells.Check(state);
            Immunities.ClearImmuneStatuses(state);
            SuddenDeath.Pulse(state);
            RimeBursts.Trigger(state);
            TreantPassives.TriggerSnares(state);
            InterceptSteps.Check(state);
            CastTriggers.Check(state);
            Blink.Check(state);
            RageRules.Announce(state);
            ResolveDeaths();
            Regrowth.Check(state);
            TakeShadowSteps();
            WildGrowth.Grow(state);
            GearTriggers.Check(state, pending, firstEventOfTick);
        }

        private void Act(BattleUnit unit, UnitIntent intent)
        {
            if (intent.Kind == IntentKind.Attack)
            {
                Attack(unit, intent.Target);
            }
            else if (intent.Kind == IntentKind.Cast && !intent.IsBlocked)
            {
                abilities.Execute(unit, intent);
            }
        }

        private void Attack(BattleUnit attacker, BattleUnit target)
        {
            UnitDefinition definition = attacker.Definition;
            attacker.BasicAttackCount++;
            bool isFirstAttack = RogueAmbush.IsFirstAttack(state, attacker, target);
            bool isCrit = isFirstAttack || (attacker.CritEvery > 0 && attacker.BasicAttackCount % attacker.CritEvery == 0);

            bool isBackstab = AttackPassives.IsBackstab(attacker, target);
            bool isExecute = PassiveRules.IsDeadeyeExecute(attacker, target);
            int baseDamage = attacker.AttackDamage;
            if (isBackstab)
            {
                baseDamage *= SimulationRules.BACKSTAB_MULTIPLIER;
            }
            else if (isExecute)
            {
                baseDamage *= SimulationRules.DEADEYE_MULTIPLIER;
            }

            if (attacker.HasCapstone(ClassCapstone.EagleEye) && BattleGrid.Distance(attacker.Cell, target.Cell) > attacker.NormalAttackRange)
            {
                state.Emit(BattleEvent.CapstoneFired(state.Tick, attacker.Id, target.Id, ClassCapstone.EagleEye));
            }

            state.Emit(BattleEvent.Attacked(state.Tick, attacker.Id, target.Id));
            pending.AddDamage(attacker, target, baseDamage, definition.AttackDamageType, isCrit, isBackstab, isBasicAttack: true, isExecute: isExecute,
                halvesArmor: AttackPassives.HalvesArmor(attacker));
            Rampage.HitNeighbours(state, pending, attacker, target, isCrit, AttackPassives.HalvesArmor(attacker));
            AttackPassives.Apply(state, pending, attacker, target, isBackstab, isCrit);
            CurseLink.OnAttack(pending, attacker, target);
            StormbornSurge.OnBasicAttack(state, pending, attacker, target, baseDamage);
            attacker.GainMana(SimulationRules.MANA_PER_ATTACK, state.Tick);
            attacker.AttackCooldown = attacker.AttackIntervalAt(state.Tick);
        }

        private void TakeStep(BattleUnit unit, UnitIntent intent)
        {
            if (!intent.HasDestination || intent.IsBlocked)
            {
                return;
            }

            Cell from = unit.Cell;
            state.Grid.Move(unit, intent.Destination);
            int chargeStepTicks = 0;
            if (intent.Kind == IntentKind.Move)
            {
                unit.MoveCooldown = unit.MoveIntervalAt(state.Tick);
            }
            else if (intent.Kind == IntentKind.Charge)
            {
                chargeStepTicks = unit.ChargeStepTicks;
                unit.MoveCooldown = chargeStepTicks;
                AnnounceCharge(unit, from);
            }

            state.Emit(BattleEvent.Moved(state.Tick, unit.Id, from, intent.Destination, chargeStepTicks));
        }

        private void AnnounceCharge(BattleUnit unit, Cell from)
        {
            if (!unit.ChargeAnnounced)
            {
                unit.ChargeAnnounced = true;
                state.Emit(BattleEvent.ChargeStarted(state.Tick, unit.Id, from, FlankCharge.StopCell(unit), unit.ChargeStepTicks));
                ChargeRiders.OnStarted(state, pending, unit);
            }
        }

        /// <summary>Units at 0 HP or below fall. A thornbush grown here is added to the units as they are walked, and stands at full HP.</summary>
        private void ResolveDeaths()
        {
            for (int i = 0; i < state.Units.Count; i++)
            {
                BattleUnit unit = state.Units[i];
                if (unit.IsAlive && unit.Hp <= 0)
                {
                    unit.MarkDead();
                    state.Grid.Remove(unit);
                    state.Emit(BattleEvent.Died(state.Tick, unit.Id));
                    CastTriggers.CheckFallen(state, unit);
                    RageRules.CheckFallen(state, unit);
                    EmberbornFlames.OnFallen(state, pending, unit);
                    HollowRites.OnFallen(state, pending);
                    WarlockCurse.OnFallen(state, pending, unit);
                    DruidThornbush.OnFallen(state, unit);
                    TreantPassives.OnFallen(state, pending, unit);
                    RimeBursts.OnFallen(state, unit);
                    Martyrdom.OnFallen(state, pending, unit);
                    Bloodlust.OnFallen(state, unit);
                    Challenge.OnFallen(state, unit);
                }
            }
        }

        /// <summary>Each Shadow Step whose hit killed this tick leaps to its prey and attacks it at once; the attack lands with the next tick's damage.</summary>
        private void TakeShadowSteps()
        {
            foreach (BattleUnit unit in state.Units)
            {
                BattleUnit prey = ShadowStep.TryLeap(state, unit);
                if (prey != null)
                {
                    Attack(unit, prey);
                }
            }
        }

        private void FinishTick()
        {
            Dominate.EndExpired(state);
            BurningCells.EndExpired(state);
            foreach (BattleUnit unit in state.Units)
            {
                if (!unit.IsAlive)
                {
                    continue;
                }

                if (unit.AttackCooldown > 0)
                {
                    unit.AttackCooldown--;
                }

                if (unit.MoveCooldown > 0)
                {
                    unit.MoveCooldown--;
                }

                if (unit.TimedRageTicks > 0)
                {
                    unit.TimedRageTicks--;
                }

                if (unit.Shield > 0 && unit.ShieldFadesTick == state.Tick)
                {
                    state.Emit(BattleEvent.ShieldEnded(state.Tick, unit.Id, unit.FadeShield()));
                }

                foreach (StatusKind kind in ALL_STATUS_KINDS)
                {
                    if (unit.Status.EndIfExpired(kind, state.Tick))
                    {
                        state.Emit(BattleEvent.StatusEnded(state.Tick, unit.Id, kind));
                        if (kind == StatusKind.Chill)
                        {
                            unit.ChillsInARow = 0;
                        }
                    }
                }

                if (unit.Poison.EndIfExpired(state.Tick))
                {
                    state.Emit(BattleEvent.PoisonEnded(state.Tick, unit.Id));
                }

                if (unit.Burn.EndIfExpired(state.Tick))
                {
                    state.Emit(BattleEvent.BurnEnded(state.Tick, unit.Id));
                }
            }
        }

        /// <summary>The winner once a side has no living units (a draw if both fell this tick, which the run counts as a loss); null while both fight on.</summary>
        private BattleWinner? FindWinner()
        {
            bool teamAAlive = state.HasLivingUnits(Team.TeamA);
            bool teamBAlive = state.HasLivingUnits(Team.TeamB);

            if (teamAAlive && teamBAlive)
            {
                return null;
            }

            if (!teamAAlive && !teamBAlive)
            {
                return BattleWinner.Draw;
            }

            return teamAAlive ? BattleWinner.TeamA : BattleWinner.TeamB;
        }

        private UnitFinalState[] CollectFinalStates()
        {
            var finalStates = new UnitFinalState[state.Units.Count];
            for (int i = 0; i < finalStates.Length; i++)
            {
                BattleUnit unit = state.Units[i];
                finalStates[i] = new UnitFinalState(unit.Id, unit.HomeTeam, unit.Definition, unit.Rank, unit.Cell,
                    Math.Max(0, unit.Hp), unit.MaxHp, unit.Mana, unit.IsAlive, unit.Summoner?.Id ?? BattleEvent.NO_UNIT);
            }

            return finalStates;
        }
    }
}
