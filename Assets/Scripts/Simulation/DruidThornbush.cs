namespace Autobattler.Simulation
{
    /// <summary>
    /// Druid (2): a Druid that falls leaves a thornbush on its own cell, if the cell is free: a blocker with part of the Druid's
    /// max HP that never moves, attacks or gains mana, but can be hit and keeps its team in the fight like a treant. (3): the
    /// thornbush has Thorns. The thornbush has no class, origin or ability.
    /// </summary>
    internal static class DruidThornbush
    {
        /// <summary>The thornbush's name, a text key.</summary>
        public const string NAME = "unit.thornbush.name";

        /// <summary>
        /// A unit has just fallen and left the board: a Druid with the trait grows its thornbush at once, and so does a Regrowth Druid
        /// without it, which then waits on the thornbush (see <see cref="Regrowth"/>).
        /// </summary>
        public static void OnFallen(BattleState state, BattleUnit fallen)
        {
            bool regrows = Regrowth.IsReady(fallen);
            if ((!regrows && !state.HasClassTrait(fallen, ClassIds.DRUID, TraitRules.CLASS_SMALL)) || !state.Grid.IsFree(fallen.Cell))
            {
                return;
            }

            bool hasThorns = state.HasClassTrait(fallen, ClassIds.DRUID, TraitRules.CLASS_FULL);
            BattleUnit thornbush = state.AddSummoned(fallen, Thornbush(fallen.Definition, hasThorns), fallen.Cell, isThornbush: true);
            if (regrows)
            {
                Regrowth.Plant(state, fallen, thornbush);
            }
        }

        /// <summary>The thornbush's rank 1 stats; <see cref="BattleState.AddSummoned"/> scales them by the Druid's rank.</summary>
        private static UnitDefinition Thornbush(UnitDefinition druid, bool hasThorns)
        {
            int maxHp = System.Math.Max(1, druid.MaxHp * TraitRules.DRUID_THORNBUSH_HP_PERCENT / 100);
            return new UnitDefinition(NAME, maxHp, 1, critEvery: 0, maxMana: 0,
                passive: hasThorns ? UnitPassive.Thorns : UnitPassive.None,
                passiveAmount: hasThorns ? TraitRules.DRUID_THORNBUSH_THORNS : 0);
        }
    }
}
