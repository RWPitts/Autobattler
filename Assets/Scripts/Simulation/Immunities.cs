namespace Autobattler.Simulation
{
    /// <summary>
    /// Which effects a unit is immune to right now, from every source (a Steadfast Line shield, a Stand Fast, a Battle Trance, a Hallowed Ground next to it), and the gate statuses
    /// and pushes pass through. A blocked status or push lands with no event; <see cref="ClearImmuneStatuses"/> ends the
    /// statuses a unit already had when it became immune.
    /// </summary>
    internal static class Immunities
    {
        private static readonly StatusKind[] BLOCKABLE = { StatusKind.Stun, StatusKind.Root, StatusKind.Freeze, StatusKind.Charm };
        private const Immunity HALLOWED_GROUND = Immunity.Stun | Immunity.Root | Immunity.Freeze | Immunity.Charm;

        /// <summary>Every effect the unit is immune to at this tick.</summary>
        public static Immunity Of(BattleState state, BattleUnit unit)
        {
            return OwnImmunity(state, unit) | (HallowedClericFor(state, unit) != null ? HALLOWED_GROUND : Immunity.None);
        }

        /// <summary>What the unit is immune to by its own shield, passive or rage, without an aura from an ally.</summary>
        private static Immunity OwnImmunity(BattleState state, BattleUnit unit)
        {
            return ShieldRiders.ImmunityHeld(unit) | StandFast(state, unit) | BattleTrance(unit);
        }

        /// <summary>
        /// The living Hallowed Ground Cleric next to the unit (not the unit itself) whose aura keeps it from being stunned, rooted, frozen
        /// or Charmed; null when none.
        /// </summary>
        private static BattleUnit HallowedClericFor(BattleState state, BattleUnit unit)
        {
            if (!state.HasCapstone(ClassCapstone.HallowedGround))
            {
                return null;
            }

            foreach (BattleUnit cleric in state.Units)
            {
                if (cleric.HasCapstone(ClassCapstone.HallowedGround) && cleric != unit && cleric.Team == unit.Team && cleric.IsAlive && cleric.Hp > 0
                    && BattleGrid.Distance(cleric.Cell, unit.Cell) <= 1)
                {
                    return cleric;
                }
            }

            return null;
        }

        /// <summary>A raging Battle Trance, and each ally raging because its War Cry set it off, can't be stunned or rooted.</summary>
        private static Immunity BattleTrance(BattleUnit unit)
        {
            if (!unit.IsEnraged)
            {
                return Immunity.None;
            }

            bool isTrance = unit.Definition.Passive == UnitPassive.BattleTrance;
            BattleUnit giver = unit.RageGiver;
            bool isSetOff = giver != null && giver.Definition.Passive == UnitPassive.BattleTrance && giver.HasOwnRage;
            return isTrance || isSetOff ? Immunity.Stun | Immunity.Root : Immunity.None;
        }

        /// <summary>A Stand Fast can't be stunned, rooted, frozen or pushed while a living ally stands behind it in its lane.</summary>
        private static Immunity StandFast(BattleState state, BattleUnit unit)
        {
            if (unit.Definition.Passive != UnitPassive.StandFast)
            {
                return Immunity.None;
            }

            int rank = BattleGrid.ForwardRank(unit.Team, unit.Cell);
            foreach (BattleUnit ally in state.Units)
            {
                if (ally != unit && ally.Team == unit.Team && ally.IsAlive && ally.Hp > 0 && ally.Cell.Column == unit.Cell.Column
                    && BattleGrid.ForwardRank(ally.Team, ally.Cell) < rank)
                {
                    return Immunity.Stun | Immunity.Root | Immunity.Freeze | Immunity.Push;
                }
            }

            return Immunity.None;
        }

        /// <summary>
        /// Whether the status is blocked as it is about to land on the unit. A block only a Hallowed Ground's aura gives is told as
        /// its Cleric's CapstoneFired.
        /// </summary>
        public static bool BlocksStatus(BattleState state, BattleUnit unit, StatusKind kind)
        {
            Immunity covered = ForStatus(kind);
            if (covered == Immunity.None)
            {
                return false;
            }

            if ((OwnImmunity(state, unit) & covered) != 0)
            {
                return true;
            }

            BattleUnit cleric = (HALLOWED_GROUND & covered) != 0 ? HallowedClericFor(state, unit) : null;
            if (cleric == null)
            {
                return false;
            }

            state.Emit(BattleEvent.CapstoneFired(state.Tick, cleric.Id, unit.Id, ClassCapstone.HallowedGround));
            return true;
        }

        public static bool BlocksPush(BattleState state, BattleUnit unit)
        {
            return (Of(state, unit) & Immunity.Push) != 0;
        }

        /// <summary>Applies a status at once (not through the tick's queue), unless the target is immune to it; true if it landed.</summary>
        public static bool TryApplyNow(BattleState state, BattleUnit source, BattleUnit target, StatusKind kind, int ticks)
        {
            if (BlocksStatus(state, target, kind))
            {
                return false;
            }

            target.Status.Apply(kind, state.Tick, ticks);
            state.Emit(BattleEvent.StatusApplied(state.Tick, target.Id, source.Id, kind, ticks));
            return true;
        }

        /// <summary>Ends, with a StatusEnded event, each status a living unit has that it is now immune to.</summary>
        public static void ClearImmuneStatuses(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (!unit.IsAlive || unit.Hp <= 0)
                {
                    continue;
                }

                Immunity immunity = Of(state, unit);
                if (immunity == Immunity.None)
                {
                    continue;
                }

                foreach (StatusKind kind in BLOCKABLE)
                {
                    if ((immunity & ForStatus(kind)) != 0)
                    {
                        Cleanse.EndStatus(state, unit, kind);
                    }
                }
            }
        }

        private static Immunity ForStatus(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Stun:
                    return Immunity.Stun;
                case StatusKind.Root:
                    return Immunity.Root;
                case StatusKind.Freeze:
                    return Immunity.Freeze;
                case StatusKind.Charm:
                    return Immunity.Charm;
                default:
                    return Immunity.None;
            }
        }
    }
}
