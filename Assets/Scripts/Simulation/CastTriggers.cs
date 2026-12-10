namespace Autobattler.Simulation
{
    /// <summary>
    /// Fills a unit's mana outside fighting, so it casts at its next action: its ability's trigger and a recast-on-kill
    /// whose target fell. <see cref="Check"/> runs after the tick's damage has landed, before the dead are removed, so it
    /// follows the positions the tick ended with and sees a target a Death Ward kept up as alive. The fight-start and
    /// ally-falls triggers have their own entry points. A move with two triggers fills on either.
    /// </summary>
    internal static class CastTriggers
    {
        /// <summary>Fills the mana of every unit whose trigger is <see cref="AbilityTrigger.FightStart"/>.</summary>
        public static void CheckFightStart(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.Ability != null && unit.Ability.HasTrigger(AbilityTrigger.FightStart))
                {
                    unit.FillMana(state.Tick);
                }
            }
        }

        /// <summary>A unit has just fallen: fills the mana of its living allies whose trigger is an ally falling (next to them, for the adjacent one).</summary>
        public static void CheckFallen(BattleState state, BattleUnit fallen)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (!unit.IsAlive || unit.Hp <= 0 || unit.Team != fallen.Team || unit.Ability == null)
                {
                    continue;
                }

                bool wasNextToIt = BattleGrid.Distance(unit.Cell, fallen.Cell) <= 1;
                if (unit.Ability.HasTrigger(AbilityTrigger.AllyFalls) || (unit.Ability.HasTrigger(AbilityTrigger.AdjacentAllyFalls) && wasNextToIt))
                {
                    unit.FillMana(state.Tick);
                }
            }
        }

        public static void Check(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.IsAlive && unit.Hp > 0 && unit.Ability != null)
                {
                    CheckTrigger(state, unit);
                    CheckRecast(state, unit);
                }

                unit.RecastWatch = null;
            }
        }

        private static void CheckTrigger(BattleState state, BattleUnit unit)
        {
            AbilityDefinition ability = unit.Ability;
            if (ability.HasTrigger(AbilityTrigger.EnemyReachesBackRow) && unit.BackRowWatch.SeeNewArrivals(state, unit.Team))
            {
                unit.FillMana(state.Tick);
            }

            if (ability.HasTrigger(AbilityTrigger.FirstBelowHalfHp))
            {
                CheckBelowHalfHp(state, unit);
            }

            bool eachEnemy = ability.HasTrigger(AbilityTrigger.EachEnemyAdjacent);
            if (eachEnemy || (ability.HasTrigger(AbilityTrigger.FirstEnemyAdjacent) && unit.AdjacentEnemiesSeen.Count == 0))
            {
                CheckAdjacentEnemies(state, unit);
            }
        }

        /// <summary>Fills the mana the first time in the fight the unit's HP is below half.</summary>
        private static void CheckBelowHalfHp(BattleState state, BattleUnit unit)
        {
            if (!unit.HasDroppedBelowHalfHp && unit.Hp * 2 < unit.MaxHp)
            {
                unit.HasDroppedBelowHalfHp = true;
                unit.FillMana(state.Tick);
            }
        }

        private static void CheckAdjacentEnemies(BattleState state, BattleUnit unit)
        {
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
                unit.FillMana(state.Tick);
            }
        }

        private static void CheckRecast(BattleState state, BattleUnit unit)
        {
            BattleUnit target = unit.RecastWatch;
            if (target != null && target.Hp <= 0)
            {
                unit.FillMana(state.Tick);
                unit.IsRecastReady = true;
            }
        }
    }
}
