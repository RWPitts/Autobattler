namespace Autobattler.Simulation
{
    /// <summary>
    /// Rogue rule: a Rogue's first basic attack on each enemy crits. Upgrade: after a Rogue lands a killing blow (not Thorns, poison or
    /// burn), it is Stealthed for a moment: no enemy targets it, and an enemy targeting it picks another (see <see cref="Targeting"/>).
    /// Area damage still hits it.
    /// </summary>
    internal static class RogueAmbush
    {
        /// <summary>True when this basic attack is the Rogue's first on the target; it marks the target as attacked.</summary>
        public static bool IsFirstAttack(BattleState state, BattleUnit attacker, BattleUnit target)
        {
            return state.HasClassRule(attacker, ClassIds.ROGUE) && attacker.AttackedTargets.Add(target.Id);
        }

        /// <summary>The killer's blow dropped the victim; the stealth lands with the tick's statuses.</summary>
        public static void OnKillingBlow(BattleState state, PendingEffects pending, BattleUnit killer, BattleUnit victim)
        {
            if (killer.Team != victim.Team && state.HasClassUpgrade(killer, ClassIds.ROGUE))
            {
                pending.AddStatus(killer, killer, StatusKind.Stealth, TraitRules.ROGUE_STEALTH_TICKS);
            }
        }

        /// <summary>True while no enemy may target the unit.</summary>
        public static bool IsHidden(BattleState state, BattleUnit unit)
        {
            return unit.Status.IsActive(StatusKind.Stealth, state.Tick);
        }
    }
}
