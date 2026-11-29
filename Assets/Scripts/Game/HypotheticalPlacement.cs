using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// "What if" copies of the player's team for the preview while a unit is dragged: the dragged unit stands on the
    /// cell under the pointer, and a unit that was there swaps places with it. The real team is never changed.
    /// </summary>
    public static class HypotheticalPlacement
    {
        /// <summary>The team with the unit on <paramref name="from"/> moved to <paramref name="to"/>; a unit already on <paramref name="to"/> takes its place.</summary>
        public static TeamSetup MovedOnBoard(TeamSetup team, Cell from, Cell to)
        {
            var placements = new List<UnitPlacement>();
            foreach (UnitPlacement placement in team.Placements)
            {
                if (placement.Cell == from)
                {
                    placements.Add(At(placement, to));
                }
                else if (placement.Cell == to)
                {
                    placements.Add(At(placement, from));
                }
                else
                {
                    placements.Add(placement);
                }
            }

            return new TeamSetup(placements);
        }

        /// <summary>The team with a unit from the bench standing on the cell of <paramref name="unit"/>; a unit already there goes back to the bench (off the board).</summary>
        public static TeamSetup WithBenchUnitPlaced(TeamSetup team, UnitPlacement unit)
        {
            var placements = new List<UnitPlacement>();
            foreach (UnitPlacement placement in team.Placements)
            {
                if (placement.Cell != unit.Cell)
                {
                    placements.Add(placement);
                }
            }

            placements.Add(unit);
            return new TeamSetup(placements);
        }

        private static UnitPlacement At(UnitPlacement placement, Cell cell)
        {
            return new UnitPlacement(placement.Definition, placement.Rank, cell, placement.IsWounded, placement.Gear);
        }
    }
}
