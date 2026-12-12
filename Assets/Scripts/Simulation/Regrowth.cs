namespace Autobattler.Simulation
{
    /// <summary>
    /// Regrowth (Druid capstone): once a fight, a Druid that falls leaves its thornbush on its own cell, as every Druid does
    /// (see <see cref="DruidThornbush"/>). If the thornbush still stands <see cref="SimulationRules.REGROWTH_TICKS"/>
    /// later, the Druid grows back from it: the same unit, on the thornbush's cell, at <see cref="SimulationRules.REGROWTH_HP_PERCENT"/>
    /// of its max HP, with no mana, statuses, shield or target, and the thornbush is gone. Killing the thornbush first stops it; with
    /// the cell taken there is no thornbush and no Regrowth. An Assassin's Edge kill doesn't stop it: coming back is not a save.
    /// </summary>
    internal static class Regrowth
    {
        /// <summary>Whether the fallen unit is a Regrowth Druid that hasn't used it yet, so its thornbush is the one it grows back from.</summary>
        public static bool IsReady(BattleUnit fallen)
        {
            return fallen.HasCapstone(ClassCapstone.Regrowth) && !fallen.CapstoneSpent;
        }

        /// <summary>The Druid's thornbush has grown: Regrowth is spent, and the Druid waits on it.</summary>
        public static void Plant(BattleState state, BattleUnit druid, BattleUnit thornbush)
        {
            druid.CapstoneSpent = true;
            druid.RegrowthBushId = thornbush.Id;
            druid.RegrowthReadyTick = state.Tick + SimulationRules.REGROWTH_TICKS;
        }

        /// <summary>After the tick's deaths: each waiting Druid whose thornbush has fallen stops waiting, and one whose wait is over grows back.</summary>
        public static void Check(BattleState state)
        {
            if (!state.HasCapstone(ClassCapstone.Regrowth))
            {
                return;
            }

            foreach (BattleUnit druid in state.Units)
            {
                if (!druid.HasCapstone(ClassCapstone.Regrowth) || druid.IsAlive || druid.RegrowthBushId == BattleEvent.NO_UNIT)
                {
                    continue;
                }

                BattleUnit thornbush = state.Units[druid.RegrowthBushId];
                if (!thornbush.IsAlive)
                {
                    druid.RegrowthBushId = BattleEvent.NO_UNIT;
                }
                else if (state.Tick >= druid.RegrowthReadyTick)
                {
                    GrowBack(state, druid, thornbush);
                }
            }
        }

        private static void GrowBack(BattleState state, BattleUnit druid, BattleUnit thornbush)
        {
            state.Emit(BattleEvent.CapstoneFired(state.Tick, druid.Id, thornbush.Id, ClassCapstone.Regrowth));
            druid.RegrowthBushId = BattleEvent.NO_UNIT;
            Cell cell = thornbush.Cell;
            thornbush.MarkDead();
            state.Grid.Remove(thornbush);

            int hp = System.Math.Max(1, druid.MaxHp * SimulationRules.REGROWTH_HP_PERCENT / 100);
            druid.Revive(cell, hp, state.Tick);
            state.Grid.Place(druid);
            state.Emit(BattleEvent.Regrew(state.Tick, druid.Id, thornbush.Id, cell, hp));
        }
    }
}
