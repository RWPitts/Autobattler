namespace Autobattler.Simulation
{
    /// <summary>
    /// Radiant (2): once a second each living ally near a living Radiant ally heals a share of its own max HP; (4) a bigger
    /// share, from farther. A Radiant unit never heals from its own aura, only from another Radiant unit's, and an ally heals
    /// once a pulse however many Radiant units stand near it. It is ordinary healing: poison and wither halve it.
    /// </summary>
    internal static class RadiantAura
    {
        /// <summary>Queues this tick's heals, on the pulse ticks only; they land with the tick's other healing.</summary>
        public static void Pulse(BattleState state, PendingEffects pending)
        {
            if (state.Tick == 0 || state.Tick % TraitRules.RADIANT_PULSE_TICKS != 0)
            {
                return;
            }

            foreach (BattleUnit ally in state.Units)
            {
                TraitCounts traits = state.TraitsOf(ally.Team);
                if (!IsUp(ally) || !traits.HasOrigin(UnitOrigin.Radiant, TraitRules.ORIGIN_SMALL))
                {
                    continue;
                }

                bool isFull = traits.HasOrigin(UnitOrigin.Radiant, TraitRules.ORIGIN_FULL);
                BattleUnit healer = RadiantNear(state, ally, isFull ? TraitRules.RADIANT_FULL_RANGE : TraitRules.RADIANT_RANGE);
                int amount = ally.MaxHp * (isFull ? TraitRules.RADIANT_FULL_HEAL_PERCENT : TraitRules.RADIANT_HEAL_PERCENT) / 100;
                if (healer != null && amount > 0)
                {
                    pending.AddHeal(healer, ally, amount);
                }
            }
        }

        /// <summary>The first (lowest id) living Radiant ally other than the unit within <paramref name="range"/> cells of it; null with none.</summary>
        private static BattleUnit RadiantNear(BattleState state, BattleUnit ally, int range)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit != ally && unit.Team == ally.Team && IsUp(unit) && unit.Definition.Origin == UnitOrigin.Radiant
                    && BattleGrid.Distance(unit.Cell, ally.Cell) <= range)
                {
                    return unit;
                }
            }

            return null;
        }

        private static bool IsUp(BattleUnit unit)
        {
            return unit.IsAlive && unit.Hp > 0;
        }
    }
}
