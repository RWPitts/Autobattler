namespace Autobattler.Simulation
{
    /// <summary>
    /// Fills a unit's mana outside fighting, so it casts at its next action: its ability's trigger (an enemy comes next to
    /// it) and a recast-on-kill whose target fell. Checked after the tick's damage has landed, before the dead are removed,
    /// so it follows the positions the tick ended with and sees a target a Death Ward kept up as alive.
    /// </summary>
    internal static class CastTriggers
    {
        public static void Check(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.IsAlive && unit.Hp > 0 && unit.Ability != null)
                {
                    CheckTrigger(state, unit);
                    CheckRecast(unit);
                }

                unit.RecastWatch = null;
            }
        }

        private static void CheckTrigger(BattleState state, BattleUnit unit)
        {
            AbilityTrigger trigger = unit.Ability.Trigger;
            if (trigger == AbilityTrigger.FullMana || (trigger == AbilityTrigger.FirstEnemyAdjacent && unit.AdjacentEnemiesSeen.Count > 0))
            {
                return;
            }

            bool fired = false;
            foreach (BattleUnit enemy in state.Units)
            {
                if (enemy.IsAlive && enemy.Hp > 0 && enemy.Team != unit.Team && BattleGrid.Distance(unit.Cell, enemy.Cell) <= 1)
                {
                    fired |= unit.AdjacentEnemiesSeen.Add(enemy.Id);
                }
            }

            if (fired)
            {
                unit.FillMana();
            }
        }

        private static void CheckRecast(BattleUnit unit)
        {
            BattleUnit target = unit.RecastWatch;
            if (target != null && target.Hp <= 0)
            {
                unit.FillMana();
                unit.IsRecastReady = true;
            }
        }
    }
}
