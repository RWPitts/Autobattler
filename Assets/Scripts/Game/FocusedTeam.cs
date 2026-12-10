using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// The player's team as the prep board's previews should see it: with the dragged unit moved to the cell under the
    /// pointer, and the cell of the unit the previews are about (the dragged or the hovered one).
    /// </summary>
    public static class FocusedTeam
    {
        /// <summary>The player's team, and in <paramref name="focusedCell"/> the cell of the dragged or hovered unit, or null when there is none.</summary>
        public static TeamSetup Of(BattleFlow loop, BoardFocus focus, out Cell? focusedCell)
        {
            TeamSetup team = loop.State.BuildTeam(loop.Catalog.DefinitionOf);
            focusedCell = focus.HoveredCell;
            OwnedUnit dragged = focus.IsDragging ? loop.State.Roster.Get(focus.DragSource) : null;
            if (dragged == null)
            {
                return team;
            }

            focusedCell = null;
            Slot source = focus.DragSource;
            if (!focus.DragCell.HasValue)
            {
                focusedCell = source.IsBench ? (Cell?)null : source.Cell;
                return team;
            }

            Cell target = focus.DragCell.Value;
            if (!source.Equals(Slot.Board(target)) && loop.State.CheckMove(source, Slot.Board(target)) != PrepResult.Ok)
            {
                focusedCell = source.IsBench ? (Cell?)null : source.Cell;
                return team;
            }

            focusedCell = target;
            if (source.Equals(Slot.Board(target)))
            {
                return team;
            }

            if (source.IsBench)
            {
                var placement = new UnitPlacement(loop.Catalog.DefinitionOf(dragged.Entry.Id, dragged.Form), dragged.Rank, target);
                return HypotheticalPlacement.WithBenchUnitPlaced(team, placement);
            }

            return HypotheticalPlacement.MovedOnBoard(team, source.Cell, target);
        }
    }
}
