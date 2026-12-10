namespace Autobattler.Simulation
{
    /// <summary>
    /// Warlock (2): a Warlock's cast Curses its enemy target: it takes more damage from hits (see <see cref="ClassDamage"/>), and
    /// remembers its curser. (3): a Cursed unit that falls passes a fresh Curse from the same curser to the nearest living unit of
    /// its team (ties to the lowest id). Curses land with the statuses: the cast's this tick, a passed one the next.
    /// </summary>
    internal static class WarlockCurse
    {
        /// <summary>The caster has just cast on <paramref name="target"/>: a Warlock with the trait, or with Curse Link, Curses its enemy target.</summary>
        public static void OnCast(BattleState state, PendingEffects pending, BattleUnit caster, BattleUnit target)
        {
            if (target != null && target.Team != caster.Team && (state.HasClassTrait(caster, ClassIds.WARLOCK, TraitRules.CLASS_SMALL) || CurseLink.Has(caster)))
            {
                pending.AddStatus(caster, target, StatusKind.Curse, TraitRules.WARLOCK_CURSE_TICKS);
            }
        }

        /// <summary>A unit has just fallen: a Curse on it from a Warlock with Warlock (3) moves to its nearest living ally.</summary>
        public static void OnFallen(BattleState state, PendingEffects pending, BattleUnit fallen)
        {
            BattleUnit curser = fallen.Curser;
            if (curser == null || !fallen.Status.IsActive(StatusKind.Curse, state.Tick)
                || !state.HasClassTrait(curser, ClassIds.WARLOCK, TraitRules.CLASS_FULL))
            {
                return;
            }

            BattleUnit next = NearestAlly(state, fallen);
            if (next != null)
            {
                pending.AddStatus(curser, next, StatusKind.Curse, TraitRules.WARLOCK_CURSE_TICKS);
            }
        }

        /// <summary>The percent more a hit on <paramref name="victim"/> deals while it is Cursed; 0 otherwise.</summary>
        public static int TakenPercent(BattleState state, BattleUnit victim)
        {
            return victim.Status.IsActive(StatusKind.Curse, state.Tick) ? TraitRules.CURSE_DAMAGE_PERCENT : 0;
        }

        private static BattleUnit NearestAlly(BattleState state, BattleUnit fallen)
        {
            BattleUnit nearest = null;
            int nearestDistance = int.MaxValue;
            foreach (BattleUnit unit in state.Units)
            {
                if (unit == fallen || unit.Team != fallen.Team || !unit.IsAlive || unit.Hp <= 0)
                {
                    continue;
                }

                int distance = BattleGrid.Distance(fallen.Cell, unit.Cell);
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
