namespace Autobattler.Simulation
{
    /// <summary>
    /// Stormborn (2): each Stormborn unit starts the fight with a speed burst: faster attacks and steps (see
    /// <see cref="BattleUnit.AttackIntervalAt"/> and <see cref="BattleUnit.MoveIntervalAt"/>). (4): every
    /// <see cref="TraitRules.STORMBORN_ARC_EVERY"/>th basic attack of a Stormborn unit also arcs to a second enemy, chosen like
    /// an arc gear piece's, for part of the attack's base damage as magic damage.
    /// </summary>
    internal static class StormbornSurge
    {
        /// <summary>Gives each Stormborn unit with the trait its burst; it lands with tick 0's statuses, like fight-start gear.</summary>
        public static void CheckFightStart(BattleState state, PendingEffects pending)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (state.HasOriginTrait(unit, UnitOrigin.Stormborn, TraitRules.ORIGIN_SMALL))
                {
                    pending.AddStatus(unit, unit, StatusKind.SpeedBurst, TraitRules.STORMBORN_BURST_TICKS);
                }
            }
        }

        /// <summary>The attacker has just made a basic attack on <paramref name="target"/> for <paramref name="baseDamage"/>; its count is already raised.</summary>
        public static void OnBasicAttack(BattleState state, PendingEffects pending, BattleUnit attacker, BattleUnit target, int baseDamage)
        {
            if (attacker.BasicAttackCount % TraitRules.STORMBORN_ARC_EVERY != 0
                || !state.HasOriginTrait(attacker, UnitOrigin.Stormborn, TraitRules.ORIGIN_FULL))
            {
                return;
            }

            BattleUnit second = GearEffects.ArcVictim(state, attacker, target);
            int damage = baseDamage * TraitRules.STORMBORN_ARC_PERCENT / 100;
            if (second != null && damage > 0)
            {
                pending.AddDamage(attacker, second, damage, DamageType.Magic, false);
            }
        }
    }
}
