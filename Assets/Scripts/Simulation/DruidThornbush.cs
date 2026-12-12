namespace Autobattler.Simulation
{
    /// <summary>
    /// Druid rule: a Druid that falls leaves a thornbush on its own cell, if the cell is free: a blocker with part of the Druid's
    /// max HP that never moves, attacks or gains mana, but can be hit and keeps its team in the fight like a treant. Upgrade: the
    /// thornbush has Thorns. The thornbush has no class, origin or ability. A unit grown in the fight (a treant) has no class rule.
    /// </summary>
    internal static class DruidThornbush
    {
        /// <summary>The thornbush's name, a text key.</summary>
        public const string NAME = "unit.thornbush.name";

        /// <summary>
        /// A unit has just fallen and left the board: a Druid grows its thornbush at once, and a Regrowth Druid that hasn't used it yet
        /// then waits on the thornbush (see <see cref="Regrowth"/>).
        /// </summary>
        public static void OnFallen(BattleState state, BattleUnit fallen)
        {
            if (!state.HasClassRule(fallen, ClassIds.DRUID) || !state.Grid.IsFree(fallen.Cell))
            {
                return;
            }

            bool hasThorns = state.HasClassUpgrade(fallen, ClassIds.DRUID);
            BattleUnit thornbush = state.AddSummoned(fallen, Thornbush(fallen.Definition, hasThorns), fallen.Cell, isThornbush: true);
            if (Regrowth.IsReady(fallen))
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
