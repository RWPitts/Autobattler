using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Tints the cells the move of the hovered or dragged unit (the player's or the enemy's) covers during prep, in its
    /// team's colour: a frame per cell, under the drop cursor and the target lines. While dragging, the shape is worked
    /// out as if the unit stood on the cell under the pointer. Never during a fight. It only shows what
    /// <see cref="MoveShape"/> works out and changes nothing in the game.
    /// </summary>
    public sealed class MovePreviewView
    {
        private const float FRAME_WIDTH = 3f;
        private const float FRAME_RADIUS = 10f;

        private readonly BattleFlow loop;
        private readonly BoardPicker board;
        private readonly BoardFocus focus;
        private readonly MovePreviewSettings settings;
        private readonly VisualElement layer;
        private readonly List<VisualElement> frames = new List<VisualElement>();

        public MovePreviewView(VisualElement root, BattleFlow loop, BoardPicker board, BoardFocus focus, MovePreviewSettings settings)
        {
            this.loop = loop;
            this.board = board;
            this.focus = focus;
            this.settings = settings;
            layer = new VisualElement { name = "move-preview", pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = layer.style.top = layer.style.right = layer.style.bottom = 0f;
            root.Insert(root.IndexOf(root.Q("board-cursor")), layer);
        }

        /// <summary>Retints the cells for the current focus.</summary>
        public void Refresh()
        {
            if (loop.Phase != BattlePhase.Prep)
            {
                Show(null, default);
                return;
            }

            TeamSetup player = FocusedTeam.Of(loop, focus, out Cell? focusedCell);
            if (!focusedCell.HasValue)
            {
                Show(null, default);
                return;
            }

            Team team = focusedCell.Value.Row < SimulationRules.ROWS_PER_TEAM ? Team.TeamA : Team.TeamB;
            Show(MoveShape.CellsOf(player, loop.Enemy.ToTeamSetup(), focusedCell.Value), settings.ColorOf(team));
        }

        private void Show(HashSet<Cell> cells, Color color)
        {
            int count = cells?.Count ?? 0;
            while (frames.Count < count)
            {
                frames.Add(NewFrame());
            }

            Color fill = color;
            fill.a = settings.FillAlpha;
            int i = 0;
            if (cells != null)
            {
                foreach (Cell cell in cells)
                {
                    Place(frames[i++], board.PanelRectOf(cell), color, fill);
                }
            }

            for (; i < frames.Count; i++)
            {
                frames[i].style.display = DisplayStyle.None;
            }
        }

        private VisualElement NewFrame()
        {
            var frame = new VisualElement { pickingMode = PickingMode.Ignore };
            frame.style.position = Position.Absolute;
            frame.style.borderTopWidth = frame.style.borderBottomWidth = frame.style.borderLeftWidth = frame.style.borderRightWidth = FRAME_WIDTH;
            frame.style.borderTopLeftRadius = frame.style.borderTopRightRadius = frame.style.borderBottomLeftRadius = frame.style.borderBottomRightRadius = FRAME_RADIUS;
            frame.style.display = DisplayStyle.None;
            layer.Add(frame);
            return frame;
        }

        private static void Place(VisualElement frame, Rect rect, Color color, Color fill)
        {
            frame.style.borderTopColor = frame.style.borderBottomColor = frame.style.borderLeftColor = frame.style.borderRightColor = color;
            frame.style.backgroundColor = fill;
            frame.style.left = rect.x;
            frame.style.top = rect.y;
            frame.style.width = rect.width;
            frame.style.height = rect.height;
            frame.style.display = DisplayStyle.Flex;
        }
    }
}
