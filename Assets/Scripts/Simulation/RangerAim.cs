namespace Autobattler.Simulation
{
    /// <summary>
    /// Ranger (2): a Ranger's hits deal more for each cell of distance beyond 1 (see <see cref="ClassDamage"/>). (3): Rangers reach
    /// one cell farther, for attacks, moves aimed at the current target and the steps toward it (see <see cref="BattleUnit.AttackRange"/>).
    /// </summary>
    internal static class RangerAim
    {
        /// <summary>Gives each Ranger of a team with Ranger (3) its extra range, when the fight's units are set up.</summary>
        public static void GiveRangeBonus(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (state.HasClassTrait(unit, ClassIds.RANGER, TraitRules.CLASS_FULL))
                {
                    unit.RangeBonus = TraitRules.RANGER_BONUS_RANGE;
                }
            }
        }

        /// <summary>The percent a hit from <paramref name="source"/> on <paramref name="victim"/> gains from distance; 0 for a unit without the trait.</summary>
        public static int BonusPercent(BattleState state, BattleUnit source, BattleUnit victim)
        {
            if (!state.HasClassTrait(source, ClassIds.RANGER, TraitRules.CLASS_SMALL))
            {
                return 0;
            }

            int cellsBeyondOne = System.Math.Max(0, BattleGrid.Distance(source.Cell, victim.Cell) - 1);
            return cellsBeyondOne * TraitRules.RANGER_DAMAGE_PER_CELL_PERCENT;
        }
    }
}
