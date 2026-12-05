namespace Autobattler.Simulation
{
    /// <summary>
    /// Hollow (2): whenever any unit falls (either team, grown units too), each living Hollow unit heals a share of its max HP.
    /// (4): once a fight per team, the first Hollow unit that would fall lives at 1 HP and heals a bigger share. That save comes
    /// before a Death Ward's, so the team's ward stays ready for the others.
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

        /// <summary>True when the victim's team spends its Hollow save on this blow, which would make it fall: it must live at 1 HP.</summary>
        public static bool TrySpendSave(BattleState state, BattleUnit victim)
        {
            int team = (int)victim.Team;
            if (state.HollowSaveSpent[team] || !state.HasOriginTrait(victim, UnitOrigin.Hollow, TraitRules.ORIGIN_FULL))
            {
                return false;
            }

            state.HollowSaveSpent[team] = true;
            return true;
        }

        /// <summary>The HP the save heals on top of the 1 HP, before healing cuts.</summary>
        public static int SaveHeal(BattleUnit saved)
        {
            return saved.MaxHp * TraitRules.HOLLOW_SAVE_HEAL_PERCENT / 100;
        }
    }
}
