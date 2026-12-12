namespace Autobattler.Simulation
{
    /// <summary>
    /// Ranger rule: a Ranger's hits deal more for each cell of distance beyond 1 (see <see cref="ClassDamage"/>). Upgrade: the Ranger
    /// reaches one cell farther, for attacks, moves aimed at the current target and the steps toward it (see <see cref="BattleUnit.AttackRange"/>).
    /// </summary>
    internal static class RangerAim
    {
        /// <summary>Gives each Ranger with the upgrade its extra range, when the fight's units are set up.</summary>
        public static void GiveRangeBonus(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (state.HasClassUpgrade(unit, ClassIds.RANGER))
                {
                    unit.RangeBonus = TraitRules.RANGER_BONUS_RANGE;
                }
            }
        }

        /// <summary>The percent a hit from <paramref name="source"/> on <paramref name="victim"/> gains from distance; 0 for a unit that is not a Ranger.</summary>
        public static int BonusPercent(BattleState state, BattleUnit source, BattleUnit victim)
        {
            if (!state.HasClassRule(source, ClassIds.RANGER))
            {
                return 0;
            }

            int cellsBeyondOne = System.Math.Max(0, BattleGrid.Distance(source.Cell, victim.Cell) - 1);
            return cellsBeyondOne * TraitRules.RANGER_DAMAGE_PER_CELL_PERCENT;
        }
    }
}
