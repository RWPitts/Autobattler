namespace Autobattler.Simulation
{
    /// <summary>
    /// Curse Link (Warlock capstone): the Warlock's basic attacks and its move always Curse their enemy target; the move's Curse comes
    /// from the Warlock's class rule (see <see cref="WarlockCurse"/>). While it stands, <see cref="SimulationRules.CURSE_LINK_SHARE_PERCENT"/> of the
    /// damage any Cursed enemy of its side takes also hits every other Cursed enemy. The shared damage is not a hit (like a splash: no
    /// Guard, Thorns, mana or on-hit passive), keeps its damage type, is cut by each receiver's armor or magic resist and is never
    /// shared again; with several Curse Link Warlocks on a side, damage is shared once (see <see cref="PendingEffects"/>).
    /// </summary>
    internal static class CurseLink
    {
        public static bool Has(BattleUnit unit)
        {
            return unit.HasCapstone(ClassCapstone.CurseLink);
        }

        /// <summary>The attacker has just made a basic attack on <paramref name="target"/>: a Curse Link Warlock Curses its enemy.</summary>
        public static void OnAttack(PendingEffects pending, BattleUnit attacker, BattleUnit target)
        {
            if (Has(attacker) && target.Team != attacker.Team)
            {
                pending.AddStatus(attacker, target, StatusKind.Curse, TraitRules.WARLOCK_CURSE_TICKS);
            }
        }

        /// <summary>
        /// The Curse Link Warlock that shares the damage <paramref name="victim"/> takes: the first standing one, in unit order, whose
        /// side is the Cursed victim's enemy; null when the victim isn't Cursed or there is none.
        /// </summary>
        public static BattleUnit SharerFor(BattleState state, BattleUnit victim)
        {
            if (!state.HasCapstone(ClassCapstone.CurseLink) || !victim.Status.IsActive(StatusKind.Curse, state.Tick))
            {
                return null;
            }

            foreach (BattleUnit unit in state.Units)
            {
                if (Has(unit) && unit.IsAlive && unit.Hp > 0 && unit.Team != victim.Team)
                {
                    return unit;
                }
            }

            return null;
        }

        /// <summary>Whether <paramref name="other"/> takes a share of the damage <paramref name="victim"/> took: another standing Cursed unit of its side.</summary>
        public static bool SharesWith(BattleState state, BattleUnit victim, BattleUnit other)
        {
            return other != victim && other.Team == victim.Team && other.IsAlive && other.Hp > 0 && other.Status.IsActive(StatusKind.Curse, state.Tick);
        }
    }
}
