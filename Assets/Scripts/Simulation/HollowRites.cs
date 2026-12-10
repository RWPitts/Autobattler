namespace Autobattler.Simulation
{
    /// <summary>
    /// Hollow (2): whenever any unit falls (either team, grown units too), each living Hollow unit heals a share of its max HP.
    /// (4): below half HP, a Hollow unit takes less damage from hits (see <see cref="ClassDamage"/>).
    /// </summary>
    internal static class HollowRites
    {
        /// <summary>A unit has just fallen: queues each Hollow unit's heal, landing with the next tick's healing.</summary>
        public static void OnFallen(BattleState state, PendingEffects pending)
        {
            foreach (BattleUnit unit in state.Units)
            {
                int amount = unit.MaxHp * TraitRules.HOLLOW_HEAL_PERCENT / 100;
                if (unit.IsAlive && unit.Hp > 0 && amount > 0 && state.HasOriginTrait(unit, UnitOrigin.Hollow, TraitRules.ORIGIN_SMALL))
                {
                    pending.AddHeal(unit, unit, amount);
                }
            }
        }

        /// <summary>The percent less a hit on the victim deals: Hollow (4) below half HP, else 0.</summary>
        public static int TakenPercent(BattleState state, BattleUnit victim)
        {
            bool belowHalf = victim.Hp * 2 < victim.MaxHp;
            return belowHalf && state.HasOriginTrait(victim, UnitOrigin.Hollow, TraitRules.ORIGIN_FULL) ? TraitRules.HOLLOW_VEIL_PERCENT : 0;
        }
    }
}
