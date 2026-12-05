namespace Autobattler.Simulation
{
    /// <summary>
    /// Paladin (2): each Paladin starts the fight with a shield of a share of its max HP. (3): the living ally on the cell directly
    /// behind it in its column (one row toward its own back edge) gets a shield of the same share of its own max HP. The shields
    /// land with tick 0's shields, like fight-start gear, and fade as every shield does.
    /// </summary>
    internal static class PaladinVow
    {
        public static void CheckFightStart(BattleState state, PendingEffects pending)
        {
            foreach (BattleUnit paladin in state.Units)
            {
                if (!state.HasClassTrait(paladin, ClassIds.PALADIN, TraitRules.CLASS_SMALL))
                {
                    continue;
                }

                Shield(pending, paladin, paladin);
                BattleUnit behind = state.HasClassTrait(paladin, ClassIds.PALADIN, TraitRules.CLASS_FULL) ? AllyBehind(state, paladin) : null;
                if (behind != null)
                {
                    Shield(pending, paladin, behind);
                }
            }
        }

        private static void Shield(PendingEffects pending, BattleUnit paladin, BattleUnit target)
        {
            int amount = target.MaxHp * TraitRules.PALADIN_SHIELD_PERCENT / 100;
            if (amount > 0)
            {
                pending.AddShield(paladin, target, amount);
            }
        }

        /// <summary>The living ally one row behind the Paladin in its column (row - 1 for team A, row + 1 for team B); null with none.</summary>
        private static BattleUnit AllyBehind(BattleState state, BattleUnit paladin)
        {
            var behind = new Cell(paladin.Cell.Column, paladin.Cell.Row + (paladin.Team == Team.TeamA ? -1 : 1));
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.Team == paladin.Team && unit.IsAlive && unit.Hp > 0 && unit.Cell == behind)
                {
                    return unit;
                }
            }

            return null;
        }
    }
}
