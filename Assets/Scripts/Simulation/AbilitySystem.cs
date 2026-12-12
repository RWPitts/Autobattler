using System;
using System.Collections.Generic;
using System.Linq;

namespace Autobattler.Simulation
{
    /// <summary>Decides whether a unit can cast this tick and, when it does, queues the ability's effects.</summary>
    internal sealed class AbilitySystem
    {
        /// <summary>A range no two cells are ever apart: an arc reaches the next lane at any distance.</summary>
        private const int ANY_DISTANCE = int.MaxValue - 1;

        private readonly BattleState state;
        private readonly BattleGrid grid;
        private readonly PendingEffects effects;

        /// <summary>The enemies the damage effects of the cast being executed reached, each once (what a Cleave counts).</summary>
        private readonly List<BattleUnit> damaged = new List<BattleUnit>();

        /// <summary>The power of the cast being executed, in percent: 100, or a Twin Cast's second firing.</summary>
        private int powerPercent = 100;

        public AbilitySystem(BattleState state, BattleGrid grid, PendingEffects effects)
        {
            this.state = state;
            this.grid = grid;
            this.effects = effects;
        }

        /// <summary>
        /// A cast needs full mana and a valid target; the caller has already checked that the unit may act. A
        /// leap also needs a free cell to land on, and a unit that can move if that cell is not where it stands.
        /// When this returns false the unit carries on as normal (attack or move) and keeps its mana.
        /// </summary>
        public bool TryPlanCast(BattleUnit caster, Cell? blockedCell, out UnitIntent intent)
        {
            intent = default;
            AbilityDefinition ability = caster.Ability;
            if (!caster.IsManaFull)
            {
                return false;
            }

            BattleUnit target = FindTarget(caster, ability);
            if (target == null)
            {
                return false;
            }

            if (ability.HasSwap)
            {
                // A swap moves the caster, so a rooted caster can't swap, like a leap.
                if (!caster.Status.CanMove(state.Tick))
                {
                    return false;
                }

                intent = UnitIntent.Cast(target);
                return true;
            }

            if (!ability.HasLeap)
            {
                intent = UnitIntent.Cast(target);
                return true;
            }

            if (!TryFindLandingCell(caster, target, blockedCell, out Cell landing))
            {
                return false;
            }

            if (landing == caster.Cell)
            {
                intent = UnitIntent.Cast(target);
                return true;
            }

            if (!caster.Status.CanMove(state.Tick))
            {
                return false;
            }

            intent = UnitIntent.CastWithLeap(target, landing);
            return true;
        }

