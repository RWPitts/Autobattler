using System.Collections.Generic;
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

            TeamSetup player = FocusedTeam.Of(loop, focus, out Cell? focusedCell);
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
    }
}
