using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Turns the units on the board into the player's team (team A) for a fight.</summary>
    internal static class TeamBuilder
    {
        /// <summary>Placements run row by row (row 0 first, then column 0 first), so unit ids in the fight are stable. A promoted unit fights with its branch move, its capstone (both, for a Legend) and its ascended rule, and every unit with the gear it wears.</summary>
        /// <param name="gear">Turns the pieces the units wear into the fight's pieces.</param>
        public static TeamSetup Build(Roster roster, Func<string, MoveForm, UnitDefinition> definitionOf, GearCatalog gear)
        {
            if (definitionOf == null)
            {
                throw new ArgumentNullException(nameof(definitionOf));
            }

            if (gear == null)
            {
                throw new ArgumentNullException(nameof(gear));
            }

            var placements = new List<UnitPlacement>();
            foreach (Slot slot in FightOrder(roster))
            {
                OwnedUnit unit = roster.Get(slot);
                CapstoneRule capstone = unit.Entry.Options.CapstoneOf(unit.Capstone);
                CapstoneRule legend = unit.Entry.Options.CapstoneOf(unit.LegendCapstone);
                int ascended = unit.Picks.Ascended.HasValue ? (int)unit.Picks.Ascended.Value : UnitDefinition.NO_CLASS;
                placements.Add(new UnitPlacement(definitionOf(unit.Entry.Id, unit.Form), unit.Rank, slot.Cell, PiecesOf(unit, gear), capstone.Kind,
                    capstone.GrownUnit ?? legend.GrownUnit, secondCapstone: legend.Kind, ascendedClass: ascended));
            }

            return new TeamSetup(placements);
        }

        private static GearPiece[] PiecesOf(OwnedUnit unit, GearCatalog gear)
        {
            var pieces = new GearPiece[unit.Gear.Count];
            for (int i = 0; i < pieces.Length; i++)
            {
                GearCatalogEntry entry = gear.Find(unit.Gear[i]);
                pieces[i] = entry?.Piece ?? throw new InvalidOperationException("The gear catalog has no piece " + unit.Gear[i] + ".");
            }

            return pieces;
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
