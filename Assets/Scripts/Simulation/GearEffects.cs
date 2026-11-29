namespace Autobattler.Simulation
{
    /// <summary>
    /// What ability gear pieces do (see <see cref="GearEffect"/>), and the mana gear gives at the start of a fight. Every
    /// mana change is told with a ManaChanged event; shields and hexes are queued and land with the next tick's. The
    /// wearer's move power never raises these numbers: gear is not the move.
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

        /// <summary>True for an effect that can't fire without a living unit to act on.</summary>
        public static bool NeedsOther(GearEffect effect)
        {
            return effect == GearEffect.DrainTargetMana || effect == GearEffect.HexTarget || effect == GearEffect.NearestAllyGainsMana;
        }

        /// <summary>
        /// The unit the effect acts on besides the wearer: the target if it is a living enemy (a healer's cast on an ally
        /// gives a drain or hex nothing to act on), or the nearest living ally; null for a self effect or when there is none.
        /// </summary>
        public static BattleUnit FindOther(BattleState state, BattleUnit wearer, GearEffect effect, BattleUnit target)
        {
            switch (effect)
            {
                case GearEffect.DrainTargetMana:
                case GearEffect.HexTarget:
                    return GearTriggers.IsUp(target) && target.Team != wearer.Team ? target : null;
                case GearEffect.NearestAllyGainsMana:
                    return NearestAlly(state, wearer);
                default:
                    return null;
            }
        }

        public static void Apply(BattleState state, PendingEffects pending, BattleUnit wearer, GearAbility ability, BattleUnit other)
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
            }
        }

        /// <summary>Gains (or, for a negative change, loses) mana and tells it; a unit with no ability or mana bar, or mana that didn't move, tells nothing.</summary>
        private static void ChangeMana(BattleState state, BattleUnit unit, int change)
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
    }
}