        /// <summary>Casts the ability: queues its effects and uses up the unit's mana and action.</summary>
        public void Execute(BattleUnit caster, UnitIntent intent)
        {
            BattleUnit target = intent.Target;
            damaged.Clear();
            state.Emit(BattleEvent.Cast(state.Tick, caster.Id, target.Id));
            bool isSecondFiring = TwinCast.TakeSecondFiring(caster);
            powerPercent = isSecondFiring ? SimulationRules.TWIN_CAST_POWER_PERCENT : 100;
            caster.ResetMana();
            caster.AttackCooldown = caster.AttackIntervalAt(state.Tick);
            WatchForRecast(caster, target);
            WizardFocus.OnCast(state, caster);
            WarlockCurse.OnCast(state, effects, caster, target);
            Dominate.OnCast(caster, target);

            int lifesteal = LifestealPercent(caster.Ability);
            BattleUnit lastHit = target;
            foreach (AbilityEffect effect in caster.Ability.Effects)
            {
                switch (effect.Kind)
                {
                    case AbilityEffectKind.Damage:
                        lastHit = DealDamage(caster, target, effect, lifesteal) ?? lastHit;
                        break;
                    case AbilityEffectKind.Heal:
                        foreach (BattleUnit ally in AlliesReached(caster, target, effect))
                        {
                            effects.AddHeal(caster, ally, Powered(caster.MoveAmount(effect.Amount)), isMove: true);
                        }

                        break;
                    case AbilityEffectKind.Shield:
                        foreach (BattleUnit ally in AlliesReached(caster, target, effect))
                        {
                            effects.AddShield(caster, ally, Powered(caster.MoveAmount(effect.Amount)));
                        }

                        break;
                    case AbilityEffectKind.Leap:
                        caster.Target = target;
                        break;
                    case AbilityEffectKind.Stun:
                        AddStatus(caster, target, effect, StatusKind.Stun);
                        break;
                    case AbilityEffectKind.Root:
                        AddStatus(caster, target, effect, StatusKind.Root);
                        break;
                    case AbilityEffectKind.Hex:
                        AddStatus(caster, target, effect, StatusKind.Hex);
                        break;
                    case AbilityEffectKind.Swap:
                        effects.AddSwap(caster, target);
                        break;
                    case AbilityEffectKind.Poison:
                        foreach (BattleUnit enemy in EnemiesHit(caster, target, effect))
                        {
                            effects.AddPoison(caster, enemy, Powered(caster.MoveAmount(effect.Amount)));
                        }

                        break;
                    case AbilityEffectKind.Summon:
                        effects.AddSummon(caster, effect.Summoned);
                        break;
                    case AbilityEffectKind.Push:
                        Push(caster, target, effect);
                        break;
                    case AbilityEffectKind.Charm:
                        AddStatus(caster, target, effect, StatusKind.Charm);
                        break;
                    case AbilityEffectKind.Chill:
                        AddStatus(caster, target, effect, StatusKind.Chill);
                        break;
                    case AbilityEffectKind.Burn:
                        foreach (BattleUnit unit in UnitsReached(caster, target, effect))
                        {
                            effects.AddBurn(caster, unit, Powered(caster.ScaleByRank(TraitRules.EMBERBORN_BURN_PER_PULSE)));
                        }

                        break;
                    case AbilityEffectKind.DrainMana:
                        foreach (BattleUnit unit in UnitsReached(caster, target, effect))
                        {
                            effects.AddManaDrain(caster, unit);
                        }

                        break;
                    case AbilityEffectKind.Arc:
                        Arc(caster, lastHit, effect, lifesteal);
                        break;
                    case AbilityEffectKind.ManaBlock:
                        AddStatus(caster, target, effect, StatusKind.ManaBlock);
                        break;
                    case AbilityEffectKind.Cleanse:
                        foreach (BattleUnit ally in AlliesReached(caster, target, effect))
                        {
                            effects.AddCleanse(caster, ally);
                        }

                        break;
                    case AbilityEffectKind.BurnCell:
                        LightCell(caster, target);
                        break;
                    case AbilityEffectKind.AttackSpeedPerHit:
                        if (damaged.Count > 0)
                        {
                            effects.AddStatus(caster, caster, StatusKind.CleaveSpeed, SimulationRules.CLEAVE_SPEED_TICKS, percent: Powered(effect.Amount * damaged.Count));
                        }

                        break;
                }
            }

            if (!isSecondFiring)
            {
                TwinCast.ReadySecondFiring(state, caster);
            }
        }

        /// <summary>A move's amount (damage, healing, a shield, a poison, a status's ticks) at the power of the cast being executed; never below 1.</summary>
        private int Powered(int amount)
        {
            return powerPercent == 100 ? amount : System.Math.Max(1, amount * powerPercent / 100);
        }

        /// <summary>The percent of its hits' damage the move heals its caster: the sum of its lifesteal effects.</summary>
        private static int LifestealPercent(AbilityDefinition ability)
        {
            int percent = 0;
            foreach (AbilityEffect effect in ability.Effects)
            {
                if (effect.Kind == AbilityEffectKind.Lifesteal)
                {
                    percent += effect.Amount;
                }
            }

            return percent;
        }

        /// <summary>
        /// Sets a cell on fire: the target's, or for a Self move the cell of the enemy nearest the caster among those its burst reaches. The
        /// burn is the usual one, at the cast's power.
        /// </summary>
        private void LightCell(BattleUnit caster, BattleUnit target)
        {
            BattleUnit burned = caster.Ability.Targeting == AbilityTargeting.Self ? NearestEnemyInBurst(caster) : target;
            if (burned != null)
            {
                effects.AddCellFire(caster, burned, Powered(caster.ScaleByRank(TraitRules.EMBERBORN_BURN_PER_PULSE)));
            }
        }

        /// <summary>The enemy nearest the caster among those its area effects reach, the lowest id on ties; null when none is reached.</summary>
        private BattleUnit NearestEnemyInBurst(BattleUnit caster)
        {
            BattleUnit nearest = null;
            int nearestDistance = int.MaxValue;
            foreach (AbilityEffect effect in caster.Ability.Effects)
            {
                if (!AbilityDefinition.HitsArea(effect))
                {
                    continue;
                }

                foreach (BattleUnit unit in EnemiesHit(caster, caster, effect))
                {
                    int distance = BattleGrid.Distance(caster.Cell, unit.Cell);
                    if (nearest == null || distance < nearestDistance || (distance == nearestDistance && unit.Id < nearest.Id))
                    {
                        nearest = unit;
                        nearestDistance = distance;
                    }
                }
            }

            return nearest;
        }

