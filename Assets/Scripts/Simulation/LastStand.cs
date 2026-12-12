using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// Last Stand (Paladin capstone): once a fight, a Paladin takes a killing blow aimed at an ally next to it in the ally's place.
    /// Its own shield takes what it can, and the rest never drops it below 1 HP. It only acts when no other save (Hold On, a Death
    /// Ward or Undying Rage) kept the ally up.
    /// </summary>
    internal static class LastStand
    {
        /// <summary>The Paladin that takes the blow aimed at <paramref name="victim"/>, spent by this call; null when none is ready.</summary>
        public static BattleUnit TrySpend(BattleState state, BattleUnit victim)
        {
            BattleUnit paladin = ReadyFor(state, victim);
            if (paladin != null)
            {
                paladin.CapstoneSpent = true;
            }

            return paladin;
        }

        /// <summary>Whether a Paladin would take a killing blow aimed at <paramref name="victim"/>, without spending it.</summary>
        public static bool IsReady(BattleState state, BattleUnit victim)
        {
            return ReadyFor(state, victim) != null;
        }

        private static BattleUnit ReadyFor(BattleState state, BattleUnit victim)
        {
            if (!state.HasCapstone(ClassCapstone.LastStand))
            {
                return null;
            }

            foreach (BattleUnit paladin in state.Units)
            {
                if (paladin.HasCapstone(ClassCapstone.LastStand) && !paladin.CapstoneSpent && paladin != victim && paladin.Team == victim.Team
                    && paladin.IsAlive && paladin.Hp > 0 && BattleGrid.Distance(paladin.Cell, victim.Cell) <= 1)
                {
                    return paladin;
                }
            }

            return null;
        }

        /// <summary>The Paladin takes the HP the blow would have cost the ally: told as damage on the Paladin, then as a guard of the ally (like a Guard's split).</summary>
        public static void TakeBlow(BattleState state, BattleUnit paladin, BattleUnit ally, BattleUnit source, int amount, bool isCrit, DamageType type)
        {
            state.Emit(BattleEvent.CapstoneFired(state.Tick, paladin.Id, ally.Id, ClassCapstone.LastStand));
            int absorbed = paladin.AbsorbWithShield(amount);
            int lostHp = Math.Min(amount - absorbed, paladin.Hp - 1);
            paladin.Hp -= lostHp;
            state.Emit(BattleEvent.Damaged(state.Tick, paladin.Id, source.Id, absorbed + lostHp, isCrit, type, absorbed: absorbed));
            state.Emit(BattleEvent.Guarded(state.Tick, paladin.Id, ally.Id, amount));
            if (absorbed > 0 && paladin.Shield == 0)
            {
                Challenge.OnShieldBroken(state, paladin);
            }
        }
    }
}
