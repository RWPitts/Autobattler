namespace Autobattler.Simulation
{
    /// <summary>
    /// What ability gear pieces do (see <see cref="GearEffect"/>), and the mana gear gives at the start of a fight. Every
    /// mana change is told with a ManaChanged event; shields, statuses, pushes, arc and splash damage and burns are queued and
    /// land with the next tick's. The wearer's move power never raises these numbers: gear is not the move.
    /// </summary>
    internal static class GearEffects
    {
        /// <summary>Tells the mana each unit starts with (only a Mana Vial gives any), so the display starts from it too.</summary>
        public static void AnnounceStartingMana(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.Mana > 0)
                {
                    state.Emit(BattleEvent.ManaChanged(state.Tick, unit.Id, unit.Mana));
                }
            }
        }

        /// <summary>
        /// Whether the effect has something to act on, and the unit it acts on besides the wearer (<paramref name="other"/>, null
        /// for an effect on the wearer alone or on several units). An effect on the target needs a living enemy target (a healer's
        /// cast on an ally gives it nothing to act on); an arc also needs an enemy in range of it, a nearest-ally effect a living
        /// ally, a burn an enemy next to the wearer, and a splash an enemy target (living or not) with another living enemy next to
        /// it. A piece that can't fire neither fires nor starts its wait.
        /// </summary>
        public static bool CanFire(BattleState state, BattleUnit wearer, GearEffect effect, BattleUnit target, out BattleUnit other)
        {
            BattleUnit enemyTarget = GearTriggers.IsUp(target) && target.Team != wearer.Team ? target : null;
            other = null;
            switch (effect)
            {
                case GearEffect.DrainTargetMana:
                case GearEffect.HexTarget:
                case GearEffect.WitherTarget:
                case GearEffect.PushTarget:
                    other = enemyTarget;
                    return other != null;
                case GearEffect.NearestAllyGainsMana:
                    other = NearestAlly(state, wearer);
                    return other != null;
                case GearEffect.ArcFromTarget:
                    other = enemyTarget != null ? ArcVictim(state, wearer, enemyTarget) : null;
                    return other != null;
                case GearEffect.BurnAdjacentEnemies:
                    return HasAdjacentEnemy(state, wearer);
                case GearEffect.SplashNearTarget:
                    other = target != null && target.Team != wearer.Team ? SplashVictim(state, wearer, target) : null;
                    return other != null;
                default:
                    return true;
            }
        }

        /// <summary>Does what the piece does; <paramref name="cause"/> is the event that set it off (a splash takes its hit's damage and type).</summary>
        public static void Apply(BattleState state, PendingEffects pending, BattleUnit wearer, GearAbility ability, BattleUnit other, BattleEvent cause)
        {
            switch (ability.Effect)
            {
                case GearEffect.DrainTargetMana:
                    ChangeMana(state, other, -ability.Amount);
                    break;
                case GearEffect.ShieldSelf:
                    pending.AddShield(wearer, wearer, wearer.ScaleByRank(ability.Amount));
                    break;
                case GearEffect.NearestAllyGainsMana:
                    ChangeMana(state, other, ability.Amount);
                    break;
                case GearEffect.HexTarget:
                    pending.AddStatus(wearer, other, StatusKind.Hex, ability.Ticks);
                    break;
                case GearEffect.GainHalfMana:
                    ChangeMana(state, wearer, wearer.Definition.MaxMana / 2);
                    break;
                case GearEffect.ShieldAndManaSelf:
                    pending.AddShield(wearer, wearer, wearer.ScaleByRank(ability.Amount));
                    ChangeMana(state, wearer, ability.Mana);
                    break;
                case GearEffect.FillMana:
                    ChangeMana(state, wearer, wearer.Definition.MaxMana);
                    break;
                case GearEffect.WitherTarget:
                    pending.AddStatus(wearer, other, StatusKind.Wither, ability.Ticks);
                    break;
                case GearEffect.PushTarget:
                    pending.AddPush(wearer, other);
                    break;
                case GearEffect.ArcFromTarget:
                    pending.AddDamage(wearer, other, wearer.ScaleByRank(ability.Amount), DamageType.Magic, false);
                    break;
                case GearEffect.BurnAdjacentEnemies:
                    BurnAdjacentEnemies(state, pending, wearer, wearer.ScaleByRank(ability.Amount));
                    break;
                case GearEffect.HasteLane:
                    HasteLane(state, pending, wearer, ability.Ticks);
                    break;
                case GearEffect.SplashNearTarget:
                    pending.AddSplash(wearer, other, cause.Amount * ability.Amount / 100, cause.DamageType);
                    break;
            }
        }

        /// <summary>Gains (or, for a negative change, loses) mana and tells it; a unit with no ability or mana bar, or mana that didn't move, tells nothing.</summary>
        public static void ChangeMana(BattleState state, BattleUnit unit, int change)
        {
            int before = unit.Mana;
            if (change >= 0)
            {
                unit.GainMana(change);
            }
            else
            {
                unit.LoseMana(-change);
            }

            if (unit.Mana != before)
            {
                state.Emit(BattleEvent.ManaChanged(state.Tick, unit.Id, unit.Mana));
            }
        }

        /// <summary>The living ally nearest the wearer (Chebyshev distance), ties to the lowest id; null with none.</summary>
        private static BattleUnit NearestAlly(BattleState state, BattleUnit wearer)
        {
            BattleUnit nearest = null;
            int nearestDistance = int.MaxValue;
            foreach (BattleUnit unit in state.Units)
            {
                if (unit == wearer || unit.Team != wearer.Team || !GearTriggers.IsUp(unit))
                {
                    continue;
                }

                int distance = BattleGrid.Distance(wearer.Cell, unit.Cell);
                if (distance < nearestDistance)
                {
                    nearest = unit;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        /// <summary>The living enemy of the wearer nearest the target, other than the target, within ARC_RANGE of it; ties to the lowest id, null with none.</summary>
        internal static BattleUnit ArcVictim(BattleState state, BattleUnit wearer, BattleUnit target)
        {
            return NearestEnemyBesides(state, wearer, target, SimulationRules.ARC_RANGE);
        }

        /// <summary>The living enemy of the wearer nearest the target, other than the target, within 1 cell of it; ties to the lowest id, null with none.</summary>
        private static BattleUnit SplashVictim(BattleState state, BattleUnit wearer, BattleUnit target)
        {
            return NearestEnemyBesides(state, wearer, target, 1);
        }

        private static BattleUnit NearestEnemyBesides(BattleState state, BattleUnit wearer, BattleUnit target, int range)
        {
            BattleUnit nearest = null;
            int nearestDistance = range + 1;
            foreach (BattleUnit unit in state.Units)
            {
                if (unit == target || !IsLivingEnemy(wearer, unit))
                {
                    continue;
                }

                int distance = BattleGrid.Distance(target.Cell, unit.Cell);
                if (distance < nearestDistance)
                {
                    nearest = unit;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        private static bool HasAdjacentEnemy(BattleState state, BattleUnit wearer)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (IsAdjacentEnemy(wearer, unit))
                {
                    return true;
                }
            }

            return false;
        }

        private static void BurnAdjacentEnemies(BattleState state, PendingEffects pending, BattleUnit wearer, int perPulse)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (IsAdjacentEnemy(wearer, unit))
                {
                    pending.AddBurn(wearer, unit, perPulse);
                }
            }
        }

        private static void HasteLane(BattleState state, PendingEffects pending, BattleUnit wearer, int ticks)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.Team == wearer.Team && GearTriggers.IsUp(unit) && unit.Cell.Column == wearer.Cell.Column)
                {
                    pending.AddStatus(wearer, unit, StatusKind.Haste, ticks);
                }
            }
        }

        private static bool IsAdjacentEnemy(BattleUnit wearer, BattleUnit unit)
        {
            return IsLivingEnemy(wearer, unit) && BattleGrid.Distance(wearer.Cell, unit.Cell) <= 1;
        }

        private static bool IsLivingEnemy(BattleUnit wearer, BattleUnit unit)
        {
            return unit.Team != wearer.Team && GearTriggers.IsUp(unit);
        }
    }
}
