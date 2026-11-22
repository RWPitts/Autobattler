using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Turns the units on the board into the player's team (team A) for a fight.</summary>
    internal static class TeamBuilder
    {
        /// <summary>Placements run row by row (row 0 first, then column 0 first), so unit ids in the fight are stable.</summary>
        public static TeamSetup Build(Roster roster, Func<string, UnitDefinition> definitionOf)
        {
            if (definitionOf == null)
            {
                throw new ArgumentNullException(nameof(definitionOf));
            }

            var placements = new List<UnitPlacement>();
            for (int row = 0; row < SimulationRules.ROWS_PER_TEAM; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    var cell = new Cell(column, row);
                    OwnedUnit unit = roster.Get(Slot.Board(cell));
                    if (unit != null)
                    {
                        placements.Add(new UnitPlacement(definitionOf(unit.Entry.Id), unit.StarLevel, cell));
                    }
                }
            }

            return new TeamSetup(placements);
        }
    }
}
