using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// Works out the cells a unit's move covers from where it stands, for the prep screen's move preview: a Guard's
    /// guarded cells, a lane or row move's line, an area move's cells around its first target, a back-row trigger's back
    /// row, a charge's path. It reads the shape from the move's data, so a promotion branch shows its own shape, and it
    /// takes the move's first target from <see cref="FirstTargets"/>. Like the target lines it shows only the shape from
    /// the current positions, never how the fight moves. Plain code, no Unity types.
    /// </summary>
    public static class MoveShape
    {
        private const int LAST_COLUMN = SimulationRules.COLUMNS - 1;
        private const int LAST_RANK = SimulationRules.ROWS - 1;

        /// <summary>
        /// The cells the move of the unit on <paramref name="cell"/> covers, the player's team being team A. Empty when no
        /// unit stands there, when its move has no shape (Rage, Thorns, Pickpocket) or when it has no one to aim at yet.
        /// </summary>
        public static HashSet<Cell> CellsOf(TeamSetup player, TeamSetup enemy, Cell cell)
        {
            var cells = new HashSet<Cell>();
            int id = UnitIdAt(player, enemy, cell);
            if (id < 0)
            {
                return cells;
            }

            var caster = new Caster(player, enemy, id);
            if (caster.Definition.Ability != null)
            {
                AddMove(cells, caster, TargetCell(FirstTargets.MoveTargetsOf(player, enemy)[id], player, enemy));
            }
            else
            {
                AddPassive(cells, caster, TargetCell(FirstTargets.Of(player, enemy)[id], player, enemy));
            }

            return cells;
        }

        private static void AddMove(HashSet<Cell> cells, Caster caster, Cell? target)
        {
            AbilityDefinition move = caster.Definition.Ability;
            if (move.Trigger == AbilityTrigger.EnemyReachesBackRow)
            {
                AddRow(cells, BackRow(caster.Team));
                return;
            }

            switch (move.Targeting)
            {
                case AbilityTargeting.SelfAndAdjacentAllies:
                    AddAround(cells, caster.Cell, 1, caster.Team);
                    return;
                case AbilityTargeting.SelfAndRowAllies:
                    AddRow(cells, caster.Cell.Row);
                    return;
                case AbilityTargeting.SelfAndLaneAllies:
                    AddLane(cells, caster.Cell.Column, caster.Team);
                    return;
                case AbilityTargeting.MostHurtBackRowAlly:
                case AbilityTargeting.MostHurtBackRowAndMostHurtAlly:
                    AddRow(cells, BackRow(caster.Team));
                    return;
            }

            if (!target.HasValue)
            {
                return;
            }

            foreach (AbilityEffect effect in move.Effects)
            {
                AddEffect(cells, caster, target.Value, effect);
            }
        }

        /// <summary>A hostile area stays on the other team's half, except one around the caster itself, which reaches enemies wherever they come.</summary>
        private static void AddEffect(HashSet<Cell> cells, Caster caster, Cell target, AbilityEffect effect)
        {
            Team opponent = Opponent(caster.Team);
            switch (effect.Kind)
            {
                case AbilityEffectKind.Damage:
                case AbilityEffectKind.Stun:
                case AbilityEffectKind.Root:
                case AbilityEffectKind.Hex:
                case AbilityEffectKind.Poison:
                case AbilityEffectKind.Push:
                case AbilityEffectKind.Charm:
                case AbilityEffectKind.Chill:
                case AbilityEffectKind.Burn:
                case AbilityEffectKind.DrainMana:
                case AbilityEffectKind.ManaBlock:
                    if (effect.Area == AbilityArea.AroundCaster)
                    {
                        AddAround(cells, caster.Cell, effect.Radius, null);
                    }
                    else if (effect.Area == AbilityArea.Lane)
                    {
                        AddLane(cells, target.Column, opponent);
                    }
                    else if (effect.Area == AbilityArea.Row)
                    {
                        AddRow(cells, target.Row);
                    }
                    else
                    {
                        AddAround(cells, target, effect.Radius, target == caster.Cell ? (Team?)null : opponent);
                    }

                    break;
                case AbilityEffectKind.Heal:
                case AbilityEffectKind.Shield:
                    AddAround(cells, target, effect.Radius, caster.Team);
                    break;
                case AbilityEffectKind.Leap:
                case AbilityEffectKind.Swap:
                    cells.Add(target);
                    break;
            }
        }

        private static void AddPassive(HashSet<Cell> cells, Caster caster, Cell? target)
        {
            UnitPassive passive = caster.Definition.Passive;
            if (PassiveFamily.Charges(passive))
            {
                AddChargePath(cells, caster);
                return;
            }

            switch (passive)
            {
                case UnitPassive.Guard:
                case UnitPassive.Heartwood:
                    AddGuarded(cells, caster, true);
                    break;
                case UnitPassive.Bulwark:
                case UnitPassive.StandFast:
                    AddGuarded(cells, caster, false);
                    break;
                case UnitPassive.Rampart:
                    AddGuarded(cells, caster, false);
                    AddDiagonallyBehind(cells, caster);
                    break;
                case UnitPassive.Sentinel:
                case UnitPassive.Warden:
                case UnitPassive.Intercept:
                case UnitPassive.GuardianSpirit:
                case UnitPassive.Sanctify:
                case UnitPassive.SpiritRebuke:
                case UnitPassive.Overwatch:
                case UnitPassive.Suppress:
                case UnitPassive.KnockbackShot:
                    AddRow(cells, BackRow(caster.Team));
                    break;
                case UnitPassive.RimBurst:
                case UnitPassive.Permafrost:
                case UnitPassive.Shatter:
                case UnitPassive.IceArmor:
                    AddAround(cells, caster.Cell, 1, null);
                    break;
                case UnitPassive.GlacialWall:
                case UnitPassive.Hoarfrost:
                case UnitPassive.ColdSnap:
                    AddAroundRow(cells, caster);
                    break;
                case UnitPassive.Thicket:
                case UnitPassive.SnaringThicket:
                case UnitPassive.WarCry:
                case UnitPassive.BloodBond:
                case UnitPassive.BattleTrance:
                case UnitPassive.MartyrsGrace:
                case UnitPassive.RetributionWard:
                case UnitPassive.LastRites:
                case UnitPassive.GangUp:
                case UnitPassive.CutAndRun:
                    AddAround(cells, caster.Cell, 1, caster.Team);
                    break;
                case UnitPassive.BriarWall:
                case UnitPassive.DenOfThieves:
                    AddAround(cells, caster.Cell, 1, caster.Team);
                    AddRow(cells, caster.Cell.Row);
                    break;
                case UnitPassive.Spotter:
                case UnitPassive.PiercingShot:
                case UnitPassive.Execute:
                    AddLane(cells, caster.Cell.Column, Opponent(caster.Team));
                    break;
                case UnitPassive.Backstab:
                case UnitPassive.GuttingStrike:
                case UnitPassive.ManaCut:
                case UnitPassive.Deadeye:
                    AddTarget(cells, target, 0, caster);
                    break;
                case UnitPassive.FesteringWound:
                    AddTarget(cells, target, 1, caster);
                    break;
            }
        }

        private static void AddTarget(HashSet<Cell> cells, Cell? target, int radius, Caster caster)
        {
            if (target.HasValue)
            {
                AddAround(cells, target.Value, radius, Opponent(caster.Team));
            }
        }

        /// <summary>The cells behind it in its lane; a Guard only up to the first ally there, the one it guards.</summary>
        private static void AddGuarded(HashSet<Cell> cells, Caster caster, bool stopAtFirstAlly)
        {
            for (int rank = ForwardRank(caster.Team, caster.Cell) - 1; rank >= 0; rank--)
            {
                var cell = new Cell(caster.Cell.Column, RowAt(caster.Team, rank));
                cells.Add(cell);
                if (stopAtFirstAlly && caster.IsAlly(cell))
                {
                    return;
                }
            }
        }

        private static void AddDiagonallyBehind(HashSet<Cell> cells, Caster caster)
        {
            int rank = ForwardRank(caster.Team, caster.Cell) - 1;
            if (rank < 0)
            {
                return;
            }

            AddIfInside(cells, new Cell(caster.Cell.Column - 1, RowAt(caster.Team, rank)), caster.Team);
            AddIfInside(cells, new Cell(caster.Cell.Column + 1, RowAt(caster.Team, rank)), caster.Team);
        }

        /// <summary>A Glacial Wall's burst: the cells next to it and next to every ally in its row.</summary>
        private static void AddAroundRow(HashSet<Cell> cells, Caster caster)
        {
            AddAround(cells, caster.Cell, 1, null);
            foreach (UnitPlacement ally in caster.Allies)
            {
                if (ally.Cell.Row == caster.Cell.Row)
                {
                    AddAround(cells, ally.Cell, 1, null);
                }
            }
        }

        /// <summary>
        /// A charge's path, chosen as <c>FlankCharge</c> chooses it: sideways along its row to its lane (its own lane for a
        /// Spearhead, else the nearer edge lane, the one with fewer enemies on a tie, then column 0), then forward down the
        /// lane to the cell before the first enemy there, or to the far back row of an empty lane.
        /// </summary>
        private static void AddChargePath(HashSet<Cell> cells, Caster caster)
        {
            Cell here = caster.Cell;
            int column = PassiveFamily.ChargesOwnLane(caster.Definition.Passive) ? here.Column : EdgeColumn(caster);
            int stopRank = LAST_RANK;
            foreach (UnitPlacement enemy in caster.Enemies)
            {
                if (enemy.Cell.Column == column)
                {
                    stopRank = Math.Min(stopRank, ForwardRank(caster.Team, enemy.Cell) - 1);
                }
            }

            int step = column < here.Column ? -1 : 1;
            for (int c = here.Column; c != column; c += step)
            {
                cells.Add(new Cell(c + step, here.Row));
            }

            for (int rank = ForwardRank(caster.Team, here) + 1; rank <= stopRank; rank++)
            {
                cells.Add(new Cell(column, RowAt(caster.Team, rank)));
            }
        }

        private static int EdgeColumn(Caster caster)
        {
            int toLeft = caster.Cell.Column;
            int toRight = LAST_COLUMN - caster.Cell.Column;
            if (toLeft != toRight)
            {
                return toLeft < toRight ? 0 : LAST_COLUMN;
            }

            return caster.EnemiesIn(LAST_COLUMN) < caster.EnemiesIn(0) ? LAST_COLUMN : 0;
        }

        /// <summary>Every cell within <paramref name="radius"/> of the centre, on the board and, unless it is null, on that team's half.</summary>
        private static void AddAround(HashSet<Cell> cells, Cell center, int radius, Team? half)
        {
            for (int column = center.Column - radius; column <= center.Column + radius; column++)
            {
                for (int row = center.Row - radius; row <= center.Row + radius; row++)
                {
                    AddIfInside(cells, new Cell(column, row), half);
                }
            }
        }

        private static void AddLane(HashSet<Cell> cells, int column, Team half)
        {
            for (int rank = 0; rank < SimulationRules.ROWS_PER_TEAM; rank++)
            {
                cells.Add(new Cell(column, RowAt(half, rank)));
            }
        }

        private static void AddRow(HashSet<Cell> cells, int row)
        {
            for (int column = 0; column < SimulationRules.COLUMNS; column++)
            {
                cells.Add(new Cell(column, row));
            }
        }

        private static void AddIfInside(HashSet<Cell> cells, Cell cell, Team? half)
        {
            bool onBoard = cell.Column >= 0 && cell.Column < SimulationRules.COLUMNS && cell.Row >= 0 && cell.Row < SimulationRules.ROWS;
            if (onBoard && (!half.HasValue || ForwardRank(half.Value, cell) < SimulationRules.ROWS_PER_TEAM))
            {
                cells.Add(cell);
            }
        }

        /// <summary>How far a cell is along a team's forward direction: 0 at its back row, 5 at the far end.</summary>
        private static int ForwardRank(Team team, Cell cell)
        {
            return team == Team.TeamA ? cell.Row : LAST_RANK - cell.Row;
        }

        private static int RowAt(Team team, int rank)
        {
            return team == Team.TeamA ? rank : LAST_RANK - rank;
        }

        private static int BackRow(Team team)
        {
            return RowAt(team, 0);
        }

        private static Team Opponent(Team team)
        {
            return team == Team.TeamA ? Team.TeamB : Team.TeamA;
        }

        private static int UnitIdAt(TeamSetup player, TeamSetup enemy, Cell cell)
        {
            for (int i = 0; i < player.Placements.Count; i++)
            {
                if (player.Placements[i].Cell == cell)
                {
                    return i;
                }
            }

            for (int i = 0; i < enemy.Placements.Count; i++)
            {
                if (enemy.Placements[i].Cell == cell)
                {
                    return player.Placements.Count + i;
                }
            }

            return -1;
        }

        private static Cell? TargetCell(int unitId, TeamSetup player, TeamSetup enemy)
        {
            if (unitId == FirstTargets.NONE)
            {
                return null;
            }

            int playerCount = player.Placements.Count;
            return unitId < playerCount ? player.Placements[unitId].Cell : enemy.Placements[unitId - playerCount].Cell;
        }

        /// <summary>The unit whose move is being shaped, with its team's and the other team's placements.</summary>
        private sealed class Caster
        {
            public Caster(TeamSetup player, TeamSetup enemy, int id)
            {
                bool isPlayer = id < player.Placements.Count;
                Team = isPlayer ? Team.TeamA : Team.TeamB;
                Allies = isPlayer ? player.Placements : enemy.Placements;
                Enemies = isPlayer ? enemy.Placements : player.Placements;
                UnitPlacement placement = isPlayer ? player.Placements[id] : enemy.Placements[id - player.Placements.Count];
                Definition = placement.Definition;
                Cell = placement.Cell;
            }

            public Team Team { get; }
            public Cell Cell { get; }
            public UnitDefinition Definition { get; }
            public IReadOnlyList<UnitPlacement> Allies { get; }
            public IReadOnlyList<UnitPlacement> Enemies { get; }

            public bool IsAlly(Cell cell)
            {
                foreach (UnitPlacement ally in Allies)
                {
                    if (ally.Cell == cell)
                    {
                        return true;
                    }
                }

                return false;
            }

            public int EnemiesIn(int column)
            {
                int count = 0;
                foreach (UnitPlacement enemy in Enemies)
                {
                    if (enemy.Cell.Column == column)
                    {
                        count++;
                    }
                }

                return count;
            }
        }
    }
}
