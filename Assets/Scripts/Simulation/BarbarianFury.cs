namespace Autobattler.Simulation
{
    /// <summary>
    /// Barbarian rule: a Barbarian's hits deal more for each living enemy next to it. Upgrade: hits on a Barbarian deal less for each
    /// living enemy next to it. Up to <see cref="TraitRules.BARBARIAN_MAX_ENEMIES"/> enemies count (see <see cref="ClassDamage"/>).
    /// </summary>
    internal static class BarbarianFury
    {
        /// <summary>The percent more the source's hit deals; 0 for a unit that is not a Barbarian.</summary>
        public static int DealtPercent(BattleState state, BattleUnit source)
        {
            return state.HasClassRule(source, ClassIds.BARBARIAN) ? CrowdPercent(state, source) : 0;
        }

        /// <summary>The percent less a hit on the victim deals; 0 for a unit without the Barbarian upgrade.</summary>
        public static int TakenPercent(BattleState state, BattleUnit victim)
        {
            return state.HasClassUpgrade(victim, ClassIds.BARBARIAN) ? CrowdPercent(state, victim) : 0;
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
