namespace Autobattler.Simulation
{
    /// <summary>
    /// A Raider's opening charge. At the start of the fight each Raider picks its edge lane (the nearer of column 0 and the last
    /// column; when both are as near, the one with fewer enemy units in it, then column 0 for both teams so mirrored setups stay
    /// mirrors) and the forward rank it stops on: the cell before the first enemy in that lane, or the enemy's back row when the
    /// lane is empty. It then walks there at <see cref="SimulationRules.FLANK_SPEED_FACTOR"/> times its normal speed: sideways
    /// along its row to the edge (stepping forward round a unit that stands in the way) and then forward along the lane. When a step
    /// is taken the charge goes on; when something blocks every step, or the stop cell is reached, it ends and the Raider fights as normal.
    /// The branches: a Spearhead charges down its own lane, a Raid the Camp then goes for the enemy healer (a Sack stuns it on
    /// reaching it), and a Trample stuns every enemy its charge passes. What a charge sets off as it starts and ends is in
    /// <see cref="ChargeRiders"/>.
    /// </summary>
    internal static class FlankCharge
    {
        private const int LAST_COLUMN = SimulationRules.COLUMNS - 1;

        /// <summary>Plans every Raider's charge from the starting board. Call once, before the first tick.</summary>
        public static void Arm(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                UnitPassive passive = unit.Definition.Passive;
                if (!PassiveFamily.Charges(passive))
                {
                    continue;
                }

                int column = PassiveFamily.ChargesOwnLane(passive) ? unit.Cell.Column : ChooseEdgeColumn(state, unit);
                int stopRank = ChooseStopRank(state, unit, column);
                bool isThere = unit.Cell.Column == column && BattleGrid.ForwardRank(unit.Team, unit.Cell) >= stopRank;
                if (isThere)
                {
                    PickRaidTarget(state, unit);
                }
                else
                {
                    unit.BeginCharge(column, stopRank, StepTicks(unit));
                }
            }
        }

        /// <summary>Ends the charge, with an event if it had started; a Raid the Camp then goes for the enemy healer.</summary>
        public static void End(BattleState state, BattleUnit unit)
        {
            unit.EndCharge();
            if (unit.ChargeAnnounced)
            {
                state.Emit(BattleEvent.ChargeEnded(state.Tick, unit.Id, unit.Cell));
                ChargeRiders.OnEnded(state, unit);
            }

            PickRaidTarget(state, unit);
        }

        /// <summary>
        /// After the tick's steps, so it follows where everyone ended up: a Trample that took a charge step stuns every enemy next
        /// to it that it has not stunned yet; a Sack within reach of its raid target stuns it, once a fight.
        /// </summary>
        public static void CheckSteps(BattleState state, PendingEffects pending, UnitIntent[] intents)
        {
            for (int i = 0; i < intents.Length; i++)
            {
                BattleUnit unit = state.Units[i];
                UnitIntent intent = intents[i];
                bool charged = intent.Kind == IntentKind.Charge && intent.HasDestination && !intent.IsBlocked;
                if (charged && unit.Definition.Passive == UnitPassive.Trample)
                {
                    Trample(state, pending, unit);
                }

                if (unit.Definition.Passive == UnitPassive.Sack && unit.IsAlive && !unit.PassiveSpent && IsReached(unit, unit.RaidTarget))
                {
                    unit.PassiveSpent = true;
                    pending.AddStatus(unit, unit.RaidTarget, StatusKind.Stun, SimulationRules.PASSIVE_STUN_TICKS);
                }
            }
        }

        private static void Trample(BattleState state, PendingEffects pending, BattleUnit unit)
        {
            foreach (BattleUnit enemy in state.Units)
            {
                if (enemy.IsAlive && enemy.Team != unit.Team && BattleGrid.Distance(unit.Cell, enemy.Cell) <= 1 && unit.PassiveSeen.Add(enemy.Id))
                {
                    pending.AddStatus(unit, enemy, StatusKind.Stun, SimulationRules.PASSIVE_STUN_TICKS);
                }
            }
        }

        private static bool IsReached(BattleUnit unit, BattleUnit target)
        {
            return target != null && target.IsAlive && BattleGrid.Distance(unit.Cell, target.Cell) <= unit.AttackRange;
        }

        private static void PickRaidTarget(BattleState state, BattleUnit unit)
        {
            if (PassiveFamily.RaidsCamp(unit.Definition.Passive))
            {
                unit.Target = Targeting.FindHealerEnemy(state, unit);
                unit.RaidTarget = unit.Target;
            }
        }

        /// <summary>The cell of the Raider's next charge step, or false when it has arrived or nothing lets it step on.</summary>
        public static bool TryGetStep(BattleGrid grid, BattleUnit unit, Cell? blockedCell, out Cell step)
        {
            Cell here = unit.Cell;
            int forward = unit.Team == Team.TeamA ? 1 : -1;
            bool canGoForward = BattleGrid.ForwardRank(unit.Team, here) < unit.ChargeStopRank;

            if (here.Column == unit.ChargeColumn)
            {
                step = new Cell(here.Column, here.Row + forward);
                return canGoForward && IsOpen(grid, step, blockedCell);
            }

            int sideways = unit.ChargeColumn < here.Column ? -1 : 1;
            step = new Cell(here.Column + sideways, here.Row);
            if (IsOpen(grid, step, blockedCell))
            {
                return true;
            }

            step = new Cell(here.Column + sideways, here.Row + forward);
            return canGoForward && IsOpen(grid, step, blockedCell);
        }

        /// <summary>The cell the charge means to stop on, shown in the charge event.</summary>
        public static Cell StopCell(BattleUnit unit)
        {
            int row = unit.Team == Team.TeamA ? unit.ChargeStopRank : SimulationRules.ROWS - 1 - unit.ChargeStopRank;
            return new Cell(unit.ChargeColumn, row);
        }

        private static bool IsOpen(BattleGrid grid, Cell cell, Cell? blockedCell)
        {
            return BattleGrid.IsInside(cell) && grid.IsFree(cell) && cell != blockedCell;
        }

        private static int StepTicks(BattleUnit unit)
        {
            return System.Math.Max(1, unit.Definition.MoveInterval / SimulationRules.FLANK_SPEED_FACTOR);
        }

        private static int ChooseEdgeColumn(BattleState state, BattleUnit unit)
        {
            int toLeft = unit.Cell.Column;
            int toRight = LAST_COLUMN - unit.Cell.Column;
            if (toLeft != toRight)
            {
                return toLeft < toRight ? 0 : LAST_COLUMN;
            }

            return CountEnemiesIn(state, unit, LAST_COLUMN) < CountEnemiesIn(state, unit, 0) ? LAST_COLUMN : 0;
        }

        private static int CountEnemiesIn(BattleState state, BattleUnit unit, int column)
        {
            int count = 0;
            foreach (BattleUnit candidate in state.Units)
            {
                if (candidate.IsAlive && candidate.Team != unit.Team && candidate.Cell.Column == column)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>The forward rank to stop on: one short of the first enemy in the lane, or the far back row of an empty lane.</summary>
        private static int ChooseStopRank(BattleState state, BattleUnit unit, int column)
        {
            int stopRank = SimulationRules.ROWS - 1;
            foreach (BattleUnit candidate in state.Units)
            {
                if (candidate.IsAlive && candidate.Team != unit.Team && candidate.Cell.Column == column)
                {
                    stopRank = System.Math.Min(stopRank, BattleGrid.ForwardRank(unit.Team, candidate.Cell) - 1);
                }
            }

            return stopRank;
        }
    }
}
