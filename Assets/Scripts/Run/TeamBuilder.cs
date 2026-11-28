using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Turns the units on the board into the player's team (team A) for a fight.</summary>
    internal static class TeamBuilder
    {
        /// <summary>Placements run row by row (row 0 first, then column 0 first), so unit ids in the fight are stable. A Wounded unit starts the fight Wounded, and a promoted unit fights with its branch move.</summary>
        public static TeamSetup Build(Roster roster, Func<string, MoveForm, UnitDefinition> definitionOf)
        {
            if (definitionOf == null)
            {
                throw new ArgumentNullException(nameof(definitionOf));
            }

            var placements = new List<UnitPlacement>();
            foreach (Slot slot in FightOrder(roster))
            {
                OwnedUnit unit = roster.Get(slot);
                placements.Add(new UnitPlacement(definitionOf(unit.Entry.Id, unit.Form), unit.Rank, slot.Cell, null, unit.IsWounded));
            }

            return new TeamSetup(placements);
        }

        /// <summary>The board slots of the units that fight, in the order of their placements, which is the order of their unit ids in the fight.</summary>
        public static List<Slot> FightOrder(Roster roster)
        {
            var slots = new List<Slot>();
            for (int row = 0; row < SimulationRules.ROWS_PER_TEAM; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    Slot slot = Slot.Board(new Cell(column, row));
                    if (roster.Get(slot) != null)
                    {
                        slots.Add(slot);
                    }
                }
            }

            return slots;
        }
    }
}
