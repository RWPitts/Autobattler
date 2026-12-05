namespace Autobattler.Simulation
{
    /// <summary>
    /// Barbarian (2): a Barbarian's hits deal more for each living enemy next to it. (3): hits on a Barbarian deal less for each
    /// living enemy next to it. Up to <see cref="TraitRules.BARBARIAN_MAX_ENEMIES"/> enemies count (see <see cref="ClassDamage"/>).
    /// </summary>
    internal static class BarbarianFury
    {
        /// <summary>The percent more the source's hit deals; 0 for a unit without the trait.</summary>
        public static int DealtPercent(BattleState state, BattleUnit source)
        {
            return state.HasClassTrait(source, ClassIds.BARBARIAN, TraitRules.CLASS_SMALL) ? CrowdPercent(state, source) : 0;
        }

        /// <summary>The percent less a hit on the victim deals; 0 for a unit without Barbarian (3).</summary>
        public static int TakenPercent(BattleState state, BattleUnit victim)
        {
            return state.HasClassTrait(victim, ClassIds.BARBARIAN, TraitRules.CLASS_FULL) ? CrowdPercent(state, victim) : 0;
        }

        private static int CrowdPercent(BattleState state, BattleUnit barbarian)
        {
            int enemies = 0;
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.Team != barbarian.Team && unit.IsAlive && unit.Hp > 0 && BattleGrid.Distance(unit.Cell, barbarian.Cell) <= 1)
                {
                    enemies++;
                }
            }

            return System.Math.Min(enemies, TraitRules.BARBARIAN_MAX_ENEMIES) * TraitRules.BARBARIAN_PER_ENEMY_PERCENT;
        }
    }
}