        /// <summary>Pushes (or pulls) every unit the effect reaches; the one farthest along the push moves first, so a stacked lane moves together.</summary>
        private void Push(BattleUnit caster, BattleUnit target, AbilityEffect effect)
        {
            foreach (BattleUnit unit in UnitsReached(caster, target, effect).OrderByDescending(unit => PushProgress(unit, effect.Amount)))
            {
                effects.AddPush(caster, unit, effect.Amount);
            }
        }

        /// <summary>How far along a push of <paramref name="rows"/> the unit already stands: higher moves first.</summary>
        private static int PushProgress(BattleUnit unit, int rows)
        {
            return unit.Cell.Row * Math.Sign(rows) * (unit.Team == Team.TeamB ? 1 : -1);
        }

        /// <summary>Hits the living enemy nearest <paramref name="from"/> in a lane next to its lane, at any distance, for the arc's magic damage.</summary>
        private void Arc(BattleUnit caster, BattleUnit from, AbilityEffect effect, int lifesteal)
        {
            BattleUnit victim = NearestEnemy.Besides(state, caster, from, ANY_DISTANCE, unit => Math.Abs(unit.Cell.Column - from.Cell.Column) == 1);
            if (victim != null)
            {
                effects.AddDamage(caster, victim, Powered(caster.MoveAmount(effect.Amount)), DamageType.Magic, false, lifestealPercent: lifesteal);
            }
        }

        /// <summary>
        /// A recast-on-kill cast watches its target until the tick's damage has landed (see <see cref="CastTriggers"/>);
        /// the recast itself watches nothing, so it never recasts.
        /// </summary>
        private static void WatchForRecast(BattleUnit caster, BattleUnit target)
        {
            if (!caster.Ability.RecastOnKill)
            {
                return;
            }

            caster.RecastWatch = caster.IsRecastReady ? null : target;
            caster.IsRecastReady = false;
        }

