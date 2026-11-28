using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Draws the first-target lines during prep: from the unit under the pointer to the unit it attacks first, from the
    /// unit being dragged as if it stood on the cell under the pointer, or from every unit when "Show targets" is on.
    /// Never during a fight. It only shows what <see cref="TargetPreview"/> works out and changes nothing in the game.
    /// </summary>
    public sealed class TargetLinesView
    {
        private readonly BattleFlow loop;
        private readonly BoardPicker board;
        private readonly BoardFocus focus;
        private readonly TargetLineLayer layer;

        public TargetLinesView(VisualElement root, BattleFlow loop, BoardPicker board, BoardFocus focus, TargetLineSettings settings)
        {
            this.loop = loop;
            this.board = board;
            this.focus = focus;
            layer = new TargetLineLayer(settings);
            root.Insert(root.IndexOf(root.Q("board-cursor")) + 1, layer);
        }

        /// <summary>Redraws the lines for the current focus.</summary>
        public void Refresh()
        {
            if (loop.Phase != BattlePhase.Prep)
            {
                layer.Clear();
                return;
            }

            TeamSetup player = PlayerTeam(out Cell? focusedCell);
            if (!focus.ShowAllTargets && !focusedCell.HasValue)
            {
                layer.Clear();
                return;
            }

            var drawn = new List<(Rect start, Rect end, Color color)>();
            foreach (TargetLine line in TargetPreview.LinesOf(player, loop.Enemy.ToTeamSetup()))
            {
                if (focus.ShowAllTargets || line.From == focusedCell.Value)
                {
                    Color color = line.Team == Team.TeamA ? loop.PlayerColor : loop.EnemyColor;
                    drawn.Add((board.PanelRectOf(line.From), board.PanelRectOf(line.To), color));
                }
            }

            layer.SetLines(drawn);
        }

        /// <summary>
        /// The player's team as the preview should see it (with the dragged unit moved to the cell under the pointer),
        /// and the cell of the unit whose line is wanted: the dragged or the hovered one, or null when there is none.
        /// </summary>
        private TeamSetup PlayerTeam(out Cell? focusedCell)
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
