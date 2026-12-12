namespace Autobattler.Simulation
{
    /// <summary>
    /// The passives that act as a hit lands (a basic attack or a move; thorns and poison pulses are not hits): a Shatter's
    /// double damage, whose Thorns answer the hit and what those Thorns add, Entwine's root, Snatch's mana theft (and Distract's charm), a Pickpocket's mana slow, and the Gang Up that steals with an
    /// ally's killing blow. Each answer comes from the live state.
    /// </summary>
    internal static class HitPassives
    {
        /// <summary>The hit's damage: doubled, once, on a unit still frozen by a Shatter's burst.</summary>
        public static int Shatter(BattleState state, BattleUnit victim, int amount)
        {
            if (state.Tick > victim.ShatterLastTick)
            {
                return amount;
            }

            victim.ShatterLastTick = -1;
            return amount * SimulationRules.SHATTER_MULTIPLIER;
        }

        /// <summary>
        /// The unit whose Thorns answer a hit on the victim: the victim's own, else the first living ally whose Thicket covers it
        /// (next to it, or in its row for a Briar Wall). Null when none does.
        /// </summary>
        public static BattleUnit FindThorns(BattleState state, BattleUnit victim)
        {
            if (!victim.IsAlive)
            {
                return null;
            }

            if (PassiveFamily.HasThorns(victim.Definition.Passive))
            {
                return victim;
            }

            foreach (BattleUnit ally in state.Units)
            {
                if (ally != victim && ally.Team == victim.Team && IsUp(ally) && PassiveFamily.SharesThorns(ally.Definition.Passive)
                    && IsNextToOrInRow(ally, victim, ally.Definition.Passive == UnitPassive.BriarWall))
                {
                    return ally;
                }
            }

            return null;
        }

        /// <summary>
        /// Once its Thorns hit an attacker back: a Poison Barbs withers the attacker for a while; a Snaring Thicket roots an enemy
        /// that has now set off its Thorns (its own or a covered ally's) SNARING_THICKET_EVERY times, and that enemy's count starts again.
        /// </summary>
        public static void AfterThorns(PendingEffects pending, BattleUnit thorns, BattleUnit attacker)
        {
            UnitPassive passive = thorns.Definition.Passive;
            if (passive == UnitPassive.PoisonBarbs)
            {
                pending.AddStatus(thorns, attacker, StatusKind.Wither, SimulationRules.POISON_BARBS_WITHER_TICKS);
            }

            if (passive != UnitPassive.SnaringThicket)
            {
                return;
            }

            thorns.ThornsSetOffCounts.TryGetValue(attacker.Id, out int count);
            count++;
            if (count >= SimulationRules.SNARING_THICKET_EVERY)
            {
                pending.AddStatus(thorns, attacker, StatusKind.Root, SimulationRules.SNARING_THICKET_ROOT_TICKS);
                count = 0;
            }

            thorns.ThornsSetOffCounts[attacker.Id] = count;
        }

        /// <summary>Entwine roots the first enemy that hits it; a Snatch's first hit (and every 3rd for Light Fingers) empties the target's mana.</summary>
        public static void AfterHit(BattleState state, PendingEffects pending, BattleUnit source, BattleUnit victim)
        {
            if (victim.Definition.Passive == UnitPassive.Entwine && !victim.PassiveSpent && source.Team != victim.Team)
            {
                victim.PassiveSpent = true;
                pending.AddStatus(victim, source, StatusKind.Root, SimulationRules.ENTWINE_ROOT_TICKS);
            }

            if (PassiveFamily.Snatches(source.Definition.Passive))
            {
                Snatch(state, pending, source, victim);
            }

            if (PassiveFamily.Pickpockets(source.Definition.Passive) && source.Team != victim.Team && victim.HasManaBar)
            {
                pending.AddStatus(source, victim, StatusKind.ManaSlow, SimulationRules.MANA_SLOW_TICKS);
            }
        }

        /// <summary>A Distract's first hit also charms the target.</summary>
        private static void Snatch(BattleState state, PendingEffects pending, BattleUnit thief, BattleUnit victim)
        {
            thief.PassiveHitCount++;
            bool isFirst = thief.PassiveHitCount == 1;
            bool isEveryThird = thief.Definition.Passive == UnitPassive.LightFingers && thief.PassiveHitCount % SimulationRules.LIGHT_FINGERS_EVERY == 0;
            if (!isFirst && !isEveryThird)
            {
                return;
            }

            victim.ResetMana();
            if (victim.Ability != null)
            {
                state.Emit(BattleEvent.ManaChanged(state.Tick, victim.Id, victim.Mana));
            }

            if (isFirst && thief.Definition.Passive == UnitPassive.Distract)
            {
                pending.AddStatus(thief, victim, StatusKind.Charm, SimulationRules.DISTRACT_CHARM_TICKS);
            }
        }

        /// <summary>True when the thief is a living Gang Up next to the ally that landed a killing blow (or in its row, for a Den of Thieves).</summary>
        public static bool GangsUpWith(BattleUnit thief, BattleUnit killer)
        {
            return thief != killer && thief.Team == killer.Team && IsUp(thief) && PassiveFamily.GangsUp(thief.Definition.Passive)
                   && IsNextToOrInRow(thief, killer, thief.Definition.Passive == UnitPassive.DenOfThieves);
        }

        private static bool IsNextToOrInRow(BattleUnit unit, BattleUnit other, bool rowCounts)
        {
            return BattleGrid.Distance(unit.Cell, other.Cell) <= 1 || (rowCounts && unit.Cell.Row == other.Cell.Row);
        }

        private static bool IsUp(BattleUnit unit)
        {
            return unit.IsAlive && unit.Hp > 0;
        }
    }
}
