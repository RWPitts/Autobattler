namespace Autobattler.Simulation
{
    /// <summary>
    /// Wild Growth (Druid capstone): every <see cref="SimulationRules.WILD_GROWTH_TICKS"/> the Druid grows a treant in an empty cell
    /// next to it, with at most <see cref="SimulationRules.WILD_GROWTH_MAX_ALIVE"/> of its Wild Growth treants alive. A Druid whose
    /// move grows a treant grows that one; any other grows its capstone's unit. With no free cell next to it, or at the limit, it
    /// grows the first tick it can after that.
    /// </summary>
    internal static class WildGrowth
    {
        /// <summary>Sets each Wild Growth's first treant one wait after the fight starts.</summary>
        public static void Arm(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.HasCapstone(ClassCapstone.WildGrowth))
                {
                    unit.CapstoneReadyTick = SimulationRules.WILD_GROWTH_TICKS;
                }
            }
        }

        /// <summary>Grows a treant for each living Wild Growth whose wait is over, when it may.</summary>
        public static void Grow(BattleState state)
        {
            int count = state.Units.Count;
            for (int i = 0; i < count; i++)
            {
                BattleUnit unit = state.Units[i];
                if (!unit.HasCapstone(ClassCapstone.WildGrowth) || !unit.IsAlive || unit.Hp <= 0 || state.Tick < unit.CapstoneReadyTick
                    || AliveGrown(state, unit) >= SimulationRules.WILD_GROWTH_MAX_ALIVE)
                {
                    continue;
                }

                UnitDefinition treant = TreantOf(unit);
                Cell? cell = treant != null ? state.Grid.FreeCellNextTo(unit.Cell, FrontOf(unit)) : null;
                if (cell == null)
                {
                    continue;
                }

                state.Emit(BattleEvent.CapstoneFired(state.Tick, unit.Id, BattleEvent.NO_UNIT, ClassCapstone.WildGrowth));
                unit.CapstoneGrown.Add(state.AddSummoned(unit, treant, cell.Value).Id);
                unit.CapstoneReadyTick = state.Tick + SimulationRules.WILD_GROWTH_TICKS;
            }
        }

        private static int AliveGrown(BattleState state, BattleUnit unit)
        {
            int alive = 0;
            foreach (int id in unit.CapstoneGrown)
            {
                if (state.Units[id].IsAlive)
                {
                    alive++;
                }
            }

            return alive;
        }

        /// <summary>The treant the Druid's own move grows, else its capstone's unit; null with neither.</summary>
        private static UnitDefinition TreantOf(BattleUnit unit)
        {
            if (unit.Ability != null)
            {
                foreach (AbilityEffect effect in unit.Ability.Effects)
                {
                    if (effect.Kind == AbilityEffectKind.Summon && effect.Summoned != null)
                    {
                        return effect.Summoned;
                    }
                }
            }

            return unit.CapstoneUnit;
        }

        /// <summary>The cell one row toward the enemy, so the treant grows on the Druid's front side when it can.</summary>
        private static Cell FrontOf(BattleUnit unit)
        {
            int forward = unit.Team == Team.TeamA ? 1 : -1;
            return new Cell(unit.Cell.Column, unit.Cell.Row + forward);
        }
    }
}