        /// <summary>
        /// The allies a heal or shield reaches, in unit order: the target and every living ally within the effect's radius
        /// of it, or for the group targetings the caster and every living ally next to it, in its row or in its lane. The
        /// two-ally targeting also reaches the most-hurt ally anywhere (once, if that is the target).
        /// </summary>
        private IEnumerable<BattleUnit> AlliesReached(BattleUnit caster, BattleUnit target, AbilityEffect effect)
        {
            AbilityTargeting targeting = caster.Ability.Targeting;
            BattleUnit second = targeting == AbilityTargeting.MostHurtBackRowAndMostHurtAlly ? Targeting.FindMostHurtAlly(state, caster) : null;
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.IsAlive && unit.Team == caster.Team && (unit == second || IsAllyReached(targeting, effect, caster.Cell, target.Cell, unit.Cell)))
                {
                    yield return unit;
                }
            }
        }

        private static bool IsAllyReached(AbilityTargeting targeting, AbilityEffect effect, Cell casterCell, Cell targetCell, Cell cell)
        {
            switch (targeting)
            {
                case AbilityTargeting.SelfAndAdjacentAllies:
                    return BattleGrid.Distance(casterCell, cell) <= 1;
                case AbilityTargeting.SelfAndRowAllies:
                    return cell.Row == casterCell.Row;
                case AbilityTargeting.SelfAndLaneAllies:
                    return cell.Column == casterCell.Column;
                default:
                    return BattleGrid.Distance(targetCell, cell) <= effect.Radius;
            }
        }

        private BattleUnit FindTarget(BattleUnit caster, AbilityDefinition ability)
        {
            switch (ability.Targeting)
            {
                case AbilityTargeting.CurrentTarget:
                    return CurrentTargetInRange(caster);
                case AbilityTargeting.MostHurtAlly:
                    return Targeting.FindMostHurtAlly(state, caster);
                case AbilityTargeting.SelfAndAdjacentAllies:
                case AbilityTargeting.SelfAndRowAllies:
                case AbilityTargeting.SelfAndLaneAllies:
                    return caster;
                case AbilityTargeting.Self:
                    return IsAroundSelfWasted(caster, ability) ? null : caster;
                case AbilityTargeting.MostHurtBackRowAlly:
                case AbilityTargeting.MostHurtBackRowAndMostHurtAlly:
                    return Targeting.FindMostHurtBackRowAlly(state, caster);
                case AbilityTargeting.EnemyHealer:
                    return Challenge.TaunterOf(state, caster) ?? Targeting.FindHealerEnemy(state, caster);
                case AbilityTargeting.EnemyAreaCaster:
                    return Challenge.TaunterOf(state, caster) ?? Targeting.FindAreaCasterEnemy(state, caster);
                case AbilityTargeting.EnemyOwnLane:
                    return Challenge.TaunterOf(state, caster) ?? Targeting.FindOwnLaneEnemy(state, caster) ?? CurrentTargetInRange(caster);
                default:
                    return Challenge.TaunterOf(state, caster) ?? Targeting.FindBacklineEnemy(state, caster);
            }
        }

        private static BattleUnit CurrentTargetInRange(BattleUnit caster)
        {
            bool inRange = BattleGrid.Distance(caster.Cell, caster.Target.Cell) <= caster.AttackRange;
            return inRange ? caster.Target : null;
        }

        /// <summary>A Self ability that hits an area around the caster waits until its first such effect reaches an enemy; a summon never waits.</summary>
        private bool IsAroundSelfWasted(BattleUnit caster, AbilityDefinition ability)
        {
            foreach (AbilityEffect effect in ability.Effects)
            {
                if (AbilityDefinition.HitsArea(effect))
                {
                    foreach (BattleUnit unused in EnemiesHit(caster, caster, effect))
                    {
                        return false;
                    }

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The free cell next to the target that is nearest to the caster. Ties go to the first cell in the caster's
        /// neighbour order. The caster's own cell counts as free if it is already next to the target.
        /// </summary>
        private bool TryFindLandingCell(BattleUnit caster, BattleUnit target, Cell? blockedCell, out Cell landing)
        {
            landing = default;
            bool found = false;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < BattleGrid.NEIGHBOUR_COUNT; i++)
            {
                if (!BattleGrid.TryGetNeighbour(caster.Team, target.Cell, i, out Cell candidate))
                {
                    continue;
                }

                bool isOwnCell = candidate == caster.Cell;
                if (!isOwnCell && (!grid.IsFree(candidate) || candidate == blockedCell))
                {
                    continue;
                }

                int distance = BattleGrid.Distance(caster.Cell, candidate);
                if (!found || distance < bestDistance)
                {
                    landing = candidate;
                    bestDistance = distance;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>Queues the damage on every unit it reaches; returns the last one hit (the farthest from the caster, first in unit order on ties), or null for none.</summary>
        private BattleUnit DealDamage(BattleUnit caster, BattleUnit target, AbilityEffect effect, int lifesteal)
        {
            int damage = Powered(caster.MoveAmount(effect.Amount));
            BattleUnit last = null;
            foreach (BattleUnit unit in UnitsReached(caster, target, effect))
            {
                effects.AddDamage(caster, unit, damage, effect.DamageType, false, lifestealPercent: lifesteal);
                if (!damaged.Contains(unit))
                {
                    damaged.Add(unit);
                }

                if (last == null || BattleGrid.Distance(caster.Cell, unit.Cell) > BattleGrid.Distance(caster.Cell, last.Cell))
                {
                    last = unit;
                }
            }

            return last;
        }

        private void AddStatus(BattleUnit caster, BattleUnit target, AbilityEffect effect, StatusKind kind)
        {
            foreach (BattleUnit unit in UnitsReached(caster, target, effect))
            {
                effects.AddStatus(caster, unit, kind, Powered(effect.Amount), effect.DelayTicks);
            }
        }

        /// <summary>The units a damage or status effect reaches: the target alone at radius 0, else every enemy in its area.</summary>
        private IEnumerable<BattleUnit> UnitsReached(BattleUnit caster, BattleUnit target, AbilityEffect effect)
        {
            if (effect.Area == AbilityArea.Radius && effect.Radius == 0)
            {
                return new[] { target };
            }

            return EnemiesHit(caster, target, effect);
        }

        /// <summary>
        /// The living enemies an effect reaches, in unit order: the target's lane or row, the cells within its radius of the target,
        /// or within its radius of the caster.
        /// </summary>
        private IEnumerable<BattleUnit> EnemiesHit(BattleUnit caster, BattleUnit target, AbilityEffect effect)
        {
            Cell center = effect.Area == AbilityArea.AroundCaster ? caster.Cell : target.Cell;
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.IsAlive && unit.Team != caster.Team && IsInArea(effect, center, unit.Cell))
                {
                    yield return unit;
                }
            }
        }

        private static bool IsInArea(AbilityEffect effect, Cell center, Cell cell)
        {
            switch (effect.Area)
            {
                case AbilityArea.Lane:
                    return cell.Column == center.Column;
                case AbilityArea.Row:
                    return cell.Row == center.Row;
                default:
                    return BattleGrid.Distance(center, cell) <= effect.Radius;
            }
        }
    }
}
